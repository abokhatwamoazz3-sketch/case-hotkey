using CaseHotkey.Core;
using Xunit;

public class ClipboardPolicyTests
{
    private static readonly CaseOptions O = new();

    [Fact]
    public void Nothing_selected_when_the_clipboard_did_not_change()
    {
        var d = ClipboardPolicy.Decide(7, 7, "old clipboard text", TextCase.Upper, O);
        Assert.Equal(CopyOutcome.NothingSelected, d.Outcome);
        Assert.Null(d.NewText);
    }

    [Fact]
    public void Not_text_when_an_image_was_copied() =>
        Assert.Equal(CopyOutcome.NotText, ClipboardPolicy.Decide(7, 8, null, TextCase.Upper, O).Outcome);

    [Fact]
    public void Empty_copy_counts_as_nothing_selected() =>
        Assert.Equal(CopyOutcome.NothingSelected, ClipboardPolicy.Decide(7, 8, "", TextCase.Upper, O).Outcome);

    [Fact]
    public void Already_in_case_pastes_nothing()
    {
        var d = ClipboardPolicy.Decide(7, 8, "LOUD", TextCase.Upper, O);
        Assert.Equal(CopyOutcome.AlreadyInCase, d.Outcome);
        Assert.Null(d.NewText);
    }

    [Fact]
    public void Too_long_is_left_alone() =>
        Assert.Equal(CopyOutcome.TooLong, ClipboardPolicy.Decide(1, 2, new string('a', ClipboardPolicy.MaxChars + 1), TextCase.Upper, O).Outcome);

    [Fact]
    public void Pastes_the_converted_text()
    {
        var d = ClipboardPolicy.Decide(1, 2, "make me loud", TextCase.Upper, O);
        Assert.Equal(CopyOutcome.Paste, d.Outcome);
        Assert.Equal("MAKE ME LOUD", d.NewText);
    }

    [Fact]
    public void Cycle_picks_the_next_case()
    {
        Assert.Equal("MAKE ME", ClipboardPolicy.DecideCycle(1, 2, "make me", O).NewText);
        Assert.Equal(CopyOutcome.NothingSelected, ClipboardPolicy.DecideCycle(1, 1, "make me", O).Outcome);
        Assert.Equal(CopyOutcome.AlreadyInCase, ClipboardPolicy.DecideCycle(1, 2, "42", O).Outcome);
    }

    [Theory]
    [InlineData("Text", true)]
    [InlineData("UnicodeText", true)]
    [InlineData("HTML Format", true)]
    [InlineData("Rich Text Format", true)]
    [InlineData("Bitmap", true)]
    [InlineData("EnhancedMetafile", false)]
    [InlineData("Ole Private Data", false)]
    [InlineData("", false)]
    public void Saves_formats_that_can_be_put_back(string format, bool expected) =>
        Assert.Equal(expected, ClipboardPolicy.CanSaveFormat(format));
}

public class KeyPlanTests
{
    [Fact]
    public void Copy_releases_the_held_hotkey_keys_first()
    {
        var plan = KeyPlan.Copy(new[] { KeyPlan.Control, KeyPlan.Alt });
        // Mask key tap so Alt's release doesn't open a menu, then Alt and Ctrl up, then a clean Ctrl+C.
        Assert.Equal(new[]
        {
            new KeyEvent(KeyPlan.MaskKey, true), new KeyEvent(KeyPlan.MaskKey, false),
            new KeyEvent(KeyPlan.Alt, false), new KeyEvent(KeyPlan.Control, false),
            new KeyEvent(KeyPlan.Control, true), new KeyEvent(KeyPlan.C, true), new KeyEvent(KeyPlan.C, false), new KeyEvent(KeyPlan.Control, false),
        }, plan);
    }

    [Fact]
    public void No_mask_key_without_alt_or_win()
    {
        var plan = KeyPlan.Copy(new[] { KeyPlan.Control, KeyPlan.Shift });
        Assert.DoesNotContain(plan, e => e.Key == KeyPlan.MaskKey);
        Assert.Equal(new KeyEvent(KeyPlan.Shift, false), plan[0]);
    }

    [Fact]
    public void Nothing_held_means_a_plain_ctrl_c()
    {
        Assert.Equal(KeyPlan.CtrlPlus(KeyPlan.C), KeyPlan.Copy(Array.Empty<int>()));
    }

    [Fact]
    public void Every_key_pressed_is_released()
    {
        foreach (var plan in new[] { KeyPlan.Copy(new[] { KeyPlan.Alt, KeyPlan.LeftWin }), KeyPlan.Paste() })
        {
            var down = new HashSet<int>();
            foreach (var e in plan) { if (e.Down) down.Add(e.Key); else down.Remove(e.Key); }
            Assert.Empty(down);
        }
    }
}

public class SettingsTests
{
    [Fact]
    public void Defaults_have_no_problems()
    {
        var s = new CaseHotkeySettings();
        Assert.Empty(s.CheckHotkeys());
        Assert.Equal("Ctrl+Alt+U", s.UpperHotkey);
    }

    [Fact]
    public void Duplicate_and_bad_hotkeys_are_reported()
    {
        var s = new CaseHotkeySettings { LowerHotkey = "ctrl+alt+u", TitleHotkey = "Ctrl+Banana" };
        var p = s.CheckHotkeys();
        Assert.Equal(2, p.Count);
        Assert.Contains(p, x => x.Contains("both use Ctrl+Alt+U"));
        Assert.Contains(p, x => x.Contains("Banana"));
    }

    [Fact]
    public void Empty_hotkey_means_off()
    {
        var s = new CaseHotkeySettings { CycleHotkey = "" };
        Assert.Empty(s.CheckHotkeys());
    }

    [Fact]
    public void Normalize_clamps_and_cleans()
    {
        var s = new CaseHotkeySettings { CopyWaitMs = 1, RestoreDelayMs = 99999, SmallWords = new() { " of ", "OF", "", "the" } }.Normalize();
        Assert.Equal(CaseHotkeySettings.MinWaitMs, s.CopyWaitMs);
        Assert.Equal(CaseHotkeySettings.MaxWaitMs, s.RestoreDelayMs);
        Assert.Equal(new[] { "of", "the" }, s.SmallWords);
    }

    [Fact]
    public void Round_trips_through_json()
    {
        var path = Path.Combine(Path.GetTempPath(), "case-hotkey-test-" + Guid.NewGuid() + ".json");
        try
        {
            JsonFile.Save(path, new CaseHotkeySettings { TitleHotkey = "Ctrl+Shift+F9", KeepAcronyms = false });
            var back = JsonFile.Load<CaseHotkeySettings>(path);
            Assert.Equal("Ctrl+Shift+F9", back.TitleHotkey);
            Assert.False(back.KeepAcronyms);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Language_rules_are_only_used_when_turned_on()
    {
        var tr = new System.Globalization.CultureInfo("tr-TR");
        Assert.Null(new CaseHotkeySettings().ToOptions(tr).Culture);
        Assert.Equal(tr, new CaseHotkeySettings { UseSystemLanguageRules = true }.ToOptions(tr).Culture);
    }
}

public class AltGrTests
{
    [Theory]
    [InlineData("Ctrl+Alt+L", true)]
    [InlineData("Ctrl+Alt+Shift+L", false)]
    [InlineData("Ctrl+Shift+L", false)]
    [InlineData("Win+Alt+L", false)]
    public void Only_plain_ctrl_alt_can_clash(string text, bool expected)
    {
        Assert.True(HotkeyParser.TryParse(text, out var h, out _));
        Assert.Equal(expected, AltGr.CanClash(h));
    }
}
