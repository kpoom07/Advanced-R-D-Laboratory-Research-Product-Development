#nullable enable
using System;
using System.Reflection;
using AdvancedRDLab.Utilities;
using Localizor.LanguageChangeEvent;
using TMPro;
using UI;
using UI.Smartphone;
using UnityEngine;
using UnityEngine.UI;

namespace AdvancedRDLab.UI.GameUi
{
    /// <summary>
    /// Native Big Ambitions phone + FullMenu top-bar app host, modeled on Real Life Overhaul's PhoneApp.
    /// Installs an app button on BOTH the HUD SmartphoneUI AND the FullMenu top app bar,
    /// and hosts the app's panel inside FullMenu.appsContainer so native ESC, Back, top-bar switching,
    /// and other mods (including RLO) coexist seamlessly.
    /// </summary>
    internal sealed class RDPhoneAppHost
    {
        private static readonly FieldInfo? HudTemplateField =
            typeof(SmartphoneUI).GetField("appButtonTemplate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo? MenuTemplateField =
            typeof(FullMenu).GetField("appButtonTemplate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private readonly string _id;
        private readonly Func<string> _getTitle;
        private readonly Func<Sprite?> _getIcon;
        private readonly Func<FullMenu, Transform, GameObject?> _build;
        private readonly Action? _onOpened;
        private readonly Action? _onClosed;

        private SmartphoneUI? _phone;
        private FullMenu? _menu;
        private SmartphoneAppButton? _hudButton;
        private FullMenuAppButton? _menuButton;
        private Transform? _dormant;
        private bool _pending;
        private int _badge;

        public GameObject? Root { get; private set; }
        public bool Installed => (_pending ? _menu != null : Root != null) && _hudButton != null && _menuButton != null;
        public bool Showing => Root != null && Root.activeInHierarchy;

        public RDPhoneAppHost(
            string id,
            Func<string> getTitle,
            Func<Sprite?> getIcon,
            Func<FullMenu, Transform, GameObject?> build,
            Action? onOpened = null,
            Action? onClosed = null)
        {
            _id = id;
            _getTitle = getTitle;
            _getIcon = getIcon;
            _build = build;
            _onOpened = onOpened;
            _onClosed = onClosed;
        }

        public static bool IsPhoneReady()
        {
            UIs? uis = InstanceBehavior<UIs>.Instance;
            if (uis == null || uis.smartphoneUI == null || uis.fullMenu == null || uis.fullMenu.appsContainer == null)
                return false;
            SmartphoneUI phone = uis.smartphoneUI;
            FullMenu menu = uis.fullMenu;
            if (phone.appButtons == null || phone.appButtons.Count == 0)
                return false;
            return IsMenuBuilt(menu);
        }

        private static bool IsMenuBuilt(FullMenu menu)
        {
            Transform? template = null;
            try
            {
                template = MenuTemplateField?.GetValue(menu) as Transform;
            }
            catch (Exception ex)
            {
                ModLogger.Error("GameUi: MenuTemplateField read failed", ex);
            }
            if (template == null || template.parent == null)
                return menu.GetComponentInChildren<FullMenuAppButton>(false) != null;

            Transform row = template.parent;
            for (int i = 0; i < row.childCount; i++)
            {
                Transform child = row.GetChild(i);
                if (child != template && child.gameObject.activeSelf &&
                    Enum.TryParse(child.name, out AppName _) &&
                    child.GetComponent<FullMenuAppButton>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryInstall()
        {
            if (Installed) return true;
            if (!IsPhoneReady()) return false;

            UIs? uis = InstanceBehavior<UIs>.Instance;
            if (uis == null || uis.smartphoneUI == null || uis.fullMenu == null) return false;

            _phone = uis.smartphoneUI;
            _menu = uis.fullMenu;

            try
            {
                Transform? hudTemplate = FindTemplate(_phone, HudTemplateField, _phone.transform, typeof(SmartphoneAppButton));
                Transform? menuTemplate = FindTemplate(_menu, MenuTemplateField, _menu.transform, typeof(FullMenuAppButton));
                if (hudTemplate == null || menuTemplate == null || hudTemplate.parent == null || menuTemplate.parent == null)
                {
                    ModLogger.Warn($"GameUi: app button template missing for '{_id}'");
                    return false;
                }

                // Clean up any stale buttons with same name (e.g., hot reload)
                Transform? existingHud = hudTemplate.parent.Find(_id);
                if (existingHud != null) UnityEngine.Object.Destroy(existingHud.gameObject);
                Transform? existingMenu = menuTemplate.parent.Find(_id);
                if (existingMenu != null) UnityEngine.Object.Destroy(existingMenu.gameObject);

                Transform dormantParent = _menu.canvasGroup != null ? _menu.canvasGroup.transform : _menu.transform;
                _dormant = RDGameUiClone.Dormant(dormantParent, "ARDL Dormant " + _id);

                Sprite? icon = _getIcon();
                string title = _getTitle();

                // Clone asleep in dormant holder first so pagers (RLO / AlunaPhonePages / BizSuite)
                // only see the button once it is fully dressed and activated.
                Transform hud = UnityEngine.Object.Instantiate(hudTemplate, _dormant, false);
                hud.gameObject.SetActive(false);
                hud.name = _id;
                hud.gameObject.tag = "Untagged";
                _hudButton = hud.GetComponent<SmartphoneAppButton>();

                Transform inMenu = UnityEngine.Object.Instantiate(menuTemplate, _dormant, false);
                inMenu.gameObject.SetActive(false);
                inMenu.name = _id;
                inMenu.gameObject.tag = "Untagged";
                _menuButton = inMenu.GetComponent<FullMenuAppButton>();

                if (_hudButton == null || _menuButton == null)
                {
                    UnityEngine.Object.Destroy(hud.gameObject);
                    UnityEngine.Object.Destroy(inMenu.gameObject);
                    Remove();
                    return false;
                }

                DressButton(hud, _hudButton, title, icon, Open);
                DressButton(inMenu, _menuButton, title, icon, Open);
                _hudButton.HideOutline();
                _hudButton.UpdateBadgeCount(_badge);
                _menuButton.HideSelectedIcon();

                hud.SetParent(hudTemplate.parent, false);
                hud.gameObject.SetActive(true);

                inMenu.SetParent(menuTemplate.parent, false);
                inMenu.gameObject.SetActive(true);

                _pending = true;
                ModLogger.Info($"GameUi: installed '{_id}' on HUD SmartphoneUI and FullMenu top app bar.");
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"GameUi: failed to install '{_id}'", ex);
                Remove();
                return false;
            }
        }

        private static Transform? FindTemplate(object owner, FieldInfo? field, Transform under, Type buttonType)
        {
            try
            {
                if (field != null && field.GetValue(owner) is Transform t && t != null && t.GetComponent(buttonType) != null)
                    return t;
            }
            catch { /* fallback below */ }

            Component[] all = under.GetComponentsInChildren(buttonType, true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "AppButtonTemplate")
                    return all[i].transform;
            }
            return all.Length > 0 ? all[0].transform : null;
        }

        private static void DressButton(Transform button, AppButton script, string title, Sprite? icon, Action click)
        {
            var titleLoc = button.GetComponentInChildren<TextLocalizationComponent>(true);
            if (titleLoc != null)
            {
                RDGameUiClone.Words(titleLoc, title);
            }
            else
            {
                var tmp = button.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null) tmp.text = title;
            }
            if (icon != null)
                script.SetIcon(icon);
            RDGameUiClone.Rewire(button, click);
        }

        public void RefreshButtonTitle()
        {
            string title = _getTitle();
            if (_hudButton != null) UpdateButtonLabel(_hudButton.transform, title);
            if (_menuButton != null) UpdateButtonLabel(_menuButton.transform, title);
            if (Showing && _menu != null && _menu.appNameLabel != null)
                RDGameUiClone.Words(_menu.appNameLabel, title);
        }

        private static void UpdateButtonLabel(Transform button, string title)
        {
            var titleLoc = button.GetComponentInChildren<TextLocalizationComponent>(true);
            if (titleLoc != null)
            {
                RDGameUiClone.Words(titleLoc, title);
                return;
            }
            var tmp = button.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.text = title;
        }

        public void SetBadge(int count)
        {
            if (count == _badge) return;
            _badge = count;
            if (_hudButton != null)
            {
                try { _hudButton.UpdateBadgeCount(count); }
                catch { /* ignore */ }
            }
        }

        public bool EnsureReady()
        {
            if (!_pending) return Root != null;
            _pending = false;
            if (_menu == null || _menu.appsContainer == null || _dormant == null)
                return false;

            GameObject? root = null;
            try
            {
                root = _build(_menu, _dormant);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"GameUi: Build failed for '{_id}'", ex);
                root = null;
            }
            if (root == null)
                return false;

            root.SetActive(false);
            root.name = _id;
            root.transform.SetParent(_menu.appsContainer, false);
            if (root.GetComponent<CanvasGroup>() == null)
                root.AddComponent<CanvasGroup>();

            var marker = root.AddComponent<RDPhoneAppRoot>();
            marker.Host = this;
            Root = root;
            return true;
        }

        public void Open()
        {
            if (!Installed && !TryInstall())
                return;
            if (!EnsureReady() || _menu == null || Root == null)
                return;

            try
            {
                if (_phone != null)
                {
                    try { _phone.StopOutliningCurrentApp(); } catch { /* ignore */ }
                }
                UIs? uis = InstanceBehavior<UIs>.Instance;
                if (uis != null && uis.buildingResume != null)
                {
                    try { uis.buildingResume.Close(); } catch { /* ignore */ }
                }

                bool wasOpen = FullMenu.IsOpen;
                Transform container = _menu.appsContainer;
                for (int i = 0; i < container.childCount; i++)
                {
                    GameObject child = container.GetChild(i).gameObject;
                    bool mine = child == Root;
                    if (child.activeSelf != mine)
                        child.SetActive(mine);
                }

                var root = Root.GetComponent<RDPhoneAppRoot>();
                if (root != null)
                    root.FadeIn(wasOpen ? _menu.transitionDuration : 0f);

                if (!wasOpen)
                    _menu.Toggle(true);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"GameUi: Open failed for '{_id}'", ex);
            }
        }

