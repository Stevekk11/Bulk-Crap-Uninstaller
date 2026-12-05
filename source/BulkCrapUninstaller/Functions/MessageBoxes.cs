/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BulkCrapUninstaller.Properties;
using Klocman;
using Klocman.Forms;
using Klocman.Forms.Tools;
using Klocman.Localising;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml;
using UninstallTools;
using Windows.Storage.Pickers;

namespace BulkCrapUninstaller.Functions
{
    internal static class MessageBoxes
    {
        public enum PressedButton
        {
            Cancel,
            Yes,
            No
        }

        public static Window DefaultOwner { get; set; }

        public static Task RatingsDisabledAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_RatingErrorTitle,
                    Localisable.MessageBoxes_RatingsDisabled_Message,
                    string.Empty, CmbIconKind.Warning, Buttons.ButtonOk));

        public static Task RatingUnavailableAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_RatingErrorTitle,
                    Localisable.MessageBoxes_RatingUnavailable_Message,
                    string.Empty, CmbIconKind.Warning, Buttons.ButtonOk));

        internal static Task<CustomMessageBox.PressedButton> AskToSubmitFeedbackAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Submit_feedback,
                    Localisable.MessageBoxes_AskToSubmitFeedback_Message,
                    Localisable.MessageBoxes_AskToSubmitFeedback_Details,
                    CmbIconKind.Question, Buttons.ButtonRate, Buttons.ButtonSubmit, Buttons.ButtonClose));

        internal static async Task<PressedButton> BackupFailedQuestionAsync(string exMessage, Window owner = null)
        {
            var res = await CustomMessageBox.ShowDialogAsync(owner ?? DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Leftover_removal,
                    Localisable.MessageBoxes_BackupFailedQuestion_Message,
                    Localisable.MessageBoxes_BackupFailedQuestion_Details + exMessage,
                    CmbIconKind.Warning, Buttons.ButtonContinue, Buttons.ButtonCancel));
            return res == CustomMessageBox.PressedButton.Middle ? PressedButton.Yes : PressedButton.Cancel;
        }

        internal static async Task<PressedButton> BackupRegistryQuestionAsync(Window owner = null)
        {
            var check = new CmbCheckboxSettings(Localisable.MessageBoxes_RememberChoiceCheckbox)
            { DisableRightButton = true };

            var res = await CustomMessageBox.ShowDialogAsync(owner ?? DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Leftover_removal,
                    Localisable.MessageBoxes_BackupRegistryQuestion_Message,
                    Localisable.MessageBoxes_BackupRegistryQuestion_Details,
                    CmbIconKind.Question, Buttons.ButtonCreate, Buttons.ButtonDontCreate, Buttons.ButtonCancel),
                check);

            switch (res)
            {
                case CustomMessageBox.PressedButton.Left:
                    if (check.Result) Settings.Default.BackupLeftovers = YesNoAsk.Yes;
                    return PressedButton.Yes;
                case CustomMessageBox.PressedButton.Middle:
                    if (check.Result) Settings.Default.BackupLeftovers = YesNoAsk.No;
                    return PressedButton.No;
                default:
                    return PressedButton.Cancel;
            }
        }

        internal static Task CanSelectOnlyOneItemInfoAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_CanSelectOnlyOneItemInfo_Title,
                    Localisable.MessageBoxes_CanSelectOnlyOneItemInfo_Message,
                    Localisable.MessageBoxes_CanSelectOnlyOneItemInfo_Details,
                    CmbIconKind.Warning, Buttons.ButtonOk));

        internal static Task CanWalkAwayInfoAsync(Window owner = null) =>
            CustomMessageBox.ShowDialogAsync(owner ?? DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_CanWalkAwayInfo_Title,
                    Localisable.MessageBoxes_CanWalkAwayInfo_Message,
                    Localisable.MessageBoxes_CanWalkAwayInfo_Details,
                    CmbIconKind.Information, Buttons.ButtonOk));

        internal static async Task<bool> ConfirmLowConfidenceQuestionAsync(Window owner = null) =>
            await CustomMessageBox.ShowDialogAsync(owner ?? DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Junk_Leftover_removal,
                    Localisable.MessageBoxes_ConfirmLowConfidenceQuestion_Message,
                    Localisable.MessageBoxes_ConfirmLowConfidenceQuestion_Details,
                    CmbIconKind.Warning, Buttons.ButtonYes, Buttons.ButtonCancel)) ==
            CustomMessageBox.PressedButton.Middle;

        internal static async Task<bool> DeleteRegKeysConfirmationAsync(string[] affectedKeyNames) =>
            await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_DeleteRegKeysConfirmation_Title,
                    Localisable.MessageBoxes_DeleteRegKeysConfirmation_Message,
                    string.Format(CultureInfo.InvariantCulture, Localisable.MessageBoxes_DeleteRegKeysConfirmation_Details,
                        string.Join("\n", affectedKeyNames)),
                    CmbIconKind.Question, Buttons.ButtonRemove, Buttons.ButtonCancel)) ==
            CustomMessageBox.PressedButton.Middle;

        internal static Task ExportFailedAsync(string exMessage, Window owner = null) =>
            CustomMessageBox.ShowDialogAsync(owner ?? DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_ExportFailed_Title,
                    Localisable.MessageBoxes_ExportFailed_Message,
                    Localisable.MessageBoxes_ExportFailed_Details + Localisable.MessageBoxes_Error_details + exMessage,
                    CmbIconKind.Error, Buttons.ButtonOk));

        internal static string GetSystemRestoreDescription(int count) =>
            string.Format(CultureInfo.InvariantCulture, Localisable.MessageBoxes_GetSystemRestoreDescription, count);

        internal static Task InvalidNewEntryNameAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Rename_uninstaller,
                    Localisable.MessageBoxes_InvalidNewEntryName_Message,
                    string.Format(CultureInfo.InvariantCulture, Localisable.MessageBoxes_InvalidNewEntryName_Details,
                        string.Join(" ", StringTools.InvalidPathChars.Select(x => x.ToString()).ToArray())),
                    CmbIconKind.Warning, Buttons.ButtonOk));

        internal static async Task<bool> LookForJunkQuestionAsync()
        {
            switch (Settings.Default.MessagesRemoveJunk)
            {
                case YesNoAsk.Yes: return true;
                case YesNoAsk.No: return false;
            }

            var check = new CmbCheckboxSettings(Localisable.MessageBoxes_RememberChoiceCheckbox);
            var result = await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Junk_Leftover_removal,
                    Localisable.MessageBoxes_LookForJunkQuestion_Message,
                    Localisable.MessageBoxes_LookForJunkQuestion_Details,
                    CmbIconKind.Question, Buttons.ButtonYes, Buttons.ButtonNo), check);

            if (check.Result)
                Settings.Default.MessagesRemoveJunk = result == CustomMessageBox.PressedButton.Middle
                    ? YesNoAsk.Yes
                    : YesNoAsk.No;

            return result == CustomMessageBox.PressedButton.Middle;
        }

        internal static Task NoJunkFoundInfoAsync()
        {
            if (Settings.Default.MessagesRemoveJunk == YesNoAsk.Yes)
                return Task.CompletedTask;

            return CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Leftover_removal,
                    Localisable.MessageBoxes_NoJunkFoundInfo_Message,
                    Localisable.MessageBoxes_NoJunkFoundInfo_Details,
                    CmbIconKind.Information, Buttons.ButtonOk));
        }

        internal static Task NoNetworkConnectedAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_NoNetworkConnected_Open_online_content,
                    Localisable.MessageBoxes_NoNetworkConnected_Message,
                    Localisable.MessageBoxes_NoNetworkConnected_Details,
                    CmbIconKind.Error, Buttons.ButtonOk));

        internal static Task NothingToCopyAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Copy_to_clipboard,
                    Localisable.MessageBoxes_NothingToCopy_Message,
                    string.Empty, CmbIconKind.Warning, Buttons.ButtonOk));

        internal static Task NoUninstallersSelectedInfoAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_NoUninstallersSelectedInfo_Title,
                    Localisable.MessageBoxes_NoUninstallersSelectedInfo_Message,
                    Localisable.MessageBoxes_NoUninstallersSelectedInfo_Details,
                    CmbIconKind.Warning, Buttons.ButtonOk));

        internal static async Task<bool> OpenDirectoriesMessageBoxAsync(int sourceDirCount)
        {
            if (sourceDirCount <= 0)
            {
                await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                    new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_directories,
                        Localisable.MessageBoxes_OpenDirectories_NoDirsToOpen,
                        string.Empty, CmbIconKind.Information, Buttons.ButtonOk));
                return false;
            }

            if (sourceDirCount == 1) return true;

            return await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_directories,
                    string.Format(CultureInfo.CurrentCulture, Localisable.MessageBoxes_OpenDirectoriesMessageBox_OpenMultiple, sourceDirCount),
                    string.Empty, CmbIconKind.Warning, Buttons.ButtonOk, Buttons.ButtonCancel)) ==
                CustomMessageBox.PressedButton.Middle;
        }

        internal static Task OpenDirectoryErrorAsync(Exception e) =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_directories,
                    Localisable.MessageBoxes_OpenDirectoryError_Message,
                    Localisable.MessageBoxes_Error_details + e.Message, CmbIconKind.Error, Buttons.ButtonOk));

        internal static Task OpenUninstallListErrorAsync(string exMessage) =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_Uninstall_List,
                    Localisable.MessageBoxes_OpenUninstallListError_Message,
                    exMessage, CmbIconKind.Error, Buttons.ButtonClose));

        internal static async Task<PressedButton> OpenUninstallListQuestionAsync()
        {
            var res = await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_Uninstall_List,
                    Localisable.MessageBoxes_OpenUninstallListQuestion_Message,
                    Localisable.MessageBoxes_OpenUninstallListQuestion_Details,
                    CmbIconKind.Question, Buttons.ButtonKeep, Buttons.ButtonClear, Buttons.ButtonCancel));

            return res switch
            {
                CustomMessageBox.PressedButton.Left => PressedButton.Yes,
                CustomMessageBox.PressedButton.Middle => PressedButton.No,
                _ => PressedButton.Cancel
            };
        }

        internal static Task OpenUrlErrorAsync(Exception e) =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_urls,
                    Localisable.MessageBoxes_OpenUrlError_Message,
                    Localisable.MessageBoxes_Error_details + e.Message, CmbIconKind.Error, Buttons.ButtonOk));

        internal static async Task<bool> OpenUrlsMessageBoxAsync(int sourceDirCount)
        {
            if (sourceDirCount <= 0)
            {
                await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                    new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_urls,
                        Localisable.MessageBoxes_OpenUrlsMessageBox_No_URLs_to_open_Title,
                        string.Empty, CmbIconKind.Information, Buttons.ButtonOk));
                return false;
            }

            if (sourceDirCount == 1) return true;

            return await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_urls,
                    string.Format(CultureInfo.CurrentCulture, Localisable.MessageBoxes_OpenUrlsMessageBox_OpenMultiple_Message, sourceDirCount),
                    string.Empty, CmbIconKind.Warning, Buttons.ButtonOk, Buttons.ButtonCancel)) ==
                CustomMessageBox.PressedButton.Middle;
        }

        internal static Task ProtectedItemErrorAsync(string affectedKeyName) =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Modify_protected_items,
                    Localisable.MessageBoxes_ProtectedItemError_Message,
                    string.Format(CultureInfo.InvariantCulture, Localisable.MessageBoxes_ProtectedItemError_Details, affectedKeyName),
                    CmbIconKind.Error, Buttons.ButtonOk));

        internal static async Task<PressedButton> ProtectedItemsWarningQuestionAsync(string[] affectedKeyNames)
        {
            if (!affectedKeyNames.Any()) return PressedButton.Yes;

            var res = await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Modify_protected_items,
                    Localisable.MessageBoxes_ProtectedItemsWarningQuestion_Message,
                    string.Format(CultureInfo.InvariantCulture, Localisable.MessageBoxes_ProtectedItemsWarningQuestion_Details,
                        string.Join("\n", affectedKeyNames)),
                    CmbIconKind.Warning, Buttons.ButtonRemove, Buttons.ButtonCancel));

            return res == CustomMessageBox.PressedButton.Middle ? PressedButton.Yes : PressedButton.Cancel;
        }

        internal static async Task<PressedButton> QuietUninstallersNotAvailableQuestionAsync(string[] nonQuiet)
        {
            if (!Settings.Default.MessagesAskRemoveLoudItems)
                return PressedButton.Yes;

            var check = new CmbCheckboxSettings(Localisable.MessageBoxes_RememberChoiceCheckbox)
            {
                DisableRightButton = true,
                DisableMiddleButton = true
            };
            var result = await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Quiet_uninstall,
                    Localisable.MessageBoxes_QuietUninstallersNotAvailableQuestion_Message,
                    string.Format(CultureInfo.InvariantCulture, Localisable.MessageBoxes_QuietUninstallersNotAvailableQuestion_Details,
                        string.Join("\n", nonQuiet)),
                    CmbIconKind.Question, Buttons.ButtonUseLoud, Buttons.ButtonRemove, Buttons.ButtonCancel), check);

            switch (result)
            {
                case CustomMessageBox.PressedButton.Left:
                    if (check.Result) Settings.Default.MessagesAskRemoveLoudItems = false;
                    return PressedButton.Yes;
                case CustomMessageBox.PressedButton.Middle:
                    return PressedButton.No;
                default:
                    return PressedButton.Cancel;
            }
        }

        internal static async Task<PressedButton> ResetSettingsConfirmationAsync()
        {
            var res = await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Restore_default_settings,
                    Localisable.MessageBoxes_ResetSettingsConfirmation_Message,
                    Localisable.MessageBoxes_ResetSettingsConfirmation_Details,
                    CmbIconKind.Warning, Buttons.ButtonReset, Buttons.ButtonCancel));
            return res == CustomMessageBox.PressedButton.Middle ? PressedButton.Yes : PressedButton.Cancel;
        }

        internal static async Task<bool> RestartNeededForSettingChangeQuestionAsync(Window owner = null) =>
            await CustomMessageBox.ShowDialogAsync(owner ?? DefaultOwner, new CmbBasicSettings(
                Localisable.MessageBoxes_RestartNeededForSettingChangeQuestion_Title,
                Localisable.MessageBoxes_RestartNeededForSettingChangeQuestion_Message,
                Localisable.MessageBoxes_RestartNeededForSettingChangeQuestion_Details,
                CmbIconKind.Question, Buttons.ButtonYes, Buttons.ButtonNo)) ==
            CustomMessageBox.PressedButton.Middle;

        internal static Task SaveUninstallListErrorAsync(string exMessage) =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Save_Uninstall_List,
                    Localisable.MessageBoxes_SaveUninstallListError_Message,
                    exMessage, CmbIconKind.Error, Buttons.ButtonClose));

        internal static Task SearchOnlineErrorAsync(Exception e) =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Search_online,
                    Localisable.MessageBoxes_SearchOnlineError_Message,
                    Localisable.MessageBoxes_Error_details + e.Message, CmbIconKind.Error, Buttons.ButtonOk));

        internal static async Task<PressedButton> SearchOnlineMessageBoxAsync(int sourceDirCount)
        {
            if (sourceDirCount <= 0)
            {
                await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                    new CmbBasicSettings(Localisable.MessageBoxes_Title_Search_online,
                        Localisable.MessageBoxes_SearchOnlineMessageBox_NothingToSearchFor_Message,
                        string.Empty, CmbIconKind.Information, Buttons.ButtonOk));
                return PressedButton.Cancel;
            }

            if (sourceDirCount == 1) return PressedButton.Yes;

            var res = await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Open_directories,
                    string.Format(CultureInfo.CurrentCulture, Localisable.MessageBoxes_OpenDirectoriesMessageBox_OpenMultiple, sourceDirCount),
                    string.Empty, CmbIconKind.Warning, Buttons.ButtonOk, Buttons.ButtonCancel));
            return res == CustomMessageBox.PressedButton.Middle ? PressedButton.Yes : PressedButton.Cancel;
        }

        internal static async Task<bool> SelfUninstallQuestionAsync() =>
            await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_SelfUninstallQuestion_Title,
                    Localisable.MessageBoxes_SelfUninstallQuestion_Message,
                    Localisable.MessageBoxes_SelfUninstallQuestion_Details,
                    CmbIconKind.Question, Buttons.ButtonUninstall, Buttons.ButtonCancel)) ==
            CustomMessageBox.PressedButton.Middle;

        internal static async Task<PressedButton> SysRestoreBeginQuestionAsync()
        {
            switch (Settings.Default.MessagesRestorePoints)
            {
                case YesNoAsk.Yes: return PressedButton.Yes;
                case YesNoAsk.No: return PressedButton.No;
            }

            var check = new CmbCheckboxSettings(Localisable.MessageBoxes_RememberChoiceCheckbox)
            { DisableRightButton = true };

            var res = await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Create_restore_point,
                    Localisable.MessageBoxes_SysRestoreBeginQuestion_Message,
                    Localisable.MessageBoxes_SysRestoreBeginQuestion_Details,
                    CmbIconKind.Question, Buttons.ButtonCreate, Buttons.ButtonDontCreate, Buttons.ButtonCancel),
                check);

            switch (res)
            {
                case CustomMessageBox.PressedButton.Left:
                    if (check.Result) Settings.Default.MessagesRestorePoints = YesNoAsk.Yes;
                    return PressedButton.Yes;
                case CustomMessageBox.PressedButton.Middle:
                    if (check.Result) Settings.Default.MessagesRestorePoints = YesNoAsk.No;
                    return PressedButton.No;
                default:
                    return PressedButton.Cancel;
            }
        }

        internal static async Task<PressedButton> SysRestoreContinueAfterErrorAsync(string exMessage) =>
            await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Create_restore_point,
                    Localisable.MessageBoxes_SysRestoreContinueAfterError_Message,
                    Localisable.MessageBoxes_SysRestoreContinueAfterError_Details +
                    Localisable.MessageBoxes_Error_details + exMessage,
                    CmbIconKind.Warning, Buttons.ButtonContinue, Buttons.ButtonCancel)) ==
            CustomMessageBox.PressedButton.Middle ? PressedButton.Yes : PressedButton.Cancel;

        internal static async Task<CustomMessageBox.PressedButton> TaskSkipCurrentKillTaskQuestionAsync(Window parent) =>
            await CustomMessageBox.ShowDialogAsync(parent,
                new CmbBasicSettings(Localisable.MessageBoxes_TaskSkip_Title,
                    Localisable.MessageBoxes_TaskSkip_Message,
                    Localisable.MessageBoxes_TaskSkip_Details,
                    CmbIconKind.Question, Buttons.ButtonTerminate, Buttons.ButtonSkip, Buttons.ButtonCancel));

        internal static async Task<PressedButton> TaskStopConfirmationAsync(Window ownerWindow) =>
            await CustomMessageBox.ShowDialogAsync(ownerWindow,
                new CmbBasicSettings(Localisable.MessageBoxes_TaskStopConfirmation_Title,
                    Localisable.MessageBoxes_TaskStopConfirmation_Message,
                    Localisable.MessageBoxes_TaskStopConfirmation_Details,
                    CmbIconKind.Question, Buttons.ButtonStop, Buttons.ButtonCancel)) ==
            CustomMessageBox.PressedButton.Middle ? PressedButton.Yes : PressedButton.Cancel;

        internal static void UninstallAlreadyRunning()
        {
            PremadeDialogs.GenericError(new PremadeDialogs.NotSendableException(Localisable.MessageBoxes_UninstallAlreadyRunning_Message));
        }

        internal static Task UninstallMsiGuidMissingAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_UninstallMsiGuidMissing_Title,
                    Localisable.MessageBoxes_UninstallMsiGuidMissing_Message,
                    Localisable.MessageBoxes_UninstallMsiGuidMissing_Details, CmbIconKind.Warning, Buttons.ButtonOk));

        internal static Task ModifyCommandMissingAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_ModifyCommandMissing_Title,
                    Localisable.MessageBoxes_ModifyCommandMissing_Message,
                    Localisable.MessageBoxes_ModifyCommandMissing_Details, CmbIconKind.Warning, Buttons.ButtonOk));

        internal static async Task<bool> UpdateAskToDownloadAsync(Version latestVersion)
        {
            if (latestVersion == null) throw new ArgumentNullException(nameof(latestVersion));
            return await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Search_for_updates,
                    string.Format(CultureInfo.CurrentCulture, Localisable.MessageBoxes_UpdateAskToDownload_Message, latestVersion),
                    "Do you want to open the download page to get the latest version of BCUninstaller?",
                    CmbIconKind.Information, Buttons.ButtonYes, Buttons.ButtonNo)) ==
                CustomMessageBox.PressedButton.Middle;
        }

        internal static Task UpdateFailedAsync(string errorMessage) =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Search_for_updates,
                    Localisable.MessageBoxes_UpdateFailed_Message,
                    Localisable.MessageBoxes_UpdateFailed_Details + Localisable.MessageBoxes_Error_details + errorMessage,
                    CmbIconKind.Error, Buttons.ButtonClose));

        internal static Task UpdateUptodateAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_Title_Search_for_updates,
                    Localisable.MessageBoxes_UpdateUptodate_Message,
                    Localisable.MessageBoxes_UpdateUptodate_Details,
                    CmbIconKind.Information, Buttons.ButtonClose));

        internal static Task ForceRunUninstallFailedErrorAsync(Window owner, IEnumerable<string> failed) =>
            CustomMessageBox.ShowDialogAsync(owner ?? DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_ForceRunUninstallFailedError_Title,
                    Localisable.MessageBoxes_ForceRunUninstallFailedError_Header,
                    string.Format(CultureInfo.InvariantCulture, Localisable.MessageBoxes_ForceRunUninstallFailedError_Message,
                        string.Join("\n", failed.ToArray())),
                    CmbIconKind.Error, Buttons.ButtonClose));

        public static void DisplayHelp()
        {
            var path = GetBundledFilePath(Resources.HelpFilename);
            if (path != null) PremadeDialogs.StartProcessSafely(path);
        }

        public static void DisplayLicense()
        {
            var path = GetBundledFilePath(Resources.LicenceFilename);
            if (path != null) PremadeDialogs.StartProcessSafely(path);
        }

        public static void DisplayPrivacyPolicy()
        {
            var path = GetBundledFilePath(Resources.PrivacyPolicyFilename);
            if (path != null) PremadeDialogs.StartProcessSafely(path);
        }

        public static string GetBundledFilePath(string filename)
        {
            var path = Path.Combine(Program.AssemblyLocation.FullName, filename);
            if (!File.Exists(path))
            {
                path = Path.Combine(Program.AssemblyLocation.FullName, "..", filename);
                if (!File.Exists(path))
                {
                    PremadeDialogs.GenericError("File not found", "Could not find file " + filename);
                    path = null;
                }
            }

            return path;
        }

        public static async Task<bool> AskToRetryFailedQuietAsLoudAsync(Window owner, IEnumerable<string> failedNames) =>
            await CustomMessageBox.ShowDialogAsync(owner ?? DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_AskToRetryFailedQuietAsLoud_Title,
                    Localisable.MessageBoxes_AskToRetryFailedQuietAsLoud_Header,
                    string.Format(CultureInfo.InvariantCulture, "{0}\n\n{1}", Localisable.MessageBoxes_AskToRetryFailedQuietAsLoud_Details,
                        string.Join("\n", failedNames.OrderBy(x => x).ToArray())),
                    CmbIconKind.Question, Buttons.ButtonYes, Buttons.ButtonNo)) ==
            CustomMessageBox.PressedButton.Middle;

        public static Task UninstallFromDirectoryNothingFoundAsync() =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_UninstallFromDirectory_Title,
                    Localisable.MessageBoxes_UninstallFromDirectoryNothingFound_Message,
                    Localisable.MessageBoxes_UninstallFromDirectoryNothingFound_Details,
                    CmbIconKind.Information, Buttons.ButtonOk));

        public static async Task<bool> UninstallFromDirectoryUninstallerFoundAsync(string displayName, string uninstallString) =>
            await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_UninstallFromDirectory_Title,
                    string.Format(Localisable.MessageBoxes_UninstallFromDirectoryUninstallerFound_Message, displayName),
                    Localisable.MessageBoxes_UninstallFromDirectoryUninstallerFound_Details + "\n\n" + uninstallString,
                    CmbIconKind.Information, Buttons.ButtonUninstall, Buttons.ButtonSkip)) ==
            CustomMessageBox.PressedButton.Middle;

        public static async Task<PressedButton> AskToSaveUninstallListAsync()
        {
            var res = await CustomMessageBox.ShowDialogAsync(DefaultOwner,
                new CmbBasicSettings(Localisable.MessageBoxes_AskToSaveUninstallList_Title,
                    Localisable.MessageBoxes_AskToSaveUninstallList_Message,
                    Localisable.MessageBoxes_AskToSaveUninstallList_Details,
                    CmbIconKind.Question, Buttons.ButtonYes, Buttons.ButtonNo, Buttons.ButtonCancel));

            return res switch
            {
                CustomMessageBox.PressedButton.Left => PressedButton.Yes,
                CustomMessageBox.PressedButton.Middle => PressedButton.No,
                _ => PressedButton.Cancel
            };
        }

        public static async Task<string> SelectFolderAsync(string title, Window owner = null)
        {
            try
            {
                var picker = new FolderPicker();
                picker.FileTypeFilter.Add("*");
                WinUIWindowExtensions.InitializePicker(picker, owner ?? DefaultOwner);
                var folder = await picker.PickSingleFolderAsync();
                return folder?.Path;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                return null;
            }
        }

        public static Task CantRenameUninstallerKindAsync(string displayName, UninstallerType uninstallerKind) =>
            CustomMessageBox.ShowDialogAsync(DefaultOwner, new CmbBasicSettings(Localisable.MessageBoxes_Title_Rename_uninstaller,
                string.Format(Localisable.MessageBoxes_CantRenameUninstallerKind_Title, displayName),
                string.Format(Localisable.MessageBoxes_CantRenameUninstallerKind_Details, uninstallerKind.GetLocalisedName()),
                CmbIconKind.Error, Buttons.ButtonOk));
    }
}
