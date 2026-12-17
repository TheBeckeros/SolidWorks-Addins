using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
public partial class AVPanel {
 sealed partial class Sketch {
  bool DrawMark(Graphics g,Pen p,Pen blue){
   var v=Args;
   if(RecipeName=="Rozměrové tolerance ISO 2768:2026"){
    using(var f=new Font("Segoe UI",13,GraphicsUnit.Pixel))
    using(var arrow=new Pen(blue.Color,1.1f)){
     arrow.CustomStartCap=new AdjustableArrowCap(4,6);arrow.CustomEndCap=new AdjustableArrowCap(4,6);
     g.FillRectangle(Brushes.LightSteelBlue,32,34,112,38);g.DrawRectangle(p,32,34,112,38);
     g.DrawLine(p,32,12,32,31);g.DrawLine(p,144,12,144,31);
     g.DrawLine(arrow,33,23,143,23);g.DrawString("50",f,Brushes.MidnightBlue,79,4);
     g.FillEllipse(Brushes.LightSteelBlue,179,15,54,54);g.DrawEllipse(p,179,15,54,54);
     g.DrawLine(arrow,187,61,225,23);g.DrawString("Ø24",f,Brushes.MidnightBlue,222,6);
    }
    return true;
   }
   if(RecipeName==NativeName||RecipeName==LocalName){DrawFinishRow(g,v);return true;}
   if(RecipeName=="Textura povrchu Ra nebo Rz"){
    // Illustrative profile on the left; the actual ISO 21920-1 mark shape
    // is rendered by the same helper as the native roughness previews.
    var profile=Enumerable.Range(0,51).Select(i=>new PointF(10+2*i,
     54+(float)(Math.Sin(i*2.7)*7+Math.Sin(i*.55)*3))).ToArray();
    g.DrawLines(blue,profile);
    using(var mean=new Pen(p.Color,1){DashStyle=DashStyle.Dash})g.DrawLine(mean,10,54,112,54);
    g.DrawLine(p,135,68,240,68);
    float scale=1.4f;
    float x=132,y=68-ProcessMarkHeight*scale;
    string value=(v[1]+" "+(String.IsNullOrEmpty(v[2])?"…":v[2])).Trim();
    using(var textFont=new Font("Segoe UI",13,GraphicsUnit.Pixel)){
     float textWidth=Math.Min(240-x-ProcessMarkArmX*scale,g.MeasureString(value,textFont).Width+5);
     float shelf=Math.Max(ProcessMarkMinimumShelf,textWidth/scale);
     DrawProcessMark(g,p,x,y,scale,0,shelf);
     using(var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
      g.DrawString(value,textFont,Brushes.MidnightBlue,new RectangleF(x+ProcessMarkArmX*scale+3,y+3,textWidth,20),format);
    }
    return true;
   }
   if(RecipeName=="Metoda svařování"){DrawProcess(g,v[0]);return true;}
   using(var font=new Font("Segoe UI",15,GraphicsUnit.Pixel))
   using(var small=new Font("Segoe UI",12,GraphicsUnit.Pixel))
   using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
   using(var arrow=new Pen(p.Color,1.5f)){
    arrow.CustomEndCap=new AdjustableArrowCap(3,6,true);
    switch(RecipeName){
     case LibraryName:
      if(v[2]=="Vybraný prvek"){g.DrawLine(blue,24,66,100,66);g.DrawLine(arrow,91,36,51,66);}
      g.DrawString(TypeIndex<0?"…":sampleSymbols[TypeIndex]+" "+v[1],font,Brushes.Black,new RectangleF(86,18,150,29),center);return true;
     case EdgeName:
      if(v[0]=="Vybraná hrana"){
       g.DrawLines(blue,new[]{new Point(22,60),new Point(74,60),new Point(74,81)});
       g.DrawLine(arrow,106,33,74,60);g.DrawLine(p,106,33,199,33);
       g.TranslateTransform(0,-15);
      }else{
       g.DrawLine(arrow,106,48,77,75);g.DrawLine(p,106,48,199,48);
       g.DrawString("ISO 13715",small,Brushes.DimGray,8,36);
      }
      g.DrawLines(p,new[]{new Point(114,17),new Point(114,43),new Point(188,43)});
      g.DrawString(v[1]+(v[2]==""?"…":v[2]),font,Brushes.Black,116,22);return true;
     case DatumName:
      g.DrawLine(blue,50,68,210,68);g.FillPolygon(Brushes.Black,new[]{new Point(122,68),new Point(138,68),new Point(130,56)});
      g.DrawLine(p,130,56,130,36);g.DrawRectangle(p,110,6,40,30);
      g.DrawString(v[0]==""?"…":v[0],font,Brushes.Black,new RectangleF(110,6,40,30),center);return true;
     case GtolName:
      string number=(v[2]=="⌀"?"Ø":"")+(v[1]==""?"…":v[1])+(v[3]=="Bez"?"":v[3]=="M"?" Ⓜ":" Ⓛ");
      var fields=new[]{number,v[4],v[5],v[6]}.Where(a=>a!="").ToArray();
      int x=54;g.DrawRectangle(p,x,20,30,30);
      g.TranslateTransform(x+15,35);DrawCharacteristic(g,blue,TypeIndex);g.TranslateTransform(-x-15,-35);x+=30;
      for(int i=0;i<fields.Length;i++){int w=i==0?81:29;g.DrawRectangle(p,x,20,w,30);g.DrawString(fields[i],font,Brushes.Black,new RectangleF(x,20,w,30),center);x+=w;}
      if(v[7]!="Volný rámeček"){g.DrawLine(p,54,35,27,35);g.DrawLine(arrow,27,35,27,72);g.DrawLine(blue,8,72,69,72);}return true;
     case WeldName:
      g.DrawLine(arrow,54,40,19,73);g.DrawLine(p,54,40,195,40);
      if(v[1]!="Oboustranně"){using(var dash=new Pen(p.Color,1){DashStyle=DashStyle.Dash})g.DrawLine(dash,54,45,195,45);}
      if(v[5]=="Ano")g.DrawEllipse(p,48,34,12,12);
      if(v[6]=="Ano"){g.DrawLine(p,54,40,54,7);g.FillPolygon(Brushes.Black,new[]{new Point(54,7),new Point(73,13),new Point(54,19)});}
      if(v[4]!=""){g.DrawLines(p,new[]{new Point(210,24),new Point(195,40),new Point(210,56)});g.DrawString(v[4],small,Brushes.Black,new RectangleF(201,29,59,22),center);}
      for(int k=0;k<2;k++){
       if(k==0&&v[1]=="Na opačné straně"||k==1&&v[1]=="Na straně šipky")continue;
       int y=k==0?40:v[1]=="Oboustranně"?40:45;
       int ty=k==0?18:y+1;
       g.DrawString(v[2],small,Brushes.Black,new RectangleF(56,ty,36,21),center);
       g.DrawString(v[3],small,Brushes.Black,new RectangleF(112,ty,81,21),center);
       var state=g.Save();g.TranslateTransform(93,y);g.ScaleTransform(1,k==0?-1:1);
       DrawWeld(g,blue,TypeIndex);g.Restore(state);
      }return true;
    }
   }return false;
  }
  static void DrawWeld(Graphics g,Pen p,int i){
   switch(i){
    case 0:g.DrawLines(p,new[]{new Point(0,0),new Point(0,17),new Point(17,0)});break;
    case 12:case 1:g.DrawLine(p,4,0,4,16);g.DrawLine(p,12,0,12,16);break;
    case 2:case 3:g.DrawLines(p,new[]{new Point(0,17),new Point(9,0),new Point(18,17)});break;
    case 4:case 5:g.DrawLine(p,8,0,8,9);g.DrawArc(p,i==4?0:8,9,16,14,i==4?180:180,i==4?180:90);break;
    case 6:case 10:g.DrawLine(p,0,0,0,17);g.DrawLine(p,0,0,16,17);break;
    case 13:case 14:case 7:case 8:if(i>=13)g.TranslateTransform(0,-8);g.DrawEllipse(p,0,0,16,16);if(i==8||i==14){g.DrawLine(p,-3,6,19,6);g.DrawLine(p,-3,10,19,10);}break;
    case 9:g.DrawRectangle(p,0,0,16,9);break;
    case 11:g.DrawArc(p,0,-8,16,16,0,180);break;
   }
  }
  static void DrawCharacteristic(Graphics g,Pen p,int i){
   switch(i){
    case 0:g.DrawLine(p,-10,0,10,0);break;
    case 1:g.DrawPolygon(p,new[]{new Point(-10,6),new Point(-5,-6),new Point(10,-6),new Point(5,6)});break;
    case 2:case 3:case 9:case 10:
     g.DrawEllipse(p,-8,-8,16,16);
     if(i==9){g.DrawLine(p,0,-11,0,11);g.DrawLine(p,-11,0,11,0);}
     if(i==10)g.DrawEllipse(p,-4,-4,8,8);
     if(i==3){g.DrawLine(p,-10,9,-6,-9);g.DrawLine(p,6,9,10,-9);}break;
    case 4:case 5:g.DrawArc(p,-9,-6,18,18,180,180);if(i==5)g.DrawLine(p,-9,3,9,3);break;
    case 6:g.DrawLine(p,-8,8,0,-8);g.DrawLine(p,0,8,8,-8);break;
    case 7:case 8:g.DrawLine(p,-9,7,9,7);g.DrawLine(p,i==7?0:-9,7,i==7?0:7,-8);break;
    case 11:g.DrawLine(p,-10,0,10,0);g.DrawLine(p,-7,-5,7,-5);g.DrawLine(p,-7,5,7,5);break;
    case 12:case 13:using(var a=new Pen(p.Color,2)){a.CustomEndCap=new AdjustableArrowCap(2,4);g.DrawLine(a,-8,8,4,-8);if(i==13){g.DrawLine(a,-2,8,10,-8);g.DrawLine(p,-8,8,-2,8);}}break;
    default:g.DrawString("?",SystemFonts.DefaultFont,Brushes.Black,-5,-8);break;
   }
  }
 }
}
