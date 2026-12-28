using CaseHotkey.Core;

namespace CaseHotkey.App;

/// <summary>Saves what is on the clipboard and puts it back later, format by format.</summary>
internal static class ClipboardStore
{
    /// <summary>Asks Windows' clipboard history and cloud clipboard to skip an item we put there.
    /// Documented by Microsoft under "Cloud clipboard and clipboard history formats".</summary>
    private const string ExcludeFromHistory = "ExcludeClipboardContentFromMonitorProcessing";

    public static DataObject Save()
    {
        var copy = new DataObject();
        IDataObject? source = null;
        Retry(() => source = Clipboard.GetDataObject());
        if (source is null) return copy;
        string[] formats;
        try { formats = source.GetFormats(false); }
        catch { return copy; }
        foreach (var format in formats)
        {
            if (!ClipboardPolicy.CanSaveFormat(format)) continue;
            try
            {
                var data = source.GetData(format, false);
                switch (data)
                {
                    case null:
                        continue;
                    case Stream stream:
                        if (stream.CanSeek && stream.Length > ClipboardPolicy.MaxSavedBytes) continue;
                        var ms = new MemoryStream();
                        stream.CopyTo(ms);
                        ms.Position = 0;
                        copy.SetData(format, false, ms);
                        break;
                    default:
                        copy.SetData(format, false, data);
                        break;
                }
            }
            catch
            {
                // Some formats are only promised and can't be read; leaving one out is better than failing.
            }
        }
        return copy;
    }

    public static void Restore(DataObject saved)
    {
        if (saved.GetFormats(false).Length == 0) { Retry(Clipboard.Clear); return; }
        saved.SetData(ExcludeFromHistory, false, new MemoryStream(new byte[4]));
        Retry(() => Clipboard.SetDataObject(saved, true, 5, 40));
    }

    public static void PutText(string text)
    {
        var obj = new DataObject();
        obj.SetData(DataFormats.UnicodeText, false, text);
        obj.SetData(ExcludeFromHistory, false, new MemoryStream(new byte[4]));
        Retry(() => Clipboard.SetDataObject(obj, true, 5, 40));
    }

    public static string? ReadText()
    {
        string? text = null;
        Retry(() => text = Clipboard.ContainsText(TextDataFormat.UnicodeText) ? Clipboard.GetText(TextDataFormat.UnicodeText) : null);
        return text;
    }

    /// <summary>Another app may hold the clipboard open for a moment; try a few times.</summary>
    private static void Retry(Action action)
    {
        for (var i = 0; ; i++)
        {
            try { action(); return; }
            catch (System.Runtime.InteropServices.ExternalException) when (i < 5) { Thread.Sleep(30); }
        }
    }
}
