# TraceKey

TraceKey is a Windows desktop utility for swipe typing with a mouse or graphics tablet pen. It renders a transparent, non-activating keyboard overlay on top of any application, records pointer trajectories, matches them against a local dictionary, and injects the recognized word into the active text field.

## How it works

1. Hold the activation key (Right Alt by default) to bring up the keyboard overlay.
2. Drag the mouse or tablet stylus across the letters of a word.
3. Release the key to run gesture recognition and insert the word into whatever window currently has focus.

Press `Esc` at any time during a gesture to cancel without typing anything.

## Features

- **Three activation modes**: Keyboard Hold (`RALT` or custom key), Mouse/Pen Hold (left button directly on the overlay), and Hybrid.
- **Global text injection**: Uses Win32 `SendInput` with `KEYEVENTF_UNICODE`, so English and Russian text works in browsers, editors, and messengers regardless of the active Windows input language.
- **Customizable overlay**: Independent key objects that can be moved, resized, duplicated, or deleted in Edit Mode. Supports custom colors, opacity, key shapes, border thickness, and scaling.
- **Built-in and custom layouts**: Ships with QWERTY (EN) and JCUKEN (RU). Layouts are saved as JSON files and can be cloned or modified.
- **Modular recognition engine**: Combines nearest-key path extraction, geometric trajectory resampling, probabilistic spatial scoring, and frequency ranking.
- **Local SQLite dictionary**: Stores English and Russian word lists, custom words, usage frequencies, and recognition history on disk. Nothing is sent over the network.
- **System tray and autostart**: Runs in the background with light and dark themes and optional Windows startup registration.

## Project structure

- `src/TraceKey.Core`: Models, gesture recorder, recognition algorithms, SQLite dictionary, layout manager, and settings persistence.
- `src/TraceKey.Platform`: Win32 low-level keyboard/mouse hooks (`WH_KEYBOARD_LL`, `WH_MOUSE_LL`), `SendInput` text injection, overlay window flags (`WS_EX_NOACTIVATE`), and startup registry management.
- `src/TraceKey.App`: WPF settings window, transparent overlay window, themes, and system tray integration.
- `tests/TraceKey.Tests`: xUnit tests for gesture recognition, layouts, dictionary, and settings.

## Requirements

- Windows 10 or Windows 11 (x64)
- .NET 8 SDK (for building from source) or .NET 8 Desktop Runtime
<img width="1004" height="639" alt="изображение" src="https://github.com/user-attachments/assets/9babb943-fa38-48c1-9a7c-28d0ed8a596d" />q 

## Build and run

```powershell
dotnet build TraceKey.slnx --configuration Release
dotnet test tests/TraceKey.Tests/TraceKey.Tests.csproj --configuration Release
```
<img width="1093" height="396" alt="изображение" src="https://github.com/user-attachments/assets/62b7c02e-fca7-4e54-a85d-868ae724fdf1" />

Run the compiled executable:

```powershell
.\src\TraceKey.App\bin\Release\net8.0-windows\TraceKey.exe
```

## Local data

Settings, custom layouts, and the SQLite dictionary are stored in:

```text
%LocalAppData%\TraceKey\
```
