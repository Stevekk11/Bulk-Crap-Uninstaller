using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using BulkCrapUninstaller.Functions.ApplicationList;
using BulkCrapUninstaller.Properties;
using BulkCrapUninstaller.ViewModels;
using Klocman;
using Klocman.Forms.Tools;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using UninstallTools;
using Windows.System;

namespace BulkCrapUninstaller.Views.Controls
{
    public sealed class UninstallerGroupCollection : ObservableCollection<UninstallerItemViewModel>
    {
        public string Key { get; }
        public string HeaderText => $"{Key} ({Count})";

        public UninstallerGroupCollection(string key, IEnumerable<UninstallerItemViewModel> items) : base(items)
        {
            Key = key;
        }
    }

    public sealed class UninstallerColumnConfig
    {
        public UninstallerColumnId Id { get; init; }
        public string Title { get; init; }
        public double Width { get; set; }
        public double MinWidth { get; init; } = 36;
        public bool Visible { get; set; } = true;
        public bool Hideable { get; init; } = true;
        public int DisplayOrder { get; set; }
        public HorizontalAlignment Alignment { get; init; } = HorizontalAlignment.Left;
    }

    public sealed class UninstallerRowPresenter : Grid
    {
        private UninstallerListView _ownerList;
        private UninstallerItemViewModel _currentVm;
        private readonly CheckBox _checkBox;
        private readonly Image _appIcon;
        private readonly TextBlock _displayNameText;
        private readonly TextBlock _ratingStarsText;
        private readonly TextBlock _ratingFallbackText;
        private readonly HyperlinkButton _aboutLink;
        private readonly Dictionary<UninstallerColumnId, TextBlock> _textCells = new();
        private bool _updatingCheck;

