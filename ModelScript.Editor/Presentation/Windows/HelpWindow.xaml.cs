using ModelScript.Localization;
using ModelScript.Presentation.Help;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ModelScript.Presentation.Windows
{
    public partial class HelpWindow : Window
    {
        private IReadOnlyList<HelpTopic> _topics = Array.Empty<HelpTopic>();

        public HelpWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _topics = HelpCatalogService.BuildTopics();
            ApplyFilter();
            SearchBox.Focus();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

        private void ApplyFilter()
        {
            if (HelpTree == null || SearchBox == null)
                return;

            string query = (SearchBox.Text ?? string.Empty).Trim();
            IReadOnlyList<HelpTopic> filtered = string.IsNullOrWhiteSpace(query)
                ? _topics
                : _topics.Where(topic => topic.SearchText.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();

            HelpTree.ItemsSource = HelpCatalogService.BuildSections(filtered);
            HelpTree.UpdateLayout();
            for (int i = 0; i < HelpTree.Items.Count; i++)
            {
                if (HelpTree.ItemContainerGenerator.ContainerFromIndex(i) is TreeViewItem root)
                    root.IsExpanded = true;
            }

            if (filtered.Count > 0)
                ShowTopic(filtered[0]);
            else
                ShowEmptyState();
        }

        private void HelpTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (e.NewValue is HelpTopic topic)
                ShowTopic(topic);
        }

        private void ShowTopic(HelpTopic topic)
        {
            TopicTitle.Text = topic?.Title ?? string.Empty;
            TopicCategory.Text = topic?.Category ?? string.Empty;
            TopicBody.Text = topic?.Body ?? string.Empty;
            PropertyList.ItemsSource = topic?.Properties ?? Array.Empty<HelpPropertyInfo>();
        }

        private void ShowEmptyState()
        {
            if (TopicTitle == null || TopicCategory == null || TopicBody == null || PropertyList == null)
                return;

            TopicTitle.Text = LanguageManager.Instance.GetString("Help_NoResults");
            TopicCategory.Text = string.Empty;
            TopicBody.Text = LanguageManager.Instance.GetString("Help_SearchHint");
            PropertyList.ItemsSource = Array.Empty<HelpPropertyInfo>();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
            else if (e.Key == Key.F && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                SearchBox.Focus();
                SearchBox.SelectAll();
                e.Handled = true;
            }
        }
    }
}
