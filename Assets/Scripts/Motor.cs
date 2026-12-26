using System;
using UnityEngine;

namespace Oka
{
    // Procedural effects follow engine speed and tyre slip. No external audio required.
    [RequireComponent(typeof(AudioSource))]
    public sealed class Motor : MonoBehaviour
    {
        public volatile float Rpm, Gas, Speed, Slip;
        public volatile bool Active, Muted;
        public volatile float Volume=1;
        volatile int cue;
        double phase, tone, t, level, noise, freq;
        int rate;
        uint seed=7;

        void Awake(){rate=Math.Max(8000,AudioSettings.outputSampleRate);}
        public void Cue(int hz){cue=hz;}

        void OnAudioFilterRead(float[] data,int channels)
        {
            if(rate<=0)return;
            if(cue!=0){tone=cue;cue=0;t=0;}
            double step=1.0/rate;
            for(int i=0;i<data.Length;i+=channels)
            {
                level+=((Active?.08+Gas*.047+Rpm*.04:0)-level)*step*18;
                freq+=((29+93*Rpm)-freq)*step*22;
                phase=(phase+step*freq)%2;
                double p=phase*Math.PI;
                double engine=.52*Math.Sin(p)+.36*(2*(phase%1)-1)+.26*Math.Sin(4*p)+.09*Math.Sin(6*p);
                seed=unchecked(seed*1664525+1013904223);
                noise+=((seed/2147483648.0-1)-noise)*(.075+.11*Slip);
                double value=level*(engine+noise*(Speed*.042+Slip*2.7));
                if(t<.34 && tone>0)value+=.12*Math.Sin(2*Math.PI*t*tone)*Math.Exp(-17*t);
                t+=step;
                for(int j=0;j<channels;j++)data[i+j]=Muted?0:(float)value*Volume;
            }
        }
    }
}
