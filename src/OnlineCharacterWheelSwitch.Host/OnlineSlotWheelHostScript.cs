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
        private readonly string _logPath;

        private object _logicInstance;
        private MethodInfo _onTickMethod;
        private MethodInfo _onUnloadMethod;

        private string _lastLoadedPath;
        private DateTime _lastLoadedWriteUtc = DateTime.MinValue;
        private string _pendingPath;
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

            _logPath = Path.Combine(_dataDir, "OnlineCharacterWheelSwitch.log");

            Interval = 0;
            Tick += OnTick;
            KeyUp += OnKeyUp;
            Aborted += OnAborted;

            Log("Host initialized. Press F9 anytime to force-reload Logic DLL.");
            TryLoadLatestLogic(isReload: false);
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
                    TryLoadLatestLogic(isReload: true);
                }
                else if ((now - _lastPollUtc).TotalMilliseconds >= 500)
                {
                    _lastPollUtc = now;
                    CheckForUpdatedLogicDll(now);
                }

                if (_pendingReloadAtUtc != DateTime.MinValue && now >= _pendingReloadAtUtc)
                {
                    _pendingReloadAtUtc = DateTime.MinValue;
                    TryLoadLatestLogic(isReload: true, explicitPath: _pendingPath);
                    _pendingPath = null;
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

        private string FindLatestLogicDll()
        {
            if (!Directory.Exists(_dataDir))
                return null;

            string[] files = Directory.GetFiles(_dataDir, "OnlineCharacterWheelSwitch.Logic*.hotdll");
            if (files.Length == 0)
                return null;

            string best = null;
            DateTime bestTime = DateTime.MinValue;
            foreach (string f in files)
            {
                DateTime wt = File.GetLastWriteTimeUtc(f);
                if (best == null || wt > bestTime)
                {
                    best = f;
                    bestTime = wt;
                }
            }
            return best;
        }

        private void CheckForUpdatedLogicDll(DateTime nowUtc)
        {
            string latest = FindLatestLogicDll();
            if (latest == null)
                return;

            DateTime writeUtc = File.GetLastWriteTimeUtc(latest);
            bool isNewer = !string.Equals(latest, _lastLoadedPath, StringComparison.OrdinalIgnoreCase) || writeUtc > _lastLoadedWriteUtc;
            if (isNewer && _pendingReloadAtUtc == DateTime.MinValue)
            {
                _pendingPath = latest;
                _pendingReloadAtUtc = nowUtc.AddMilliseconds(350);
            }
        }

        private void TryLoadLatestLogic(bool isReload, string explicitPath = null)
        {
            string dllPath = explicitPath ?? FindLatestLogicDll();
            if (string.IsNullOrEmpty(dllPath) || !File.Exists(dllPath))
            {
                Log($"Logic DLL not found in {_dataDir}");
                return;
            }

            string pdbPath = Path.ChangeExtension(dllPath, ".hotpdb");

            try
            {
                byte[] dllBytes = File.ReadAllBytes(dllPath);
                byte[] pdbBytes = File.Exists(pdbPath) ? File.ReadAllBytes(pdbPath) : null;

                UnloadCurrentLogic();

                Assembly asm = pdbBytes != null
                    ? Assembly.Load(dllBytes, pdbBytes)
                    : Assembly.Load(dllBytes);

                Type entryType = asm.GetType(LogicEntryTypeName, throwOnError: true);
                object instance = Activator.CreateInstance(entryType, new object[] { _dataDir });

                _onTickMethod = entryType.GetMethod("OnTick", BindingFlags.Public | BindingFlags.Instance);
                _onUnloadMethod = entryType.GetMethod("OnUnload", BindingFlags.Public | BindingFlags.Instance);
                _logicInstance = instance;
                _lastLoadedPath = dllPath;
                _lastLoadedWriteUtc = File.GetLastWriteTimeUtc(dllPath);

                string msg = isReload ? "Hot-reloaded mod logic!" : "Loaded mod logic!";
                Log($"{msg} ({Path.GetFileName(dllPath)})");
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
