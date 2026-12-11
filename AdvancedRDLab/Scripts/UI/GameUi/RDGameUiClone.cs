#nullable enable
using System;
using System.Collections.Generic;
using AdvancedRDLab.Utilities;
using Localizor;
using Localizor.LanguageChangeEvent;
using TMPro;
using UI.Smartphone;
using UnityEngine;
using UnityEngine.UI;

namespace AdvancedRDLab.UI.GameUi
{
    /// <summary>
    /// Runtime cloning helpers modeled on Real Life Overhaul's UiClone:
    /// clones native Big Ambitions UI elements asleep under a dormant holder,
    /// strips game-specific MonoBehaviours while preserving layout/graphics/audio,
    /// and rewires buttons/text cleanly.
    /// </summary>
    internal static class RDGameUiClone
    {
        public static Transform Dormant(Transform parent, string name)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.SetActive(false);
            holder.transform.SetParent(parent, false);
            return holder.transform;
        }

        public static GameObject? Asleep(GameObject? original, Transform? dormant, string name)
        {
            if (original == null || dormant == null)
            {
                ModLogger.Warn($"GameUi: nothing to copy for '{name}'");
                return null;
            }
            GameObject copy = UnityEngine.Object.Instantiate(original, dormant, false);
            copy.name = name;
            if (!copy.CompareTag("Untagged"))
                copy.tag = "Untagged";
            return copy;
        }

        public static void StripGameScripts(GameObject? copy, Func<MonoBehaviour, bool>? keep = null)
        {
            if (copy == null) return;
            var all = new List<MonoBehaviour>(64);
            copy.GetComponentsInChildren(true, all);
            var gameAssembly = typeof(SmartphoneUI).Assembly;
            all.RemoveAll(m => m == null || m.GetType().Assembly != gameAssembly || (keep != null && keep(m)));

            for (int pass = 0; pass < 4 && all.Count > 0; pass++)
            {
                for (int i = all.Count - 1; i >= 0; i--)
                {
                    MonoBehaviour script = all[i];
                    if (script == null)
                    {
                        all.RemoveAt(i);
                    }
                    else if (pass == 3 || !Needed(script, all))
                    {
                        UnityEngine.Object.DestroyImmediate(script);
                        all.RemoveAt(i);
                    }
                }
            }
        }

        private static bool Needed(MonoBehaviour script, List<MonoBehaviour> others)
        {
            Type type = script.GetType();
            for (int i = 0; i < others.Count; i++)
            {
                MonoBehaviour other = others[i];
                if (other == null || other == script || other.gameObject != script.gameObject)
                    continue;
                object[] needs = other.GetType().GetCustomAttributes(typeof(RequireComponent), true);
                for (int n = 0; n < needs.Length; n++)
                {
                    var need = (RequireComponent)needs[n];
                    if (Is(need.m_Type0, type) || Is(need.m_Type1, type) || Is(need.m_Type2, type))
                        return true;
                }
            }
            return false;
        }

        private static bool Is(Type? wanted, Type actual) => wanted != null && wanted.IsAssignableFrom(actual);

        public static void KeepOnly(Transform? parent, params string[] names)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (Array.IndexOf(names, child.name) < 0)
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        public static Transform? Need(Transform? root, string path, string what)
        {
            Transform? found = root != null ? root.Find(path) : null;
            if (found == null)
                ModLogger.Warn($"GameUi: {what}: '{path}' not found in game UI");
            return found;
        }

        public static Button? Rewire(Component? under, Action? click)
        {
            Button? button = under != null ? under.GetComponent<Button>() : null;
            if (button == null) return null;
            button.onClick = new Button.ButtonClickedEvent();
            if (click != null)
                button.onClick.AddListener(() => Safe(click));
            return button;
        }

        public static void Safe(Action? action)
        {
            if (action == null) return;
            try
            {
                action();
            }
            catch (Exception ex)
            {
                ModLogger.Error("GameUi click handler error", ex);
            }
        }

        public static void Key(Component? text, string key)
        {
            if (text == null) return;
            string resolved = ModLoc.Get(key);
            var localised = text.GetComponent<TextLocalizationComponent>();
            if (localised != null)
            {
                localised.Arguments = null;
                localised.Prefix = string.Empty;
                localised.Suffix = string.Empty;
                localised.SetValue(resolved, true);
                return;
            }
            var plain = text.GetComponent<TMP_Text>();
            if (plain != null)
                plain.text = resolved;
        }

        public static void Words(Component? text, string? words)
        {
            if (text == null) return;
            string value = words ?? string.Empty;
            var localised = text.GetComponent<TextLocalizationComponent>();
            if (localised != null)
            {
                localised.Arguments = null;
                localised.Prefix = string.Empty;
                localised.Suffix = string.Empty;
                localised.SetValue(value, true);
                return;
            }
            var plain = text.GetComponent<TMP_Text>();
            if (plain != null)
                plain.text = value;
        }

        public static void Visible(CanvasGroup? group)
        {
            if (group == null) return;
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }
    }
}
