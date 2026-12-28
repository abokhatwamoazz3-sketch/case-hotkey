namespace CaseHotkey.Core;

/// <summary>Everything the user can change. Saved as JSON in %APPDATA%\case-hotkey\settings.json.</summary>
public sealed class CaseHotkeySettings
{
    public string UpperHotkey { get; set; } = "Ctrl+Alt+U";
    public string LowerHotkey { get; set; } = "Ctrl+Alt+L";
    public string TitleHotkey { get; set; } = "Ctrl+Alt+T";
    public string SentenceHotkey { get; set; } = "Ctrl+Alt+S";
    public string CycleHotkey { get; set; } = "Ctrl+Alt+K";

    public bool KeepAcronyms { get; set; } = true;
    public bool CapitalizeLoneI { get; set; } = true;
    /// <summary>Use the Windows language's upper/lower rules (Turkish i, for example) instead of the neutral ones.</summary>
    public bool UseSystemLanguageRules { get; set; } = false;
    public List<string> SmallWords { get; set; } = new(CaseOptions.DefaultSmallWords);

    /// <summary>How long to wait for the other app to copy, in milliseconds.</summary>
    public int CopyWaitMs { get; set; } = 400;
    /// <summary>How long to wait after pasting before the old clipboard is put back.</summary>
    public int RestoreDelayMs { get; set; } = 300;
    /// <summary>Show a small note in the tray when nothing was selected.</summary>
    public bool ShowNotes { get; set; } = true;

    public const int MinWaitMs = 50, MaxWaitMs = 3000;

    /// <summary>Puts every number back in its allowed range and fills in missing values.</summary>
    public CaseHotkeySettings Normalize()
    {
        CopyWaitMs = Math.Clamp(CopyWaitMs, MinWaitMs, MaxWaitMs);
        RestoreDelayMs = Math.Clamp(RestoreDelayMs, MinWaitMs, MaxWaitMs);
        SmallWords = (SmallWords ?? new List<string>())
            .Select(w => (w ?? "").Trim()).Where(w => w.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        UpperHotkey ??= ""; LowerHotkey ??= ""; TitleHotkey ??= ""; SentenceHotkey ??= ""; CycleHotkey ??= "";
        return this;
    }

    public CaseOptions ToOptions(System.Globalization.CultureInfo? systemCulture) => new()
    {
        KeepAcronyms = KeepAcronyms,
        CapitalizeLoneI = CapitalizeLoneI,
        SmallWords = new List<string>(SmallWords),
        Culture = UseSystemLanguageRules ? systemCulture : null,
    };

    /// <summary>The five actions with their hotkey text. An empty hotkey means "off".</summary>
    public IReadOnlyList<(CaseAction Action, string Hotkey)> Hotkeys() => new[]
    {
        (CaseAction.Upper, UpperHotkey), (CaseAction.Lower, LowerHotkey), (CaseAction.Title, TitleHotkey),
        (CaseAction.Sentence, SentenceHotkey), (CaseAction.Cycle, CycleHotkey),
    };

    /// <summary>Checks the hotkeys: each must parse (or be empty) and no two may be the same.
    /// Returns an empty list when all is well.</summary>
    public List<string> CheckHotkeys()
    {
        var problems = new List<string>();
        var seen = new Dictionary<Hotkey, CaseAction>();
        foreach (var (action, text) in Hotkeys())
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            if (!HotkeyParser.TryParse(text, out var hk, out var error)) { problems.Add($"{action}: {error}"); continue; }
            if (seen.TryGetValue(hk, out var other)) problems.Add($"{action} and {other} both use {hk}.");
            else seen[hk] = action;
        }
        return problems;
    }
}

public static class AltGr
{
    /// <summary>On many European keyboards the AltGr key types as Ctrl+Alt. A Ctrl+Alt+letter hotkey
    /// then takes that letter's AltGr character away (Polish AltGr+L types ł, for example).
    /// True when the hotkey is exactly Ctrl+Alt plus a key, the shape that can clash.</summary>
    public static bool CanClash(Hotkey h) => h.Modifiers == (HotkeyModifiers.Control | HotkeyModifiers.Alt);
}

public enum CaseAction { Upper, Lower, Title, Sentence, Cycle }

public static class CaseActionExtensions
{
    /// <summary>The case for a fixed action; null for Cycle, which picks one from the text.</summary>
    public static TextCase? Target(this CaseAction a) => a switch
    {
        CaseAction.Upper => TextCase.Upper,
        CaseAction.Lower => TextCase.Lower,
        CaseAction.Title => TextCase.Title,
        CaseAction.Sentence => TextCase.Sentence,
        _ => null,
    };

    public static string Label(this CaseAction a) => a switch
    {
        CaseAction.Upper => "UPPER CASE",
        CaseAction.Lower => "lower case",
        CaseAction.Title => "Title Case",
        CaseAction.Sentence => "Sentence case",
        _ => "Cycle through the cases",
    };
}
