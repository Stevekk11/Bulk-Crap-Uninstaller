/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;

namespace Klocman.Forms
{
    public enum CmbIconKind
    {
        None,
        Information,
        Warning,
        Error,
        Question,
        Shield,
        Application
    }

    public class CmbBasicSettings
    {
        public CmbBasicSettings(string title, string largeHeading, string smallExplanation, CmbIconKind iconKind,
            string rightButton)
            : this(title, largeHeading, smallExplanation, iconKind, null, null, rightButton)
        {
        }

        public CmbBasicSettings(string title, string largeHeading, string smallExplanation, CmbIconKind iconKind,
            string middleButton, string rightButton)
            : this(title, largeHeading, smallExplanation, iconKind, null, middleButton, rightButton)
        {
        }

        public CmbBasicSettings(string title, string largeHeading, string smallExplanation, CmbIconKind iconKind,
            string leftButton, string middleButton, string rightButton)
        {
            Title = title ?? string.Empty;
            LargeHeading = largeHeading ?? string.Empty;
            SmallExplanation = smallExplanation ?? string.Empty;
            IconKind = iconKind;
            LeftButton = leftButton;
            MiddleButton = middleButton;
            RightButton = rightButton ?? throw new ArgumentNullException(nameof(rightButton));
        }

        public string Title { get; }
        public string LargeHeading { get; }
        public string SmallExplanation { get; }
        public CmbIconKind IconKind { get; }
        public byte[] CustomIconBytes { get; set; }
        public string LeftButton { get; }
        public string MiddleButton { get; }
        public string RightButton { get; }
    }

    public class CmbCheckboxSettings
    {
        public CmbCheckboxSettings(string text = null)
        {
            Text = text;
        }

        public string Text { get; }
        public bool InitialState { get; set; }
        public bool Result { get; set; }
        public bool DisableRightButton { get; set; }
        public bool DisableMiddleButton { get; set; }
        public bool DisableLeftButton { get; set; }
    }

    public class CmbHyperlinkSettings
    {
        public CmbHyperlinkSettings(string text, Action onClicked)
        {
            Text = text;
            OnClicked = onClicked;
        }

        public string Text { get; }
        public Action OnClicked { get; }
    }
}
