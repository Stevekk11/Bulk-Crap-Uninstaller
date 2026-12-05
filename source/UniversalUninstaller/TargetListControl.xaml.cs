using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Klocman.IO;
using Klocman.Tools;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;

namespace UniversalUninstaller
{
    public sealed class TreeEntryNodeViewModel : INotifyPropertyChanged
    {
        public TreeEntry Entry { get; }
        public TreeViewNode Node { get; set; }
        public bool ChildrenLoaded { get; set; }

        public TreeEntryNodeViewModel(TreeEntry entry, string sizeText)
        {
            Entry = entry;
            SizeText = sizeText;
        }

        public string Name => Entry.FileSystemInfo.Name;
        public string FullName => Entry.FileSystemInfo.FullName;
        public string SizeText { get; }

        public string IconGlyph => Entry.IsDirectory
            ? "\uE8B7"
            : WindowsTools.IsExectuable(Entry.FileSystemInfo.FullName, false)
                ? "\uE756"
                : "\uE8A5";

        public bool IsChecked
        {
            get => Entry.Checked;
            set
            {
                if (Entry.Checked == value) return;
                Entry.Checked = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public sealed class TreeEntryRowPresenter : Grid
    {
        private readonly CheckBox _checkBox;
        private readonly FontIcon _icon;
        private readonly TextBlock _nameText;
        private readonly TextBlock _sizeText;

        public TreeEntryRowPresenter()
        {
            ColumnSpacing = 8;
            Padding = new Thickness(0, 2, 8, 2);
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _checkBox = new CheckBox { MinWidth = 28, VerticalAlignment = VerticalAlignment.Center };
            _checkBox.Checked += (_, _) => SetChecked(true);
            _checkBox.Unchecked += (_, _) => SetChecked(false);

            _icon = new FontIcon { FontSize = 15, VerticalAlignment = VerticalAlignment.Center };
            _nameText = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            _sizeText = new TextBlock { VerticalAlignment = VerticalAlignment.Center };

            SetColumn(_checkBox, 0);
            SetColumn(_icon, 1);
            SetColumn(_nameText, 2);
            SetColumn(_sizeText, 3);

            Children.Add(_checkBox);
            Children.Add(_icon);
            Children.Add(_nameText);
            Children.Add(_sizeText);

            DataContextChanged += OnDataContextChanged;
            DoubleTapped += OnDoubleTapped;
        }

        private TreeEntryNodeViewModel Vm => DataContext as TreeEntryNodeViewModel;

        private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
        {
            if (Vm == null) return;
            _checkBox.IsChecked = Vm.IsChecked;
            _icon.Glyph = Vm.IconGlyph;
            _nameText.Text = Vm.Name;
            _sizeText.Text = Vm.SizeText;
            ToolTipService.SetToolTip(this, Vm.FullName);

            Vm.PropertyChanged -= Vm_PropertyChanged;
            Vm.PropertyChanged += Vm_PropertyChanged;
        }

        private void Vm_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TreeEntryNodeViewModel.IsChecked) && Vm != null)
                _checkBox.IsChecked = Vm.IsChecked;
        }

        private void SetChecked(bool value)
        {
            if (Vm == null || Vm.IsChecked == value) return;
            Vm.IsChecked = value;
            if (Vm.Node != null)
                PropagateCheckState(Vm.Node, value);
        }

        private static void PropagateCheckState(TreeViewNode node, bool value)
        {
            if (value)
            {
                foreach (var child in node.Children)
                {
                    if (child.Content is TreeEntryNodeViewModel childVm)
                        childVm.IsChecked = true;
                    PropagateCheckState(child, true);
                }
            }
            else
            {
                var parent = node.Parent;
                while (parent != null)
                {
                    if (parent.Content is TreeEntryNodeViewModel pVm && pVm.IsChecked)
                        pVm.IsChecked = false;
                    parent = parent.Parent;
                }
            }
        }

        private void OnDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            if (Vm == null) return;
            try
            {
                if (Vm.Entry.IsDirectory)
                    Process.Start(new ProcessStartInfo($"\"{Vm.FullName}\"") { UseShellExecute = true });
                else
                    WindowsTools.OpenExplorerFocusedOnObject(Vm.FullName);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }
    }

    public sealed partial class TargetListControl : UserControl
    {
        private static readonly dynamic FileSystemObject;

