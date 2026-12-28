using System.Globalization;
using System.Text;

namespace CaseHotkey.Core;

/// <summary>The kinds of case the app can turn text into.</summary>
public enum TextCase
{
    Upper,
    Lower,
    Title,
    Sentence,
}

/// <summary>Options for the case changes. The defaults are what most people expect in English text.</summary>
public sealed class CaseOptions
{
    /// <summary>Short words that stay lower case inside a title, unless they start or end it.</summary>
    public static readonly IReadOnlyList<string> DefaultSmallWords = new[]
    {
        "a", "an", "and", "as", "at", "but", "by", "en", "for", "if", "in", "nor", "of", "off",
        "on", "or", "per", "so", "the", "to", "up", "via", "vs", "yet",
    };

    /// <summary>Words that are already ALL CAPS (NASA, PDF) stay that way in Title and Sentence case,
    /// as long as the selection also has lower-case letters. When the whole selection is upper case
    /// there is no way to tell an acronym from a shouted word, so everything is changed.</summary>
    public bool KeepAcronyms { get; set; } = true;

    /// <summary>In Sentence case, a lone "i" becomes "I". Only useful in English.</summary>
    public bool CapitalizeLoneI { get; set; } = true;

    public List<string> SmallWords { get; set; } = new(DefaultSmallWords);

    /// <summary>Culture used for upper/lower rules (Turkish dotted i, for example). Null means invariant.</summary>
    public CultureInfo? Culture { get; set; }
}

/// <summary>Changes the case of text. Every character that is not a letter, line breaks included,
/// stays exactly where it was. Works on whole Unicode characters, not UTF-16 halves.</summary>
public static class CaseConverter
{
    public static string Convert(string text, TextCase target, CaseOptions? options = null)
    {
        options ??= new CaseOptions();
        if (string.IsNullOrEmpty(text)) return text ?? "";
        return target switch
        {
            TextCase.Upper => Upper(text, options),
            TextCase.Lower => Lower(text, options),
            TextCase.Title => ToTitle(text, options),
            TextCase.Sentence => ToSentence(text, options),
            _ => text,
        };
    }

    private static CultureInfo Culture(CaseOptions o) => o.Culture ?? CultureInfo.InvariantCulture;
    private static string Upper(string s, CaseOptions o) => s.ToUpper(Culture(o));
    private static string Lower(string s, CaseOptions o) => s.ToLower(Culture(o));

    /// <summary>One word or one run of non-word characters.</summary>
    private readonly record struct Piece(string Text, bool IsWord);

    /// <summary>A word is a run of letters, digits and marks, with apostrophes inside it
    /// ("don't", "l'été"). Everything else is a separator.</summary>
    private static List<Piece> Split(string text)
    {
        var pieces = new List<Piece>();
        var current = new StringBuilder();
        bool? inWord = null;
        var elements = text.EnumerateRunes().ToList();
        for (var i = 0; i < elements.Count; i++)
        {
            var r = elements[i];
            var isWordChar = IsWordRune(r);
            if (!isWordChar && IsApostrophe(r) && inWord == true && i + 1 < elements.Count && IsWordRune(elements[i + 1]))
                isWordChar = true; // apostrophe between two letters belongs to the word
            if (inWord is not null && inWord != isWordChar)
            {
                pieces.Add(new Piece(current.ToString(), inWord.Value));
                current.Clear();
            }
            current.Append(r.ToString());
            inWord = isWordChar;
        }
        if (current.Length > 0 && inWord is not null) pieces.Add(new Piece(current.ToString(), inWord.Value));
        return pieces;
    }

    private static bool IsWordRune(Rune r)
    {
        var cat = Rune.GetUnicodeCategory(r);
        return Rune.IsLetterOrDigit(r)
            || cat is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
    }

    private static bool IsApostrophe(Rune r) => r.Value is '\'' or '\u2019';

    private static bool HasLetter(string s) => s.EnumerateRunes().Any(Rune.IsLetter);

    private static bool IsAllUpper(string word, CaseOptions o)
    {
        var letters = word.EnumerateRunes().Where(Rune.IsLetter).ToList();
        // Two letters or more, and every letter has a lower-case form that differs.
        return letters.Count >= 2 && letters.All(Rune.IsUpper);
    }

    /// <summary>True when the text has at least one lower-case letter, so ALL-CAPS words in it are
    /// probably acronyms on purpose.</summary>
    private static bool HasLowerLetters(string text) => text.EnumerateRunes().Any(Rune.IsLower);

    /// <summary>Upper-cases the first letter of a word and lower-cases the rest.</summary>
    private static string CapitalizeWord(string word, CaseOptions o)
    {
        var sb = new StringBuilder(word.Length);
        var done = false;
        foreach (var r in word.EnumerateRunes())
        {
            var s = r.ToString();
            if (!done && Rune.IsLetter(r))
            {
                sb.Append(s.ToUpper(Culture(o)));
                done = true;
            }
            else sb.Append(s.ToLower(Culture(o)));
        }
        return sb.ToString();
    }

