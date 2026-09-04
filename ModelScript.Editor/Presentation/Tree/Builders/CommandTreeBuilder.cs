using ModelScript.Application.Services;
using ModelScript.Localization;
using ModelScript.Presentation.Tree.Models;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Transforms;
using System;
using System.Windows.Controls;

namespace ModelScript.Presentation.Tree.Builders
{
    /// <summary>Model tree: info, parameters, expressions and commands. Command-local transforms are nested below their owner.</summary>
    public sealed class CommandTreeBuilder
    {
        private readonly CommandTreeNodeFactory _nodeFactory;
        public CommandTreeBuilder() : this(new CommandTreeNodeFactory()) { }
        public CommandTreeBuilder(CommandTreeNodeFactory nodeFactory) => _nodeFactory = nodeFactory ?? new CommandTreeNodeFactory();

        public void Build(TreeView treeView, ScriptInfo scriptInfo,
            Func<BaseCommand, string> getDefaultCommandName,
            Func<BaseTransformCommand, string> getDefaultTransformName,
            out TreeViewItem infoNode, out TreeViewItem parameterNode, out TreeViewItem expressionNode,
            out TreeViewItem shapeNode)
        {
            treeView.Items.Clear();
            infoNode = parameterNode = expressionNode = shapeNode = null;
            if (scriptInfo == null) return;

            ScriptModelContextService.Normalize(scriptInfo);
            infoNode = new TreeViewItem { Tag = scriptInfo };
            parameterNode = new TreeViewItem { Tag = "ParametersRoot" };
            expressionNode = new TreeViewItem { Tag = "ExpressionsRoot" };
            shapeNode = new TreeViewItem { Tag = new ScriptShapeRootInfo(scriptInfo) };
            TreeNodeHeaderService.SetHeader(infoNode, LanguageManager.Instance.GetString("Node_Info"), false);
            TreeNodeHeaderService.SetHeader(parameterNode, LanguageManager.Instance.GetString("Node_Parameters"), false);
            TreeNodeHeaderService.SetHeader(expressionNode, LanguageManager.Instance.GetString("Node_Expressions"), false);
            TreeNodeHeaderService.SetHeader(shapeNode, LanguageManager.Instance.GetString("Node_Shapes"), false);
            treeView.Items.Add(infoNode);
            treeView.Items.Add(parameterNode);
            treeView.Items.Add(expressionNode);
            treeView.Items.Add(shapeNode);

            foreach (ScriptParameterInfo parameter in scriptInfo.ScriptParameterInfos)
                parameterNode.Items.Add(_nodeFactory.CreateParameterNode(parameter));
            foreach (ScriptExpressionInfo expression in scriptInfo.ScriptExpressions)
                expressionNode.Items.Add(CommandTreeNodeFactory.CreateExpressionNode(expression));

            foreach (BaseCommand command in scriptInfo.InputCommands)
            {
                if (string.IsNullOrWhiteSpace(command.Name)) command.Name = getDefaultCommandName(command);
                TreeViewItem commandNode = _nodeFactory.CreateCommandNode(command);
                shapeNode.Items.Add(commandNode);
                foreach (BaseTransformCommand transform in command.Transforms ?? new System.Collections.Generic.List<BaseTransformCommand>())
                {
                    if (string.IsNullOrWhiteSpace(transform.Name) || transform.Name == transform.GetType().Name)
                        transform.Name = getDefaultTransformName(transform);
                    commandNode.Items.Add(_nodeFactory.CreateTransformNode(transform));
                }
                commandNode.IsExpanded = commandNode.Items.Count > 0;
            }

            infoNode.IsSelected = true;
            parameterNode.IsExpanded = expressionNode.IsExpanded = shapeNode.IsExpanded = true;
        }
    }
}
