#nullable enable
using System;
using BAModAPI;
using UnityEngine;

namespace AdvancedRDLab.Utilities
{
    public static class ModLogger
    {
        private const string Prefix = "[AdvancedRDLab] ";
        private static IModLogger? _sdkLogger;

        public static bool ShowDebugLogs { get; set; }

        public static void Initialize(IModLogger? logger)
        {
            _sdkLogger = logger;
        }

        public static void Info(string message)
        {
            if (_sdkLogger != null)
                _sdkLogger.Info(message);
            else
                Debug.Log(Prefix + message);
        }

        public static void DebugLog(string message)
        {
            if (!ShowDebugLogs)
                return;

            Info("[DEBUG] " + message);
        }

        public static void Warn(string message)
        {
            if (_sdkLogger != null)
                _sdkLogger.Warn(message);
            else
                Debug.LogWarning(Prefix + message);
        }

        public static void Error(string message, Exception? ex = null)
        {
            var full = ex != null ? $"{message}: {ex}" : message;
            if (_sdkLogger != null)
                _sdkLogger.Error(full);
            else
                Debug.LogError(Prefix + full);
        }
    }
}
