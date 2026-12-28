using System.Runtime.InteropServices;
using CaseHotkey.Core;

namespace CaseHotkey.App;

/// <summary>Reads which keys are held and sends key presses.</summary>
internal static class Keyboard
{
    public static List<int> HeldModifiers() =>
        KeyPlan.Modifiers.Where(k => (Native.GetAsyncKeyState(k) & 0x8000) != 0).ToList();

    /// <summary>Waits up to <paramref name="maxMs"/> for the user to let go of the hotkey.</summary>
    public static async Task<List<int>> WaitForRelease(int maxMs)
    {
        var until = Environment.TickCount64 + maxMs;
        var held = HeldModifiers();
        while (held.Count > 0 && Environment.TickCount64 < until)
        {
            await Task.Delay(15);
            held = HeldModifiers();
        }
        return held;
    }

    public static void Send(IEnumerable<KeyEvent> events)
    {
        var inputs = events.Select(e => new Native.INPUT
        {
            type = Native.INPUT_KEYBOARD,
            u = new Native.InputUnion
            {
                ki = new Native.KEYBDINPUT
                {
                    wVk = (ushort)e.Key,
                    dwFlags = (e.Down ? 0 : Native.KEYEVENTF_KEYUP)
                        | (e.Key is KeyPlan.LeftWin or KeyPlan.RightWin ? Native.KEYEVENTF_EXTENDEDKEY : 0),
                },
            },
        }).ToArray();
        if (inputs.Length == 0) return;
        Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.INPUT>());
    }
}
