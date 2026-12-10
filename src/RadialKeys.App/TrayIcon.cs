using System.Windows.Threading;
using RadialKeys.Core;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace RadialKeys.App;

internal sealed record ChoiceMenu(string Title, IReadOnlyList<(string Id, string Name)> Options, string Current, Action<string> Choose);

internal sealed class TrayIcon : IDisposable
{
    private const int TooltipLimit = 63;
    private readonly Forms.NotifyIcon icon;
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;

    public TrayIcon()
    {
        using var stream = typeof(TrayIcon).Assembly.GetManifestResourceStream("radialkeys.ico")!;
        icon = new Forms.NotifyIcon { Icon = new Drawing.Icon(stream), Visible = true };
    }

    public event Action? SettingsRequested;

    public event Action? ReloadRequested;

    public event Action? ExitRequested;

    public void Build(Localizer localizer, string hotkey, IReadOnlyList<ChoiceMenu> choices)
    {
        var tooltip = $"{localizer["app.name"]} · {hotkey}";
        icon.Text = tooltip.Length > TooltipLimit ? tooltip[..TooltipLimit] : tooltip;

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(new Forms.ToolStripMenuItem($"{localizer["tray.open"]}: {hotkey}") { Enabled = false });
        menu.Items.Add(new Forms.ToolStripSeparator());

        foreach (var choice in choices)
            menu.Items.Add(Choices(choice));
        menu.Items.Add(localizer["tray.settings"], null, (_, _) => Later(() => SettingsRequested?.Invoke()));
        menu.Items.Add(localizer["tray.reload"], null, (_, _) => Later(() => ReloadRequested?.Invoke()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(localizer["tray.exit"], null, (_, _) => Later(() => ExitRequested?.Invoke()));

        var previous = icon.ContextMenuStrip;
        icon.ContextMenuStrip = menu;
        previous?.Dispose();
    }

    /// <summary>
    /// Runs after the click returns: the handlers rebuild this very menu, and an exception thrown inside a
    /// Windows Forms click would get its own crash dialog instead of reaching the log.
    /// </summary>
    private void Later(Action action) => dispatcher.BeginInvoke(action);

    private Forms.ToolStripMenuItem Choices(ChoiceMenu choice)
    {
        var item = new Forms.ToolStripMenuItem(choice.Title);
        foreach (var (id, name) in choice.Options)
        {
            item.DropDownItems.Add(new Forms.ToolStripMenuItem(name, null, (_, _) => Later(() => choice.Choose(id)))
            {
                Checked = string.Equals(id, choice.Current, StringComparison.OrdinalIgnoreCase),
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
