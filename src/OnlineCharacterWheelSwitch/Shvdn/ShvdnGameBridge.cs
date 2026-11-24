using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Shvdn
{
    public sealed class ShvdnGameBridge : IGameBridge
    {
        private readonly ILogger _logger;
        private CharacterSlot _lastKnownStorySlot = CharacterSlot.Michael;

        public ShvdnGameBridge(ILogger logger)
        {
            _logger = logger;
        }

        public CharacterSlot DetectCurrentPedSlot()
        {
            Ped playerPed = Game.Player.Character;
            if (playerPed == null || !playerPed.Exists())
                return _lastKnownStorySlot;

            uint hash = (uint)playerPed.Model.Hash;
            if (hash == (uint)PedHash.Michael)
            {
                _lastKnownStorySlot = CharacterSlot.Michael;
                return CharacterSlot.Michael;
            }
            if (hash == (uint)PedHash.Franklin || hash == (uint)PedHash.Franklin02)
            {
                _lastKnownStorySlot = CharacterSlot.Franklin;
                return CharacterSlot.Franklin;
            }
            if (hash == (uint)PedHash.Trevor)
            {
                _lastKnownStorySlot = CharacterSlot.Trevor;
                return CharacterSlot.Trevor;
            }
            if (hash == (uint)PedHash.FreemodeMale01 || hash == (uint)PedHash.FreemodeFemale01)
            {
                return CharacterSlot.Online;
            }

            return _lastKnownStorySlot;
        }

        public CharacterState CaptureCurrentPlayerState(CharacterSlot slot)
        {
            var state = new CharacterState(slot);
            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists())
                return state;

            Vector3 pos = ped.Position;
            state.Position = new Vector3Data(pos.X, pos.Y, pos.Z);
            state.Heading = ped.Heading;
            state.Health = ped.Health;
            state.MaxHealth = ped.MaxHealth;
            state.Armor = ped.Armor;
            state.WantedLevel = Game.Player.Wanted.WantedLevel;

            if (ped.IsInVehicle())
            {
                Vehicle veh = ped.CurrentVehicle;
                if (veh != null && veh.Exists())
                {
                    state.VehicleHandle = veh.Handle;
                    state.VehicleModelHash = veh.Model.Hash;
                    state.VehicleSeat = (int)ped.SeatIndex;
                }
            }

            Weapon current = ped.Weapons.Current;
            if (current != null && current.IsPresent)
                state.SelectedWeaponHash = (uint)current.Hash;

            foreach (WeaponHash wHash in ped.Weapons.GetAllWeaponHashes())
            {
                Weapon w = ped.Weapons[wHash];
                if (w == null || !w.IsPresent)
                    continue;

                var components = new List<uint>();
                if (w.Components != null)
                {
                    foreach (WeaponComponent comp in w.Components)
                    {
                        if (comp != null && comp.Active)
                            components.Add((uint)comp.ComponentHash);
                    }
                }

                state.Weapons.Add(new WeaponSnapshot((uint)wHash, w.Ammo, (int)w.Tint, components));
            }

            state.HasSavedState = true;
            return state;
        }

        public void ClearWantedLevel()
        {
            Game.Player.Wanted.SetWantedLevel(0, false);
            Game.Player.Wanted.ApplyWantedLevelChangeNow(false);
        }

        public void StartSwitchAscent(Vector3Data fromPosition, Vector3Data toPosition)
        {
            int switchType = Function.Call<int>(
                Hash.GET_IDEAL_PLAYER_SWITCH_TYPE,
                fromPosition.X, fromPosition.Y, fromPosition.Z,
                toPosition.X, toPosition.Y, toPosition.Z);

            if (switchType < 1 || switchType > 3)
                switchType = 2;

            Ped ped = Game.Player.Character;
            Function.Call(Hash.SWITCH_TO_MULTI_FIRSTPART, ped.Handle, 0, switchType);
        }

        public bool IsSwitchAscentFinished() =>
            Function.Call<bool>(Hash.IS_SWITCH_TO_MULTI_FIRSTPART_FINISHED);

        public void BeginLoadScene(Vector3Data position)
        {
            Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, position.X, position.Y, position.Z, 120f, 0);
            Function.Call(Hash.REQUEST_COLLISION_AT_COORD, position.X, position.Y, position.Z);
        }

        public void StopLoadScene()
        {
            Function.Call(Hash.NEW_LOAD_SCENE_STOP);
        }

        public void RequestModelForSlot(CharacterSlot targetSlot, string onlineGender)
        {
            Model model = ResolveModel(targetSlot, onlineGender);
            model.Request();
        }

        public bool IsModelLoadedForSlot(CharacterSlot targetSlot, string onlineGender)
        {
            Model model = ResolveModel(targetSlot, onlineGender);
            return model.IsLoaded;
        }

        public bool ApplyPlayerModelForSlot(CharacterSlot targetSlot, string onlineGender)
        {
            Model model = ResolveModel(targetSlot, onlineGender);
            if (!model.IsValid)
                return false;

            if (!model.IsLoaded)
                model.Request(1000);

            if (!model.IsLoaded)
                return false;

            Game.Player.ChangeModel(model);
            model.MarkAsNoLongerNeeded();
            return true;
        }

        public void RestorePlayerState(CharacterState state, bool restoreWeapons)
        {
            if (state == null)
                return;

            Ped ped = Game.Player.Character;
            if (ped == null || !ped.Exists())
                return;

            bool placedInVehicle = false;
            if (state.VehicleHandle != 0)
            {
                Entity entity = Entity.FromHandle(state.VehicleHandle);
                if (entity is Vehicle veh && veh.Exists() && veh.IsDriveable && veh.Model.Hash == state.VehicleModelHash)
                {
                    VehicleSeat seat = Enum.IsDefined(typeof(VehicleSeat), state.VehicleSeat)
                        ? (VehicleSeat)state.VehicleSeat
                        : VehicleSeat.Driver;
                    ped.SetIntoVehicle(veh, seat);
                    placedInVehicle = true;
                }
            }

            if (!placedInVehicle && !state.Position.IsNearZero())
            {
                Vector3 targetPos = new Vector3(state.Position.X, state.Position.Y, state.Position.Z);
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, targetPos.X, targetPos.Y, targetPos.Z);
                ped.PositionNoOffset = targetPos;
                ped.Heading = state.Heading;
            }

            if (state.MaxHealth >= 100)
                ped.MaxHealth = state.MaxHealth;
            ped.Health = state.Health >= 110 ? Math.Min(state.Health, ped.MaxHealth) : ped.MaxHealth;
            ped.Armor = Math.Max(0, state.Armor);

            if (restoreWeapons && state.Weapons.Count > 0)
            {
                ped.Weapons.RemoveAll();
                foreach (WeaponSnapshot ws in state.Weapons)
                {
                    try
                    {
                        WeaponHash wHash = (WeaponHash)ws.Hash;
                        Weapon w = ped.Weapons.Give(wHash, ws.Ammo, false, true);
                        if (w != null && w.IsPresent)
                        {
                            w.Tint = (WeaponTint)ws.Tint;
                            if (w.Components != null)
                            {
                                foreach (uint compHash in ws.Components)
                                {
                                    WeaponComponent comp = w.Components[(WeaponComponentHash)compHash];
                                    if (comp != null)
                                        comp.Active = true;
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.Log(LogLevel.Debug, $"Failed restoring weapon {ws.Hash}: {ex.Message}");
                    }
                }

                if (state.SelectedWeaponHash != 0)
                {
                    ped.Weapons.Select((WeaponHash)state.SelectedWeaponHash, true);
                }
            }
        }

        public void StartSwitchDescent()
        {
            Ped ped = Game.Player.Character;
            Function.Call(Hash.SWITCH_TO_MULTI_SECONDPART, ped.Handle);
        }

        public bool IsPlayerSwitchInProgress() =>
            Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);

        public void StopPlayerSwitchFailsafe()
        {
            if (IsPlayerSwitchInProgress())
                Function.Call(Hash.STOP_PLAYER_SWITCH);
        }

        public void EnsurePlayerControlEnabled()
        {
            Game.Player.SetControlState(true, SetPlayerControlFlags.None);
        }

        private static Model ResolveModel(CharacterSlot slot, string onlineGender)
        {
            switch (slot)
            {
                case CharacterSlot.Michael:
                    return new Model(PedHash.Michael);
                case CharacterSlot.Franklin:
                    return new Model(PedHash.Franklin);
                case CharacterSlot.Trevor:
                    return new Model(PedHash.Trevor);
                case CharacterSlot.Online:
                    return string.Equals(onlineGender, "M", StringComparison.OrdinalIgnoreCase)
                        ? new Model(PedHash.FreemodeMale01)
                        : new Model(PedHash.FreemodeFemale01);
                default:
                    return new Model(PedHash.Michael);
            }
        }
    }
}
