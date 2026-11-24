using System;
using System.Collections.Generic;
using System.IO;

namespace OnlineCharacterWheelSwitch.Core
{
    public sealed class DiskCharacterStateStore : IStateStore
    {
        private readonly string _stateFilePath;
        private readonly Dictionary<CharacterSlot, CharacterState> _states;

        public DiskCharacterStateStore(string stateFilePath)
        {
            _stateFilePath = stateFilePath;
            _states = !string.IsNullOrWhiteSpace(stateFilePath) && File.Exists(stateFilePath)
                ? CharacterStateSerializer.FromIni(IniDocument.LoadFile(stateFilePath))
                : new Dictionary<CharacterSlot, CharacterState>();
        }

        public CharacterState GetOrCreate(CharacterSlot slot)
        {
            if (!_states.TryGetValue(slot, out var state))
            {
                state = new CharacterState(slot);
                _states[slot] = state;
            }
            return state;
        }

        public void SaveState(CharacterState state)
        {
            if (state == null)
                return;

            _states[state.Slot] = state;
        }

        public void PersistToDisk()
        {
            if (string.IsNullOrWhiteSpace(_stateFilePath))
                return;

            CharacterStateSerializer.ToIni(_states).SaveFile(_stateFilePath);
        }
    }
}
