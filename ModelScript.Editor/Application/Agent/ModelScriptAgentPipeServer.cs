using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ModelScript.Application.Agent
{
    internal sealed class ModelScriptAgentRequest
    {
        public string Action { get; set; }
        public string Payload { get; set; }
    }

    internal sealed class ModelScriptAgentResponse
    {
        public bool Success { get; set; }
        public string Result { get; set; }
        public string Error { get; set; }
        public static ModelScriptAgentResponse Ok(string result = "") => new() { Success = true, Result = result ?? string.Empty };
        public static ModelScriptAgentResponse Fail(string error) => new() { Success = false, Error = error ?? string.Empty };
    }

    internal sealed class ModelScriptAgentPipeServer : IDisposable
    {
        internal const string PipeName = "ModelScript.Agent.v1";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly Func<ModelScriptAgentRequest, Task<ModelScriptAgentResponse>> _handler;
        private readonly CancellationTokenSource _cts = new();
        private Task _serverTask;

        public ModelScriptAgentPipeServer(Func<ModelScriptAgentRequest, Task<ModelScriptAgentResponse>> handler)
        {
            _handler = handler ?? throw new ArgumentNullException(nameof(handler));
        }

        public void Start()
        {
            _serverTask ??= Task.Run(() => RunAsync(_cts.Token));
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    using NamedPipeServerStream pipe = new(PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    await pipe.WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
                    await ProcessClientAsync(pipe, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
                catch { if (cancellationToken.IsCancellationRequested) break; }
            }
        }

        private async Task ProcessClientAsync(Stream pipe, CancellationToken cancellationToken)
        {
            using StreamReader reader = new(pipe, new UTF8Encoding(false), false, 4096, leaveOpen: true);
            using StreamWriter writer = new(pipe, new UTF8Encoding(false), 4096, leaveOpen: true) { AutoFlush = true };
            ModelScriptAgentResponse response;
            try
            {
                string line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
                ModelScriptAgentRequest request = string.IsNullOrWhiteSpace(line) ? null : JsonSerializer.Deserialize<ModelScriptAgentRequest>(line, JsonOptions);
                response = request == null ? ModelScriptAgentResponse.Fail("Agent request is invalid.") : await _handler(request).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                response = ModelScriptAgentResponse.Fail(ex.Message);
            }
            await writer.WriteLineAsync(JsonSerializer.Serialize(response ?? ModelScriptAgentResponse.Fail("No response."), JsonOptions)).ConfigureAwait(false);
        }

        public void Dispose()
        {
            _cts.Cancel();
            _cts.Dispose();
        }
    }
}
