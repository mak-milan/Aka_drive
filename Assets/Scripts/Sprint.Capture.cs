#if OKA_CAPTURE
using System.Collections;
using System.IO;
using UnityEngine;

namespace Oka
{
    // Test build only. This input harness and all switches are excluded from release builds.
    public sealed partial class Sprint
    {
        string action;
        string folder;
        RenderTexture frame;
        // A minimized Windows player suppresses OnGUI. Provide an offscreen IMGUI
        // container for screenshot tests on the pinned editor version only.
        void RenderHud()
        {
            var gui=typeof(GUIUtility);
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
            object state=System.Activator.CreateInstance(gui.Assembly.GetType("UnityEngine.ObjectGUIState"),true);
            var getter=typeof(Event).GetProperty("currentGetter",flags|System.Reflection.BindingFlags.Public);
            var setter=typeof(Event).GetProperty("currentSetter",flags|System.Reflection.BindingFlags.Public);
            var prevGet=getter.GetValue(null);
            var prevSet=setter.GetValue(null);
            Event current=new Event {type=EventType.Repaint};
            getter.SetValue(null,(System.Func<Event>)(()=>current));
            setter.SetValue(null,(System.Action<Event>)(e=>current=e));
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            gui.GetMethod("BeginContainer",flags).Invoke(null,new[]{state});
            try
            {
                gui.GetMethod("ResetGlobalState",flags).Invoke(null,null);
                GUI.skin=null;
                GUI.BeginGroup(new Rect(0,0,Screen.width,Screen.height));
                OnGUI();
                GUI.EndGroup();
            }
            finally
            {
                gui.GetMethod("EndContainer",flags).Invoke(null,null);
                getter.SetValue(null,prevGet);
                setter.SetValue(null,prevSet);
                GL.PopMatrix();
                (state as System.IDisposable)?.Dispose();
            }
        }
        void InitCapture()
        {
            folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Logs"));
            string[] args=System.Environment.GetCommandLineArgs();
            int a=System.Array.IndexOf(args,"-oka-test");
            if(a<0)return;
            action=args[a+1];
            frame=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            frame.antiAliasing=4;
            frame.Create();
            main.targetTexture=frame;
            StartCoroutine(CaptureRun());
        }
        IEnumerator Shot(string name)
        {
            for(int i=0;i<8;i++)yield return null;
            yield return new WaitForEndOfFrame();
            if(rear.enabled)rear.Render();
            main.Render();
            RenderTexture.active=frame;
            try {RenderHud();}catch(System.Exception e){Debug.LogException(e);}
            var img=new Texture2D(frame.width,frame.height,TextureFormat.RGB24,false);
            img.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0);
            img.Apply();
            RenderTexture.active=null;
            File.WriteAllBytes(Path.Combine(folder,name+".png"),img.EncodeToPNG());
            Destroy(img);
            Debug.Log("OKA_CAPTURE "+name);
        }
        IEnumerator CaptureRun()
        {
            yield return null;
            main.Render();
            RenderTexture.active=frame;
            RenderHud();
            RenderTexture.active=null;
            yield return null;
            if(action=="visual")
            {
                yield return Shot("Menu");
                Inspect(); Panel(0);Panel(1);Panel(2);
                yield return new WaitForSecondsRealtime(1.1f);
                yield return Shot("Inspect");
                Home();Friends();
                yield return Shot("Invite");
                Home();Race();
                yield return Shot("Start");
                for(int i=0;i<576;i++)drive.Step(course,Keys.Gas,false);
                yield return Shot("Race");
                CameraMode();CameraMode();
                yield return Shot("Cockpit");
                Pause();yield return Shot("Pause");
            }
            else
            {
                bool host=action=="host";
                Friends();
                string path=Path.Combine(folder,"local-test.txt");
                if(host)
                {
                    driver="Макс";room=new Room(course);room.Create(driver,1,0,true);
                    File.WriteAllText(path,room.Invite("127.0.0.1"));
                }
                else
                {
                    driver="Аня";color=5;car.SetColor(color);invite=File.ReadAllText(path);OpenRoom(false);
                }
                double end=Now+35;
                while(room!=null && room.Count<2 && Now<end)yield return null;
                if(room==null||room.Count<2){Debug.LogError("No second pilot "+error);Application.Quit(1);yield break;}
                yield return Shot(action+"-lobby");
                if(host){yield return new WaitForSecondsRealtime(1);room.Begin(Now);}
                while(room!=null && !room.Racing && Now<end)yield return null;
                yield return Shot(action+"-grid");
                while(room!=null && room.Clock<4 && Now<end)yield return null;
                yield return Shot(action+"-race");
                if(room==null || room.Count<2 || room.Me.Car.Path<=0 || room.Players[1-room.MySlot].Car.Path<=0)
                    Debug.LogError("Multiplayer race failed");
                else Debug.Log("OKA_CONNECTED racers="+room.Count+" path="+room.Me.Car.Path+" opponent="+room.Players[1-room.MySlot].Car.Path);
                yield return new WaitForSecondsRealtime(1.5f);
            }
            Application.Quit();
        }
    }
}
#endif
