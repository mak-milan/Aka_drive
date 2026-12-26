using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Oka
{
    public enum Vehicle : byte { Aka, Chirik }

    public sealed class OkaCar
    {
        public static readonly string[] Colors={"#ceb997","#c62133","#fc6524","#ffcb17","#29bd96","#247dda","#9555d7","#f5f6fa","#292e3a"};
        public static readonly string[] Names={"Шампань","Вишня","Апельсин","Лимон","Мята","Лагуна","Сирень","Снег","Графит"};
        public static Color Paint(int i){ColorUtility.TryParseHtmlString(Colors[i],out var c);return c;}
        public readonly Transform Root;
        public readonly Vehicle Model;
        public bool Sedan=>Model==Vehicle.Chirik;
        public readonly bool[] Open=new bool[3];
        readonly float[] panel=new float[3];
        readonly Transform body,left,right,rearLeft,rearRight,hood,trunk,steering,tach,speed;
        readonly GameObject bonnetFrame,bootFrame;
        readonly Transform[] wheels;
        readonly List<(Transform a,Transform b,Transform rod)> supports=new List<(Transform,Transform,Transform)>();
        readonly Dictionary<string,Material> finishes=new Dictionary<string,Material>();
        readonly List<Renderer> mirrors=new List<Renderer>();
        readonly Material reflection;
        readonly TrailRenderer[] marks;
        readonly ParticleSystem dust;
        float spin;
        int paint=-1;

        public OkaCar(Transform model,Vehicle vehicle,Material glass=null,Material rubber=null)
        {
            Root=model;Model=vehicle;
            reflection=glass;
            body=Root.Find("Body");
            left=body.Find("Door.L");right=body.Find("Door.R");
            rearLeft=body.Find("RearDoor.L");rearRight=body.Find("RearDoor.R");
            hood=body.Find("Bonnet.Hinge");trunk=body.Find("Hatch.Hinge");
            if(Sedan)
            {
                bonnetFrame=hood.Find("Inner frame").gameObject;
                bootFrame=trunk.Find("Inner frame").gameObject;
            }
            steering=body.Find("Steering");tach=body.Find("Needle0");speed=body.Find("Needle1");
            wheels=new[]{Root.Find("Wheel.FL"),Root.Find("Wheel.FR"),Root.Find("Wheel.RL"),Root.Find("Wheel.RR")};
            foreach(var r in Root.GetComponentsInChildren<MeshRenderer>())
            {
                if(glass)r.gameObject.layer=8;
                var m=r.sharedMaterial;
                if(m.name=="mirror")mirrors.Add(r);
                if(m.name=="shell"||m.name=="brake"||m.name=="front"||m.name=="mirror")
                {
                    if(!finishes.TryGetValue(m.name,out var custom))
                        finishes[m.name]=custom=new Material(m){name=m.name};
                    r.sharedMaterial=custom;
                }
            }
            foreach(Transform a in body)
            {
                if(!a.name.Contains("foot"))continue;
                var b=(a.name.Contains("Bonnet")?hood:trunk).Find(a.name.Replace("foot","upper"));
                var rod=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(rod.GetComponent<Collider>());
                rod.name="Support";rod.transform.SetParent(body,false);
                rod.GetComponent<Renderer>().sharedMaterial=finishes["mirror"];
                if(glass)rod.layer=8;
                supports.Add((a,b,rod.transform));
            }
            if(rubber)
            {
                marks=new TrailRenderer[2];
                for(int i=0;i<2;i++)
                {
                    var t=marks[i]=new GameObject("Skid").AddComponent<TrailRenderer>();
                    var axle=wheels[i+2].localPosition;
                    t.transform.SetParent(Root,false);t.transform.localPosition=new Vector3(axle.x,.03f,axle.z);
                    t.time=8;t.widthMultiplier=.14f;t.minVertexDistance=.13f;
                    t.sharedMaterial=rubber;t.emitting=false;
                    t.startColor=t.endColor=new Color(.085f,.07f,.09f,.58f);
                    t.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                dust=new GameObject("Dust").AddComponent<ParticleSystem>();
                dust.transform.SetParent(Root,false);
                dust.transform.localPosition=new Vector3(0,.15f,-1.36f);
                var main=dust.main;main.startLifetime=.54f;main.startSize=.32f;main.startSpeed=.7f;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                var emission=dust.emission;emission.enabled=false;
                var shape=dust.shape;shape.enabled=false;
                var fade=dust.colorOverLifetime;fade.enabled=true;
                var gradient=new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(.42f,0),new GradientAlphaKey(0,1)});
                fade.color=gradient;
                var particles=dust.GetComponent<ParticleSystemRenderer>();
                particles.renderMode=ParticleSystemRenderMode.Mesh;
                particles.sharedMaterial=rubber;
                var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                particles.mesh=sphere.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(sphere);
            }
        }

        public void Release()
        {
            foreach(var material in finishes.Values)Object.Destroy(material);
            Root.gameObject.SetActive(false);
            Object.Destroy(Root.gameObject);
        }
        public void SetColor(int i)
        {
            if(paint==i)return;
            paint=i;
            var col=Paint(i);if(i==0)col.a=0;
            finishes["shell"].SetColor("_Tint",col);
        }
        public void Close()
        {
            for(int i=0;i<3;i++){Open[i]=false;panel[i]=0;}
            spin=0;
            if(marks!=null)foreach(var m in marks){m.emitting=false;m.Clear();}
            if(dust)dust.Clear();
            Animate(null,0,false);
        }

        public void Move(Course course,Drive d,float dt,bool smooth,bool inside)
        {
            float pitch=Atan(d.Grade)*Cos(d.Yaw-course.Road(d.S).Yaw);
            var rot=Quaternion.Euler(-pitch*Rad2Deg,d.Yaw*Rad2Deg,0);
            var pos=d.Pos+Vector3.up*.012f;
            float k=smooth && (pos-Root.position).sqrMagnitude<9 ? 1-Exp(-dt*29) : 1;
            Root.SetPositionAndRotation(Vector3.Lerp(Root.position,pos,k),Quaternion.Slerp(Root.rotation,rot,k));
            Animate(d,dt,inside);
        }
        public void Animate(Drive d,float dt,bool inside)
        {
            float steer=d?.Steer??0;
            if(d!=null && !d.Finished)spin=(spin+d.Speed*dt/wheels[0].localPosition.y*Rad2Deg)%360;
            for(int i=0;i<4;i++)wheels[i].localRotation=Quaternion.Euler(spin,i<2?steer*.48f*Rad2Deg:0,0);
            steering.localRotation=Quaternion.AngleAxis(-steer*1.75f*Rad2Deg,new Vector3(0,-.345f,.939f));
            body.localRotation=Quaternion.Euler(-(d?.Pitch??0)*Rad2Deg,0,(d?.Roll??0)*Rad2Deg);
            if(Sedan)
                speed.localRotation=Quaternion.Euler(0,0,Atan((1-(d?.Kmh??0)/80)*1.16f)*Rad2Deg);
            else
            {
                tach.localRotation=Quaternion.Euler(0,0,180*(1.135f-1.27f*(.11f+.77f*(d?.Rpm??0)))-2.91f*Rad2Deg);
                speed.localRotation=Quaternion.Euler(0,0,180*(1.135f-1.27f*(d?.Kmh??0)/200)-3.55f*Rad2Deg);
            }
            for(int i=0;i<3;i++)panel[i]=MoveTowards(panel[i],Open[i]?1:0,dt*1.35f);
            float A(int i)=>SmoothStep(0,1,panel[i]);
            left.localRotation=Quaternion.Euler(0,A(0)*69,0);
            right.localRotation=Quaternion.Euler(0,-A(0)*69,0);
            if(Sedan)
            {
                rearLeft.localRotation=Quaternion.Euler(0,A(0)*63,0);
                rearRight.localRotation=Quaternion.Euler(0,-A(0)*63,0);
                // Concealed braces need no draw calls or shadows during a race.
                if(bonnetFrame.activeSelf!=(panel[1]>0))bonnetFrame.SetActive(panel[1]>0);
                if(bootFrame.activeSelf!=(panel[2]>0))bootFrame.SetActive(panel[2]>0);
            }
            hood.localRotation=Quaternion.Euler(A(1)*(Sedan?67:-71),0,0);
            trunk.localRotation=Quaternion.Euler(A(2)*(Sedan?78:95),0,0);
            foreach(var pair in supports)
            {
                var dir=pair.b.position-pair.a.position;
                pair.rod.position=(pair.a.position+pair.b.position)*.5f;
                pair.rod.up=dir;
                pair.rod.localScale=new Vector3(.02f,dir.magnitude*.5f,.02f);
            }
            finishes["brake"].SetColor("_Glow",new Color(d?.Braking==true?.89f:.09f,.012f,0));
            finishes["front"].SetFloat("_Alpha",inside?.07f:.36f);
            if(reflection)foreach(var r in mirrors)r.sharedMaterial=inside?reflection:finishes["mirror"];
            if(marks==null||d==null)return;
            bool off=Abs(d.W)>Drive.Width;
            foreach(var m in marks)m.emitting=!off && d.Slip>.29f && !d.Finished;
            if((off||d.Slip>.29f)&&Abs(d.Speed)>4&&!d.Finished&&Random.value<dt*30)
                dust.Emit(new ParticleSystem.EmitParams {
                    position=Root.TransformPoint(Random.value<.5f?-.62f:.62f,.14f,-1.3f),
                    velocity=Vector3.up*.75f, startColor=off?new Color(.78f,.65f,.4f):Color.gray
                },1);
        }
    }
}
