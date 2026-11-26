# Online Character Wheel Switch (GTA V: Enhanced Edition)

A clean, **live hot-reloadable** **ScriptHookVDotNet Enhanced (SHVDN3)** mod starting point for *Grand Theft Auto V: Enhanced Edition*.

## Architecture (Zero-Restart Hot Reload)

- `OnlineCharacterWheelSwitch.Host` (`scripts/OnlineCharacterWheelSwitch.dll`): Tiny static SHVDN3 `Script` host. Loads `OnlineCharacterWheelSwitch.Logic.dll` + `.pdb` from raw bytes (`Assembly.Load(byte[], byte[])`), so Windows never locks the Logic DLL on disk.
- `OnlineCharacterWheelSwitch.Logic` (`scripts/OnlineCharacterWheelSwitch/OnlineCharacterWheelSwitch.Logic.dll`): All mod logic (`WheelLogicEntry`, `WheelSelector`, `WheelSlot`). Whenever this DLL updates on disk, the host automatically unloads the old instance and hot-reloads the new logic within ~0.5s (or press **F9** anytime to force-reload).

## Current Behavior

- Stands down completely during Story Mode missions and cutscenes.
- In free-roam: hold **Left Alt** (`Control.CharacterWheel`), move the mouse **down** to the **4th character slot**, and release **Alt**.
- Instead of triggering GTA Online, pushes an in-game feed notification:
  > `we got the 4th slot`

## Building, Testing & Hot Reloading

```powershell
# Build & test everything
dotnet build ModdingGTAV.sln -c Release -p:Platform=x64
dotnet test ModdingGTAV.sln -c Release -p:Platform=x64 --no-build

# Initial full deploy (while GTA V is closed, deploys Host + Logic)
python -m gtav_mod_manager dev-deploy

# Live hot-reload while GTA V is running (rebuilds & swaps Logic DLL only)
python -m gtav_mod_manager dev-hot

# Reset G: back to Steam-verified clean vanilla at any time
python -m gtav_mod_manager reset-vanilla
```

## License

MIT License — see [LICENSE](LICENSE).
