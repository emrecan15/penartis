using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading.Tasks;
using penartis.Ink;
using penartis.Rendering;
using penartis.ViewModels;

partial class Recorder
{
    [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr mode, uint flags, uint access, IntPtr security);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Startup {
        public int size;
        public string? reserved, desktop, title;
        public int x,y,w,h,cols,rows,attr,flags;
        public short show,len;
        public IntPtr bytes,stdin,stdout,stderr;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ProcessInfo {public IntPtr process,thread; public int pid,tid;}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateProcessW(string exe,string command,IntPtr pa,IntPtr ta,bool inherit,int flags,IntPtr env,string? dir,ref Startup si,out ProcessInfo pi);
    [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr process,uint ms);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr process,out int code);
    [DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(uint thread);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetUserObjectInformationW(IntPtr h,int index,System.Text.StringBuilder buffer,int length,out int required);

    [STAThread]
    static int Main(string[] args)
    {
        // No SwitchDesktop, screen DC, global input injection, clipboard or desktop pixels.
        if(args.Length<1 || !args[0].StartsWith("penartis-"))
        {
            string name="penartis-"+Guid.NewGuid().ToString("N");
            var desktop=CreateDesktopW(name,0,0,0,0x1ff,0);
            if(desktop==0) throw new System.ComponentModel.Win32Exception();
            var si=new Startup {size=Marshal.SizeOf<Startup>(),desktop=name};
            if(!CreateProcessW(Environment.ProcessPath!, $"\"{Environment.ProcessPath}\" {name} {string.Join(" ",args)}",0,0,true,0,0,null,ref si,out var pi))
                throw new System.ComponentModel.Win32Exception();
            WaitForSingleObject(pi.process,uint.MaxValue);
            return GetExitCodeProcess(pi.process,out int result)?result:1;
        }
        var buffer=new System.Text.StringBuilder(256);
        if(!GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()),2,buffer,512,out _) || buffer.ToString()!=args[0])
            throw new Exception("Private desktop unavailable");
        Environment.SetEnvironmentVariable("PENARTIS_PROFILE", "1");
        return Run(args[1..]);
    }

    static int Run(string[] args)
    {
        var assembly = typeof(Tools).Assembly;
        bool complete = false;
        Dispatcher.CurrentDispatcher.InvokeAsync(() => {
            try {
                var recorder = new Recorder();
                recorder.Record(args);
                complete = true;
            }
            catch(Exception e) { Console.Error.WriteLine(e); }
            finally { Application.Current.Shutdown(); }
        }, DispatcherPriority.ContextIdle);
        // Run the Release assembly's real entry point, startup, commands and WPF dispatcher.
        assembly.EntryPoint!.Invoke(null, null);
        return complete ? 0 : 1;
    }

    const BindingFlags Flags = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static T Get<T>(object o, string field) => (T)o.GetType().GetField(field,Flags)!.GetValue(o)!;
    static void Call(object o,string method,params object[] values) =>
        o.GetType().GetMethod(method, Flags)!.Invoke(o,values);
    readonly Application app=Application.Current;
    readonly Window bar;
    readonly Workspace workspace;
    readonly Tools tools;
    readonly object input;
    readonly CanvasHost host;
    readonly Window surface;
    readonly Popup popup;
    Document Doc=>workspace.Current;
    Preferences P=>tools.Options;
    static void Pump() => Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
    Recorder()
    {
        bar=Get<Window>(app,"bar");
        input=Get<object>(app,"input");
        workspace=Get<Workspace>(app,"workspace");
        tools=Get<Tools>(app,"tools");
        popup=Get<Popup>(bar,"popup");
        var windows=Get<IList>(app,"surfaces");
        surface=(Window)windows[0]!;
        host=(CanvasHost)surface.Content;
        P.Motion=false; P.Theme="Light"; P.LeftHand=true; P.Scale=1; P.HoldMs=400;
        typeof(Tools).Assembly.GetType("penartis.Views.Design")!.GetMethod("Theme")!.Invoke(null,[P]);
        Call(bar,"Rebuild"); Call(bar,"Home"); Pump();
        Console.WriteLine($"{bar.Title} {typeof(Tools).Assembly.GetName().Version} / {surface.Title}");
    }

    const string Public="../public";
    const string Output="../../artifacts/marketing";
    string scene="";
    readonly List<string> frames=new();
    int tick;
    BitmapSource? slide;
    FrameworkElement? settings;
    static BitmapSource Render(Visual v, int w=1920,int h=1080)
    {
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bmp.Render(v); bmp.Freeze();
        return bmp;
    }
    static void Save(BitmapSource image,string file)
    {
        using var stream=File.Create(file);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(image)); png.Save(stream);
    }
    static void DrawPanel(DrawingContext dc, FrameworkElement panel, double x, double y,double scale)
    {
        panel.UpdateLayout();
        double w=panel.ActualWidth,h=panel.ActualHeight;
        if(w<1 || h<1) throw new InvalidOperationException("Unmeasured "+panel);
        var brush=new VisualBrush(panel) {ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,w,h)};
        dc.DrawRectangle(brush,null,new Rect(x,y,w*scale,h*scale));
    }

    // Only the running application's own visual trees are sampled. The synthetic slide
    // is the only background in desktop mode. Board backgrounds come from Surface.Mode.
    BitmapSource Frame()
    {
        var root=new DrawingVisual();
        using(var dc=root.RenderOpen())
        {
            if(slide!=null) dc.DrawImage(slide,new Rect(0,0,1920,1080));
            if(settings!=null)
            {
                double scale=1.22;
                DrawPanel(dc,settings,(1920-settings.ActualWidth*scale)/2,(1080-settings.ActualHeight*scale)/2,scale);
            }
            else
            {
                dc.DrawRectangle(surface.Background,null,new Rect(0,0,1920,1080));
                if(host.Visibility==Visibility.Visible)
                {
                    host.SetViewport(0,0,1); host.Viewport=new Rect(0,0,1920,1080);
                    host.Pointer=(Point?)input.GetType().GetProperty("Position")!.GetValue(input);
                    host.CursorStyle=tools.Current==Tool.Spotlight ? tools.Snapshot():null;
                    host.Update(Doc);
                    dc.DrawRectangle(new VisualBrush(host){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=host.Viewport},null,host.Viewport);
                }
                var panel=(FrameworkElement)bar.Content;
                double y=(1080-panel.ActualHeight*1.18)/2;
                DrawPanel(dc,panel,42,y,1.18);
                if(popup.IsOpen && popup.Child is FrameworkElement menu)
                {
                    double anchor=((FrameworkElement)popup.PlacementTarget).TranslatePoint(new Point(0,0),panel).Y;
                    DrawPanel(dc,menu,130,Math.Clamp(y+anchor*1.18,32,1048-menu.ActualHeight*1.18),1.18);
                }
            }
        }
        return Render(root);
    }
    readonly Queue<Task> saves=new();
    void Shot(int count=1,string? store=null)
    {
        var image=Frame();
        string path=$"{scene}/{frames.Count:000}.png";
        if(saves.Count>=8) saves.Dequeue().GetAwaiter().GetResult();
        saves.Enqueue(Task.Run(()=>Save(image,Public+"/"+path)));
        if(store!=null) Save(image,Output+"/store/"+store+".png");
        frames.AddRange(Enumerable.Repeat(path,count));
    }
    void Until(int frame,string? store=null)
    {
        if(frames.Count>=frame) throw new Exception($"Late {scene} {frames.Count} > {frame}");
        Shot(frame-frames.Count,store);
    }
    void Record(string[] args)
    {
        Directory.CreateDirectory(Output+"/store");
        foreach(var (name,action) in new (string,Action)[]{("draw",Draw),("shapes",Shapes),("present",Present),("boards",Boards),("style",Style)})
        {
            if(args.Length>0 && !args.Contains(name)) continue;
            scene=name; frames.Clear(); Directory.CreateDirectory(Public+"/"+scene);
            Console.WriteLine("Recording "+name);
            Command('0'); Command('C'); Pump();
            action();
            if(frames.Count!=480) throw new Exception("Wrong frame count");
            while(saves.Count>0) saves.Dequeue().GetAwaiter().GetResult();
            File.WriteAllText($"{Public}/{name}.json",System.Text.Json.JsonSerializer.Serialize(frames));
            Console.WriteLine($"Captured {frames.Distinct().Count()} unique states / {frames.Count} frames");
        }
    }
    void Command(char c)=>Call(app,"Command",c);
    void ToolMode(Tool tool,string color="#202127",double width=7,double opacity=1)
    {
        Command((char)(256+(int)tool)); tools.Paint(color); tools.Width=width; tools.Opacity=opacity;
        Call(bar,"Refresh");
    }
    static void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    void Menu(string label)
    {
        var b=Get<StackPanel>(bar,"strip").Children.OfType<Button>().Single(b=>System.Windows.Automation.AutomationProperties.GetName(b)==label);
        Click(b); Pump();
        if(!popup.IsOpen) throw new Exception("Cannot open "+label);
    }
    void Dismiss() { Call(bar,"Dismiss"); Pump(); }
    void PointAt(Point p)=>Call(input,"PointAt",p);
    void Event(string method,Point point)=>Call(input,method,new Sample(point,(uint)(++tick*4),0,Device.Mouse,null));
    static double Ease(double t)=>t*t*(3-2*t);
    void Trace(int duration, Func<double,Point> path,bool record=true,Tool? recognize=null)
    {
        Event("Begin",path(0));
        for(int i=1;i<=duration;i++){
            for(int j=3;j>=0;j--) Event("Move",path(Ease((i-j*.25)/duration)));
            if(record) Shot();
        }
        if(recognize!=null)
        {
            // Let the app's DispatcherTimer expire at the last contact, with no
            // dispatcher pumping during deterministic sub-frame sample injection.
            Shot((int)(P.HoldMs*.06));
            var loop=new DispatcherFrame();
            var timeout=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(P.HoldMs+90)};
            timeout.Tick+=(_,_)=>{timeout.Stop();loop.Continue=false;};
            timeout.Start(); Dispatcher.PushFrame(loop);
            var actual=Doc.Active?.Style.Tool;
            Console.WriteLine($"  hold -> {actual}");
            if(actual!=recognize) throw new Exception("Recognition failed: "+recognize);
            Shot(8);
        }
        Call(input,"Stop",false);
    }
    static Func<double,Point> Line(double x,double y,double endX,double endY) =>
        t=>new(x+(endX-x)*t,y+(endY-y)*t);
    static Func<double,Point> Ring(double x,double y,double rx,double ry,double wobble=0) =>
        t=>{double a=t*Math.Tau-.8,r=1+wobble*(Math.Sin(3*a)+.45*Math.Sin(7*a));return new(x+r*rx*Math.Cos(a),y+r*ry*Math.Sin(a));};
    static Func<double,Point> Poly(params Point[] vertices) => t=>{
        double f=t*(vertices.Length-1); int i=Math.Min((int)f,vertices.Length-2);
        return vertices[i]+(vertices[i+1]-vertices[i])*(f-i);
    };
}
