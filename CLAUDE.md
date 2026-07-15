# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

**Measure** is a Dalamud plugin for FINAL FANTASY XIV. Press a configurable hotkey, click two points in the game world, and it echoes the horizontal (ground) distance between them in yalms to chat, then draws a line + rotated distance label over the measured points for a few seconds.

## Build

```bash
export DALAMUD_HOME="$APPDATA/XIVLauncher/addon/Hooks/dev"   # required — Dalamud.NET.Sdk resolves game/Dalamud assembly references from here
dotnet build
```

`DALAMUD_HOME` must point at a local Dalamud install (the `dev` hooks folder, which matches the currently-installed Dalamud API version). There is no test suite — verification is manual, in-game.

To load the built plugin in-game: Dalamud Settings → Experimental → Dev Plugin Locations → add `bin/Debug`, then enable **Measure** in the plugin installer's Dev Tools tab. Reload after every rebuild.

## Architecture

Five files, wired together in [Plugin.cs](Plugin.cs):

- **Plugin.cs** — `IDalamudPlugin` entry point. Services are injected via `[PluginService] internal static` fields (the standard Dalamud pattern — other classes reference them as `Plugin.GameGui`, `Plugin.KeyState`, etc. rather than via constructor injection). Wires `UiBuilder.Draw` and `Framework.Update` to `MeasureController`, and registers `/measure` (opens settings; `/measure arm` starts a measurement without the hotkey).
- **MeasureController.cs** — the core state machine (`Idle` → `WaitingForFirstClick` → `WaitingForSecondClick`) and all rendering. Everything time-sensitive (hotkey edge-detection, mouse-click edge-detection, overlay expiry) runs from `OnFrameworkUpdate`, called every game tick. `Draw()` (called every ImGui frame) only renders the overlay.
- **Configuration.cs** — `IPluginConfiguration`, persisted via `Plugin.PluginInterface.SavePluginConfig`.
- **Windows/ConfigWindow.cs** — settings UI, including live hotkey rebinding (listens for the next `IKeyState` key-down when the rebind button is clicked).
- **NativeMouse.cs** / **ChatState.cs** — small native-interop helpers, see gotchas below.

### Click detection deliberately does not use ImGui's `IsMouseClicked`/`WantCaptureMouse`

Dalamud maintains an invisible fullscreen dockspace window, which makes `ImGui.GetIO().WantCaptureMouse` report `true` across most of the screen — so clicks intended for the game world never reach an ImGui-based check. Click detection instead polls real OS state every `Framework.Update` tick via `NativeMouse` (`GetAsyncKeyState(VK_LBUTTON)` for the edge, `GetCursorPos` + `ScreenToClient` against the game's window handle for position). This is read-only polling, not an input hook — clicks still reach the game normally. ImGui is only used to *render* the overlay (`ImGui.GetForegroundDrawList()`), not to detect input.

### World-space raycasting

`IGameGui.ScreenToWorld(screenPos, out worldPos)` / `WorldToScreen` (both built into Dalamud) handle the screen↔world conversion — internally these raycast against the map's background collision, so a click on sky/nothing returns `false` and is treated as a miss (re-prompt, not a bad point). Distance is horizontal-only (XZ plane, `Vector3.Y` ignored) per the original design choice.

### Chat/text-input guard

`ChatState.IsTextInputActive()` calls `RaptureAtkModule.Instance()->IsTextInputActive()` — a native FFXIVClientStructs check (not a Dalamud-wrapped API) covering any focused text input game-wide (chat, search, name entry, macro editor, etc.). `OnFrameworkUpdate` checks this before acting on either the hotkey or a click, so typing "over" the hotkey key just types normally.

### Rotated overlay text

`Dalamud.Bindings.ImGui`'s `AddText` only draws horizontal text. The "always above the line, tilted to match its angle" label is done by drawing the text normally via `AddText`, then rotating the just-emitted vertices in place via `drawList.VtxBuffer.AsSpan()` around the text's own center (`AddTextRotated` in MeasureController.cs) — the standard Dear ImGui technique for rotated text, since there's no native rotated-text primitive.

## Working with unfamiliar Dalamud/FFXIVClientStructs APIs

Don't guess method signatures from memory or general web search results — Dalamud and FFXIVClientStructs APIs shift between versions and stale blog/search snippets are a common source of build breaks here. The reliable way to confirm an exact signature is to reflect directly against the locally installed assemblies (matches whatever's actually in `DALAMUD_HOME`):

- `Dalamud.dll` and `Dalamud.Bindings.ImGui.dll` (managed, net10.0) can only be reflected from a **matching .NET 10 runtime** — Windows PowerShell 5.1 (.NET Framework) fails with `ReflectionTypeLoadException`. Build a small scratch console app (`net10.0-windows`, `<Reference>` with `HintPath` into `$DALAMUD_HOME`) and reflect from there via `dotnet run`.
- `FFXIVClientStructs.dll` (native struct definitions, uses pointers/unsafe) needs the same treatment, plus `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` if you dereference anything.
- Singletons generally expose a static `Instance()` method (e.g. `RaptureAtkModule.Instance()`).

This is slower than guessing but has caught several real API mismatches during development — prefer it over trial-and-error rebuilds for anything beyond the already-used APIs listed above.
