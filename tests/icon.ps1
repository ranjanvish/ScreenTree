$ErrorActionPreference = "Stop"
Add-Type -AssemblyName PresentationCore,WindowsBase
$root=Split-Path -Parent $PSScriptRoot
$ico=Join-Path $root 'native\ScreenTree.ico'
$want=@(16,20,24,32,40,48,64,96,128,256)
$decoder=[Windows.Media.Imaging.IconBitmapDecoder]::new([Uri]::new($ico),[Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat,[Windows.Media.Imaging.BitmapCacheOption]::OnLoad)
if($decoder.Frames.Count -ne $want.Count){throw 'Incorrect Windows icon directory'}
foreach($size in $want){
    $frame=$decoder.Frames | Where-Object {$_.PixelWidth -eq $size -and $_.PixelHeight -eq $size}
    if(!$frame){throw "Missing $size px icon"}
    $data=[byte[]]::new($size*$size*4)
    $frame.CopyPixels($data,$size*4,0)
    if($data[3] -ne 0 -or $data[(($size/2)*$size+($size/2))*4+3] -lt 245){throw "Unexpected alpha $size px"}
}
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public class InstalledMark {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern uint PrivateExtractIcons(string path,int i,int width,int height,out IntPtr icon,out uint id,uint n,uint flags);
 [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
}
"@
foreach($file in @('dist\ScreenTree.exe','dist\ScreenTree.Dashboard.exe','dist\ScreenTree.Engine.exe','dist\ScreenTree.Bridge.exe','dist\ScreenTree.Setup.exe')){
    $path=Join-Path $root $file
    foreach($n in $want){
      $h=[IntPtr]::Zero
      $imageId=[uint32]0
      $count=[InstalledMark]::PrivateExtractIcons($path,0,$n,$n,[ref]$h,[ref]$imageId,1,0)
      if($count -ne 1 -or $h -eq 0){throw "$file failed to load $n px"}
      [void][InstalledMark]::DestroyIcon($h)
    }
}
Write-Output 'PASS 10 ICO sizes and alpha, 50 shell extraction checks'
