using System.Text.Json;
using System.Text.Json.Serialization;

namespace RadialKeys.Core;

public enum ButtonAction
{
    None,
    Enter,
    Backspace,
    Space,
    Left,
    Right,
    NextPage,
    PreviousPage,
    Close,
    Page,
}

/// <summary>
/// What a mouse button does while the keyboard is open. In the settings file it is one word: the name of an
/// action, or <c>page:&lt;id&gt;</c> to borrow that page of the layout (see <see cref="PageSwitch"/>).
/// <c>shift</c> and <c>symbols</c> are short for the pages <c>upper</c> and <c>symbols</c>.
/// </summary>
[JsonConverter(typeof(ButtonBindingConverter))]
public readonly record struct ButtonBinding(ButtonAction Action, string? Page = null)
{
    private const string PagePrefix = "page:";

    private static readonly (string Alias, string Page)[] Aliases = [("shift", "upper"), ("symbols", "symbols")];

    public static implicit operator ButtonBinding(ButtonAction action) => new(action);

    public static ButtonBinding ToPage(string id) => new(ButtonAction.Page, id);

    public static bool TryParse(string? text, out ButtonBinding binding)
    {
        binding = default;
        text = text?.Trim();
        if (string.IsNullOrEmpty(text))
            return false;

        foreach (var (alias, page) in Aliases)
        {
            if (text.Equals(alias, StringComparison.OrdinalIgnoreCase))
            {
                binding = ToPage(page);
                return true;
            }
        }

        if (text.StartsWith(PagePrefix, StringComparison.OrdinalIgnoreCase))
        {
            var id = text[PagePrefix.Length..].Trim();
            if (id.Length == 0)
                return false;
            binding = ToPage(id);
            return true;
        }

        // Enum.TryParse would also take numbers.
        if (!text.All(char.IsAsciiLetter) || !Enum.TryParse<ButtonAction>(text, ignoreCase: true, out var action) || action == ButtonAction.Page)
            return false;

        binding = action;
        return true;
    }

    public override string ToString()
    {
        if (Action != ButtonAction.Page)
            return JsonNamingPolicy.CamelCase.ConvertName(Action.ToString());

        foreach (var (alias, page) in Aliases)
        {
            if (page == Page)
                return alias;
        }

        return PagePrefix + Page;
    }
}

/// <summary>
/// The buttons that can be given another job. Left click and the wheel are the keyboard's own controls and stay
/// fixed. In joystick mode the right button picks a key, so <see cref="Right"/> only counts in pointer mode.
/// </summary>
public sealed class ButtonSettings
{
    public ButtonBinding Right { get; set; } = ButtonAction.Close;

    public ButtonBinding Middle { get; set; } = ButtonAction.Enter;

    public ButtonBinding Back { get; set; } = ButtonAction.Backspace;

    public ButtonBinding Forward { get; set; } = ButtonAction.Space;

    public ButtonBinding WheelLeft { get; set; } = ButtonAction.Left;

    public ButtonBinding WheelRight { get; set; } = ButtonAction.Right;

    /// <summary>
    /// The button that does <paramref name="action"/> in both control modes, as the name used in the translation
    /// keys (<c>button.&lt;name&gt;</c>), or null when none does.
    /// </summary>
    public string? ButtonFor(ButtonAction action)
    {
        ReadOnlySpan<(string Name, ButtonBinding Binding)> buttons =
        [
            ("middle", Middle),
            ("back", Back),
            ("forward", Forward),
            ("wheel-left", WheelLeft),
            ("wheel-right", WheelRight),
        ];
        foreach (var (name, binding) in buttons)
        {
            if (binding.Action == action)
                return name;
        }

        return null;
    }
}

internal sealed class ButtonBindingConverter : JsonConverter<ButtonBinding>
{
    public override ButtonBinding Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("A button action is a word in quotes, such as \"shift\" or \"none\".");

        var written = reader.GetString();
        return ButtonBinding.TryParse(written, out var binding)
            ? binding
            : throw new JsonException($"Unknown button action \"{written}\".");
    }

    public override void Write(Utf8JsonWriter writer, ButtonBinding value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
