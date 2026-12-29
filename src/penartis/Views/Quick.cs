using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using penartis.Ink;
using penartis.ViewModels;
using static penartis.Views.Design;
using static penartis.Services.Shortcuts;

namespace penartis.Views;

internal sealed partial class Toolbar
{
    static readonly string[] basic = ["#FF5363", "#FF9554", "#FFD341", "#30DEA7", "#43A3FF", "#7664FF", "#F4F5FA", "#14151D"];
    static readonly string[] markers = ["#FFF263", "#ABFF63", "#6EFACA", "#67DEFF", "#D5A2FF", "#FF88C7", "#FF9368", "#FFC969"];
    public void Quick(Button anchor)
    {
        var t = tools.Last;
        if (t == Tool.Lasso) { SelectionMenu(anchor); return; }
        var options = tools.Active;
        bool eraser = t is Tool.PointEraser or Tool.Eraser;
        var body = Col();
        void Block(UIElement element) { body.Children.Add(element); body.Children.Add(Space(h: 10)); }
        if (eraser || t.IsShape())
        {
            var group = Row();
            foreach (var tool in eraser ? new[] { Tool.Eraser, Tool.PointEraser } : Enum.GetValues<Tool>().Where(Shapes.IsShape))
            {
                var choice = IconButton(tool.ToString(), () => { command(Code(tool)); Quick(anchor); }, T(tool.ToString()), 38);
                Selected(choice, t == tool);
                group.Children.Add(choice);
            }
            Block(group);
        }
        if (!eraser && t != Tool.Spotlight)
        {
            var palette = Row();
            var dots = new Dictionary<Button, string>();
            void Render()
            {
                foreach (var (b, color) in dots) b.BorderBrush = tools.Hex == color ? B("Focus") : Brushes.Transparent;
            }
            foreach (var hex in t == Tool.Highlighter ? markers : basic)
            {
                var dot = Btn(Dot(hex, 22), () => { tools.Paint(hex); Render(); }, hex);
                dot.Width = 31; dot.Height = 32; dot.Padding = new(0); palette.Children.Add(dot); dots[dot] = hex;
            }
            Render(); Block(palette);
            if (p.Custom.Count > 0)
            {
                var saved = Row();
                foreach (var hex in p.Custom.Take(8))
                {
                    var button = Btn(Dot(hex, 22), () => { tools.Paint(hex); Render(); }, hex);
                    button.Width = 31; button.Height = 32; button.Padding = new(0);
                    saved.Children.Add(button); dots[button] = hex;
                }
                Render(); Block(saved);
            }
            var custom = Btn(Row(Icon("Add", 15), Space(6), Txt(T("Custom color"), 12)), () => { Dismiss(); command('J'); }, null, true);
            Block(Pair(Txt(T("Color"), 13, "Muted"), custom));
        }
        var sizes = Row();
        var amount = Txt("", 12, "Focus", true);
        var slider = Slide(tools.Minimum, tools.Maximum, tools.Width, v => { tools.Width = v; amount.Text = $"{v:0.#} px"; }, .5);
        amount.Text = $"{tools.Width:0.#} px";
        Block(Pair(Txt(T(t switch { Tool.Text => "Font size", Tool.Spotlight => "Diameter", _ => "Width" })), amount));
        if (t != Tool.Spotlight && t != Tool.Text)
        {
            foreach (var n in eraser ? new[] { 8, 16, 32, 64, 100 } : t is Tool.Highlighter or Tool.Marker ? new[] { 6, 12, 20, 32, 48 } : new[] { 1, 3, 5, 9, 16 })
            {
                var sample = Dot(tools.Hex, (int)Math.Clamp(3 + Math.Sqrt(n) * 3, 4, 19));
                if (eraser) sample.SetResourceReference(Border.BackgroundProperty, "Muted");
                var button = Btn(sample, () => slider.Value = n, $"{n} px", true);
                button.Padding = new(0); button.Width = 45; button.Margin = new(0, 0, 5, 0);
                sizes.Children.Add(button);
            }
            body.Children.Add(sizes);
        }
        Block(slider);
        if (!eraser) Block(Range(t == Tool.Spotlight ? "Darkness" : "Opacity", 5, 100, Math.Round(tools.Opacity * 100), v => tools.Opacity = v / 100, "%"));
        if (t is Tool.Pen or Tool.Marker)
        {
            Block(Range("Smoothing", 0, 100, (options.Smooth ?? p.Smoothing) * 100, v => options.Smooth = v / 100, "%"));
            body.Children.Add(Toggle("Pen pressure", options.Pressure, v => options.Pressure = v));
            body.Children.Add(Toggle("Hold to shape", options.Recognize, v => options.Recognize = v));
        }
        if (t is Tool.Laser or Tool.Fade)
            Block(Range("Lifetime", 150, 60000, tools.Lifetime, v => tools.Lifetime = (int)v, " ms", 50));
        body.Children.Add(Entry("Presets", 'Q'));
        ShowPanel(anchor, t.ToString(), body, 250);
    }
}
