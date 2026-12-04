#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Localizor;
using Newtonsoft.Json;

namespace AdvancedRDLab.Utilities
{
    /// <summary>
    /// Localization helper that queries Big Ambitions' LocalizorManager first and falls back
    /// to the mod's Locales/*.json files so UI text is never hardcoded or blank.
    /// </summary>
    public static class ModLoc
    {
        private static Dictionary<string, string> _fallbackEn = new(StringComparer.OrdinalIgnoreCase);
        private static Dictionary<string, string> _fallbackTh = new(StringComparer.OrdinalIgnoreCase);

        public static void LoadFallbackLocales(string? modRootPath)
        {
            if (string.IsNullOrWhiteSpace(modRootPath))
                return;

            var localesDir = Path.Combine(modRootPath, "Locales");
            _fallbackEn = ReadLocaleFile(Path.Combine(localesDir, "en.json"));
            _fallbackTh = ReadLocaleFile(Path.Combine(localesDir, "th.json"));
        }

        public static string Get(string key, params (string Name, object Value)[] args)
        {
            string? resolved = null;

            try
            {
                if (LocalizorManager.IsLocalizedKey(key))
                {
                    resolved = LocalizorManager.GetLocalization(key, null);
                }
            }
            catch
            {
                // Ignore if LocalizorManager is not initialized yet.
            }

            string result;
            if (string.IsNullOrEmpty(resolved) || string.Equals(resolved, key, StringComparison.Ordinal))
            {
                var locale = GetCurrentLocaleSafe();
                if (locale.StartsWith("th", StringComparison.OrdinalIgnoreCase) && _fallbackTh.TryGetValue(key, out var thVal))
                    result = thVal;
                else if (_fallbackEn.TryGetValue(key, out var enVal))
                    result = enVal;
                else
                    result = key;
            }
            else
            {
                result = resolved!;
            }

            if (args != null && args.Length > 0)
            {
                foreach (var (name, value) in args)
                {
                    result = result.Replace("{" + name + "}", value?.ToString() ?? string.Empty);
                }
            }

            return result;
        }

        private static string GetCurrentLocaleSafe()
        {
            try
            {
                return LocalizorManager.LoadedLocale ?? "en";
            }
            catch
            {
                return "en";
            }
        }

        private static Dictionary<string, string> ReadLocaleFile(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                var json = File.ReadAllText(path);
                var parsed = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                return parsed != null
                    ? new Dictionary<string, string>(parsed, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to read fallback locale '{path}': {ex.Message}");
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
        }
    }
}