        public UninstallerRowPresenter()
        {
            Height = 28;
            DataContextChanged += OnDataContextChanged;
            Loaded += (_, _) =>
            {
                if (AttachToOwnerList())
                    BindValues();
            };

            _checkBox = new CheckBox
            {
                MinWidth = 28,
                Padding = new Thickness(0),
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _checkBox.Checked += (_, _) => OnCheckBoxToggled(true);
            _checkBox.Unchecked += (_, _) => OnCheckBoxToggled(false);

            _appIcon = new Image
            {
                Width = 18,
                Height = 18,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _displayNameText = new TextBlock
            {
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };

            _ratingStarsText = new TextBlock
            {
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            _ratingFallbackText = new TextBlock
            {
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = UninstallerListView.TryGetThemeBrush("TextFillColorSecondaryBrush"),
                IsHitTestVisible = false
            };

            _aboutLink = new HyperlinkButton
            {
                Padding = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            _aboutLink.Click += (_, _) =>
            {
                var uri = _currentVm?.Entry.GetAboutUri();
                if (uri != null)
                    PremadeDialogs.StartProcessSafely(uri.ToString());
            };
        }

        private void OnCheckBoxToggled(bool isChecked)
        {
            if (_updatingCheck || _currentVm == null) return;
            _currentVm.IsChecked = isChecked;
            _ownerList?.NotifyCheckStateChanged(_currentVm, isChecked);
        }

        private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
        {
            if (_currentVm != null)
                _currentVm.PropertyChanged -= Vm_PropertyChanged;

            _currentVm = DataContext as UninstallerItemViewModel;
            if (_currentVm == null) return;

            _ownerList ??= FindParentListView(this);
            _currentVm.PropertyChanged += Vm_PropertyChanged;

            AttachToOwnerList();
            BindValues();
        }

        private bool AttachToOwnerList()
        {
            if (_currentVm == null) return false;
            _ownerList ??= FindParentListView(this);
            if (_ownerList == null) return false;

            _ownerList.LayoutChanged -= OwnerList_LayoutChanged;
            _ownerList.LayoutChanged += OwnerList_LayoutChanged;
            _ownerList.ColumnWidthLiveChanged -= OwnerList_ColumnWidthLiveChanged;
            _ownerList.ColumnWidthLiveChanged += OwnerList_ColumnWidthLiveChanged;
            return RebuildCellsIfNeeded();
        }

        private void OwnerList_LayoutChanged(object sender, EventArgs e)
        {
            RebuildCellsIfNeeded();
            BindValues();
        }

        private void OwnerList_ColumnWidthLiveChanged(object sender, (UninstallerColumnId Id, double Width) e)
        {
            if (_ownerList == null) return;
            var cols = _ownerList.VisibleColumns;
            var offset = _ownerList.UseCheckboxes ? 1 : 0;
            for (var i = 0; i < cols.Count; i++)
            {
                if (cols[i].Id == e.Id && i + offset < ColumnDefinitions.Count)
                {
                    ColumnDefinitions[i + offset].Width = new GridLength(e.Width);
                    break;
                }
            }
        }

        private void Vm_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            BindValues();
        }

        private int _lastLayoutVersion = -1;

        private bool RebuildCellsIfNeeded()
        {
            if (_ownerList == null || _lastLayoutVersion == _ownerList.LayoutVersion)
                return false;

            _lastLayoutVersion = _ownerList.LayoutVersion;
            Children.Clear();
            ColumnDefinitions.Clear();
            _textCells.Clear();

            var colIndex = 0;
            if (_ownerList.UseCheckboxes)
            {
                ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
                SetColumn(_checkBox, colIndex++);
                Children.Add(_checkBox);
            }

            foreach (var col in _ownerList.VisibleColumns)
            {
                ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(col.Width) });

                FrameworkElement cellElement;
                switch (col.Id)
                {
                    case UninstallerColumnId.DisplayName:
                        var namePanel = new Grid { Margin = new Thickness(6, 0, 6, 0) };
                        namePanel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        namePanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        SetColumn(_appIcon, 0);
                        SetColumn(_displayNameText, 1);
                        namePanel.Children.Add(_appIcon);
                        namePanel.Children.Add(_displayNameText);
                        cellElement = namePanel;
                        break;

                    case UninstallerColumnId.Rating:
                        var ratingHost = new Grid
                        {
                            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                            Padding = new Thickness(6, 0, 6, 0)
                        };
                        ratingHost.Children.Add(_ratingStarsText);
                        ratingHost.Children.Add(_ratingFallbackText);
                        ratingHost.Tapped += (_, e) =>
                        {
                            if (_currentVm != null)
                            {
                                _ownerList?.RaiseRatingCellClicked(_currentVm);
                                e.Handled = true;
                            }
                        };
                        cellElement = ratingHost;
                        break;

                    case UninstallerColumnId.About:
                        var linkHost = new Grid { Margin = new Thickness(6, 0, 6, 0) };
                        linkHost.Children.Add(_aboutLink);
                        cellElement = linkHost;
                        break;

                    default:
                        var tb = new TextBlock
                        {
                            Margin = new Thickness(6, 0, 6, 0),
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            VerticalAlignment = VerticalAlignment.Center,
                            HorizontalAlignment = col.Alignment
                        };
                        _textCells[col.Id] = tb;
                        cellElement = tb;
                        break;
                }

                SetColumn(cellElement, colIndex++);
                Children.Add(cellElement);
            }

            return true;
        }

        private void BindValues()
        {
            if (_currentVm == null) return;

            Background = _currentVm.RowBackground;

            _updatingCheck = true;
            _checkBox.IsChecked = _currentVm.IsChecked;
            _updatingCheck = false;

            _appIcon.Source = _currentVm.Icon;
            _displayNameText.Text = _currentVm.DisplayName;

            if (_currentVm.ShowRatingStars)
            {
                _ratingStarsText.Text = _currentVm.RatingStarsGlyphs;
                _ratingStarsText.Foreground = _currentVm.RatingStarsBrush;
                _ratingStarsText.Visibility = Visibility.Visible;
                _ratingFallbackText.Visibility = Visibility.Collapsed;
            }
            else
            {
                _ratingFallbackText.Text = _currentVm.RatingFallbackText;
                _ratingStarsText.Visibility = Visibility.Collapsed;
                _ratingFallbackText.Visibility = Visibility.Visible;
            }

            if (_currentVm.HasAboutUri)
            {
                _aboutLink.Content = _currentVm.About;
                _aboutLink.Visibility = Visibility.Visible;
            }
            else
            {
                _aboutLink.Visibility = Visibility.Collapsed;
            }

            foreach (var (colId, tb) in _textCells)
            {
                tb.Text = colId switch
                {
                    UninstallerColumnId.CustomNote => _currentVm.CustomNote,
                    UninstallerColumnId.Publisher => _currentVm.Publisher,
                    UninstallerColumnId.Certificate => _currentVm.Certificate,
                    UninstallerColumnId.DisplayVersion => _currentVm.DisplayVersion,
                    UninstallerColumnId.InstallDate => _currentVm.InstallDate,
                    UninstallerColumnId.Size => _currentVm.SizeText,
                    UninstallerColumnId.Startup => _currentVm.Startup,
                    UninstallerColumnId.Is64Bit => _currentVm.Is64Bit,
                    UninstallerColumnId.UninstallString => _currentVm.UninstallString,
                    UninstallerColumnId.InstallSource => _currentVm.InstallSource,
                    UninstallerColumnId.InstallLocation => _currentVm.InstallLocation,
                    UninstallerColumnId.UninstallerKind => _currentVm.UninstallerKind,
                    UninstallerColumnId.SystemComponent => _currentVm.SystemComponent,
                    UninstallerColumnId.IsProtected => _currentVm.IsProtected,
                    UninstallerColumnId.Integrity => _currentVm.Integrity,
                    UninstallerColumnId.RegistryKeyName => _currentVm.RegistryKeyName,
                    UninstallerColumnId.Guid => _currentVm.Guid,
                    UninstallerColumnId.QuietUninstallString => _currentVm.QuietUninstallString,
                    _ => string.Empty
                };
            }
        }

        private static UninstallerListView FindParentListView(DependencyObject obj)
        {
            while (obj != null)
            {
                if (obj is UninstallerListView ulv) return ulv;
                obj = VisualTreeHelper.GetParent(obj);
            }
            return null;
        }
    }

