using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ModelScript.Mcp
{
    internal static class ModelScriptPipeClient
    {
        private const string PipeName = "ModelScript.Agent.v1";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public static async Task<string> InvokeAsync(string action, string payload = null, CancellationToken cancellationToken = default)
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(3));
            using NamedPipeClientStream pipe = new(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                await pipe.ConnectAsync(timeout.Token).ConfigureAwait(false);
                using StreamReader reader = new(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
                using StreamWriter writer = new(pipe, new UTF8Encoding(false), 4096, leaveOpen: true) { AutoFlush = true };
                await writer.WriteLineAsync(JsonSerializer.Serialize(new AgentRequest { Action = action, Payload = payload }, JsonOptions)).ConfigureAwait(false);
                string line = await reader.ReadLineAsync(timeout.Token).ConfigureAwait(false);
                AgentResponse response = JsonSerializer.Deserialize<AgentResponse>(line ?? string.Empty, JsonOptions);
                if (response == null) throw new InvalidOperationException("ModelScript returned an invalid response.");
                if (!response.Success) throw new InvalidOperationException(response.Error ?? "ModelScript rejected the request.");
                return response.Result ?? string.Empty;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new InvalidOperationException("ModelScript is not running or its local agent endpoint did not respond within 3 seconds.");
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException("ModelScript is not running or its local agent endpoint is unavailable: " + ex.Message, ex);
            }
        }

        private sealed class AgentRequest { public string Action { get; set; } public string Payload { get; set; } }
        private sealed class AgentResponse { public bool Success { get; set; } public string Result { get; set; } public string Error { get; set; } }
    }
}
