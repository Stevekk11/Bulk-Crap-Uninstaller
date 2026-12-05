/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Klocman.Controls
{
    public sealed partial class SearchBox : UserControl
    {
        private IEnumerable<string> _suggestions = Array.Empty<string>();

        public SearchBox()
        {
            InitializeComponent();
        }

        public string PlaceholderText
        {
            get => FilterAutoSuggestBox.PlaceholderText;
            set => FilterAutoSuggestBox.PlaceholderText = value ?? string.Empty;
        }

        public IEnumerable<string> AutoCompleteSuggestions
        {
            get => _suggestions;
            set => _suggestions = value ?? Array.Empty<string>();
        }

        public string[] SearchParts => string.IsNullOrEmpty(SearchString)
            ? Array.Empty<string>()
            : SearchString.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        public string SearchString { get; private set; } = string.Empty;

        public event EventHandler FocusSearchTarget;
        public event EventHandler<SearchEventArgs> SearchTextChanged;

        public void ClearSearchBox()
        {
            FilterAutoSuggestBox.Text = string.Empty;
        }

        public void FocusSearchBox()
        {
            FilterAutoSuggestBox.Focus(Microsoft.UI.Xaml.FocusState.Programmatic);
        }

        public void Search(string searchString)
        {
            FilterAutoSuggestBox.Text = searchString ?? string.Empty;
        }

        private void FilterAutoSuggestBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            var text = sender.Text ?? string.Empty;
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            {
                sender.ItemsSource = string.IsNullOrWhiteSpace(text)
                    ? null
                    : _suggestions
                        .Where(s => s.Contains(text, StringComparison.OrdinalIgnoreCase))
                        .Take(15)
                        .ToList();
            }

            if (!string.Equals(text, SearchString, StringComparison.Ordinal))
            {
                SearchString = text;
                SearchTextChanged?.Invoke(this, new SearchEventArgs(this, SearchString));
            }
        }

        private void FilterAutoSuggestBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            FocusSearchTarget?.Invoke(this, EventArgs.Empty);
        }

        private void FilterAutoSuggestBox_KeyUp(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Escape)
            {
                ClearSearchBox();
                FocusSearchTarget?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
        }

        public sealed class SearchEventArgs : EventArgs
        {
            public SearchEventArgs(SearchBox origin, string searchText)
            {
                Origin = origin;
                SearchText = searchText;
            }

            public SearchBox Origin { get; }
            public string SearchText { get; }
        }
    }
}
