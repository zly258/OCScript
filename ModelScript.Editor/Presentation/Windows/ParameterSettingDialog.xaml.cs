using ModelScript.Expressions;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Scripting.Enums;
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ModelScript.Presentation.Windows
{
    public partial class ParameterSettingDialog : Window
    {
        public string ParameterName { get; private set; }
        public ParameterTypeEnum ParameterType { get; private set; }
        public string DefaultValue { get; private set; }
        public string ParameterGroup { get; private set; }
        public string ParameterDescription { get; private set; }

        public ParameterSettingDialog(string defaultName)
        {
            InitializeComponent();
            foreach (ParameterTypeEnum type in Enum.GetValues<ParameterTypeEnum>())
                CmbParameterType.Items.Add(new ComboBoxItem { Content = EnumTypeConverter.GetDisplayText(type), Tag = type });
            TxtParameterName.Text = defaultName ?? string.Empty;
            TxtParameterGroup.Text = LanguageManager.Instance.GetString("Parameter_DefaultGroup");
            CmbParameterType.SelectedIndex = 0;
        }

        private void BtnOK_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtParameterName.Text))
            {
                ValidationText.Text = LanguageManager.Instance.GetString("Validation_ParameterNameEmpty");
                ValidationText.Visibility = Visibility.Visible;
                TxtParameterName.Focus();
                return;
            }

            ParameterName = TxtParameterName.Text.Trim();
            if (!ExpressionIdentifier.IsValidName(ParameterName))
            {
                ValidationText.Text = LanguageManager.Instance.GetString("Validation_ValueNameInvalid", ParameterName);
                ValidationText.Visibility = Visibility.Visible;
                TxtParameterName.Focus();
                TxtParameterName.SelectAll();
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtParameterGroup.Text))
            {
                ValidationText.Text = LanguageManager.Instance.GetString("Validation_ParameterGroupEmpty");
                ValidationText.Visibility = Visibility.Visible;
                TxtParameterGroup.Focus();
                return;
            }

            ComboBoxItem selectedTypeItem = CmbParameterType.SelectedItem as ComboBoxItem;
            ParameterType = selectedTypeItem?.Tag is ParameterTypeEnum type ? type : ParameterTypeEnum.String;

            string defaultText = TxtDefaultValue.Text ?? string.Empty;
            DefaultValue = ParameterType == ParameterTypeEnum.String ? defaultText : defaultText.Trim();
            if (!ParameterHelper.TryConvertParameterValue(DefaultValue, ParameterType, out _))
            {
                string typeDisplayName = Convert.ToString(selectedTypeItem?.Content, CultureInfo.CurrentCulture) ?? ParameterType.ToString();
                ValidationText.Text = LanguageManager.Instance.GetString(
                    "Validation_ParameterDefaultTypeMismatch",
                    ParameterName,
                    typeDisplayName);
                ValidationText.Visibility = Visibility.Visible;
                TxtDefaultValue.Focus();
                TxtDefaultValue.SelectAll();
                return;
            }

            ParameterGroup = TxtParameterGroup.Text.Trim();
            ParameterDescription = (TxtParameterDescription.Text ?? string.Empty).Trim();
            ValidationText.Visibility = Visibility.Collapsed;
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
