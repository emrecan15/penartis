param([string]$Exe='src/penartis/bin/Release/net10.0-windows/penartis.exe',[int]$Cycles=0,[switch]$CheckCursor)
$ErrorActionPreference='Stop'
if(Get-Process penartis -ErrorAction SilentlyContinue){throw 'Exit Penartis before running desktop QA.'}
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class Probe {
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
[DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr module,int id);
[DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
[StructLayout(LayoutKind.Sequential)]
struct CursorInfo {public int Size,Flags; public IntPtr Cursor; public int X,Y;}
public static bool Crosshair(){
 var info=new CursorInfo {Size=Marshal.SizeOf(typeof(CursorInfo))};
 return GetCursorInfo(ref info) && info.Flags==1 && info.Cursor==LoadCursor(IntPtr.Zero,32515);
}
[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
[DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
public static bool Available(IntPtr h,uint mods,uint key) {
 if(!RegisterHotKey(h,31001,mods,key))return false;
 UnregisterHotKey(h,31001); return true;
}
public static bool Owned(IntPtr h,int pid){
 int owner;GetWindowThreadProcessId(h,out owner);return owner==pid;
}
[DllImport("user32.dll")] static extern bool EnumWindows(Callback callback,IntPtr obj);
delegate bool Callback(IntPtr hwnd, IntPtr obj);
[DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr hwnd,out int pid);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
[DllImport("user32.dll")] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int size);
public static bool CancelSave(int app){
bool found=false;
EnumWindows(delegate(IntPtr h,IntPtr unused){
int id;GetWindowThreadProcessId(h,out id);
if(id==app && IsWindowVisible(h)){
var name=new System.Text.StringBuilder(512);
GetClassName(h,name,512);
if(name.ToString()=="#32770"){found=true;PostMessage(h,16,0,0);}
}
return true;
},IntPtr.Zero);
return found;
}
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, [Out] int[] rect);
public static string Bar(IntPtr h) {
int[] r=new int[4];GetWindowRect(h,r);
return string.Join(",",r)+" center target "+WindowFromPoint(((long)(r[1]+r[3])/2<<32)+(r[0]+r[2])/2);
}
public static IntPtr Find(string title){return FindWindow(null,title);}

[DllImport("user32.dll")] public static extern IntPtr FindWindow(string cl,string title);
[DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(long pt);
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h,int msg,int w,int l);
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hwnd);
[DllImport("gdi32.dll")] public static extern int GetPixel(IntPtr dc,int x,int y);
[DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h,IntPtr dc);
}
"@
[void][Probe]::SetProcessDPIAware()
function Measure-Pixel {
$dc=[Probe]::GetDC(0)
$rgb=[Probe]::GetPixel($dc,300,300)
[void][Probe]::ReleaseDC(0,$dc)
"pixel {0:X6}, target {1}" -f $rgb,([Probe]::WindowFromPoint(1288490189100L))
}
function Send-Tool([char]$key) {
[void][Probe]::PostMessage($bar,0x312,[int]$key,0)
Start-Sleep -Milliseconds 250
}
$form=New-Object System.Windows.Forms.Form
$form.StartPosition='Manual'
$form.Bounds=New-Object System.Drawing.Rectangle(150,150,420,320)
$form.BackColor='White'
$form.TopMost=$true
$form.Show()
[System.Windows.Forms.Application]::DoEvents()
"form $($form.Handle)"
$env:PENARTIS_PROFILE='1'
$timer=[Diagnostics.Stopwatch]::StartNew()
$foreground=[Probe]::GetForegroundWindow()
$original=[Windows.Forms.Cursor]::Position
$p=Start-Process $Exe -WindowStyle Hidden -PassThru
try {
$env:PENARTIS_PROFILE=$null
do {
    Start-Sleep -Milliseconds 10
    $bar=[Probe]::Find('Penartis')
} until ([Probe]::IsWindowVisible($bar) -or $timer.ElapsedMilliseconds -gt 10000)
"visible toolbar ms $($timer.ElapsedMilliseconds)"
Start-Sleep -Milliseconds 600
"bar $bar"; [Probe]::Bar($bar)
if(![Probe]::Owned($bar,$p.Id)){throw 'Unexpected toolbar owner'}
"Ctrl+Z free in mouse mode $([Probe]::Available($form.Handle,2,90))"
"Alt+Shift+M registered $(-not [Probe]::Available($form.Handle,5,77))"
Measure-Pixel
if ($CheckCursor) {
    [void][Probe]::SetCursorPos(300,300)
    Start-Sleep -Milliseconds 150
}
Send-Tool P
if ($CheckCursor) {
    if (![Probe]::Crosshair()) {throw 'Stationary Pen activation failed.'}
    $rect=New-Object int[] 4
    [void][Probe]::GetWindowRect($bar,$rect)
    [void][Probe]::SetCursorPos(($rect[0]+25),($rect[1]+90))
    Start-Sleep -Milliseconds 180
    if ([Probe]::Crosshair()) {throw 'Drawing cursor leaked to toolbar.'}
    [void][Probe]::SetCursorPos(300,300)
    Start-Sleep -Milliseconds 180
    if (![Probe]::Crosshair()) {throw 'Cursor lost on surface re-entry.'}
    'Windows cursor activation and re-entry passed.'
}
$h=[Probe]::WindowFromPoint(1288490189100L)
"foreground preserved $($foreground -eq [Probe]::GetForegroundWindow()) Ctrl+Z registered $(-not [Probe]::Available($form.Handle,2,90))"
"surface $h"; [Probe]::Bar($bar)
if(!$h.ToInt64() -or $h -ne [Probe]::Find('Penartis Surface')){throw 'surface not hit'}
function Send-Stroke {
$pos=300*65536+220
[void][Probe]::PostMessage($h,0x201,1,$pos)
Start-Sleep -Milliseconds 35
1..160 | ForEach-Object { [void][Probe]::PostMessage($h,0x200,1,($pos+$_)) }
[void][Probe]::PostMessage($h,0x202,0,($pos+160))
Start-Sleep -Milliseconds 350
Measure-Pixel
}
Send-Stroke
foreach($key in 'M','Z','Y','V','V','E'){Send-Tool $key; "$key"; Measure-Pixel}
Send-Stroke
Send-Tool H
Send-Stroke
Send-Tool M
foreach($key in 'G','G','1','2','0'){Send-Tool $key; "$key";Measure-Pixel}
Send-Tool C
Send-Tool ([char]262)
Send-Stroke
Send-Tool ([char]260)
$start=250*65536+300
[void][Probe]::PostMessage($h,0x201,1,$start)
[void][Probe]::PostMessage($h,0x200,1,($start+6553600))
[void][Probe]::PostMessage($h,0x202,0,($start+6553600))
Start-Sleep -Milliseconds 300
"cut";Measure-Pixel
Send-Tool Z
"restored";Measure-Pixel
Send-Tool C
Send-Tool ([char]270)
Send-Stroke
Start-Sleep -Milliseconds 800
"laser expired";Measure-Pixel
Send-Tool M
Send-Tool ([char]269)
[void][Probe]::PostMessage($h,0x201,1,19661100)
[void][Probe]::PostMessage($h,0x202,0,19661100)
Start-Sleep -Milliseconds 700
$editor=[Probe]::Find('Penartis · Text')
"editor $editor"
"Ctrl+Z free during text edit $([Probe]::Available($form.Handle,2,90))"
if([Probe]::Owned($editor,$p.Id)){[void][Probe]::PostMessage($editor,16,0,0)}
Start-Sleep -Milliseconds 350
Send-Tool R
[void][Probe]::PostMessage($h,0x201,1,($start-100))
[void][Probe]::PostMessage($h,0x200,1,($start+6553600))
[void][Probe]::PostMessage($h,0x202,0,($start+6553600))
Start-Sleep -Milliseconds 1800
"region save dialog cancelled $([Probe]::CancelSave($p.Id))"
Start-Sleep -Milliseconds 350
Send-Tool M
$p.Refresh()
for($n=1;$n -le $Cycles;$n++){
    Send-Tool S
    Start-Sleep -Milliseconds 200
    $settings=[Probe]::Find('Penartis · Settings')
    if(![Probe]::Owned($settings,$p.Id)){throw 'No settings window'}
    [void][Probe]::PostMessage($settings,16,0,0)
    Start-Sleep -Milliseconds 250
    $p.Refresh()
    "settings $n private $($p.PrivateMemorySize64/1MB) handles $($p.HandleCount)"
}
$p.Refresh()
"Ctrl+Z free after settings $([Probe]::Available($form.Handle,2,90)), Alt+Shift+M registered $(-not [Probe]::Available($form.Handle,5,77))"
"active cpu ms $($p.TotalProcessorTime.TotalMilliseconds), working MiB $($p.WorkingSet64/1MB), handles $($p.HandleCount)"
$cpu=$p.TotalProcessorTime
Start-Sleep -Seconds 3
$p.Refresh()
"private MiB $($p.PrivateMemorySize64/1MB), idle cpu ms $(($p.TotalProcessorTime-$cpu).TotalMilliseconds)"
} finally {
if([Probe]::Owned($bar,$p.Id)){Send-Tool X}
if(!$p.WaitForExit(5000)){throw 'Did not exit'}
if ($CheckCursor) {[void][Probe]::SetCursorPos($original.X,$original.Y)}
$form.Close()
Start-Sleep -Milliseconds 500
Get-Content "$env:LOCALAPPDATA/penartis/penartis.log" -Tail 3
}
