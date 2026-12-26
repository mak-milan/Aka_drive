using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace Oka
{
    // One direct TCP connection per guest, owned by the creator's game process.
    // The host simulates every car. Guests send controls only, never scores or coordinates.
    public sealed class Room : IDisposable
    {
        public const int Port=7777;
        const int Protocol=0x03414B4F;
        enum Msg : byte { Hello=1, Input, World, Denied }
        public class Racer
        {
            public string Name;
            public int Paint, Slot;
            public Vehicle Model;
            public Drive Car;
            public Keys Input;
            public Racer(int slot,string name,int paint,Vehicle model=Vehicle.Aka) {Slot=slot;Name=name;Paint=paint;Model=model;}
        }
        public readonly Racer[] Players=new Racer[4];
        public int MySlot {get; private set;}=-1;
        public Racer Me => MySlot>=0?Players[MySlot]:null;
        public bool Host => listener!=null;
        public bool Racing {get; private set;}
        public bool Pending => !Host && MySlot<0 && peers.Count!=0;
        public int Count { get {int n=0;foreach(var p in Players)if(p!=null)n++;return n;} }
        public bool AllFinished {get {foreach(var p in Players)if(p!=null && p.Car?.Finished!=true)return false;return Racing;}}
        public string Error {get; private set;}
        public string Code {get; private set;}
        public float Clock => (float)(now-start);
        public int Round {get; private set;}
        public int Ping => (int)(latency*2000);
        public int ListenPort => ((IPEndPoint)listener.LocalEndpoint).Port;
        readonly Course lake,city;
        public Course Track {get; private set;}
        public int Laps {get; private set;}
        readonly List<Peer> peers=new List<Peer>();
        TcpListener listener;
        double now, start, nextSend, latency;
        int ticks, paint;
        Vehicle vehicle;
        string driver;
        Keys lastKeys;
        static readonly float[] lanes={-1.2f,1.2f,-3.6f,3.6f};

        // Bounded, non-blocking streams. Fragmented frames are retained across updates.
        sealed class Peer : IDisposable
        {
            public readonly Socket Socket;
            public int Slot=-1;
            public double Seen, Echo;
            public IAsyncResult Connect;
            readonly byte[] incoming=new byte[8192],outgoing=new byte[16384];
            int used, queued;
            public Peer(Socket s,double now)
            {
                Socket=s; Seen=now; s.NoDelay=true; s.SendTimeout=100;
            }
            public void Send(Msg what, Action<BinaryWriter> payload)
            {
                using var buf=new MemoryStream(outgoing,true);
                buf.Position=queued+2;
                using var writer=new BinaryWriter(buf);
                writer.Write((byte)what);
                payload(writer);
                int length=(int)buf.Position-queued-2;
                buf.Position=queued;
                writer.Write((ushort)length);
                queued+=2+length;
                Flush();
            }
            public void Flush()
            {
                if(queued==0 || !Socket.Poll(0,SelectMode.SelectWrite))return;
                int sent=Socket.Send(outgoing,0,queued,SocketFlags.None);
                if(sent<=0)throw new EndOfStreamException();
                Buffer.BlockCopy(outgoing,sent,outgoing,0,queued-sent);
                queued-=sent;
            }
            public void Pump(Room room)
            {
                Flush();
                if(Socket.Poll(0,SelectMode.SelectRead))
                {
                    int n=Socket.Receive(incoming,used,incoming.Length-used,SocketFlags.None);
                    if(n<=0)throw new EndOfStreamException();
                    used+=n;
                }
                int offset=0;
                for(int i=0;i<64 && used-offset>=2;i++)
                {
                    int n=incoming[offset]+(incoming[offset+1]<<8);
                    if(n<1||n>2048)throw new InvalidDataException();
                    if(used-offset-2<n)break;
                    using var r=new BinaryReader(new MemoryStream(incoming,offset+2,n,false));
                    room.Read(this,(Msg)r.ReadByte(),r);
                    Seen=room.now;
                    offset+=2+n;
                }
                if(offset>0){used-=offset;Buffer.BlockCopy(incoming,offset,incoming,0,used);}
            }
            public void Dispose()=>Socket.Dispose();
        }

        public Room(Course lake,Course city,bool useCity,int laps)
        {
            this.lake=lake;this.city=city;
            Track=useCity?city:lake;
            Laps=Mathf.Clamp(laps,1,Drive.MaxLaps);
        }
        public static string Clean(string name)
        {
            var s=new StringBuilder();
            foreach(char c in name??"")
                if(s.Length<14 && (char.IsLetterOrDigit(c)||c==' '||c=='-'||c=='_'))s.Append(c);
            return s.ToString().Trim().Length==0?"Пилот":s.ToString().Trim();
        }
        public static List<string> Addresses()
        {
            var result=new List<string>();
            try
            {
                foreach(var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if(nic.OperationalStatus!=OperationalStatus.Up)continue;
                    foreach(var u in nic.GetIPProperties().UnicastAddresses)
                    {
                        if(u.Address.AddressFamily!=AddressFamily.InterNetwork || IPAddress.IsLoopback(u.Address)) continue;
                        var s=u.Address.ToString();
                        if(!s.StartsWith("169.254.")&&!result.Contains(s))result.Add(s);
                    }
                }
            }catch(NetworkInformationException){}
            result.Add("127.0.0.1");
            return result;
        }
        public string Invite(string address)=>address+":"+ListenPort+"#"+Code;
        public void Create(string name,int color,int port=Port,bool localOnly=false,Vehicle model=Vehicle.Aka)
        {
            listener=new TcpListener(localOnly?IPAddress.Loopback:IPAddress.Any,port);
            try {listener.Start(8);}
            catch {Dispose();throw;}
            Code=Guid.NewGuid().ToString("N").Substring(0,16);
            MySlot=0;Players[0]=new Racer(0,Clean(name),Mathf.Clamp(color,0,8),model);
        }
        public void Join(string invite,string name,int color,double time,Vehicle model=Vehicle.Aka)
        {
            var parts=invite.Trim().Split(':','#');
            if(parts.Length!=3 || !IPAddress.TryParse(parts[0],out var ip) || ip.AddressFamily!=AddressFamily.InterNetwork ||
               !int.TryParse(parts[1],out int port) || port<1 || port>65535 || parts[2].Length!=16)
                throw new FormatException("Вставьте приглашение целиком, вместе с кодом.");
            Code=parts[2];driver=Clean(name);paint=Mathf.Clamp(color,0,8);vehicle=model;now=time;
            var peer=new Peer(new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp),now);
            peers.Add(peer);
            peer.Connect=peer.Socket.BeginConnect(ip,port,null,null);
        }
        public void SetVehicle(Vehicle value)
        {
            if(Racing)return;
            vehicle=value;
            if(Me!=null)Me.Model=value;
            nextSend=0;
        }
        public void SetPaint(int value)
        {
            paint=Mathf.Clamp(value,0,8);
            if(!Racing && Me!=null)Me.Paint=paint;
            nextSend=0;
        }
        public void Begin(double time)
        {
            if(!Host||Racing||Count<2)return;
            Racing=true;Round++;start=time+3.15;now=time;ticks=0;nextSend=0;
            foreach(var p in Players)if(p!=null){p.Car=new Drive(Track,lanes[p.Slot],Laps);p.Input=0;}
        }
        public void Reset()
        {
            if(!Host)return;
            Racing=false;nextSend=0;
            foreach(var p in Players)if(p!=null){p.Car=null;p.Input=0;}
        }
        void Deny(Peer p,string reason)
        {
            p.Send(Msg.Denied,b=>b.Write(reason));
            throw new InvalidDataException();
        }
        static int ColorIndex(BinaryReader r)
        {
            int value=r.ReadByte();
            if(value>8)throw new InvalidDataException();
            return value;
        }
        static Vehicle ReadVehicle(BinaryReader r)
        {
            var model=(Vehicle)r.ReadByte();
            if(model!=Vehicle.Aka && model!=Vehicle.Chirik)throw new InvalidDataException();
            return model;
        }
        void Read(Peer p,Msg what,BinaryReader r)
        {
            if(!Host)
            {
                if(what==Msg.Denied){Error=r.ReadString();throw new EndOfStreamException();}
                if(what!=Msg.World||r.ReadInt32()!=Protocol)throw new InvalidDataException();
                ReadWorld(r);
                return;
            }
            if(p.Slot<0)
            {
                if(what!=Msg.Hello||r.ReadInt32()!=Protocol)Deny(p,"Нужна одинаковая версия игры.");
                if(r.ReadString()!=Code)Deny(p,"Неверный код комнаты.");
                if(Racing)Deny(p,"Заезд уже начался. Дождитесь следующего старта.");
                int slot=Array.IndexOf(Players,null);
                if(slot<0)Deny(p,"Все четыре места заняты.");
                var player=new Racer(slot,Clean(r.ReadString()),ColorIndex(r),ReadVehicle(r));
                p.Echo=r.ReadDouble();p.Slot=slot;Players[slot]=player;nextSend=0;
            }
            else
            {
                if(what!=Msg.Input)throw new InvalidDataException();
                p.Echo=r.ReadDouble();
                int round=r.ReadInt32();var input=(Keys)r.ReadByte();int color=ColorIndex(r);
                var player=Players[p.Slot];
                var model=ReadVehicle(r);
                if(!Racing){player.Paint=color;player.Model=model;}
                else if(round==Round)player.Input=input|(player.Input&Keys.Recover);
            }
        }
        void WriteWorld(Peer peer,BinaryWriter b)
        {
            // Subtract time spent waiting for the host's next snapshot from the RTT sample.
            b.Write(Protocol);b.Write((byte)peer.Slot);b.Write(peer.Echo+now-peer.Seen);
            b.Write(Round);b.Write(Racing);b.Write(Racing?Clock:0);
            b.Write(Track.City);b.Write((byte)Laps);
            foreach(var p in Players)
            {
                b.Write(p!=null);if(p==null)continue;
                b.Write(p.Name);b.Write((byte)p.Paint);b.Write((byte)p.Model);
                if(!Racing)continue;
                var d=p.Car;
                b.Write(d.Pos.x);b.Write(d.Pos.y);b.Write(d.Pos.z);
                b.Write(d.S);b.Write(d.W);b.Write(d.Path);b.Write(d.Grade);b.Write(d.Yaw);
                b.Write(d.Speed);b.Write(d.Steer);b.Write(d.Roll);b.Write(d.Pitch);
                b.Write(d.Rpm);b.Write(d.Slip);b.Write(d.Shake);b.Write(d.Impact);b.Write(d.Time);
                b.Write((byte)d.Cleared);b.Write((sbyte)d.Gear);b.Write(d.Braking);b.Write(d.Started);
            }
        }
        void ReadWorld(BinaryReader r)
        {
            MySlot=r.ReadByte();
            if(MySlot<1 || MySlot>=4)throw new InvalidDataException();
            double sample=(now-r.ReadDouble())*.5;
            if(sample>=0 && sample<1)latency=latency==0?sample:.85*latency+.15*sample;
            int round=r.ReadInt32();bool racing=r.ReadBoolean();
            float clock=r.ReadSingle();
            var track=r.ReadBoolean()?city:lake;
            int laps=r.ReadByte();
            if(laps<1 || laps>Drive.MaxLaps || (Racing && (Track!=track || Laps!=laps)))
                throw new InvalidDataException();
            Track=track;Laps=laps;
            if(float.IsNaN(clock) || Math.Abs(clock)>1000000)throw new InvalidDataException();
            if(racing && (!Racing || round!=Round || clock<-.35f))start=now-clock-latency;
            Racing=racing;Round=round;
            float F()
            {
                float v=r.ReadSingle();
                if(float.IsNaN(v)||Math.Abs(v)>1000000)throw new InvalidDataException();
                return v;
            }
            for(int i=0;i<Players.Length;i++)
            {
                if(!r.ReadBoolean()){ Players[i]=null;continue; }
                var p=Players[i]??=new Racer(i,"",0);
                p.Name=Clean(r.ReadString());p.Paint=ColorIndex(r);p.Model=ReadVehicle(r);
                if(!Racing){p.Car=null;continue;}
                var d=p.Car??=new Drive(Track,lanes[i],Laps);
                d.Pos=new Vector3(F(),F(),F());
                d.S=F();d.W=F();d.Path=F();d.Grade=F();d.Yaw=F();
                d.Speed=F();d.Steer=F();d.Roll=F();d.Pitch=F();
                d.Rpm=F();d.Slip=F();d.Shake=F();d.Impact=F();d.Time=F();
                d.Cleared=r.ReadByte();d.Gear=r.ReadSByte();d.Braking=r.ReadBoolean();d.Started=r.ReadBoolean();
                if(d.Cleared>d.Splits.Length || d.S<0 || d.S>Track.Length)throw new InvalidDataException();
            }
            if(Me==null||Players[0]==null)throw new InvalidDataException();
        }
        public void Tick(double time,Keys keys)
        {
            now=time;
            if(Host && listener.Pending())
            {
                var socket=listener.AcceptSocket();
                if(peers.Count<10)peers.Add(new Peer(socket,now));else socket.Dispose();
            }
            bool send=now>=nextSend || (!Host && keys!=lastKeys);
            if(send)nextSend=now+(Racing?1.0/30:.2);
            lastKeys=keys;
            for(int i=peers.Count-1;i>=0;i--)
            {
                var p=peers[i];
                try
                {
                    bool awaitingHello=Host?p.Slot<0:MySlot<0;
                    if(now-p.Seen>(awaitingHello?8:12))throw new TimeoutException();
                    if(p.Connect!=null)
                    {
                        if(!p.Connect.IsCompleted)continue;
                        p.Socket.EndConnect(p.Connect);p.Connect=null;
                        p.Send(Msg.Hello,b=>{b.Write(Protocol);b.Write(Code);b.Write(driver);b.Write((byte)paint);b.Write((byte)vehicle);b.Write(now);});
                    }
                    p.Pump(this);
                    if(!Host && Me!=null && send)
                        p.Send(Msg.Input,b=>{b.Write(now);b.Write(Round);b.Write((byte)keys);b.Write((byte)paint);b.Write((byte)vehicle);});
                }
                catch(Exception e) when (e is IOException || e is SocketException || e is TimeoutException ||
                    e is InvalidDataException || e is ArgumentException || e is FormatException || e is NotSupportedException)
                {
                    Drop(i);
                }
            }
            if(!Host)return;
            if(Racing)
            {
                Me.Input=keys|(Me.Input&Keys.Recover);
                int target=(int)(Clock*120);
                while(ticks<target)
                {
                    ticks++;
                    foreach(var p in Players)if(p!=null && !p.Car.Finished)
                    {
                        p.Car.Step(Track,p.Input,true);
                        p.Car.Time=ticks/120f;
                        p.Input&=~Keys.Recover;
                    }
                }
            }
            if(!send)return;
            for(int i=peers.Count-1;i>=0;i--)
            {
                var p=peers[i];if(p.Slot<0)continue;
                try {p.Send(Msg.World,b=>WriteWorld(p,b));}
                catch(Exception e) when (e is IOException || e is SocketException || e is NotSupportedException) {Drop(i);}
            }
        }
        void Drop(int i)
        {
            var p=peers[i];
            if(Host && p.Slot>=0)Players[p.Slot]=null;
            if(!Host && Error==null)Error=MySlot<0?"Нет связи. Проверьте адрес, порт и доступ к хосту.":"Связь с хостом потеряна. Комната закрыта.";
            p.Dispose();peers.RemoveAt(i);nextSend=0;
        }
        public void Dispose()
        {
            foreach(var p in peers)p.Dispose();
            peers.Clear();listener?.Stop();listener=null;
            Array.Clear(Players,0,Players.Length);MySlot=-1;Racing=false;
        }
    }
}
