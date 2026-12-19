param([int]$Seconds=60)
$ErrorActionPreference="Stop"
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public class ProbeWindow {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr FindWindow(string cls,string text);
 [DllImport("user32.dll")]public static extern bool PostMessage(IntPtr w,int msg,IntPtr p,IntPtr l);
 [DllImport("user32.dll")]public static extern uint GetWindowThreadProcessId(IntPtr w,out int pid);
}
"@
$exe=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\dist\ScreenTree.Engine.exe')).Path
$proc=Start-Process -FilePath $exe -ArgumentList '--probe-file' -WindowStyle Hidden -PassThru
Start-Sleep -Seconds 3
$w=[ProbeWindow]::FindWindow("ScreenTree.Probe","ScreenTree")
$owner=0
[void][ProbeWindow]::GetWindowThreadProcessId($w,[ref]$owner)
if($w -eq 0 -or $owner -ne $proc.Id){throw "Isolated recorder could not start"}
$proc.Refresh()
$cpu=$proc.TotalProcessorTime
$start=Get-Date
$points=@()
for($i=0;$i -lt $Seconds;$i+=2) {
  Start-Sleep -Seconds 2
  $proc.Refresh()
  if($proc.HasExited){throw "Unexpected collector exit"}
  $points+=$proc.WorkingSet64
}
$elapsed=((Get-Date)-$start).TotalSeconds
$spent=($proc.TotalProcessorTime-$cpu).TotalSeconds
$sample=[ordered]@{
  seconds=[math]::Round($elapsed,2)
  cpuMilliseconds=[math]::Round($spent*1000,2)
  oneCorePercent=[math]::Round($spent/$elapsed*100,4)
  workingSetMiB=[math]::Round(($points | Measure-Object -Average).Average/1MB,2)
  peakSampleMiB=[math]::Round(($points | Measure-Object -Maximum).Maximum/1MB,2)
  privateMiB=[math]::Round($proc.PrivateMemorySize64/1MB,2)
}
[void][ProbeWindow]::PostMessage($w,16,0,0)
if(!$proc.WaitForExit(8000)){throw "Test collector did not close"}
if ($proc.ExitCode -ne 0){throw "Test collector failed"}
$file=Join-Path $env:TEMP "ScreenTree-probe-$($proc.Id).db"
$sample['bytes']=(Get-Item -LiteralPath $file).Length
$sample['testDb']=$file
$sample|ConvertTo-Json
