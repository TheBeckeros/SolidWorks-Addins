using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Security.Cryptography;

public partial class AVPanel {
 sealed class Entry {
  public string Text;
  public bool Enabled=true;
  public int Rank;
  public string[] Surface;
  public Entry Clone(){return (Entry)MemberwiseClone();}
  public string Display {get{return Surface==null?Text:FinishText(Surface);}}
 }
 List<Entry> queue=new List<Entry>();
 readonly Stack<List<Entry>> undoQueue=new Stack<List<Entry>>();
 readonly Dictionary<string,List<Entry>> localSets=new Dictionary<string,List<Entry>>();
 TableLayoutPanel cards;
 Panel scroller;
 Label summary;
 Button undo;
 string[] originalSurface;
 bool changed;
 static string SurfaceKey(string[] a){return a==null?"":String.Join("|",a);}
 static List<Entry> CloneSet(IEnumerable<Entry> items){return items.Select(x=>x.Clone()).ToList();}
 bool Dirty(){return changed||doc!=null&&(caps.Checked!=loadedCaps||fields.Any(f=>loadedFields.ContainsKey(f.Key)&&loadedFields[f.Key]!=f.Value.Text));}
 void Snapshot(){undoQueue.Push(CloneSet(queue));}
 void SyncQueue(){
  draft.Text=String.Join("\r\n",queue.Where(x=>x.Enabled&&x.Surface==null).Select(x=>x.Text));
  changed=true;RenderQueue();
 }
 void UndoQueue(){if(undoQueue.Count==0)return;queue=undoQueue.Pop();SyncQueue();}
 void MoveEntry(Entry item,int dest){
  int from=queue.IndexOf(item);
  if(from<0||dest<0||dest>=queue.Count||from==dest||item.Rank!=0||queue[dest].Rank!=0)return;
  Snapshot();queue.RemoveAt(from);queue.Insert(dest,item);SyncQueue();
 }
 void DropEntry(Entry item){Snapshot();queue.Remove(item);SyncQueue();}
 void AddText(string raw,int rank){
  var value=canon(raw);
  Require(value!=""&&!Regex.IsMatch(value,@"[\[\]<>$]"),"Doplň údaje a použij prostý text bez řídicích značek.");
  var same=queue.Find(x=>x.Surface==null&&String.Equals(x.Text,value,StringComparison.OrdinalIgnoreCase));
  Require(same==null||!same.Enabled,"Tento předpis už je ve výběru.");
  Snapshot();
  if(same!=null)same.Enabled=true;else queue.Add(new Entry{Text=value,Rank=rank});
  queue=queue.OrderBy(x=>x.Rank).ToList();SyncQueue();
  Message("Přidáno do výběru. Na list se přenesou zaškrtnuté položky.");
 }
 void SetSurface(string[] v){
  Snapshot();queue.RemoveAll(x=>x.Surface!=null);
  queue.Add(new Entry{Rank=2,Surface=PackFinish(v)});SyncQueue();
  Message("Drsnost je připravená jako značka SOLIDWORKSu.");
 }
 void EditEntry(Entry entry){
  if(entry!=null&&entry.Surface!=null){
   pages.SelectedIndex=3;topic.SelectedItem="Hrany a drsnost";variant.SelectedItem=NativeName;
   var data=UnpackFinish(entry.Surface);for(int i=0;i<data.Length;i++)inputs[i].Text=data[i];RefreshPreview();return;
  }
  using(var win=Dialog(entry==null?"Vlastní předpis":"Upravit předpis",258)){
   var g=Grid(win,32,-100,33,38);g.Controls.Add(Section("Text na výkres"));
   var f=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Text=entry==null?"":entry.Text.Replace("\n","\r\n")};
   var pin=new CheckBox{Text="Připnout dolů nad razítko",Checked=entry!=null&&entry.Rank==1,AutoSize=true};
   g.Controls.Add(f);g.Controls.Add(pin);
   var ok=Btn("Uložit do výběru",()=>{
    string value=canon(f.Text);
    if(value==""||Regex.IsMatch(value,@"[\[\]<>$]")||queue.Any(q=>q!=entry&&q.Surface==null&&String.Equals(q.Text,value,StringComparison.OrdinalIgnoreCase))){
     MessageBox.Show(win,"Vyplň jedinečný prostý text bez hranatých závorek a řídicích značek.");return;}
    Snapshot();var target=entry??new Entry();if(entry==null)queue.Add(target);
    target.Text=value;target.Rank=pin.Checked?1:0;queue=queue.OrderBy(x=>x.Rank).ToList();SyncQueue();win.Close();
   },true);
   g.Controls.Add(Across(Btn("Zrušit",win.Close),ok));win.ShowDialog(this);
  }
 }
 void InitQueue(Panel tab){
  var g=Grid(tab,37,32,-100,34,32);
  pages.SizeChanged+=(o,e)=>{if(pages.SelectedIndex==2)RenderQueue();};
  undo=Command("undo","Vrátit poslední změnu výběru",UndoQueue);
  g.Controls.Add(Strip(new Control[]{Btn("+ Vlastní text",()=>EditEntry(null)),Btn("+ Značka Ra",()=>{pages.SelectedIndex=3;topic.SelectedItem="Hrany a drsnost";variant.SelectedItem=NativeName;}),undo},-50,-50,32));
  summary=Section("");g.Controls.Add(summary);
  scroller=new Panel{AutoScroll=true,Dock=DockStyle.Fill,Margin=Padding.Empty};
  cards=new TableLayoutPanel{ColumnCount=1,RowCount=0,AutoSize=true,Dock=DockStyle.Top,Margin=Padding.Empty,BackColor=Color.White};
  cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));scroller.Controls.Add(cards);g.Controls.Add(scroller);
  g.Controls.Add(Across(Btn("Uložit sadu",()=>Transfer(true)),Btn("Načíst sadu",()=>Transfer(false))));
  var msg=Caption("Táhni za úchyt. Vypnuté položky zůstanou v sadě.",false);msg.Dock=DockStyle.Fill;msg.ForeColor=secondary;tips.SetToolTip(msg,msg.Text);g.Controls.Add(msg);
 }
 void AddCard(Control c,int height){
  int n=cards.RowCount++;cards.RowStyles.Add(new RowStyle(SizeType.Absolute,Px(height)));c.Dock=DockStyle.Fill;cards.Controls.Add(c,0,n);
 }
 void RenderQueue(){
  if(cards==null)return;
  var active=queue.Count(x=>x.Enabled);
  summary.Text="Zapnuto   "+active+" / "+queue.Count+"     ·     shora dolů";
  undo.Enabled=undoQueue.Count>0;
  if(pages.SelectedIndex!=2)return;
  int scroll=-scroller.AutoScrollPosition.Y;
  cards.SuspendLayout();
  while(cards.Controls.Count>0)cards.Controls[0].Dispose();
  cards.RowCount=0;cards.RowStyles.Clear();
  if(queue.Count==0){
   var empty=Caption("Výběr je prázdný. Načti oblíbenou sadu nebo přidej předpis z generátoru.",false);empty.TextAlign=ContentAlignment.MiddleCenter;
   AddCard(empty,92);AddCard(Across(Btn("Oblíbené",()=>pages.SelectedIndex=1),Btn("Generátor",()=>pages.SelectedIndex=3,true)),38);
  }
  int number=0;bool locked=false;
  foreach(Entry x in queue){
   int i=number++;
   if(x.Rank>0&&!locked){locked=true;AddCard(Section("U razítka   ·   pevná pozice"),32);}
   var check=new CheckBox{Checked=x.Enabled,CheckAlign=ContentAlignment.MiddleCenter,AccessibleName="Zahrnout "+x.Display};
   var head=Caption((x.Rank==2?"Drsnost  /  SW":x.Rank==1?"Připnuto":(i+1).ToString("00"))+(x.Enabled?"":"   vypnuto"),true);
   head.ForeColor=x.Enabled?accent:secondary;
   var grip=Command("grip","Přesunout tažením",()=>{});
   grip.Cursor=Cursors.SizeAll;grip.Enabled=x.Rank==0;
   var edit=Command("edit","Upravit",()=>EditEntry(x));
   var trash=Command("delete","Odebrat z výběru",()=>DropEntry(x));
   var up=Command("up","Posunout výš",()=>MoveEntry(x,i-1));
   var down=Command("down","Posunout níž",()=>MoveEntry(x,i+1));
   up.Enabled=i>0&&x.Rank==0;down.Enabled=i+1<queue.Count&&queue[i+1].Rank==0;
   var bar=x.Rank==0?Strip(new Control[]{grip,check,head,up,down,edit,trash},23,26,-100,28,28,28,28):Strip(new Control[]{check,head,edit,trash},29,-100,30,30);
   AddCard(bar,34);
   var label=Caption(x.Surface==null&&caps.Checked?Upper(x.Display):x.Display,false);
   label.TextAlign=ContentAlignment.MiddleLeft;label.BackColor=x.Enabled?paper:Color.FromArgb(247,247,247);label.ForeColor=x.Enabled?ink:Color.Gray;
   label.Padding=new Padding(Px(8),0,Px(5),0);label.Margin=new Padding(1,0,1,Px(5));
   label.Cursor=Cursors.Hand;label.Click+=(o,e)=>Safe(()=>EditEntry(x));tips.SetToolTip(label,x.Display);
   int h=TextRenderer.MeasureText(label.Text,Font,new Size(Math.Max(Px(165),pages.Width-Px(58)),4000),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height;
   AddCard(label,Math.Max(42,(int)Math.Ceiling(h/dpi)+21));
   check.CheckedChanged+=(o,e)=>{Snapshot();x.Enabled=check.Checked;SyncQueue();};
   grip.MouseUp+=(o,e)=>{
    if(e.Button!=MouseButtons.Left)return;
    var pt=cards.PointToClient(grip.PointToScreen(e.Location));int j=0;
    foreach(var item in queue){if(item.Rank!=0)break;var row=cards.GetControlFromPosition(0,j*2);var txt=cards.GetControlFromPosition(0,j*2+1);
     if(pt.Y>=row.Top&&pt.Y<=txt.Bottom+Px(5)){MoveEntry(x,j);break;}j++;}
   };
  }
  cards.ResumeLayout(true);scroller.AutoScrollPosition=new Point(0,scroll);
 }
 static string Enc(string s){return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));}
 static string Dec(string s){return Encoding.UTF8.GetString(Convert.FromBase64String(s));}
 string[] SerializeSet(){
  return new[]{"AVSET2"}.Concat(queue.Select(x=>x.Rank+"|"+(x.Enabled?"1":"0")+"|"+Enc(x.Surface==null?x.Text:SurfaceKey(x.Surface)))).ToArray();
 }
 List<Entry> DecodeSet(string[] lines){
  Require(lines.Length>0&&lines.Length<=201&&lines[0]=="AVSET2","Neplatná sada AV Tools.");
  var result=new List<Entry>();
  foreach(string l in lines.Skip(1)){
   var parts=l.Split('|');Require(parts.Length==3&&Regex.IsMatch(parts[0],"^[012]$")&&Regex.IsMatch(parts[1],"^[01]$"),"Poškozená sada.");
   var x=new Entry{Rank=int.Parse(parts[0]),Enabled=parts[1]=="1"};string v=Dec(parts[2]);
   Require(v.Length>0&&v.Length<=4096&&!Regex.IsMatch(v,@"[\[\]<>$\x00]"),"Neplatný obsah sady.");
   if(x.Rank==2){Require(!result.Any(z=>z.Rank==2),"Dvě souhrnné drsnosti.");x.Surface=v.Split('|');UnpackFinish(x.Surface);}
   else x.Text=v;
   result.Add(x);
  }
  return result.OrderBy(x=>x.Rank).ToList();
 }
 void Transfer(bool saveSet){
  using(FileDialog dialog=saveSet?(FileDialog)new SaveFileDialog():new OpenFileDialog()){
   dialog.Filter="Sada AV Tools (*.avset)|*.avset";dialog.DefaultExt="avset";dialog.RestoreDirectory=true;
   if(dialog.ShowDialog(this)!=DialogResult.OK)return;
   if(saveSet)File.WriteAllLines(dialog.FileName,SerializeSet());
   else{var next=DecodeSet(File.ReadAllLines(dialog.FileName));Snapshot();queue=next;SyncQueue();}
   Message(saveSet?"Sada je uložená.":"Načteno. Původní výběr obnovíš šipkou Zpět.");
  }
 }
 string Identity(){
  string path=doc.GetPathName();
  return (String.IsNullOrEmpty(path)?"session:"+title+":"+doc.GetHashCode():path)+"|"+sheet.GetName();
 }
 string CacheFile(string id){
  using(var sha=SHA256.Create())return Path.Combine(Path.GetDirectoryName(savedFile),"Sheets",BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(id)))+".avset");
 }
 void RememberSet(){
  var id=Identity();localSets[id]=CloneSet(queue);
  if(id.StartsWith("session:"))return;
  var file=CacheFile(id);Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllLines(file,SerializeSet());
 }
 void LoadSet(){
  undoQueue.Clear();queue.Clear();originalSurface=null;
  if(doc!=null){
   originalSurface=ReadSurface(doc,sheet);
   string key=Identity();List<Entry> prior;
   if(!localSets.TryGetValue(key,out prior)&&!key.StartsWith("session:")&&File.Exists(CacheFile(key))){
    try{prior=DecodeSet(File.ReadAllLines(CacheFile(key)));}catch(Exception){prior=null;}
   }
   if(prior!=null){
    string raw=String.Join("\n",prior.Where(x=>x.Enabled&&x.Surface==null).Select(x=>x.Text));
    var surf=prior.FirstOrDefault(x=>x.Enabled&&x.Surface!=null);
    string wrappedRaw=caps.Checked?Upper(raw):raw;
    if(SurfaceKey(originalSurface)==(surf==null?"":SurfaceKey(surf.Surface))){
     try{if(canon(Wrap(wrappedRaw,62))==initial||canon(Wrap(wrappedRaw))==initial)queue=CloneSet(prior);}catch(Exception){}
    }
   }
   if(queue.Count==0){
    foreach(var l in initial.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries))queue.Add(new Entry{Text=l});
    if(originalSurface!=null)queue.Add(new Entry{Surface=originalSurface,Rank=2});
   }
  }
  SyncQueue();changed=false;
 }
}
