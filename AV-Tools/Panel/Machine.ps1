param([switch]$Remove)
$ErrorActionPreference='Stop'
$key='HKLM:\SOFTWARE\SolidWorks\AddIns\{A48D4142-5B91-446F-9C6E-B032F0DBBE69}'
if(Test-Path -LiteralPath $key){
 if((Get-Item -LiteralPath $key).GetValue('Title') -ne 'AV Tools'){throw 'GUID conflict'}
 if($Remove){Remove-Item -LiteralPath $key -ErrorAction Stop}
} elseif(!$Remove){
 $k=New-Item -Path $key
 $k.Close()
 $k=[Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($key.Substring(6),$true)
 try{
 $k.SetValue('',0,[Microsoft.Win32.RegistryValueKind]::DWord)
 $k.SetValue('Title','AV Tools')
 $k.SetValue('Description','AV Tools | Drawing properties and engineering notes')
 }finally{$k.Close()}
}
