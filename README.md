# Jarvis (MOTI) - Windows desktop companion (v0.2)

## Start it

1. Install the .NET 10 **SDK** (not only the Runtime): `winget install Microsoft.DotNet.SDK.10`
2. Double-click `run.cmd`.

## Controls

| Action | Result |
|---|---|
| Drag | Move Jarvis |
| Click | Show or hide the status panel |
| Double-click | +10 demo XP |
| Right-click | Menu: mood preview, demo XP, reset, exit |

## What works and what does not

Built: floating pixel creature, four animated moods, held pose, status panel, demo XP and levels.

Not built yet: activity tracking, idle detection, focus sessions, goals, saving progress, evolution.

## Layout

- `src/MOTI.Core` - platform-neutral logic (XP, animation timing, placement, tracking contract)
- `src/MOTI.Desktop` - WPF window and artwork
- `tests/MOTI.Core.Tests` - run with `dotnet run --project tests/MOTI.Core.Tests`

`MOTI.Infrastructure` (Windows APIs, SQLite) will be added with the tracking sprint.

The next sprint implements `IActivitySource` for Windows.
