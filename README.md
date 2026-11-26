# Online Character Wheel Switch (GTA V: Enhanced Edition)

A clean **ScriptHookVDotNet Enhanced (SHVDN3)** mod starting point for *Grand Theft Auto V: Enhanced Edition*.

## Current Behavior

- Hold **Left Alt** (`Control.CharacterWheel`) to open the default character switch wheel.
- Move the mouse **down** to highlight the **4th character slot** and release **Alt**.
- Instead of triggering GTA Online, the mod pushes an in-game feed notification:
  > `we got the 4th slot`

## Building & Testing

```powershell
dotnet build ModdingGTAV.sln -c Release -p:Platform=x64
dotnet test ModdingGTAV.sln -c Release -p:Platform=x64 --no-build
```

## Deploying & Resetting via `gtav_mod_manager`

```powershell
# Build, stage (with .pdb), ensure core frameworks, and deploy to G:
python -m gtav_mod_manager dev-deploy

# Reset G: back to Steam-verified clean vanilla at any time
python -m gtav_mod_manager reset-vanilla
```

## License

MIT License — see [LICENSE](LICENSE).
