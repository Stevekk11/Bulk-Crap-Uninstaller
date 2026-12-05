/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Klocman.Extensions;
using Klocman.Forms.Tools;
using Klocman.WinUI;
using UninstallTools;

namespace BulkCrapUninstaller.Functions.Tools
{
    internal static class ImportExport
    {
        public static async Task CopyToClipboardAsync(IEnumerable<string> inputLines)
        {
            var text = string.Join("\r\n", inputLines.OrderBy(t => t).ToArray());

            if (text.IsNotEmpty())
            {
                try
                {
                    PremadeDialogsWinUI.CopyText(text);
                }
                catch (Exception ex)
                {
                    PremadeDialogs.GenericError(ex);
                }
            }
            else
                await MessageBoxes.NothingToCopyAsync();
        }

        public static Task CopyNamesToClipboardAsync(IEnumerable<ApplicationUninstallerEntry> items)
            => CopyToClipboardAsync(items.Select(z => z.DisplayName));

        public static Task CopyRegKeysToClipboardAsync(IEnumerable<ApplicationUninstallerEntry> items)
            => CopyToClipboardAsync(items.Select(z => z.RegistryPath));

        public static Task CopyUninstallStringsToClipboardAsync(IEnumerable<ApplicationUninstallerEntry> items)
            => CopyToClipboardAsync(items.Select(z => z.UninstallString));

        public static Task CopyGuidsToClipboardAsync(IEnumerable<ApplicationUninstallerEntry> items)
            => CopyToClipboardAsync(items.Select(z => z.BundleProviderKey.ToString("B").ToUpperInvariant()));

        public static Task CopyFullInformationToClipboardAsync(IEnumerable<ApplicationUninstallerEntry> items)
            => CopyToClipboardAsync(items.Select(z => z.ToLongString()));
    }
}
