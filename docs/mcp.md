# ModelScript MCP

`ModelScript.Mcp.exe` is a separate MCP stdio server for VS Code, Cursor, and other agents.

The MCP process does not load a detached model. It connects to the currently running `ModelScript.exe` through the local named pipe `ModelScript.Agent.v1` and operates the open editor state.

Example configuration:

```json
{
  "mcpServers": {
    "modelscript": {
      "command": "C:/Path/To/ModelScript.Mcp.exe"
    }
  }
}
```

Start `ModelScript.exe` first, open or select a script, then let the agent call the MCP tools.

Available tools:

- `get_status`
- `get_script`
- `replace_script`
- `run`
- `save`
- `list_command_types`
- `select_command`
