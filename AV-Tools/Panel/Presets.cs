using System;
using System.Linq;
using System.Windows.Forms;
public partial class AVPanel {
 static string ExampleValues(string label,string unit){
  if(label.StartsWith("Základna ")||label=="Označení základny")return "A;B;C;D;E;F";
  if(label=="Třída dle ISO 2768:2026")return "f;m;c;v";
  if(label=="Rozsah rozměrů velikosti a výjimky")return "jednotlivě netolerované rozměry velikosti;pouze obrobené prvky velikosti;mimo dodané díly";
  if(label.Contains("VÝJIMKY")||label.Contains("výjimky"))return "všechny jednotlivě netolerované prvky;obrobené plochy;mimo dodané díly";
  if(label.Contains("CHD")||label.Contains("SHD"))return "0,5;0,8;1;1,2;1,5;2";
  if(label.Contains("NHD"))return "0,1;0,2;0,3;0,4;0,5";
  if(label=="Odkaz na toleranční rámeček")return "označený v oblasti obecných předpisů;v detailu A";
  if(label.Contains("detail")||label.Contains("Detail")||label.Contains("Odkaz"))return "A;B;C;D";
  if(label.Contains("plochy")||label=="Plochy")return "A;A, B;označené šrafováním;dle detailu A";
  if(label.Contains("měřicí postup"))return "dle kontrolního plánu;dle technologického postupu";
  switch(label){
   case "rozměr":return "0,2;0,5;1;1,5;2";
   case "A/B":return "A;B";
   case "označení":return "A;B;C";
   case "plochy":return "A;B;dle detailu A";
   case "hodnota":return "0,4;0,8;1,6;3,2;6,3;12,5";
   case "Rozměr":return "a2;a3;a4;a5;a6;z3;z4;z5;z6;3;5";
   case "Hodnota nebo popis":return "3;4;5;6;8;10;12;16;20;25;30;40;50";
   case "Délka nebo úseky":return "20;30;40;50;80;100;3x20(15);4x30(20)";
   case "Proces / WPS":return "135;141;111;131;136;138;121;21";
   case "Tolerance":return "0,01;0,02;0,03;0,05;0,1;0,2;0,3;0,5";
   case "Mez odchylky":return "0,05;0,1;0,2;0,3;0,5;1";
   case "Zkušební místa":return "A;A, B;dle detailu A;označených na výkrese";
   case "Tvrdost a kontrola":return "dle kontrolního plánu;dle detailu A";
   case "Označení materiálu":return "S235JR;S355J2;DC01;1.4301;1.4404;EN AW-5754";
   case "Identifikace řezů":return "všechny;vnější obrys;vnitřní obrysy;dle detailu A";
   case "Výrobní stav a rozsah":return "po svaření;před obráběním;po rovnání;v konečném stavu";
   case "Identifikace svarů":return "S1;S1 až S3;označené v detailu A";
   case "Označení WPS a revize":return "WPS-01 rev. A;WPS-02 rev. B";
   case "Rozsah vizuální kontroly":return "100 %;dle plánu kontrol";
   case "Identifikace hran":return "A;B;vnější;vnitřní";
   case "RAL Classic":return "9005;9010;9016;7035;7016;5010;3020";
   case "Specifikace povrchu a předúpravy":return "technologického postupu;schváleného vzorku";
   case "Specifikace systému":return "dle nátěrového plánu;dle specifikace zákazníka";
   case "Kategorie prostředí":return "C1;C2;C3;C4;C5;CX";
   case "Označení otvorů":return "A;B;1 až 4;dle detailu A";
   case "Jmenovitý průměr":return "3;4;5;6;8;10;12;16;20;24";
   case "Stoupání":return "0,5;0,7;0,8;1;1,25;1,5;1,75;2;2,5;3";
   case "Třída vnitřního závitu":return "6H;5H;6G;7H";
   case "Rozměrový stupeň DCTG":return "6;7;8;9;10;11;12";
   case "Geometrický stupeň GCTG":return "2;3;4;5;6;7;8";
  }
  switch(unit){
   case "HRC":return "40;45;48;50;52;54;56;58;60;62;64";
   case "ks":return "1;2;4;6;8;10;12;16;20";
   case "µm":return label=="Hodnota"?"0,2;0,4;0,8;1,6;3,2;6,3;12,5;25;50":"40;60;80;100;120;160;200;240";
   case "mm":return "1;1,5;2;3;4;5;6;8;10;12;15;16;20;25;30;40;50";
   default:return "";
  }
 }
 Control SuggestInput(string label,string unit){
  var options=ExampleValues(label,unit);
  if(options=="")return new TextBox{MaxLength=150};
  var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDown,DropDownWidth=Px(320),MaxLength=150,MaxDropDownItems=9};
  c.Items.AddRange(options.Split(';'));
  tips.SetToolTip(c,"Vyber příklad nebo napiš vlastní hodnotu. Vhodnost ověř pro konkrétní díl.");
  return c;
 }
 static string Seed(Recipe r,int i){
  switch(r.Name){
   case "Rozměrové tolerance ISO 2768:2026":
    return i==0?"m":i==1?"jednotlivě netolerované rozměry velikosti":"";
   case LibraryName:return i==2?"Vybraný prvek":"";
   case NativeName:return i==0?"Ra":i==2?SingleFinish:"";
   case LocalName:return i==0?"Ra":"";
   case WeldName:return i==0?"Koutový":i==1?"Na straně šipky":i>=5?"Ne":"";
   case EdgeName:return i==0?"Vybraná hrana":i==1?"-":"";
   case GtolName:return i==2?"Bez ⌀":i==3?"Bez":i==7?"Na vybraný prvek":"";
  }
  return "";
 }
}
