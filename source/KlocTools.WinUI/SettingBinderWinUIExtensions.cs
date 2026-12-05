/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Configuration;
using System.Linq.Expressions;
using Klocman.Binding.Settings;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Klocman.WinUI
{
    public static class SettingBinderWinUIExtensions
    {
        public static void BindControl<TSettingClass>(this SettingBinder<TSettingClass> binder,
            ToggleMenuFlyoutItem sourceControl, Expression<Func<TSettingClass, bool>> targetSetting, object tag)
            where TSettingClass : ApplicationSettingsBase
        {
            binder.Bind(
                x => sourceControl.IsChecked = x,
                () => sourceControl.IsChecked,
                eh => sourceControl.Click += (s, e) => eh(s, EventArgs.Empty),
                eh => { },
                targetSetting,
                tag);
        }

        public static void BindControl<TSettingClass>(this SettingBinder<TSettingClass> binder,
            AppBarToggleButton sourceControl, Expression<Func<TSettingClass, bool>> targetSetting, object tag)
            where TSettingClass : ApplicationSettingsBase
        {
            RoutedEventHandler handler = null;
            binder.Bind(
                x => sourceControl.IsChecked = x,
                () => sourceControl.IsChecked == true,
                eh =>
                {
                    handler = (s, e) => eh(s, EventArgs.Empty);
                    sourceControl.Checked += handler;
                    sourceControl.Unchecked += handler;
                },
                eh =>
                {
                    if (handler != null)
                    {
                        sourceControl.Checked -= handler;
                        sourceControl.Unchecked -= handler;
                    }
                },
                targetSetting,
                tag);
        }

        public static void BindControl<TSettingClass>(this SettingBinder<TSettingClass> binder,
            ToggleButton sourceControl, Expression<Func<TSettingClass, bool>> targetSetting, object tag)
            where TSettingClass : ApplicationSettingsBase
        {
            RoutedEventHandler handler = null;
            binder.Bind(
                x => sourceControl.IsChecked = x,
                () => sourceControl.IsChecked == true,
                eh =>
                {
                    handler = (s, e) => eh(s, EventArgs.Empty);
                    sourceControl.Checked += handler;
                    sourceControl.Unchecked += handler;
                },
                eh =>
                {
                    if (handler != null)
                    {
                        sourceControl.Checked -= handler;
                        sourceControl.Unchecked -= handler;
                    }
                },
                targetSetting,
                tag);
        }

        public static void BindControl<TSettingClass>(this SettingBinder<TSettingClass> binder,
            ToggleSwitch sourceControl, Expression<Func<TSettingClass, bool>> targetSetting, object tag)
            where TSettingClass : ApplicationSettingsBase
        {
            RoutedEventHandler handler = null;
            binder.Bind(
                x => sourceControl.IsOn = x,
                () => sourceControl.IsOn,
                eh =>
                {
                    handler = (s, e) => eh(s, EventArgs.Empty);
                    sourceControl.Toggled += handler;
                },
                eh =>
                {
                    if (handler != null)
                        sourceControl.Toggled -= handler;
                },
                targetSetting,
                tag);
        }

        public static void BindControl<TSettingClass>(this SettingBinder<TSettingClass> binder,
            TextBox sourceControl, Expression<Func<TSettingClass, string>> targetSetting, object tag)
            where TSettingClass : ApplicationSettingsBase
        {
            TextChangedEventHandler handler = null;
            binder.Bind(
                x => sourceControl.Text = x ?? string.Empty,
                () => sourceControl.Text,
                eh =>
                {
                    handler = (s, e) => eh(s, EventArgs.Empty);
                    sourceControl.TextChanged += handler;
                },
                eh =>
                {
                    if (handler != null)
                        sourceControl.TextChanged -= handler;
                },
                targetSetting,
                tag);
        }

        public static void BindControl<TSettingClass>(this SettingBinder<TSettingClass> binder,
            NumberBox sourceControl, Expression<Func<TSettingClass, decimal>> targetSetting, object tag)
            where TSettingClass : ApplicationSettingsBase
        {
            Windows.Foundation.TypedEventHandler<NumberBox, NumberBoxValueChangedEventArgs> handler = null;
            binder.Bind(
                x => sourceControl.Value = (double)x,
                () => double.IsNaN(sourceControl.Value) ? 0m : (decimal)sourceControl.Value,
                eh =>
                {
                    handler = (s, e) => eh(s, EventArgs.Empty);
                    sourceControl.ValueChanged += handler;
                },
                eh =>
                {
                    if (handler != null)
                        sourceControl.ValueChanged -= handler;
                },
                targetSetting,
                tag);
        }
    }
}
