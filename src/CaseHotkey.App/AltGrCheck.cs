using System.Text;
using CaseHotkey.Core;

namespace CaseHotkey.App;

/// <summary>Finds hotkeys that would take away a character typed with AltGr on one of the
/// keyboard layouts installed on this PC.</summary>
internal static class AltGrCheck
{
    public static List<string> Clashes(CaseHotkeySettings settings)
    {
        var found = new List<string>();
        foreach (var (action, text) in settings.Hotkeys())
        {
            if (!HotkeyParser.TryParse(text, out var hk, out _) || !AltGr.CanClash(hk)) continue;
            foreach (InputLanguage lang in InputLanguage.InstalledInputLanguages)
            {
                var ch = AltGrChar(hk.Key, lang.Handle);
                if (ch is null) continue;
                found.Add($"{hk} ({action.Label()}) takes away AltGr+{(char)hk.Key} = \"{ch}\" on your {lang.LayoutName} keyboard. Pick Ctrl+Alt+Shift+{(char)hk.Key} in Settings if you type that character.");
                break;
            }
        }
        return found;
    }

    private static string? AltGrChar(int vk, IntPtr hkl)
    {
        var state = new byte[256];
        state[0x11] = 0x80; // Ctrl
        state[0x12] = 0x80; // Alt
        state[0xA2] = 0x80; // left Ctrl
        state[0xA5] = 0x80; // right Alt, which is AltGr
        var scan = Native.MapVirtualKeyEx((uint)vk, 0, hkl);
        var sb = new StringBuilder(8);
        // Flag 0x4: do not change the keyboard state (Windows 10 1607 and later).
        var n = Native.ToUnicodeEx((uint)vk, scan, state, sb, sb.Capacity, 0x4, hkl);
        if (n <= 0) return null;
        var s = sb.ToString(0, n);
        return s.Any(c => !char.IsControl(c)) ? s : null;
    }
}
