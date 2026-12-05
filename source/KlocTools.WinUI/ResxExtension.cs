using System;
using System.Resources;
using Microsoft.UI.Xaml.Markup;

namespace Klocman.WinUI
{
    /// <summary>
    /// Allows XAML elements to bind directly to existing .resx ResourceManagers so all community satellite assemblies work seamlessly.
    /// </summary>
    [MarkupExtensionReturnType(ReturnType = typeof(string))]
    public sealed class ResxExtension : MarkupExtension
    {
        public Type ResourceType { get; set; }
        public string Key { get; set; }
        public string Fallback { get; set; }

        protected override object ProvideValue()
        {
            if (ResourceType == null || string.IsNullOrEmpty(Key))
                return Fallback ?? Key ?? string.Empty;

            try
            {
                var rmProp = ResourceType.GetProperty("ResourceManager",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                if (rmProp?.GetValue(null) is ResourceManager rm)
                {
                    return rm.GetString(Key) ?? Fallback ?? Key;
                }
            }
            catch
            {
                // Fallback gracefully in design-time or missing resource
            }
            return Fallback ?? Key;
        }
    }
}
