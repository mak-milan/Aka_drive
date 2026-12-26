using System;
using System.IO;
using System.Threading;
using Oka;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static class Checks
{
    static void Check(bool success,string detail)
    {
        if(!success)throw new InvalidOperationException(detail);
        Debug.Log("OKA_TEST "+detail);
    }

    static Keys Auto(Course c, Drive d)
    {
        if(d==null)return Keys.Gas;
        var target=c.Road(d.S+11).pos-d.Pos;
        float delta=Course.Angle(Atan2(target.x,target.z)-d.Yaw)-d.Steer*.14f;
        bool tight=Abs(Course.Angle(c.Road(d.S+30).Yaw-c.Road(d.S).Yaw))>.75f;
        float speed=tight?13:20;
        Keys k=d.Speed<speed?Keys.Gas:d.Speed>speed+1?Keys.Brake:0;
        if(Abs(delta)>.021f)k|=delta<0?Keys.Left:Keys.Right;
        return k;
    }

    [MenuItem("Oka/Run driving and network checks")]
    public static void Run()
    {
        var c=new Course(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/Track.bytes"));
        Check(Abs(c.Length-1841.434f)<.01f,"route length");
        var solo=new Drive(c);
        for(int i=0;i<20000 && !solo.Finished;i++)solo.Step(c,Auto(c,solo),false);
        Check(solo.Finished && solo.Time>50 && solo.Splits[7]>solo.Splits[6],"solo loop and 8 gates, time="+solo.Time);
        float final=solo.Time;
        solo.Step(c,Keys.Gas,false);
        Check(solo.Time==final,"finish locked");
        var reverse=new Drive(c);
        for(int i=0;i<500;i++)reverse.Step(c,Keys.Brake,false);
        Check(reverse.Speed<0 && reverse.Cleared==0 && !reverse.Started,"reverse cannot skip checkpoints");
        reverse.Recover(c);
        Check(reverse.Speed==0 && reverse.W==0,"recovery");
        var lake=c;
        var sedan=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Chirik.oka").transform;
        foreach(var part in new[]{"Door.L","Door.R","RearDoor.L","RearDoor.R","Bonnet.Hinge","Hatch.Hinge","Steering","Needle1"})
            Check(sedan.Find("Body/"+part)?.GetComponentInChildren<MeshRenderer>()!=null,"Chirik "+part);
        Check(Abs(sedan.Find("Wheel.FL").localPosition.z-sedan.Find("Wheel.RL").localPosition.z-2.424f)<.001f,"Chirik wheelbase");
        var city=new Course(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/YaroslavlTrack.bytes"),true);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Yaroslavl.oka");
        Check(model && model.transform.Find("start") && model.transform.Find("finish"),"city scenery and timing gantry");
        Check(Abs(city.Length-2514.96f)<.1f,"Yaroslavl length");
        Check(lake.RecordPrefix(1)=="" && lake.RecordPrefix(2)!=city.RecordPrefix(2) &&
            city.RecordPrefix(1)!=city.RecordPrefix(2),"independent records and legacy key");
        foreach(var route in new[]{lake,city})
        {
            var run=new Drive(route,laps:2);
            int contacts=0;
            for(int i=0;i<50000 && !run.Finished;i++)
            {
                var previous=run.Cleared;
                run.Step(route,Auto(route,run),false);
                if(run.Impact>0)contacts++;
                if(previous==7 && run.Cleared==8)
                {
                    Check(!run.Finished && run.Lap==2 && run.LapGate==0,"intermediate lap, "+route.Name);
                    run.Recover(route);
                    Check(run.Lap==2 && run.Cleared==8 && run.Speed==0,"recovery preserves lap");
                }
            }
            Check(run.Finished && run.Path>=route.Length*2 && run.Time>130,
                route.Name+" 2 laps, time="+run.Time+", impact ticks="+contacts+", path="+run.Path);
            for(int i=1;i<run.Splits.Length;i++)
                if(run.Splits[i]<=run.Splits[i-1])throw new Exception("Invalid checkpoint times");
            Check(new Drive(route,laps:100).Laps==Drive.MaxLaps && new Drive(route,laps:0).Laps==1,"lap limits");
            var marathon=new Drive(route,laps:Drive.MaxLaps);
            for(int i=0;i<195000 && !marathon.Finished;i++)marathon.Step(route,Auto(route,marathon),false);
            Check(marathon.Finished && marathon.Cleared==80 && marathon.Lap==10 &&
                marathon.Splits[79]==marathon.Time,"ten laps and 80 checkpoints, "+route.Name);
        }
        Sound();
        Network(lake,city,false,1);
        Network(lake,city,true,2);
    }

    static void Sound()
    {
        foreach(int rate in new[]{44100,48000})
        {
            double Rms(bool sedan)
            {
                var motor=new EngineSound(rate,sedan);
                var samples=new float[1024];
                double sum=0;
                for(int n=0;n<200;n++)
                {
                    motor.Render(samples,2,n<120,Min(1,n/90f),n<95?1:0,n*.25f,n>95?.8f:0,n<90?1:2,n>104);
                    for(int i=0;i<samples.Length;i+=2)
                    {
                        float s=samples[i];
                        if(s!=samples[i+1] || Abs(s)>=1)throw new Exception("Invalid stereo sample");
                        if(n<100)sum+=s*s;
                    }
                }
                Check(Array.TrueForAll(samples,v=>v==0),"engine fades to silence");
                return Math.Sqrt(sum/51200);
            }
            double a=Rms(false),b=Rms(true);
            Check(a>.01 && b>.01 && Math.Abs(a-b)>.0001,"different engine signals at "+rate+" Hz");
        }
    }

    static void Network(Course lake,Course city,bool useCity,int laps)
    {
        var c=useCity?city:lake;
        Room Guest()=>new Room(lake,city,!useCity,3);
        using var host=new Room(lake,city,useCity,laps);
        using var first=Guest();
        using var second=Guest();
        using var third=Guest();
        using var invalid=Guest();
        using var full=Guest();
        using var late=Guest();
        host.Create("Макс",3,0,true);
        host.Begin(0);
        Check(!host.Racing,"one player cannot start a multiplayer race");
        string invite=host.Invite("127.0.0.1");
        double clock=0;
        first.Join(invite,"Аня",2,clock,Vehicle.Chirik);
        invalid.Join(invite.Substring(0,invite.Length-1)+(invite.EndsWith("0")?"1":"0"),"???",3,clock);
        second.Join(invite,"Лев",5,clock);
        third.Join(invite,"Егор",4,clock);
        void RunTicks(int n)
        {
            for(int i=0;i<n;i++)
            {
                clock+=1.0/60;
                if(host.Host)host.Tick(clock,Auto(c,host.Me.Car));
                first.Tick(clock,Auto(c,first.Me?.Car));
                second.Tick(clock,Keys.Gas);third.Tick(clock,Keys.Gas);
                invalid.Tick(clock,0);full.Tick(clock,0);
                late.Tick(clock,0);
                if(i==0 || i%30==0)Thread.Sleep(1);
            }
        }
        RunTicks(120);
        Check(host.Count==4 && first.Count==4 && third.Count==4 && first.Me.Name=="Аня","four direct peers");
        Check(first.Track==c && first.Laps==laps && third.Track==c,"host track and laps sync");
        Check(third.Players[first.MySlot].Model==Vehicle.Chirik && first.Players[0].Model==Vehicle.Aka,"vehicle on join");
        first.Begin(clock);RunTicks(20);
        Check(!first.Racing && !host.Racing,"only the creator can start");
        Check(invalid.Error!=null && invalid.Error.Contains("код"),"wrong invitation denied");
        full.Join(invite,"Лишний",1,clock);RunTicks(50);
        Check(full.Error!=null && full.Error.Contains("заняты"),"room capacity");
        first.SetPaint(7);first.SetVehicle(Vehicle.Aka);host.SetVehicle(Vehicle.Chirik);RunTicks(40);
        Check(host.Players[first.MySlot].Model==Vehicle.Aka && first.Players[0].Model==Vehicle.Chirik,"lobby vehicle sync");
        Check(host.Players[first.MySlot].Paint==7,"paint sync");
        second.Dispose();third.Dispose();RunTicks(40);
        Check(host.Count==2 && first.Count==2,"leave and refresh");
        host.Begin(clock);
        first.SetVehicle(Vehicle.Chirik);
        late.Join(invite,"Опоздал",1,clock);
        RunTicks(110);
        Check(late.Error!=null && late.Error.Contains("начался"),"late join denied");
        Check(first.Racing && first.Clock<0 && host.Me.Car.Speed==0 && first.Me.Car.Speed==0,"countdown locks cars");
        Check(first.Me.Model==Vehicle.Aka && first.Players[0].Model==Vehicle.Chirik,"grid models locked");
        RunTicks(240);
        Check(first.Me.Car.Path>0 && host.Me.Car.Path>0 && first.Players[0].Car.Path>0,"both cars cross start");
        for(int i=0;i<190*laps&&!host.AllFinished;i++)RunTicks(60);
        RunTicks(30);
        Check(host.AllFinished && first.AllFinished && first.Me.Car.Cleared==8*laps,
            "both finish with host timing, "+c.Name+" "+laps+" laps");
        float score=host.Me.Car.Time;RunTicks(60);
        Check(score==first.Players[0].Car.Time && score==host.Me.Car.Time,"finish scores identical and frozen");
        host.Reset();RunTicks(40);
        Check(!first.Racing && first.Count==2,"rematch lobby");
        host.Begin(clock);RunTicks(45);
        Check(first.Racing && first.Round==2 && first.Me.Car.Time==0,"new round");
        host.Dispose();RunTicks(40);
        Check(first.Error!=null,"host departure closes room");
    }
}
