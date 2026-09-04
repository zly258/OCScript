using ModelScript.Localization;
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ModelScript.Presentation.Dialogs
{
    /// <summary>A small application-owned RGB/HEX color picker that follows ModelScript UI language.</summary>
    internal sealed class ColorDialog : Window
    {
        private readonly Slider _redSlider;
        private readonly Slider _greenSlider;
        private readonly Slider _blueSlider;
        private readonly TextBlock _redValue;
        private readonly TextBlock _greenValue;
        private readonly TextBlock _blueValue;
        private readonly TextBox _hexBox;
        private readonly Border _preview;
        private bool _syncing;

        public ColorDialog(Color initialColor)
        {
            Title = T("ColorDialog_Title");
            Width = 360;
            Height = 322;
            MinWidth = 360;
            MinHeight = 322;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            FontWeight = FontWeights.Normal;
            Background = Brushes.White;

            _redSlider = CreateSlider();
            _greenSlider = CreateSlider();
            _blueSlider = CreateSlider();
            _redValue = CreateValueText();
            _greenValue = CreateValueText();
            _blueValue = CreateValueText();
            _hexBox = new TextBox
            {
                MinHeight = 27,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0),
                MaxLength = 7
            };
            _preview = new Border
            {
                Width = 72,
                Height = 34,
                BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 222)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(2),
                HorizontalAlignment = HorizontalAlignment.Left
            };

            _redSlider.ValueChanged += ChannelSlider_ValueChanged;
            _greenSlider.ValueChanged += ChannelSlider_ValueChanged;
            _blueSlider.ValueChanged += ChannelSlider_ValueChanged;
            _hexBox.LostKeyboardFocus += delegate { TryApplyHex(); };
            _hexBox.PreviewKeyDown += HexBox_PreviewKeyDown;

            Content = BuildContent();
            SetColor(initialColor);
        }

        public Color SelectedColor => Color.FromRgb(ToByte(_redSlider.Value), ToByte(_greenSlider.Value), ToByte(_blueSlider.Value));

        private FrameworkElement BuildContent()
        {
            Grid root = new Grid { Margin = new Thickness(16, 14, 16, 14) };
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid previewRow = CreateTwoColumnRow();
            previewRow.Children.Add(CreateLabel(T("ColorDialog_Preview")));
            Grid.SetColumn(_preview, 1);
            previewRow.Children.Add(_preview);
            Grid.SetRow(previewRow, 0);
            root.Children.Add(previewRow);

            Grid hexRow = CreateTwoColumnRow();
            hexRow.Children.Add(CreateLabel(T("ColorDialog_Hex")));
            Grid.SetColumn(_hexBox, 1);
            hexRow.Children.Add(_hexBox);
            Grid.SetRow(hexRow, 1);
            root.Children.Add(hexRow);

            Grid redRow = CreateChannelRow(T("ColorDialog_Red"), _redSlider, _redValue);
            Grid.SetRow(redRow, 2);
            root.Children.Add(redRow);
            Grid greenRow = CreateChannelRow(T("ColorDialog_Green"), _greenSlider, _greenValue);
            Grid.SetRow(greenRow, 3);
            root.Children.Add(greenRow);
            Grid blueRow = CreateChannelRow(T("ColorDialog_Blue"), _blueSlider, _blueValue);
            Grid.SetRow(blueRow, 4);
            root.Children.Add(blueRow);

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 10, 0, 0)
            };
            Button okButton = new Button
            {
                Content = T("Button_OK"),
                MinWidth = 72,
                Margin = new Thickness(0, 0, 6, 0),
                IsDefault = true
            };
            okButton.Click += delegate
            {
                if (TryApplyHex())
                    DialogResult = true;
            };
            Button cancelButton = new Button
            {
                Content = T("Button_Cancel"),
                MinWidth = 72,
                IsCancel = true
            };
            cancelButton.Click += delegate { DialogResult = false; };
            buttons.Children.Add(okButton);
            buttons.Children.Add(cancelButton);
            Grid.SetRow(buttons, 5);
            root.Children.Add(buttons);

            return root;
        }

        private static Grid CreateTwoColumnRow()
        {
            Grid row = new Grid { VerticalAlignment = VerticalAlignment.Center };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            return row;
        }

        private static Grid CreateChannelRow(string label, Slider slider, TextBlock value)
        {
            Grid row = new Grid { VerticalAlignment = VerticalAlignment.Center };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
            row.Children.Add(CreateLabel(label));
            Grid.SetColumn(slider, 1);
            row.Children.Add(slider);
            Grid.SetColumn(value, 2);
            row.Children.Add(value);
            return row;
        }

        private static TextBlock CreateLabel(string text) => new TextBlock
        {
            Text = text,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromRgb(34, 49, 63)),
            FontWeight = FontWeights.Normal
        };

        private static TextBlock CreateValueText() => new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Right,
            Foreground = new SolidColorBrush(Color.FromRgb(91, 104, 117)),
            FontWeight = FontWeights.Normal
        };

        private static Slider CreateSlider() => new Slider
        {
            Minimum = 0,
            Maximum = 255,
            TickFrequency = 1,
            IsSnapToTickEnabled = true,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };

        private void ChannelSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_syncing)
                UpdateVisuals(SelectedColor);
        }

        private void HexBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter)
                return;

            TryApplyHex();
            e.Handled = true;
        }

        private bool TryApplyHex()
        {
            if (TryParseHex(_hexBox.Text, out Color color))
            {
                SetColor(color);
                return true;
            }

            _hexBox.BorderBrush = new SolidColorBrush(Color.FromRgb(199, 68, 52));
            return false;
        }

        private void SetColor(Color color)
        {
            _syncing = true;
            _redSlider.Value = color.R;
            _greenSlider.Value = color.G;
            _blueSlider.Value = color.B;
            _syncing = false;
            UpdateVisuals(color);
        }

        private void UpdateVisuals(Color color)
        {
            _preview.Background = new SolidColorBrush(color);
            _redValue.Text = color.R.ToString(CultureInfo.InvariantCulture);
            _greenValue.Text = color.G.ToString(CultureInfo.InvariantCulture);
            _blueValue.Text = color.B.ToString(CultureInfo.InvariantCulture);
            _hexBox.Text = string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", color.R, color.G, color.B);
            _hexBox.BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 222));
        }

        private static bool TryParseHex(string text, out Color color)
        {
            color = Colors.Transparent;
            string value = (text ?? string.Empty).Trim();
            if (value.StartsWith("#", StringComparison.Ordinal))
                value = value.Substring(1);
            if (value.Length != 6 || !uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint rgb))
                return false;

            color = Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            return true;
        }

        private static byte ToByte(double value) => (byte)Math.Max(0, Math.Min(255, Math.Round(value)));

        private static string T(string key) => LanguageManager.Instance.GetString(key);
    }
}
