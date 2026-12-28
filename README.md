# case-hotkey

**Select text in any app and press a hotkey to change it to UPPER CASE, lower case, Title Case or Sentence case.**

You typed a heading with Caps Lock on, or pasted a title that needs to be Title Case, and the app you're in has no "change case" button (most don't: browsers, chat apps, Notepad, code editors, email). case-hotkey is a small tray app that does it everywhere, without retyping.

It answers a long-open request for Windows power tools ([PowerToys #907](https://github.com/microsoft/PowerToys/issues/907)).

## Download

Get `case-hotkey-windows.zip` from the [latest release](https://github.com/abokhatwamoazz3-sketch/case-hotkey/releases/latest), unzip it anywhere, and double-click `Start.bat`. Nothing to install: .NET is built into the .exe.

## The hotkeys

| Hotkey | Turns `the NASA team. it's ready` into |
|---|---|
| `Ctrl+Alt+U` | `THE NASA TEAM. IT'S READY` |
| `Ctrl+Alt+L` | `the nasa team. it's ready` |
| `Ctrl+Alt+T` | `The NASA Team. It's Ready` |
| `Ctrl+Alt+S` | `The NASA team. It's ready` |
| `Ctrl+Alt+K` | goes round: Sentence, lower, UPPER, Title |

Double-click the **Aa** icon in the tray to change any hotkey, or leave one empty to turn it off. The settings window has a box where you can try them.

## How the text is changed

- **Title Case** capitalises every word except short ones like *a, of, the, and, to* in the middle of a title (the list is editable). The first and last word of each line, and the word after a colon, are always capitalised. `don't` becomes `Don't`, not `Don'T`; `well-known` becomes `Well-Known`.
- **Sentence case** capitalises the first word of each sentence and each line, and a lone `i` (`i'm` too). `e.g.`, `Dr.` and `3.5` don't start a new sentence.
- **Words already in ALL CAPS** like NASA or PDF are kept in Title and Sentence case, as long as the selection also has lower-case letters. If the whole selection is in capitals, everything is changed, because a shouted word and an acronym look the same. You can turn this off.
- Line breaks, tabs, spaces, punctuation, digits and emoji stay exactly as they were. Accented and non-Latin letters (é, ß, Ж, Σ) work. Languages with no upper and lower case, like Arabic, Hebrew and Chinese, are left as they are.
- By default the neutral Unicode rules are used. Tick "Use my Windows language's upper/lower rules" for Turkish and Azeri, where `i` becomes `İ`.

## How it works, and what it does to your clipboard

Windows has no way to read or change another app's selection directly, so case-hotkey does what you would do by hand:

1. It saves what is on your clipboard now.
2. It presses Ctrl+C in the app you're in.
3. If the clipboard didn't change within 0.4 seconds, nothing was selected: it stops and touches nothing.
4. It changes the case, puts the new text on the clipboard and presses Ctrl+V.
5. It puts your old clipboard back.

Your clipboard is restored with every format it can read back (plain and rich text, HTML, images, file lists). A few special formats that only some apps use (OLE embedding data, for example) can't be copied and are dropped. The new text and the restored clipboard are marked so Windows' clipboard history (Win+V) skips them, but the Ctrl+C in step 2 is made by the other app, so that copy of your selection can still show up in clipboard history.

case-hotkey makes no network connections, keeps no logs and reads no keys besides its own hotkeys.

## Limits

- **AltGr keyboards.** On many European layouts AltGr works as Ctrl+Alt, so a Ctrl+Alt+letter hotkey takes away that letter's AltGr character (for example `ł` on Polish AltGr+L). case-hotkey checks your installed keyboards when it starts and warns you about each clash; pick a Ctrl+Alt+Shift+letter hotkey instead.
- **Apps running as administrator** can't receive key presses from a normal app. Run case-hotkey as administrator if you need it there.
- **Apps that don't copy with Ctrl+C**, such as terminals that use Ctrl+Shift+C, or remote desktop windows: nothing happens, and a short note says nothing was selected.
- **Rich text** (bold, links) inside the selection is pasted back as plain text with the new case.
- **Slow apps.** If an app takes longer than 0.4 seconds to copy, raise "Wait for the copy" in Settings.
- **Not yet tested on real Windows.** The case rules are covered by more than 90 automated tests that run on every change, and the app builds on Windows in CI, but the hotkeys, the copy and paste and the clipboard restore have not yet been tried by a person on a real PC. Please open an issue if something doesn't work in your app.

## Build from source

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/abokhatwamoazz3-sketch/case-hotkey
cd case-hotkey
dotnet test
dotnet run --project src/CaseHotkey.App
```

One .exe that runs without .NET installed:

```powershell
dotnet publish src/CaseHotkey.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Settings file

`%APPDATA%\case-hotkey\settings.json`. Delete it to go back to the defaults. "Start with Windows" adds one value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, and turning it off removes it.

## License

MIT. See [LICENSE](LICENSE). Contributions are welcome: see [CONTRIBUTING.md](CONTRIBUTING.md) and the [good first issues](docs/GOOD_FIRST_ISSUES.md).
