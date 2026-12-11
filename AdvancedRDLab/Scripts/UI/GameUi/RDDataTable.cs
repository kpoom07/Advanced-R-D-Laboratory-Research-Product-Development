#nullable enable
using System;
using System.Collections.Generic;
using AdvancedRDLab.Utilities;
using BaTable;
using EnhancedUI.EnhancedScroller;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AdvancedRDLab.UI.GameUi
{
    internal enum RDTableSort
    {
        None,
        Text,
        Number,
        Money
    }

    internal sealed class RDTableColumn
    {
        public string TitleKey = string.Empty;
        public float Width;
        public bool Flexible;
        public RDTableSort Sort;
        public bool Sums;
        public bool Right;
    }

    internal sealed class RDTableFilter
    {
        public string AllKey = string.Empty;
        public string[] KindKeys = Array.Empty<string>();
        public int Chosen = -1;
        public int Kinds => KindKeys.Length;
    }

    internal sealed class RDTableSpec
    {
        public const int MaxColumns = 9;
        public const int MaxFilters = 2;

        public readonly RDTableColumn[] Columns = new RDTableColumn[MaxColumns];
        public readonly RDTableFilter[] Filters = new RDTableFilter[MaxFilters];
        public int Count, FilterCount;
        public int FirstColumn = -1;
        public bool FirstAscending = true;
        public string? EmptyKey;

        public int SortColumn = -1;
        public bool Ascending = true;
        public bool Touched;

        public RDTableSpec Column(string titleKey, float width, RDTableSort sort = RDTableSort.None, bool flexible = false, bool sums = false, bool right = false)
        {
            if (Count < MaxColumns)
                Columns[Count++] = new RDTableColumn { TitleKey = titleKey, Width = width, Sort = sort, Flexible = flexible, Sums = sums, Right = right };
            return this;
        }

        public RDTableSpec Filter(string allKey, string[] kindKeys)
        {
            if (FilterCount < MaxFilters)
                Filters[FilterCount++] = new RDTableFilter { AllKey = allKey, KindKeys = kindKeys };
            return this;
        }

        public RDTableSpec Order(int column, bool ascending)
        {
            FirstColumn = column;
            FirstAscending = ascending;
            return this;
        }

        public RDTableSpec Empty(string key)
        {
            EmptyKey = key;
            return this;
        }

        public int Sortable
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Count; i++)
                    if (Columns[i].Sort != RDTableSort.None) n++;
                return n;
            }
        }

        public bool HasTotals
        {
            get
            {
                for (int i = 0; i < Count; i++)
                    if (Columns[i].Sums) return true;
                return false;
            }
        }

        public int OrderColumn => Touched ? SortColumn : FirstColumn;
        public bool OrderAscending => Touched ? Ascending : FirstAscending;

        public bool Click(int column)
        {
            if (column < 0 || column >= Count || Columns[column].Sort == RDTableSort.None) return false;
            bool same = OrderColumn == column;
            Ascending = same ? !OrderAscending : true;
            SortColumn = column;
            Touched = true;
            return true;
        }
    }

    internal sealed class RDTableRow
    {
        public string Id = string.Empty;
        private readonly string?[] _text = new string?[RDTableSpec.MaxColumns];
        private readonly double[] _key = new double[RDTableSpec.MaxColumns];
        private readonly byte[] _tones = new byte[RDTableSpec.MaxColumns];
        public int Kind = -1, Kind2 = -1;
        public bool Info, Pick, Pinned, NoTotal;

        public RDTableRow()
        {
            for (int i = 0; i < _key.Length; i++) _key[i] = double.NaN;
        }

        public string? TextAt(int col) => _text[col];
        public double KeyAt(int col) => _key[col];
        public byte ToneAt(int col) => _tones[col];

        public RDTableRow Reset(string id)
        {
            Id = id;
            for (int i = 0; i < RDTableSpec.MaxColumns; i++)
            {
                _text[i] = null;
                _key[i] = double.NaN;
                _tones[i] = (byte)RDCellTone.Plain;
            }
            Kind = Kind2 = -1;
            Info = Pick = Pinned = NoTotal = false;
            return this;
        }

        public void Set(int col, string words, RDCellTone tone = RDCellTone.Plain)
        {
            _text[col] = words;
            _key[col] = double.NaN;
            _tones[col] = (byte)tone;
        }

        public void Set(int col, string words, double key, RDCellTone tone = RDCellTone.Plain)
        {
            _text[col] = words;
            _key[col] = key;
            _tones[col] = (byte)tone;
        }
    }

    internal sealed class RDTableModel
    {
        private RDTableSpec? _spec;
        private List<RDTableRow>? _rows;
        private readonly int[][] _counts = new int[RDTableSpec.MaxFilters][];
        private readonly List<int> _order = new(64);
        private readonly double[] _totals = new double[RDTableSpec.MaxColumns];
        private int _pinnedShown;

        public RDTableSpec? Spec => _spec;
        public int Rows => _rows?.Count ?? 0;
        public int Count => _order.Count;
        public int Pinned => _pinnedShown;
        public int RowAt(int place) => _order[place];
        public double Total(int col) => _totals[col];

        public void Begin(RDTableSpec spec, List<RDTableRow> rows)
        {
            _spec = spec;
            _rows = rows;
        }

        public int KindCount(int filter, int kind)
        {
            int[]? c = filter >= 0 && filter < (_spec?.FilterCount ?? 0) ? _counts[filter] : null;
            return c != null && kind >= 0 && kind < c.Length ? c[kind] : 0;
        }

        public int KindsHeld(int filter)
        {
            int held = 0;
            int[]? c = filter >= 0 && filter < (_spec?.FilterCount ?? 0) ? _counts[filter] : null;
            if (c == null) return 0;
            for (int k = 0; k < c.Length; k++)
                if (c[k] > 0) held++;
            return held;
        }

        public void Apply()
        {
            _order.Clear();
            _pinnedShown = 0;
            if (_spec == null || _rows == null) return;

            for (int g = 0; g < _spec.FilterCount; g++)
            {
                RDTableFilter f = _spec.Filters[g];
                if (_counts[g] == null || _counts[g].Length < f.Kinds)
                    _counts[g] = new int[f.Kinds];
                Array.Clear(_counts[g], 0, _counts[g].Length);

                for (int r = 0; r < _rows.Count; r++)
                {
                    RDTableRow row = _rows[r];
                    if (row.Info || row.Pinned) continue;
                    int k = g == 0 ? row.Kind : row.Kind2;
                    if (k >= 0 && k < f.Kinds) _counts[g][k]++;
                }
                if (f.Chosen >= f.Kinds || (f.Chosen >= 0 && _counts[g][f.Chosen] == 0) || KindsHeld(g) < 2)
                    f.Chosen = -1;
            }

            bool ordered = _spec.Sortable > 0 || _spec.FilterCount > 0;
            for (int r = 0; r < _rows.Count; r++)
            {
                if (ordered && (_rows[r].Info || _rows[r].Pinned))
                    _order.Add(r);
            }
            _pinnedShown = _order.Count;

            for (int r = 0; r < _rows.Count; r++)
            {
                RDTableRow row = _rows[r];
                if (ordered && (row.Info || row.Pinned)) continue;
                bool pass = true;
                for (int g = 0; g < _spec.FilterCount && pass; g++)
                {
                    int chosen = _spec.Filters[g].Chosen;
                    int k = g == 0 ? row.Kind : row.Kind2;
                    pass = chosen < 0 || k == chosen;
                }
                if (pass) _order.Add(r);
            }

            int col = _spec.OrderColumn;
            if (col >= 0 && col < _spec.Count && _spec.Columns[col].Sort != RDTableSort.None && _order.Count - _pinnedShown > 1)
            {
                bool byText = _spec.Columns[col].Sort == RDTableSort.Text;
                int dir = _spec.OrderAscending ? 1 : -1;
                var slice = _order.GetRange(_pinnedShown, _order.Count - _pinnedShown);
                slice.Sort((x, y) => CompareRows(_rows[x], _rows[y], col, byText, dir));
                for (int i = 0; i < slice.Count; i++) _order[_pinnedShown + i] = slice[i];
            }

            for (int c = 0; c < _spec.Count; c++)
            {
                double sum = 0;
                if (_spec.Columns[c].Sums)
                {
                    for (int i = _pinnedShown; i < _order.Count; i++)
                    {
                        RDTableRow row = _rows[_order[i]];
                        double v = row.KeyAt(c);
                        if (!double.IsNaN(v) && !row.NoTotal) sum += v;
                    }
                }
                _totals[c] = sum;
            }
        }

        private static int CompareRows(RDTableRow rx, RDTableRow ry, int col, bool byText, int dir)
        {
            if (!byText)
            {
                double a = rx.KeyAt(col), b = ry.KeyAt(col);
                bool noA = double.IsNaN(a), noB = double.IsNaN(b);
                if (!noA && !noB) return a < b ? -dir : a > b ? dir : 0;
                if (noA != noB) return noA ? 1 : -1;
            }
            string? s = rx.TextAt(col), t = ry.TextAt(col);
            bool noS = string.IsNullOrEmpty(s), noT = string.IsNullOrEmpty(t);
            if (noS || noT) return noS == noT ? 0 : noS ? 1 : -1;
            int cmp = string.Compare(s, t, StringComparison.OrdinalIgnoreCase);
            return cmp < 0 ? -dir : cmp > 0 ? dir : 0;
        }

        public bool SortBy(int col)
        {
            if (_spec == null || !_spec.Click(col)) return false;
            Apply();
            return true;
        }

        public void Choose(int filter, int kind)
        {
            if (_spec == null || filter < 0 || filter >= _spec.FilterCount) return;
            RDTableFilter f = _spec.Filters[filter];
            f.Chosen = kind >= 0 && kind < f.Kinds ? kind : -1;
            Apply();
        }

        public int Keep(int selectedRow)
        {
            if (selectedRow < 0) return -1;
            for (int i = 0; i < _order.Count; i++)
                if (_order[i] == selectedRow) return selectedRow;
            return _order.Count > _pinnedShown ? _order[_pinnedShown] : -1;
        }
    }

    internal sealed class RDFilterDrop
    {
        private const float Width = 640f, Height = 80f, Gap = 20f;
        private static readonly Vector2 First = new(-127.5f, -134f);

        private readonly global::UI.Elements.Dropdown _dropdown;
        private readonly List<string> _given = new(16);
        private Action<int>? _picked;

        public GameObject Object => _dropdown.gameObject;

        private RDFilterDrop(global::UI.Elements.Dropdown dropdown)
        {
            _dropdown = dropdown;
            dropdown.onOptionSelected.AddListener(option => RDGameUiClone.Safe(() => _picked?.Invoke(option)));
        }

        public static bool Is(GameObject? candidate) =>
            candidate != null && candidate.GetComponent<global::UI.Elements.Dropdown>() != null;

        public static RDFilterDrop? Make(GameObject? template, Transform? parent, int place, string name)
        {
            if (template == null || parent == null) return null;
            GameObject copy = UnityEngine.Object.Instantiate(template, parent, false);
            copy.name = name;
            var dropdown = copy.GetComponent<global::UI.Elements.Dropdown>();
            if (dropdown == null) { UnityEngine.Object.Destroy(copy); return null; }
            var rect = (RectTransform)copy.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(Width, Height);
            rect.anchoredPosition = new Vector2(First.x - place * (Width + Gap), First.y);
            RDGameUiClone.Visible(copy.GetComponent<CanvasGroup>());
            copy.SetActive(true);
            return new RDFilterDrop(dropdown);
        }

        public void Set(List<string> options, int chosen, Action<int> picked)
        {
            _picked = picked;
            bool same = options.Count == _given.Count && _dropdown.SelectedOptionIndex == chosen;
            for (int i = 0; same && i < options.Count; i++)
                same = options[i] == _given[i];
            if (same) return;
            _given.Clear();
            _given.AddRange(options);
            _dropdown.SetOptions(_given, false, chosen);
        }

        public void Show(bool shown)
        {
            GameObject o = _dropdown.gameObject;
            if (o.activeSelf == shown) return;
            if (!shown && global::UI.Elements.Dropdown.currentDropdown == _dropdown)
                _dropdown.HideOptions();
            o.SetActive(shown);
        }
    }

    internal sealed class RDDataTable : BaTable<RDDataCellView, RDTableRow>
    {
        public Func<double, string> Money = amount => "$" + Math.Round(amount).ToString("N0");
        public Action? SelectionLost;

        private readonly List<RDTableRow> _shown = new(48);
        private readonly RDTableRow _total = new(), _empty = new();
        private readonly RDTableModel _model = new();
        private readonly RDFilterDrop?[] _drops = new RDFilterDrop?[RDTableSpec.MaxFilters];
        private readonly List<string>[] _options = { new(16), new(16) };
        private readonly List<int>[] _optionKinds = { new(16), new(16) };

        private RDAppShell _shell = null!;
        private List<RDTableRow>? _source;
        private bool _started, _jump, _filtersOff;
        private int _layout;

        public RDTableSpec? Spec => _model.Spec;
        public int Layout => _layout;
        public Color RowSelected { get; private set; }

        public static RDDataTable? On(RDAppShell shell)
        {
            if (shell == null || !RDAppShell.PrepareRow(shell.RowPrefab, RDTableSpec.MaxColumns))
                return null;
            var table = shell.List.gameObject.AddComponent<RDDataTable>();
            table._shell = shell;
            table.scroller = shell.Scroller;
            table.prefab = shell.RowPrefab.AddComponent<RDDataCellView>();
            table.allowRowSelection = true;
            table.RowSelected = shell.RowSelected;
            table.data = table._shown;
            shell.HeaderClicked = col => RDGameUiClone.Safe(() => table.OnHeaderClicked(col));
            return table;
        }

        public override void Start()
        {
            base.Start();
            _started = true;
            scroller.ReloadData();
        }

        public override float GetCellViewSize(EnhancedScroller scroller, int dataIndex) => 100f;

        protected override string GetDataId(RDTableRow model) => model?.Id ?? string.Empty;

        public void Show(RDTableSpec spec, List<RDTableRow> rows, string? selectedId)
        {
            bool same = ReferenceEquals(spec, Spec) && ReferenceEquals(rows, _source);
            if (!same) _layout++;
            _source = rows;
            _shell.SetColumns(spec);
            _model.Begin(spec, rows);
            _model.Apply();
            UpdateHeaderAndFilters();
            Fill();
            SelectRow(null!, selectedId!);
            int jump = _jump ? Place(selectedId) : -1;
            _jump = false;
            Reload(jump, same);
        }

        public void ClearSelection() => SelectRow(null!, null!);

        private void OnHeaderClicked(int col)
        {
            if (!_model.SortBy(col)) return;
            UpdateHeaderAndFilters();
            Reshow();
        }

        private void OnFilterPicked(int g, int option)
        {
            RDTableSpec? spec = _model.Spec;
            if (spec == null || g >= spec.FilterCount || option < 0 || option >= _optionKinds[g].Count) return;
            int kind = _optionKinds[g][option];
            if (kind == spec.Filters[g].Chosen) return;
            _model.Choose(g, kind);
            UpdateHeaderAndFilters();
            Reshow();
        }

        private void UpdateHeaderAndFilters()
        {
            RDTableSpec? spec = _model.Spec;
            if (spec == null) return;
            int col = spec.OrderColumn;
            _shell.ShowSort(col >= 0 && col < spec.Count && spec.Columns[col].Sort != RDTableSort.None ? col : -1, spec.OrderAscending);

            for (int g = 0; g < RDTableSpec.MaxFilters; g++)
            {
                bool wanted = !_filtersOff && _shell.FilterTemplate != null && g < spec.FilterCount && _model.KindsHeld(g) >= 2;
                if (!wanted && _drops[g] == null) continue;
                try
                {
                    if (!wanted) { _drops[g]!.Show(false); continue; }
                    if (_drops[g] == null)
                    {
                        _drops[g] = RDFilterDrop.Make(_shell.FilterTemplate, _shell.List.parent, g, "Filter" + g);
                        if (_drops[g] == null) { _filtersOff = true; continue; }
                    }
                    RDTableFilter filter = spec.Filters[g];
                    var opts = _options[g];
                    var kinds = _optionKinds[g];
                    opts.Clear();
                    kinds.Clear();
                    opts.Add(ModLoc.Get(filter.AllKey));
                    kinds.Add(-1);
                    int chosen = 0;
                    for (int k = 0; k < filter.Kinds; k++)
                    {
                        if (_model.KindCount(g, k) == 0) continue;
                        if (k == filter.Chosen) chosen = opts.Count;
                        opts.Add(ModLoc.Get(filter.KindKeys[k]));
                        kinds.Add(k);
                    }
                    int fg = g;
                    _drops[g]!.Set(opts, chosen, opt => OnFilterPicked(fg, opt));
                    _drops[g]!.Show(true);
                }
                catch (Exception ex)
                {
                    _filtersOff = true;
                    ModLogger.Error("GameUi: filter dropdown error", ex);
                }
            }
        }

        private void Fill()
        {
            RDTableSpec? spec = _model.Spec;
            _shown.Clear();
            if (spec == null || _source == null) return;

            for (int i = 0; i < _model.Count; i++)
                _shown.Add(_source[_model.RowAt(i)]);

            int rows = _model.Count - _model.Pinned;
            if (rows == 0)
            {
                if (!string.IsNullOrEmpty(spec.EmptyKey))
                {
                    _empty.Reset("table:empty");
                    _empty.Info = true;
                    _empty.Set(0, ModLoc.Get(spec.EmptyKey!));
                    _shown.Add(_empty);
                }
                return;
            }
            if (!spec.HasTotals) return;

            _total.Reset("table:total");
            int labelCol = 0;
            while (labelCol < spec.Count - 1 && spec.Columns[labelCol].Sums) labelCol++;
            _total.Set(labelCol, "<b>" + ModLoc.Get("ardl.uni_app.total_row") + "</b>");
            for (int c = 0; c < spec.Count; c++)
            {
                if (spec.Columns[c].Sums)
                    _total.Set(c, "<b>" + Money(_model.Total(c)) + "</b>");
            }
            _shown.Add(_total);
        }

        private int Place(string? id)
        {
            if (string.IsNullOrEmpty(id)) return -1;
            for (int i = 0; i < _shown.Count; i++)
                if (_shown[i].Id == id) return i;
            return -1;
        }

        private void Reload(int jumpTo, bool keepPlace)
        {
            if (!_started || scroller == null) return;
            float at = keepPlace ? scroller.ScrollPosition : 0f;
            scroller.ReloadData();
            if (jumpTo >= 0) scroller.JumpToDataIndex(jumpTo, 0.5f, 0.5f);
            else if (keepPlace) scroller.SetScrollPositionImmediately(at);
        }

        private void Reshow()
        {
            if (_source == null) return;
            string? was = GetSelectedRowDataId();
            int selected = -1;
            for (int r = 0; was != null && r < _source.Count; r++)
                if (_source[r].Id == was) { selected = r; break; }

            Fill();
            int keep = _model.Keep(selected);
            if (keep == selected)
            {
                Reload(Place(was), false);
                return;
            }
            SelectRow(null!, null!);
            Reload(-1, false);
            if (keep >= 0 && _source[keep].Pick)
            {
                _jump = true;
                onRowSelected.Invoke(_source[keep]);
                _jump = false;
            }
            else
            {
                SelectionLost?.Invoke();
            }
        }
    }

    internal sealed class RDDataCellView : BaTableCellView<RDTableRow>
    {
        private readonly TMP_Text?[] _cells = new TMP_Text?[RDTableSpec.MaxColumns];
        private readonly LayoutElement?[] _widths = new LayoutElement?[RDTableSpec.MaxColumns];
        private int _count;
        private RDDataTable? _table;
        private RDTableRow? _row;
        private bool _bound;
        private int _laidOut = -1;

        protected override void Awake()
        {
            Bind();
            base.Awake();
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            Transform? bg = transform.Find("Background");
            backgroundImage = bg != null ? bg.GetComponent<Image>() : null;
            for (_count = 0; _count < RDTableSpec.MaxColumns; _count++)
            {
                Transform? cell = transform.Find("Cell" + _count);
                if (cell == null) break;
                _cells[_count] = cell.GetComponent<TMP_Text>();
                _widths[_count] = cell.GetComponent<LayoutElement>();
            }
        }

        public override void SetData(RDTableRow row)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Bind();
            if (_table == null)
            {
                _table = GetComponentInParent<RDDataTable>();
                if (_table != null) selectedBackgroundColor = _table.RowSelected;
            }
            _row = row;
            RDTableSpec? spec = _table != null ? _table.Spec : null;
            int shown = row.Info || spec == null ? 1 : Mathf.Min(spec.Count, _count);
            int stamp = (_table != null ? _table.Layout : 0) * 2 + (row.Info ? 1 : 0);
            if (stamp != _laidOut)
            {
                _laidOut = stamp;
                LayOut(spec, shown, row.Info);
            }
            for (int i = 0; i < shown; i++)
            {
                if (_cells[i] != null)
                    _cells[i]!.text = row.TextAt(i) ?? string.Empty;
            }
            ApplyLook(false);
        }

        private void LayOut(RDTableSpec? spec, int shown, bool info)
        {
            for (int i = 0; i < _count; i++)
            {
                bool used = i < shown;
                GameObject? cell = _cells[i] != null ? _cells[i]!.gameObject : null;
                if (cell == null) continue;
                if (cell.activeSelf != used) cell.SetActive(used);
                if (!used || _widths[i] == null) continue;

                RDTableColumn? column = info || spec == null ? null : spec.Columns[i];
                bool flexible = column == null || column.Flexible;
                float width = column != null ? column.Width : 400f;
                _widths[i]!.minWidth = flexible ? 120f : width;
                _widths[i]!.preferredWidth = width;
                _widths[i]!.flexibleWidth = flexible ? 1f : 0f;
                _cells[i]!.alignment = column != null && column.Right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            }
        }

        public override void ResetVisuals() => ApplyLook(false);

        public override void VisualizeSelected(bool selected)
        {
            if (_row == null || !_row.Pick || backgroundImage == null)
            {
                ApplyLook(false);
                return;
            }
            base.VisualizeSelected(selected);
            ApplyLook(selected);
        }

        private void ApplyLook(bool selected)
        {
            if (_row == null) return;
            if (backgroundImage != null && _row.Info)
            {
                Color clear = defaultBackgroundColor;
                clear.a = 0f;
                backgroundImage.color = clear;
            }
            else if (backgroundImage != null && !selected)
            {
                backgroundImage.color = defaultBackgroundColor;
            }

            var refs = InstanceBehavior<GlobalReferences>.Instance;
            if (refs == null) return;
            Color plain = selected ? (Color)refs.colors.midnight : (Color)refs.colors.white;
            for (int i = 0; i < _count; i++)
            {
                if (_cells[i] == null) continue;
                _cells[i]!.color = (RDCellTone)_row.ToneAt(i) switch
                {
                    RDCellTone.Red => refs.colors.red,
                    RDCellTone.Yellow => selected ? refs.colors.orange : refs.colors.yellow,
                    RDCellTone.Green => refs.colors.green,
                    _ => plain
                };
            }
        }
    }
}
