using System;
using System.Collections.Generic;
using System.Net.Sockets;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Oka
{
    public sealed partial class Sprint : MonoBehaviour
    {
        public TextAsset track;
        public Camera main;
        public GameObject model, landscape, carPrefab;
        public Material mirrorMaterial, rubber;
        public Font display;
        enum Page { Home, Settings, Inspect, Friends, Race, Pause, Results }
        Page page;
        Room room;
        Course course, lake, city;
        GameObject cityModel;
        bool selectedCity, miniMap;
        int selectedLaps, laps, volume;
        Drive drive;
        OkaCar car;
        OkaCar aka,chirik;
        GameObject chirikPrefab;
        Material glass;
        Vehicle selected;
        readonly OkaCar[] rivals=new OkaCar[4];
        Motor motor;
        Camera rear;
        GameObject startSign,finishSign;
        bool Multiplayer => room!=null && room.Racing;
        bool InRace => page==Page.Race || page==Page.Pause || page==Page.Results;
        int view, color, index, shownGate, cue;
        string driver, invite="", error="", notice="", address="";
        List<string> addresses;
        bool record, muted, requestRecovery;
        float heading, angle, elevation, radius, best, flash, lastImpact, copyTimer,previewRpm;
        float[] splits;
        double remainder;
        static double Now=>Time.realtimeSinceStartupAsDouble;
        static readonly string[] views={"Сзади","С капота","Из салона"};

        void Awake()
        {
            Application.runInBackground=true;
            Application.targetFrameRate=120;
            QualitySettings.vSyncCount=0;
            QualitySettings.shadowDistance=68;
            QualitySettings.shadowCascades=2;
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.antiAliasing=4;
            lake=new Course(track);
            city=new Course(Resources.Load<TextAsset>("YaroslavlTrack"),true);
            rear=new GameObject("Rear view").AddComponent<Camera>();
            rear.enabled=false;rear.cullingMask=~(1<<8);
            rear.nearClipPlane=.16f;rear.farClipPlane=2700;rear.fieldOfView=36;
            rear.targetTexture=new RenderTexture(456,160,16);
            rear.aspect=2.85f;
            glass=new Material(mirrorMaterial){mainTexture=rear.targetTexture};
            chirikPrefab=Resources.Load<GameObject>("Chirik");
            aka=new OkaCar(model.transform,Vehicle.Aka,glass,rubber);
            motor=gameObject.AddComponent<Motor>();
            driver=PlayerPrefs.GetString("driverName","Пилот "+UnityEngine.Random.Range(10,100));
            selectedCity=PlayerPrefs.GetInt("city",0)==1;
            selectedLaps=Clamp(PlayerPrefs.GetInt("laps",1),1,Drive.MaxLaps);
            miniMap=PlayerPrefs.GetInt("minimap",1)==1;
            view=Clamp(PlayerPrefs.GetInt("camera",0),0,2);
            volume=Clamp(PlayerPrefs.GetInt("volume",10),1,10);
            motor.Volume=volume*.1f;
            color=Clamp(PlayerPrefs.GetInt("paint",1),0,8);
            muted=PlayerPrefs.GetInt("muted",0)==1;
            motor.Muted=muted;
            selected=PlayerPrefs.GetInt("vehicle",0)==1?Vehicle.Chirik:Vehicle.Aka;
            UseVehicle(selected);
            SetupHud();
            Home();
#if OKA_CAPTURE
            InitCapture();
#endif
        }

        void OnDestroy()
        {
            room?.Dispose();
            if(rear && rear.targetTexture)rear.targetTexture.Release();
        }
        void Home()
        {
            room?.Dispose();room=null;error="";
            UseVehicle(selected);
            SetRace(selectedCity?city:lake,selectedLaps);
            page=Page.Home;Park();Studio();
        }
        void UseVehicle(Vehicle value)
        {
            if(car!=null && car.Model==value)return;
            if(car!=null)car.Root.gameObject.SetActive(false);
            if(value==Vehicle.Chirik)
                car=chirik??=new OkaCar(Instantiate(chirikPrefab).transform,value,glass,rubber);
            else car=aka;
            car.Root.gameObject.SetActive(true);
            car.SetColor(color);
            motor.Sedan=car.Sedan;
        }
        void Choose(Vehicle value)
        {
            if(value==selected || InRace)return;
            selected=value;
            Remember("vehicle",(int)value);
            room?.SetVehicle(value);
            UseVehicle(value);
            if(page==Page.Inspect)Inspect();
            else Park();
            Studio();
        }
        static void Remember(string key,int value)
        {
#if !OKA_CAPTURE
            PlayerPrefs.SetInt(key,value);PlayerPrefs.Save();
#endif
        }
        void SelectRace(bool useCity,int count)
        {
            selectedCity=useCity;selectedLaps=Clamp(count,1,Drive.MaxLaps);
            Remember("city",selectedCity?1:0);Remember("laps",selectedLaps);
            SetRace(selectedCity?city:lake,selectedLaps);
            Park();Studio();
        }
        // A guest borrows the host's route without changing their saved solo setup.
        void SetRace(Course next,int count)
        {
            if(course==next && laps==count)return;
            if(course!=next)
            {
                course=next;
                if(course.City && !cityModel)cityModel=Instantiate(Resources.Load<GameObject>("Yaroslavl"));
                landscape.SetActive(!course.City);
                if(cityModel)cityModel.SetActive(course.City);
                var world=(course.City?cityModel:landscape).transform;
                startSign=world.Find("start").gameObject;
                finishSign=world.Find("finish").gameObject;
                BuildMap();
            }
            laps=count;
            string prefix=course.RecordPrefix(laps);
            best=PlayerPrefs.GetFloat(prefix+"best");
            splits=new float[course.Gates.Length*laps];
            for(int i=0;i<splits.Length;i++)splits[i]=PlayerPrefs.GetFloat(prefix+"split"+i);
        }
        float ParkingSpot=>course.City?2228:-20;
        void Park()
        {
            drive=null;motor.Active=false;previewRpm=0;
            HideRivals();
            startSign.SetActive(true);finishSign.SetActive(false);
            car.Close();
            var a=course.Road(ParkingSpot);
            car.Root.SetPositionAndRotation(a.pos+.012f*Vector3.up,Quaternion.Euler(-Atan(a.grade)*Rad2Deg,a.Yaw*Rad2Deg,0));
            angle=-2.39f;elevation=.072f;radius=5.6f;
            rear.enabled=false;
            flash=copyTimer=0;
        }
        void Inspect()
        {
            page=Page.Inspect;Park();angle=-2.36f;elevation=.245f;radius=5.25f;
        }
        void Panel(int i)
        {
            car.Open[i]=!car.Open[i];
            if(car.Sedan && car.Open[1]!=car.Open[2])
            {
                angle=car.Open[1]?-1.57f:-.45f;
                elevation=car.Open[1]?.88f:.68f;radius=3.86f;
            }
            else if(car.Sedan)
            {
                angle=-2.09f;elevation=.33f;radius=5.56f;
            }
            else if(car.Open[i])
            {
                angle=i==0?-1.92f:i==1?-2.83f:-.32f;
                elevation=i==1?.58f:.27f;radius=i==0?5.72f:i==1?5.28f:4.8f;
            }
            motor.Cue(car.Open[i]?240:150);
        }
        void Paint(int n)
        {
            color=n;car.SetColor(color);room?.SetPaint(n);
            Remember("paint",n);
        }
        void Friends()
        {
            UseVehicle(selected);
            SetRace(selectedCity?city:lake,selectedLaps);
            page=Page.Friends;Park();addresses=Room.Addresses();
            index=0;address=addresses[0];error="";
        }
        void OpenRoom(bool host)
        {
            driver=Room.Clean(driver);
#if !OKA_CAPTURE
            PlayerPrefs.SetString("driverName",driver);PlayerPrefs.Save();
#endif
            room=new Room(lake,city,course.City,laps);
            error="";
            try
            {
                if(host)room.Create(driver,color,model:selected);
                else room.Join(invite,driver,color,Now,selected);
            }
            catch(Exception e) when(e is SocketException || e is FormatException || e is ArgumentException)
            {
                error=e is FormatException?e.Message:host?"Порт 7777 занят. Закройте другую комнату.":"Не удалось подключиться к хосту.";
                room.Dispose();room=null;
            }
        }
        void Lost(string reason)
        {
            room?.Dispose();room=null;Friends();error=reason;
        }
        void Race()
        {
            page=Page.Race;
            // Use the host's starting grid even if the last lobby edit was in transit.
            if(Multiplayer){UseVehicle(room.Me.Model);car.SetColor(room.Me.Paint);}
            car.Close();
            drive=Multiplayer?room.Me.Car:new Drive(course,laps:laps);
            remainder=0;cue=-1;shownGate=0;lastImpact=0;requestRecovery=false;
            flash=0;heading=drive.Yaw;
            startSign.SetActive(true);finishSign.SetActive(false);
            motor.Cue(505);
        }
        void Results()
        {
            motor.Cue(990);motor.Active=false;
            page=Page.Results;
            record=!Multiplayer&&(best==0 || drive.Time<best);
            if(!record)return;
            best=drive.Time;
            string prefix=course.RecordPrefix(laps);
            PlayerPrefs.SetFloat(prefix+"best",best);
            for(int i=0;i<splits.Length;i++){splits[i]=drive.Splits[i];PlayerPrefs.SetFloat(prefix+"split"+i,splits[i]);}
            PlayerPrefs.Save();
        }
        void ReturnToRoom()
        {
            if(room.Host)room.Reset();
            UseVehicle(selected);car.SetColor(color);
            page=Page.Friends;Park();
        }
        void ToggleSound(){muted=!muted;motor.Muted=muted;Remember("muted",muted?1:0);motor.Cue(660);}
        void ChangeVolume(int delta)
        {
            volume=Clamp(volume+delta,1,10);
            motor.Volume=volume*.1f;Remember("volume",volume);
            if(muted)ToggleSound();else motor.Cue(660);
        }
        void Pause(){page=page==Page.Pause?Page.Race:Page.Pause;}
        void CameraMode()
        {
            view=(view+1)%3;Remember("camera",view);
            if(drive!=null){heading=drive.Yaw;Tell(views[view]);}
        }
        void Tell(string s){notice=s;flash=1.35f;}
        static bool Hit(KeyCode key)=>Input.GetKeyDown(key);
        static bool Held(KeyCode a,KeyCode b)=>Input.GetKey(a)||Input.GetKey(b);
        void OnApplicationFocus(bool focused){if(!focused && page==Page.Race && !Multiplayer)Pause();}
        void Commands(float dt)
        {
            if(page!=Page.Friends || room!=null)
            {
                if(Hit(KeyCode.M))ToggleSound();
                if(Hit(KeyCode.F))Screen.fullScreen=!Screen.fullScreen;
            }
            bool enter=Hit(KeyCode.Return)||Hit(KeyCode.KeypadEnter);
            if((page==Page.Home || page==Page.Inspect || page==Page.Settings) && Hit(KeyCode.Tab))
                Choose(car.Sedan?Vehicle.Aka:Vehicle.Chirik);
            if(Hit(KeyCode.Escape) || (Hit(KeyCode.P)&&InRace))
            {
                if(page==Page.Race||page==Page.Pause)Pause();
                else if(page!=Page.Home)Home();
                return;
            }
            if(page==Page.Home&&(enter||Hit(KeyCode.Space)||Hit(KeyCode.W)||Hit(KeyCode.UpArrow)))Race();
            else if(page==Page.Pause && enter)Pause();
            else if(page==Page.Results && !Multiplayer && enter)Race();
            else if(page==Page.Race)
            {
                if(Hit(KeyCode.C))CameraMode();
                if(Hit(KeyCode.R))requestRecovery=true;
            }
            else if(page==Page.Inspect)
            {
                for(int i=0;i<3;i++)if(Hit(KeyCode.Alpha1+i))Panel(i);
                if(Input.GetMouseButton(0) && Input.mousePosition.y>108*scale)
                {
                    angle-=Input.GetAxisRaw("Mouse X")*.047f;
                    elevation-=Input.GetAxisRaw("Mouse Y")*.035f;
                }
                if(Input.GetKey(KeyCode.LeftArrow))angle-=dt*1.7f;
                if(Input.GetKey(KeyCode.RightArrow))angle+=dt*1.7f;
                if(Input.GetKey(KeyCode.UpArrow))elevation+=dt;
                if(Input.GetKey(KeyCode.DownArrow))elevation-=dt;
                elevation=Clamp(elevation,-.098f,1.32f);
                radius=Clamp(radius-Input.mouseScrollDelta.y*.35f,2.52f,6.12f);
            }
        }

        Keys Controls()
        {
            if(page!=Page.Race)return 0;
#if OKA_CAPTURE
            if(action=="host"||action=="guest")return Keys.Gas;
#endif
            Keys keys=0;
            if(Held(KeyCode.W,KeyCode.UpArrow))keys|=Keys.Gas;
            if(Held(KeyCode.S,KeyCode.DownArrow))keys|=Keys.Brake;
            if(Held(KeyCode.A,KeyCode.LeftArrow))keys|=Keys.Left;
            if(Held(KeyCode.D,KeyCode.RightArrow))keys|=Keys.Right;
            if(Input.GetKey(KeyCode.Space))keys|=Keys.Lock;
            if(requestRecovery && (!Multiplayer || room.Clock>=0)){keys|=Keys.Recover;Tell("Снова на трассе");}
            requestRecovery=false;
            return keys;
        }

        void Update()
        {
            float dt=Min(.12f,Time.unscaledDeltaTime);
            flash-=dt;copyTimer-=dt;
            Commands(dt);
            Keys keys=Controls();
            if(room!=null)
            {
                try{room.Tick(Now,keys);}
                catch(SocketException){Lost("Ошибка сети. Проверьте подключение.");return;}
                if(room.Error!=null){Lost(room.Error);return;}
                if(room.Track!=course || room.Laps!=laps){SetRace(room.Track,room.Laps);Park();}
                if(room.Racing && !InRace)Race();
                if(!room.Racing && InRace)ReturnToRoom();
                if(room.Racing)drive=room.Me.Car;
            }
            if(!InRace)
            {
                if(page==Page.Inspect)
                {
                    bool rev=Input.GetKey(KeyCode.W);
                    previewRpm=MoveTowards(previewRpm,rev?.88f:0,dt*(rev?1.18f:.79f));
                    motor.Gear=0;motor.Rpm=previewRpm;motor.Gas=rev?1:0;
                    motor.Speed=motor.Slip=0;motor.Inside=false;motor.Active=true;
                }
                car.Animate(null,dt,false);Studio();return;
            }
            if(!Multiplayer && page==Page.Race)
            {
                remainder+=dt;
                while(remainder>=Drive.Dt)
                {
                    drive.Step(course,keys,false);
                    keys&=~Keys.Recover;
                    remainder-=Drive.Dt;
                }
                if((keys&Keys.Recover)!=0)requestRecovery=true;
            }
            if(Multiplayer)
            {
                int count=Clamp(CeilToInt(-room.Clock),0,3);
                if(count!=cue){cue=count;motor.Cue(count==0?990:500);}
            }
            if(drive.Finished && page!=Page.Results)Results();
            if(page!=Page.Pause || Multiplayer)
            {
                if(drive.Impact>lastImpact && drive.Shake>.15f){motor.Cue(92);if(drive.Shake>.45f)Tell("Удар!    R   На трассу");}
                lastImpact=drive.Impact;
                if(drive.Cleared!=shownGate && !drive.Finished)
                {
                    int i=drive.Cleared-1;shownGate=drive.Cleared;
                    float diff=drive.Splits[i]-splits[i];
                    string checkpoint=drive.LapGate==0?"Круг "+drive.Lap+" / "+laps:"КП "+drive.LapGate;
                    Tell(checkpoint+"    "+(!Multiplayer && splits[i]>0?diff.ToString("+0.00;-0.00;0.00")+" с":Stamp(drive.Time)));
                    motor.Cue(970);
                }
                bool end=drive.Started && drive.Lap==laps && drive.Path>(laps-1)*course.Length+12;
                if(end!=finishSign.activeSelf){finishSign.SetActive(end);startSign.SetActive(!end);}
                car.Move(course,drive,dt,Multiplayer&&!room.Host,view==2);
                Follow(dt);
                if(Multiplayer)ShowRivals(dt);
            }
            motor.Active=page==Page.Race;
            motor.Gear=drive.Gear;motor.Inside=view==2;
            bool pulling=drive.Gear<0?(keys&Keys.Brake)!=0:(keys&Keys.Gas)!=0;
            motor.Speed=Abs(drive.Speed);motor.Rpm=drive.Rpm;motor.Gas=pulling?1:0;
            motor.Slip=Max(drive.Slip,Abs(drive.W)>Drive.Width?.56f:0);
        }

        void HideRivals(){foreach(var r in rivals)if(r!=null)r.Root.gameObject.SetActive(false);}
        void ShowRivals(float dt)
        {
            for(int i=0;i<4;i++)
            {
                var p=room.Players[i];
                if(p==null||i==room.MySlot)
                {
                    if(rivals[i]!=null)rivals[i].Root.gameObject.SetActive(false);
                    continue;
                }
                if(rivals[i]!=null && rivals[i].Model!=p.Model)
                {
                    rivals[i].Release();rivals[i]=null;
                }
                var prefab=p.Model==Vehicle.Chirik?chirikPrefab:carPrefab;
                var r=rivals[i]??=new OkaCar(Instantiate(prefab).transform,p.Model);
                r.Root.gameObject.SetActive(true);r.SetColor(p.Paint);
                r.Move(course,p.Car,dt,!room.Host,false);
            }
        }
        void Studio()
        {
            main.ResetProjectionMatrix();
            bool menu=page!=Page.Inspect;
            float size=Max(.95f,(menu?1.71f:1.33f)/main.aspect);
            float a=angle-course.Road(ParkingSpot).Yaw;
            var p=car.Root.position;
            float distance=page==Page.Settings||page==Page.Friends?radius*1.1f:radius;
            if(car.Sedan)
            {
                if(menu)distance*=1.21f;
                else if(car.Open[1]!=car.Open[2])
                    p+=car.Root.forward*(car.Open[2]?-1.31f:1.26f);
                else if(car.Open[1])distance*=.99f;
                else distance*=1.06f;
            }
            main.transform.position=p+new Vector3(Sin(a)*Cos(elevation),Sin(elevation),-Cos(a)*Cos(elevation))*distance*Min(1.13f,size)+Vector3.up*.71f;
            main.transform.LookAt(p+Vector3.up*.74f);
            main.fieldOfView=2*Atan(Tan((menu?37:42)*PI/360)*size/Min(1.13f,size))*Rad2Deg;
            var mat=main.projectionMatrix;
            mat[0,2]=page==Page.Friends || page==Page.Settings?-.411f:menu?-.344f:0;mat[1,2]=menu?.10f:-.06f;
            main.projectionMatrix=mat;
        }
        void Follow(float dt)
        {
            main.ResetProjectionMatrix();
            var d=drive;float v=Abs(d.Speed);
            float bump=(UnityEngine.Random.value-.5f)*(.08f*d.Shake+(Abs(d.W)>5.26f?v*.001f:0));
            heading+=Course.Angle(d.Yaw-heading)*(1-Exp(-dt*7.9f));
            float a=view==0?heading:d.Yaw;
            var front=new Vector3(Sin(a),d.Grade,Cos(a));
            var right=new Vector3(Cos(a),0,-Sin(a));
            var cam=main.transform;
            bool inside=view==2;
            if(view==0)
            {
                cam.position=car.Root.position-front*((car.Sedan?6.65f:6.15f)+v*.033f)+Vector3.up*(2.54f+v*.01f+bump);
                cam.LookAt(car.Root.position+front*4.6f+Vector3.up*.74f);main.fieldOfView=59+v*.26f;
            }
            else
            {
                var eye=car.Sedan?new Vector3(-.352f,1.132f,-.079f):new Vector3(-.325f,1.156f,-.115f);
                cam.position=car.Root.TransformPoint(inside?eye:new Vector3(0,1.04f,.826f))+Vector3.up*(bump*.35f);
                cam.LookAt(cam.position+front*12+right*(d.Steer*.54f)-Vector3.up*(inside?1.35f:1.12f));
                main.fieldOfView=(inside?78:68)+v*.12f;
            }
            cam.Rotate(0,0,d.Roll*Rad2Deg*(view==0?.14f:.44f));
            rear.enabled=inside;
            if(inside)
            {
                rear.transform.position=car.Root.TransformPoint(0,1.22f,-1.55f);
                rear.transform.forward=car.Root.TransformDirection(0,-.076f,-1);
            }
        }
    }
}