    public sealed partial class UninstallerListView : UserControl
    {
        private readonly List<UninstallerColumnConfig> _allColumns = CreateDefaultColumns();
        private readonly ObservableCollection<UninstallerItemViewModel> _flatItems = new();
        private readonly ObservableCollection<UninstallerGroupCollection> _groupedItems = new();
        private List<UninstallerItemViewModel> _sourceItems = new();
        private Predicate<ApplicationUninstallerEntry> _filterPredicate;
        private bool _useCheckboxes;
        private bool _showGroups = true;

        public int LayoutVersion { get; private set; }
        public IReadOnlyList<UninstallerColumnConfig> AllColumns => _allColumns;
        public IReadOnlyList<UninstallerColumnConfig> VisibleColumns =>
            _allColumns.Where(c => c.Visible).OrderBy(c => c.DisplayOrder).ToList();

        public UninstallerColumnId PrimarySortColumn { get; private set; } = UninstallerColumnId.DisplayName;
        public UninstallerColumnId SecondarySortColumn { get; private set; } = UninstallerColumnId.Publisher;
        public ListSortOrder PrimarySortOrder { get; private set; } = ListSortOrder.Ascending;

        public MenuFlyout HeaderContextFlyout { get; } = new();

        public MenuFlyout ItemContextFlyout
        {
            get
            {
                if (InnerListView.ContextFlyout is not MenuFlyout flyout)
                {
                    flyout = new MenuFlyout();
                    InnerListView.ContextFlyout = flyout;
                }
                return flyout;
            }
            set => InnerListView.ContextFlyout = value;
        }

