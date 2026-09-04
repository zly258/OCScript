using ModelScript.Localization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ModelScript.Presentation.Dialogs
{
    public sealed class PromptDialog : Window
    {
        private readonly TextBox _inputBox;
        public string InputText => _inputBox.Text;

        public PromptDialog(string title, string message, string defaultText, Window owner)
        {
            Title = title;
            Width = 410;
            MinWidth = 380;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            Owner = owner;
            SnapsToDevicePixels = true;

            Grid grid = new Grid { Margin = new Thickness(14) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock label = new TextBlock { Text = message, Margin = new Thickness(0, 0, 0, 10) };
            _inputBox = new TextBox
            {
                Text = defaultText ?? string.Empty,
                Height = 28,
                Padding = new Thickness(6, 2, 6, 2),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _inputBox.KeyDown += InputBox_KeyDown;

            string okText = LanguageManager.Instance.GetString("Button_OK");
            string cancelText = LanguageManager.Instance.GetString("Button_Cancel");

            StackPanel buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 16, 0, 0)
            };
            Button ok = new Button
            {
                Content = string.IsNullOrWhiteSpace(okText) ? "OK" : okText,
                MinWidth = 76,
                Height = 28,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = true
            };
            Button cancel = new Button
            {
                Content = string.IsNullOrWhiteSpace(cancelText) ? "Cancel" : cancelText,
                MinWidth = 76,
                Height = 28,
                Margin = new Thickness(8, 0, 0, 0),
                IsCancel = true
            };
            ok.Click += delegate { DialogResult = true; Close(); };
            cancel.Click += delegate { DialogResult = false; Close(); };
            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);

            Grid.SetRow(_inputBox, 1);
            Grid.SetRow(buttons, 2);
            grid.Children.Add(label);
            grid.Children.Add(_inputBox);
            grid.Children.Add(buttons);
            Content = grid;

            Loaded += delegate { _inputBox.Focus(); _inputBox.SelectAll(); };
        }

        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                DialogResult = true;
                Close();
            }
            else if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        }

        public static string Show(Window owner, string title, string message, string defaultText)
        {
            PromptDialog dialog = new(title, message, defaultText, owner);
            return dialog.ShowDialog() == true ? dialog.InputText : null;
        }
    }
}
