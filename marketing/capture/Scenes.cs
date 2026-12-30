using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Threading;
using System.Linq;
using System.Collections.Generic;
using penartis.Ink;
partial class Recorder
{
    void Draw(){
        slide=Slide(scene);
        ToolMode(Tool.Pen,Red,8); Shot(28);
        Trace(62,t=>new Point(427+t*346,578-12*Math.Sin(t*2.65)+3*Math.Sin(t*6)));
        Trace(24,Line(740,583,527,591));
        Until(131);
        ToolMode(Tool.Highlighter,"#FFC34B",54,.53);
        Trace(68,t=>new Point(220+396*t,729-5*t+2*Math.Sin(5*t)));
        Until(223);
        ToolMode(Tool.Pen,Red,8);
        Trace(76,t=>new Point(824+244*t,545-156*t-44*Math.Sin(t*Math.PI)));
        Trace(26,Poly(new(1012,379),new(1068,389),new(1034,444)));
        Until(354);
        Trace(75,Ring(1365,342,184,108,.031));
        Until(480,"01-annotate");
    }
    void Shapes()
    {
        slide=Slide(scene);
        ToolMode(Tool.Pen,Blue,10);
        Shot(16);
        Trace(64,Ring(435,566,147,141,.047),true,Tool.Circle);
        ToolMode(Tool.Pen,Red,10);
        Trace(62,Poly(new(965,418),new(1046,559),new(1140,695),new(953,689),new(794,697),new(871,578),new(967,418)),true,Tool.Triangle);
        ToolMode(Tool.Pen,Jade,10);
        Trace(67,Poly(new(1330,426),new(1482,436),new(1620,427),new(1614,588),new(1624,705),new(1470,699),new(1332,709),new(1337,573),new(1330,426)),true,Tool.Rectangle);
        Until(341,"02-shapes");
        ToolMode(Tool.Lasso);
        Trace(55,Ring(1476,566,241,225,.02));
        if(Doc.Selected.Count!=1)throw new Exception("Lasso did not select the rectangle");
        Shot(9); Trace(39,Line(1475,550,1534,588)); Until(480,"03-lasso");
    }
    // Give transient ink its sampled timeline age even when frame encoding is slower
    // than real time. The renderer still evaluates Penartis' own opacity curve.
    void Present()
    {
        slide=Slide(scene);
        ToolMode(Tool.Spotlight,Ink,395,.69);
        PointAt(new Point(461,705));
        Menu("Presentation"); Shot(55); Dismiss();
        for(int i=0;i<133;i++){
            double t=Ease(i/132d);
            PointAt(new Point(461+1095*t,705-212*t-40*Math.Sin(t*Math.PI*2)));
            Shot();
        }
        Until(210,"04-spotlight");
        ToolMode(Tool.Laser,"#FF5D49",15);
        var born=new Dictionary<Stroke,int>();
        void SampleEffects()
        {
            long now=Environment.TickCount64;
            for(int k=Doc.Temporary.Count-1;k>=0;k--){
                var a=Doc.Temporary[k]; born.TryAdd(a.Ink,frames.Count);
                int age=(frames.Count-born[a.Ink])*1000/60;
                if(age>=a.Lifetime) Doc.Temporary.RemoveAt(k);
                else Doc.Temporary[k]=a with {Start=now-age};
            }
            Shot();
        }
        Event("Begin",new(271,718));
        for(int i=1;i<=96;i++){
            double t=Ease(i/96d);
            Event("Move",new(271+1430*t,718-411*t-35*Math.Sin(t*3*Math.PI)));
            SampleEffects();
        }
        Call(input,"Stop",false);
        while(frames.Count<340) SampleEffects();
        ToolMode(Tool.Fade,Amber,8); tools.Lifetime=1150;
        Trace(48,Ring(1715,380,78,60,.02));
        while(frames.Count<465) SampleEffects();
        Until(480);
    }
    void Label(string label,double x,double y,string color,double size=40)
    {
        ToolMode(Tool.Text,color,size);
        Doc.SetText(null,new Point(x,y),tools.Snapshot(),new penartis.Ink.Label(label,true,false));
    }
    void Shape(Tool tool,string color,double width,int n,double x,double y,double x2,double y2)
    {
        ToolMode(tool,color,width);
        Trace(Math.Max(n,2),Line(x,y,x2,y2),n>0);
    }
    void Boards()
    {
        slide=null;
        Command('1');
        Label("The creative loop",258,142,Ink,65);
        Shape(Tool.Rectangle,Ink,6,0,276,427,601,625);
        Shape(Tool.Rectangle,Ink,6,0,832,427,1157,625);
        Shape(Tool.Rectangle,Ink,6,0,1388,427,1713,625);
        Label("Explore",349,489,Ink,48); Label("Build",934,489,Ink,48); Label("Test",1501,489,Ink,48);
        Label("Feedback",877,825,Blue,42);
        Shape(Tool.Arrow,Blue,9,40,636,526,796,526);
        Shape(Tool.Arrow,Blue,9,40,1192,526,1352,526);
        ToolMode(Tool.Pen,Blue,8);
        Trace(75,t=>new Point(995+555*Math.Cos(t*Math.PI),663+135*Math.Sin(t*Math.PI)));
        Trace(16,Poly(new(412,711),new(440,663),new(475,705)));
        ToolMode(Tool.Pen,Jade,11);
        Trace(22,Poly(new(1493,342),new(1536,378),new(1623,290)));
        Until(240,"05-whiteboard");
        Command('2');
        string white="#EDEFF4",mint="#62D7C3";
        Label("Orbital motion",253,115,white,62);
        Label("SUN",918,690,Amber,28);
        Shape(Tool.Ellipse,white,4,0,328,303,1660,903);
        Shape(Tool.Line,white,3,0,947,562,1394,370);
        Label("radius",1095,400,white,29);
        Shape(Tool.Circle,Amber,12,0,895,510,999,614);
        Shape(Tool.Circle,mint,12,0,1365,341,1423,399);
        Label("EARTH",1450,308,mint,28);
        ToolMode(Tool.Pen,Amber,6);
        for(int i=0;i<12;i++){
            double a=i*Math.Tau/12;
            Trace(5,Line(947+74*Math.Cos(a),562+74*Math.Sin(a),947+97*Math.Cos(a),562+97*Math.Sin(a)));
        }
        Shape(Tool.Arrow,mint,8,59,1363,354,1090,248);
        Label("velocity",1128,203,mint,28);
        Shape(Tool.Arrow,Amber,8,54,1357,387,1138,479);
        Label("gravity",1195,466,Amber,28);
        Until(480,"06-blackboard");
    }
    static IEnumerable<T> Find<T>(DependencyObject obj) where T:DependencyObject
    {
        if(obj is T match) yield return match;
        foreach(var child in LogicalTreeHelper.GetChildren(obj).OfType<DependencyObject>())
            foreach(var item in Find<T>(child)) yield return item;
    }
    void Style()
    {
        slide=Slide(scene);
        // Real pen-width examples on the slide beside the compact controls.
        foreach(int n in new[]{0,1,2})
        {
            ToolMode(Tool.Pen,n==1?Amber:"#F4F5FA",new[]{4,13,24}[n]);
            Trace(70,t=>new Point(536+416*t,670+n*109-40*Math.Sin(t*Math.Tau)-t*51),false);
        }
        ToolMode(Tool.Pen,"#FF5363",8);
        Menu("Tool settings"); Shot(12);
        var width=Find<Slider>(popup.Child).First();
        for(int i=1;i<=42;i++){width.Value=8+22*Ease(i/42d); Shot();}
        Until(70); Dismiss(); Command('C');
        Exception? error=null;
        Dispatcher.CurrentDispatcher.InvokeAsync(()=>{
            var w=app.Windows.OfType<Window>().Single(x=>x.Title=="Penartis · Settings");
            try {
                void Layout(){settings=(FrameworkElement)w.Content; w.UpdateLayout(); Pump();}
                void Choose(string name){
                    Click(Find<Button>(w.Content as FrameworkElement ?? w).First(b=>b.Content as string==name || AutomationProperties.GetName(b)==name));
                    Layout();
                }
                Layout(); Until(122);
                Choose("Dark"); Until(185);
                Choose("Custom color"); Until(236,"07-appearance");
                var hue=Find<Slider>(settings!).Single(s=>AutomationProperties.GetName(s)=="Hue");
                for(int i=1;i<=88;i++){hue.Value=33+158*Ease(i/88d); w.UpdateLayout();Shot();}
                Choose("Apply"); Until(366);
                Choose("Soft Amber · #F2B66D"); Choose("Light");
                Call(w,"Navigate",2); Layout();
                Until(480,"08-pen-tablet");
            }catch(Exception e){error=e;}
            finally{settings=null; w.Close();}
        },DispatcherPriority.ContextIdle);
        Call(app,"SettingsWindow",1);
        if(error!=null)throw error;
    }
}
