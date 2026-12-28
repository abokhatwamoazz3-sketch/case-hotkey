using CaseHotkey.Core;

namespace CaseHotkey.App;

/// <summary>Copies the selection in the window in front, changes its case, pastes it back
/// and puts the old clipboard back. Runs on the UI thread; one change at a time.</summary>
internal sealed class CaseWorker
{
    private bool _busy;
    public event Action<string>? Note;

    public async Task Run(CaseAction action, CaseHotkeySettings settings)
    {
        if (_busy) return;
        _busy = true;
        try { await RunOnce(action, settings); }
        catch (Exception e) { Note?.Invoke("Could not change the text: " + e.Message); }
        finally { _busy = false; }
    }

    private async Task RunOnce(CaseAction action, CaseHotkeySettings settings)
    {
        var options = settings.ToOptions(System.Globalization.CultureInfo.CurrentCulture);
        // Give the user a moment to let go of the hotkey; whatever is still held is released for them.
        var held = await Keyboard.WaitForRelease(500);

        var saved = ClipboardStore.Save();
        var before = Native.GetClipboardSequenceNumber();
        Keyboard.Send(KeyPlan.Copy(held));

        var until = Environment.TickCount64 + settings.CopyWaitMs;
        var after = before;
        while (after == before && Environment.TickCount64 < until)
        {
            await Task.Delay(15);
            after = Native.GetClipboardSequenceNumber();
        }
        if (after != before) await Task.Delay(30); // let the app finish writing every format

        var text = after == before ? null : ClipboardStore.ReadText();
        var target = action.Target();
        var decision = target is null
            ? ClipboardPolicy.DecideCycle(before, after, text, options)
            : ClipboardPolicy.Decide(before, after, text, target.Value, options);

        switch (decision.Outcome)
        {
            case CopyOutcome.NothingSelected:
                // The clipboard was not touched, so there is nothing to put back.
                if (settings.ShowNotes) Note?.Invoke(decision.Message);
                return;
            case CopyOutcome.Paste:
                ClipboardStore.PutText(decision.NewText!);
                Keyboard.Send(KeyPlan.Paste());
                await Task.Delay(settings.RestoreDelayMs);
                ClipboardStore.Restore(saved);
                return;
            default:
                ClipboardStore.Restore(saved);
                if (settings.ShowNotes && decision.Outcome != CopyOutcome.AlreadyInCase) Note?.Invoke(decision.Message);
                return;
        }
    }
}
