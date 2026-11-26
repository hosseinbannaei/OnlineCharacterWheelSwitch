# AI Agent Development Guide (`AGENTS.md`)

**Repository:** `D:\Work\Projects\Wrench\ModdingGTAV`  
**Target Game:** Grand Theft Auto V: Enhanced Edition (DirectX 12, SHVDN Enhanced 3.9.0.6, `net48` x64)  
**Active Game Directory:** `G:\SteamLibrary\steamapps\common\Grand Theft Auto V Enhanced`  
**Mod Manager Workspace:** `D:\Games\GTAVModdingWorkspace`

---

## 1. Architecture: Zero-Restart Live Hot Reload

This project is split so that **all mod logic can be edited, compiled, and reloaded live while GTA V is running** without restarting the game:

- **`src/OnlineCharacterWheelSwitch.Host/`** (`OnlineCharacterWheelSwitch.dll`)
  - Tiny, static SHVDN3 `Script` (`OnlineSlotWheelHostScript`) deployed once into `<GameDir>\scripts\`.
  - Loads `scripts\OnlineCharacterWheelSwitch\OnlineCharacterWheelSwitch.Logic.hotdll` (+ `.hotpdb`) from raw bytes via `Assembly.Load(byte[], byte[])` so **SHVDN3 never auto-loads it and Windows never locks it on disk**.
  - Polls the Logic DLL timestamp every 500ms (with a 350ms debounce) and automatically calls `OnUnload()`, loads the new bytes, instantiates `OnlineCharacterWheelSwitch.Logic.WheelLogicEntry`, and posts `[Mod] Hot-reloaded mod logic!`.
  - Pressing **`F9`** in-game forces an immediate reload.
  - **Only edit the Host** if you need new SHVDN `Script` events (it requires a game restart to replace the locked Host DLL).

- **`src/OnlineCharacterWheelSwitch.Logic/`** (`OnlineCharacterWheelSwitch.Logic.dll`)
  - Contains all mod logic (`WheelLogicEntry`, `WheelSelector`, `WheelSlot`, and future modules).
  - Pure C# logic (`WheelSelector`, state machines, math, parsers) should remain decoupled from `GTA.*` natives so it can be unit-tested offline.

- **`tests/OnlineCharacterWheelSwitch.Tests/`**
  - Offline MSTest suite (`net48`) covering `OnlineCharacterWheelSwitch.Logic` without requiring GTA V to run.

---

## 2. Live Editing & Testing Workflow

When iterating on mod logic while GTA V is running:

1. **Edit** files in `src/OnlineCharacterWheelSwitch.Logic/` and `tests/OnlineCharacterWheelSwitch.Tests/`.
2. **Hot-deploy live** from `D:\Games\GTAVModdingWorkspace`:
   ```powershell
   python -m gtav_mod_manager dev-hot
   ```
   This runs `dotnet test`, builds `OnlineCharacterWheelSwitch.Logic.csproj` (`Release|x64`), and copies `OnlineCharacterWheelSwitch.Logic.dll` + `.pdb` to both staging and `G:\...\scripts\OnlineCharacterWheelSwitch\`.
3. **Verify in-game** (~0.5s later, or press **`F9`**):
   - Watch for the in-game ticker `[Mod] Hot-reloaded mod logic!`.
   - Inspect runtime logs:
     - `G:\SteamLibrary\steamapps\common\Grand Theft Auto V Enhanced\scripts\OnlineCharacterWheelSwitch\OnlineCharacterWheelSwitch.log`
     - `G:\SteamLibrary\steamapps\common\Grand Theft Auto V Enhanced\ScriptHookVDotNet.log`
     - `G:\SteamLibrary\steamapps\common\Grand Theft Auto V Enhanced\ScriptHookV.log`

---

## 3. Full Deploy & Clean Vanilla Reset

Run from `D:\Games\GTAVModdingWorkspace`:

- **Full deploy** (while GTA V is **closed**, deploys Host + Logic + core frameworks):
  ```powershell
  python -m gtav_mod_manager dev-deploy
  ```
- **Reset `G:` back to Steam-verified clean vanilla** at any time:
  ```powershell
  python -m gtav_mod_manager reset-vanilla
  ```
- **Pre-flight & crash diagnostics**:
  ```powershell
  python -m gtav_mod_manager diagnose
  ```

---

## 4. Enhanced Edition Rules

1. **Never reference Legacy `NativeUI.dll`** — it crashes DX12 Enhanced. Use `GTA.UI.Notification` or `LemonUI.SHVDN3.dll` if menus are needed.
2. **Never block `OnTick` with `Script.Wait()`** in switch/tick paths.
3. **Stand down during Story Mode missions and cutscenes** (`if (Game.IsMissionActive || Game.IsCutsceneActive)`), so mission-forced character switches and prompts are never interrupted.
4. **Always run `dotnet test`** before deploying or committing.
