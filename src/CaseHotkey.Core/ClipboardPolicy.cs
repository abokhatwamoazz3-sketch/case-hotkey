namespace CaseHotkey.Core;

/// <summary>What to do after the app pressed Ctrl+C in the other window.</summary>
public enum CopyOutcome
{
    /// <summary>Paste the new text, then put the old clipboard back.</summary>
    Paste,
    /// <summary>Nothing was copied (no selection, or the app ignores Ctrl+C). Touch nothing.</summary>
    NothingSelected,
    /// <summary>Something was copied, but it is not text (an image, a file).</summary>
    NotText,
    /// <summary>The text is already in that case. Paste nothing, put the old clipboard back.</summary>
    AlreadyInCase,
    /// <summary>The selection is too big to change safely in one go.</summary>
    TooLong,
}

public sealed record CopyDecision(CopyOutcome Outcome, string? NewText, string Message);

/// <summary>The rules around the clipboard. Kept free of Windows calls so they can be tested.</summary>
public static class ClipboardPolicy
{
    /// <summary>One million characters: about a 500-page book. Bigger selections are left alone.</summary>
    public const int MaxChars = 1_000_000;

    /// <summary>Decides what to do with the copied selection.</summary>
    /// <param name="sequenceBefore">GetClipboardSequenceNumber before Ctrl+C.</param>
    /// <param name="sequenceAfter">The same number after waiting for the copy.</param>
    /// <param name="copiedText">The clipboard text after the copy, or null when it holds no text.</param>
    public static CopyDecision Decide(uint sequenceBefore, uint sequenceAfter, string? copiedText, TextCase target, CaseOptions options)
    {
        if (sequenceAfter == sequenceBefore)
            return new(CopyOutcome.NothingSelected, null, "Nothing was selected, or this app doesn't copy with Ctrl+C.");
        if (copiedText is null)
            return new(CopyOutcome.NotText, null, "The selection isn't text.");
        if (copiedText.Length == 0)
            return new(CopyOutcome.NothingSelected, null, "Nothing was selected.");
        if (copiedText.Length > MaxChars)
            return new(CopyOutcome.TooLong, null, $"The selection is longer than {MaxChars:N0} characters, so it was left alone.");
        var converted = CaseConverter.Convert(copiedText, target, options);
        if (converted == copiedText)
            return new(CopyOutcome.AlreadyInCase, null, "The text is already in that case.");
        return new(CopyOutcome.Paste, converted, "");
    }

    /// <summary>Same as <see cref="Decide"/>, for the cycle hotkey: picks the next case from the text.</summary>
    public static CopyDecision DecideCycle(uint sequenceBefore, uint sequenceAfter, string? copiedText, CaseOptions options)
    {
        if (sequenceAfter == sequenceBefore || copiedText is null || copiedText.Length == 0 || copiedText.Length > MaxChars)
            return Decide(sequenceBefore, sequenceAfter, copiedText, TextCase.Upper, options);
        var next = CaseConverter.NextInCycle(copiedText, options);
        if (next is null) return new(CopyOutcome.AlreadyInCase, null, "There are no letters to change.");
        return Decide(sequenceBefore, sequenceAfter, copiedText, next.Value, options);
    }

    /// <summary>Clipboard formats that are not copied when the old clipboard is saved.
    /// They hold handles or pointers that are only valid while the original data exists,
    /// or they are added again by Windows on its own.</summary>
    private static readonly HashSet<string> SkippedFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "EnhancedMetafile", "MetaFilePict", "Object Descriptor", "Link Source Descriptor",
        "Embed Source", "Link Source", "Ole Private Data", "DataObject",
        "Shell IDList Array", "Shell Object Offsets", "Preferred DropEffect",
        "FileContents", "FileGroupDescriptor", "FileGroupDescriptorW",
    };

    /// <summary>True when a saved copy of this format can be put back later.</summary>
    public static bool CanSaveFormat(string format) => !string.IsNullOrWhiteSpace(format) && !SkippedFormats.Contains(format);

    /// <summary>Formats bigger than this (50 MB) are not kept, to avoid holding a huge image in memory.</summary>
    public const long MaxSavedBytes = 50L * 1024 * 1024;
}
