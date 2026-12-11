#nullable enable
using System;
using System.Collections.Generic;
using AdvancedRDLab.Utilities;
using Localizor.LanguageChangeEvent;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdvancedRDLab.UI.GameUi
{
    internal enum RDCellTone : byte
    {
        Plain = 0,
        Yellow = 1,
        Red = 2,
        Green = 3
    }

    internal enum RDPartKind
    {
        Heavy,
        Light,
        Buttons
    }

    internal static class RDLeftPaneRules
    {
        public const int PadLeft = 56;
        public const int PadRight = 14;
        public const int PadTop = 40;
        public const int PadBottom = 34;
        public const int Gutter = 36;
        public const float BarWidth = 12f;
        public const float DefaultRoom = 843f;
        public const float RowGap = 24f;
        public const float PairGap = 28f;
        public const float Slack = 2f;
        public const float BodySpacing = 14f;
        public const float GroupPadX = 24f;
        public const float GroupPadTop = 20f;
        public const float GroupPadBottom = 22f;
        public const float GroupSpacing = 12f;
        public const float ChipsShare = 0.42f;

        public const float SubtitleSize = 27f;
        public const float BodySize = 28.68f;
        public const float LabelSize = BodySize;
        public const float HeadingSize = 24f;
        public const float ChipSize = 21f;
        public const float NoteSize = 24f;
        public const float LineSpacing = 8f;
        public const float RuleHeight = 2f;
        public const float AccentWidth = 88f;
        public const float AccentHeight = 8f;
        public const float MeterHeight = 14f;
        public const float MarkSize = 30f;
        public const float HeadingTracking = 6f;
        public const float ChipTracking = 4f;

        public static string CleanLabel(string? label)
        {
            if (string.IsNullOrEmpty(label)) return string.Empty;
            int end = label!.Length;
            while (end > 0 && (label[end - 1] == ' ' || label[end - 1] == ':' || label[end - 1] == '：'))
                end--;
            return end == label.Length ? label : label.Substring(0, end);
        }

        public static float LabelWidth(float label, float value, float room, float gap)
        {
            float l = label > 0f ? label : 0f, v = value > 0f ? value : 0f;
            if (!(room > 0f)) return l;
            if (l + v + gap <= room) return l;
            float half = room * 0.5f;
            if (l <= half) return l;
            if (v <= half) return Math.Max(0f, room - v - gap);
            return Math.Max(0f, (room - gap) * 0.5f);
        }

        public static bool OneLine(float label, float value, float room, float gap)
        {
            float l = label > 0f ? label : 0f, v = value > 0f ? value : 0f;
            return room > 0f && l + v + gap <= room;
        }

        public static float Half(float room) => Math.Max(0f, (room - PairGap) * 0.5f);
        public static bool ChipsBelow(float chips, float room) => room > 0f && chips > room * ChipsShare;

        public static float Fill(long have, long want)
        {
            if (want <= 0) return have > 0 || want == 0 ? 1f : 0f;
            if (have <= 0) return 0f;
            return have >= want ? 1f : (float)have / want;
        }

        public static float ClampShare(float share) => !(share > 0f) ? 0f : share >= 1f ? 1f : share;

        public static int FootRows(RDPartKind[] kinds, int count, bool[] toFoot)
        {
            int last = -1;
            for (int i = 0; i < count; i++)
                if (kinds[i] == RDPartKind.Heavy) last = i;
            int moved = 0;
            for (int i = 0; i < count; i++)
            {
                bool go = kinds[i] == RDPartKind.Buttons && i > last;
                toFoot[i] = go;
                if (go) moved++;
            }
            return moved;
        }

        public static bool SamePage(string? a, string? b) =>
            string.Equals(a ?? string.Empty, b ?? string.Empty, StringComparison.Ordinal);

        public static float KeepOffset(bool samePage, float offset) =>
            samePage && offset > 0f ? offset : 0f;
    }

    internal static class RDButtonRules
    {
        public const float Gap = 20f;
        public const float Height = 80f;
        public const float RowPadding = 20f;
        public const float TextRoom = 80f;
        public const float Least = 160f;

        public static float Need(float wordsWidth)
        {
            float need = (wordsWidth > 0f ? wordsWidth : 0f) + TextRoom;
            return need > Least ? need : Least;
        }

        public static int Place(float width, float[] needs, int count, int[] line, float[] x, float[] w)
        {
            if (count <= 0) return 0;
            float room = width > 0f ? width : 0f;
            int lines = 0, first = 0;
            while (first < count)
            {
                float used = Math.Max(0f, needs[first]);
                int last = first;
                while (last + 1 < count && used + Gap + Math.Max(0f, needs[last + 1]) <= room)
                {
                    last++;
                    used += Gap + Math.Max(0f, needs[last]);
                }
                LayoutLine(room, needs, first, last, lines, line, x, w);
                lines++;
                first = last + 1;
            }
            return lines;
        }

        public static float Block(int lines) => lines > 0 ? lines * Height + (lines - 1) * Gap : 0f;
        public static float RowHeight(int lines) => lines > 0 ? Block(lines) + 2f * RowPadding : 0f;

        public static float Top(float rowHeight, int lines, int lineIndex)
        {
            float spare = rowHeight - Block(lines);
            float start = spare > 0f ? spare * 0.5f : 0f;
            return start + lineIndex * (Height + Gap);
        }

        private static void LayoutLine(float room, float[] needs, int first, int last, int index, int[] line, float[] x, float[] w)
        {
            int k = last - first + 1;
            float share = (room - (k - 1) * Gap) / k;
            bool equal = true;
            float total = 0f;
            for (int i = first; i <= last; i++)
            {
                float need = Math.Max(0f, needs[i]);
                total += need;
                equal &= need <= share;
            }
            float extra = (room - (k - 1) * Gap - total) / k;
            float at = 0f;
            for (int i = first; i <= last; i++)
            {
                float width = equal ? share : Math.Max(0f, needs[i]) + extra;
                if (i == last) width = room - at;
                width = Mathf.Clamp(width, 0f, room);
                line[i] = index;
                x[i] = at;
                w[i] = width;
                at += width + Gap;
            }
        }
    }

    internal sealed class RDButtonFlow : LayoutGroup
    {
        private struct Shown
        {
            public RectTransform Button;
            public int Kind;
            public string Key;
        }

        private readonly List<Shown> _shown = new(4);
        private readonly List<GameObject> _copies = new(4);
        private readonly List<RectTransform> _order = new(4);
        private float[] _needs = new float[6], _x = new float[6], _w = new float[6];
        private int[] _line = new int[6];
        private int _originals, _lines;

        public void Begin()
        {
            for (int i = 0; i < _copies.Count; i++)
            {
                GameObject copy = _copies[i];
                if (copy != null && copy.transform.parent == transform)
                {
                    copy.SetActive(false);
                    copy.transform.SetParent(null, false);
                    Destroy(copy);
                }
            }
            _copies.Clear();
            _shown.Clear();
            _originals = transform.childCount;
            for (int i = 0; i < _originals; i++)
                transform.GetChild(i).gameObject.SetActive(false);
            SetDirty();
        }

        public Transform? Take(int kind, string key)
        {
            for (int i = 0; i < _shown.Count; i++)
            {
                if (_shown[i].Kind == kind && _shown[i].Key == key && _shown[i].Button != null)
                    return _shown[i].Button;
            }
            int originals = _originals > 0 && _originals <= transform.childCount ? _originals : transform.childCount - _copies.Count;
            if (originals <= 0) return null;

            var own = (RectTransform)transform.GetChild(Mathf.Clamp(kind, 0, originals - 1));
            bool used = false;
            for (int i = 0; i < _shown.Count && !used; i++)
                used = _shown[i].Button == own;

            RectTransform button = own;
            if (used)
            {
                GameObject copy = Instantiate(own.gameObject, transform, false);
                copy.name = own.name + " (more)";
                for (int i = 0; i < copy.transform.childCount; i++)
                    copy.transform.GetChild(i).localScale = Vector3.one;
                _copies.Add(copy);
                button = (RectTransform)copy.transform;
            }
            _shown.Add(new Shown { Button = button, Kind = kind, Key = key });
            SetDirty();
            return button;
        }

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            Order();
            SetLayoutInputForAxis(0f, 0f, 1f, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            Place();
            float height = RDButtonRules.RowHeight(_lines);
            SetLayoutInputForAxis(height, height, -1f, 1);
        }

        public override void SetLayoutHorizontal()
        {
            Place();
            for (int i = 0; i < _order.Count; i++)
                SetChildAlongAxis(_order[i], 0, _x[i], _w[i]);
        }

        public override void SetLayoutVertical()
        {
            float height = rectTransform.rect.height;
            for (int i = 0; i < _order.Count; i++)
                SetChildAlongAxis(_order[i], 1, RDButtonRules.Top(height, _lines, _line[i]), RDButtonRules.Height);
        }

        private void Order()
        {
            _order.Clear();
            for (int i = 0; i < _shown.Count; i++)
            {
                RectTransform b = _shown[i].Button;
                if (b != null && rectChildren.Contains(b) && !_order.Contains(b))
                    _order.Add(b);
            }
            for (int i = 0; i < rectChildren.Count; i++)
            {
                if (!_order.Contains(rectChildren[i]))
                    _order.Add(rectChildren[i]);
            }
            if (_needs.Length < _order.Count)
            {
                int sz = _order.Count * 2;
                _needs = new float[sz];
                _x = new float[sz];
                _w = new float[sz];
                _line = new int[sz];
            }
            for (int i = 0; i < _order.Count; i++)
            {
                var words = _order[i].GetComponentInChildren<TMP_Text>(true);
                _needs[i] = RDButtonRules.Need(words != null && !string.IsNullOrEmpty(words.text) ? words.preferredWidth : 0f);
            }
        }

        private void Place()
        {
            _lines = RDButtonRules.Place(rectTransform.rect.width - padding.horizontal, _needs, _order.Count, _line, _x, _w);
            for (int i = 0; i < _order.Count; i++)
                _x[i] += padding.left;
        }
    }

    /// <summary>
    /// Exact white left inspector card cloned from MyEmployees/Left/WhiteBox (modeled on RLO's InfoBox):
    /// fixed Head (accent bar, title, chips, subtitle), scrolling Body (section cards, fact rows, meters, checks, notes, selector),
    /// and fixed Foot (hairline + action buttons + footer note).
    /// </summary>
    internal sealed class RDInfoBox
    {
        public const int Positive = 0, Negative = 1, Additional = 2;
        private const string HairlineName = "Hairline";

        private Transform _box = null!;
        private GameObject _title = null!, _line = null!, _buttons = null!;
        private GameObject? _headline, _selector;

        private Sprite? _round, _tick;
        private TMP_FontAsset? _headingFont;
        private Color _ink = new(0.067f, 0.082f, 0.098f, 1f);
        private Color _muted = new(0.349f, 0.412f, 0.459f, 1f);
        private Color _rule = new(0.741f, 0.78f, 0.812f, 1f);
        private Color _good = new(0.369f, 0.651f, 0.376f, 1f);
        private Color _warn = new(0.949f, 0.553f, 0.153f, 1f);
        private Color _bad = new(0.929f, 0.251f, 0.341f, 1f);
        private Color _accent = new(0.722f, 0.451f, 0.200f, 1f);
        private bool _medium;

        private GameObject _bodyT = null!, _subT = null!, _noteT = null!, _headerT = null!;
        private GameObject _chipsT = null!, _chipT = null!, _groupT = null!, _rowT = null!, _pairT = null!;
        private GameObject _meterT = null!, _checkT = null!, _guideT = null!;

        private Transform? _head, _content, _foot, _group;
        private RectTransform? _contentRect, _viewport;
        private ScrollRect? _scroll;
        private bool _bodyStarted, _footMade;
        private string? _pageKey, _lastKey;
        private float _lastY;

        private Transform? _headerRow, _chips;
        private float _chipsWidth;
        private bool _chipsBelow;

        private readonly List<GameObject> _live = new(48);
        private readonly List<GameObject> _liveFrom = new(48);
        private RDPartKind[] _kinds = new RDPartKind[64];
        private bool[] _toFoot = new bool[64];

        public bool HasSelector => _selector != null;

        public void SetAccent(int rgb)
        {
            _accent = new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        public static RDInfoBox? From(Transform whiteBox, Transform templates, ScrollRect? style)
        {
            var box = new RDInfoBox { _box = whiteBox };
            GameObject? title = Take(whiteBox, "EmployeePersonalData/EmployeeName", templates, "Title");
            GameObject? line = Take(whiteBox, "EmployeePersonalData/EmployeeInfoRow1/Age", templates, "Line");
            GameObject? headline = Take(whiteBox, "CurrentBusinessHeadline", templates, "Headline");
            GameObject? selector = Take(whiteBox, "AssignedAddress", templates, "Selector");
            GameObject? buttons = Take(whiteBox, "Buttons", templates, "Buttons");
            if (title == null || line == null || buttons == null) return null;

            box._title = title;
            box._line = line;
            box._headline = headline;
            box._selector = selector;
            box._buttons = buttons;

            box.ReadLook(whiteBox);
            RDGameUiClone.KeepOnly(whiteBox, "Background");
            Wrap(box._title.GetComponent<TMP_Text>());
            Wrap(box._line.GetComponent<TMP_Text>());
            box.PrepareSelector();
            PrepareButtons(box._buttons);
            box.MakeLook(templates);
            box.BuildFrame(whiteBox, style);
            return box;
        }

        private static GameObject? Take(Transform whiteBox, string path, Transform templates, string name)
        {
            Transform? part = whiteBox.Find(path);
            if (part == null) return null;
            part.SetParent(templates, false);
            part.name = name;
            part.gameObject.SetActive(true);
            if (!part.CompareTag("Untagged")) part.gameObject.tag = "Untagged";
            return part.gameObject;
        }

        private static void Wrap(TMP_Text? text)
        {
            if (text == null) return;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
        }

        private void ReadLook(Transform whiteBox)
        {
            var line = _line.GetComponent<TMP_Text>();
            if (line != null)
            {
                _ink = line.color;
                var weights = line.font != null ? line.font.fontWeightTable : null;
                _medium = weights != null && weights.Length > 5 && weights[5].regularTypeface != null;
            }
            if (_headline != null)
            {
                var heading = _headline.GetComponentInChildren<TMP_Text>(true);
                if (heading != null)
                {
                    _muted = heading.color;
                    _headingFont = heading.font;
                }
                Transform? splitter = _headline.transform.Find("SplitterGray");
                var rule = splitter != null ? splitter.GetComponent<Image>() : null;
                if (rule != null) _rule = rule.color;
            }
            Transform? bar = whiteBox.Find("SatisfactionPanel/SatisfactionProgressBar/BarIndicator");
            Transform? back = bar != null ? bar.Find("Background") : null;
            Transform? fill = bar != null ? bar.Find("Fill Area/Fill") : null;
            var backImg = back != null ? back.GetComponent<Image>() : null;
            var fillImg = fill != null ? fill.GetComponent<Image>() : null;
            _round = backImg != null ? backImg.sprite : null;
            if (fillImg != null) _good = fillImg.color;

            Transform? sw = whiteBox.Find("Demands/DemandTemplate");
            if (sw != null)
            {
                var toggle = sw.GetComponentInChildren<Toggle>(true);
                var mark = toggle != null ? toggle.graphic as Image : null;
                _tick = mark != null ? mark.sprite : null;
            }

            try
            {
                var refs = InstanceBehavior<GlobalReferences>.Instance;
                if (refs != null && refs.colors != null)
                {
                    _bad = refs.colors.red;
                    _warn = refs.colors.orange;
                    _good = refs.colors.green;
                }
            }
            catch { /* keep defaults */ }
        }

        private void PrepareSelector()
        {
            if (_selector == null) return;
            Transform? header = _selector.transform.Find("Header");
            Transform? middle = header != null ? header.Find("MiddleBox") : null;
            var field = middle != null ? middle.GetComponentInChildren<TMP_InputField>(true) : null;
            if (header == null || header.Find("LeftButton") == null || header.Find("RightButton") == null || field == null || field.textComponent == null)
            {
                UnityEngine.Object.DestroyImmediate(_selector);
                _selector = null;
                return;
            }
            TMP_Text text = field.textComponent;
            text.gameObject.name = "Choice";
            if (field.placeholder != null) field.placeholder.gameObject.SetActive(false);
            UnityEngine.Object.DestroyImmediate(field);
            text.raycastTarget = false;
            Transform? options = _selector.transform.Find("OptionsPanel");
            if (options != null) UnityEngine.Object.DestroyImmediate(options.gameObject);
            Transform? arrow = middle!.Find("Arrow");
            if (arrow != null) UnityEngine.Object.DestroyImmediate(arrow.gameObject);
            foreach (MonoBehaviour s in middle.GetComponents<MonoBehaviour>())
                if (s != null && s.GetType().Name == "HoverEffect") UnityEngine.Object.DestroyImmediate(s);
            var open = middle.GetComponent<Button>();
            if (open != null) UnityEngine.Object.DestroyImmediate(open);
            header.Find("LeftButton").gameObject.SetActive(true);
            header.Find("RightButton").gameObject.SetActive(true);
            RDGameUiClone.Visible(_selector.GetComponent<CanvasGroup>());
        }

        private static void PrepareButtons(GameObject buttons)
        {
            var line = buttons.GetComponent<HorizontalLayoutGroup>();
            if (line != null) UnityEngine.Object.DestroyImmediate(line);
            if (buttons.GetComponent<LayoutGroup>() == null)
                buttons.AddComponent<RDButtonFlow>();
            var size = buttons.GetComponent<LayoutElement>();
            if (size != null) size.minHeight = size.preferredHeight = -1f;
        }

        private void BuildFrame(Transform whiteBox, ScrollRect? style)
        {
            var layout = whiteBox.GetComponent<VerticalLayoutGroup>();
            if (layout == null)
            {
                _content = whiteBox;
                _contentRect = whiteBox as RectTransform;
                return;
            }
            var fitter = whiteBox.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.enabled = false;

            layout.padding = new RectOffset(RDLeftPaneRules.PadLeft, RDLeftPaneRules.PadRight, RDLeftPaneRules.PadTop, RDLeftPaneRules.PadBottom);
            layout.spacing = 0f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            _head = Column(whiteBox, "Head", new RectOffset(0, RDLeftPaneRules.Gutter, 0, 10), 2f).transform;
            MakeBody(whiteBox, style);
            GameObject foot = Column(whiteBox, "Foot", new RectOffset(0, RDLeftPaneRules.Gutter, 14, 0), 4f);
            _foot = foot.transform;
            Hairline(_foot);
            _head.gameObject.SetActive(false);
            _foot.gameObject.SetActive(false);
        }

        private void MakeBody(Transform whiteBox, ScrollRect? style)
        {
            var body = new GameObject("Body", typeof(RectTransform), typeof(LayoutElement), typeof(ScrollRect));
            body.transform.SetParent(whiteBox, false);
            var size = body.GetComponent<LayoutElement>();
            size.minHeight = 0f;
            size.preferredHeight = 0f;
            size.flexibleHeight = 1f;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
            viewport.transform.SetParent(body.transform, false);
            _viewport = (RectTransform)viewport.transform;
            _viewport.anchorMin = Vector2.zero;
            _viewport.anchorMax = Vector2.one;
            _viewport.pivot = new Vector2(0f, 1f);
            _viewport.offsetMin = _viewport.offsetMax = Vector2.zero;
            var catcher = viewport.GetComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f);
            catcher.raycastTarget = true;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(_viewport, false);
            _content = content.transform;
            _contentRect = (RectTransform)_content;
            _contentRect.anchorMin = new Vector2(0f, 1f);
            _contentRect.anchorMax = new Vector2(1f, 1f);
            _contentRect.pivot = new Vector2(0.5f, 1f);
            _contentRect.anchoredPosition = Vector2.zero;
            _contentRect.sizeDelta = Vector2.zero;
            var stack = content.GetComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset(0, RDLeftPaneRules.Gutter, 4, 28);
            stack.spacing = RDLeftPaneRules.BodySpacing;
            stack.childAlignment = TextAnchor.UpperLeft;
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;
            var fit = content.GetComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scroll = body.GetComponent<ScrollRect>();
            _scroll.viewport = _viewport;
            _scroll.content = _contentRect;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = style != null ? style.movementType : ScrollRect.MovementType.Clamped;
            _scroll.elasticity = style != null ? style.elasticity : 0.1f;
            _scroll.inertia = style != null && style.inertia;
            _scroll.decelerationRate = style != null ? style.decelerationRate : 0.135f;
            _scroll.scrollSensitivity = style != null && style.scrollSensitivity > 0f ? style.scrollSensitivity : 40f;
            CopyBar(body.transform, style != null ? style.verticalScrollbar : null);
        }

        private void CopyBar(Transform body, Scrollbar? source)
        {
            if (source == null || _scroll == null) return;
            try
            {
                GameObject copy = UnityEngine.Object.Instantiate(source.gameObject, body, false);
                copy.name = "ScrollBar";
                foreach (MonoBehaviour s in copy.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    string? ns = s != null ? s.GetType().Namespace : null;
                    if (s != null && (ns == null || !ns.StartsWith("UnityEngine", StringComparison.Ordinal)))
                        UnityEngine.Object.DestroyImmediate(s);
                }
                var element = copy.GetComponent<LayoutElement>() ?? copy.AddComponent<LayoutElement>();
                element.ignoreLayout = true;
                var rect = (RectTransform)copy.transform;
                rect.anchorMin = new Vector2(1f, 0f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(1f, 0.5f);
                rect.anchoredPosition = new Vector2(-(RDLeftPaneRules.Gutter - RDLeftPaneRules.BarWidth) * 0.5f, 0f);
                rect.sizeDelta = new Vector2(RDLeftPaneRules.BarWidth, -8f);
                Scrollbar? bar = copy.GetComponent<Scrollbar>();
                if (bar == null) { UnityEngine.Object.DestroyImmediate(copy); return; }
                bar.onValueChanged = new Scrollbar.ScrollEvent();
                var track = copy.GetComponent<Image>();
                if (track != null) track.color = Color.Lerp(_rule, Color.white, 0.4f);
                var handle = bar.handleRect != null ? bar.handleRect.GetComponent<Image>() : null;
                if (handle != null) handle.color = _muted;
                _scroll.verticalScrollbar = bar;
                _scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                copy.SetActive(true);
            }
            catch { /* scroll still works without bar */ }
        }

        private void Hairline(Transform under)
        {
            Image line = Picture(under, HairlineName, null, _rule);
            var rect = (RectTransform)line.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-RDLeftPaneRules.Gutter, RDLeftPaneRules.RuleHeight);
        }

        private void MakeLook(Transform templates)
        {
            _bodyT = MakeWords(templates, "Line", RDLeftPaneRules.BodySize, _ink, FontStyles.Normal);
            _subT = MakeWords(templates, "Subtitle", RDLeftPaneRules.SubtitleSize, _muted, FontStyles.Normal);
            _noteT = MakeWords(templates, "Note", RDLeftPaneRules.NoteSize, _muted, FontStyles.Normal);
            _guideT = MakeWords(templates, "Guide", RDLeftPaneRules.NoteSize, _muted, FontStyles.Normal);

            _headerT = Holder(templates, "Header", 16f, new RectOffset(0, 0, (int)(RDLeftPaneRules.AccentHeight + 14f), 0), TextAnchor.UpperLeft);
            GameObject title = UnityEngine.Object.Instantiate(_title, _headerT.transform, false);
            title.name = "Title";
            StripLoc(title);
            var titleText = title.GetComponent<TMP_Text>();
            titleText.margin = Vector4.zero;
            titleText.raycastTarget = false;
            titleText.alignment = TextAlignmentOptions.TopLeft;
            var titleSize = title.GetComponent<LayoutElement>() ?? title.AddComponent<LayoutElement>();
            titleSize.minHeight = titleSize.preferredHeight = -1f;
            titleSize.minWidth = 0f;
            titleSize.flexibleWidth = 1f;
            Image accent = Picture(_headerT.transform, "Accent", _round, _accent);
            Pin((RectTransform)accent.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(RDLeftPaneRules.AccentWidth, RDLeftPaneRules.AccentHeight));
            Round(accent, RDLeftPaneRules.AccentHeight);

            _chipsT = Holder(templates, "Chips", 10f, new RectOffset(0, 0, 10, 0), TextAnchor.UpperRight);
            var chipsSize = _chipsT.AddComponent<LayoutElement>();
            chipsSize.flexibleWidth = 0f;
            _chipT = Holder(templates, "Chip", 0f, new RectOffset(18, 18, 6, 6), TextAnchor.MiddleCenter);
            Image ground = _chipT.AddComponent<Image>();
            ground.sprite = _round;
            ground.type = _round != null ? Image.Type.Sliced : Image.Type.Simple;
            ground.raycastTarget = false;
            Round(ground, RDLeftPaneRules.ChipSize * 1.25f + 12f);
            GameObject chipWords = MakeWords(_chipT.transform, "Text", RDLeftPaneRules.ChipSize, _accent, FontStyles.Bold | FontStyles.UpperCase);
            var chipText = chipWords.GetComponent<TMP_Text>();
            chipText.characterSpacing = RDLeftPaneRules.ChipTracking;
            chipText.textWrappingMode = TextWrappingModes.NoWrap;
            chipText.alignment = TextAlignmentOptions.Center;

            _groupT = Column(templates, "Group", new RectOffset((int)RDLeftPaneRules.GroupPadX, (int)RDLeftPaneRules.GroupPadX, (int)RDLeftPaneRules.GroupPadTop, (int)RDLeftPaneRules.GroupPadBottom),
                RDLeftPaneRules.GroupSpacing);
            Image card = _groupT.AddComponent<Image>();
            card.sprite = _round;
            card.type = _round != null ? Image.Type.Sliced : Image.Type.Simple;
            card.color = Color.Lerp(_rule, Color.white, 0.8f);
            card.raycastTarget = false;
            Round(card, 48f);
            GameObject heading = MakeWords(_groupT.transform, "Heading", RDLeftPaneRules.HeadingSize, _muted, FontStyles.SmallCaps | FontStyles.Bold);
            var headingText = heading.GetComponent<TMP_Text>();
            headingText.characterSpacing = RDLeftPaneRules.HeadingTracking;
            headingText.lineSpacing = 0f;
            if (_headingFont != null) headingText.font = _headingFont;
            Bar(_groupT.transform, "Rule", null, _rule, RDLeftPaneRules.RuleHeight);

            _rowT = Holder(templates, "Row", RDLeftPaneRules.RowGap, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
            MakeWords(_rowT.transform, "Label", RDLeftPaneRules.LabelSize, _muted, FontStyles.Normal);
            GameObject value = MakeWords(_rowT.transform, "Value", RDLeftPaneRules.BodySize, _ink, _medium ? FontStyles.Normal : FontStyles.Bold);
            var valueText = value.GetComponent<TMP_Text>();
            valueText.alignment = TextAlignmentOptions.TopRight;
            if (_medium) valueText.fontWeight = FontWeight.Medium;
            var labelSize = _rowT.transform.GetChild(0).gameObject.AddComponent<LayoutElement>();
            labelSize.flexibleWidth = 0f;
            var valueSize = value.AddComponent<LayoutElement>();
            valueSize.minWidth = 0f;
            valueSize.flexibleWidth = 1f;

            _pairT = Holder(templates, "RowPair", RDLeftPaneRules.PairGap, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
            for (int i = 0; i < 2; i++)
            {
                GameObject half = UnityEngine.Object.Instantiate(_rowT, _pairT.transform, false);
                half.name = "Half";
                var share = half.AddComponent<LayoutElement>();
                share.minWidth = share.preferredWidth = 0f;
                share.flexibleWidth = 1f;
            }

            _meterT = Column(templates, "Meter", new RectOffset(0, 0, 0, 0), 8f);
            UnityEngine.Object.Instantiate(_rowT, _meterT.transform, false).name = "Row";
            Image track = Bar(_meterT.transform, "Track", _round, Color.Lerp(_rule, Color.white, 0.35f), RDLeftPaneRules.MeterHeight);
            Round(track, RDLeftPaneRules.MeterHeight);
            Image fill = Picture(track.transform, "Fill", _round, _good);
            Round(fill, RDLeftPaneRules.MeterHeight);
            var fillRect = (RectTransform)fill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;

            _checkT = Holder(templates, "Check", 14f, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
            Image tick = Picture(_checkT.transform, "Mark", _tick ?? _round, _good);
            tick.preserveAspect = true;
            tick.type = Image.Type.Simple;
            var tickSize = tick.GetComponent<LayoutElement>();
            tickSize.ignoreLayout = false;
            tickSize.minWidth = tickSize.preferredWidth = RDLeftPaneRules.MarkSize;
            tickSize.minHeight = tickSize.preferredHeight = RDLeftPaneRules.BodySize * 1.3f;
            tickSize.flexibleWidth = 0f;
            GameObject words = MakeWords(_checkT.transform, "Text", RDLeftPaneRules.BodySize, _ink, FontStyles.Normal);
            var wordsSize = words.AddComponent<LayoutElement>();
            wordsSize.minWidth = 0f;
            wordsSize.flexibleWidth = 1f;
        }

        private Color Ink(RDCellTone tone) => tone switch
        {
            RDCellTone.Green => Color.Lerp(_good, _ink, 0.3f),
            RDCellTone.Yellow => Color.Lerp(_warn, _ink, 0.25f),
            RDCellTone.Red => _bad,
            _ => _ink
        };

        private Color Paint(RDCellTone tone) => tone switch
        {
            RDCellTone.Green => _good,
            RDCellTone.Yellow => _warn,
            RDCellTone.Red => _bad,
            _ => _accent
        };

        public void Clear()
        {
            _lastKey = _pageKey;
            _pageKey = null;
            _lastY = _scroll != null && _contentRect != null ? _contentRect.anchoredPosition.y : 0f;

            _headerRow = null;
            _chips = null;
            _chipsWidth = 0f;
            _chipsBelow = false;
            _group = null;
            _bodyStarted = false;
            _footMade = false;
            _live.Clear();
            _liveFrom.Clear();

            Sweep(_head);
            Sweep(_content);
            Sweep(_foot);
        }

        private static void Sweep(Transform? under)
        {
            if (under == null) return;
            for (int i = under.childCount - 1; i >= 0; i--)
            {
                Transform child = under.GetChild(i);
                if (child.name != "Background" && child.name != HairlineName)
                {
                    child.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
        }

        private Transform Body()
        {
            _bodyStarted = true;
            return _group ?? _content!;
        }

        private Transform Head() => _head != null && !_bodyStarted ? _head : Body();

        private float Room()
        {
            float gutter = _head != null ? RDLeftPaneRules.Gutter : 0f;
            float width = _contentRect != null ? _contentRect.rect.width : 0f;
            float room = width > 200f ? width - gutter : RDLeftPaneRules.DefaultRoom;
            return _group != null ? room - 2f * RDLeftPaneRules.GroupPadX : room;
        }

        private GameObject Add(GameObject template, Transform? parent = null)
        {
            Transform target = parent ?? Body();
            GameObject made = UnityEngine.Object.Instantiate(template, target, false);
            made.name = template.name;
            made.SetActive(true);
            if (target == _head || target == _content || target == _foot || target == _group)
            {
                _live.Add(made);
                _liveFrom.Add(template);
            }
            return made;
        }

        public TMP_Text Title(string words)
        {
            EndSection();
            GameObject header = Add(_headerT, Head());
            header.transform.Find("Accent").GetComponent<Image>().color = _accent;
            var title = header.transform.Find("Title").GetComponent<TMP_Text>();
            title.text = words ?? string.Empty;
            if (_pageKey == null) _pageKey = title.text;
            _headerRow = header.transform;
            _chips = null;
            _chipsWidth = 0f;
            _chipsBelow = false;
            return title;
        }

        public TMP_Text Subtitle(string words)
        {
            GameObject made = Add(_subT, Head());
            var text = made.GetComponent<TMP_Text>();
            text.text = words ?? string.Empty;
            return text;
        }

        public TMP_Text Chip(string words, RDCellTone tone = RDCellTone.Plain)
        {
            words ??= string.Empty;
            if (_chips == null)
            {
                if (_headerRow != null)
                {
                    _chips = Add(_chipsT, _headerRow).transform;
                }
                else
                {
                    _chips = Add(_chipsT, Body()).transform;
                    var hl = _chips.GetComponent<HorizontalLayoutGroup>();
                    hl.childAlignment = TextAnchor.UpperLeft;
                    hl.padding = new RectOffset(0, 0, 0, 0);
                    _chipsBelow = true;
                }
            }
            GameObject chip = Add(_chipT, _chips);
            Color paint = Paint(tone);
            chip.GetComponent<Image>().color = new Color(paint.r, paint.g, paint.b, 0.16f);
            var text = chip.transform.Find("Text").GetComponent<TMP_Text>();
            text.color = tone == RDCellTone.Plain ? _accent : Ink(tone);
            text.text = words;

            if (!_chipsBelow)
            {
                _chipsWidth += text.preferredWidth + 36f + (_chipsWidth > 0f ? 10f : 0f);
                var sz = _chips.GetComponent<LayoutElement>();
                sz.minWidth = sz.preferredWidth = _chipsWidth;
                if (RDLeftPaneRules.ChipsBelow(_chipsWidth, Room()) && _headerRow != null && _headerRow.parent != null)
                {
                    _chipsBelow = true;
                    _chips.SetParent(_headerRow.parent, false);
                    _chips.SetSiblingIndex(_headerRow.GetSiblingIndex() + 1);
                    sz.minWidth = sz.preferredWidth = -1f;
                    var hl = _chips.GetComponent<HorizontalLayoutGroup>();
                    hl.childAlignment = TextAnchor.UpperLeft;
                    hl.padding = new RectOffset(0, 0, 4, 0);
                }
            }
            return text;
        }

        public Transform SectionWords(string heading)
        {
            EndSection();
            _bodyStarted = true;
            GameObject card = Add(_groupT, _content);
            _group = card.transform;
            RDGameUiClone.Words(card.transform.Find("Heading"), heading);
            return card.transform;
        }

        public void EndSection()
        {
            _group = null;
            _headerRow = null;
        }

        public TMP_Text RowWords(string label, string value, RDCellTone tone = RDCellTone.Plain)
        {
            GameObject row = Add(_rowT);
            return FillRow(row.transform, RDLeftPaneRules.CleanLabel(label), value ?? string.Empty, tone, Room(), out _, out _);
        }

        public void RowPairWords(string label, string value, string label2, string value2)
        {
            label = RDLeftPaneRules.CleanLabel(label);
            label2 = RDLeftPaneRules.CleanLabel(label2);
            float half = RDLeftPaneRules.Half(Room());
            GameObject pair = Add(_pairT);
            FillRow(pair.transform.GetChild(0), label, value ?? string.Empty, RDCellTone.Plain, half, out float lA, out float vA);
            FillRow(pair.transform.GetChild(1), label2, value2 ?? string.Empty, RDCellTone.Plain, half, out float lB, out float vB);
            if (!RDLeftPaneRules.OneLine(lA, vA, half, RDLeftPaneRules.RowGap) ||
                !RDLeftPaneRules.OneLine(lB, vB, half, RDLeftPaneRules.RowGap))
            {
                pair.SetActive(false);
                UnityEngine.Object.Destroy(pair);
                if (_live.Count > 0 && _live[_live.Count - 1] == pair)
                {
                    _live.RemoveAt(_live.Count - 1);
                    _liveFrom.RemoveAt(_liveFrom.Count - 1);
                }
                RowWords(label, value ?? string.Empty);
                RowWords(label2, value2 ?? string.Empty);
            }
        }

        private TMP_Text FillRow(Transform row, string label, string value, RDCellTone tone, float room, out float labelW, out float valueW)
        {
            var name = row.GetChild(0).GetComponent<TMP_Text>();
            var figure = row.GetChild(1).GetComponent<TMP_Text>();
            bool named = label.Length > 0;
            name.gameObject.SetActive(named);
            name.text = label;
            figure.text = value;
            figure.color = Ink(tone);
            labelW = named ? name.preferredWidth + RDLeftPaneRules.Slack : 0f;
            valueW = value.Length > 0 ? figure.preferredWidth + RDLeftPaneRules.Slack : 0f;
            var sz = name.GetComponent<LayoutElement>();
            sz.minWidth = sz.preferredWidth = RDLeftPaneRules.LabelWidth(labelW, valueW, room, RDLeftPaneRules.RowGap);
            return figure;
        }

        public TMP_Text MeterWords(string label, float share, string figure, RDCellTone tone = RDCellTone.Plain)
        {
            GameObject meter = Add(_meterT);
            TMP_Text val = FillRow(meter.transform.GetChild(0), RDLeftPaneRules.CleanLabel(label), figure ?? string.Empty, tone, Room(), out _, out _);
            var fill = (RectTransform)meter.transform.Find("Track/Fill");
            float f = RDLeftPaneRules.ClampShare(share);
            fill.anchorMax = new Vector2(f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var paint = fill.GetComponent<Image>();
            paint.color = Paint(tone == RDCellTone.Plain ? RDCellTone.Green : tone);
            paint.enabled = f > 0f;
            return val;
        }

        public TMP_Text Check(string words, bool met)
        {
            GameObject check = Add(_checkT);
            var text = check.transform.Find("Text").GetComponent<TMP_Text>();
            text.text = words ?? string.Empty;
            var mark = check.transform.Find("Mark").GetComponent<Image>();
            if (met && _tick != null)
            {
                mark.color = Ink(RDCellTone.Green);
                return text;
            }
            mark.sprite = _round;
            mark.color = met ? Ink(RDCellTone.Green) : _bad;
            mark.rectTransform.localScale = new Vector3(0.5f, 0.5f, 1f);
            if (!met) text.color = _bad;
            return text;
        }

        public TMP_Text Line(string words, RDCellTone tone = RDCellTone.Plain)
        {
            _headerRow = null;
            GameObject made = Add(_bodyT);
            var text = made.GetComponent<TMP_Text>();
            text.text = words ?? string.Empty;
            if (tone != RDCellTone.Plain) text.color = Ink(tone);
            return text;
        }

        public TMP_Text Note(string words)
        {
            _headerRow = null;
            GameObject made = Add(_noteT);
            var text = made.GetComponent<TMP_Text>();
            text.text = words ?? string.Empty;
            return text;
        }

        public TMP_Text FooterNote(string words)
        {
            EndSection();
            if (_footMade || _foot == null) return Note(words);
            _footMade = true;
            GameObject made = Add(_guideT, _foot);
            var text = made.GetComponent<TMP_Text>();
            text.text = words ?? string.Empty;
            return text;
        }

        public bool Selector(int count, int index, Func<int, string> text, Action<int> changed)
        {
            if (_selector == null || count < 1) return false;
            GameObject row = Add(_selector);
            Transform? header = row.transform.Find("Header");
            if (header == null) return false;
            var left = header.Find("LeftButton")?.GetComponent<Button>();
            var right = header.Find("RightButton")?.GetComponent<Button>();
            Transform? choice = FindDeep(header, "Choice");
            int at = Mathf.Clamp(index, 0, count - 1);
            void Show()
            {
                RDGameUiClone.Words(choice, text(at));
                if (left != null) left.interactable = at > 0;
                if (right != null) right.interactable = at < count - 1;
            }
            void Step(int by)
            {
                int to = Mathf.Clamp(at + by, 0, count - 1);
                if (to != at)
                {
                    at = to;
                    Show();
                    changed(at);
                }
            }
            HookAll(header.Find("LeftButton"), () => Step(-1));
            HookAll(header.Find("RightButton"), () => Step(1));
            Show();
            return true;
        }

        private static void HookAll(Transform? arrow, Action click)
        {
            if (arrow == null) return;
            foreach (Button b in arrow.GetComponentsInChildren<Button>(true))
                RDGameUiClone.Rewire(b, click);
        }

        private static Transform? FindDeep(Transform under, string name)
        {
            foreach (Transform c in under.GetComponentsInChildren<Transform>(true))
                if (c.name == name) return c;
            return null;
        }

        public Transform ButtonRow(Transform? parent = null)
        {
            if (parent == null) EndSection();
            GameObject row = Add(_buttons, parent);
            var flow = row.GetComponent<RDButtonFlow>();
            if (flow != null)
            {
                flow.Begin();
                return row.transform;
            }
            for (int i = 0; i < row.transform.childCount; i++)
                row.transform.GetChild(i).gameObject.SetActive(false);
            return row.transform;
        }

        public static Button? ButtonWords(Transform? row, int kind, string label, Action click, bool interactable = true)
        {
            if (row == null || row.childCount == 0) return null;
            var flow = row.GetComponent<RDButtonFlow>();
            Transform? child = flow != null ? flow.Take(kind, label) : row.GetChild(Mathf.Clamp(kind, 0, row.childCount - 1));
            if (child == null) return null;
            child.gameObject.SetActive(true);
            var text = child.GetComponentInChildren<TMP_Text>(true);
            if (text != null) RDGameUiClone.Words(text, label);
            Button? button = RDGameUiClone.Rewire(child, click);
            if (button != null) button.interactable = interactable;
            return button;
        }

        public void ScrollToTop()
        {
            if (_scroll != null && _contentRect != null)
            {
                _contentRect.anchoredPosition = new Vector2(_contentRect.anchoredPosition.x, 0f);
                _scroll.StopMovement();
            }
            _lastKey = null;
        }

        public void Done()
        {
            MoveFoot();
            if (_head != null) _head.gameObject.SetActive(_head.childCount > 0);
            if (_foot != null) _foot.gameObject.SetActive(_foot.childCount > 1);
            if (_scroll != null && _contentRect != null)
            {
                float y = RDLeftPaneRules.KeepOffset(RDLeftPaneRules.SamePage(_lastKey, _pageKey), _lastY);
                _contentRect.anchoredPosition = new Vector2(_contentRect.anchoredPosition.x, y);
                _scroll.StopMovement();
            }
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)_box);
        }

        private void MoveFoot()
        {
            if (_foot == null) return;
            int n = _live.Count;
            if (_kinds.Length < n)
            {
                _kinds = new RDPartKind[n * 2];
                _toFoot = new bool[n * 2];
            }
            for (int i = 0; i < n; i++)
                _kinds[i] = KindOf(_liveFrom[i]);
            if (RDLeftPaneRules.FootRows(_kinds, n, _toFoot) == 0) return;

            int at = 1;
            for (int i = 0; i < n; i++)
            {
                if (_toFoot[i] && _live[i] != null)
                {
                    _live[i].transform.SetParent(_foot, false);
                    _live[i].transform.SetSiblingIndex(at++);
                }
            }
        }

        private RDPartKind KindOf(GameObject template)
        {
            if (template == _buttons) return RDPartKind.Buttons;
            if (template == _bodyT || template == _noteT || template == _subT || template == _headerT || template == _guideT)
                return RDPartKind.Light;
            return RDPartKind.Heavy;
        }

        private GameObject MakeWords(Transform parent, string name, float size, Color colour, FontStyles style)
        {
            GameObject made = UnityEngine.Object.Instantiate(_line, parent, false);
            made.name = name;
            StripLoc(made);
            var text = made.GetComponent<TMP_Text>();
            text.fontSize = size;
            text.color = colour;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.margin = Vector4.zero;
            text.lineSpacing = RDLeftPaneRules.LineSpacing;
            text.paragraphSpacing = 0f;
            text.richText = true;
            return made;
        }

        private static void StripLoc(GameObject made)
        {
            var loc = made.GetComponent<TextLocalizationComponent>();
            if (loc != null) UnityEngine.Object.DestroyImmediate(loc);
        }

        private static GameObject Column(Transform parent, string name, RectOffset padding, float spacing)
        {
            var made = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup));
            made.transform.SetParent(parent, false);
            var g = made.GetComponent<VerticalLayoutGroup>();
            g.padding = padding;
            g.spacing = spacing;
            g.childAlignment = TextAnchor.UpperLeft;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = true;
            g.childForceExpandHeight = false;
            return made;
        }

        private static GameObject Holder(Transform parent, string name, float spacing, RectOffset padding, TextAnchor align)
        {
            var made = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            made.transform.SetParent(parent, false);
            var g = made.GetComponent<HorizontalLayoutGroup>();
            g.spacing = spacing;
            g.padding = padding;
            g.childAlignment = align;
            g.childControlWidth = true;
            g.childControlHeight = true;
            g.childForceExpandWidth = false;
            g.childForceExpandHeight = false;
            return made;
        }

        private static Image Picture(Transform parent, string name, Sprite? sprite, Color colour)
        {
            var made = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            made.transform.SetParent(parent, false);
            made.GetComponent<LayoutElement>().ignoreLayout = true;
            var image = made.GetComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        private static void Pin(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
        }

        private static void Round(Image image, float height)
        {
            if (image.sprite == null || image.sprite.border.x <= 0f) return;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Mathf.Max(0.01f, image.sprite.border.x * 2f / height);
        }

        private static Image Bar(Transform parent, string name, Sprite? sprite, Color colour, float height)
        {
            Image made = Picture(parent, name, sprite, colour);
            var sz = made.GetComponent<LayoutElement>();
            sz.ignoreLayout = false;
            sz.minHeight = sz.preferredHeight = height;
            sz.flexibleWidth = 1f;
            return made;
        }
    }
}
