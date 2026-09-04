using ModelScript.Infrastructure.Diagnostics;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;

namespace ModelScript.Localization
{
    /// <summary>Language manager based on WPF ResourceDictionary.</summary>
    public sealed class LanguageManager : INotifyPropertyChanged
    {
        private const string DefaultLanguageName = "en-US";
        private const string ChineseLanguageName = "zh-CN";
        private const string DictionaryUriFormat = "pack://application:,,,/ModelScript.Editor;component/Presentation/Localization/Dictionaries/Strings.{0}.xaml";
        private const string SupplementalDictionaryUriFormat = "pack://application:,,,/ModelScript.Editor;component/Presentation/Localization/Dictionaries/ParameterPreview.{0}.xaml";
        private const string ExpressionHelpDictionaryUriFormat = "pack://application:,,,/ModelScript.Editor;component/Presentation/Localization/Dictionaries/ExpressionHelp.{0}.xaml";
        private const string HelpDetailsDictionaryUriFormat = "pack://application:,,,/ModelScript.Editor;component/Presentation/Localization/Dictionaries/HelpDetails.{0}.xaml";
        private const string FeatureDictionaryUriFormat = "pack://application:,,,/ModelScript.Editor;component/Presentation/Localization/Dictionaries/Features.{0}.xaml";

        private static readonly Lazy<LanguageManager> LazyInstance = new(() => new LanguageManager());
        private static readonly HashSet<string> SupportedLanguageNames = new(StringComparer.OrdinalIgnoreCase)
        {
            DefaultLanguageName,
            ChineseLanguageName
        };

        private readonly string _languageConfigPath;
        private readonly Dictionary<string, string> _resourceCache = new(StringComparer.OrdinalIgnoreCase);
        private CultureInfo _currentCulture;
        private ResourceDictionary _currentDictionary;
        private ResourceDictionary _currentSupplementalDictionary;
        private ResourceDictionary _currentExpressionHelpDictionary;
        private ResourceDictionary _currentHelpDetailsDictionary;
        private ResourceDictionary _currentFeatureDictionary;

        public static LanguageManager Instance => LazyInstance.Value;

        private LanguageManager()
        {
            _languageConfigPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ModelScript",
                "language.config");
            _currentCulture = LoadLanguagePreference() ?? CultureInfo.GetCultureInfo(DefaultLanguageName);
            ApplyCulture(_currentCulture);
            ApplyLanguageDictionary(_currentCulture.Name);
        }

        public CultureInfo CurrentCulture => _currentCulture;
        public string CurrentLanguage => CurrentCulture == null ? string.Empty : CurrentCulture.NativeName;
        public event EventHandler LanguageChanged;
        public event PropertyChangedEventHandler PropertyChanged;

        public void SwitchLanguageAndRefresh(CultureInfo culture)
        {
            if (culture == null) return;
            CultureInfo normalizedCulture = NormalizeCulture(culture.Name);
            SaveLanguagePreference(normalizedCulture);
            if (_currentCulture != null && string.Equals(_currentCulture.Name, normalizedCulture.Name, StringComparison.OrdinalIgnoreCase))
                return;
            ChangeCultureCore(normalizedCulture, true);
        }

        public void SetLanguageFromCommandLine(CultureInfo culture)
        {
            if (culture == null) return;
            CultureInfo normalizedCulture = NormalizeCulture(culture.Name);
            if (_currentCulture != null && string.Equals(_currentCulture.Name, normalizedCulture.Name, StringComparison.OrdinalIgnoreCase))
            {
                ApplyLanguageDictionary(normalizedCulture.Name);
                return;
            }
            ChangeCultureCore(normalizedCulture, true);
        }

        public string GetString(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return string.Empty;
            if (_resourceCache.TryGetValue(key, out string cachedValue)) return cachedValue;
            if (System.Windows.Application.Current != null && System.Windows.Application.Current.Dispatcher.CheckAccess())
            {
                object value = System.Windows.Application.Current.TryFindResource(key);
                if (value != null) return Convert.ToString(value, CultureInfo.CurrentCulture);
            }
            return key;
        }

        public string GetString(string key, params object[] args)
        {
            string format = GetString(key);
            return args == null || args.Length == 0 ? format : string.Format(CultureInfo.CurrentCulture, format, args);
        }

        private void ChangeCultureCore(CultureInfo culture, bool raiseEvent)
        {
            _currentCulture = culture;
            ApplyCulture(culture);
            ApplyLanguageDictionary(culture.Name);
            OnPropertyChanged(nameof(CurrentCulture));
            OnPropertyChanged(nameof(CurrentLanguage));
            if (raiseEvent) LanguageChanged?.Invoke(this, EventArgs.Empty);
        }

