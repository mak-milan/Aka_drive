using System;

namespace Oka
{
    // One instance per listener. All history lives on the audio thread.
    public sealed class EngineSound
    {
        // Constant peak gain band-pass. Filter frequencies are in Hz, independent
        // of the combustion frequency: the exhaust and intake have fixed lengths.
        struct Resonance
        {
            readonly double gain,a1,a2;
            double x1,x2,y1,y2;
            public Resonance(double hz,double q,int rate)
            {
                double w=2*Math.PI*hz/rate,alpha=Math.Sin(w)/(2*q);
                gain=alpha/(1+alpha);a1=2*Math.Cos(w)/(1+alpha);a2=(alpha-1)/(1+alpha);
                x1=x2=y1=y2=0;
            }
            public double Process(double x)
            {
                double y=gain*(x-x2)+a1*y1+a2*y2;
                x2=x1;x1=x;y2=y1;y1=y;
                return y;
            }
        }

        readonly bool sedan;
        readonly double dt,idle,limit,decay,valveDecay,airRate,tailRate,cabinRate,noiseScale;
        Resonance exhaust,pipe,intake,head,tyres,block,manifold;
        readonly double[] echoes;
        int cursor;
        double reflected,overrun;
        double crank,power,pressure,tail,flutter,clatter,air,road,cabin;
        double revs,load,damping,volume,cut,beat=1;
        int previousGear,stroke;
        uint seed=2971;

        public EngineSound(int rate,bool chirik)
        {
            sedan=chirik;
            idle=sedan?845:935;
            limit=sedan?5750:5500;
            dt=1.0/rate;
            noiseScale=Math.Sqrt(rate/24000.0);
            decay=Math.Exp(-dt*(sedan?475:365));
            valveDecay=Math.Exp(-dt*820);
            airRate=1-Math.Exp(-dt*5900);
            tailRate=1-Math.Exp(-dt*225);
            cabinRate=1-Math.Exp(-dt*3300);
            exhaust=new Resonance(sedan?106:134,1.35,rate);
            pipe=new Resonance(sedan?226:315,1.8,rate);
            intake=new Resonance(sedan?452:575,2.1,rate);
            head=new Resonance(sedan?1360:1850,2.8,rate);
            block=new Resonance(sedan?730:880,4,rate);
            manifold=new Resonance(sedan?356:265,2.6,rate);
            echoes=new double[(int)(rate*(sedan?.0123:.0096))];
            tyres=new Resonance(960,3.8,rate);
        }

        double Noise()
        {
            seed=unchecked(seed*1664525+1013904223);
            return seed/2147483648.0-1;
        }

        public void Render(float[] data,int channels,bool active,float rpm,float throttle,
            float speed,float slip,int gear,bool inside)
        {
            if(!active && volume<.00001)
            {
                Array.Clear(data,0,data.Length);
                previousGear=0;revs=load=cut=0;
                return;
            }
            if(active && previousGear!=0 && gear!=previousGear)cut=.135;
            previousGear=gear;
            double target=Math.Min(1,Math.Max(0,rpm));
            for(int i=0;i<data.Length;i+=channels)
            {
                cut=Math.Max(0,cut-dt);
                double gas=cut>0?0:throttle;
                load+=(gas-load)*dt*(gas<load?43:16);
                revs+=(target-revs)*dt*(cut>0?18:12);
                damping+=((inside?1:0)-damping)*dt*12;
                volume+=((active?1:0)-volume)*dt*25;
                double n=Noise()*noiseScale;
                flutter+=(n-flutter)*dt*36;
                // Two crank revolutions per four-stroke cycle. The twin fires
                // once per revolution, the inline four twice. Idle wanders most.
                double hz=(idle+(limit-idle)*revs)/60;
                crank+=dt*hz*(sedan?2:1)*(1+flutter*(.58-.49*revs))*beat;
                if(crank>=1)
                {
                    crank-=1;
                    stroke=(stroke+1)%(sedan?4:2);
                    beat=1+Noise()*(sedan?.029:.045)*(1-.45*revs);
                    double balance=sedan?(stroke==0?1.06:stroke==2?.95:1):(stroke==0?1.15:.85);
                    power+=balance*(1+Noise()*(.28-.11*revs));
                    clatter+=.9+.35*Noise();
                    if(load<.15 && revs>.27 && Noise()>.82)overrun+=.35;
                }
                power*=decay;clatter*=valveDecay;
                // Rounded pressure rise, AC coupling and a turbulent air path.
                pressure+=(power-pressure)*airRate;
                tail+=(pressure-tail)*tailRate;
                air+=(n-air)*airRate;
                road+=(n-road)*dt*970;
                overrun-=overrun*dt*100;
                double pulse=(pressure-tail)*(1+air*.66)+overrun*air;
                // A fraction of the pulse returns from the silencer after a
                // fixed round trip. The harmonics change as revs sweep past it.
                reflected+=(echoes[cursor]-reflected)*airRate;
                echoes[cursor]=pulse-.46*reflected;
                if(++cursor==echoes.Length)cursor=0;
                double bark=exhaust.Process(pulse+.52*reflected)*1.12+pipe.Process(pulse-.38*reflected)*.69;
                double breath=intake.Process(pulse+air*.81)+.7*manifold.Process(air);
                double rattle=n*(clatter+.08+.18*revs);
                double valves=head.Process(rattle)+block.Process(rattle)*1.45;
                double combustion=(bark+breath*(.31+.51*load)+.13*pulse)*
                    (.19+.14*load-.043*revs)*(1-.43*Math.Min(1,cut*30));
                double engine=combustion+valves*(sedan?.113:.145)+air*load*.024;
                double surface=(road*.29+air*.052)*Math.Min(1,speed/36)+tyres.Process(n)*slip*.28;
                double mix=engine+surface;
                cabin+=(mix-cabin)*cabinRate;
                double value=volume*(mix*(1-.88*damping)+cabin*.70*damping);
                float sample=(float)(value/(1+Math.Abs(value)));
                for(int j=0;j<channels;j++)data[i+j]=sample;
            }
        }
    }
}
