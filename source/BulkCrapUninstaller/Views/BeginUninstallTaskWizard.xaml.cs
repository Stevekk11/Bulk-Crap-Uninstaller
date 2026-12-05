/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BulkCrapUninstaller.Functions;
using BulkCrapUninstaller.Properties;
using BulkCrapUninstaller.Views.Controls;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using UninstallTools;
using UninstallTools.Factory;
using UninstallTools.Uninstaller;

namespace BulkCrapUninstaller.Views
{
    public sealed partial class BeginUninstallTaskWizard : Window
    {
        private readonly TaskCompletionSource<IReadOnlyList<BulkUninstallEntry>> _tcs = new();
        private ICollection<ApplicationUninstallerEntry> _selectedUninstallers;
        private ICollection<ApplicationUninstallerEntry> _otherUninstallers;
        private bool _quiet;
        private bool _anyRelatedUninstallers;
        private int _stepIndex;

        public BeginUninstallTaskWizard()
        {
            InitializeComponent();
            var appWin = this.GetAppWindow();
            appWin?.Resize(new Windows.Graphics.SizeInt32(760, 560));
            this.SetWindowIconFromEntryExe();

            LoadOptionValues();

            ProcessWaiter.ShowIgnoreAndCancel = false;
            ProcessWaiter.CancelClicked += (_, _) => CancelAndClose();
            Closed += (_, _) =>
            {
                ProcessWaiter.StopUpdating();
                _tcs.TrySetResult(null);
            };
        }

        public static Task<IReadOnlyList<BulkUninstallEntry>> ShowWizardAsync(
            Window owner,
            ICollection<ApplicationUninstallerEntry> selectedUninstallers,
            ICollection<ApplicationUninstallerEntry> allUninstallers,
            bool quiet)
        {
            var wizard = new BeginUninstallTaskWizard();
            wizard.Initialize(selectedUninstallers, allUninstallers, quiet);
            if (owner != null)
                wizard.CenterOnWindow(owner);
            wizard.Activate();
            return wizard._tcs.Task;
        }

        private void Initialize(
            ICollection<ApplicationUninstallerEntry> selectedUninstallers,
            ICollection<ApplicationUninstallerEntry> allUninstallers,
            bool quiet)
        {
            _quiet = quiet;
            _selectedUninstallers = selectedUninstallers ?? Array.Empty<ApplicationUninstallerEntry>();
            _otherUninstallers = (allUninstallers ?? Array.Empty<ApplicationUninstallerEntry>())
                .Except(_selectedUninstallers)
                .Where(x => !x.SystemComponent && !x.IsProtected)
                .ToList();

            var relatedUninstallers = _otherUninstallers
                .Select(x => new
                {
                    Entry = x,
                    Related = _selectedUninstallers.Where(y => ApplicationEntryTools.AreEntriesRelated(x, y, -3)).ToList()
                })
                .Where(x => x.Related.Count > 0)
                .ToList();

            RelatedAdder.SetRelatedApps(relatedUninstallers
                .Select(x => new RelatedApplicationEntry(x.Entry, x.Related)));

            _anyRelatedUninstallers = relatedUninstallers.Count > 0;
            _stepIndex = _anyRelatedUninstallers ? 0 : 1;
            ShowStep(_stepIndex);
        }

        private void LoadOptionValues()
        {
            var s = Settings.Default;
            QuietAutomatizationCheckBox.IsChecked = s.QuietAutomatization;
            QuietRetryFailedCheckBox.IsChecked = s.QuietRetryFailedOnce;
            AutoKillStuckCheckBox.IsChecked = s.QuietAutoKillStuck;
            IntelligentSortingCheckBox.IsChecked = s.AdvancedIntelligentUninstallerSorting;
            PreventShutdownCheckBox.IsChecked = s.UninstallPreventShutdown;
            ConcurrencyCheckBox.IsChecked = s.UninstallConcurrency;
            MaxConcurrentNumberBox.Value = s.UninstallConcurrentMaxCount;
            MaxConcurrentNumberBox.IsEnabled = s.UninstallConcurrency;
            OneLoudLimitCheckBox.IsChecked = s.UninstallConcurrentOneLoud;
            OneLoudLimitCheckBox.IsEnabled = s.UninstallConcurrency;
            DisableProtectionCheckBox.IsChecked = s.AdvancedDisableProtection;
            SimulateCheckBox.IsChecked = s.AdvancedSimulate;
        }

