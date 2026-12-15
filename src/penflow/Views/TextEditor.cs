using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using penflow.Ink;
using penflow.ViewModels;
using Label = penflow.Ink.Label;

namespace penflow.Views;

internal sealed class TextEditor : Window
{
    readonly TextBox box = new()
    {
        AcceptsReturn = true,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
        Padding = new(8)
    };
    readonly CheckBox bold = new() { Content = "Bold", Margin = new(8) };
    readonly CheckBox italic = new() { Content = "Italic", Margin = new(8) };
    readonly Slider size = new() { Minimum = 8, Maximum = 160, Width = 100, Margin = new(6), AutoToolTipPlacement = System.Windows.Controls.Primitives.AutoToolTipPlacement.TopLeft };
    readonly ComboBox palette = new() { Width = 56, Margin = new(4) };
    public Label Value => new(box.Text, bold.IsChecked == true, italic.IsChecked == true);
    public Ink.Style StyleFor(Ink.Style original) => original with { Width = size.Value, Color = Tools.Palette[palette.SelectedIndex] };
    public TextEditor(Ink.Style style, Label? label)
    {
        Title = "penflow · Text";
        Topmost = true; ShowInTaskbar = false;
        Width = 490; Height = 300; MinWidth = 460; MinHeight = 220;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var panel = new DockPanel { Margin = new(12) };
        var header = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(header, Dock.Top);
        panel.Children.Add(header);
        header.Children.Add(bold); header.Children.Add(italic); header.Children.Add(size);
        foreach (var color in Tools.Palette) palette.Items.Add(new Border { Width = 28, Height = 14, Background = new SolidColorBrush(color) });
        palette.SelectedIndex = Math.Max(0, Array.IndexOf(Tools.Palette, style.Color));
        header.Children.Add(palette);
        bold.IsChecked = label?.Bold ?? false; italic.IsChecked = label?.Italic ?? false;
        size.Maximum = Math.Max(160, style.Width);
        size.Minimum = Math.Min(style.Width, 8);
        size.Value = style.Width;
        var save = new Button { Content = "Apply", Padding = new(10, 4, 10, 4), Margin = new(4) };
        save.Click += (_, _) => DialogResult = true;
        header.Children.Add(save);
        header.Children.Add(new Button { Content = "Cancel", IsCancel = true, Margin = new(4) });
        panel.Children.Add(box);
        box.Text = label?.Value ?? "";
        void Update()
        {
            box.FontWeight = bold.IsChecked == true ? FontWeights.Bold : FontWeights.Normal;
            box.FontStyle = italic.IsChecked == true ? FontStyles.Italic : FontStyles.Normal;
            box.FontSize = size.Value;
            box.Foreground = new SolidColorBrush(Tools.Palette[palette.SelectedIndex]);
            box.Background = palette.SelectedIndex is 1 or 2 or 4 ? Brushes.Black : Brushes.White;
        }
        bold.Click += (_, _) => Update(); italic.Click += (_, _) => Update();
        size.ValueChanged += (_, _) => Update(); palette.SelectionChanged += (_, _) => Update();
        Update();
        Content = panel;
        Loaded += (_, _) => { Activate(); box.Focus(); box.CaretIndex = box.Text.Length; };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control) DialogResult = true; };
    }
}
