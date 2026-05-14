using System.Text.Json.Serialization;
using System.Windows.Forms;
using MouseAction.Interop;

namespace MouseAction.Models;

public sealed class HotkeyDefinition
{
    public Keys Key { get; set; } = Keys.V;

    public HotkeyModifiers Modifiers { get; set; } = HotkeyModifiers.Control | HotkeyModifiers.Shift;

    [JsonIgnore]
    public bool IsEmpty => Key == Keys.None;

    public HotkeyDefinition Clone()
    {
        return new HotkeyDefinition
        {
            Key = Key,
            Modifiers = Modifiers
        };
    }

    public override string ToString()
    {
        if (IsEmpty)
        {
            return "Not set";
        }

        var parts = new List<string>(4);

        if (Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Win))
        {
            parts.Add("Win");
        }

        parts.Add(Key.ToString());
        return string.Join(" + ", parts);
    }

    public static HotkeyDefinition Default() => new();
}
