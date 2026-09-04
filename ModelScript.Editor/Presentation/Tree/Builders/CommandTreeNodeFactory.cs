using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Transforms;
using ModelScript.Scripting.Models;
using ModelScript.Application.Services;
using System.Windows.Controls;

namespace ModelScript.Presentation.Tree.Builders
{
    /// <summary>
    /// Command tree node factory for the right panel.
    /// Creates parameter, command, and transform nodes uniformly, avoiding duplicated TreeViewItem construction code in the window layer.
    /// </summary>
    public sealed class CommandTreeNodeFactory
    {
        private readonly ScriptNameService _scriptNameService;

        public CommandTreeNodeFactory()
            : this(new ScriptNameService())
        {
        }

        public CommandTreeNodeFactory(ScriptNameService scriptNameService)
        {
            _scriptNameService = scriptNameService ?? new ScriptNameService();
        }

        public TreeViewItem CreateParameterNode(ScriptParameterInfo parameter)
        {
            TreeViewItem item = new TreeViewItem { Tag = parameter };
            TreeNodeHeaderService.SetHeader(item, _scriptNameService.GetParameterDisplayName(parameter), true);
            return item;
        }

        public static TreeViewItem CreateExpressionNode(ScriptExpressionInfo expression)
        {
            TreeViewItem item = new TreeViewItem { Tag = expression };
            TreeNodeHeaderService.SetHeader(item, expression?.Name ?? string.Empty, true);
            return item;
        }

        public TreeViewItem CreateCommandNode(BaseCommand command)
        {
            TreeViewItem item = new TreeViewItem { Tag = command };
            TreeNodeHeaderService.SetHeader(item, _scriptNameService.GetCommandDisplayName(command), true);
            return item;
        }

        public TreeViewItem CreateCommandNode(BaseCommand command, string header)
        {
            TreeViewItem item = new TreeViewItem { Tag = command };
            TreeNodeHeaderService.SetHeader(item, string.IsNullOrWhiteSpace(header) ? _scriptNameService.GetCommandDisplayName(command) : header, true);
            return item;
        }

        public TreeViewItem CreateTransformNode(BaseTransformCommand transform)
        {
            TreeViewItem item = new TreeViewItem { Tag = transform };
            TreeNodeHeaderService.SetHeader(item, _scriptNameService.GetTransformTreeDisplayName(transform), true);
            return item;
        }

        public TreeViewItem CreateTransformNode(BaseTransformCommand transform, string header)
        {
            TreeViewItem item = new TreeViewItem { Tag = transform };
            TreeNodeHeaderService.SetHeader(item, string.IsNullOrWhiteSpace(header) ? _scriptNameService.GetTransformTreeDisplayName(transform) : header, true);
            return item;
        }
    }
}