        public void Close()
        {
            if (!Showing) return;
            try
            {
                if (_menu != null && FullMenu.IsOpen)
                    _menu.Toggle(false);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"GameUi: Close failed for '{_id}'", ex);
            }
        }

        internal void OnPanelShown()
        {
            try
            {
                if (_menu != null && _menu.appNameLabel != null)
                {
                    RDGameUiClone.Words(_menu.appNameLabel, _getTitle());
                }
                if (_menuButton != null && _menuButton.transform.parent != null)
                {
                    FullMenuAppButton[] all = _menuButton.transform.parent.GetComponentsInChildren<FullMenuAppButton>(false);
                    for (int i = 0; i < all.Length; i++)
                        all[i].HideSelectedIcon();
                    _menuButton.ShowSelectedIcon();
                }
                _onOpened?.Invoke();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"GameUi: OnPanelShown error for '{_id}'", ex);
            }
        }

        internal void OnPanelHidden()
        {
            try
            {
                if (_menuButton != null)
                    _menuButton.HideSelectedIcon();
                _onClosed?.Invoke();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"GameUi: OnPanelHidden error for '{_id}'", ex);
            }
        }

        public void Remove()
        {
            Retire(_hudButton != null ? _hudButton.gameObject : null);
            Retire(_menuButton != null ? _menuButton.gameObject : null);
            Retire(Root);
            Retire(_dormant != null ? _dormant.gameObject : null);
            _hudButton = null;
            _menuButton = null;
            _dormant = null;
            _menu = null;
            _phone = null;
            _pending = false;
            Root = null;
        }

        private static void Retire(GameObject? thing)
        {
            if (thing == null) return;
            if (GameManager.isCitySceneBeingUnloaded)
            {
                UnityEngine.Object.Destroy(thing);
                return;
            }
            thing.SetActive(false);
            thing.name = "ARDL Gone";
            thing.transform.SetParent(null, false);
            UnityEngine.Object.Destroy(thing);
        }
    }

    internal sealed class RDPhoneAppRoot : MonoBehaviour
    {
        internal RDPhoneAppHost? Host;

        private void OnEnable()
        {
            Host?.OnPanelShown();
        }

        private void OnDisable()
        {
            var group = GetComponent<CanvasGroup>();
            if (group != null) group.alpha = 1f;
            Host?.OnPanelHidden();
        }

        internal void FadeIn(float seconds)
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null) return;
            if (seconds <= 0f)
            {
                group.alpha = 1f;
                return;
            }
            RDPanelFade fade = GetComponent<RDPanelFade>() ?? gameObject.AddComponent<RDPanelFade>();
            fade.Begin(group, seconds);
        }
    }

    internal sealed class RDPanelFade : MonoBehaviour
    {
        private CanvasGroup? _group;
        private float _from;
        private float _for;

        internal void Begin(CanvasGroup group, float seconds)
        {
            _group = group;
            _from = Time.unscaledTime;
            _for = seconds;
            group.alpha = 0f;
            enabled = true;
        }

        private void Update()
        {
            float t = _group != null && _for > 0f ? (Time.unscaledTime - _from) / _for : 1f;
            if (_group != null)
                _group.alpha = Mathf.Clamp01(t);
            if (t >= 1f)
                enabled = false;
        }

        private void OnDisable()
        {
            if (_group != null) _group.alpha = 1f;
            enabled = false;
        }
    }
}
