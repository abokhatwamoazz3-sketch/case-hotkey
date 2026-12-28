# Contributing to case-hotkey

The goal: **change the case of a selection in any app, and leave everything else, the clipboard most of all, the way it was.**

## How the code is laid out

```
src/CaseHotkey.Core/       every rule, with no Windows calls; builds and tests anywhere
  CaseConverter.cs         UPPER, lower, Title, Sentence, and the cycle order
  ClipboardPolicy.cs       what to do after the copy, and which clipboard formats can be saved
  KeyPlan.cs               the key presses sent for Ctrl+C and Ctrl+V
  Settings.cs              settings, hotkey checks, the AltGr clash rule
  Hotkey.cs                "Ctrl+Alt+U" <-> RegisterHotKey values
  JsonFile.cs, StartupEntry.cs
src/CaseHotkey.App/        the Windows part: hotkeys, clipboard, tray icon, settings window
  CaseWorker.cs            copy, change, paste, restore
  ClipboardStore.cs        saving and restoring the clipboard
  Native.cs                every Win32 call in one file
tests/CaseHotkey.Core.Tests/
```

If a change can live in Core, put it there and test it.

## Running the tests

```bash
dotnet test
```

The tests run on Linux, macOS and Windows. When you fix a case rule, add the sentence that went wrong as a test, in the language it was in.

## Reporting a problem

Say which app you were in, what you selected (or a made-up sentence that shows the same problem), which hotkey you pressed and what came out. Please don't paste private text.

## Style

- Keep user-facing text plain: say what happened and what to do.
- No new NuGet packages in the app. The tests use xUnit only.
- No network access, telemetry or logging to disk.