        private void SaveOptionValues()
        {
            var s = Settings.Default;
            s.QuietAutomatization = QuietAutomatizationCheckBox.IsChecked == true;
            s.QuietRetryFailedOnce = QuietRetryFailedCheckBox.IsChecked == true;
            s.QuietAutoKillStuck = AutoKillStuckCheckBox.IsChecked == true;
            s.AdvancedIntelligentUninstallerSorting = IntelligentSortingCheckBox.IsChecked == true;
            s.UninstallPreventShutdown = PreventShutdownCheckBox.IsChecked == true;
            s.UninstallConcurrency = ConcurrencyCheckBox.IsChecked == true;
            if (!double.IsNaN(MaxConcurrentNumberBox.Value))
                s.UninstallConcurrentMaxCount = Math.Clamp((int)MaxConcurrentNumberBox.Value, 1, 16);
            s.UninstallConcurrentOneLoud = OneLoudLimitCheckBox.IsChecked == true;
            s.AdvancedDisableProtection = DisableProtectionCheckBox.IsChecked == true;
            s.AdvancedSimulate = SimulateCheckBox.IsChecked == true;
        }

        private IList<ApplicationUninstallerEntry> GetCombinedTargets()
        {
            var results = _selectedUninstallers.ToList();
            if (_anyRelatedUninstallers)
            {
                results.AddRange(RelatedAdder.GetResults());
            }
            return results;
        }

        private void ShowStep(int index)
        {
            _stepIndex = index;
            ProcessWaiter.StopUpdating();

            RelatedAdder.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            OptionsPanel.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            ProcessesPanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
            ConfirmationControl.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;

            BackButton.IsEnabled = index > (_anyRelatedUninstallers ? 0 : 1);
            NextButton.Content = index == 3 ? "Begin Uninstallation" : "Next";

            switch (index)
            {
                case 0:
                    StepTitleTextBlock.Text = "Related Applications Found";
                    StepSubtitleTextBlock.Text = "Check any related applications you also want to uninstall with your selection.";
                    break;
                case 1:
                    StepTitleTextBlock.Text = "Uninstallation Settings";
                    StepSubtitleTextBlock.Text = "Configure how the selected applications should be uninstalled.";
                    break;
                case 2:
                    StepTitleTextBlock.Text = "Close Running Processes";
                    StepSubtitleTextBlock.Text = "Ensure related programs are closed before continuing.";
                    var pids = AppUninstaller.GetRelatedProcessIds(GetCombinedTargets(), false);
                    if (pids.Length == 0)
                    {
                        ShowStep(3);
                        return;
                    }
                    ProcessWaiter.Initialize(pids, true);
                    ProcessWaiter.StartUpdating();
                    if (!ProcessWaiter.ProcessesStillRunning)
                    {
                        ShowStep(3);
                        return;
                    }
                    break;
                case 3:
                    StepTitleTextBlock.Text = "Confirm Uninstall Task";
                    StepSubtitleTextBlock.Text = "Review the final list of applications, execution order, and quiet mode flags.";
                    PopulateConfirmation();
                    break;
            }
        }

        private void PopulateConfirmation()
        {
            SaveOptionValues();
            var entries = GetCombinedTargets()
                .Select(x => new BulkUninstallEntry(x, _quiet && x.QuietUninstallPossible, UninstallStatus.Waiting))
                .ToList();

            var ordered = Settings.Default.AdvancedIntelligentUninstallerSorting
                ? AppUninstaller.SortIntelligently(entries).ToList()
                : entries;

            ConfirmationControl.SetRelatedApps(ordered);
        }

        private void Concurrency_Changed(object sender, RoutedEventArgs e)
        {
            var enabled = ConcurrencyCheckBox.IsChecked == true;
            if (MaxConcurrentNumberBox != null) MaxConcurrentNumberBox.IsEnabled = enabled;
            if (OneLoudLimitCheckBox != null) OneLoudLimitCheckBox.IsEnabled = enabled;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            var target = _stepIndex - 1;
            if (target == 2)
                target = 1; // Do not get stuck auto-skipping processes backwards
            if (target >= (_anyRelatedUninstallers ? 0 : 1))
                ShowStep(target);
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            if (_stepIndex < 3)
            {
                if (_stepIndex == 1)
                    SaveOptionValues();
                ShowStep(_stepIndex + 1);
            }
            else
            {
                SaveOptionValues();
                var result = ConfirmationControl.GetResults().ToList();
                _tcs.TrySetResult(result);
                Close();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => CancelAndClose();

        private void CancelAndClose()
        {
            _tcs.TrySetResult(null);
            Close();
        }
    }
}
