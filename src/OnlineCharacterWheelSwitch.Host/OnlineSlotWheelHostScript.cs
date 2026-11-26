using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using GTA;
using GTA.UI;

namespace OnlineCharacterWheelSwitch.Host
{
    /// <summary>
    /// Static SHVDN3 host script. Loads OnlineCharacterWheelSwitch.Logic.dll from raw bytes
    /// (Assembly.Load(byte[], byte[])) so Windows never locks the Logic DLL on disk, enabling
    /// instant live hot-reload without restarting GTA V.
    /// </summary>
    public sealed class OnlineSlotWheelHostScript : Script
    {
        private const string LogicEntryTypeName = "OnlineCharacterWheelSwitch.Logic.WheelLogicEntry";

        private readonly string _dataDir;
        private readonly string _logicDllPath;
        private readonly string _logicPdbPath;
        private readonly string _logPath;

        private object _logicInstance;
        private MethodInfo _onTickMethod;
        private MethodInfo _onUnloadMethod;

        private DateTime _lastLoadedWriteUtc = DateTime.MinValue;
        private DateTime _pendingReloadAtUtc = DateTime.MinValue;
        private DateTime _lastPollUtc = DateTime.MinValue;
        private bool _forceReloadRequested;

        public OnlineSlotWheelHostScript()
        {
            string scriptsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scripts");
            if (!Directory.Exists(scriptsDir))
                scriptsDir = BaseDirectory;

            _dataDir = Path.Combine(scriptsDir, "OnlineCharacterWheelSwitch");
            Directory.CreateDirectory(_dataDir);

            _logicDllPath = Path.Combine(_dataDir, "OnlineCharacterWheelSwitch.Logic.hotdll");
            _logicPdbPath = Path.Combine(_dataDir, "OnlineCharacterWheelSwitch.Logic.hotpdb");
            _logPath = Path.Combine(_dataDir, "OnlineCharacterWheelSwitch.log");

            Interval = 0;
            Tick += OnTick;
            KeyUp += OnKeyUp;
            Aborted += OnAborted;

            Log("Host initialized. Press F9 anytime to force-reload Logic DLL.");
            TryLoadLogic(isReload: false);
        }

        private void OnKeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F9)
            {
                _forceReloadRequested = true;
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            try
            {
                DateTime now = DateTime.UtcNow;

                if (_forceReloadRequested)
                {
                    _forceReloadRequested = false;
                    TryLoadLogic(isReload: true);
                }
                else if ((now - _lastPollUtc).TotalMilliseconds >= 500)
                {
                    _lastPollUtc = now;
                    CheckForUpdatedLogicDll(now);
                }

                if (_pendingReloadAtUtc != DateTime.MinValue && now >= _pendingReloadAtUtc)
                {
                    _pendingReloadAtUtc = DateTime.MinValue;
                    TryLoadLogic(isReload: true);
                }

                if (_logicInstance != null && _onTickMethod != null)
                {
                    _onTickMethod.Invoke(_logicInstance, null);
                }
            }
            catch (TargetInvocationException tie)
            {
                Log($"Logic OnTick exception: {tie.InnerException?.Message ?? tie.Message}");
            }
            catch (Exception ex)
            {
                Log($"Host OnTick exception: {ex.Message}");
            }
        }

        private void OnAborted(object sender, EventArgs e)
        {
            UnloadCurrentLogic();
            Log("Host aborted.");
        }

        private void CheckForUpdatedLogicDll(DateTime nowUtc)
        {
            if (!File.Exists(_logicDllPath))
                return;

            DateTime writeUtc = File.GetLastWriteTimeUtc(_logicDllPath);
            if (writeUtc > _lastLoadedWriteUtc)
            {
                // Debounce 350ms so dotnet build finishes writing both .dll and .pdb.
                if (_pendingReloadAtUtc == DateTime.MinValue)
                {
                    _pendingReloadAtUtc = nowUtc.AddMilliseconds(350);
                }
            }
        }

        private void TryLoadLogic(bool isReload)
        {
            if (!File.Exists(_logicDllPath))
            {
                Log($"Logic DLL not found at {_logicDllPath}");
                return;
            }

            try
            {
                byte[] dllBytes = File.ReadAllBytes(_logicDllPath);
                byte[] pdbBytes = File.Exists(_logicPdbPath) ? File.ReadAllBytes(_logicPdbPath) : null;

                UnloadCurrentLogic();

                Assembly asm = pdbBytes != null
                    ? Assembly.Load(dllBytes, pdbBytes)
                    : Assembly.Load(dllBytes);

                Type entryType = asm.GetType(LogicEntryTypeName, throwOnError: true);
                object instance = Activator.CreateInstance(entryType, new object[] { _dataDir });

                _onTickMethod = entryType.GetMethod("OnTick", BindingFlags.Public | BindingFlags.Instance);
                _onUnloadMethod = entryType.GetMethod("OnUnload", BindingFlags.Public | BindingFlags.Instance);
                _logicInstance = instance;
                _lastLoadedWriteUtc = File.GetLastWriteTimeUtc(_logicDllPath);

                string msg = isReload ? "Hot-reloaded mod logic!" : "Loaded mod logic!";
                Log(msg);
                Notification.PostTicker($"~b~[Mod]~s~ {msg}", false, true);
            }
            catch (Exception ex)
            {
                Log($"Failed to {(isReload ? "hot-reload" : "load")} Logic DLL: {ex.Message}");
                Notification.PostTicker($"~r~[Mod]~s~ Reload failed: {ex.Message}", true, true);
            }
        }

        private void UnloadCurrentLogic()
        {
            if (_logicInstance == null)
                return;

            try
            {
                _onUnloadMethod?.Invoke(_logicInstance, null);
            }
            catch (Exception ex)
            {
                Log($"Logic OnUnload error: {ex.Message}");
            }
            finally
            {
                _logicInstance = null;
                _onTickMethod = null;
                _onUnloadMethod = null;
            }
        }

        private void Log(string message)
        {
            try
            {
                File.AppendAllText(_logPath, $"[{DateTime.Now:HH:mm:ss}] [Host] {message}{Environment.NewLine}");
            }
            catch
            {
                // Ignore logging IO errors inside game tick.
            }
        }
    }
}
