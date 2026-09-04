using ModelScript.Localization;
using ModelScript.Application.Runtime;
using ModelScript.Application.Services;
using ModelScript.Graphics;
using ModelScript.Models.Results;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Commands.Groups;
using ModelScript.Scripting.Enums;
using ModelScript.Scripting.Models;
using OcctNet;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace ModelScript.Occt
{
    /// <summary>
    /// In-process OCCT modeling, preview, export and command-addressable scene workspace.
    /// Output commands are kept as independent branches so a command edit can rebuild only the
    /// affected dependency branches while preserving unrelated viewer objects and camera state.
    /// </summary>
    public sealed class OcctScriptWorkspace : IScriptExecutionRuntime, IViewportController, IModelExportController, ICommandSceneController, IDisposable
    {
        private static string T(string key, params object[] args) => LanguageManager.Instance.GetString(key, args);
        private readonly OcctPreviewControl _preview = new();
        private readonly Dictionary<string, OcctCommandBranch> _branches = new(StringComparer.OrdinalIgnoreCase);
        private string _activeScriptId;

        public string Name => "OCCT 7.9";
        public FrameworkElement View => _preview;
        public ViewportVisualStyle VisualStyle => _preview.VisualStyle;
        public bool HasModel => _branches.Count > 0 && _preview.HasModel;

        public void SetVisualStyle(ViewportVisualStyle style) => _preview.SetVisualStyle(style);
        public void SetStandardView(ViewportStandardView view) => _preview.SetStandardView(view);
        public void FitAll() => _preview.FitAll();
        public void Refresh() => _preview.Refresh();
        public void ClearScene() => Clear();
        public void ExportModel(string filePath) => _preview.ExportModel(filePath);

        public bool SetCommandVisible(string commandId, bool visible) => _preview.SetCommandVisible(commandId, visible);
        public bool IsolateCommand(string commandId) => _preview.IsolateCommand(commandId);
        public void ShowAllCommands() => _preview.ShowAllCommands();

        public ScriptRunResult Run(ScriptInfo script, IDictionary<string, object> parameterValues)
        {
            if (script == null) return ScriptRunResult.Fail(T("Runtime_ModelNull"));

            Dictionary<string, OcctCommandBranch> candidates = new(StringComparer.OrdinalIgnoreCase);
            try
            {
                using RuntimeParameterScope parameterScope = new RuntimeParameterScope(script, parameterValues);
                Dictionary<string, BaseCommand> commands = BuildCommandMap(script);
                List<BaseCommand> roots = GetOutputCommands(script, commands);

                foreach (BaseCommand root in roots)
                {
                    OcctCommandBranch branch = BuildBranch(root, commands);
                    candidates[root.Id] = branch;
                }

                List<OcctPreviewItem> items = candidates.Values.SelectMany(branch => branch.Items).ToList();
                if (items.Count == 0)
                    throw new InvalidOperationException(T("Runtime_NoOutputGeometry"));

                _preview.Display(items);
                ReplaceAllBranches(candidates);
                candidates.Clear();
                _activeScriptId = script.Id;
                return ScriptRunResult.Ok(T("Runtime_OcctBuildComplete", items.Count));
            }
            catch (Exception ex)
            {
                foreach (OcctCommandBranch branch in candidates.Values)
                    branch.Dispose();

                return ScriptRunResult.Fail(T("Runtime_OcctBuildFailed", ex.Message));
            }
        }

        public ScriptRunResult RefreshCommands(
            ScriptInfo script,
            IDictionary<string, object> parameterValues,
            IEnumerable<string> changedCommandIds)
        {
            if (script == null) return ScriptRunResult.Fail(T("Runtime_ModelNull"));

            HashSet<string> changed = new HashSet<string>(
                (changedCommandIds ?? Array.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)),
                StringComparer.OrdinalIgnoreCase);
            if (changed.Count == 0)
                return ScriptRunResult.Ok(T("Runtime_OcctBuildComplete", _branches.Values.Sum(x => x.Items.Count)));

            if (_branches.Count == 0 || !string.Equals(_activeScriptId, script.Id, StringComparison.OrdinalIgnoreCase))
                return Run(script, parameterValues);

            Dictionary<string, OcctCommandBranch> candidates = new(StringComparer.OrdinalIgnoreCase);
            try
            {
                using RuntimeParameterScope parameterScope = new RuntimeParameterScope(script, parameterValues);
                Dictionary<string, BaseCommand> commands = BuildCommandMap(script);

                if (changed.Any(id => !commands.ContainsKey(id)))
                    return Run(script, parameterValues);

                HashSet<string> affectedRoots = _branches.Values
                    .Where(branch => branch.Dependencies.Overlaps(changed))
                    .Select(branch => branch.RootCommandId)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                HashSet<string> currentRoots = GetOutputCommands(script, commands)
                    .Select(command => command.Id)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (!currentRoots.SetEquals(_branches.Keys))
                    return Run(script, parameterValues);

                if (affectedRoots.Count == 0)
                    return ScriptRunResult.Ok(T("Runtime_OcctBuildComplete", _branches.Values.Sum(x => x.Items.Count)));

                foreach (string rootId in affectedRoots)
                {
                    if (!commands.TryGetValue(rootId, out BaseCommand root))
                        return Run(script, parameterValues);
                    candidates[rootId] = BuildBranch(root, commands);
                }

                Dictionary<string, OcctCommandBranch> next = new Dictionary<string, OcctCommandBranch>(_branches, StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, OcctCommandBranch> pair in candidates)
                    next[pair.Key] = pair.Value;

                List<OcctPreviewItem> allItems = next.Values.SelectMany(branch => branch.Items).ToList();
                _preview.UpdateBranches(allItems, affectedRoots);

                foreach (string rootId in affectedRoots)
                {
                    if (_branches.TryGetValue(rootId, out OcctCommandBranch oldBranch))
                        oldBranch.Dispose();
                    _branches[rootId] = candidates[rootId];
                    candidates.Remove(rootId);
                }

                return ScriptRunResult.Ok(T("Runtime_OcctBuildComplete", allItems.Count));
            }
            catch (Exception ex)
            {
                foreach (OcctCommandBranch branch in candidates.Values)
                    branch.Dispose();
                return ScriptRunResult.Fail(T("Runtime_OcctBuildFailed", ex.Message));
            }
        }

        private static Dictionary<string, BaseCommand> BuildCommandMap(ScriptInfo script) =>
            (script.InputCommands ?? new List<BaseCommand>())
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Id))
                .GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        private static List<BaseCommand> GetOutputCommands(ScriptInfo script, Dictionary<string, BaseCommand> commands)
        {
            List<BaseCommand> roots = (script.OutputCommandIds ?? new List<string>())
                .Select(id => commands.TryGetValue(id, out BaseCommand command) ? command : null)
                .Where(command => command != null)
                .ToList();
            if (roots.Count == 0)
                roots = (script.InputCommands ?? new List<BaseCommand>()).Where(command => command != null).ToList();
            return roots;
        }

        private static OcctCommandBranch BuildBranch(BaseCommand root, Dictionary<string, BaseCommand> commands)
        {
            OcctModelingSession model = new OcctModelingSession();
            try
            {
                OcctGraphicRuntime runtime = new OcctGraphicRuntime(model);
                ScriptGraphicBuilder builder = new ScriptGraphicBuilder();
                GraphicBuildContext context = new GraphicBuildContext
                {
                    ResolveCommandById = id => !string.IsNullOrWhiteSpace(id) && commands.TryGetValue(id, out BaseCommand value) ? value : null
                };

                List<OcctPreviewItem> items = new List<OcctPreviewItem>();
                if (root.GetIsDraw())
                {
                    if (root is GroupCommand group)
                    {
                        foreach (string memberId in group.CommandIds ?? new List<string>())
                        {
                            if (!commands.TryGetValue(memberId, out BaseCommand member) || member == null || !member.GetIsDraw())
                                continue;
                            IReadOnlyList<IGraphicEntity> memberBuilt = builder.CreateGraphics(member, runtime, context);
                            memberBuilt = ScriptGraphicBuilder.ApplyCommandTransforms(group, memberBuilt, runtime);
                            AddPreviewItems(items, root.Id, model, member, memberBuilt);
                        }
                    }
                    else
                    {
                        AddPreviewItems(items, root.Id, model, root, builder.CreateGraphics(root, runtime, context));
                    }
                }

                return new OcctCommandBranch
                {
                    RootCommandId = root.Id,
                    Model = model,
                    Items = items,
                    Dependencies = CollectDependencies(root, commands)
                };
            }
            catch
            {
                model.Dispose();
                throw;
            }
        }

        private static HashSet<string> CollectDependencies(BaseCommand root, Dictionary<string, BaseCommand> commands)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Stack<BaseCommand> pending = new Stack<BaseCommand>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                BaseCommand command = pending.Pop();
                if (command == null || string.IsNullOrWhiteSpace(command.Id) || !result.Add(command.Id))
                    continue;

                foreach (string referenceId in ScriptCommandReferenceService.GetReferencedCommandIds(command))
                {
                    if (commands.TryGetValue(referenceId, out BaseCommand dependency) && dependency != null)
                        pending.Push(dependency);
                }
            }

            return result;
        }

        private static void AddPreviewItems(
            List<OcctPreviewItem> items,
            string branchId,
            OcctModelingSession model,
            BaseCommand command,
            IReadOnlyList<IGraphicEntity> built)
        {
            int index = 0;
            foreach (OcctGraphicEntity entity in (built ?? Array.Empty<IGraphicEntity>()).OfType<OcctGraphicEntity>())
            {
                if (!entity.Shape.IsValid) continue;
                int itemIndex = ++index;
                items.Add(new OcctPreviewItem
                {
                    BranchId = branchId,
                    CommandId = command.Id,
                    SceneKey = branchId + ":" + command.Id + ":" + itemIndex.ToString(CultureInfo.InvariantCulture),
                    Name = string.IsNullOrWhiteSpace(command.Name) ? command.GetType().Name : command.Name,
                    Color = command.Color,
                    Index = itemIndex,
                    SourceModel = model,
                    Shape = entity.Shape
                });
            }
        }

        private void ReplaceAllBranches(Dictionary<string, OcctCommandBranch> candidates)
        {
            foreach (OcctCommandBranch branch in _branches.Values)
                branch.Dispose();
            _branches.Clear();

            foreach (KeyValuePair<string, OcctCommandBranch> pair in candidates)
                _branches[pair.Key] = pair.Value;
        }

        public void Clear()
        {
            _preview.Clear();
            foreach (OcctCommandBranch branch in _branches.Values)
                branch.Dispose();
            _branches.Clear();
            _activeScriptId = null;
        }

        public void Dispose() => Clear();

        private sealed class RuntimeParameterScope : IDisposable
        {
            private readonly ScriptInfo _script;
            private readonly List<ScriptParameterInfo> _originalParameters;

            public RuntimeParameterScope(ScriptInfo script, IDictionary<string, object> parameterValues)
            {
                _script = script ?? throw new ArgumentNullException(nameof(script));
                _originalParameters = script.ScriptParameterInfos ?? new List<ScriptParameterInfo>();
                if (parameterValues == null)
                    return;

                _script.ScriptParameterInfos = _originalParameters
                    .Where(parameter => parameter != null)
                    .Select(parameter => new ScriptParameterInfo
                    {
                        Name = parameter.Name,
                        ParameterType = parameter.ParameterType,
                        DefaultValue = parameterValues.TryGetValue(parameter.Name ?? string.Empty, out object value)
                            ? FormatRuntimeValue(value, parameter.ParameterType)
                            : parameter.DefaultValue,
                        Group = parameter.Group,
                        Description = parameter.Description,
                        ScriptId = parameter.ScriptId
                    })
                    .ToList();
                ScriptModelContextService.Normalize(_script);
            }

            public void Dispose()
            {
                if (ReferenceEquals(_script.ScriptParameterInfos, _originalParameters))
                    return;
                _script.ScriptParameterInfos = _originalParameters;
                ScriptModelContextService.Normalize(_script);
            }

            private static string FormatRuntimeValue(object value, ParameterTypeEnum type)
            {
                if (value == null) return string.Empty;
                return type switch
                {
                    ParameterTypeEnum.Integer => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                    ParameterTypeEnum.Double => Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("G17", CultureInfo.InvariantCulture),
                    ParameterTypeEnum.Degree => Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("G17", CultureInfo.InvariantCulture),
                    ParameterTypeEnum.Boolean => Convert.ToBoolean(value, CultureInfo.InvariantCulture) ? "true" : "false",
                    _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
                };
            }
        }
    }
}
