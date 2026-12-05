/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Klocman.Extensions;
using Klocman.Tools;
using Klocman.WinUI;
using Microsoft.UI.Xaml.Media;

namespace UninstallTools.Controls
{
    public sealed class UninstallerIconCache
    {
        private const string ApplicationIconKey = "applicationIcon";
        private const string InvalidIconKey = "invalidIcon";
        private const string MsiexecIconKey = "msiexecIcon";
        private const string UpdateIconKey = "updateIcon";
        private const string WindowsIconKey = "OperatingSystem";

        private readonly ConcurrentDictionary<string, ImageSource> _cache = new(StringComparer.Ordinal);
        private bool _defaultsInitialized;

        public async Task InitializeDefaultsAsync()
        {
            if (_defaultsInitialized) return;
            _defaultsInitialized = true;

            var sysPath = Environment.GetFolderPath(Environment.SpecialFolder.System);
            var msiBytes = UninstallToolsGlobalConfig.TryExtractAssociatedIconBytes(Path.Combine(sysPath, "msiexec.exe"));

            await LoadDefaultAsync(ApplicationIconKey, IconTools.GetSystemIconBytes(IconTools.IdiApplication));
            await LoadDefaultAsync(InvalidIconKey, IconTools.GetSystemIconBytes(IconTools.IdiExclamation));
            await LoadDefaultAsync(WindowsIconKey, IconTools.GetSystemIconBytes(IconTools.IdiShield));
            await LoadDefaultAsync(UpdateIconKey, IconTools.GetSystemIconBytes(IconTools.IdiShield));
            await LoadDefaultAsync(MsiexecIconKey, msiBytes ?? IconTools.GetSystemIconBytes(IconTools.IdiApplication));
        }

        private async Task LoadDefaultAsync(string key, byte[] bytes)
        {
            var img = await WinUIWindowExtensions.LoadImageFromBytesAsync(bytes);
            if (img != null)
                _cache[key] = img;
        }

        public async Task PopulateCacheAsync(IEnumerable<ApplicationUninstallerEntry> entries)
        {
            await InitializeDefaultsAsync();
            if (entries == null) return;

            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.DisplayName) || _cache.ContainsKey(entry.DisplayName))
                    continue;

                var bytes = entry.GetIconBytes();
                if (bytes != null && bytes.Length > 0)
                {
                    var img = await WinUIWindowExtensions.LoadImageFromBytesAsync(bytes);
                    if (img != null)
                        _cache[entry.DisplayName] = img;
                }
            }
        }

        public ImageSource GetIconForEntry(ApplicationUninstallerEntry entry)
        {
            if (entry == null)
                return _cache.GetValueOrDefault(ApplicationIconKey);

            if (!string.IsNullOrEmpty(entry.DisplayName) && _cache.TryGetValue(entry.DisplayName, out var exact))
                return exact;

            if (entry.ParentKeyName.IsNotEmpty())
            {
                if (entry.ParentKeyName.Equals(WindowsIconKey, StringComparison.Ordinal) &&
                    _cache.TryGetValue(WindowsIconKey, out var win))
                    return win;

                if (_cache.TryGetValue(entry.ParentKeyName, out var parent))
                    return parent;
            }

            if (entry.IsUpdate || entry.UninstallerKind == UninstallerType.WindowsFeature)
                return _cache.GetValueOrDefault(UpdateIconKey);

            if (entry.UninstallerKind == UninstallerType.Msiexec || entry.UninstallerKind == UninstallerType.SdbInst)
                return _cache.GetValueOrDefault(MsiexecIconKey);

            return _cache.GetValueOrDefault(entry.IsValid ? ApplicationIconKey : InvalidIconKey);
        }

        public void ClearCustomIcons()
        {
            foreach (var key in _cache.Keys)
            {
                if (key is not (ApplicationIconKey or InvalidIconKey or MsiexecIconKey or UpdateIconKey or WindowsIconKey))
                    _cache.TryRemove(key, out _);
            }
        }
    }
}
