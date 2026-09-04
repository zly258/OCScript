using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Controls;

namespace ModelScript.Presentation.Controls
{
    /// <summary>
    /// Read-only multiline log viewer backed by a bounded line collection.
    /// It remains a TextBox so long messages wrap naturally and users can select/copy arbitrary text.
    /// </summary>
    public sealed class LogTextBox : TextBox
    {
        private readonly LogLineCollection _items;

        public LogTextBox()
        {
            _items = new LogLineCollection(this);
        }

        /// <summary>Line-oriented collection used by the existing logging pipeline.</summary>
        public IList Items => _items;

        /// <summary>Exposes the current text selection as a single logical selection.</summary>
        public IList SelectedItems => SelectionLength > 0
            ? new object[] { SelectedText }
            : Array.Empty<object>();

        /// <summary>Scrolls the multiline text viewer to the newest log line.</summary>
        public void ScrollIntoView(object item)
        {
            CaretIndex = Text.Length;
            ScrollToEnd();
        }

        private void RefreshText(IReadOnlyList<string> lines)
        {
            Text = string.Join(Environment.NewLine, lines);
            CaretIndex = Text.Length;
        }

        private sealed class LogLineCollection : IList
        {
            private readonly LogTextBox _owner;
            private readonly List<string> _lines = new List<string>();

            public LogLineCollection(LogTextBox owner)
            {
                _owner = owner;
            }

            public int Add(object value)
            {
                _lines.Add(value?.ToString() ?? string.Empty);
                Refresh();
                return _lines.Count - 1;
            }

            public void Clear()
            {
                if (_lines.Count == 0)
                    return;

                _lines.Clear();
                Refresh();
            }

            public bool Contains(object value) => IndexOf(value) >= 0;

            public int IndexOf(object value)
            {
                string text = value?.ToString() ?? string.Empty;
                return _lines.IndexOf(text);
            }

            public void Insert(int index, object value)
            {
                _lines.Insert(index, value?.ToString() ?? string.Empty);
                Refresh();
            }

            public void Remove(object value)
            {
                int index = IndexOf(value);
                if (index >= 0)
                    RemoveAt(index);
            }

            public void RemoveAt(int index)
            {
                _lines.RemoveAt(index);
                Refresh();
            }

            public object this[int index]
            {
                get => _lines[index];
                set
                {
                    _lines[index] = value?.ToString() ?? string.Empty;
                    Refresh();
                }
            }

            public bool IsReadOnly => false;
            public bool IsFixedSize => false;
            public int Count => _lines.Count;
            public object SyncRoot => this;
            public bool IsSynchronized => false;

            public void CopyTo(Array array, int index)
            {
                ((ICollection)_lines.ToArray()).CopyTo(array, index);
            }

            public IEnumerator GetEnumerator() => _lines.GetEnumerator();

            private void Refresh()
            {
                _owner.RefreshText(_lines);
            }
        }
    }
}
