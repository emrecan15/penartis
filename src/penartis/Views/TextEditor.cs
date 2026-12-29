using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using penartis.ViewModels;
using Label = penartis.Ink.Label;
using static penartis.Views.Design;

namespace penartis.Views;

internal sealed class TextEditor : Window
{
    readonly TextBox box = new()
    {
        AcceptsReturn = true,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        Padding = new(10)
    };
    Color color;
    bool bold, italic;
    public Label Value => new(box.Text, bold, italic);
    public Ink.Style StyleFor(Ink.Style original) => original with { Width = box.FontSize, Color = color };
    public TextEditor(Ink.Style style, Label? label)
    {
        WindowStyleFor(this);
        Title = "Penartis · " + T("Text");
        WindowStyle = WindowStyle.None; AllowsTransparency = true;
        Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
        Width = 580; Height = 368; WindowStartupLocation = WindowStartupLocation.CenterScreen;
        color = style.Color; bold = label?.Bold ?? false; italic = label?.Italic ?? false;
        var panel = new DockPanel();
        var header = Pair(Txt(T("Text"), 18, "Ink", true), IconButton("Close", Close, T("Close"), 32));
        header.Background = Brushes.Transparent;
        header.MouseLeftButtonDown += (_, _) => DragMove();
        var boldButton = Btn(T("Bold"), () => { });
        var italicButton = Btn(T("Italic"), () => { });
        var palette = Row();
        void Update()
        {
            box.FontWeight = bold ? FontWeights.Bold : FontWeights.Normal;
            box.FontStyle = italic ? FontStyles.Italic : FontStyles.Normal;
            Selected(boldButton, bold); Selected(italicButton, italic);
            box.Foreground = new SolidColorBrush(color);
            box.CaretBrush = box.Foreground;
            box.Background = color.R * .299 + color.G * .587 + color.B * .114 > 145 ? Brushes.Black : Brushes.White;
            foreach (Button button in palette.Children) button.BorderBrush = (Color)button.Tag == color ? B("Focus") : Brushes.Transparent;
        }
        foreach (var c in Tools.Palette.Append(style.Color).Distinct())
        {
            var hex = c.ToString()[3..].Insert(0, "#");
            var b = Btn(Dot(hex, 18), () => { color = c; Update(); box.Focus(); }, hex);
            b.Tag = c; b.Padding = new(4); palette.Children.Add(b);
        }
        boldButton.Click += (_, _) => { bold = !bold; Update(); box.Focus(); };
        italicButton.Click += (_, _) => { italic = !italic; Update(); box.Focus(); };
        var controls = Pair(Row(boldButton, italicButton), palette);
        var size = Range("Font size", Math.Min(style.Width, 8), Math.Max(style.Width, 160), style.Width, v => box.FontSize = v, " px");
        var top = Col(header, Space(h: 8), controls, Space(h: 6), size, Space(h: 8));
        DockPanel.SetDock(top, Dock.Top); panel.Children.Add(top);
        var ok = Btn(T("Apply"), () => DialogResult = true, "Ctrl + Enter", true);
        Selected(ok, true);
        var actions = Row(Btn(T("Cancel"), Close), Space(8), ok);
        actions.HorizontalAlignment = HorizontalAlignment.Right; actions.Margin = new(0, 10, 0, 0);
        DockPanel.SetDock(actions, Dock.Bottom); panel.Children.Add(actions);
        panel.Children.Add(box); box.FontSize = style.Width; box.Text = label?.Value ?? "";
        Update(); Content = Card(panel, 18, 15);
        Loaded += (_, _) => { Activate(); box.Focus(); box.CaretIndex = box.Text.Length; };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control) DialogResult = true;
            if (e.Key == Key.Escape) Close();
        };
    }
}
