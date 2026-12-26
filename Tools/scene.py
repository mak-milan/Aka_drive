"""Create the source scene once, or validate the current scene through MCP for Unity."""
import asyncio, json, os, pathlib, subprocess, sys, time
from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client

root = pathlib.Path(__file__).resolve().parents[1]
os.chdir(root)
os.environ.update(UNITY_MCP_DISABLE_TELEMETRY='1', PYTHONUTF8='1')
log = root / 'Logs/mcp.log'
done = root / 'Logs/mcp.done'
scene = root / 'Assets/Scenes/Lake.unity'
server = pathlib.Path(sys.executable).with_name('mcp-for-unity.exe')

async def work():
    async with stdio_client(StdioServerParameters(command=str(server), args=['--transport','stdio'],env=dict(os.environ))) as (read,write):
        async with ClientSession(read,write) as session:
            await session.initialize()
            async def tool(method, **args):
                result = await session.call_tool(method,args)
                for c in result.content:
                    print(c.text[:1600],flush=True)
                    if result.isError or '"success":false' in c.text.replace(' ',''):
                        raise RuntimeError(c.text)
            if not scene.exists():
                await tool('manage_scene',action='create',name='Lake',path='Assets/Scenes')
                for name in ['Oka Sprint','Lake Pass','VAZ-1111']:
                    await tool('manage_gameobject',action='create',name=name)
                await tool('manage_scene',action='save',path='Assets/Scenes',name='Lake')
            else:
                await tool('manage_scene',action='load',name='Lake',path='Assets/Scenes')
            await tool('manage_scene',action='get_hierarchy',page_size=10)
            await tool('manage_scene',action='validate')

if __name__ == '__main__':
    log.parent.mkdir(exist_ok=True)
    done.unlink(missing_ok=True)
    log.unlink(missing_ok=True)
    unity = os.environ.get('UNITY_EXE',r'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe')
    proc = subprocess.Popen([unity,'-projectPath',str(root),'-batchmode','-nographics','-logFile',str(log),'-executeMethod','OkaMcp.Start'],creationflags=subprocess.CREATE_NO_WINDOW)
    try:
        for i in range(150):
            if proc.poll() is not None: raise RuntimeError(log.read_text(errors='replace')[-1500:])
            if log.exists() and 'OKA_MCP_READY' in log.read_text(errors='replace'): break
            time.sleep(1)
        else: raise TimeoutError('Unity MCP was not ready')
        asyncio.run(work())
    finally:
        done.touch()
        proc.wait(timeout=45)
