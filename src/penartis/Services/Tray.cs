using System.Drawing;
using Forms = System.Windows.Forms;
using static penartis.Views.Design;

namespace penartis.Services;

internal sealed class Tray : IDisposable
{
    readonly Forms.NotifyIcon tray = new();
    readonly Icon icon;
    readonly Forms.ContextMenuStrip menu = new();
    public Tray(Action<char> command)
    {
        using var resource = System.Windows.Application.GetResourceStream(new Uri("/penartis;component/Resources/penartis.ico", UriKind.Relative)).Stream;
        icon = new Icon(resource, 32, 32);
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
        tray.Text = "Penartis · " + T(drawing ? "Drawing mode" : "Mouse mode");
        ((Forms.ToolStripMenuItem)menu.Items[1]).Checked = drawing;
        ((Forms.ToolStripMenuItem)menu.Items[2]).Checked = !drawing;
    }
    public void Dispose() { tray.Visible = false; tray.Dispose(); menu.Dispose(); icon.Dispose(); }
}
