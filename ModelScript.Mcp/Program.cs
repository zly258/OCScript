using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace ModelScript.Mcp
{
    internal static class Program
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public static async Task Main()
        {
            string line;
            while ((line = await Console.In.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                RpcRequest request = null;
                try { request = JsonSerializer.Deserialize<RpcRequest>(line, JsonOptions); }
                catch { }
                if (request == null || string.IsNullOrWhiteSpace(request.Method)) continue;
                if (request.Method.StartsWith("notifications/", StringComparison.OrdinalIgnoreCase)) continue;

                object result;
                try
                {
                    result = await HandleAsync(request).ConfigureAwait(false);
                    Write(new RpcResponse { Id = request.Id, Result = result });
                }
                catch (Exception ex)
                {
                    Write(new RpcResponse { Id = request.Id, Error = new RpcError { Code = -32000, Message = ex.Message } });
                }
            }
        }

        private static async Task<object> HandleAsync(RpcRequest request)
        {
            return request.Method switch
            {
                "initialize" => new { protocolVersion = "2024-11-05", capabilities = new { tools = new { } }, serverInfo = new { name = "ModelScript.Mcp", version = "1.0.0" } },
                "tools/list" => new { tools = Tools },
                "tools/call" => await CallToolAsync(request.Params).ConfigureAwait(false),
                _ => throw new InvalidOperationException("Unsupported MCP method: " + request.Method)
            };
        }

        private static async Task<object> CallToolAsync(JsonElement parameters)
        {
            string name = parameters.GetProperty("name").GetString() ?? string.Empty;
            string payload = null;
            if (parameters.TryGetProperty("arguments", out JsonElement args))
            {
                if (args.TryGetProperty("scriptJson", out JsonElement scriptJson)) payload = scriptJson.GetString();
                else if (args.TryGetProperty("commandId", out JsonElement commandId)) payload = commandId.GetString();
            }

            string action = name switch
            {
                "get_status" => "status",
                "get_script" => "get_script",
                "replace_script" => "replace_script",
                "run" => "run",
                "save" => "save",
                "list_command_types" => "list_commands",
                "select_command" => "select_command",
                _ => throw new InvalidOperationException("Unsupported tool: " + name)
            };

            string text = await ModelScriptPipeClient.InvokeAsync(action, payload).ConfigureAwait(false);
            return new { content = new[] { new { type = "text", text } }, isError = false };
        }

        private static readonly object[] Tools =
        {
            Tool("get_status", "Get the running ModelScript editor status.", null),
            Tool("get_script", "Get the currently selected ModelScript JSON.", null),
            Tool("replace_script", "Replace the current script JSON in the running editor.", new { type = "object", properties = new { scriptJson = new { type = "string" } }, required = new[] { "scriptJson" } }),
            Tool("run", "Run and refresh the current script.", null),
            Tool("save", "Save the current script.", null),
            Tool("list_command_types", "List supported command and transform type ids.", null),
            Tool("select_command", "Select a command by 32-character hex id.", new { type = "object", properties = new { commandId = new { type = "string" } }, required = new[] { "commandId" } })
        };

        private static object Tool(string name, string description, object inputSchema) => new { name, description, inputSchema = inputSchema ?? new { type = "object", properties = new { } } };
        private static void Write(RpcResponse response) => Console.Out.WriteLine(JsonSerializer.Serialize(response, JsonOptions));

        private sealed class RpcRequest { public JsonElement Id { get; set; } public string Method { get; set; } public JsonElement Params { get; set; } }
        private sealed class RpcResponse { public string Jsonrpc { get; set; } = "2.0"; public JsonElement Id { get; set; } public object Result { get; set; } public RpcError Error { get; set; } }
        private sealed class RpcError { public int Code { get; set; } public string Message { get; set; } }
    }
}
