using System;
using System.IO;
using System.Text;
using OnlineCharacterWheelSwitch.Core;

namespace OnlineCharacterWheelSwitch.Shvdn
{
    public sealed class FileLogger : ILogger
    {
        private readonly string _logPath;
        private readonly Func<LogLevel> _levelProvider;
        private readonly object _sync = new object();
        private const long MaxBytes = 512 * 1024;

        public FileLogger(string logPath, Func<LogLevel> levelProvider)
        {
            _logPath = logPath;
            _levelProvider = levelProvider ?? (() => LogLevel.Info);

            try
            {
                string dir = Path.GetDirectoryName(_logPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                if (File.Exists(_logPath) && new FileInfo(_logPath).Length > MaxBytes)
                {
                    File.WriteAllText(_logPath, string.Empty, Encoding.UTF8);
                }
            }
            catch
            {
                // Ignore logger initialization I/O failures inside game process.
            }
        }

        public void Log(LogLevel level, string message)
        {
            if (level > _levelProvider())
                return;

            try
            {
                lock (_sync)
                {
                    string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}{Environment.NewLine}";
                    File.AppendAllText(_logPath, line, Encoding.UTF8);
                }
            }
            catch
            {
                // Never throw from logging inside SHVDN Tick.
            }
        }
    }
}
