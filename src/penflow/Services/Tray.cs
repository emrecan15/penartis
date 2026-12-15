using System.Drawing;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;
using static penflow.Views.Design;

namespace penflow.Services;

internal sealed class Tray : IDisposable
{
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);
    readonly Forms.NotifyIcon tray = new();
    readonly Icon icon;
    readonly Forms.ContextMenuStrip menu = new();
    public Tray(Action<char> command)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(Color.FromArgb(98, 89, 232));
            g.FillEllipse(fill, 0, 0, 32, 32);
            g.FillPolygon(Brushes.White, [new Point(7, 25), new Point(9, 17), new Point(20, 6), new Point(26, 12), new Point(15, 23)]);
        }
        var handle = bmp.GetHicon();
        try { icon = (Icon)System.Drawing.Icon.FromHandle(handle).Clone(); } finally { DestroyIcon(handle); }
        tray.Icon = icon;
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) command('U'); };
        tray.ContextMenuStrip = menu;
        menu.Opening += (_, _) =>
        {
            foreach (Forms.ToolStripItem item in menu.Items) item.Text = T((string)item.Tag!);
        };
        foreach (var (key, name) in new[] { ('B', "Show or hide toolbar"), ('D', "Drawing mode"), ('M', "Mouse mode"), ('S', "Settings"), ('X', "Exit") })
        {
            var item = menu.Items.Add(T(name));
            item.Tag = name;
            item.Click += (_, _) =>
            {
                if (key == 'D' && item is Forms.ToolStripMenuItem { Checked: true }) return;
                command(key);
            };
            if (key is 'D' or 'M') item.DisplayStyle = Forms.ToolStripItemDisplayStyle.Text;
        }
        tray.Visible = true;
    }
    public void Update(bool drawing)
    {
        tray.Text = "penflow · " + T(drawing ? "Drawing mode" : "Mouse mode");
        ((Forms.ToolStripMenuItem)menu.Items[1]).Checked = drawing;
        ((Forms.ToolStripMenuItem)menu.Items[2]).Checked = !drawing;
    }
    public void Dispose() { tray.Visible = false; tray.Dispose(); menu.Dispose(); icon.Dispose(); }
}