        public bool UseCheckboxes
        {
            get => _useCheckboxes;
            set
            {
                if (_useCheckboxes == value) return;
                _useCheckboxes = value;
                NotifyLayoutChanged();
                SelectionOrCheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool ShowGroups
        {
            get => _showGroups;
            set
            {
                if (_showGroups == value) return;
                _showGroups = value;
                RebuildView();
            }
        }

        public string EmptyMessage
        {
            get => EmptyMessageTextBlock.Text;
            set
            {
                EmptyMessageTextBlock.Text = value ?? string.Empty;
                UpdateEmptyState();
            }
        }

        public IEnumerable<UninstallerItemViewModel> FilteredViewModels =>
            _showGroups ? _groupedItems.SelectMany(g => g) : _flatItems;

        public IEnumerable<ApplicationUninstallerEntry> FilteredEntries =>
            FilteredViewModels.Select(x => x.Entry);

        public IEnumerable<ApplicationUninstallerEntry> SelectedEntries =>
            UseCheckboxes
                ? _sourceItems.Where(x => x.IsChecked).Select(x => x.Entry)
                : InnerListView.SelectedItems.OfType<UninstallerItemViewModel>().Select(x => x.Entry);

        public int SelectedCount =>
            UseCheckboxes
                ? _sourceItems.Count(x => x.IsChecked)
                : InnerListView.SelectedItems.Count;

        public event EventHandler LayoutChanged;
        public event EventHandler<(UninstallerColumnId Id, double Width)> ColumnWidthLiveChanged;
        public event EventHandler SelectionOrCheckedChanged;
        public event EventHandler AfterFilteringOrSorting;
        public event EventHandler<UninstallerItemViewModel> ItemDoubleClicked;
        public event EventHandler<UninstallerItemViewModel> RatingCellClicked;
        public event EventHandler<UninstallerItemViewModel> InlineRenameRequested;

        internal static Brush TryGetThemeBrush(string resourceKey)
        {
            if (Application.Current?.Resources != null &&
                Application.Current.Resources.TryGetValue(resourceKey, out var value) &&
                value is Brush brush)
            {
                return brush;
            }
            return null;
        }

        public UninstallerListView()
        {
            InitializeComponent();
            BuildHeaderContextMenu();
            RebuildHeaders();
        }

        private static List<UninstallerColumnConfig> CreateDefaultColumns()
        {
            return new List<UninstallerColumnConfig>
            {
                new() { Id = UninstallerColumnId.DisplayName, Title = "Name", Width = 249, Hideable = false, DisplayOrder = 0 },
                new() { Id = UninstallerColumnId.CustomNote, Title = "Custom Note", Width = 150, DisplayOrder = 1 },
                new() { Id = UninstallerColumnId.Publisher, Title = "Publisher", Width = 160, DisplayOrder = 2 },
                new() { Id = UninstallerColumnId.Certificate, Title = "Certificate", Width = 85, DisplayOrder = 3 },
                new() { Id = UninstallerColumnId.Rating, Title = "User rating", Width = 85, MinWidth = 80, DisplayOrder = 4 },
                new() { Id = UninstallerColumnId.DisplayVersion, Title = "Version", Width = 90, DisplayOrder = 5 },
                new() { Id = UninstallerColumnId.InstallDate, Title = "Install Date", Width = 85, DisplayOrder = 6 },
                new() { Id = UninstallerColumnId.Size, Title = "Size", Width = 75, Alignment = HorizontalAlignment.Right, DisplayOrder = 7 },
                new() { Id = UninstallerColumnId.Startup, Title = "Startup", Width = 60, DisplayOrder = 8 },
                new() { Id = UninstallerColumnId.Is64Bit, Title = "64bit", Width = 52, DisplayOrder = 9 },
                new() { Id = UninstallerColumnId.UninstallString, Title = "Uninstall command", Width = 160, DisplayOrder = 10 },
                new() { Id = UninstallerColumnId.About, Title = "About URL", Width = 160, DisplayOrder = 11 },
                new() { Id = UninstallerColumnId.InstallSource, Title = "Install Source", Width = 160, DisplayOrder = 12 },
                new() { Id = UninstallerColumnId.InstallLocation, Title = "Install Location", Width = 160, DisplayOrder = 13 },
                new() { Id = UninstallerColumnId.UninstallerKind, Title = "Uninstaller Kind", Width = 120, DisplayOrder = 14 },
                new() { Id = UninstallerColumnId.SystemComponent, Title = "System Component", Width = 60, DisplayOrder = 15 },
                new() { Id = UninstallerColumnId.IsProtected, Title = "Protected", Width = 60, DisplayOrder = 16 },
                new() { Id = UninstallerColumnId.Integrity, Title = "Integrity", Width = 95, DisplayOrder = 17 },
                new() { Id = UninstallerColumnId.RegistryKeyName, Title = "Registry key", Width = 160, DisplayOrder = 18 },
                new() { Id = UninstallerColumnId.Guid, Title = "Product code", Width = 220, DisplayOrder = 19 },
                new() { Id = UninstallerColumnId.QuietUninstallString, Title = "Quiet uninstall command", Width = 160, DisplayOrder = 20 }
            };
        }

        public void SetFilterPredicate(Predicate<ApplicationUninstallerEntry> predicate)
        {
            _filterPredicate = predicate;
        }

        public void SetItems(IEnumerable<UninstallerItemViewModel> items)
        {
            _sourceItems = items?.ToList() ?? new List<UninstallerItemViewModel>();
            RebuildView();
        }

        public void RefreshObjects(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            if (entries == null) return;
            var set = new HashSet<ApplicationUninstallerEntry>(entries);
            foreach (var vm in _sourceItems)
            {
                if (set.Contains(vm.Entry))
                    vm.Refresh();
            }
        }

        public void RefreshAllVisible()
        {
            foreach (var vm in _sourceItems)
                vm.Refresh();
            RebuildView();
        }

        public void ApplyFilterAndSort()
        {
            RebuildView();
        }

        public void Sort(int columnIndex, ListSortOrder order)
        {
            var id = Enum.IsDefined(typeof(UninstallerColumnId), columnIndex)
                ? (UninstallerColumnId)columnIndex
                : UninstallerColumnId.DisplayName;
            Sort(id, order);
        }

        public void Sort(UninstallerColumnId columnId, ListSortOrder order)
        {
            if (PrimarySortColumn != columnId)
                SecondarySortColumn = PrimarySortColumn;

            PrimarySortColumn = columnId;
            PrimarySortOrder = order == ListSortOrder.None ? ListSortOrder.Ascending : order;
            RebuildHeaders();
            RebuildView();
        }

        private void RebuildView()
        {
            var filtered = _filterPredicate == null
                ? _sourceItems
                : _sourceItems.Where(x => _filterPredicate(x.Entry));

            IOrderedEnumerable<UninstallerItemViewModel> sorted;
            if (PrimarySortOrder == ListSortOrder.Descending)
            {
                sorted = filtered
                    .OrderByDescending(x => x.GetRawSortValue(PrimarySortColumn))
                    .ThenBy(x => x.GetRawSortValue(SecondarySortColumn));
            }
            else
            {
                sorted = filtered
                    .OrderBy(x => x.GetRawSortValue(PrimarySortColumn))
                    .ThenBy(x => x.GetRawSortValue(SecondarySortColumn));
            }

            var list = sorted.ToList();

            if (_showGroups)
            {
                GroupedItemsSource.IsSourceGrouped = true;
                _groupedItems.Clear();
                foreach (var grp in list.GroupBy(x => x.GetGroupKey(PrimarySortColumn)))
                    _groupedItems.Add(new UninstallerGroupCollection(grp.Key, grp));
                GroupedItemsSource.Source = _groupedItems;
            }
            else
            {
                GroupedItemsSource.IsSourceGrouped = false;
                _flatItems.Clear();
                foreach (var item in list)
                    _flatItems.Add(item);
                GroupedItemsSource.Source = _flatItems;
            }

            UpdateEmptyState();
            AfterFilteringOrSorting?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateEmptyState()
        {
            var hasItems = FilteredViewModels.Any();
            EmptyMessageTextBlock.Visibility =
                !hasItems && !string.IsNullOrEmpty(EmptyMessageTextBlock.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        private void NotifyLayoutChanged()
        {
            LayoutVersion++;
            RebuildHeaders();
            LayoutChanged?.Invoke(this, EventArgs.Empty);
        }

        private void BuildHeaderContextMenu()
        {
            HeaderContextFlyout.Items.Clear();

            var autosizeItem = new MenuFlyoutItem { Text = "Autosize all columns" };
            autosizeItem.Click += (_, _) => AutosizeAllColumns();
            HeaderContextFlyout.Items.Add(autosizeItem);

            var resetItem = new MenuFlyoutItem { Text = "Reset columns" };
            resetItem.Click += (_, _) => ResetColumns();
            HeaderContextFlyout.Items.Add(resetItem);

            HeaderContextFlyout.Items.Add(new MenuFlyoutSeparator());

            foreach (var col in _allColumns)
            {
                if (!col.Hideable) continue;
                var toggle = new ToggleMenuFlyoutItem
                {
                    Text = col.Title,
                    IsChecked = col.Visible
                };
                toggle.Click += (_, _) =>
                {
                    col.Visible = toggle.IsChecked;
                    NotifyLayoutChanged();
                };
                HeaderContextFlyout.Items.Add(toggle);
            }
        }

        private void RebuildHeaders()
        {
            HeaderGrid.Children.Clear();
            HeaderGrid.ColumnDefinitions.Clear();

            var colIdx = 0;
            if (_useCheckboxes)
            {
                HeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
                colIdx++;
            }

            foreach (var col in VisibleColumns)
            {
                var colDef = new ColumnDefinition { Width = new GridLength(col.Width) };
                HeaderGrid.ColumnDefinitions.Add(colDef);

                var cell = new Grid();
                var sortArrow = PrimarySortColumn == col.Id
                    ? (PrimarySortOrder == ListSortOrder.Descending ? " ▼" : " ▲")
                    : string.Empty;

                var btn = new Button
                {
                    Content = col.Title + sortArrow,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    HorizontalContentAlignment = col.Alignment == HorizontalAlignment.Right
                        ? HorizontalAlignment.Right
                        : HorizontalAlignment.Left,
                    Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(6, 0, 10, 0),
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
                };
                btn.Click += (_, _) =>
                {
                    var nextOrder = PrimarySortColumn == col.Id && PrimarySortOrder == ListSortOrder.Ascending
                        ? ListSortOrder.Descending
                        : ListSortOrder.Ascending;
                    Sort(col.Id, nextOrder);
                };

                var moveLeft = new MenuFlyoutItem { Text = "Move left" };
                moveLeft.Click += (_, _) => MoveColumn(col, -1);
                var moveRight = new MenuFlyoutItem { Text = "Move right" };
                moveRight.Click += (_, _) => MoveColumn(col, +1);
                var ctx = new MenuFlyout();
                ctx.Items.Add(moveLeft);
                ctx.Items.Add(moveRight);
                btn.ContextFlyout = ctx;

                var thumb = new Thumb
                {
                    Width = 6,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Stretch,
                    Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
                    BorderBrush = TryGetThemeBrush("ControlStrokeColorDefaultBrush"),
                    BorderThickness = new Thickness(0, 0, 1, 0)
                };
                thumb.DragDelta += (_, e) =>
                {
                    var newWidth = Math.Max(col.MinWidth, col.Width + e.HorizontalChange);
                    col.Width = newWidth;
                    colDef.Width = new GridLength(newWidth);
                    ColumnWidthLiveChanged?.Invoke(this, (col.Id, newWidth));
                };

                cell.Children.Add(btn);
                cell.Children.Add(thumb);
                Grid.SetColumn(cell, colIdx++);
                HeaderGrid.Children.Add(cell);
            }
        }

        private void MoveColumn(UninstallerColumnConfig col, int delta)
        {
            var ordered = _allColumns.OrderBy(c => c.DisplayOrder).ToList();
            var idx = ordered.IndexOf(col);
            var targetIdx = idx + delta;
            if (targetIdx < 0 || targetIdx >= ordered.Count) return;

            var other = ordered[targetIdx];
            (col.DisplayOrder, other.DisplayOrder) = (other.DisplayOrder, col.DisplayOrder);
            NotifyLayoutChanged();
        }

        public void AutosizeAllColumns()
        {
            foreach (var col in _allColumns.Where(c => c.Visible))
            {
                var maxLen = col.Title.Length;
                foreach (var vm in FilteredViewModels.Take(250))
                {
                    var text = vm.GetSortKeyOrText(col.Id);
                    if (text != null && text.Length > maxLen)
                        maxLen = text.Length;
                }
                col.Width = Math.Clamp(maxLen * 7.5 + 24, col.MinWidth, 380);
            }
            NotifyLayoutChanged();
        }

        public void ResetColumns()
        {
            var defaults = CreateDefaultColumns().ToDictionary(c => c.Id);
            foreach (var col in _allColumns)
            {
                var d = defaults[col.Id];
                col.Width = d.Width;
                col.Visible = d.Visible;
                col.DisplayOrder = d.DisplayOrder;
            }
            BuildHeaderContextMenu();
            NotifyLayoutChanged();
        }

        public ListViewColumnState SaveColumnState()
        {
            var state = new ListViewColumnState();
            foreach (var c in _allColumns)
            {
                state.Columns.Add(new ColumnLayoutEntry
                {
                    Id = c.Id,
                    Width = c.Width,
                    Visible = c.Visible,
                    DisplayOrder = c.DisplayOrder
                });
            }
            return state;
        }

        public void RestoreColumnState(ListViewColumnState state)
        {
            if (state?.Columns == null || state.Columns.Count == 0) return;
            var map = _allColumns.ToDictionary(c => c.Id);
            foreach (var entry in state.Columns)
            {
                if (!map.TryGetValue(entry.Id, out var col)) continue;
                if (entry.Width >= col.MinWidth) col.Width = entry.Width;
                if (col.Hideable) col.Visible = entry.Visible;
                col.DisplayOrder = entry.DisplayOrder;
            }
            BuildHeaderContextMenu();
            NotifyLayoutChanged();
        }

        public void SelectAll()
        {
            if (UseCheckboxes)
            {
                foreach (var vm in FilteredViewModels)
                    vm.IsChecked = true;
            }
            else
            {
                InnerListView.SelectAll();
            }
            SelectionOrCheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        public void DeselectAll()
        {
            if (UseCheckboxes)
            {
                foreach (var vm in FilteredViewModels)
                    vm.IsChecked = false;
            }
            else
            {
                InnerListView.SelectedItems.Clear();
            }
            SelectionOrCheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        public void InvertSelection()
        {
            if (UseCheckboxes)
            {
                foreach (var vm in FilteredViewModels)
                    vm.IsChecked = !vm.IsChecked;
            }
            else
            {
                var current = new HashSet<object>(InnerListView.SelectedItems);
                InnerListView.SelectedItems.Clear();
                foreach (var vm in FilteredViewModels)
                {
                    if (!current.Contains(vm))
                        InnerListView.SelectedItems.Add(vm);
                }
            }
            SelectionOrCheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetSelectedEntries(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            var set = new HashSet<ApplicationUninstallerEntry>(entries ?? Enumerable.Empty<ApplicationUninstallerEntry>());
            InnerListView.SelectedItems.Clear();
            foreach (var vm in FilteredViewModels)
            {
                var match = set.Contains(vm.Entry);
                if (UseCheckboxes)
                    vm.IsChecked = match;
                if (match)
                    InnerListView.SelectedItems.Add(vm);
            }
            SelectionOrCheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool SelectItemFromKeystroke(VirtualKey key)
        {
            string prefix = null;
            if (key >= VirtualKey.A && key <= VirtualKey.Z)
                prefix = ((char)('A' + (key - VirtualKey.A))).ToString();
            else if (key >= VirtualKey.Number0 && key <= VirtualKey.Number9)
                prefix = ((char)('0' + (key - VirtualKey.Number0))).ToString();

            if (prefix == null) return false;

            var match = FilteredViewModels.FirstOrDefault(x =>
                x.DisplayName.StartsWith(prefix, StringComparison.InvariantCultureIgnoreCase));
            if (match == null) return false;

            InnerListView.SelectedItems.Clear();
            InnerListView.SelectedItems.Add(match);
            InnerListView.ScrollIntoView(match);
            return true;
        }

        internal void NotifyCheckStateChanged(UninstallerItemViewModel changedVm, bool isChecked)
        {
            if (InnerListView.SelectedItems.Contains(changedVm) && InnerListView.SelectedItems.Count > 1)
            {
                foreach (var vm in InnerListView.SelectedItems.OfType<UninstallerItemViewModel>())
                    vm.IsChecked = isChecked;
            }
            SelectionOrCheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        internal void RaiseRatingCellClicked(UninstallerItemViewModel vm)
        {
            RatingCellClicked?.Invoke(this, vm);
        }

        private void InnerListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectionOrCheckedChanged?.Invoke(this, EventArgs.Empty);
        }

        private void InnerListView_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (InnerListView.SelectedItem is UninstallerItemViewModel vm)
                ItemDoubleClicked?.Invoke(this, vm);
        }

        private void InnerListView_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            if (e.OriginalSource is FrameworkElement fe && fe.DataContext is UninstallerItemViewModel vm)
            {
                if (!InnerListView.SelectedItems.Contains(vm))
                {
                    InnerListView.SelectedItems.Clear();
                    InnerListView.SelectedItems.Add(vm);
                }
            }
        }

        private void InnerListView_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.F2 && InnerListView.SelectedItem is UninstallerItemViewModel vm)
            {
                InlineRenameRequested?.Invoke(this, vm);
                e.Handled = true;
                return;
            }

            if (e.Key == VirtualKey.A && IsCtrlPressed())
            {
                SelectAll();
                e.Handled = true;
            }
        }

        private static bool IsCtrlPressed()
        {
            var s = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control);
            return (s & Windows.UI.Core.CoreVirtualKeyStates.Down) == Windows.UI.Core.CoreVirtualKeyStates.Down;
        }
    }
}
