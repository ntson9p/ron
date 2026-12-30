using Godot;
using System;
using System.IO;
using static System.MathF;

namespace Farwater;
internal partial class Battle
{
    sealed partial class Ember
    {
        // A short pressure transient, filtered noise, low-end tail, and a
        // handful of stereo reflections. Live and captured playback use
        // the same sample buffers and the same simulation clock.
        const int Hz=44100;
        readonly byte[][] effects=new byte[4][];
        static readonly float[] shots=[.39f,1.57f,1.94f,2.14f,2.49f,2.54f,3.92f,4.89f,5.94f];
        void BuildSound(){
            for(int type=0;type<4;type++){
                bool gun=type==3;
                var rng=new Random(2291+type*773);
                int n=(int)(Hz*(gun?1.2f:3.4f));
                var signal=new float[n];
                float mid=0,mid2=0,lo=0,d=0,room=0;
                for(int i=0;i<n;i++){
                    float t=(float)i/Hz;
                    float hiss=rng.NextSingle()*2-1;
                    mid+=.31f*(hiss-mid);mid2+=.08f*(hiss-mid2);lo+=.018f*(hiss-lo);
                    d+=.006f*(hiss-d);room+=.0028f*(hiss-room);
                    float f=type switch{0=>51,1=>37,2=>63,_=>87};
                    float decay=gun?6:type==1?1.58f:2.18f;
                    float pressure=Sin(Tau*f*(t+.058f*(1-Exp(-46*t))))*Exp(-(gun?22:12)*t);
                    float bump=Max(t-.088f,0);
                    float noise=(mid*.31f+hiss*.32f)*Exp(-58*t)+mid2*1.76f*Exp(-17*t);
                    noise+=((lo-room)*3.31f+(d-room)*6.15f)*Exp(-decay*t);
                    noise+=.97f*mid2*Exp(-bump*7)*Min(bump*70,1);
                    signal[i]=(.54f*pressure+noise)*Sat(t*1800);
                }
                byte[] bytes=effects[type]=new byte[n*4];
                for(int c=0;c<2;c++){
                    float[] mix=(float[])signal.Clone();
                    for(int echo=0;echo<13;echo++){
                        int delay=(int)((.038f+echo*.038f+.023f*rng.NextSingle())*Hz);
                        float strength=(.14f+.15f*rng.NextSingle())*Exp(-echo*.18f);
                        float m=0;
                        for(int j=delay;j<n;j++){
                            m+=.119f*(signal[j-delay]-m);
                            mix[j]+=m*strength;
                        }
                    }
                    for(int i=0;i<n;i++){
                        short v=(short)((gun?8500:18200)*Tanh(mix[i]*1.52f)*Sat((n-i)*.001f));
                        bytes[4*i+2*c]=(byte)v;bytes[4*i+2*c+1]=(byte)(v>>8);
                    }
                }
                app.cues[type]=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=Hz,Stereo=true,Data=bytes};
            }
        }
        void Soundtrack(){
            var mix=new float[(int)(11.8*Hz)*2];
            void Add(float t,int id){
                var data=effects[id];int n=2*(int)(t*Hz);
                for(int i=0;i<data.Length/2&&i+n<mix.Length;i++)mix[i+n]+=BitConverter.ToInt16(data,2*i);
            }
            foreach(float t in shots)Add(t,3);
            foreach(var b in bursts)Add(b.Time,b.Style);
            using var writer=new BinaryWriter(File.Create(Path.Combine(output,"sound.wav")));
            writer.Write("RIFF"u8);writer.Write(mix.Length*2+36);
            writer.Write("WAVEfmt "u8);writer.Write(16);writer.Write((short)1);writer.Write((short)2);
            writer.Write(Hz);writer.Write(Hz*4);writer.Write((short)4);writer.Write((short)16);
            writer.Write("data"u8);writer.Write(mix.Length*2);
            foreach(float v in mix)writer.Write((short)(29400*Tanh(v/26000)));
        }
    }
}
