using System;
using System.ComponentModel;

namespace ModelScript.Localization
{
    /// <summary>
    /// Retrieves the display name from the WPF language dictionary.
    /// </summary>
    public sealed class LocalizedDisplayNameAttribute : DisplayNameAttribute
    {
        private readonly string _resourceKey;

        public LocalizedDisplayNameAttribute(string resourceKey)
        {
            _resourceKey = resourceKey;
        }

        public override string DisplayName => LanguageManager.Instance.GetString(_resourceKey);
    }

    /// <summary>
    /// Retrieves the property description from the WPF language dictionary.
    /// </summary>
    public sealed class LocalizedDescriptionAttribute : DescriptionAttribute
    {
        private readonly string _resourceKey;

        public LocalizedDescriptionAttribute(string resourceKey)
        {
            _resourceKey = resourceKey;
        }

        public override string Description => LanguageManager.Instance.GetString(_resourceKey);
    }

    /// <summary>
    /// 从 WPF 语言字典中获取属性分类名称。
    /// 实现 ICustomCategoryAttribute 以便 PropertyGrid 在语言切换时能动态获取最新语言下的分类标题。
    /// </summary>
    public sealed class LocalizedCategoryAttribute : CategoryAttribute
    {
        private readonly string _resourceKey;

        public LocalizedCategoryAttribute(string resourceKey)
        {
            _resourceKey = resourceKey;
        }

        protected override string GetLocalizedString(string value) => LanguageManager.Instance.GetString(_resourceKey);
    }
}
