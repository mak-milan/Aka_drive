using UnityEditor;
using UnityEngine;
using System.IO;
using MCPForUnity.Editor.Services.Transport.Transports;

// Used only by Tools/scene.py. This bridge never runs in the standalone player.
public static class OkaMcp
{
    public static void Start()
    {
        if (!Application.isBatchMode) return;
        StdioBridgeHost.StartAutoConnect();
        var deadline = EditorApplication.timeSinceStartup + 180;
        Debug.Log("OKA_MCP_READY " + StdioBridgeHost.GetCurrentPort());
        EditorApplication.update += () =>
        {
            if (File.Exists("Logs/mcp.done") || EditorApplication.timeSinceStartup > deadline)
                EditorApplication.Exit(0);
        };
    }
}
