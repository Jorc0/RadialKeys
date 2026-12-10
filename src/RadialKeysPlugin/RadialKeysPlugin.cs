using RadialKeys.Core;

namespace Loupedeck.RadialKeysPlugin;

public class RadialKeysPlugin : Plugin
{
    private const string AppName = "RadialKeys";

    public override bool UsesApplicationApiOnly => true;

    public override bool HasNoApplication => true;

    internal AppConnection? Connection { get; private set; }

    public override void Load()
    {
        // The service loads plugins from memory, so Assembly.Location is empty; AssemblyFilePath is the real path.
        var appPath = Path.Combine(Path.GetDirectoryName(AssemblyFilePath)!, "app", AppName + ".exe");
        Connection = new AppConnection(appPath, name => PluginEvents.RaiseEvent(name), Log);
        Connection.Start();
    }

    public override void Unload()
    {
        Connection?.Dispose();
        Connection = null;
    }

    public override bool Uninstall()
    {
        AppConnection.QuitApp(AppName);
        return true;
    }
}

/// <summary>
/// Logi Plugin Service refuses to load a plugin assembly without a <see cref="ClientApplication"/>,
/// even when <see cref="Plugin.HasNoApplication"/> is true.
/// </summary>
public class RadialKeysApplication : ClientApplication
{
    protected override string GetProcessName() => string.Empty;

    protected override string GetBundleName() => string.Empty;

    public override ClientApplicationStatus GetApplicationStatus() => ClientApplicationStatus.Unknown;
}

public class ToggleKeyboardCommand : PluginDynamicCommand
{
    public ToggleKeyboardCommand()
        : base(displayName: "Radial keyboard", description: "Opens or closes the radial keyboard", groupName: "Keyboard")
    {
    }

    protected override void RunCommand(string actionParameter) =>
        (Plugin as RadialKeysPlugin)?.Connection?.Send(Protocol.Toggle);
}
