using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using penflow.ViewModels;
using static penflow.Views.Design;

namespace penflow.Views;

internal sealed partial class Settings
{
    void ColorsPage()
    {
        var preview = Dot(tools.Hex, 36);
        var hex = new TextBox { Text = tools.Hex, Width = 108, MaxLength = 7, VerticalContentAlignment = VerticalAlignment.Center };
        var rgb = Swatches.Parse(tools.Hex);
        var color = System.Drawing.Color.FromArgb(rgb.R, rgb.G, rgb.B);
        double h = color.GetHue(), v = Math.Max(rgb.R, Math.Max(rgb.G, rgb.B)) / 255d;
        double s = v == 0 ? 0 : 1 - Math.Min(rgb.R, Math.Min(rgb.G, rgb.B)) / (255 * v);
        var field = new Grid { Height = 148, Cursor = System.Windows.Input.Cursors.Cross, ClipToBounds = true };
        var shade = new Border { Background = new LinearGradientBrush(Colors.Transparent, Colors.Black, 90) };
        var handle = new Border
        {
            Width = 14,
            Height = 14,
            CornerRadius = new(8),
            BorderThickness = new(2),
            BorderBrush = Brushes.White,
            Child = new Border { BorderThickness = new(1), CornerRadius = new(6), BorderBrush = Brushes.Black }
        };
        var marker = new Canvas { IsHitTestVisible = false };
        marker.Children.Add(handle);
        field.Children.Add(shade); field.Children.Add(marker);
        void Move()
        {
            Canvas.SetLeft(handle, Math.Clamp(s * field.ActualWidth - 7, 0, Math.Max(0, field.ActualWidth - 14)));
            Canvas.SetTop(handle, Math.Clamp((1 - v) * field.ActualHeight - 7, 0, Math.Max(0, field.ActualHeight - 14)));
        }
        void Change()
        {
            hex.Text = Swatches.Hsv(h, s, v);
            preview.Background = BrushOf(hex.Text);
            Move();
        }
        void Recolor() => field.Background = new LinearGradientBrush(Colors.White, Swatches.Parse(Swatches.Hsv(h, 1, 1)), 0);
        Recolor(); field.SizeChanged += (_, _) => Move();
        void Select(Point pos)
        {
            s = Math.Clamp(pos.X / field.ActualWidth, 0, 1);
            v = 1 - Math.Clamp(pos.Y / field.ActualHeight, 0, 1);
            Change();
        }
        field.MouseLeftButtonDown += (_, e) => { field.CaptureMouse(); Select(e.GetPosition(field)); };
        field.MouseMove += (_, e) => { if (field.IsMouseCaptured) Select(e.GetPosition(field)); };
        field.MouseLeftButtonUp += (_, _) => field.ReleaseMouseCapture();
        var hue = Range("Hue", 0, 359, h, n => { h = n; Recolor(); Change(); }, "°");
        bool Apply()
        {
            string value = "#" + hex.Text.Trim().TrimStart('#').ToUpperInvariant();
            if (!Swatches.Valid(value)) { status.Text = T("Enter six hexadecimal digits."); return false; }
            tools.Paint(value); return true;
        }
        void Favorite()
        {
            if (!Apply()) return;
            if (!p.Favorites.Remove(tools.Hex)) Swatches.Remember(p.Favorites, tools.Hex);
            Navigate(7);
        }
        hex.TextChanged += (_, _) => { if (Swatches.Valid(hex.Text)) preview.Background = BrushOf(hex.Text); };
        var controls = Row(preview, Space(10), hex, Space(10), Btn(T("Use color"), () => { if (Apply()) Navigate(7); }, null, true), Space(6),
            Btn(T("Save color"), () => { if (Apply()) { Swatches.Remember(p.Custom, tools.Hex); Navigate(7); } }, null, true));
        Group(T(tools.Last.ToString()) + "  ·  HEX", controls, field, hue, Range("Opacity", 5, 100, tools.Opacity * 100, n => tools.Opacity = n / 100, "%"));
        WrapPanel Palette(IEnumerable<string> colors, bool removable = false)
        {
            var list = new WrapPanel();
            foreach (string value in colors)
            {
                var b = Btn(Dot(value, 24), () => { tools.Paint(value); Navigate(7); }, value);
                b.Padding = new(6); if (value == tools.Hex) b.BorderBrush = B("Focus");
                if (removable) b.MouseRightButtonUp += (_, _) => { p.Custom.Remove(value); Navigate(7); };
                list.Children.Add(b);
            }
            return list;
        }
        Group("Palette", Palette(["#FF5363", "#FF9554", "#FFD341", "#30DEA7", "#43A3FF", "#7664FF", "#F4F5FA", "#14151D"]),
            Pair(Txt(T("Favorites"), 13, "Muted"), Btn(T(p.Favorites.Contains(tools.Hex) ? "Remove favorite" : "Add favorite"), Favorite, null, true)),
            Palette(p.Favorites), Txt(T("Recent colors"), 13, "Muted"), Palette(p.Recent),
            Txt(T("Saved colors · right-click to remove"), 13, "Muted"), Palette(p.Custom, true));
    }
    void Library()
    {
        var name = new TextBox { MaxLength = 40, MinWidth = 120 };
        int edit = -1;
        var save = Btn(T("Save"), () =>
        {
            if (string.IsNullOrWhiteSpace(name.Text)) { status.Text = T("Enter a name."); return; }
            p.Store(name.Text, tools.Last, tools.Active, edit);
            Navigate(8);
        }, null, true);
        save.Margin = new(8, 0, 0, 0);
        var current = Row(Dot(tools.Hex), Space(10), Txt(T(tools.Last.ToString()) + $"   ·   {tools.Width:0.#} px   ·   {tools.Opacity:P0}"));
        Group("Save current tool", current, Pair(name, save), Txt(T("Edit replaces a preset with the current tool and name."), 12, "Muted"));
        var list = Col();
        for (int i = 0; i < p.Library.Count; i++)
        {
            var entry = p.Library[i]; int index = i;
            var temp = new Tools(new()); temp.Apply(entry);
            var label = Txt(T(entry.Name), 13, "Ink", true);
            label.MaxWidth = 180;
            var item = Row(Dot(temp.Hex), Space(10), Col(label, Txt(T(entry.Tool.ToString()) + $"   ·   {temp.Width:0.#} px", 12, "Muted")));
            var actions = Row(Btn(T("Use"), () => { tools.Apply(entry); Close(); }, null, true),
                IconButton("Pen", () => { edit = index; name.Text = T(entry.Name); save.Content = T("Apply"); name.Focus(); name.SelectAll(); scroll.ScrollToTop(); }, T("Edit")),
                IconButton("Duplicate", () => { p.Store(T(entry.Name) + " · " + T("Copy"), entry.Tool, entry.Settings); Navigate(8); }, T("Duplicate")),
                IconButton("Delete", () => { p.Library.RemoveAt(index); Navigate(8); }, T("Delete")));
            var line = Pair(item, actions); line.Margin = new(0, 6, 0, 6); list.Children.Add(line);
        }
        Group("Presets", list, Btn(T("Add missing defaults"), () =>
        {
            foreach (var entry in Preferences.Defaults()) if (!p.Library.Any(x => x.Name == entry.Name)) p.Library.Add(entry);
            Navigate(8);
        }, null, true));
    }
}