        private static CultureInfo NormalizeCulture(string cultureName)
        {
            string normalizedName = SupportedLanguageNames.Contains(cultureName) ? cultureName : DefaultLanguageName;
            return CultureInfo.GetCultureInfo(normalizedName);
        }

        private static void ApplyCulture(CultureInfo culture)
        {
            if (culture == null) return;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
        }

        private void ApplyLanguageDictionary(string cultureName)
        {
            try
            {
                _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
                if (System.Windows.Application.ResourceAssembly == null)
                {
                    System.Windows.Application.ResourceAssembly = typeof(LanguageManager).Assembly;
                }

                string normalizedName = NormalizeCulture(cultureName).Name;
                ResourceDictionary dictionary = LoadDictionary(DictionaryUriFormat, normalizedName);
                ResourceDictionary supplementalDictionary = LoadDictionary(SupplementalDictionaryUriFormat, normalizedName);
                ResourceDictionary expressionHelpDictionary = LoadDictionary(ExpressionHelpDictionaryUriFormat, normalizedName);
                ResourceDictionary helpDetailsDictionary = LoadDictionary(HelpDetailsDictionaryUriFormat, normalizedName);
                ResourceDictionary featureDictionary = LoadDictionary(FeatureDictionaryUriFormat, normalizedName);

                if (System.Windows.Application.Current != null)
                {
                    RemoveDictionary(_currentFeatureDictionary);
                    RemoveDictionary(_currentHelpDetailsDictionary);
                    RemoveDictionary(_currentExpressionHelpDictionary);
                    RemoveDictionary(_currentSupplementalDictionary);
                    RemoveDictionary(_currentDictionary);

                    System.Windows.Application.Current.Resources.MergedDictionaries.Add(dictionary);
                    System.Windows.Application.Current.Resources.MergedDictionaries.Add(supplementalDictionary);
                    System.Windows.Application.Current.Resources.MergedDictionaries.Add(expressionHelpDictionary);
                    System.Windows.Application.Current.Resources.MergedDictionaries.Add(helpDetailsDictionary);
                    System.Windows.Application.Current.Resources.MergedDictionaries.Add(featureDictionary);
                }

                _currentDictionary = dictionary;
                _currentSupplementalDictionary = supplementalDictionary;
                _currentExpressionHelpDictionary = expressionHelpDictionary;
                _currentHelpDetailsDictionary = helpDetailsDictionary;
                _currentFeatureDictionary = featureDictionary;
                RebuildResourceCache(dictionary, supplementalDictionary, expressionHelpDictionary, helpDetailsDictionary, featureDictionary);
            }
            catch (Exception ex)
            {
                ExceptionLogHelper.TraceIgnoredException(nameof(LanguageManager) + ".ApplyLanguageDictionary", ex);
            }
        }

        private static ResourceDictionary LoadDictionary(string uriFormat, string cultureName)
        {
            string uri = string.Format(CultureInfo.InvariantCulture, uriFormat, cultureName);
            return new ResourceDictionary { Source = new Uri(uri, UriKind.Absolute) };
        }

        private static void RemoveDictionary(ResourceDictionary dictionary)
        {
            if (dictionary != null && System.Windows.Application.Current != null)
                System.Windows.Application.Current.Resources.MergedDictionaries.Remove(dictionary);
        }

        private void RebuildResourceCache(params ResourceDictionary[] dictionaries)
        {
            _resourceCache.Clear();
            foreach (ResourceDictionary dictionary in dictionaries ?? Array.Empty<ResourceDictionary>())
            {
                if (dictionary == null) continue;
                foreach (object key in dictionary.Keys)
                {
                    if (key is not string textKey || string.IsNullOrWhiteSpace(textKey)) continue;
                    object value = dictionary[key];
                    _resourceCache[textKey] = value == null ? string.Empty : Convert.ToString(value, CultureInfo.CurrentCulture);
                }
            }
        }

        private void SaveLanguagePreference(CultureInfo culture)
        {
            try
            {
                string directory = Path.GetDirectoryName(_languageConfigPath);
                if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(_languageConfigPath, culture.Name);
            }
            catch (Exception ex)
            {
                ExceptionLogHelper.TraceIgnoredException(nameof(LanguageManager) + ".SaveLanguagePreference", ex);
            }
        }

        private CultureInfo LoadLanguagePreference()
        {
            try
            {
                if (!File.Exists(_languageConfigPath)) return null;
                string cultureName = File.ReadAllText(_languageConfigPath);
                if (string.IsNullOrWhiteSpace(cultureName)) return null;
                return NormalizeCulture(cultureName.Trim());
            }
            catch (Exception ex)
            {
                ExceptionLogHelper.TraceIgnoredException(nameof(LanguageManager) + ".LoadLanguagePreference", ex);
                return null;
            }
        }

        private void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
