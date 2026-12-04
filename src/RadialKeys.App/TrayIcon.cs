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

    public event Action<string>? ThemeRequested;

    public event Action? SettingsRequested;

    public event Action? ReloadRequested;

    public event Action? ExitRequested;

    public void Build(
        Localizer localizer,
        string hotkey,
        IReadOnlyList<(string Id, string Name)> layouts,
        string currentLayout,
        IReadOnlyList<(string Id, string Name)> themes,
        string currentTheme)
    {
        var tooltip = $"{localizer["app.name"]} · {hotkey}";
        icon.Text = tooltip.Length > TooltipLimit ? tooltip[..TooltipLimit] : tooltip;

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(new Forms.ToolStripMenuItem($"{localizer["tray.open"]}: {hotkey}") { Enabled = false });
        menu.Items.Add(new Forms.ToolStripSeparator());

        menu.Items.Add(Choices(localizer["tray.layout"], layouts, currentLayout, id => LayoutRequested?.Invoke(id)));
        menu.Items.Add(Choices(localizer["tray.theme"], themes, currentTheme, id => ThemeRequested?.Invoke(id)));
        menu.Items.Add(localizer["tray.settings"], null, (_, _) => SettingsRequested?.Invoke());
        menu.Items.Add(localizer["tray.reload"], null, (_, _) => ReloadRequested?.Invoke());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(localizer["tray.exit"], null, (_, _) => ExitRequested?.Invoke());

        var previous = icon.ContextMenuStrip;
        icon.ContextMenuStrip = menu;
        previous?.Dispose();
    }

    private static Forms.ToolStripMenuItem Choices(string title, IReadOnlyList<(string Id, string Name)> options, string current, Action<string> choose)
    {
        var item = new Forms.ToolStripMenuItem(title);
        foreach (var (id, name) in options)
        {
            item.DropDownItems.Add(new Forms.ToolStripMenuItem(name, null, (_, _) => choose(id))
            {
                Checked = string.Equals(id, current, StringComparison.OrdinalIgnoreCase),
            });
        }

        return item;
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
