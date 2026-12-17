using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

internal static class HelpWindow {
 // Title, introduction, four term / explanation pairs, worked example.
 internal static readonly Dictionary<string,string[]> Guides=new Dictionary<string,string[]>{
 {"Hrany a drsnost",new[]{
 "Jak předepsat povrch a hrany","Nejdřív urči, na které plochy požadavek platí. Pak zvol parametr a povolený způsob výroby.",
 "Ra a Rz","Ra popisuje průměrnou absolutní odchylku profilu, Rz jeho výšku. Hodnoty v µm nelze převádět pevným poměrem.",
 "Úběr materiálu","Příčka vyžaduje odebrání materiálu. Kroužek ho zakazuje. Bez těchto doplňků může výrobce způsob zvolit.",
 "Místní výjimky","Společný požadavek dej na list. Každou odlišnou plochu označ přímo v pohledu, aby ji šlo najít při kontrole.",
 "Hrany","Na vnější hraně znamená − úbytek a + přípustný přebytek. Potřebuješ přesný rádius nebo sražení? Zakótuj jeho tvar.",
 "Na odlitku označ dosedací plochu místně Ra 1,6 µm s povinným úběrem. Ostatní plochy mohou zůstat lité."}},
 {"Plech",new[]{
 "Výpalek a jakost řezu","Rozliš rozměr dílu, sklon řezné plochy a její strukturu. Každý požadavek se kontroluje zvlášť.",
 "Polotovar","Uveď materiál, tloušťku t, počet kusů a metodu. U ohýbaného dílu rozliš rozvin a konečný stav.",
 "Rozsah u","Šířka pásma pro profil řezu v předepsaném směru. Menší odchylka pomáhá při sesazení hran před svařováním.",
 "Rozsah Rz5","Průměr pěti výšek profilu na řezné ploše. Číslo rozsahu není hodnota v µm. Mez závisí na tloušťce plechu.",
 "Kód jakosti","Pořadí v kódu ISO 9013 je u, Rz5 a rozměrová třída. Rozliš vnější obrys, otvory a plochy pro další obrábění.",
 "U plazmou řezaného plechu tloušťky 5 mm vymez jakost vnějšího obrysu. Pro otvor určený k vyvrtání předepiš přídavek zvlášť."}},
 {"Obrábění",new[]{
 "Slepý závit a hloubka otvoru","Konstrukci ověř podle délky použitelného závitu. Šroub se nesmí opřít o dno dřív, než spoj sevře.",
 "Průměr a stoupání","D je jmenovitý průměr závitu. P je osová vzdálenost sousedních profilů. Předvrtání má vlastní menší průměr.",
 "Třída tolerance","U vnitřního závitu zkontroluj třídu vůči šroubu. Povlak může zmenšit vůli a zhoršit montáž.",
 "Plný profil L","Počítej jen s úplně vytvořenými závity. Za nimi nech místo pro náběh závitníku a odvod třísek.",
 "Hloubka H","Rozliš válcovou část předvrtání a špičku vrtáku. Zkontroluj zbylou stěnu. Popis otvoru připoj k příslušnému prvku.",
 "M10 × 1,5 – 6H označuje vnitřní závit o průměru 10 mm se stoupáním 1,5 mm. Délku plného profilu uveď samostatně."}},
 {"Svařence",new[]{
 "Svar, postup a kontrola","Vyznač polohu a velikost svaru i podmínky jeho přejímky.",
 "Rozměr svaru","U koutového svaru a označuje tloušťku hrdla a z délku odvěsny. Stejná číselná hodnota dá jiný průřez.",
 "Strana a délka","Ověř stranu šipky, druhou stranu a délku úseků. Zvlášť vyznač střídání, provedení po obvodu nebo při montáži.",
 "Proces a WPS","Číslo procesu určuje metodu. Konkrétní podmínky určuje postup svařování WPS. Uveď jeho označení a revizi.",
 "Přejímka","Rozliš tolerance hotového svařence, přípustné vady svaru a rozsah kontroly. Uveď, co se obrábí až po svaření.",
 "U pravoúhlého koutového svaru s rovnými odvěsnami 6 mm a plochým lícem vychází a ≈ 4,2 mm."}},
 {"Tepelné zpracování",new[]{
 "Tvrdost a hloubka vrstvy","Označ plochy a místa měření. Povrchová tvrdost sama hloubku vrstvy neprokáže.",
 "Kalení a popouštění","Zadej dolní i horní mez tvrdosti, stupnici a zkušební místa. Ověř dosažitelnost pro materiál a průřez.",
 "CHD, NHD, SHD","CHD se používá u cementace s kalením, NHD u nitridace a SHD u povrchového kalení. Každá hloubka má vlastní kritérium.",
 "Hloubka vrstvy","Na řezu se hodnotí průběh tvrdosti od povrchu k jádru. Mezní tvrdost a zkušební postup určují místo odečtu.",
 "Konečný stav","Označ chráněné plochy i přechody. Broušení vrstvu ztenčí, proto uveď, ve kterém stavu se měří.",
 "U cementovaného čepu označ funkční průměr a předepsanou hloubku CHD po broušení. Čela s odlišným požadavkem vyznač zvlášť."}},
 {"Geometrie",new[]{
 "Toleranční pole a základny","Začni funkcí dílu. Podle ní vyber kontrolovaný prvek, druh odchylky a způsob ustavení při měření.",
 "Charakteristika","Rovinnost omezuje tvar jedné plochy. Rovnoběžnost navíc určuje orientaci vůči základně.",
 "Toleranční pole","Číselná hodnota vymezuje šířku pole. Značka Ø před hodnotou určuje průměr válcového pole tam, kde je takové pole požadováno.",
 "Základny","Označ skutečné prvky pro ustavení. Pořadí A, B, C určuje jejich přednost. U samostatné tolerance tvaru základna obvykle chybí.",
 "Rámeček","Připoj odkaz ke správné ploše nebo kótě prvku. Modifikátor materiálové podmínky použij jen po ověření funkce a kontroly.",
 "Rovnoběžnost 0,1 vůči A vyžaduje, aby celá kontrolovaná plocha ležela mezi dvěma rovinami vzdálenými 0,1 mm a rovnoběžnými s A."}},
 {"Obecné",new[]{
 "Co platí pro celý výkres","Obecný předpis pokrývá vymezenou skupinu prvků. Kritické funkční rozměry toleruj přímo u kóty.",
 "Rozměrové tolerance","Uveď vydání normy, třídu a rozsah. Přípustnou odchylku urči podle jmenovitého rozměru a příslušné tabulky.",
 "Starší výkresy","Při změně vydání ISO 2768 ověř rozsah i meze. Historický předpis ponech, pokud ho vyžaduje zakázka.",
 "Geometrie","Rozměrová tolerance sama nevymezí každou odchylku tvaru. Pro obecný profil určuj rozsah, rámeček a potřebné základny.",
 "Výjimky","Předpis pro celý list patří do razítka. Místní výjimky vyznač v pohledu. Ověř jednotky, stav po výrobě a návaznost na model.",
 "Samostatná kóta 50 ± 0,2 mm připouští 49,8 až 50,2 mm. Tato mez vychází přímo z kóty, nikoli z obecné třídy."}},
 {"Povrchy",new[]{
 "Povlak a funkční rozměry","Vymez ošetřené i chráněné plochy. Zkontroluj, jak vrstva změní vůle, otvory a dosedací plochy.",
 "Systém vrstev","Předepiš přípravu podkladu, vhodný systém pro dané prostředí a způsob kontroly po vytvrzení.",
 "Tloušťka","U práškového laku zadej meze. NDFT vyjadřuje jmenovitou tloušťku suchého nátěru. Ujasni, zda požadavek platí pro jedinou vrstvu nebo celý systém.",
 "Barva a vzhled","Odstín RAL doplň leskem a strukturou. Stejný odstín může na hladké a strukturované ploše vypadat odlišně.",
 "Maskování","Přesně označ závity, uložení a kontaktní místa bez povlaku. Urči, které rozměry se kontrolují po dokončení.",
 "Vrstva 60 µm na každé ze dvou protilehlých vnějších ploch zvětší celkovou šířku o 0,12 mm, pokud se rozměr podkladu nezmění."}},
 {"Odlitky",new[]{
 "Odlitek a obráběcí přídavky","Rozliš tvar surového odlitku a konečný díl. I při mezní odchylce musí na obráběné ploše zbýt dost materiálu.",
 "DCTG","Stupeň rozměrových tolerancí odlitku. Konkrétní mez závisí také na jmenovitém rozměru.",
 "GCTG","Stupeň geometrických tolerancí. Ujasni, které tvarové a orientační odchylky pro daný odlitek pokrývá.",
 "RMAG","Stupeň přídavku pro obrábění. Přídavek na jednu plochu stanov s ohledem na technologii a velikost odlitku.",
 "Výroba a kontrola","Označ obráběné plochy, dělení formy a požadavky na čištění. U vad určuj místo, způsob kontroly a přejímací kritéria.",
 "Přídavek 3 mm na každé ze dvou protilehlých vnějších ploch znamená 6 mm navíc před obráběním. Tolerance posuď samostatně."}},
 {"Montáž a kontrola",new[]{
 "Montážní předpis a přejímka","Ke každé pozici přiřaď úkon, měřitelný výsledek a způsob kontroly.",
 "Utahování","Urči spoj, moment a postup včetně stavu mazání. Změna tření mění předpětí i při stejném momentu.",
 "Mazání a zajištění","Uveď typ přípravku, místo a způsob použití. Prověř slučitelnost s těsněním a podmínky vytvrzení.",
 "Kontrola a funkce","Přiřaď kontrolovaným znakům mezní hodnoty, měřidla a záznam. U funkční zkoušky definuj stav sestavy a kritérium přijetí.",
 "Značení a balení","Urči místo pro číslo a revizi dílu. Funkční plochy chraň při dopravě před nárazem, korozí a nečistotami.",
 "U spoje na pozici 4 odkaž na schválený montážní postup. Do protokolu zapiš skutečný moment, číslo sestavy a výsledek kontroly."}},
 {"Razítko",new[]{
 "Identifikace a platnost výkresu","Zkontroluj, že výroba dostane správný díl, správnou revizi a jednoznačné údaje pro danou zakázku.",
 "Identifikace","Název popisuje díl. Číslo identifikuje dokument, revize jeho vydání. Druh dokumentu rozlišuje například výkres dílu a sestavy.",
 "Sestava a množství","Projekt a číslo sestavy určují použití. Ks na sestavu udává potřebu pro jeden celek. Celkový počet výrobní dávky se zadává zvlášť.",
 "Výroba","Uveď polotovar a platné všeobecné tolerance. Ověř materiál, hmotnost, povrch a jednotky proti modelu. Přepsání propojeného pole může zrušit jeho vazbu.",
 "Schválení","Vyhotovil označuje autora. Schválil a datum doplň až po skutečném schválení. Před vydáním ověř číslo kusovníku a jazyk dokumentace.",
 "Dva čepy na sestavu a série deseti sestav znamenají 20 čepů. V poli Ks na sestavu zůstane číslo 2."}}
 };

