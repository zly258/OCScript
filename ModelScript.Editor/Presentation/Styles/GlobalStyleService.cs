using System;
using System.Linq;
using System.Windows;

namespace ModelScript.Presentation.Styles
{
    /// <summary>
    /// Loads the application-wide editor theme once.
    /// </summary>
    public static class GlobalStyleService
    {
        private const string EditorResourceUri = "/ModelScript.Editor;component/Presentation/Styles/EditorResources.xaml";

        public static void EnsureLoaded()
        {
            System.Windows.Application app = System.Windows.Application.Current;
            if (app == null)
                return;

            foreach (ResourceDictionary dictionary in app.Resources.MergedDictionaries)
            {
                if (dictionary.Source != null && string.Equals(dictionary.Source.OriginalString, EditorResourceUri, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            ResourceDictionary resources = new ResourceDictionary
            {
                Source = new Uri(EditorResourceUri, UriKind.Relative)
            };
            app.Resources.MergedDictionaries.Insert(0, resources);
        }
    }
}
