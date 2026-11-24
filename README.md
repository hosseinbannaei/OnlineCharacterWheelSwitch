# Online Character Wheel Switch (GTA V: Enhanced Edition)

An open-source **ScriptHookVDotNet Enhanced (SHVDN3)** mod that integrates **Playable Online Character (`PlayableOnlineCharacter.dll`)** into the **4th character wheel slot** in *Grand Theft Auto V: Enhanced Edition* (DirectX 12, Build 1158 / 3889) with an immersive sky-zoom switch and strict Story/Online isolation.

---

## Features

1. **4th Character Wheel Slot Integration**
   - Intercepts the bottom character-wheel slot (`SelectCharacterMultiplayer` / D-Pad Down + Right Stick / Left Alt + Mouse Down) and optional configurable fallback hotkey (`F8` by default).
   - Suppresses the vanilla *"Sign in to GTA Online"* prompt so the 4th slot seamlessly switches to your Playable Online Character.
   - When playing as the Online character, selecting Top / Right / Left on the wheel cleanly switches back to **Michael**, **Franklin**, or **Trevor**.

2. **Immersive Sky-Zoom Switch & Persistence**
   - Uses GTA V's native multi-part sky-zoom transition (`SWITCH_TO_MULTI_FIRSTPART` → scene stream & model swap in the clouds → `SWITCH_TO_MULTI_SECONDPART`) with strict non-blocking phase timeouts and failsafes.
   - Saves and restores each character's world position, heading, health, armor, active vehicle/seat, and Story Mode weapon loadouts across switches and sessions (`scripts/OnlineCharacterWheelSwitch/State.ini`).

3. **Online-Exclusive Blue HUD & Online Features**
   - Snapshots vanilla Story Mode HUD RGBA values (`GET_HUD_COLOUR`) before any modification.
   - Applies Online Blue (`0, 147, 255` or the color configured in `PlayableOnlineCharacter`'s `Data.ini`) to the HUD, radar, player blip, and pause accents **only while playing as the Online character**.
   - Restores authentic Michael / Franklin / Trevor HUD colors and white player blip immediately upon switching back to Story Mode.

4. **Full Story Mode ↔ Online Mode Mutual Isolation**
   - **While playing as the Online character**:
     - Disables Story Mode missions, Strangers & Freaks, random events, and Story protagonist special ability bar.
     - Hides Story Mode mission/protagonist/safehouse blips while preserving shops, waypoints, and Online features (wardrobe/customizer blips, PDM dealership, shooting range, personal vehicle, iFruit Mechanic contact, MP respawn).
     - Keeps the true MP ped hash (`mp_m_freemode_01` / `mp_f_freemode_01`) active so Story scripts never falsely treat your Online ped as a Story protagonist.
   - **While playing as Michael / Franklin / Trevor**:
     - Pauses all `PlayableOnlineCharacter` scripts, hides POC LemonUI menus, removes POC blips/personal vehicle, deactivates Online iFruit contacts, and restores Story Mode hospital/police respawn (`MPRespawn.SetRespawnStat(true)`), missions, random events, special ability bar, and Story blips.

---

## Requirements

- **Grand Theft Auto V: Enhanced Edition** (Singleplayer offline with `-nobattleye`)
- **ScriptHookV** & **ScriptHookVDotNet Enhanced** (`ScriptHookVDotNet3.dll` v3.9.0+)
- **LemonUI.SHVDN3.dll**
- **Playable Online Character (`PlayableOnlineCharacter.dll`)** + its `scripts/PlayableOnlineCharacter/` folder

---

## Installation (Players)

1. Build the Release DLL (or copy `OnlineCharacterWheelSwitch.dll` and `config/OnlineCharacterWheelSwitch.ini`) into `<GTA V Enhanced>/scripts/`.
2. Ensure `PlayableOnlineCharacter.dll` and `LemonUI.SHVDN3.dll` are already installed in `<GTA V Enhanced>/scripts/`.
3. Launch GTA V Enhanced in Story Mode (`-nobattleye`). Hold **Left Alt** (or **D-Pad Down**), move down to the 4th slot (**Online Character**), and release—or press **F8** (configurable).

---

## Configuration (`scripts/OnlineCharacterWheelSwitch.ini`)

| Section | Key | Default | Description |
|---|---|---|---|
| `[General]` | `Enabled` | `True` | Master toggle for the bridge |
| `[General]` | `FallbackHotkey` | `F8` | Optional quick-switch key (`None` to disable) |
| `[General]` | `StartupDelayMs` | `1500` | Delay after load before initializing wheel hook |
| `[Wheel]` | `AxisThreshold` | `0.25` | Stick/mouse deflection threshold for slot selection |
| `[Wheel]` | `ShowHoverPrompt` | `True` | Displays Online Character label on wheel open |
| `[Switch]` | `PreserveWantedLevel` | `False` | Keep or clear wanted level across switches |
| `[Switch]` | `PersistStateAcrossSessions` | `True` | Save/load positions & Story weapons in `State.ini` |
| `[HudColor]` | `UsePocDataIniColor` | `True` | Sync Online Blue RGB from POC `Data.ini` |
| `[HudColor]` | `ApplyPauseMenuAccent` | `True` | Tint pause menu & freemode HUD colors in Online mode |
| `[Isolation]` | `HideStoryBlipsInOnline` | `True` | Hide Story mission/S&F/safehouse blips while Online |
| `[Isolation]` | `PausePocScriptsInStory` | `True` | Pause all POC scripts & clean up Online blips in Story |

---

## Building from Source

### Prerequisites
- .NET SDK (8.0+ / 10.0+) with .NET Framework 4.8 (`net48`) Targeting Pack
- `ScriptHookVDotNet3.dll` from GTA V Enhanced (set `GTAV_ENHANCED_DIR` environment variable or pass `-p:GameDir="..."` if your game is not at `E:\SteamLibrary\steamapps\common\Grand Theft Auto V Enhanced`)

### Build & Test

```powershell
# Build Release x64 DLL
dotnet build ModdingGTAV.sln -c Release -p:Platform=x64

# Run offline unit tests (no GTA V runtime required)
dotnet test ModdingGTAV.sln -c Release -p:Platform=x64
```

Build output:
`src/OnlineCharacterWheelSwitch/bin/x64/Release/OnlineCharacterWheelSwitch.dll`

---

## Repository Layout

```
├── config/
│   └── OnlineCharacterWheelSwitch.ini   # Default INI configuration template
├── src/
│   └── OnlineCharacterWheelSwitch/
│       ├── Core/                        # Pure C# state machine, wheel math, HUD policy, blip classifier, INI
│       └── Shvdn/                       # SHVDN3 Enhanced native & POC reflection adapters
├── tests/
│   └── OnlineCharacterWheelSwitch.Tests/ # MSTest unit tests for Core logic
├── Directory.Build.props
├── ModdingGTAV.sln
├── LICENSE
└── README.md
```

---

## License

MIT License — see [LICENSE](LICENSE).
