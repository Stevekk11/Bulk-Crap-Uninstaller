/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BulkCrapUninstaller.Properties;
using BulkCrapUninstaller.Views;
using Klocman.Binding.Settings;
using Klocman.Forms.Tools;
using Klocman.Resources;
using Klocman.Tools;
using Microsoft.UI.Xaml;
using UninstallTools;

namespace BulkCrapUninstaller.Functions.Ratings
{
    internal class RatingManagerWrapper
    {
        private readonly UninstallerRatingManager _ratingManager = new(Settings.Default.MiscUserId);
        private readonly SettingBinder<Settings> _settings = Settings.Default.SettingBinder;

        public event EventHandler RatingsUpdated;

        public RatingEntry GetRating(ApplicationUninstallerEntry entry)
        {
            return string.IsNullOrEmpty(entry?.RatingId)
                ? RatingEntry.NotAvailable
                : _ratingManager.GetRating(entry.RatingId);
        }

        public string GetRatingGroupKey(ApplicationUninstallerEntry model)
        {
            if (!_settings.Settings.MiscUserRatings
                || string.IsNullOrEmpty(model?.RatingId)
                || _ratingManager.RemoteRatingCount <= 0)
                return Localisable.NotAvailable;

            var rating = _ratingManager.GetRating(model.RatingId);
            if (rating.MyRating.HasValue)
                return string.Format("Your rating: {0}", RatingEntry.ToRating(rating.MyRating.Value));
            if (rating.AverageRating.HasValue)
                return string.Format("Average rating: {0}", RatingEntry.ToRating(rating.AverageRating.Value));
            return CommonStrings.Unknown;
        }

        public void ProcessGatheredRatings()
        {
            if (_settings.Settings.MiscUserRatings)
            {
                new Thread(() =>
                {
                    try { _ratingManager.UploadRatings(); }
                    catch { }

                    try { _ratingManager.SerializeCache(Program.AssemblyLocation); }
                    catch { FlushRatings(); }
                })
                { IsBackground = false, Name = "ProcessRatingDispose_Thread" }.Start();
            }
            else
            {
                FlushRatings();
            }
        }

        public async Task<bool> RateEntriesAsync(ApplicationUninstallerEntry[] entries, Window owner = null)
        {
            if (!_settings.Settings.MiscUserRatings)
            {
                await MessageBoxes.RatingsDisabledAsync();
                return false;
            }

            if (entries == null || !entries.Any() || entries.All(x => string.IsNullOrEmpty(x.RatingId)))
            {
                await MessageBoxes.RatingUnavailableAsync();
                return false;
            }

            var title = entries.Length == 1
                ? entries[0].DisplayName
                : string.Format(CultureInfo.CurrentCulture, Localisable.RateTitle_Counted, entries.Length);

            var result = await RatingDialog.ShowRateDialogAsync(owner ?? MessageBoxes.DefaultOwner, title);
            if (result == UninstallerRating.Unknown)
                return false;

            foreach (var entry in entries.Where(x => !string.IsNullOrEmpty(x.RatingId)))
                _ratingManager.SetMyRating(entry.RatingId, result);

            RatingsUpdated?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void InitializeRatings()
        {
            if (_settings.Settings.MiscUserRatings)
            {
                new Thread(() =>
                {
                    try
                    {
                        _ratingManager.DeserializeCache(Program.AssemblyLocation);
                    }
                    catch (Exception ex)
                    {
                        FlushRatings();
                        PremadeDialogs.GenericError(ex);
                    }

                    RatingsUpdated?.Invoke(this, EventArgs.Empty);

                    if (_ratingManager.RemoteRatingCount > 0 &&
                        (DateTime.Now - _settings.Settings.MiscRatingCacheDate).Duration() < _settings.Settings._CacheUpdateRate)
                        return;

                    if (!WindowsTools.IsNetworkAvailable())
                        return;

                    try
                    {
                        _ratingManager.FetchRatings();
                        _settings.Settings.MiscRatingCacheDate = DateTime.Now;
                        RatingsUpdated?.Invoke(this, EventArgs.Empty);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(ex);
                    }
                })
                { IsBackground = false, Name = "ProcessRatingInit_Thread" }.Start();
            }
            else
            {
                FlushRatings();
            }
        }

        private void FlushRatings()
        {
            try
            {
                _ratingManager.ClearRatings();
                UninstallerRatingManager.DeleteCache(Program.AssemblyLocation);
            }
            catch
            {
            }

            _settings.Settings.MiscRatingCacheDate = DateTime.MinValue;
        }
    }
}