 internal static void Open(IWin32Window owner,string category){
  var area=Screen.FromHandle(owner.Handle).WorkingArea;
  using(var w=Create(category,area.Size))w.ShowDialog(owner);
 }
 internal static Form Create(string category,Size available,float factor=0){
  var data=Guides[category];
  var win=new Form{Text="AV Tools   /   "+category,StartPosition=FormStartPosition.CenterParent,
   AutoScaleMode=AutoScaleMode.None,BackColor=Color.White,ShowInTaskbar=false,MinimizeBox=false};
  float scale=factor;
  if(scale<=0)using(var graphics=win.CreateGraphics())scale=graphics.DpiX/96f;
  Func<int,int> px=v=>(int)Math.Round(v*scale);
  Color dark=Color.FromArgb(25,48,69), muted=Color.FromArgb(60,79,98),accent=Color.FromArgb(0,98,161);
  var fonts=new List<Font>();
  Func<float,bool,Font> face=(size,bold)=>{
   var f=new Font("Segoe UI",size*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
   fonts.Add(f);return f;
  };
  var font=face(14,false);var strong=face(14,true);var small=face(13,true);
  win.Font=font;win.Disposed+=(s,e)=>fonts.ForEach(f=>f.Dispose());
  var scroll=new Panel{AutoScroll=true,Dock=DockStyle.Fill};
  var page=new Panel{BackColor=Color.White};
  scroll.Controls.Add(page);
  var footer=new Panel{Dock=DockStyle.Bottom,Height=px(52),BackColor=Color.FromArgb(244,247,250)};
  win.Controls.Add(scroll);win.Controls.Add(footer);
  var done=new Button{Text="Zavřít",DialogResult=DialogResult.Cancel,Width=px(96),Height=px(32),Top=px(10),
   FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=accent};
  done.FlatAppearance.BorderSize=0;footer.Controls.Add(done);win.CancelButton=done;
  var links=new ContextMenuStrip{Font=font};win.Disposed+=(s,e)=>links.Dispose();
  var seen=new HashSet<string>();
  foreach(var r in Recipe.All().Where(x=>x.Category==category)){
   string source=FieldHelp.Source(r.Name,"");
   if(String.IsNullOrEmpty(source))continue;
   var lines=source.Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
   for(int i=1;i<lines.Length;i++){
    string url=lines[i];
    if(!url.StartsWith("https://www.iso.org/standard/")||!seen.Add(url))continue;
    links.Items.Add(lines[i-1],null,(sender,args)=>{
     try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});}
     catch(Exception error){MessageBox.Show(win,error.Message);}
    });
   }
  }
  var sources=new Button{Text="Normy ISO  ▴",FlatStyle=FlatStyle.Flat,ForeColor=accent,Left=px(14),Top=px(9),Width=px(122),Height=px(34),Visible=seen.Count>0};
  sources.FlatAppearance.BorderSize=0;sources.Click+=(s,e)=>links.Show(sources,Point.Empty,ToolStripDropDownDirection.AboveRight);
  footer.Controls.Add(sources);
  footer.Resize+=(s,e)=>done.Left=footer.Width-px(24)-done.Width;
  Func<string,Font,Color,Label> add=(t,f,c)=>{
    var l=new Label{Text=t,ForeColor=c,Font=f,UseMnemonic=false,BackColor=Color.Transparent,AutoSize=false};
    page.Controls.Add(l);return l;
  };
  var tag=add(category.ToUpperInvariant(),small,accent);
  var title=add(data[0],face(23,true),dark);
  var lead=add(data[1],font,muted);
  var art=new GuideDrawing(category){AccessibleName=data[0],BackColor=Color.FromArgb(242,247,251)};
  page.Controls.Add(art);
  var keys=new Label[4];var vals=new Label[4];var rules=new Panel[4];
  for(int i=0;i<4;i++){
   keys[i]=add(data[2+i*2],strong,dark);vals[i]=add(data[3+i*2],font,muted);
   rules[i]=new Panel{BackColor=Color.FromArgb(220,229,237)};page.Controls.Add(rules[i]);
  }
  var example=add("Příklad",strong,accent);var sample=add(data[10],font,dark);
  var stripe=new Panel{BackColor=accent};page.Controls.Add(stripe);
  bool busy=false;
  Action arrange=()=>{
   if(busy)return;
   busy=true;page.SuspendLayout();
   try{
    int width=Math.Min(px(940),Math.Max(200,scroll.Width-SystemInformation.VerticalScrollBarWidth-2));
    int left=px(24),w=width-2*left,y=px(15);
    Func<Label,int,int,int,int> place=(l,x,top,space)=>{
     int h=TextRenderer.MeasureText(l.Text,l.Font,new Size(Math.Max(1,space-px(3)),10000),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl).Height+px(3);
     l.SetBounds(x,top,space,h);return h;
    };
    y+=place(tag,left,y,w)+px(1);y+=place(title,left,y,w)+px(3);y+=place(lead,left,y,w)+px(10);
    bool compact=available.Height<px(755);
    int hArt=Math.Min(px(compact?168:186),(int)(w*.28));
    art.SetBounds(left,y,w,hArt);y+=hArt+px(6);
    int col=px(161);
    for(int i=0;i<4;i++){
     y+=px(compact?6:8);
     if(w<px(535)){y+=place(keys[i],left,y,w);y+=place(vals[i],left,y,w);}
     else y+=Math.Max(place(keys[i],left,y,col-px(8)),place(vals[i],left+col,y,w-col));
     y+=px(compact?6:8);rules[i].SetBounds(left,y,w,1);
    }
    y+=px(compact?11:15);int start=y;
    y+=place(example,left+px(14),y,w-px(16));y+=place(sample,left+px(14),y,w-px(16));
    stripe.SetBounds(left,start,px(3),y-start);
    page.Size=new Size(width,y+px(19));
    page.Left=Math.Max(0,(scroll.ClientSize.Width-width)/2);
   }finally{page.ResumeLayout();busy=false;}
  };
  scroll.SizeChanged+=(s,e)=>arrange();
  win.ClientSize=new Size(Math.Min(px(844),available.Width-px(40)),Math.Min(px(810),available.Height-px(68)));
  arrange();win.ClientSize=new Size(win.ClientSize.Width,Math.Min(page.Height+footer.Height+2,available.Height-px(68)));
  win.MinimumSize=new Size(Math.Min(win.Width,px(545)),Math.Min(win.Height,px(420)));
  win.Shown+=(s,e)=>{arrange();scroll.Focus();};
  return win;
 }
}

