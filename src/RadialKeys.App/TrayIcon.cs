using RadialKeys.Core;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace RadialKeys.App;

internal sealed class TrayIcon : IDisposable
{
    private const int TooltipLimit = 63;
    private readonly Forms.NotifyIcon icon;

    public TrayIcon()
    {
        using var stream = typeof(TrayIcon).Assembly.GetManifestResourceStream("radialkeys.ico")!;
        icon = new Forms.NotifyIcon { Icon = new Drawing.Icon(stream), Visible = true };
    }

    public event Action<string>? LayoutRequested;

    public event Action? SettingsRequested;

    public event Action? ReloadRequested;

    public event Action? ExitRequested;

    public void Build(Localizer localizer, string hotkey, IReadOnlyList<(string Id, string Name)> layouts, string currentLayout)
    {
        var tooltip = $"{localizer["app.name"]} · {hotkey}";
        icon.Text = tooltip.Length > TooltipLimit ? tooltip[..TooltipLimit] : tooltip;

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(new Forms.ToolStripMenuItem($"{localizer["tray.open"]}: {hotkey}") { Enabled = false });
        menu.Items.Add(new Forms.ToolStripSeparator());

        var layoutMenu = new Forms.ToolStripMenuItem(localizer["tray.layout"]);
        foreach (var (id, name) in layouts)
        {
            layoutMenu.DropDownItems.Add(new Forms.ToolStripMenuItem(name, null, (_, _) => LayoutRequested?.Invoke(id))
            {
                Checked = string.Equals(id, currentLayout, StringComparison.OrdinalIgnoreCase),
            });
        }

        menu.Items.Add(layoutMenu);
        menu.Items.Add(localizer["tray.settings"], null, (_, _) => SettingsRequested?.Invoke());
        menu.Items.Add(localizer["tray.reload"], null, (_, _) => ReloadRequested?.Invoke());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(localizer["tray.exit"], null, (_, _) => ExitRequested?.Invoke());

        var previous = icon.ContextMenuStrip;
        icon.ContextMenuStrip = menu;
        previous?.Dispose();
    }

    public void Notify(string text, bool warning = false) =>
        icon.ShowBalloonTip(5000, "RadialKeys", text, warning ? Forms.ToolTipIcon.Warning : Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        icon.Visible = false;
        icon.ContextMenuStrip?.Dispose();
        icon.Dispose();
    }
}
