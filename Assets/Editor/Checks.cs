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
        Keys k=d.Speed<20?Keys.Gas:0;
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
        using var host=new Room(c);
        using var first=new Room(c);
        using var second=new Room(c);
        using var third=new Room(c);
        using var invalid=new Room(c);
        using var full=new Room(c);
        using var late=new Room(c);
        host.Create("Макс",3,0,true);
        host.Begin(0);
        Check(!host.Racing,"one player cannot start a multiplayer race");
        string invite=host.Invite("127.0.0.1");
        double clock=0;
        first.Join(invite,"Аня",2,clock);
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
                if(i%5==0)Thread.Sleep(1);
            }
        }
        RunTicks(120);
        Check(host.Count==4 && first.Count==4 && third.Count==4 && first.Me.Name=="Аня","four direct peers");
        first.Begin(clock);RunTicks(20);
        Check(!first.Racing && !host.Racing,"only the creator can start");
        Check(invalid.Error!=null && invalid.Error.Contains("код"),"wrong invitation denied");
        full.Join(invite,"Лишний",1,clock);RunTicks(50);
        Check(full.Error!=null && full.Error.Contains("заняты"),"room capacity");
        first.SetPaint(7);RunTicks(40);
        Check(host.Players[first.MySlot].Paint==7,"paint sync");
        second.Dispose();third.Dispose();RunTicks(40);
        Check(host.Count==2 && first.Count==2,"leave and refresh");
        host.Begin(clock);
        late.Join(invite,"Опоздал",1,clock);
        RunTicks(110);
        Check(late.Error!=null && late.Error.Contains("начался"),"late join denied");
        Check(first.Racing && first.Clock<0 && host.Me.Car.Speed==0 && first.Me.Car.Speed==0,"countdown locks cars");
        RunTicks(240);
        Check(first.Me.Car.Path>0 && host.Me.Car.Path>0 && first.Players[0].Car.Path>0,"both cars cross start");
        for(int i=0;i<160&&!host.AllFinished;i++)RunTicks(60);
        RunTicks(30);
        Check(host.AllFinished && first.AllFinished,"both finish with host timing");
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
