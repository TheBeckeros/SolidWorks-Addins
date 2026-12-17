using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Windows.Forms;
using SolidWorks.Interop.sldworks;
public partial class AVPanel {
 string pdfHelper;
 static string PdfPython(){
  string path=Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),"Programs","Python","Python313","python.exe");
  if(File.Exists(path))return path;
  throw new InvalidOperationException("Pro export je potřeba Python 3.13 v uživatelské složce Programs a PyMuPDF.");
 }
 string PdfName(){
  var titleNotes=notes((object)(sheet.TitleBlock==null?null:sheet.TitleBlock.GetNotes()));
  string id=TitleValue(titleNotes,"Číslo"),rev=TitleValue(titleNotes,"Revize");
  if(String.IsNullOrWhiteSpace(id)||id.StartsWith("$"))id=Path.GetFileNameWithoutExtension(doc.GetPathName());
  if(String.IsNullOrWhiteSpace(id))id="Výkres";
  if(!String.IsNullOrWhiteSpace(rev)&&!rev.StartsWith("$"))id+=" - Rev "+rev;
  foreach(char c in Path.GetInvalidFileNameChars())id=id.Replace(c,'_');
  return id.TrimEnd(' ','.')+".pdf";
 }
 void ExportPdf(){
  Guard();
  if(Dirty()&&MessageBox.Show(this,"V panelu máš nepoužité změny. Exportovat aktuální výkres bez nich?","Export PDF",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  string folder=Path.GetDirectoryName(doc.GetPathName());
  string file=Path.Combine(folder??"",PdfName());
  if(String.IsNullOrEmpty(folder)||File.Exists(file)||(ModifierKeys&Keys.Shift)!=0){
   using(var dlg=new SaveFileDialog{Title="Export všech listů PDF",FileName=PdfName(),InitialDirectory=folder??"",Filter="PDF (*.pdf)|*.pdf",DefaultExt="pdf",OverwritePrompt=true}){
    if(dlg.ShowDialog(this)!=DialogResult.OK)return;
    file=dlg.FileName;
   }
  }
  Guard();
  Require(String.Equals(Path.GetExtension(file),".pdf",StringComparison.OrdinalIgnoreCase),"Vyber soubor PDF.");
  Message("Exportuji všechny listy a kontroluji obsah PDF…");status.Refresh();
  bool busy=UseWaitCursor;
  try{
   UseWaitCursor=true;
   int removed=WritePdf(file,File.Exists(file));
   Message((removed>0?"PDF bez školního nápisu":"PDF bez rozpoznaného nápisu")+"  •  "+file);
  }finally{UseWaitCursor=busy;}
 }
 int WritePdf(string file,bool replace){
  string python=PdfPython();
  Require(File.Exists(pdfHelper),"Chybí PdfExport.py v adresáři panelu.");
  string token=Guid.NewGuid().ToString("N");
  string raw=Path.Combine(Path.GetTempPath(),"AV-"+token+".pdf");
  string ready=Path.Combine(Path.GetDirectoryName(file),".AV-"+token+".pdf");
  try{
   int errors=0,warnings=0;
   var data=(ExportPdfData)sw.GetExportFileData(1);
   data.ViewPdfAfterSaving=false;
   Require(data.SetSheets(3,((DrawingDoc)doc).GetSheetNames()),"Výběr všech listů selhal.");
   int count=((DrawingDoc)doc).GetSheetCount();
   doc.ClearSelection2(true);
   bool saved=doc.Extension.SaveAs(raw,0,3,data,ref errors,ref warnings);
   Require(saved&&errors==0&&File.Exists(raw),"SOLIDWORKS neuložil PDF ("+errors+", "+warnings+").");
   var info=new ProcessStartInfo(python,"-I -X utf8 \""+pdfHelper+"\" \""+raw+"\" \""+ready+"\" "+count){
    UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,
    StandardErrorEncoding=Encoding.UTF8,StandardOutputEncoding=Encoding.UTF8};
   using(var proc=Process.Start(info)){
    var output=proc.StandardOutput.ReadToEndAsync();var error=proc.StandardError.ReadToEndAsync();
    if(!proc.WaitForExit(120000)){proc.Kill();proc.WaitForExit();throw new TimeoutException("Vypršel čas kontroly PDF.");}
    int removed=0;
    Require(proc.ExitCode==0&&File.Exists(ready)&&Int32.TryParse(output.Result.Trim(),out removed),"Kontrola PDF selhala. "+error.Result.Trim());
    if(replace)File.Replace(ready,file,null);else File.Move(ready,file);
    return removed;
   }
  }finally{foreach(string temp in new[]{raw,ready})try{File.Delete(temp);}catch(IOException){}}
 }
}


