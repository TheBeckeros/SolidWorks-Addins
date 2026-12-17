using System;
using System.Collections.Generic;
using System.Linq;
using SolidWorks.Interop.sldworks;
using FinishView=SolidWorks.Interop.sldworks.View;

public partial class AVPanel {
 const string FinishPrefix="AVTOOLS_Finish_";
 internal static SketchBlockInstance FinishBlock(FinishView view){
  var sketch=view.GetSketch();
  var all=sketch==null?null:sketch.GetSketchBlockInstances() as object[];
  if(all==null)return null;
  var blocks=all.Cast<SketchBlockInstance>().Where(i=>i.Definition.GetFeature().Name.StartsWith(FinishPrefix)).ToArray();
  Require(blocks.Length<=1,"Na listu je více bloků drsnosti AV. Zkontroluj kopie.");
  return blocks.FirstOrDefault();
 }
 static string[] ReadFinishBlock(SketchBlockInstance block){
  var def=block.Definition;
  var info=def.GetFeature().Name.Substring(FinishPrefix.Length).Split('_');
  var notes=((object[])def.GetNotes()).Cast<Note>().OrderBy(n=>((double[])n.GetExtent())[0]).Select(n=>n.GetText().Trim()).ToList();
  Require(notes.Remove("(")&&notes.Remove(")")&&notes.Count>0&&notes.Count.ToString()==info[1],"Zkontroluj poznámky v bloku drsností.");
  var row=notes[0].Split(' ').Concat(new[]{info[0]}).Concat(notes.Skip(1)).ToArray();
  UnpackFinish(row);return row;
 }
 static void DeleteFinishBlock(ModelDoc2 d,SketchBlockInstance block){
  if(block==null)return;
  Require(block.Definition.GetInstanceCount()==1,"Blok drsnosti má kopie. Nejdřív je odděl od původní definice.");
  d.ClearSelection2(true);
  Require(block.Definition.GetFeature().Select2(false,0)&&d.Extension.DeleteSelection2(0),"Blok drsností nelze odstranit.");
  d.ClearSelection2(true);
 }
 // SOLIDWORKS groups notes separately from surface finishes on drag.
 // Capture native display geometry before replacing the temporary symbols.
 static void BakeFinish(ModelDoc2 d,FinishView view,string[] row,double x,double y){
  d.GraphicsRedraw2();
  double scale=SheetScale(((DrawingDoc)d).IGetCurrentSheet());
  var manager=d.SketchManager;
  var segments=new List<SketchSegment>();
  var notes=new List<Note>();
  var symbols=new List<Annotation>();
  bool previous=manager.AddToDB;
  SketchBlockDefinition block=null;
  try{
   // Lay out the block in sheet coordinates using native line and text bounds.
   var managed=ManagedFinish(view).ToArray();
   double right=x, bracketLeft=x, top=y;
   int index=0;
   foreach(var a in managed.OrderBy(item=>item.GetName().StartsWith(SurfaceMark)?"":item.GetName())){

    if(a.GetSpecificAnnotation() is Note){notes.Add((Note)a.GetSpecificAnnotation());continue;}
    symbols.Add(a);
    var data=a.IGetDisplayData();
    Require(data!=null&&data.GetLineCount()>=2,"Není dostupná geometrie značky drsnosti.");
    // Display data may be relative to the symbol or to the sheet. Anchor
    // both representations at the lowest vertex before scaling sketch entities.
    var pos=(double[])a.GetPosition();
    var lines=Enumerable.Range(0,data.GetLineCount()).Select(i=>(double[])data.GetLineAtIndex(i)).ToArray();
    var tip=lines.SelectMany(l=>new[]{new[]{l[1],l[2]},new[]{l[4],l[5]}}).OrderBy(t=>t[1]).First();
    double dx=pos[0]-tip[0],dy=pos[1]-tip[1];
    double left=lines.Min(l=>Math.Min(l[1],l[4]))+dx;
    if(index==1||index==0&&row[2][0]=='1')bracketLeft=left;
    if(index>0){
     double gap=index==1?.008:.003;
     dx+=right+gap-left;
     if(index==1)bracketLeft=right+gap;
    }
    right=lines.Max(l=>Math.Max(l[1],l[4]))+dx;
    top=Math.Max(top,lines.Max(l=>Math.Max(l[2],l[5]))+dy);
    index++;
    manager.AddToDB=true;
    foreach(var line in lines)AddScaledEdgeLine(manager,segments,scale,line[1]+dx,line[2]+dy,line[4]+dx,line[5]+dy);
    if(((SFSymbol)a.GetSpecificAnnotation()).GetSymbol()==2){
     Require(data.GetArcCount()==1,"Chybí kružnice zákazu úběru.");
     var arc=(double[])data.GetArcAtIndex(0);
     double radius=Math.Sqrt(Math.Pow(arc[1]-arc[7],2)+Math.Pow(arc[2]-arc[8],2));
     Require(radius>0&&radius<.02,"Neplatný poloměr značky.");
     var circle=manager.CreateCircleByRadius((arc[7]+dx)/scale,(arc[8]+dy)/scale,0,radius/scale);
     Require(circle!=null,"Nelze vložit kružnici zákazu úběru.");
     segments.Add(circle);circle.Width=1;circle.Color=0;
    }
    manager.AddToDB=previous;
    for(int i=0;i<data.GetTextCount();i++){
     string label=data.GetTextAtIndex(i);
     if(String.IsNullOrWhiteSpace(label))continue;
     var p=(double[])data.GetTextPositionAtIndex(i);
     double height=data.GetTextHeightAtIndex(i)*.865;
     var n=InsertEdgeBlockNote(d,notes,label,p[0]+dx,p[1]+dy+height*1.17,height);
     var ann=n.IGetAnnotation();
     var style=ann.IGetTextFormat(0);
     style.TypeFaceName=a.IGetTextFormat(0).TypeFaceName;
     style.CharHeight=height;
     ann.ISetTextFormat(0,false,style);
     var bounds=(double[])n.GetExtent();
     right=Math.Max(right,bounds[3]);
    }
   }
   double heightMark=top-y;
   double sizeMark=heightMark*.85;
   double upper=y+heightMark*1.04;
   PutSurfaceBracket(d,view,SurfaceLeft,"(",bracketLeft-sizeMark*.65,upper,sizeMark);
   PutSurfaceBracket(d,view,SurfaceRight,")",right+.001,upper,sizeMark);
   foreach(var a in symbols)RemoveSurfaceAnnotation(d,a);
   var origin=notes[0].IGetTextPoint2();origin.ArrayData=new[]{x/scale,y/scale,0.0};
   d.ClearSelection2(true);
   foreach(var segment in segments)Require(segment.Select4(true,null),"Nelze vybrat čáry drsnosti.");
   foreach(var note in notes)Require(note.IGetAnnotation().Select3(true,null),"Nelze vybrat popis drsnosti.");
   block=manager.MakeSketchBlockFromSelected(origin);
   Require(block!=null&&block.GetNoteCount()==notes.Count&&block.GetInstanceCount()==1,"Nelze sestavit blok drsností.");
   string name=FinishPrefix+row[2]+"_"+(notes.Count-2)+"_"+Guid.NewGuid().ToString("N");
   block.GetFeature().Name=name;
   Require(block.GetFeature().Name.StartsWith(FinishPrefix),"Nelze pojmenovat blok drsnosti.");
  }catch{
   d.ClearSelection2(true);
   if(block!=null){
    if(block.GetFeature().Select2(false,0))d.Extension.DeleteSelection2(0);
   }else{
    foreach(var note in notes)RemoveEdgeAnnotation(d,note.IGetAnnotation());
    d.ClearSelection2(true);
    int count=0;foreach(var segment in segments)if(segment.Select4(true,null))count++;
    if(count>0)d.Extension.DeleteSelection2(0);
   }
   throw;
  }finally{manager.AddToDB=previous;d.ClearSelection2(true);}
 }
}
