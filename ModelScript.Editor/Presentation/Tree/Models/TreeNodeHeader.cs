using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ModelScript.Presentation.Tree.Models
{
    /// <summary>Tree header state shared by script and model trees.</summary>
    public sealed class TreeNodeHeader : INotifyPropertyChanged
    {
        private string _nameText;
        private string _typeText;
        private bool _isChecked;
        private bool _isCheckable;

        public TreeNodeHeader(string text, bool isCheckable = true)
        {
            _nameText = text ?? string.Empty;
            _typeText = string.Empty;
            _isCheckable = isCheckable;
        }

        public string NameText
        {
            get => _nameText;
            set
            {
                string next = value ?? string.Empty;
                if (_nameText == next) return;
                _nameText = next;
                OnPropertyChanged();
            }
        }

        public string TypeText
        {
            get => _typeText;
            set
            {
                string next = value ?? string.Empty;
                if (_typeText == next) return;
                _typeText = next;
                OnPropertyChanged();
            }
        }

        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked == value) return;
                _isChecked = value;
                OnPropertyChanged();
            }
        }

        public bool IsCheckable
        {
            get => _isCheckable;
            set
            {
                if (_isCheckable == value) return;
                _isCheckable = value;
                if (!value) _isChecked = false;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsChecked));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public override string ToString() => NameText ?? string.Empty;

        private void OnPropertyChanged([CallerMemberName] string propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
