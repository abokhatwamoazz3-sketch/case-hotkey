using CaseHotkey.Core;

namespace CaseHotkey.App;

/// <summary>Hotkeys and options. Changes apply when you press Save.</summary>
internal sealed class SettingsForm : Form
{
    private readonly Dictionary<CaseAction, TextBox> _hotkeyBoxes = new();
    private readonly CheckBox _acronyms = new() { Text = "Keep words that are already ALL CAPS (like NASA) in Title and Sentence case", AutoSize = true };
    private readonly CheckBox _loneI = new() { Text = "Sentence case: write a lone \"i\" as \"I\" (English)", AutoSize = true };
    private readonly CheckBox _language = new() { Text = "Use my Windows language's upper/lower rules (for example Turkish i and \u0130)", AutoSize = true };
    private readonly CheckBox _notes = new() { Text = "Show a short note when nothing was selected", AutoSize = true };
    private readonly TextBox _smallWords = new() { Width = 420 };
    private readonly NumericUpDown _copyWait = new() { Minimum = CaseHotkeySettings.MinWaitMs, Maximum = CaseHotkeySettings.MaxWaitMs, Increment = 50, Width = 80 };
    private readonly NumericUpDown _restoreDelay = new() { Minimum = CaseHotkeySettings.MinWaitMs, Maximum = CaseHotkeySettings.MaxWaitMs, Increment = 50, Width = 80 };
    private readonly Label _status = new() { AutoSize = true, ForeColor = Color.Firebrick, MaximumSize = new Size(560, 0) };

    /// <summary>Called with the new settings; returns the hotkeys that could not be registered.</summary>
    public event Func<CaseHotkeySettings, List<string>>? Saved;

    public SettingsForm(CaseHotkeySettings current)
    {
        Text = "case-hotkey settings";
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Padding = new Padding(12);

        var layout = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        void Row(string label, Control c)
        {
            layout.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 12, 6) });
            layout.Controls.Add(c);
        }
        void Wide(Control c) { layout.Controls.Add(c); layout.SetColumnSpan(c, 2); }

        Wide(new Label { Text = "Select text in any app, then press a hotkey. Leave a box empty to turn that hotkey off.", AutoSize = true, Margin = new Padding(0, 0, 0, 8) });
        foreach (var (action, text) in current.Hotkeys())
        {
            var box = new TextBox { Text = text, Width = 160 };
            _hotkeyBoxes[action] = box;
            Row(action.Label(), box);
        }

        _acronyms.Checked = current.KeepAcronyms;
        _loneI.Checked = current.CapitalizeLoneI;
        _language.Checked = current.UseSystemLanguageRules;
        _notes.Checked = current.ShowNotes;
        _smallWords.Text = string.Join(", ", current.SmallWords);
        _copyWait.Value = current.CopyWaitMs;
        _restoreDelay.Value = current.RestoreDelayMs;

        Wide(_acronyms);
        Wide(_loneI);
        Wide(_language);
        Wide(_notes);
        Row("Title Case keeps these lower case", _smallWords);
        Row("Wait for the copy (ms)", _copyWait);
        Row("Wait before restoring the clipboard (ms)", _restoreDelay);

        var tryBox = new TextBox { Text = "select me and try a hotkey", Width = 420 };
        Row("Try it here", tryBox);

        var save = new Button { Text = "Save", AutoSize = true };
        var close = new Button { Text = "Close", AutoSize = true, DialogResult = DialogResult.Cancel };
        var defaults = new Button { Text = "Default hotkeys", AutoSize = true };
        save.Click += (_, _) => DoSave();
        close.Click += (_, _) => Close();
        defaults.Click += (_, _) =>
        {
            foreach (var (action, text) in new CaseHotkeySettings().Hotkeys()) _hotkeyBoxes[action].Text = text;
        };
        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 10, 0, 0) };
        buttons.Controls.AddRange(new Control[] { save, close, defaults });
        Wide(buttons);
        Wide(_status);

        AcceptButton = save;
        CancelButton = close;
        Controls.Add(layout);
    }

    private void DoSave()
    {
        var s = new CaseHotkeySettings
        {
            UpperHotkey = _hotkeyBoxes[CaseAction.Upper].Text.Trim(),
            LowerHotkey = _hotkeyBoxes[CaseAction.Lower].Text.Trim(),
            TitleHotkey = _hotkeyBoxes[CaseAction.Title].Text.Trim(),
            SentenceHotkey = _hotkeyBoxes[CaseAction.Sentence].Text.Trim(),
            CycleHotkey = _hotkeyBoxes[CaseAction.Cycle].Text.Trim(),
            KeepAcronyms = _acronyms.Checked,
            CapitalizeLoneI = _loneI.Checked,
            UseSystemLanguageRules = _language.Checked,
            ShowNotes = _notes.Checked,
            SmallWords = _smallWords.Text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList(),
            CopyWaitMs = (int)_copyWait.Value,
            RestoreDelayMs = (int)_restoreDelay.Value,
        };
        var problems = s.CheckHotkeys();
        if (problems.Count > 0)
        {
            _status.ForeColor = Color.Firebrick;
            _status.Text = "Not saved: " + string.Join(" ", problems);
            return;
        }
        var notRegistered = Saved?.Invoke(s) ?? new List<string>();
        _status.ForeColor = notRegistered.Count > 0 ? Color.Firebrick : Color.ForestGreen;
        _status.Text = notRegistered.Count > 0 ? "Saved, but: " + string.Join(" ", notRegistered) : "Saved. The new hotkeys work now.";
    }
}
