using CaseHotkey.Core;

namespace CaseHotkey.App;

/// <summary>A hidden window that receives the app's global hotkeys, one id per action.</summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int BaseId = 0x4348;
    private readonly HashSet<int> _registered = new();
    public event Action<CaseAction>? Pressed;

    public HotkeyWindow() => CreateHandle(new CreateParams());

    /// <summary>Returns false when another app already uses the combination.</summary>
    public bool Register(CaseAction action, Hotkey hotkey)
    {
        var id = BaseId + (int)action;
        if (_registered.Remove(id)) Native.UnregisterHotKey(Handle, id);
        if (!Native.RegisterHotKey(Handle, id, (uint)hotkey.Modifiers | Native.MOD_NOREPEAT, (uint)hotkey.Key)) return false;
        _registered.Add(id);
        return true;
    }

    public void UnregisterAll()
    {
        foreach (var id in _registered) Native.UnregisterHotKey(Handle, id);
        _registered.Clear();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY)
        {
            var action = (CaseAction)(m.WParam.ToInt32() - BaseId);
            if (Enum.IsDefined(action)) Pressed?.Invoke(action);
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}