internal sealed class GuideDrawing:Control {
 readonly string category;
 internal GuideDrawing(string name){category=name;DoubleBuffered=true;ResizeRedraw=true;}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  float z=Math.Min(Width/740f,Height/180f);
  if(z<=0)return;
  g.TranslateTransform((Width-740*z)/2,(Height-180*z)/2);g.ScaleTransform(z,z);
  using(var ink=new Pen(Color.FromArgb(38,63,86),2))
  using(var guide=new Pen(Color.FromArgb(118,143,161),1.2f){DashStyle=DashStyle.Dash})
  using(var blue=new Pen(Color.FromArgb(0,108,177),2.6f))
  using(var hot=new Pen(Color.FromArgb(183,67,13),1.6f))
  using(var fill=new HatchBrush(HatchStyle.ForwardDiagonal,Color.FromArgb(169,193,210),Color.FromArgb(227,237,245)))
  using(var regular=new Font("Segoe UI",14,GraphicsUnit.Pixel))
  using(var bold=new Font("Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
  using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
   Action<string,int,int> label=(s,x,y)=>g.DrawString(s,regular,ink.Brush,new PointF(x,y),center);
   Action<string,int,int> key=(s,x,y)=>g.DrawString(s,bold,blue.Brush,new PointF(x,y),center);
   Action<int,int,int,int> box=(x,y,w,h)=>{g.FillRectangle(fill,x,y,w,h);g.DrawRectangle(ink,x,y,w,h);};
   Action<int,int,int,int> arrow=(x,y,a,b)=>{using(var pen=(Pen)hot.Clone()){using(var cap=new AdjustableArrowCap(3.2f,4.7f)){pen.CustomEndCap=cap;g.DrawLine(pen,x,y,a,b);}}};
   Action<int,int,int,int> dim=(x,y,a,b)=>{arrow(x,y,a,b);arrow(a,b,x,y);};
   switch(category){
    case "Hrany a drsnost":
     using(var mark=new Pen(ink.Color,1.12f)){
      for(int i=0;i<3;i++){
       int x=125+245*i;
       if(i>0)g.DrawLine(guide,x-123,25,x-123,154);
       AVPanel.DrawProcessMark(g,mark,x-54,20,3.05f,i);
       key(new[]{"Způsob volný","Úběr povinný","Úběr zakázán"}[i],x,132);
       label(new[]{"Rozhoduje výsledek","Např. broušení","Např. litá plocha"}[i],x,154);
      }
     }break;
    case "Plech":
     var plate=new[]{new Point(95,29),new Point(245,29),new Point(279,132),new Point(95,132)};
     g.FillPolygon(fill,plate);g.DrawPolygon(ink,plate);g.DrawLine(blue,plate[1],plate[2]);
     g.DrawLine(guide,245,18,245,162);g.DrawLine(guide,279,18,279,162);
     dim(245,148,279,148);key("u",296,147);
     g.DrawLine(guide,48,29,95,29);g.DrawLine(guide,48,132,95,132);
     dim(65,29,65,132);key("t",45,81);key("Řez plechem",168,154);
     g.DrawLine(guide,345,20,345,160);
     label("Profil podél řezné plochy",536,26);
     g.DrawLine(guide,382,82,692,82);
     for(int i=0;i<=5;i++){
      int x=382+62*i;g.DrawLine(guide,x,45,x,121);
      if(i==5)break;
      g.DrawLines(blue,new[]{new Point(x,82),new Point(x+10,52+i*2),new Point(x+22,105+i*2),new Point(x+37,69),new Point(x+47,98),new Point(x+62,82)});
      label((i+1).ToString(),x+31,127);
     }
     key("Rz5  ·  pět dílčích délek",537,155);break;
    case "Obrábění":
     box(83,42,281,120);
     using(var cut=new SolidBrush(BackColor))g.FillPolygon(cut,new[]{new Point(180,39),new Point(270,39),new Point(270,125),new Point(225,149),new Point(180,125)});
     for(int i=0;i<2;i++){
      int x=i==0?180:270;
      for(int y=42;y<106;y+=16)g.DrawLines(blue,new[]{new Point(x,y),new Point(x+(i==0?-12:12),y+8),new Point(x,y+16)});
      g.DrawLine(ink,x,106,x,125);g.DrawLine(ink,x,125,225,149);
     }
     g.DrawLine(guide,168,18,168,50);g.DrawLine(guide,282,18,282,50);
     dim(168,25,282,25);key("D",225,12);
     dim(143,42,143,106);dim(325,42,325,125);dim(290,50,290,66);
     key("P",304,58);key("L",123,74);key("H",344,88);
     for(int i=0;i<4;i++){key("DPLH"[i].ToString(),435,37+35*i);label(new[]{"Jmenovitý průměr","Stoupání závitu","Délka plného profilu","Válcová část předvrtání"}[i],571,37+35*i);}break;
    case "Svařence":
     box(44,119,259,22);box(125,17,25,102);
     var tri=new[]{new Point(150,119),new Point(150,46),new Point(223,119)};
     g.FillPolygon(Brushes.LightSteelBlue,tri);g.DrawPolygon(blue,tri);
     dim(150,119,186,82);key("a",161,88);
     g.DrawLine(guide,150,122,150,165);g.DrawLine(guide,223,122,223,165);
     dim(150,154,223,154);key("z",242,154);
     key("Koutový svar",514,33);label("a   tloušťka hrdla       z   odvěsna",514,62);
     for(int i=0;i<3;i++)g.DrawLine(blue,368+i*104,110,448+i*104,110);
     label("Přerušovaný svar při pohledu shora",514,139);break;
    case "Tepelné zpracování":
     box(45,68,227,75);g.FillRectangle(Brushes.LightSteelBlue,45,34,227,34);g.DrawRectangle(blue,45,34,227,34);
     dim(297,34,297,68);key("Zpevněná vrstva",158,51);label("Jádro",158,106);
     g.DrawLines(ink,new[]{new Point(410,30),new Point(410,141),new Point(695,141)});
     g.DrawBezier(blue,410,40,550,40,550,124,690,124);
     g.DrawLine(guide,410,82,690,82);g.DrawLine(hot,550,82,550,141);g.FillEllipse(hot.Brush,546,78,8,8);
     key("Tvrdost",412,16);key("Hloubka",665,158);label("Mez",654,68);
     dim(410,154,550,154);label("Hloubka vrstvy",480,168);break;
    case "Povrchy":
     box(83,78,242,65);
     g.FillRectangle(Brushes.LightSteelBlue,83,48,242,30);g.DrawRectangle(blue,83,48,242,30);
     g.DrawLine(guide,327,48,377,48);g.DrawLine(guide,327,78,377,78);
     dim(361,48,361,78);key("60 µm",412,62);
     key("Podklad",204,111);key("Povlak",204,63);
     label("Povlak na dvou stranách",568,48);
     key("2 × 60 µm = 0,12 mm",568,83);
     label("Zvětšení vnějšího rozměru",568,116);break;
    case "Odlitky":
     box(141,40,206,95);g.FillRectangle(Brushes.LightSteelBlue,118,40,23,95);g.FillRectangle(Brushes.LightSteelBlue,347,40,23,95);
     g.DrawRectangle(blue,118,40,23,95);g.DrawRectangle(blue,347,40,23,95);
     dim(118,24,370,24);dim(141,151,347,151);
     foreach(int x in new[]{118,370})g.DrawLine(guide,x,18,x,40);
     foreach(int x in new[]{141,347})g.DrawLine(guide,x,136,x,157);
     key("Hotový díl",244,87);key("Přídavek na obou stranách",544,43);
     arrow(447,60,359,78);label("3 mm + 3 mm",544,98);
     key("Šířka větší o 6 mm",544,128);break;
    case "Geometrie":
     box(43,83,238,38);g.DrawLine(blue,43,122,281,122);
     g.FillPolygon(Brushes.SteelBlue,new[]{new Point(128,122),new Point(148,122),new Point(138,138)});
     g.DrawRectangle(ink,124,138,28,27);key("A",138,151);
     g.DrawRectangle(ink,354,36,269,51);g.DrawLine(ink,422,36,422,87);g.DrawLine(ink,545,36,545,87);
     g.DrawLine(blue,377,74,389,49);g.DrawLine(blue,387,74,399,49);
     key("0,1",483,61);key("A",584,61);g.DrawLine(ink,354,61,239,61);arrow(239,61,239,83);
     label("Znak",388,104);label("Tolerance",483,104);label("Základna",584,104);
     key("Rovnoběžnost vůči základně A",488,145);break;
    case "Obecné":
     key("Samostatně tolerovaná kóta   50 ± 0,2 mm",370,22);
     g.DrawLine(ink,63,100,677,100);g.FillRectangle(Brushes.LightSteelBlue,176,68,388,31);
     foreach(int x in new[]{176,370,564})g.DrawLine(x==370?guide:hot,x,52,x,111);
     key("49,8",176,126);key("50,0",370,126);key("50,2",564,126);
     label("Dolní mez",176,150);label("Jmenovitý rozměr",370,150);label("Horní mez",564,150);
     label("Dovolený interval",370,49);break;
    case "Razítko":
     string[] cells={"Název","Číslo výkresu","Revize","Čep vodicí","AV-042","B","Sestava","Ks na sestavu","Vyhotovil","AV-010","2","J. Novák"};
     for(int i=0;i<6;i++){
      int x=52+(i%3)*212,y=20+(i/3)*70,index=i%3+i/3*6;
      g.DrawRectangle(ink,x,y,212,70);label(cells[index],x+106,y+20);key(cells[index+3],x+106,y+45);
     }break;
    default:
     for(int i=0;i<3;i++){
      int x=20+244*i;
      g.DrawRectangle(blue,x,32,211,113);
      key(new[]{"1   Urči spoj","2   Proveď montáž","3   Zapiš výsledek"}[i],x+105,58);
      label(new[]{"Pozice 4","Předepsaný postup","Naměřený moment"}[i],x+105,92);
      label(new[]{"Číslo sestavy","Stav mazání","Číslo protokolu"}[i],x+105,116);
      if(i<2)arrow(x+215,88,x+240,88);
     }break;
   }
  }
 }
}

