using System.Text.Json;
using RadialKeys.Core;

namespace RadialKeys.Core.Tests;

public sealed class ButtonSettingsTests : IDisposable
{
    private readonly string home = Directory.CreateTempSubdirectory("radialkeys-").FullName;

    private string Path => AppPaths.Settings(home);

    [Fact]
    public void Settings_written_before_buttons_existed_keep_the_original_buttons()
    {
        File.WriteAllText(Path, """{ "control": "stick" }""");
        var buttons = SettingsStore.Load(Path).Buttons;
        Assert.Equal(ButtonAction.Close, buttons.Right.Action);
        Assert.Equal(ButtonAction.Enter, buttons.Middle.Action);
        Assert.Equal(ButtonAction.Backspace, buttons.Back.Action);
        Assert.Equal(ButtonAction.Space, buttons.Forward.Action);
        Assert.Equal(ButtonAction.Left, buttons.WheelLeft.Action);
        Assert.Equal(ButtonAction.Right, buttons.WheelRight.Action);
    }

    [Fact]
    public void Buttons_left_out_keep_their_default()
    {
        File.WriteAllText(Path, """{ "buttons": { "back": "shift", "wheelLeft": "page:accents", "middle": "NextPage" } }""");
        var buttons = SettingsStore.Load(Path).Buttons;
        Assert.Equal(ButtonBinding.ToPage("upper"), buttons.Back);
        Assert.Equal(ButtonBinding.ToPage("accents"), buttons.WheelLeft);
        Assert.Equal(ButtonAction.NextPage, buttons.Middle.Action);
        Assert.Equal(ButtonAction.Space, buttons.Forward.Action);
    }

    [Fact]
    public void Null_buttons_fall_back_to_the_defaults()
    {
        File.WriteAllText(Path, """{ "buttons": null }""");
        Assert.Equal(ButtonAction.Enter, SettingsStore.Load(Path).Buttons.Middle.Action);
    }

    [Fact]
    public void Saved_settings_read_back_the_same()
    {
        var settings = new AppSettings();
        settings.Buttons.Back = ButtonBinding.ToPage("upper");
        settings.Buttons.Forward = ButtonBinding.ToPage("symbols");
        settings.Buttons.Middle = ButtonBinding.ToPage("accents");
        settings.Buttons.WheelLeft = ButtonAction.PreviousPage;
        SettingsStore.Save(Path, settings);

        var text = File.ReadAllText(Path);
        Assert.Contains("\"back\": \"shift\"", text);
        Assert.Contains("\"forward\": \"symbols\"", text);
        Assert.Contains("\"middle\": \"page:accents\"", text);
        Assert.Contains("\"wheelLeft\": \"previousPage\"", text);

        var buttons = SettingsStore.Load(Path).Buttons;
        Assert.Equal(settings.Buttons.Back, buttons.Back);
        Assert.Equal(settings.Buttons.Middle, buttons.Middle);
        Assert.Equal(settings.Buttons.WheelLeft, buttons.WheelLeft);
    }

    [Theory]
    [InlineData("\"shft\"")]
    [InlineData("\"page\"")]
    [InlineData("\"page:\"")]
    [InlineData("\"3\"")]
    [InlineData("\"\"")]
    public void Unknown_action_is_reported_by_name(string value)
    {
        File.WriteAllText(Path, $$"""{ "buttons": { "back": {{value}} } }""");
        var error = Assert.Throws<JsonException>(() => SettingsStore.Load(Path));
        Assert.StartsWith("Unknown button action", error.Message);
    }

    [Fact]
    public void Action_that_is_not_text_says_what_to_write()
    {
        File.WriteAllText(Path, """{ "buttons": { "back": 3 } }""");
        var error = Assert.Throws<JsonException>(() => SettingsStore.Load(Path));
        Assert.Contains("in quotes", error.Message);
    }

    [Fact]
    public void Legend_names_the_button_that_does_the_action()
    {
        var buttons = new ButtonSettings();
        Assert.Equal("forward", buttons.ButtonFor(ButtonAction.Space));
        Assert.Equal("middle", buttons.ButtonFor(ButtonAction.Enter));

        buttons.Forward = ButtonBinding.ToPage("upper");
        buttons.WheelRight = ButtonAction.Space;
        Assert.Equal("wheel-right", buttons.ButtonFor(ButtonAction.Space));

        // Right click picks a key in joystick mode, so it cannot be what the legend points to.
        buttons.Middle = ButtonAction.None;
        buttons.Right = ButtonAction.Enter;
        Assert.Null(buttons.ButtonFor(ButtonAction.Enter));
    }

    public void Dispose() => Directory.Delete(home, recursive: true);
}
