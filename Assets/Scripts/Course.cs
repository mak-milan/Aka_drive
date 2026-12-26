using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Oka
{
    // Metres. The source glTF and the sampled Catmull-Rom road both have Z reflected on import.
    public sealed class Course
    {
        public struct Sample
        {
            public Vector3 pos, right;
            public float grade, s, w;
            public float Yaw => Atan2(-right.z, right.x);
        }

        public readonly float Length;
        public readonly bool City;
        public string Name => City?"Ярославль":"Озёрный перевал";
        public string RecordPrefix(int laps) => !City && laps==1?"":(City?"yar.":"lake.")+laps+".";
        public readonly float[] Gates;
        readonly Sample[] nodes;
        readonly float step;
        public Course(TextAsset track, bool city=false)
        {
            City=city;
            using var r = new BinaryReader(new MemoryStream(track.bytes));
            Length = r.ReadSingle();
            nodes = new Sample[(int)r.ReadSingle()];
            step = Length / nodes.Length;
            for (int i = 0; i < nodes.Length; i++)
                nodes[i] = new Sample {
                    pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()),
                    right = new Vector3(r.ReadSingle(),0,r.ReadSingle()), grade = r.ReadSingle()
                };
            Gates = new[] {.12f, .25f, .375f, .5f, .625f, .75f, .875f, 1};
            for (int i=0; i<Gates.Length; i++) Gates[i]*=Length;
        }
        Sample Node(int i) => nodes[(i+nodes.Length)%nodes.Length];
        public static float Angle(float a) => Atan2(Sin(a), Cos(a));
        public Sample Road(float s)
        {
            float u = Repeat(s,Length)/step;
            int k = FloorToInt(u);
            var p=Node(k); var q=Node(k+1);
            float t=u-k;
            return new Sample {pos=Vector3.Lerp(p.pos,q.pos,t), right=Vector3.Lerp(p.right,q.right,t),
                grade=Lerp(p.grade,q.grade,t),s=Repeat(s,Length)};
        }
        public Sample Locate(Vector3 p,float seed)
        {
            int k=FloorToInt(seed/step), hit=k;
            float best=float.MaxValue;
            for(int j=k-15;j<=k+15;j++)
            {
                var d=Node(j).pos-p;
                float sq=d.x*d.x+d.z*d.z;
                if(sq<best){best=sq;hit=j;}
            }
            var a=Node(hit);
            var r=Road(hit*step-(p.x-a.pos.x)*a.right.z+(p.z-a.pos.z)*a.right.x);
            r.w=Vector3.Dot(p-r.pos,r.right);
            return r;
        }
    }

    [System.Flags]
    public enum Keys : byte { Gas=1, Brake=2, Left=4, Right=8, Lock=16, Recover=32 }

    public sealed class Drive
    {
        public const float Dt=1f/120;
        public const float Width=5.45f;
        public Vector3 Pos;
        public float S, W, Path, Grade, Yaw, Rolling, Speed, Steer, Roll, Pitch, Rpm, Slip, Impact, Shake, Time;
        public int Cleared, Gear;
        public bool Braking, Started;
        public const int MaxLaps=10;
        public readonly float[] Splits;
        public readonly int Laps;
        public readonly float Distance;
        public bool Finished => Cleared==Splits.Length;
        readonly int gatesPerLap;
        public int Lap => Min(Laps,Cleared/gatesPerLap+1);
        public int LapGate => Finished?gatesPerLap:Cleared%gatesPerLap;
        public float Kmh => Abs(Speed)*3.6f;
        static readonly float[] gearLimits={28,28,55,86,115,148};
        public Drive(Course course,float lane=0,int laps=1)
        {
            Laps=Clamp(laps,1,MaxLaps);
            gatesPerLap=course.Gates.Length;
            Splits=new float[Laps*gatesPerLap];
            Distance=Laps*course.Length;
            Path=-14;
            S=course.Length+Path;
            Recover(course,lane);
            Gear=1;
        }
        public void Recover(Course course,float lane=0)
        {
            var a=course.Road(S);
            Pos=a.pos+a.right*lane; Grade=a.grade; W=lane;
            Rolling=Yaw=a.Yaw;
            Speed=Steer=Roll=Pitch=Slip=Impact=Shake=0;
        }
        static float Damp(float from,float to,float k)=>Lerp(from,to,1-Exp(-Dt*k));
        public void Step(Course course,Keys keys,bool online)
        {
            if(Finished)return;
            if((keys&Keys.Recover)!=0) Recover(course);
            if(Started||online) Time+=Dt;
            bool gas=(keys&Keys.Gas)!=0, brake=(keys&Keys.Brake)!=0, hand=(keys&Keys.Lock)!=0;
            float before=Speed,v=Abs(Speed);
            bool off=Abs(W)>Width-.16f;
            Braking=hand||(brake&&Speed>0);
            float input=((keys&Keys.Right)!=0?1:0)-((keys&Keys.Left)!=0?1:0);
            Steer=input!=0?MoveTowards(Steer,input,Dt*(v<8?5.8f:4.15f)):Damp(Steer,0,10);
            Speed=MoveTowards(Speed,0,Dt*(.56f+.0042f*v*v+(off?1.9f+v*.45f:0)));
            if(hand || (gas&&brake)) Speed=MoveTowards(Speed,0,Dt*(hand?9.4f:13));
            else if(gas) Speed+=Dt*(before<-.5f?12:6.25f-.014f*v);
            else if(brake) Speed-=Dt*(before>.2f?12.4f:3.85f);
            if(!hand&&(v>.35f||gas||brake)) Speed-=Grade*8.2f*Cos(Yaw-course.Road(S).Yaw)*Dt;
            Speed=Clamp(Speed,-8.5f,36.8f);
            float limit=Min(v*.21f,Min(1.58f,1.73f-.029f*v))+(hand?.63f*Clamp01(v/9):0);
            float turn=Steer*limit*System.Math.Sign(Speed);
            Yaw=Course.Angle(Yaw+turn*Dt);
            Rolling=Course.Angle(Rolling+Course.Angle(Yaw-Rolling)*(1-Exp(-Dt*(hand?3.5f:off?6.4f:11.4f))));
            Slip=Clamp01((Abs(Course.Angle(Yaw-Rolling))-.073f)*4+(hand?.51f:0))*Clamp01(v/9);
            Roll=Damp(Roll,turn*Speed*.0023f,6);
            Pitch=Damp(Pitch,Clamp((Speed-before)/Dt*.00245f,-.04f,.02f),6.5f);
            Pos+=new Vector3(Sin(Rolling),0,Cos(Rolling))*(Speed*Dt);
            var road=course.Locate(Pos,S);
            float advance=road.s-S;
            if(advance>course.Length*.5f)advance-=course.Length;
            if(advance<-course.Length*.5f)advance+=course.Length;
            Path+=advance; S=road.s; W=road.w; Pos.y=road.pos.y; Grade=road.grade;
            float rel=Course.Angle(Yaw-road.Yaw),severity=Abs(Sin(rel));
            float bound=7.15f-.99f-.83f*severity;
            foreach(float gate in course.Gates)
            {
                float gap=Abs(S-gate);
                bound-=1.62f*Clamp01((8-Min(gap,course.Length-gap))/6);
            }
            Impact=Max(0,Impact-Dt);
            Shake=Damp(Shake,0,9);
            if(Abs(W)>bound)
            {
                float side=Sign(W);
                W=bound*side; Pos=road.pos+road.right*W;
                if(side*Sin(rel)*Speed>0 && Impact<=0)
                {
                    Shake=Min(1,v*severity/9); Impact=.38f;
                    if(severity>.55f)Speed*=-.19f;
                    else
                    {
                        Speed*=.85f-.56f*severity;
                        float tangent=road.Yaw+(Cos(rel)<0?PI:0);
                        Yaw=Rolling=tangent-side*Sign(Speed)*Sign(Cos(rel))*(.06f+severity*.27f);
                    }
                }
            }
            if(Path>=0 && !Started){Started=true;if(!online)Time=0;}
            if(Started && Path>=(Lap-1)*course.Length+course.Gates[LapGate])Splits[Cleared++]=Time;
            Gear=Speed<-.1f?-1:Kmh<28?1:Kmh<55?2:Kmh<86?3:Kmh<115?4:5;
            Rpm=Clamp01(Kmh/gearLimits[Max(0,Gear)]*.94f+(gas?.05f:0));
        }
    }
}
