using ModelScript.Application.Agent;
using ModelScript.Scripting.Commands;
using ModelScript.Scripting.Factories;
using ModelScript.Scripting.Models;
using ModelScript.Scripting.Serialization;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace ModelScript.Presentation.Windows
{
    public partial class ModelEditorWindow
    {
        private ModelScriptAgentPipeServer _agentPipeServer;

        private void InitializeAgentEndpoint()
        {
            if (_agentPipeServer != null) return;
            _agentPipeServer = new ModelScriptAgentPipeServer(HandleAgentRequestAsync);
            _agentPipeServer.Start();
            Closed += (sender, args) =>
            {
                _agentPipeServer?.Dispose();
                _agentPipeServer = null;
            };
        }

        private Task<ModelScriptAgentResponse> HandleAgentRequestAsync(ModelScriptAgentRequest request)
        {
            TaskCompletionSource<ModelScriptAgentResponse> source = new();
            Dispatcher.BeginInvoke(DispatcherPriority.Send, new Action(() =>
            {
                try { source.SetResult(HandleAgentRequest(request)); }
                catch (Exception ex) { source.SetResult(ModelScriptAgentResponse.Fail(ex.Message)); }
            }));
            return source.Task;
        }

        private ModelScriptAgentResponse HandleAgentRequest(ModelScriptAgentRequest request)
        {
            string action = request?.Action ?? string.Empty;
            return action switch
            {
                "status" => ModelScriptAgentResponse.Ok(BuildAgentStatus()),
                "get_script" => ModelScriptAgentResponse.Ok(ScriptJsonSerializer.Serialize(GetRequiredAgentScript())),
                "replace_script" => ReplaceAgentScript(request.Payload),
                "run" => RunAgentScript(),
                "save" => SaveAgentScript(),
                "list_commands" => ModelScriptAgentResponse.Ok(BuildCommandTypeList()),
                "select_command" => SelectAgentCommand(request.Payload),
                _ => ModelScriptAgentResponse.Fail("Unsupported agent action: " + action)
            };
        }

        private ScriptInfo GetRequiredAgentScript() => GetSelectedScript() ?? throw new InvalidOperationException("No script is selected in ModelScript.");

        private string BuildAgentStatus()
        {
            ScriptInfo script = GetSelectedScript();
            return JsonSerializer.Serialize(new { running = true, hasScript = script != null, scriptId = script?.Id ?? string.Empty, scriptName = script?.Name ?? string.Empty, dirty = _isDirty });
        }

        private ModelScriptAgentResponse ReplaceAgentScript(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return ModelScriptAgentResponse.Fail("scriptJson is empty.");
            if (TvScripts.SelectedItem is not System.Windows.Controls.TreeViewItem item || item.Tag is not ScriptInfo current) return ModelScriptAgentResponse.Fail("No script is selected in ModelScript.");
            ScriptInfo replacement = ScriptJsonSerializer.Deserialize(json);
            if (!string.Equals(replacement.Id, current.Id, StringComparison.OrdinalIgnoreCase)) return ModelScriptAgentResponse.Fail("Replacement script id must match the current script id.");
            item.Tag = replacement;
            TreeNodeHeaderService.SetHeader(item, replacement.Name);
            BuildCommandTree();
            MarkDirty();
            RunSelectedScript();
            return ModelScriptAgentResponse.Ok("Script replaced.");
        }

        private ModelScriptAgentResponse RunAgentScript()
        {
            RunSelectedScript();
            return ModelScriptAgentResponse.Ok(StatusText.Text ?? string.Empty);
        }

        private ModelScriptAgentResponse SaveAgentScript()
        {
            bool saved = TrySaveSelectedScript(true);
            return saved ? ModelScriptAgentResponse.Ok("Saved.") : ModelScriptAgentResponse.Fail(StatusText.Text ?? "Save failed.");
        }

        private static string BuildCommandTypeList()
        {
            return JsonSerializer.Serialize(new
            {
                commands = SupportedCommandCatalog.CommandTypes.Select(ScriptCommandFactory.GetCommandTypeId).ToArray(),
                transforms = SupportedCommandCatalog.TransformTypes.Select(ScriptCommandFactory.GetTransformTypeId).ToArray()
            });
        }

        private ModelScriptAgentResponse SelectAgentCommand(string commandId)
        {
            if (string.IsNullOrWhiteSpace(commandId)) return ModelScriptAgentResponse.Fail("commandId is empty.");
            ScriptInfo script = GetRequiredAgentScript();
            BaseCommand command = script.InputCommands?.FirstOrDefault(x => string.Equals(x.Id, commandId, StringComparison.OrdinalIgnoreCase));
            if (command == null) return ModelScriptAgentResponse.Fail("Command was not found: " + commandId);
            SelectCommandTreeObject(command);
            return ModelScriptAgentResponse.Ok("Selected command " + commandId + ".");
        }
    }
}
