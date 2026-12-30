using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Recorder
{
    const string Paper="#F8F7F2", Ink="#202328", Amber="#F2B66D", Red="#E04E37", Blue="#3755B8", Jade="#128172";
    static Brush B(string color)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    static BitmapSource Slide(string name)
    {
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())
        {
            void Text(string value,double x,double y,double size,string color=Ink,string face="Segoe UI",bool bold=false,bool italic=false)
            {
                var style=new Typeface(new FontFamily(face),italic?FontStyles.Italic:FontStyles.Normal,bold?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal);
                dc.DrawText(new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,style,size,B(color),1),new Point(x,y));
            }
            void DrawLine(double x,double y,double x2,double y2,string color,double width=1) =>
                dc.DrawLine(new Pen(B(color),width),new Point(x,y),new Point(x2,y2));
            void Disk(double x,double y,double r,string color)=>dc.DrawEllipse(B(color),null,new Point(x,y),r,r);
            bool dark=name is "present" or "style";
            var fg=dark?"#FAF8F1":Ink;
            var bg=dark?"#22252B":Paper;
            var line=dark?"#494B50":"#C5C6C1";
            dc.DrawRectangle(B(bg),null,new Rect(0,0,1920,1080));
            if(name=="style")
            {
                for(int i=0;i<36;i++)
                    dc.DrawEllipse(null,new Pen(B("#36393E"),1.5),new Point(1840-i*15,1120-i*5),750+i*14,660+i*16);
            }
            else
            {
                for(int i=0;i<3;i++) dc.DrawRectangle(B(i==2?Amber:fg),null,new Rect(214+i*13,90-i*5,9,23+i*5));
                Text("FORM   /   STUDIO",276,80,25,fg,"Segoe UI",true);
                Text(name=="draw"?"DESIGN PRINCIPLES     /     01":name=="shapes"?"DESIGN PRINCIPLES     /     02":"STUDIO REPORT     /     03",1430,82,22,fg,"Consolas");
                DrawLine(212,150,1790,150,line,2);
                DrawLine(212,932,1790,932,line,2);
                Text(name=="present"?"AUDIENCE    /    QUARTERLY":"VISUAL COMMUNICATION",214,965,22,fg,"Consolas");
                Text("2026",1726,965,23,fg,"Consolas");
            }
            if(name=="draw")
            {
                Text("Designing",209,288,124,Ink,"Georgia");
                Text("for clarity.",206,420,124,Ink,"Georgia",false,true);
                Text("One idea per slide.",222,695,44,Ink,"Segoe UI",true);
                Text("Build a clear visual hierarchy.",222,768,34,"#656765");
                for(int i=0;i<4;i++) {
                    double x=new[]{980,1365,1750,1365}[i],y=new[]{342,170,342,514}[i];
                    DrawLine(x,y,x,y+354,"#AAA99F");
                }
                // An exploded axonometric illustration, drawn only on the teaching slide.
                for(int i=2;i>=0;i--)
                {
                    dc.PushTransform(new TranslateTransform(1365,342+i*177));
                    dc.PushTransform(new MatrixTransform(.92,.41,-.92,.41,0,0));
                    var c=new[]{Amber,"#FFFDFA","#33373A"}[i];
                    for(int j=7;j>=0;j--){
                        dc.DrawRoundedRectangle(B(j==0?c:"#272929"),new Pen(B(Ink),1.6),new Rect(-209+j,-209+j,418,418),25,25);
                    }
                    if(i==0){
                        Disk(0,0,142,Ink); Disk(0,0,74,Amber);
                        Disk(0,0,13,Ink);
                    }
                    if(i==1)for(int k=-168;k<=168;k+=24)DrawLine(k,-162,k,165,"#797B78",2);
                    dc.Pop();dc.Pop();
                }
            }
            if(name=="shapes"){
                Text("The geometry of form",211,202,78,Ink,"Georgia");
                for(int x=220;x<1792;x+=30)for(int y=372;y<850;y+=30)Disk(x,y,1.45,"#C9CAC6");
                for(int i=0;i<3;i++) Text(new[]{"01    Balance","02    Direction","03    Structure"}[i],340+i*521,854,28,Ink,"Segoe UI",true);
            }
            if(name=="present"){
                Text("A year in motion",210,203,84,fg,"Georgia");
                Text("Monthly readers, in thousands",216,335,32,"#CBCAC6");
                for(int i=0;i<5;i++)DrawLine(224,465+90*i,1784,465+90*i,line,1);
                double[] ys=[764,727,744,682,645,668,598,562,585,512,481,414];
                for(int i=0;i<12;i++){
                    double x=284+i*130,y=ys[i];
                    dc.DrawRoundedRectangle(B(i==11?Amber:"#515760"),null,new Rect(x-33,y,66,825-y),7,7);
                    Text(CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedMonthName(i+1),x-25,852,24,"#DDDCD6");
                    Text(((825-y)/5).ToString("0",CultureInfo.InvariantCulture),x-22,y-57,34,i==11?Amber:fg,"Segoe UI",true);
                }
            }
        }
        return Render(visual);
    }
}
