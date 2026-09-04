using ModelScript.Expressions;
using ModelScript.Expressions.Evaluation;
using ModelScript.Expressions.Parameters;
using ModelScript.Infrastructure.Helpers;
using ModelScript.Localization;
using ModelScript.Presentation.Converters;
using ModelScript.Presentation.Help;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ModelScript.Presentation.Dialogs
{
    public partial class ExpressionEditorDialog : Window
    {
        private readonly Dictionary<string, object> _values;
        private readonly string _currentExpressionName;
        private readonly List<ScriptParameterInfo> _parameters;
        private readonly List<ScriptExpressionInfo> _expressions;
        private readonly ParameterTypeEnum? _targetType;
        private bool _valid;
        private bool _accepting;

        public ExpressionEditorDialog(
            string value,
            string title,
            string currentExpressionName,
            IEnumerable<ScriptParameterInfo> parameters,
            IEnumerable<ScriptExpressionInfo> expressions,
            Dictionary<string, object> values,
            ParameterTypeEnum? targetType = null)
        {
            InitializeComponent();

            _values = values ?? new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            _currentExpressionName = currentExpressionName ?? string.Empty;
            _parameters = (parameters ?? Enumerable.Empty<ScriptParameterInfo>()).Where(x => x != null).ToList();
            _expressions = (expressions ?? Enumerable.Empty<ScriptExpressionInfo>()).Where(x => x != null).ToList();
            _targetType = targetType;

            HeaderText.Text = string.IsNullOrWhiteSpace(title)
                ? LanguageManager.Instance.GetString("Label_Expression")
                : title;
            ExpressionTextBox.Text = value ?? string.Empty;
            BuildReferenceTree();
        }

        public bool Accepted { get; private set; }

        public string CurrentValue => ExpressionTextBox.Text;

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ExpressionTextBox.Focus();
            ExpressionTextBox.SelectAll();
            ValidateExpression();
        }

        private void BuildReferenceTree()
        {
            ReferenceTree.Items.Clear();
            TreeViewItem parametersRoot = CreateGroup("ExpressionEditor_GroupParameters");
            foreach (ScriptParameterInfo parameter in _parameters
                .Where(x => !string.IsNullOrWhiteSpace(x.Name))
                .OrderBy(x => x.Group, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                string current = FormatValue(parameter.Name);
                string description = string.IsNullOrWhiteSpace(parameter.Description)
                    ? T("ExpressionEditor_NoDescription")
                    : parameter.Description;
                string typeName = EnumTypeConverter.GetDisplayText(parameter.ParameterType);
                string tooltip = T("ExpressionEditor_ParameterTip", parameter.Name, typeName, current, description);
                parametersRoot.Items.Add(CreateLeaf(parameter.Name, parameter.Name, tooltip, false));
            }
            ReferenceTree.Items.Add(parametersRoot);

            TreeViewItem expressionsRoot = CreateGroup("ExpressionEditor_GroupExpressions");
            foreach (ScriptExpressionInfo expression in _expressions
                .Where(x => !string.IsNullOrWhiteSpace(x.Name)
                    && !string.Equals(x.Name, _currentExpressionName, StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                string tooltip = T("ExpressionEditor_ExpressionTip", expression.Name,
                    expression.Expression ?? string.Empty, FormatValue(expression.Name));
                expressionsRoot.Items.Add(CreateLeaf(expression.Name, expression.Name, tooltip, false));
            }
            ReferenceTree.Items.Add(expressionsRoot);

            TreeViewItem functionsRoot = CreateGroup("ExpressionEditor_GroupFunctions");
            foreach (ExpressionFunctionHelp function in HelpCatalogService.GetFunctions())
            {
                string tooltip = T("ExpressionEditor_FunctionTip", function.Signature, function.Description, function.Example);
                functionsRoot.Items.Add(CreateLeaf(function.Signature, function.Name + "()", tooltip, true));
            }
            ReferenceTree.Items.Add(functionsRoot);

            TreeViewItem operatorsRoot = CreateGroup("ExpressionEditor_GroupOperators");
            AddOperators(operatorsRoot, new[] { "+", "-", "*", "/", "%", "^" }, "ExprDesc_Arithmetic");
            AddOperators(operatorsRoot, new[] { ">", ">=", "<", "<=", "==", "!=" }, "ExprDesc_Comparison");
            AddOperators(operatorsRoot, new[] { "&&", "||" }, "ExprDesc_Logic");
            AddOperator(operatorsRoot, "!", "!", "ExprDesc_Logic", false);
            AddOperator(operatorsRoot, "condition ? a : b", " ?  : ", "ExprDesc_Conditional", true);
            ReferenceTree.Items.Add(operatorsRoot);

            TreeViewItem constantsRoot = CreateGroup("ExpressionEditor_GroupConstants");
            constantsRoot.Items.Add(CreateLeaf("pi", "pi", T("ExpressionEditor_ConstantTip", "pi", T("ExprDesc_pi")), false));
            constantsRoot.Items.Add(CreateLeaf("e", "e", T("ExpressionEditor_ConstantTip", "e", T("ExprDesc_e")), false));
            constantsRoot.Items.Add(CreateLeaf("true", "true", T("ExpressionEditor_ConstantTip", "true", T("ExprDesc_true")), false));
            constantsRoot.Items.Add(CreateLeaf("false", "false", T("ExpressionEditor_ConstantTip", "false", T("ExprDesc_false")), false));
            constantsRoot.Items.Add(CreateLeaf("'text' / \"text\"", "''", T("ExpressionEditor_ConstantTip", "'text' / \"text\"", T("ExprDesc_string")), true));
            ReferenceTree.Items.Add(constantsRoot);

            foreach (TreeViewItem root in ReferenceTree.Items.OfType<TreeViewItem>())
                root.IsExpanded = true;
        }

        private static TreeViewItem CreateGroup(string key) => new TreeViewItem
        {
            Header = T(key),
            FontWeight = FontWeights.SemiBold
        };

        private static TreeViewItem CreateLeaf(string display, string insertText, string tooltip, bool caretInside) => new TreeViewItem
        {
            Header = display,
            FontWeight = FontWeights.Normal,
            ToolTip = tooltip,
            Tag = new ReferenceEntry(insertText, caretInside)
        };

        private static void AddOperators(TreeViewItem root, IEnumerable<string> operators, string descriptionKey)
        {
            foreach (string op in operators)
                AddOperator(root, op, " " + op + " ", descriptionKey, false);
        }

        private static void AddOperator(TreeViewItem root, string display, string insertText, string descriptionKey, bool caretInside)
        {
            root.Items.Add(CreateLeaf(display, insertText,
                T("ExpressionEditor_OperatorTip", display, T(descriptionKey)), caretInside));
        }

        private string FormatValue(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || !_values.TryGetValue(name, out object value) || value == null)
                return T("ExpressionEditor_NotAvailable");
            return Convert.ToString(value, CultureInfo.CurrentCulture);
        }

        private void ReferenceTree_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ReferenceTree.SelectedItem is TreeViewItem item && item.Tag is ReferenceEntry entry)
            {
                InsertText(entry.Text, entry.CaretInside);
                e.Handled = true;
            }
        }

        private void InsertText(string text, bool caretInside = false)
        {
            int start = ExpressionTextBox.SelectionStart;
            string replacement = text ?? string.Empty;
            string current = ExpressionTextBox.Text ?? string.Empty;
            if (ExpressionTextBox.SelectionLength > 0)
                current = current.Remove(start, ExpressionTextBox.SelectionLength);

            ExpressionTextBox.Text = current.Insert(start, replacement);
            ExpressionTextBox.Focus();
            int position = start + replacement.Length;
            if (caretInside && replacement.EndsWith("()", StringComparison.Ordinal))
                position--;
            else if (caretInside && replacement == "''")
                position--;
            else if (caretInside && replacement.Contains('?'))
                position = start + 3;
            ExpressionTextBox.SelectionStart = Math.Max(start, position);
            ExpressionTextBox.SelectionLength = 0;
        }

        private void ExpressionTextBox_TextChanged(object sender, TextChangedEventArgs e) => ValidateExpression();

        private void ValidateExpression()
        {
            if (StateTextBlock == null || ResultCaptionTextBlock == null || ResultTextBlock == null || ExpressionTextBox == null)
                return;

            string expression = ExpressionTextBox.Text ?? string.Empty;
            if (string.IsNullOrWhiteSpace(expression))
            {
                ShowValidationError(T("Validation_ExpressionContentEmpty", _currentExpressionName));
                return;
            }

            if (!string.IsNullOrWhiteSpace(_currentExpressionName)
                && ExpressionDependencyGraph.TryFindCycle(_currentExpressionName, expression, _expressions, out string cycle))
            {
                _valid = false;
                SetValidationBrush(FindBrush("BrushError"));
                StateTextBlock.Text = T("Status_CircularDependency");
                ResultCaptionTextBlock.Text = T("ExpressionEditor_Error") + ":";
                ResultTextBlock.Text = cycle;
                UpdateAcceptState();
                return;
            }

            ExpressionEvaluationResult result = ExpressionEngine.Evaluate(expression, _values);
            if (!result.Success)
            {
                ShowValidationError(result.ErrorMessage);
                return;
            }

            object displayValue = result.RawValue;
            if (_targetType.HasValue)
            {
                try
                {
                    displayValue = ParameterHelper.ConvertExpressionValue(result.RawValue, _targetType.Value);
                }
                catch (Exception ex)
                {
                    ShowValidationError(ex.Message);
                    return;
                }
            }

            _valid = true;
            StateTextBlock.Foreground = FindBrush("BrushSuccess");
            ResultCaptionTextBlock.Foreground = FindBrush("BrushTextSecondary");
            ResultTextBlock.Foreground = FindBrush("BrushTextSecondary");
            StateTextBlock.Text = T("Status_Valid");
            ResultCaptionTextBlock.Text = T("ExpressionEditor_CurrentValue") + ":";
            ResultTextBlock.Text = Convert.ToString(displayValue, CultureInfo.CurrentCulture);
            UpdateAcceptState();
        }

        private void ShowValidationError(string message)
        {
            _valid = false;
            SetValidationBrush(FindBrush("BrushError"));
            StateTextBlock.Text = T("Status_Invalid");
            ResultCaptionTextBlock.Text = T("ExpressionEditor_Error") + ":";
            ResultTextBlock.Text = message ?? string.Empty;
            UpdateAcceptState();
        }

        private void SetValidationBrush(Brush brush)
        {
            StateTextBlock.Foreground = brush;
            ResultCaptionTextBlock.Foreground = brush;
            ResultTextBlock.Foreground = brush;
        }

        private Brush FindBrush(string key) => FindResource(key) as Brush ?? Brushes.Black;

        private void UpdateAcceptState()
        {
            if (AcceptButton != null)
                AcceptButton.IsEnabled = _valid;
        }

        private void AcceptButton_Click(object sender, RoutedEventArgs e) => AcceptAndClose();

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            Accepted = false;
            Close();
        }

        private void AcceptAndClose()
        {
            ValidateExpression();
            if (!_valid)
                return;

            _accepting = true;
            Accepted = true;
            Close();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Accepted = false;
                Close();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Enter && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                AcceptAndClose();
                e.Handled = true;
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_accepting)
                Accepted = false;
        }

        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);

        private sealed class ReferenceEntry
        {
            public ReferenceEntry(string text, bool caretInside)
            {
                Text = text ?? string.Empty;
                CaretInside = caretInside;
            }

            public string Text { get; }
            public bool CaretInside { get; }
        }
    }
}
