namespace CaseHotkey.Core;

/// <summary>One key press or release to send. Key is a Windows virtual-key code.</summary>
public readonly record struct KeyEvent(int Key, bool Down);

/// <summary>Builds the key presses the app sends. The user is still holding the hotkey
/// (for example Ctrl+Alt) when it fires. Sending Ctrl+C then would really be Ctrl+Alt+C, so the
/// held keys are released first, and only Ctrl is pressed again for the copy and the paste.</summary>
public static class KeyPlan
{
    public const int Shift = 0x10, Control = 0x11, Alt = 0x12, LeftWin = 0x5B, RightWin = 0x5C;
    public const int C = 0x43, V = 0x56, MaskKey = 0xE8;

    /// <summary>The modifier keys that can be held, in the order they are released.</summary>
    public static readonly IReadOnlyList<int> Modifiers = new[] { Alt, Shift, LeftWin, RightWin, Control };

    /// <summary>Key releases for the modifiers that are still held down.</summary>
    public static List<KeyEvent> ReleaseHeld(IEnumerable<int> heldKeys)
    {
        var held = new HashSet<int>(heldKeys);
        return Modifiers.Where(held.Contains).Select(k => new KeyEvent(k, false)).ToList();
    }

    /// <summary>Ctrl down, letter down, letter up, Ctrl up.</summary>
    public static List<KeyEvent> CtrlPlus(int letter) => new()
    {
        new(Control, true), new(letter, true), new(letter, false), new(Control, false),
    };

    /// <summary>Releasing Alt alone opens the menu bar in many apps. A tap of an unused key
    /// (0xE8 is unassigned by Windows) in between stops that.</summary>
    public static List<KeyEvent> MenuGuard(IEnumerable<int> heldKeys)
    {
        var held = heldKeys.ToList();
        if (!held.Contains(Alt) && !held.Contains(LeftWin) && !held.Contains(RightWin)) return new();
        return new() { new(MaskKey, true), new(MaskKey, false) };
    }

    /// <summary>Everything to send for the copy, starting with the hotkey still held.</summary>
    public static List<KeyEvent> Copy(IEnumerable<int> heldKeys)
    {
        var held = heldKeys.ToList();
        var plan = MenuGuard(held);
        plan.AddRange(ReleaseHeld(held));
        plan.AddRange(CtrlPlus(C));
        return plan;
    }

    public static List<KeyEvent> Paste() => CtrlPlus(V);
}
