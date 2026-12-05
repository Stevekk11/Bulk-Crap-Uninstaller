/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Klocman.Forms
{
    public sealed partial class ProcessWaiterControl : UserControl
    {
        private readonly DispatcherQueueTimer _timer;
        private readonly List<ProcessNodeItem> _rootItems = new();

        public sealed class ProcessNodeItem
        {
            public Process Process { get; init; }
            public string DisplayName { get; init; }
            public List<ProcessNodeItem> Children { get; } = new();
            public override string ToString() => DisplayName;
        }

        public bool ProcessesStillRunning => ProcessTreeView.RootNodes.Count > 0;

        public bool ShowIgnoreAndCancel
        {
            get => CancelButton.IsEnabled;
            set
            {
                IgnoreButton.IsEnabled = value;
                IgnoreButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                CancelButton.IsEnabled = value;
                CancelButton.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        public event EventHandler AllProcessesClosed;
        public event EventHandler CancelClicked;

        public ProcessWaiterControl()
        {
            InitializeComponent();
            _timer = DispatcherQueue.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(600);
            _timer.IsRepeating = false;
            _timer.Tick += UpdateTimer_Tick;
        }

        public void Initialize(int[] processIDs, bool processChildren)
        {
            _rootItems.Clear();
            ProcessTreeView.RootNodes.Clear();

            if (processIDs == null) return;

            foreach (var id in processIDs)
            {
                try
                {
                    var p = Process.GetProcessById(id);
                    if (p.HasExited) continue;

                    var mainPrName = string.IsNullOrEmpty(p.MainWindowTitle)
                        ? $"{p.ProcessName} ({p.Id})"
                        : $"{p.MainWindowTitle} ({p.ProcessName})";

                    var rootItem = new ProcessNodeItem { Process = p, DisplayName = mainPrName };
                    var rootNode = new TreeViewNode { Content = rootItem, IsExpanded = true };

                    if (processChildren)
                    {
                        try
                        {
                            foreach (var childId in ProcessTools.GetChildProcesses(id))
                            {
                                var pr = Process.GetProcessById(childId);
                                var childName = string.IsNullOrEmpty(pr.MainWindowTitle)
                                    ? $"{pr.ProcessName} ({pr.Id})"
                                    : $"{pr.MainWindowTitle} ({pr.ProcessName})";
                                var childItem = new ProcessNodeItem { Process = pr, DisplayName = childName };
                                rootItem.Children.Add(childItem);
                                rootNode.Children.Add(new TreeViewNode { Content = childItem });
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(ex);
                        }
                    }

                    _rootItems.Add(rootItem);
                    ProcessTreeView.RootNodes.Add(rootNode);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                }
            }
        }

        public void StartUpdating()
        {
            _timer.Start();
        }

        public void StopUpdating()
        {
            _timer.Stop();
        }

        private void UpdateTimer_Tick(DispatcherQueueTimer sender, object args)
        {
            for (var i = ProcessTreeView.RootNodes.Count - 1; i >= 0; i--)
            {
                var node = ProcessTreeView.RootNodes[i];
                try
                {
                    if (node.Content is not ProcessNodeItem item || item.Process == null || item.Process.HasExited)
                    {
                        ProcessTreeView.RootNodes.RemoveAt(i);
                    }
                    else
                    {
                        for (var j = node.Children.Count - 1; j >= 0; j--)
                        {
                            var childNode = node.Children[j];
                            try
                            {
                                if (childNode.Content is not ProcessNodeItem cItem || cItem.Process == null || cItem.Process.HasExited)
                                    node.Children.RemoveAt(j);
                            }
                            catch
                            {
                                node.Children.RemoveAt(j);
                            }
                        }
                    }
                }
                catch
                {
                    ProcessTreeView.RootNodes.RemoveAt(i);
                }
            }

            if (ProcessTreeView.RootNodes.Count <= 0)
                AllProcessesClosed?.Invoke(this, EventArgs.Empty);
            else
                _timer.Start();
        }

        private void ProcessTreeView_SelectionChanged(TreeView sender, TreeViewSelectionChangedEventArgs args)
        {
            KillButton.IsEnabled = ProcessTreeView.SelectedNode != null;
        }

        private void KillButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProcessTreeView.SelectedNode?.Content is not ProcessNodeItem item) return;
            try { item.Process?.Kill(); }
            catch (Exception ex) { Console.WriteLine(ex); }
        }

        private async void KillAllButton_Click(object sender, RoutedEventArgs e)
        {
            var owner = CustomMessageBox.DefaultOwner;
            if (!await PremadeDialogsWinUI.KillRunningProcessesQuestionAsync(owner))
                return;

            foreach (var node in ProcessTreeView.RootNodes.ToArray())
            {
                if (node.Content is ProcessNodeItem item)
                {
                    try { item.Process?.Kill(false); }
                    catch (Exception ex) { Console.WriteLine(ex); }
                }
            }
        }

        private void IgnoreButton_Click(object sender, RoutedEventArgs e)
        {
            AllProcessesClosed?.Invoke(this, EventArgs.Empty);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            CancelClicked?.Invoke(this, EventArgs.Empty);
        }
    }
}
