using System;
using UnityEngine;

namespace Oka
{
    // Procedural effects follow engine speed and tyre slip. No external audio required.
    [RequireComponent(typeof(AudioSource))]
    public sealed class Motor : MonoBehaviour
    {
        public volatile float Rpm, Gas, Speed, Slip;
        public volatile bool Active, Muted, Sedan, Inside;
        public volatile int Gear;
        public volatile float Volume=1;
        volatile int cue;
        EngineSound aka,chirik,current;
        double tone, t, fade;
        volatile int rate;
#if OKA_CAPTURE
        [NonSerialized] public volatile float Peak;
#endif

        void Awake()
        {
            int hz=Math.Max(8000,AudioSettings.outputSampleRate);
            aka=new EngineSound(hz,false);chirik=new EngineSound(hz,true);
            rate=hz;
        }
        public void Cue(int hz){cue=hz;}

        void OnAudioFilterRead(float[] data,int channels)
        {
            if(rate<=0 || Muted){Array.Clear(data,0,data.Length);cue=0;tone=fade=0;return;}
            if(cue!=0){tone=cue;cue=0;t=0;}
            var engine=Sedan?chirik:aka;
            if(current==null || fade==0)current=engine;
            bool switching=engine!=current;
            current.Render(data,channels,Active && !switching,Rpm,Gas,Speed,Slip,Gear,Inside);
            double step=1.0/rate;
            float gain=Volume;
            for(int i=0;i<data.Length;i+=channels)
            {
                fade=switching?Math.Max(0,fade-step*100):Math.Min(1,fade+step*100);
                double value=data[i]*fade;
#if OKA_CAPTURE
                Peak=Math.Max(Peak,Math.Abs(data[i]));
#endif
                if(t<.34 && tone>0)value+=.12*Math.Sin(2*Math.PI*t*tone)*Math.Exp(-17*t);
                t+=step;
                for(int j=0;j<channels;j++)data[i+j]=(float)value*gain;
            }
        }
    }
}
