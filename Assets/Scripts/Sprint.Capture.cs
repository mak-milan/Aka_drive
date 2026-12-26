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
            if(action=="cars")
            {
                muted=motor.Muted=false;
                SelectRace(false,1);view=0;miniMap=true;
                Choose(Vehicle.Aka);Paint(1);yield return Shot("Aka");
                Choose(Vehicle.Chirik);Paint(0);yield return Shot("Chirik");
                page=Page.Settings;yield return Shot("CarSettings");
                Inspect();angle=-1.55f;yield return Shot("Side");
                Debug.Log("OKA_AUDIO Chirik "+motor.Peak);motor.Peak=0;
                Panel(0);car.Animate(null,1,false);yield return Shot("Doors");
                Panel(0);Panel(1);car.Animate(null,1,false);yield return Shot("Bonnet");
                Panel(1);Panel(2);car.Animate(null,1,false);yield return Shot("Boot");
                Panel(0);Panel(1);car.Animate(null,1,false);yield return Shot("All");
                Inspect();angle=-.65f;Paint(5);yield return Shot("Tail");
                angle=-2.32f;elevation=.22f;yield return Shot("Blue");
                angle=-2.25f;elevation=.26f;radius=4.72f;
                for(int i=0;i<3;i++)car.Open[i]=true;
                car.Animate(null,1,false);yield return Shot("BlueOpen");
                Race();yield return Shot("SedanRace");CameraMode();yield return Shot("SedanHood");
                CameraMode();yield return Shot("SedanCabin");
                Home();Choose(Vehicle.Aka);Paint(1);Inspect();
                Panel(0);Panel(1);Panel(2);car.Animate(null,1,false);yield return Shot("AkaOpen");
                motor.Peak=0;yield return new WaitForSecondsRealtime(.32f);
                Debug.Log("OKA_AUDIO Aka "+motor.Peak);
                Home();Race();yield return Shot("AkaCabin");
            }
            else if(action=="visual")
            {
                Choose(Vehicle.Aka);
                SelectRace(false,1);view=0;miniMap=true;Paint(1);
                yield return Shot("Menu");
                SelectRace(true,3);Paint(3);
                page=Page.Settings;
                ChangeVolume(-1);ToggleSound();ChangeVolume(1);
                CameraMode();CameraMode();CameraMode();
                Debug.Log($"OKA_SETTINGS camera={view} mute={muted} volume={volume} gain={motor.Volume} city={course.City} laps={laps} paint={color}");
                if(view!=0 || muted || motor.Muted || volume<=0 || !Mathf.Approximately(motor.Volume,volume/10f) ||
                    !course.City || laps!=3 || color!=3)
                {
                    Debug.LogError("Settings preview failed");Application.Quit(1);yield break;
                }
                yield return Shot("Settings");
                Home();yield return Shot("YarMenu");
                Race();yield return Shot("YarStart");
                foreach(int metres in new[]{116,205,249,345,545,860,970,1240,1600,1810,2040,2108,2125,2180,2250,2375,2445})
                {
                    drive.S=drive.Path=metres;
                    drive.Cleared=System.Array.FindAll(course.Gates,g=>g<metres).Length;
                    drive.Started=true;drive.Recover(course);heading=drive.Yaw;
                    drive.Time=metres/21f;
                    drive.Speed=16;shownGate=drive.Cleared;flash=0;
                    yield return Shot("Yar"+metres);
                }
                drive.S=12;drive.Path=course.Length+12;drive.Cleared=8;
                drive.Recover(course);heading=drive.Yaw;
                yield return Shot("YarLap");
                Pause();yield return Shot("YarPause");
                Pause();CameraMode();CameraMode();miniMap=false;
                yield return Shot("YarCockpit");
                miniMap=true;view=0;
                Home();SelectRace(false,1);Paint(1);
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
                view=0;muted=motor.Muted=false;Paint(host?1:5);miniMap=true;
                Choose(host?Vehicle.Aka:Vehicle.Chirik);
                Friends();
                string path=Path.Combine(folder,"local-test.txt");
                if(host)
                {
                    driver="Макс";room=new Room(lake,city,true,3);room.Create(driver,1,0,true);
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
                if(room==null || room.Count<2 || room.Me.Car.Path<=0 || room.Players[1-room.MySlot].Car.Path<=0 ||
                    !course.City || laps!=3 || room.Me.Car.Laps!=3 || !cityModel.activeSelf || landscape.activeSelf ||
                    car.Sedan==host || rivals[1-room.MySlot].Sedan!=host)
                    Debug.LogError("Multiplayer race failed");
                else Debug.Log("OKA_CONNECTED racers="+room.Count+" path="+room.Me.Car.Path+" opponent="+room.Players[1-room.MySlot].Car.Path);
                yield return new WaitForSecondsRealtime(1.5f);
            }
            Application.Quit();
        }
    }
}
#endif
