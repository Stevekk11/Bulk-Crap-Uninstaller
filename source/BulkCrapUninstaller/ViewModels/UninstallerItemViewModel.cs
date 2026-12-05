using System;
using System.ComponentModel;
using System.Globalization;
using BulkCrapUninstaller.Functions.ApplicationList;
using BulkCrapUninstaller.Functions.Ratings;
using BulkCrapUninstaller.Properties;
using Klocman.Extensions;
using Klocman.IO;
using Klocman.Localising;
using Klocman.Resources;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using UninstallTools;
using UninstallTools.Controls;
using Windows.UI;

namespace BulkCrapUninstaller.ViewModels
{
    public sealed class UninstallerItemViewModel : INotifyPropertyChanged
    {
        private readonly RatingManagerWrapper _ratingManager;
        private readonly UninstallerIconCache _iconCache;
        private bool _isChecked;
        private ImageSource _icon;

        internal UninstallerItemViewModel(ApplicationUninstallerEntry entry, RatingManagerWrapper ratingManager, UninstallerIconCache iconCache)
        {
            Entry = entry ?? throw new ArgumentNullException(nameof(entry));
            _ratingManager = ratingManager;
            _iconCache = iconCache;
            _icon = _iconCache?.GetIconForEntry(entry);
        }

        public ApplicationUninstallerEntry Entry { get; }

        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked == value) return;
                _isChecked = value;
                OnPropertyChanged(nameof(IsChecked));
            }
        }

        public ImageSource Icon
        {
            get => _icon;
            private set
            {
                if (ReferenceEquals(_icon, value)) return;
                _icon = value;
                OnPropertyChanged(nameof(Icon));
            }
        }

        public string DisplayName => Entry.DisplayName ?? string.Empty;
        public string CustomNote => Entry.CustomNote ?? string.Empty;
        public string Publisher => Entry.Publisher ?? string.Empty;
        public string Certificate => ApplicationListConstants.GetApplicationCertificateText(Entry);
        public string DisplayVersion => Entry.DisplayVersion ?? string.Empty;
        public string InstallDate
        {
            get
            {
                var d = Entry.InstallDate.Date;
                try
                {
                    return d.IsDefault() ? Localisable.Empty : d.ToShortDateString();
                }
                catch (SystemException)
                {
                    return Localisable.NotAvailable;
                }
            }
        }
        public string SizeText => ListViewDelegates.AspectToStringConverter(Entry.EstimatedSize.GetKbSize());
        public long SizeKb => Entry.EstimatedSize.GetKbSize();
        public string Startup => (Entry.HasStartups as bool?).ToYesNo();
        public string Is64Bit => Entry.Is64Bit.GetLocalisedName();
        public string UninstallString => ListViewDelegates.ColumnUninstallStringGetter(Entry)?.ToString() ?? string.Empty;
        public string About => Entry.AboutUrl ?? string.Empty;
        public bool HasAboutUri => Entry.GetAboutUri() != null;
        public string InstallSource => Entry.InstallSource ?? string.Empty;
        public string InstallLocation => Entry.InstallLocation ?? string.Empty;
        public string UninstallerKind => Entry.UninstallerKind.GetLocalisedName();
        public string SystemComponent => (Entry.SystemComponent as bool?).ToYesNo();
        public string IsProtected => (Entry.IsProtected as bool?).ToYesNo();
        public string Integrity
        {
            get
            {
                var val = ApplicationListConstants.GetApplicationIntegrityText(Entry);
                return val is string[] arr ? string.Join(", ", arr) : val?.ToString() ?? string.Empty;
            }
        }
        public string RegistryKeyName => Entry.RegistryKeyName ?? string.Empty;
        public string Guid => ListViewDelegates.ColumnGuidAspectGetter(Entry)?.ToString() ?? string.Empty;
        public string QuietUninstallString => ListViewDelegates.ColumnQuietUninstallStringGetter(Entry)?.ToString() ?? string.Empty;

        public RatingEntry Rating => _ratingManager?.GetRating(Entry) ?? RatingEntry.NotAvailable;

        public bool ShowRatingStars => Rating.AverageRating.HasValue || Rating.MyRating.HasValue;

        public string RatingFallbackText
        {
            get
            {
                var r = Rating;
                if (r.Equals(RatingEntry.NotAvailable)) return Localisable.NotAvailable;
                if (r.AverageRating.HasValue || r.MyRating.HasValue) return string.Empty;
                return CommonStrings.Unknown;
            }
        }

        public string RatingStarsGlyphs
        {
            get
            {
                var r = Rating;
                if (!r.AverageRating.HasValue && !r.MyRating.HasValue) return string.Empty;
                var val = (float)(r.MyRating ?? r.AverageRating);
                var count = val <= -8 ? 1 : val <= 0 ? 2 : val < 8 ? 3 : 4;
                return new string('★', count);
            }
        }

        public Brush RatingStarsBrush
        {
            get
            {
                var r = Rating;
                if (!r.AverageRating.HasValue && !r.MyRating.HasValue)
                    return new SolidColorBrush(Colors.Gray);

                if (r.MyRating.HasValue || Settings.Default.MiscColorblind)
                    return new SolidColorBrush(Colors.Goldenrod);

                var val = (float)(r.MyRating ?? r.AverageRating);
                if (val <= -8) return new SolidColorBrush(Colors.IndianRed);
                if (val <= 0) return new SolidColorBrush(Colors.DarkOrange);
                if (val < 8) return new SolidColorBrush(Colors.Goldenrod);
                return new SolidColorBrush(Colors.SeaGreen);
            }
        }

        public Brush RowBackground
        {
            get
            {
                var c = ApplicationListConstants.GetApplicationBackColor(Entry);
                if (c.IsEmpty)
                    return new SolidColorBrush(Colors.Transparent);

                var isDark = Application.Current?.RequestedTheme == ApplicationTheme.Dark;
                var alpha = isDark ? (byte)64 : c.A;
                return new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
            }
        }

        public string GetSortKeyOrText(UninstallerColumnId columnId) => columnId switch
        {
            UninstallerColumnId.DisplayName => DisplayName,
            UninstallerColumnId.CustomNote => CustomNote,
            UninstallerColumnId.Publisher => Publisher,
            UninstallerColumnId.Certificate => Certificate,
            UninstallerColumnId.Rating => Rating.MyRating?.ToString("D4", CultureInfo.InvariantCulture) ?? Rating.AverageRating?.ToString("D4", CultureInfo.InvariantCulture) ?? "",
            UninstallerColumnId.DisplayVersion => DisplayVersion,
            UninstallerColumnId.InstallDate => Entry.InstallDate.Date.ToString("O", CultureInfo.InvariantCulture),
            UninstallerColumnId.Size => SizeKb.ToString("D16", CultureInfo.InvariantCulture),
            UninstallerColumnId.Startup => Startup,
            UninstallerColumnId.Is64Bit => Is64Bit,
            UninstallerColumnId.UninstallString => UninstallString,
            UninstallerColumnId.About => About,
            UninstallerColumnId.InstallSource => InstallSource,
            UninstallerColumnId.InstallLocation => InstallLocation,
            UninstallerColumnId.UninstallerKind => UninstallerKind,
            UninstallerColumnId.SystemComponent => SystemComponent,
            UninstallerColumnId.IsProtected => IsProtected,
            UninstallerColumnId.Integrity => Integrity,
            UninstallerColumnId.RegistryKeyName => RegistryKeyName,
            UninstallerColumnId.Guid => Guid,
            UninstallerColumnId.QuietUninstallString => QuietUninstallString,
            _ => DisplayName
        };

        public object GetRawSortValue(UninstallerColumnId columnId) => columnId switch
        {
            UninstallerColumnId.Size => SizeKb,
            UninstallerColumnId.InstallDate => Entry.InstallDate.Date,
            UninstallerColumnId.Rating => Rating.MyRating ?? Rating.AverageRating ?? int.MinValue,
            UninstallerColumnId.SystemComponent => Entry.SystemComponent,
            UninstallerColumnId.IsProtected => Entry.IsProtected,
            UninstallerColumnId.Startup => Entry.HasStartups,
            _ => GetSortKeyOrText(columnId)
        };

        public string GetGroupKey(UninstallerColumnId columnId)
        {
            switch (columnId)
            {
                case UninstallerColumnId.DisplayName:
                    return ListViewDelegates.GetFirstCharGroupKeyGetter(Entry)?.ToString() ?? Localisable.Empty;
                case UninstallerColumnId.Publisher:
                    return ListViewDelegates.ColumnPublisherGroupKeyGetter(Entry)?.ToString() ?? CommonStrings.Unknown;
                case UninstallerColumnId.DisplayVersion:
                    return ListViewDelegates.DisplayVersionGroupKeyGetter(Entry)?.ToString() ?? Localisable.Empty;
                case UninstallerColumnId.UninstallString:
                    return ListViewDelegates.ColumnUninstallStringGroupKeyGetter(Entry)?.ToString() ?? Localisable.Empty;
                case UninstallerColumnId.QuietUninstallString:
                    return ListViewDelegates.ColumnQuietUninstallStringGroupKeyGetter(Entry)?.ToString() ?? Localisable.Empty;
                case UninstallerColumnId.Guid:
                    return ListViewDelegates.ColumnGuidGroupKeyGetter(Entry)?.ToString() ?? Localisable.GuidMissing;
                case UninstallerColumnId.InstallLocation:
                    return ListViewDelegates.ColumnInstallLocationGroupKeyGetter(Entry)?.ToString() ?? Localisable.Empty;
                case UninstallerColumnId.InstallSource:
                    return ListViewDelegates.ColumnInstallSourceGroupKeyGetter(Entry)?.ToString() ?? Localisable.Empty;
                case UninstallerColumnId.Size:
                    var kb = ListViewDelegates.ColumnSizeGroupKeyGetter(Entry) as long? ?? 0;
                    return kb > 0 ? FileSize.GetUnitName(kb) : CommonStrings.Unknown;
                case UninstallerColumnId.About:
                    return Entry.GetAboutUri()?.Host ?? Localisable.Empty;
                case UninstallerColumnId.Rating:
                    return _ratingManager?.GetRatingGroupKey(Entry) ?? Localisable.NotAvailable;
                case UninstallerColumnId.InstallDate:
                    return InstallDate;
                default:
                    var v = GetSortKeyOrText(columnId);
                    return string.IsNullOrEmpty(v) ? Localisable.Empty : v;
            }
        }

        public void Refresh()
        {
            Icon = _iconCache?.GetIconForEntry(Entry);
            OnPropertyChanged(string.Empty);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
