using CaseHotkey.Core;

namespace CaseHotkey.App;

/// <summary>The tray icon and its menu. Owns the hotkeys and stops everything on exit.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private readonly string _settingsPath = Path.Combine(JsonFile.DefaultFolder("case-hotkey"), "settings.json");
    private readonly string _exePath = Environment.ProcessPath ?? Application.ExecutablePath;
    private readonly HotkeyWindow _hotkeys = new();
    private readonly CaseWorker _worker = new();
    private readonly NotifyIcon _tray = new();
    private readonly Icon _onIcon = TrayIcons.Make(Color.FromArgb(40, 90, 200));
    private readonly Icon _offIcon = TrayIcons.Make(Color.Gray);
    private readonly ToolStripMenuItem _pauseItem = new("Pause");
    private readonly ToolStripMenuItem _startupItem = new("Start with Windows");
    private CaseHotkeySettings _settings;
    private bool _paused;
    private SettingsForm? _settingsForm;

    public TrayContext()
    {
        _settings = JsonFile.Load<CaseHotkeySettings>(_settingsPath).Normalize();
        _hotkeys.Pressed += OnHotkey;
        _worker.Note += text => _tray.ShowBalloonTip(3000, "case-hotkey", text, ToolTipIcon.Info);

        _pauseItem.Click += (_, _) => { _paused = !_paused; ApplyHotkeys(); };
        _startupItem.Click += (_, _) => ToggleStartup();
        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings and hotkeys...", null, (_, _) => ShowSettings());
        menu.Items.Add(_pauseItem);
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => _startupItem.Checked = StartupRegistry.IsEnabled(_exePath);
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowSettings();
        _tray.Visible = true;

        var problems = ApplyHotkeys();
        try { problems.AddRange(AltGrCheck.Clashes(_settings)); } catch { /* the check is only a hint */ }
        if (problems.Count > 0)
            _tray.ShowBalloonTip(6000, "case-hotkey", string.Join("\n", problems), ToolTipIcon.Warning);
        else if (!Environment.GetCommandLineArgs().Contains(StartupEntry.Argument))
            _tray.ShowBalloonTip(4000, "case-hotkey is running",
                $"Select text anywhere and press {_settings.UpperHotkey} for UPPER CASE. Double-click the \"Aa\" icon for all hotkeys.", ToolTipIcon.Info);
    }

    /// <summary>Registers every hotkey. Returns one line per hotkey that could not be used.</summary>
    private List<string> ApplyHotkeys()
    {
        _hotkeys.UnregisterAll();
        var problems = new List<string>();
        if (!_paused)
        {
            foreach (var (action, text) in _settings.Hotkeys())
            {
                if (string.IsNullOrWhiteSpace(text)) continue;
                if (!HotkeyParser.TryParse(text, out var hk, out var error)) { problems.Add($"{action.Label()}: {error}"); continue; }
                if (!_hotkeys.Register(action, hk)) problems.Add($"{hk} ({action.Label()}) is already used by another app. Pick another one in Settings.");
            }
        }
        _pauseItem.Text = _paused ? "Resume" : "Pause";
        _tray.Icon = _paused ? _offIcon : _onIcon;
        _tray.Text = _paused ? "case-hotkey: paused" : "case-hotkey: select text, then press a hotkey";
        return problems;
    }

    private async void OnHotkey(CaseAction action)
    {
        if (_paused) return;
        await _worker.Run(action, _settings);
    }

    private void ToggleStartup()
    {
        try
        {
            if (StartupRegistry.IsEnabled(_exePath)) StartupRegistry.Disable();
            else StartupRegistry.Enable(_exePath);
        }
        catch (Exception e)
        {
            MessageBox.Show("Could not change the startup setting: " + e.Message, "case-hotkey");
        }
    }

    private void ShowSettings()
    {
        if (_settingsForm is { IsDisposed: false }) { _settingsForm.Activate(); return; }
        _settingsForm = new SettingsForm(_settings);
        _settingsForm.Saved += s =>
        {
            _settings = s.Normalize();
            try { JsonFile.Save(_settingsPath, _settings); }
            catch (Exception e) { MessageBox.Show("Could not save the settings: " + e.Message, "case-hotkey"); }
            var notUsable = ApplyHotkeys();
            try { notUsable.AddRange(AltGrCheck.Clashes(_settings)); } catch { }
            return notUsable;
        };
        _settingsForm.Show();
    }

    protected override void ExitThreadCore()
    {
        _tray.Visible = false;
        _tray.Dispose();
        _hotkeys.Dispose();
        _onIcon.Dispose();
        _offIcon.Dispose();
        base.ExitThreadCore();
    }
}
