using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Oka
{
    public sealed partial class Sprint
    {
        static readonly Color Ink=new Color32(21,29,41,247), White=new Color32(255,251,238,255),
            Gold=new Color32(255,205,27,255), Soft=new Color32(201,215,223,255), Faint=new Color32(19,28,40,179);
        Texture2D circle,shade,routeMap,arrow,lakePreview,cityPreview;
        int mapped;
        Color32[] mapBase, mapPixels;
        GUIStyle type,field;
        float scale,width,height;
        static string Stamp(float seconds)
        {
            int n=FloorToInt(seconds*100);
            return $"{n/6000:00}:{n/100%60:00}.{n%100:00}";
        }
        static Texture2D Texture(int w,int h,Func<float,float,Color> pixel)
        {
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)px[y*w+x]=pixel(x/(float)(w-1),y/(float)(h-1));
            t.SetPixels32(px);t.Apply();return t;
        }
        static Vector2 Pin(Course track,Vector3 p)=>track.City
            ?new Vector2(106+p.x*.664f,115-p.z*.15f)
            :new Vector2(18+p.x*.357f,96-p.z*.315f);
        Vector2 Pin(Vector3 p)=>Pin(course,p);
        void SetupHud()
        {
            circle=Texture(64,64,(x,y)=>new Color(1,1,1,Clamp01((.497f-Vector2.Distance(new Vector2(x,y),Vector2.one*.5f))*64)));
            shade=Texture(256,2,(x,y)=>new Color(.024f,.052f,.085f,.86f*(1-SmoothStep(0,1,Clamp01((x-.24f)/.76f)))));
            arrow=Texture(48,48,(x,y)=>Abs(x-.5f)<.42f*(1-y) && y>.23f-Abs(x-.5f)*.38f ? Gold:Color.clear);
            routeMap=new Texture2D(240,190,TextureFormat.RGBA32,false);
            lakePreview=Preview(lake);cityPreview=Preview(city);
        }
        Texture2D Preview(Course track)
        {
            var texture=new Texture2D(240,190,TextureFormat.RGBA32,false);
            var px=new Color32[240*190];
            for(int pass=0;pass<2;pass++)
            {
                int r=pass==0?6:3;
                for(float s=0;s<track.Length;s+=1)
                {
                    var q=Pin(track,track.Road(s).pos);
                    for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++)
                        if(i*i+j*j<=r*r)px[(189-RoundToInt(q.y)+j)*240+RoundToInt(q.x)+i]=pass==0?Ink:White;
                }
            }
            texture.SetPixels32(px);texture.Apply();
            return texture;
        }
        void BuildMap()
        {
            mapped=0;
            mapBase=(course.City?cityPreview:lakePreview).GetPixels32();
            mapPixels=(Color32[])mapBase.Clone();
            routeMap.SetPixels32(mapPixels);routeMap.Apply();
        }
        void ProgressMap(float path)
        {
            int goal=FloorToInt(Clamp(path,0,course.Length));
            if(mapped==goal)return;
            if(goal<mapped){Array.Copy(mapBase,mapPixels,mapBase.Length);mapped=0;}
            for(;mapped<goal;mapped++)
            {
                var p=Pin(course.Road(mapped).pos);
                int start=(189-RoundToInt(p.y))*240+RoundToInt(p.x);
                for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)mapPixels[start+y*240+x]=Gold;
            }
            routeMap.SetPixels32(mapPixels);routeMap.Apply();
        }
        void Box(float x,float y,float w,float h,Color c,float radius=0)
        {
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
        }
        void Dot(float x,float y,float r,Color c)
        {
            GUI.color=c;GUI.DrawTexture(new Rect(x-r,y-r,2*r,2*r),circle);GUI.color=Color.white;
        }
        void Text(float x,float y,float w,float h,string s,int size,Color c,TextAnchor anchor=TextAnchor.MiddleLeft,bool italic=false)
        {
            type.fontSize=size;type.alignment=anchor;type.fontStyle=italic?FontStyle.Italic:FontStyle.Normal;
            type.normal.textColor=c;
            GUI.Label(new Rect(x,y,w,h),s,type);
        }
        void Center(float x,float y,float w,float h,string s,int size,Color c)=>Text(x,y,w,h,s,size,c,TextAnchor.MiddleCenter);
        void Right(float x,float y,float w,float h,string s,int size,Color c)=>Text(x,y,w,h,s,size,c,TextAnchor.MiddleRight);
        bool Button(float x,float y,float w,float h,string label,bool primary=false,int size=18)
        {
            var r=new Rect(x,y,w,h);
            bool hover=r.Contains(Event.current.mousePosition);
            Box(x,y,w,h,primary?(hover?White:Gold):(hover?new Color32(68,86,103,255):new Color32(41,52,66,249)),8);
            if(!primary)GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(1,1,1,.22f),1,8);
            Center(x,y,w,h,label,size,primary?Ink:White);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        string Field(float x,float y,float w,string value,int n)
        {
            Box(x,y,w,45,new Color32(8,15,23,255),6);
            return GUI.TextField(new Rect(x+10,y,w-20,45),value,n,field);
        }
        void Brand(float x,float y)
        {
            var m=GUI.matrix;
            for(int i=0;i<3;i++)
            {
                var pivot=new Vector2(x+i*13,y+20);
                GUIUtility.RotateAroundPivot(19,pivot);
                Box(pivot.x,pivot.y-11,9,24,Gold);GUI.matrix=m;
            }
            Text(x+47,y-2,157,44,car.Sedan?"ЧИРИК":"АКА",33,White,TextAnchor.MiddleLeft,true);
            float edge=x+(car.Sedan?189:130);
            Box(edge,y+9,1,24,new Color(1,1,1,.4f));
            Text(edge+18,y,125,42,car.Sedan?"ВАЗ-2101":"ВАЗ-1111",15,White);
        }
        void VehiclePicker(float cx,float y)
        {
            Box(cx-148,y-5,296,52,Ink,10);
            if(Button(cx-143,y,140,42,"Ака",!car.Sedan,17))Choose(Vehicle.Aka);
            if(Button(cx+3,y,140,42,"Чирик",car.Sedan,17))Choose(Vehicle.Chirik);
        }
        void Palette(float x,float y)
        {
            for(int i=0;i<9;i++)
            {
                float cx=x+i*34+14;
                if(i==color){Dot(cx,y,16,White);Dot(cx,y,14,Ink);}
                Dot(cx,y,11.8f,OkaCar.Paint(i));
                if(GUI.Button(new Rect(cx-15,y-16,30,32),GUIContent.none,GUIStyle.none))Paint(i);
            }
        }
        void TopBar()
        {
            float x=width-50;
            if(Button(x-50,31,50,42,"F",false,17))Screen.fullScreen=!Screen.fullScreen;
            if(Button(x-184,31,124,42,muted?"M   ТИХО":"M   ЗВУК",false,14))ToggleSound();
            if(page!=Page.Race)return;
            if(Button(x-251,31,57,42,"II"))Pause();
            if(Button(x-318,31,57,42,"C"))CameraMode();
            if(Button(x-385,31,57,42,"R"))requestRecovery=true;
        }
        static string LengthLabel(float metres)=>(metres/1000).ToString("0.00").Replace('.',',')+" км";
        string LapLabel=>laps+(laps==1?" круг":laps<5?" круга":" кругов");
        string RaceLabel=>course.Name+"    /    "+LapLabel+"    /    "+LengthLabel(course.Length*laps);
        void Menu()
        {
            GUI.DrawTexture(new Rect(0,0,width*.59f,height),shade);
            Brand(65,35);TopBar();
            VehiclePicker(width*.677f,107);
            if(Button(width-341,31,96,42,"ВЫХОД",false,14))Application.Quit();
            float y=height*.5f-222;
            Box(76,y+13,36,3,Gold);
            Text(127,y,430,29,"З А Е З Д   Н А   В Р Е М Я",15,White);
            Text(75,y+26,620,119,course.City?"ГОРОДСКОЙ":"ГОРНЫЙ",course.City?80:98,White,TextAnchor.MiddleLeft,true);
            Text(61,y+121,540,119,"СПРИНТ",98,Gold,TextAnchor.MiddleLeft,true);
            Text(79,y+255,494,39,RaceLabel,20,White);
            if(Button(78,y+322,204,59,"СТАРТ    >>",true,21))Race();
            if(Button(295,y+322,215,59,"С ДРУЗЬЯМИ"))Friends();
            if(Button(78,y+395,204,49,"НАСТРОЙКИ",false,16))page=Page.Settings;
            if(Button(295,y+395,215,49,"ОСМОТР",false,16))Inspect();
            Box(0,height-82,width,82,new Color(.024f,.06f,.095f,.63f));
            Text(62,height-76,860,68,"W A S D    Движение       Пробел    Ручник       C    Камера       R    На трассу       Esc    Меню",15,White);
            Right(width-412,height-76,230,68,"РЕКОРД",14,Gold);
            Right(width-177,height-76,120,68,best==0?"--:--.--":Stamp(best),21,White);
        }
        void TrackCard(float x,float y,Course track,Texture2D preview)
        {
            bool selected=track==course;
            var r=new Rect(x,y,242,93);
            bool hover=r.Contains(Event.current.mousePosition);
            Box(x,y,242,93,selected?Gold:hover?White:new Color32(68,86,103,255),9);
            Box(x+2,y+2,238,89,selected?new Color32(48,58,68,255):Ink,8);
            GUI.color=selected?Gold:White;
            GUI.DrawTexture(new Rect(x+7,y+16,77,61),preview);GUI.color=Color.white;
            Text(x+88,y+14,152,34,track.Name,15,selected?Gold:White);
            Text(x+88,y+47,145,30,LengthLabel(track.Length),15,Soft);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none) && !selected)SelectRace(track.City,laps);
        }
        void Settings()
        {
            GUI.DrawTexture(new Rect(0,0,width*.67f,height),shade);
            VehiclePicker(width*.705f,78);
            float x=72,y=height*.5f-316;
            Box(x-29,y-21,555,674,Ink,15);
            Text(x,y,366,51,"НАСТРОЙКИ",35,Gold,TextAnchor.MiddleLeft,true);
            if(Button(x+352,y+3,144,41,"Esc    НАЗАД",false,15)){Home();return;}
            TrackCard(x,y+64,lake,lakePreview);TrackCard(x+254,y+64,city,cityPreview);
            Text(x,y+169,292,47,"Круги     /     "+LengthLabel(course.Length*laps),18,White);
            if(Button(x+302,y+170,50,45,"-"))SelectRace(course.City,laps==1?Drive.MaxLaps:laps-1);
            Center(x+352,y+170,94,45,laps.ToString(),22,Gold);
            if(Button(x+446,y+170,50,45,"+"))SelectRace(course.City,laps==Drive.MaxLaps?1:laps+1);
            Box(x,y+231,496,1,new Color(1,1,1,.22f));
            Text(x,y+241,200,30,"ЦВЕТ КУЗОВА",14,Soft);
            Palette(x,y+296);Right(x+316,y+274,180,44,OkaCar.Names[color],17,White);
            Box(x,y+330,496,1,new Color(1,1,1,.22f));
            Text(x,y+346,186,45,"Камера",18,White);
            if(Button(x+210,y+346,286,45,views[view]+"    >",false,16))CameraMode();
            if(Button(x,y+403,242,45,miniMap?"Мини-карта   ВКЛ":"Мини-карта   ВЫКЛ",false,15))
            {miniMap=!miniMap;Remember("minimap",miniMap?1:0);}
            if(Button(x+254,y+403,242,45,Screen.fullScreen?"На весь экран":"В окне",false,15))Screen.fullScreen=!Screen.fullScreen;
            if(Button(x,y+460,242,45,muted?"Звук   ВЫКЛ":"Звук   ВКЛ",false,16))ToggleSound();
            if(Button(x+302,y+460,50,45,"-"))ChangeVolume(-1);
            Center(x+352,y+460,94,45,(muted?0:volume*10)+"%",17,muted?Soft:White);
            if(Button(x+446,y+460,50,45,"+"))ChangeVolume(1);
            Text(x,y+521,496,38,course.City?"© OpenStreetMap contributors  ·  openstreetmap.org/copyright":"В сетевой игре трассу и круги выбирает хост.",14,Soft);
            if(Button(x,y+575,496,55,"ГОТОВО",true))Home();
        }
        void Garage()
        {
            Box(0,0,width,88,Faint);Brand(60,22);
            VehiclePicker(width*.5f,23);
            Text(width*.5f+171,15,230,29,"Мышь и колесо    /    Обзор",14,Soft);
            Text(width*.5f+171,44,230,29,muted?"M    Включить звук":"W    Газ",15,Gold);
            if(Button(width-233,22,179,44,"Esc    НАЗАД"))Home();
            Box(0,height-104,width,104,Ink);
            Palette(55,height-52);Text(378,height-80,200,56,OkaCar.Names[color],18,White);
            for(int i=0;i<3;i++)
                if(Button(width-640+i*198,height-79,186,54,i==0?"1    Двери":i==1?"2    Капот":"3    Багажник",car.Open[i]))Panel(i);
        }
        void FriendsScreen()
        {
            GUI.DrawTexture(new Rect(0,0,width*.67f,height),shade);
            if(room==null || !room.Pending)VehiclePicker(width*.705f,78);
            float x=72,y=height*.5f-316;
            Box(x-29,y-21,555,674,Ink,15);
            Text(x,y,366,51,"С ДРУЗЬЯМИ",35,Gold,TextAnchor.MiddleLeft,true);
            if(Button(x+381,y+3,115,41,"НАЗАД",false,15)){Home();return;}
            if(room==null)
            {
                Text(x,y+64,490,30,"ИМЯ ПИЛОТА",14,Soft);
                driver=Field(x,y+96,496,driver,14);
                Palette(x,y+177);Right(x+316,y+155,180,44,OkaCar.Names[color],16,White);
                if(Button(x,y+211,496,56,"СОЗДАТЬ КОМНАТУ",true)){OpenRoom(true);return;}
                Text(x,y+273,496,32,"Хостом станет ваш компьютер. До 4 игроков.",15,Soft);
                Box(x,y+326,496,1,new Color(1,1,1,.22f));
                Text(x,y+343,496,32,"ПРИГЛАШЕНИЕ ОТ ДРУГА",14,Soft);
                invite=Field(x,y+380,496,invite,64);
                if(Button(x,y+439,143,52,"ВСТАВИТЬ",false,15))invite=GUIUtility.systemCopyBuffer.Trim();
                if(Button(x+155,y+439,341,52,"ПРИСОЕДИНИТЬСЯ")){OpenRoom(false);return;}
                Text(x,y+504,496,68,error==""?"Играйте в одной сети или через VPN. Для прямого\nвхода из интернета нужен доступ к TCP 7777.":error,15,error==""?Soft:Gold);
                Text(x,y+587,496,33,RaceLabel,15,White);
                return;
            }
            if(room.Pending){Center(x,y+232,496,70,"Подключение...",25,White);return;}
            bool host=room.Host;
            Text(x,y+64,490,33,"КОМНАТА    /    "+room.Count+" ИЗ 4",16,Soft);
            Right(x+174,y+64,322,33,RaceLabel,14,Gold);
            for(int i=0;i<4;i++)
            {
                var p=room.Players[i];
                float row=y+107+i*57;
                Box(x,row,496,49,new Color(1,1,1,p==null?.025f:.075f),6);
                if(p!=null)Dot(x+26,row+24,10,OkaCar.Paint(p.Paint));
                Text(x+49,row,285,49,p==null?"Свободно":p.Name+(room.MySlot==i?"   ·   вы":""),18,p==null?Soft:White);
                if(p!=null)Right(x+305,row,172,49,(i==0?"ХОСТ    /    ":"")+(p.Model==Vehicle.Chirik?"Чирик":"Ака"),15,i==0?Gold:Soft);
            }
            Palette(x,y+362);Right(x+309,y+339,187,45,OkaCar.Names[color],16,White);
            if(host)
            {
                Text(x,y+393,496,36,"АДРЕС ХОСТА   /   TCP 7777",14,Soft);
                address=Field(x,y+432,255,address,45);
                if(Button(x+267,y+432,229,45,"Сменить сеть",false,16))address=addresses[index=(index+1)%addresses.Count];
                if(Button(x,y+492,496,46,copyTimer>0?"Скопировано":"Скопировать приглашение",false,17))
                {
                    if(System.Net.IPAddress.TryParse(address.Trim(),out var ip)&&ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork)
                    {GUIUtility.systemCopyBuffer=room.Invite(ip.ToString());copyTimer=2;error="";}
                    else error="Укажите IPv4, доступный друзьям.";
                }
                Center(x,y+541,496,35,error==""?"Для интернета укажите внешний IPv4 или адрес VPN.":error,14,Soft);
                if(room.Count>=2)
                {
                    if(Button(x,y+581,496,51,"НАЧАТЬ ЗАЕЗД",true))room.Begin(Now);
                }
                else Center(x,y+581,496,51,"Ждём ещё одного пилота",18,Gold);
            }
            else
            {
                Center(x,y+422,496,80,"Ожидание старта",26,Gold);
                Center(x,y+495,496,70,"Заезд запускает создатель комнаты.\nГаз можно зажать во время отсчёта.",17,White);
            }
        }
        readonly Room.Racer[] sorted=new Room.Racer[4];
        int Standings(float x,float y,float w)
        {
            int n=0;
            foreach(var p in room.Players)if(p!=null)sorted[n++]=p;
            Array.Sort(sorted,0,n,System.Collections.Generic.Comparer<Room.Racer>.Create((a,b)=>
                a.Car.Finished && b.Car.Finished?a.Car.Time.CompareTo(b.Car.Time):b.Car.Path.CompareTo(a.Car.Path)));
            Box(x,y,w,16+n*36,Ink,8);
            for(int i=0;i<n;i++)
            {
                var p=sorted[i];float top=y+8+i*36;
                Dot(x+21,top+18,7,OkaCar.Paint(p.Paint));
                Text(x+39,top,w-151,36,(i+1)+".  "+p.Name,15,p==room.Me?Gold:White);
                Right(x+w-120,top,105,36,p.Car.Finished?Stamp(p.Car.Time):Max(0,RoundToInt(p.Car.Distance-p.Car.Path))+" м",14,White);
            }
            return 16+36*n;
        }
        void Hud()
        {
            var d=drive;
            Box(42,28,232,116,Faint,9);
            Text(58,36,200,25,"В Р Е М Я",14,Gold);
            Right(150,36,106,25,"КРУГ "+d.Lap+" / "+laps,14,White);
            Text(56,53,210,47,Stamp(d.Time),36,White);
            Box(58,101,198,5,Faint);Box(58,101,198*Clamp01(d.Path/d.Distance),5,Gold);
            Text(58,110,99,29,"КП "+d.LapGate+" / 8",15,White);
            Right(154,110,102,29,RoundToInt(d.Distance-Clamp(d.Path,0,d.Distance))+" м",15,White);
            if(Multiplayer)
            {
                Standings(42,155,308);
                foreach(var p in room.Players)
                {
                    if(p==null || p==room.Me || rivals[p.Slot]==null)continue;
                    var pt=main.WorldToScreenPoint(rivals[p.Slot].Root.position+Vector3.up*2.12f);
                    if(pt.z<1||pt.z>135)continue;
                    float left=pt.x/scale-79,top=height-pt.y/scale;
                    Box(left,top,158,29,Ink,5);Box(left,top,5,29,OkaCar.Paint(p.Paint));
                    Center(left,top,158,29,p.Name,14,White);
                }
            }
            TopBar();
            float x=width-341,y=height-137;
            Box(x,y,293,105,Faint,10);Box(x+19,y+26,53,53,Gold,7);
            Center(x+19,y+26,53,53,d.Gear<0?"R":d.Gear.ToString(),30,Ink);
            Text(x+73,y+1,146,84,RoundToInt(d.Kmh).ToString(),69,White,TextAnchor.MiddleRight,true);
            Text(x+230,y+44,65,32,"КМ/Ч",15,White);
            Box(x+91,y+85,183,6,Ink);Box(x+91,y+85,183*(.1f+.9f*d.Rpm),6,Gold);
            if(miniMap)DrawMap(d);
            if(course.City)
            {
                string street=d.S<212 || d.S>=2332?"Первомайская улица":
                    d.S<322?"Площадь Волкова":d.S<873?"Первомайская улица":
                    d.S<1015?"Красная площадь":d.S<1666?"Улица Ушинского":
                    d.S<1771?"Площадь Волкова":d.S<2146?"Комсомольская улица":"Богоявленская площадь";
                float top=miniMap?height-257:height-78;
                Box(42,top,244,36,Faint,7);
                Center(42,top,244,36,street,15,White);
            }
            string tip="";
            if(Multiplayer && room.Clock<.75f)
            {
                string count=room.Clock<0?Clamp(CeilToInt(-room.Clock),1,3).ToString():"МАРШ!";
                Center(0,height*.22f+4,width,132,count,95,Ink);
                Center(0,height*.22f,width,132,count,95,Gold);
            }
            if(flash>0)tip=notice;
            else if(Cos(d.Yaw-course.Road(d.S).Yaw)*(d.Speed<-.2f?-1:1)<-.37f)tip="Развернитесь";
            else if(!d.Started)tip=d.Speed<.1f?"W    /    Газ":"До старта   "+CeilToInt(-d.Path)+" м";
            else if(Abs(d.W)>Drive.Width)tip="Обочина";
            else for(int i=10;i<78;i+=5)
            {
                float k=Course.Angle(course.Road(d.S+i+14).Yaw-course.Road(d.S+i-14).Yaw);
                if(Abs(k)>.35f){tip=(k<0?"<<    Налево":"Направо    >>")+(i>10?"    "+i+" м":"");break;}
            }
            if(tip!=""){Box(width*.5f-150,height-87,300,45,Faint,7);Center(0,height-87,width,45,tip,19,Gold);}
        }
        void DrawMap(Drive d)
        {
            Vector2 origin=new Vector2(40,height-214);
            if(Event.current.type==EventType.Repaint)ProgressMap(d.Path-(d.Lap-1)*course.Length);
            GUI.DrawTexture(new Rect(origin.x,origin.y,240,190),routeMap);
            for(int i=0;i<course.Gates.Length;i++)
            {
                var q=Pin(course.Road(course.Gates[i]).pos)+origin;
                float r=i==d.LapGate?7:4;
                Dot(q.x,q.y,r+2,Ink);Dot(q.x,q.y,r,i<=d.LapGate?Gold:White);
            }
            if(Multiplayer)foreach(var p in room.Players)if(p!=null&&p!=room.Me)
            {
                var q=Pin(p.Car.Pos)+origin; Dot(q.x,q.y,9,Ink);Dot(q.x,q.y,6,OkaCar.Paint(p.Paint));
            }
            var pos=Pin(d.Pos)+origin;
            Dot(pos.x,pos.y,12,Ink);
            var dir=Pin(d.Pos+new Vector3(Sin(d.Yaw),0,Cos(d.Yaw)))-pos+origin;
            var old=GUI.matrix;GUIUtility.RotateAroundPivot(Atan2(dir.x,-dir.y)*Rad2Deg,pos);
            GUI.DrawTexture(new Rect(pos.x-11,pos.y-12,22,22),arrow);GUI.matrix=old;
        }
        void Overlay()
        {
            bool paused=page==Page.Pause;
            Box(0,0,width,height,new Color(.01f,.025f,.045f,.55f));
            float x=width*.5f-228,y=height*.5f-239;
            Box(x-27,y-25,510,534,Ink,15);
            Center(x,y,456,37,paused && Multiplayer?"Время заезда идёт":record && !paused?"Новый рекорд":RaceLabel,18,Gold);
            Center(x,y+40,456,87,paused?"ПАУЗА":"ФИНИШ!",61,White);
            if(Multiplayer)
            {
                Standings(x,y+120,456);
                if(!paused)Center(x,y+283,456,40,room.AllFinished?"Все финишировали":"Другие пилоты ещё на трассе",16,Soft);
            }
            else
            {
                Center(x,y+133,456,75,Stamp(drive.Time),49,Gold);
                Center(x,y+214,456,40,paused?"Круг "+drive.Lap+" / "+laps+"     КП "+drive.LapGate+" / 8":"Рекорд    "+Stamp(best),20,Soft);
            }
            if(paused)
            {
                if(Button(x,y+325,456,58,"ПРОДОЛЖИТЬ",true)){Pause();return;}
                if(!Multiplayer&&Button(x,y+264,456,49,"НАЧАТЬ ЗАНОВО")){Race();return;}
            }
            else if(!Multiplayer)
            {
                if(Button(x,y+325,456,58,"ЕЩЁ ЗАЕЗД",true)){Race();return;}
            }
            else if(room.Host && room.AllFinished)
            {
                if(Button(x,y+325,456,58,"ВЕРНУТЬ ВСЕХ В КОМНАТУ",true)){ReturnToRoom();return;}
            }
            else Center(x,y+325,456,58,room.AllFinished?"Ждём решения хоста":"Ожидание финиша",19,Gold);
            if(Button(x,y+402,456,56,Multiplayer?(room.Host?"ЗАКРЫТЬ КОМНАТУ":"ВЫЙТИ ИЗ КОМНАТЫ"):"В МЕНЮ"))Home();
        }
        void OnGUI()
        {
            if(type==null)
            {
                type=new GUIStyle{font=display,richText=false,clipping=TextClipping.Clip};
                field=new GUIStyle(GUI.skin.textField){font=display,fontSize=17,alignment=TextAnchor.MiddleLeft,richText=false};
                foreach(var state in new[]{field.normal,field.focused,field.hover,field.active})
                {state.background=null;state.textColor=White;}
            }
            scale=Min(Screen.width/1330f,Screen.height/768f);
            width=Screen.width/scale;height=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            switch(page)
            {
                case Page.Home:Menu();break;
                case Page.Settings:Settings();break;
                case Page.Friends:FriendsScreen();break;
                case Page.Inspect:Garage();break;
                case Page.Race:Hud();break;
                default:Overlay();break;
            }
        }
    }
}