        static TargetListControl()
        {
            try
            {
                var fsoType = Type.GetTypeFromProgID("Scripting.FileSystemObject", throwOnError: true);
                FileSystemObject = Activator.CreateInstance(fsoType!);
            }
            catch (Exception ex)
            {
                Console.WriteLine(@"WARNING: Scripting.FileSystemObject is not available - " + ex.Message);
            }
        }

        public TargetListControl()
        {
            InitializeComponent();
        }

        public void Populate(DirectoryInfo rootDirectory)
        {
            FilesTreeView.RootNodes.Clear();
            var rootNode = CreateNode(new TreeEntry(rootDirectory));
            FilesTreeView.RootNodes.Add(rootNode);
            LoadChildren(rootNode);
            rootNode.IsExpanded = true;

            if (rootNode.Children.All(c => c.Content is TreeEntryNodeViewModel vm && vm.Entry.IsDirectory))
            {
                foreach (var child in rootNode.Children)
                {
                    LoadChildren(child);
                    child.IsExpanded = true;
                }
            }
        }

        private TreeViewNode CreateNode(TreeEntry entry)
        {
            var vm = new TreeEntryNodeViewModel(entry, GetSize(entry).ToString());
            var hasChildren = false;
            if (entry.IsDirectory && entry.FileSystemInfo is DirectoryInfo di && di.Exists)
            {
                try { hasChildren = di.EnumerateFileSystemInfos().Any(); }
                catch { hasChildren = false; }
            }

            var node = new TreeViewNode
            {
                Content = vm,
                HasUnrealizedChildren = hasChildren
            };
            vm.Node = node;
            return node;
        }

        private void LoadChildren(TreeViewNode node)
        {
            if (node.Content is not TreeEntryNodeViewModel vm || vm.ChildrenLoaded)
                return;

            vm.ChildrenLoaded = true;
            node.HasUnrealizedChildren = false;

            if (vm.Entry.FileSystemInfo is not DirectoryInfo di || !di.Exists)
                return;

            try
            {
                foreach (var fsi in di.GetFileSystemInfos())
                {
                    var childEntry = new TreeEntry(fsi) { Checked = vm.IsChecked };
                    node.Children.Add(CreateNode(childEntry));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
            }
        }

        private void FilesTreeView_Expanding(TreeView sender, TreeViewExpandingEventArgs args)
        {
            LoadChildren(args.Node);
        }

        private static FileSize GetSize(TreeEntry treeEntry)
        {
            if (!treeEntry.IsDirectory)
            {
                try { return FileSize.FromBytes(((FileInfo)treeEntry.FileSystemInfo).Length); }
                catch { return FileSize.Empty; }
            }

            if (treeEntry.FileSystemInfo is not DirectoryInfo dirInfo || !dirInfo.Exists || FileSystemObject is null)
                return FileSize.Empty;

            try
            {
                dynamic folder = FileSystemObject.GetFolder(dirInfo.FullName);
                return new FileSize(Convert.ToInt64((object)folder.Size) / 1024);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return FileSize.Empty;
            }
        }

        public IEnumerable<FileSystemInfo> GetItemsToDelete()
        {
            return FilesTreeView.RootNodes.SelectMany(GetSelectedItems);
        }

        private static IEnumerable<FileSystemInfo> GetSelectedItems(TreeViewNode node)
        {
            if (node.Content is not TreeEntryNodeViewModel vm)
                return Enumerable.Empty<FileSystemInfo>();

            if (vm.IsChecked)
                return new[] { vm.Entry.FileSystemInfo };

            return node.Children.SelectMany(GetSelectedItems);
        }

        private void SelectAllButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var root in FilesTreeView.RootNodes)
                SetCheckRecursive(root, true);
        }

        private static void SetCheckRecursive(TreeViewNode node, bool value)
        {
            if (node.Content is TreeEntryNodeViewModel vm)
                vm.IsChecked = value;
            foreach (var c in node.Children)
                SetCheckRecursive(c, value);
        }

        private void ExpandAllButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var root in FilesTreeView.RootNodes)
                ExpandRecursive(root);
        }

        private void ExpandRecursive(TreeViewNode node)
        {
            LoadChildren(node);
            node.IsExpanded = true;
            foreach (var c in node.Children)
                ExpandRecursive(c);
        }

        private void CollapseAllButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var root in FilesTreeView.RootNodes)
                CollapseRecursive(root);
        }

        private static void CollapseRecursive(TreeViewNode node)
        {
            foreach (var c in node.Children)
                CollapseRecursive(c);
            node.IsExpanded = false;
        }
    }
}
