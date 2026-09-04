using ModelScript.Application.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace ModelScript.Presentation.Dialogs
{
    public partial class CommandReferenceCollectionDialog : Window
    {
        private readonly IReadOnlyList<CommandReferenceOption> _allOptions;
        private readonly ObservableCollection<CommandReferenceOption> _selected = new();
        public bool Accepted { get; private set; }
        public string NavigateId { get; private set; }
        public IReadOnlyList<string> SelectedIds => _selected.Select(x => x.Id).ToList();

        public CommandReferenceCollectionDialog(IReadOnlyList<CommandReferenceOption> options, IEnumerable<string> selectedIds)
        {
            InitializeComponent();
            _allOptions = options ?? Array.Empty<CommandReferenceOption>();
            HashSet<string> ids = new(selectedIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (CommandReferenceOption option in _allOptions.Where(x => ids.Contains(x.Id))) _selected.Add(option);
            SelectedList.ItemsSource = _selected;
            RefreshAvailable();
            TbSearch.TextChanged += (_, _) => RefreshAvailable();
            AvailableList.MouseDoubleClick += (_, _) => AddSelected();
            SelectedList.MouseDoubleClick += (_, _) => RemoveSelected();
            BtnAdd.Click += (_, _) => AddSelected();
            BtnRemove.Click += (_, _) => RemoveSelected();
            BtnUp.Click += (_, _) => MoveSelected(-1);
            BtnDown.Click += (_, _) => MoveSelected(1);
            BtnLocate.Click += (_, _) => LocateSelected();
            SelectedList.SelectionChanged += (_, _) => BtnLocate.IsEnabled = SelectedList.SelectedItems.Count == 1;
            BtnOk.Click += (_, _) => { Accepted = true; DialogResult = true; };
            BtnCancel.Click += (_, _) => { Accepted = false; DialogResult = false; };
        }

        private void RefreshAvailable()
        {
            string q = (TbSearch.Text ?? string.Empty).Trim();
            HashSet<string> selected = new(_selected.Select(x => x.Id), StringComparer.OrdinalIgnoreCase);
            AvailableList.ItemsSource = _allOptions.Where(x => !selected.Contains(x.Id) && Matches(x, q)).ToList();
        }
        private static bool Matches(CommandReferenceOption x, string q) => string.IsNullOrWhiteSpace(q)
            || (x.Name?.Contains(q, StringComparison.CurrentCultureIgnoreCase) ?? false)
            || (x.ShortId?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
            || (x.Id?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
            || (x.TypeName?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false);
        private void AddSelected()
        {
            foreach (CommandReferenceOption item in AvailableList.SelectedItems.OfType<CommandReferenceOption>().ToList())
                if (!_selected.Any(x => string.Equals(x.Id, item.Id, StringComparison.OrdinalIgnoreCase))) _selected.Add(item);
            RefreshAvailable();
        }
        private void RemoveSelected()
        {
            foreach (CommandReferenceOption item in SelectedList.SelectedItems.OfType<CommandReferenceOption>().ToList()) _selected.Remove(item);
            RefreshAvailable();
        }
        private void MoveSelected(int delta)
        {
            if (SelectedList.SelectedItem is not CommandReferenceOption item) return;
            int oldIndex = _selected.IndexOf(item), newIndex = oldIndex + delta;
            if (oldIndex < 0 || newIndex < 0 || newIndex >= _selected.Count) return;
            _selected.Move(oldIndex, newIndex);
            SelectedList.SelectedItem = item;
        }

        private void LocateSelected()
        {
            if (SelectedList.SelectedItem is not CommandReferenceOption item)
                return;

            NavigateId = item.Id;
            Accepted = false;
            DialogResult = false;
        }
    }
}
