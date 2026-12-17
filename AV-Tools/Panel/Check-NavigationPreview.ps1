$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -Path 'C:/Program Files/SOLIDWORKS Corp/SOLIDWORKS/SolidWorks.Interop.sldworks.dll'
$root=$PSScriptRoot
$lib=[Reflection.Assembly]::LoadFrom((Join-Path $root 'AvTools-3.2.0.dll'))
$panel=$lib.GetType('AVPanel')
$constructor=$panel.GetConstructor([Reflection.BindingFlags]'Instance,NonPublic',$null,[type[]]@([SolidWorks.Interop.sldworks.SldWorks],[string],[single]),$null)
$instance=$constructor.Invoke([object[]]@($null,$root,[single]1))
try {
  function Controls-Of($parent){$parent;foreach($child in $parent.Controls){Controls-Of $child}}
  $controls=@(Controls-Of $instance)
  foreach($text in 'ČSN/ISO','Výběr','Generátor','Razítko','Oblíbené','Výkres','Modelování','Posun pravým tlačítkem','Obrátit směr zoomu kolečkem'){
    if($text -notin $controls.Text -and $text -notin $controls.AccessibleName){throw "Missing $text"}
  }
  $panel.GetMethod('ShowNavigation',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($instance,@())
  $nav=$controls | Where-Object Text -eq 'Posun pravým tlačítkem' | Select-Object -First 1
  $navParent=$nav.Parent.Parent
  Write-Output ("Controls=$($controls.Count); Navigation checkbox=$($nav.Checked); Navigation enabled in offline preview=$($nav.Enabled); Page=$($navParent.AccessibleName)")
  $valid=$panel.GetMethod('ValidToleranceClass',[Reflection.BindingFlags]'Static,NonPublic')
  if(!$valid.Invoke($null,@('ISO 2768:2026, třída m')) -or $valid.Invoke($null,@('ISO 2768:2026, třída dd'))){throw 'Tolerance regression'}
} finally {$instance.Dispose()}


