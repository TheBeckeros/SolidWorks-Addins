param([ValidateSet('Build','Install','Remove','Check','Load')][string]$Mode='Install',[string]$SwDir)
$ErrorActionPreference='Stop'
if(![Environment]::Is64BitProcess){throw 'Use 64-bit Windows PowerShell'}
$id='{A48D4142-5B91-446F-9C6E-B032F0DBBE69}'
$prog='AvTools.SolidWorksAddin'
$com="Software\Classes\CLSID\$id"
$start="Software\SolidWorks\AddInsStartup\$id"
$machine="HKLM:\SOFTWARE\SolidWorks\AddIns\$id"
$cu=[Microsoft.Win32.Registry]::CurrentUser
$dll=Join-Path $PSScriptRoot 'AvTools.dll'
$uri=([uri]$dll).AbsoluteUri
function Set-AvMachine([bool]$remove){
 if((Test-Path $machine) -and (Get-Item $machine).GetValue('Title') -ne 'AV Tools'){throw 'GUID conflict'}
 if((Test-Path $machine) -eq (!$remove)){return}
 $arg='-NoProfile -ExecutionPolicy RemoteSigned -File "'+(Join-Path $PSScriptRoot 'Machine.ps1')+'"'
 if($remove){$arg+=' -Remove'}
 $p=Start-Process -FilePath "$PSHOME\powershell.exe" -Verb RunAs -ArgumentList $arg -WindowStyle Hidden -Wait -PassThru
 if($p.ExitCode -or (Test-Path $machine) -eq $remove){throw 'Registration failed'}
}
function Read-AvKey($path,$name=''){
 $k=$cu.OpenSubKey($path)
 if($k){try{return $k.GetValue($name)}finally{$k.Close()}}
}
function Write-AvKey($path,$values){
 $key=$cu.CreateSubKey($path)
 try{foreach($n in $values.Keys){$key.SetValue($n,$values[$n])}}finally{$key.Close()}
}
if($Mode -eq 'Remove'){
 if((Read-AvKey "$com\InprocServer32" CodeBase) -ne $uri){throw 'This folder is not registered.'}
 Set-AvMachine $true
 foreach($k in @($start,$com,"Software\Classes\$prog")){$cu.DeleteSubKeyTree($k,$false)}
 return
}
if($Mode -eq 'Load'){
 $sw=Get-Process SLDWORKS
 if(@($sw).Count -ne 1){throw 'Open one SOLIDWORKS instance.'}
 $lib=Join-Path (Split-Path $sw.Path) 'SolidWorks.Interop.sldworks.dll'
 [void][Reflection.Assembly]::LoadFrom($lib)
 Add-Type -ReferencedAssemblies $lib -TypeDefinition 'using SolidWorks.Interop.sldworks; using System.Runtime.InteropServices;public class AvBridge{public static int Load(string file){var sw=(SldWorks)Marshal.GetActiveObject("SldWorks.Application");var av=sw.GetAddInObject("AvTools.SolidWorksAddin"); if(av==null){int result=sw.LoadAddIn(file);av=sw.GetAddInObject("AvTools.SolidWorksAddin");if(av==null)throw new System.Exception("LoadAddIn: "+result);}av.GetType().InvokeMember("ShowPanel",System.Reflection.BindingFlags.InvokeMethod,null,av,null);return 0;}}'
 $result=[AvBridge]::Load($dll)
 Write-Output "LoadAddIn=$result"
 return
}
if($Mode -eq 'Install' -and (Test-Path $dll)){
 $name=[Reflection.AssemblyName]::GetAssemblyName($dll).FullName
 if($name -notlike 'AvTools, Version=*'){throw 'Invalid assembly'}
}elseif($Mode -ne 'Check'){
 if(!$SwDir){
 $live=@(Get-Process SLDWORKS -ErrorAction SilentlyContinue|Where-Object Path|ForEach-Object {Split-Path $_.Path}|Sort-Object -Unique)
 if($live.Count -gt 1){throw 'Specify -SwDir for one SOLIDWORKS version.'}
 if($live.Count){$SwDir=$live[0]}else{
 $SwDir=Get-ChildItem HKLM:\SOFTWARE\SolidWorks |Where-Object PSChildName -Match '^SOLIDWORKS 20\d\d$'|Sort-Object PSChildName -Descending|ForEach-Object {Get-ItemPropertyValue "$($_.PSPath)\Setup" 'SolidWorks Folder' -ErrorAction SilentlyContinue}|Where-Object {$_ -and (Test-Path (Join-Path $_ 'SolidWorks.Interop.sldworks.dll'))}|Select-Object -First 1
 }}
 if(!$SwDir){throw 'SOLIDWORKS installation missing'}
 $refs=foreach($lib in 'sldworks','swpublished'){
 $f=Join-Path $SwDir "SolidWorks.Interop.$lib.dll"
 if(!(Test-Path $f)){throw $f}
 "/link:$f"
 }
 $out=Join-Path $PSScriptRoot ('build-'+[guid]::NewGuid())
 New-Item -Type Directory -Path $out|Out-Null
 try{
 $temp=Join-Path $out 'AvTools.dll'
 & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library /platform:x64 /optimize+ /codepage:65001 "/out:$temp" @refs "$PSScriptRoot\Panel.cs" "$PSScriptRoot\SolidWorksAddin.cs"
 if($LASTEXITCODE){throw 'Build failed. Previous DLL unchanged.'}
 $name=[Reflection.AssemblyName]::GetAssemblyName($temp).FullName
 Copy-Item -LiteralPath $temp -Destination $dll -Force
 Write-Output "$name | $SwDir"
 }finally{if(Test-Path $temp){Remove-Item -LiteralPath $temp};[IO.Directory]::Delete($out)}
 if($Mode -eq 'Build'){return}
}
if($Mode -eq 'Install'){
 Set-AvMachine $false
 Write-AvKey $com @{''=$prog}
 Write-AvKey "$com\InprocServer32" @{''='mscoree.dll';Class=$prog;Assembly=$name;RuntimeVersion='v4.0.30319';ThreadingModel='Both';CodeBase=$uri}
 Write-AvKey "$com\ProgID" @{''=$prog}
 Write-AvKey "Software\Classes\$prog" @{''='AV Tools'}
 Write-AvKey "Software\Classes\$prog\CLSID" @{''=$id}
 Write-AvKey $start @{''=1}
}
if(!(Test-Path $machine) -or (Read-AvKey $start) -ne 1 -or (Read-AvKey "$com\InprocServer32" CodeBase) -ne $uri -or !(Test-Path $dll)){throw 'Registration incomplete'}
Write-Output "AV Tools | startup ON | $dll"