    private static string ToTitle(string text, CaseOptions o)
    {
        var keepAcronyms = o.KeepAcronyms && HasLowerLetters(text);
        var small = new HashSet<string>(o.SmallWords, StringComparer.OrdinalIgnoreCase);
        var pieces = Split(text);
        var sb = new StringBuilder(text.Length);

        // Index of every word piece, to know which ones start or end a line.
        var wordIndexes = new List<int>();
        for (var i = 0; i < pieces.Count; i++) if (pieces[i].IsWord) wordIndexes.Add(i);

        for (var i = 0; i < pieces.Count; i++)
        {
            var p = pieces[i];
            if (!p.IsWord) { sb.Append(p.Text); continue; }
            if (keepAcronyms && IsAllUpper(p.Text, o)) { sb.Append(p.Text); continue; }
            var first = StartsPhrase(pieces, i);
            var last = EndsPhrase(pieces, i);
            var afterHyphen = i > 0 && pieces[i - 1].Text == "-";
            if (small.Contains(p.Text) && !first && !last && !afterHyphen)
                sb.Append(Lower(p.Text, o));
            else
                sb.Append(CapitalizeWord(p.Text, o));
        }
        return sb.ToString();
    }

    /// <summary>A word starts a phrase when no word comes before it on the line,
    /// or the separator before it ends a sentence or holds a colon.</summary>
    private static bool StartsPhrase(List<Piece> pieces, int i)
    {
        for (var j = i - 1; j >= 0; j--)
        {
            var p = pieces[j];
            if (p.IsWord) return false;
            if (p.Text.IndexOfAny(new[] { '\n', '\r', ':', '.', '!', '?', '\u2014', '(' , '"', '\u201C' }) >= 0) return true;
        }
        return true;
    }

    private static bool EndsPhrase(List<Piece> pieces, int i)
    {
        for (var j = i + 1; j < pieces.Count; j++)
        {
            var p = pieces[j];
            if (p.IsWord) return false;
            if (p.Text.IndexOfAny(new[] { '\n', '\r', ':', '.', '!', '?', ')' }) >= 0) return true;
        }
        return true;
    }

    private static string ToSentence(string text, CaseOptions o)
    {
        var keepAcronyms = o.KeepAcronyms && HasLowerLetters(text);
        var pieces = Split(text);
        var sb = new StringBuilder(text.Length);
        var startOfSentence = true;
        string? previousWord = null;
        foreach (var p in pieces)
        {
            if (!p.IsWord)
            {
                sb.Append(p.Text);
                if (EndsSentence(p.Text, previousWord)) startOfSentence = true;
                continue;
            }
            previousWord = p.Text;
            if (keepAcronyms && IsAllUpper(p.Text, o)) sb.Append(p.Text);
            else if (startOfSentence && HasLetter(p.Text)) sb.Append(CapitalizeWord(p.Text, o));
            else if (o.CapitalizeLoneI && (p.Text == "i" || p.Text == "I")) sb.Append('I');
            else if (o.CapitalizeLoneI && IsIContraction(p.Text)) sb.Append('I').Append(Lower(p.Text[1..], o));
            else sb.Append(Lower(p.Text, o));
            if (HasLetter(p.Text)) startOfSentence = false;
        }
        return sb.ToString();
    }

    /// <summary>"i'm", "i've", "i'll", "i'd".</summary>
    private static bool IsIContraction(string w) =>
        w.Length >= 3 && (w[0] == 'i' || w[0] == 'I') && IsApostrophe(new Rune(w[1]));

    /// <summary>A separator ends a sentence when it has . ! ? or a line break.
    /// "e.g." and "3.5" are words split by a dot with no space after it, so they don't count.</summary>
    private static bool EndsSentence(string separator, string? previousWord)
    {
        if (separator.IndexOfAny(new[] { '\n', '\r' }) >= 0) return true;
        var trimmed = separator.TrimEnd();
        var hadSpace = trimmed.Length < separator.Length;
        if (!hadSpace) return false;
        if (trimmed.IndexOfAny(new[] { '!', '?', '\u3002' }) >= 0) return true;
        if (trimmed.IndexOf('.') < 0) return false;
        // "e.g. ", "i.e. ", "Mr. " and the like end with a dot but not a sentence.
        if (previousWord is not null && (previousWord.Length == 1 || Abbreviations.Contains(previousWord))) return false;
        return true;
    }

    private static readonly HashSet<string> Abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        "mr", "mrs", "ms", "dr", "prof", "st", "vs", "approx", "jr", "sr", "inc", "ltd", "fig",
    };

    /// <summary>Which of the four cases the text is already in, or null when it is in none.
    /// Checked in the order the cycle uses, so "Hello" (both Title and Sentence) counts as Sentence.</summary>
    public static TextCase? Detect(string text, CaseOptions? options = null)
    {
        options ??= new CaseOptions();
        if (!HasLetter(text)) return null;
        foreach (var c in CycleOrder)
            if (Convert(text, c, options) == text) return c;
        return null;
    }

    /// <summary>The order the cycle hotkey goes through.</summary>
    public static readonly IReadOnlyList<TextCase> CycleOrder = new[] { TextCase.Sentence, TextCase.Lower, TextCase.Upper, TextCase.Title };

    /// <summary>The next case in the cycle that actually changes the text. Mixed text starts at UPPER.
    /// Returns null when no case changes it (no letters, or "123").</summary>
    public static TextCase? NextInCycle(string text, CaseOptions? options = null)
    {
        options ??= new CaseOptions();
        var current = Detect(text, options);
        var start = current is null ? CycleOrder.ToList().IndexOf(TextCase.Upper) : (CycleOrder.ToList().IndexOf(current.Value) + 1);
        for (var k = 0; k < CycleOrder.Count; k++)
        {
            var c = CycleOrder[(start + k) % CycleOrder.Count];
            if (Convert(text, c, options) != text) return c;
        }
        return null;
    }
}
