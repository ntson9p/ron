using Godot;
using System;
using static System.MathF;

namespace Farwater;
internal partial class Battle
{
    readonly AudioStreamWav[] cues=new AudioStreamWav[6];
    readonly AudioStreamPlayer[] voices=new AudioStreamPlayer[12];
    readonly float[] soundLimit=new float[6];
    bool muted;
    int voice;
    void SoundBank()
    {
        GetTree().AutoAcceptQuit=false;
        GetWindow().CloseRequested+=FinishGame;
        var rand=new Random(748);
        const int rate=22050;
        float[] duration=[.28f,.36f,.81f,1.44f,2.14f,.92f];
        for(int j=0;j<cues.Length;j++)
        {
            byte[] data=new byte[(int)(duration[j]*rate)*2];
            float low=0, bass=0, air=0;
            for(int i=0;i<data.Length/2;i++)
            {
                float t=(float)i/rate;
                float hiss=2*rand.NextSingle()-1;
                low+=.36f*(hiss-low); bass+=.046f*(low-bass); air+=.012f*(bass-air);
                float f=t*Tau;
                float a=j switch{
                    0=>(.46f*Sin(578*f)+.26f*Sin(869*f)+.09f*hiss)*Exp(-21*t)+.154f*Sin(1150*f)*Exp(-400*Pow(t-.078f,2)),
                    1=>(.36f*hiss+low*.64f+.46f*Sin(f*163))*Exp(-58*t)+.37f*low*Exp(-13*t),
                    2=>(.44f*low+.31f*hiss)*Exp(-29*t)+(.62f*Sin(f*(49+56*Exp(-26*t)))+bass)*Exp(-7.8f*t),
                    3=>(.53f*Sin(f*(43+44*Exp(-17*t)))+.42f*low)*Exp(-7*t)+(.36f*low+1.74f*bass)*Exp(-2.82f*t),
                    5=>Pulse(t,1)+Pulse(t-.115f,1.27f)+Pulse(t-.283f,.72f)+Pulse(t-.45f,1.13f)*.56f,
                    _=>(air*3+bass*.69f+low*.17f+.082f*Sin(f*(186-t*37)))*Exp(-3.46f*Pow(t-.85f,2))
                };
                short value=(short)(Mathf.Clamp(a,-1,1)*29300*Min(1,t*1400)*Min(1,(duration[j]-t)*16));
                data[i*2]=(byte)(value&255); data[i*2+1]=(byte)(value>>8);
            }
            cues[j]=new AudioStreamWav{Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=rate,Data=data};
        }
        for(int i=0;i<voices.Length;i++){voices[i]=new AudioStreamPlayer(); AddChild(voices[i]);}
    }
    static float Pulse(float t,float ratio)
    {
        if(t<0)return 0;
        float phase=Tau*ratio*(115*t+60*(1-Exp(-15*t)));
        return (.46f*Sin(phase)+.14f*Sin(phase*2.07f))*Exp(-8.6f*t)*Min(1,t*370);
    }
    bool closing;
    void StopVoices()
    {
        foreach(var v in voices) if(v!=null){ v.Stop(); v.Stream=null; }
    }
    void FinishGame()
    {
        if(closing)return;
        closing=true;
        StopVoices();
        // Allow the mixer a final buffer before tearing down the .NET host.
        GetTree().CreateTimer(.32).Timeout+=()=>GetTree().Quit();
    }
    void PlaySound(int id, float db,float pitch)
    {
        if(muted || closing)return;
        for(int i=0;i<voices.Length;i++)
        {
            var v=voices[voice];
            voice=(voice+1)%voices.Length;
            if(v.Playing)continue;
            v.Stream=cues[id];v.VolumeDb=db;v.PitchScale=pitch;
            v.Play();
            break;
        }
    }
    void Chime(float pitch)=>PlaySound(0,-13,pitch);
    void Cue(int id,Vector3 p)
    {
        if(muted || soundLimit[id]>time)return;
        float distance=Xz(p).DistanceTo(focus)/size;
        if(distance>1.08f)return;
        soundLimit[id]=time+(id==1?.114f:id==4?3.91f:.228f);
        PlaySound(id,(id==1?-19:id==4?-9:-12)-13*distance,1+.14f*Sin(p.X+time));
    }
}
