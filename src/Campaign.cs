using Godot;
using System;
using System.Linq;
using static System.MathF;
namespace Farwater;

internal partial class Battle
{
    const int Goal=100;
    readonly int[] owners=[2,2,2];
    readonly float[] occupation=new float[3], points=new float[2];
    readonly int[] weight=new int[6];
    readonly string[] posts=["North Gate","Crown Bridge","Mill Ford"];
    int winner=-1;
    float supportReady, reservesReady;
    bool targeting, overtime;
    float nextWave;
    void NewCampaign()
    {
        Array.Clear(points); Array.Clear(occupation); Array.Fill(owners,2);
        supportReady=reservesReady=0; targeting=overtime=false; nextWave=12;
        winner=-1;
        for(int i=0;i<3;i++)standards[i].Mesh=silks[i,2];
    }
    static int CrossingZ(int i)=>(i-1)*29;
    void UpdateCampaign(float dt)
    {
        if(winner>=0 || overtime)return;
        Array.Clear(weight);
        foreach(var u in units)
        {
            if(!u.Alive || u.Kind==2)continue;
            int z=Span(u.Pos.Z);
            if(u.Point.DistanceSquaredTo(Crossing(z))>6.4f*6.4f)continue;
            weight[(z/29+1)*2+u.Team]+=u.Kind==1?4:1;
        }
        for(int i=0;i<3;i++)
        {
            int advantage=weight[2*i]-weight[2*i+1];
            float value=occupation[i];
            if(advantage!=0)
                value=Mathf.Clamp(value+Mathf.Clamp(advantage*.108f,-.62f,.62f)*dt,-1,1);
            else if(weight[2*i]==0)
                value=Mathf.MoveToward(value,owners[i]==0?1:owners[i]==1?-1:0,dt*.075f);
            occupation[i]=value;
            int state=value>=1?0:value<=-1?1:owners[i];
            if(state!=owners[i])
            {
                owners[i]=state; standards[i].Mesh=silks[i,state];
                Message(posts[i]+(state==0?" secured":" lost")); Chime(state==0?1:.71f);
            }
            if(state<2)points[state]=Min(Goal,points[state]+dt);
        }
        if(points[0]>=Goal || points[1]>=Goal)
        {
            int side=points[0]==points[1]? (owners.Count(i=>i==0)>owners.Count(i=>i==1)?0:1):points[0]>points[1]?0:1;
            winner=side; paused=true; cinema=targeting=help=stats=false; follow=null; Chime(winner==0?1.32f:.61f);
            return;
        }
        if(time>=nextWave)
        {
            nextWave=time+12;
            int lane=(int)(time/12)%3;
            // Stagger the opposing reserve waves and prioritize lost crossings.
            for(int j=0;j<3;j++)if(owners[(lane+j)%3]==0){lane=(lane+j)%3;break;}
            int deployed=0;
            foreach(var unit in units)
            {
                if(unit.Team==0 || unit.Kind!=0 || !unit.Alive || unit.Queued || unit.Next<unit.Route.Length) continue;
                if(unit.Point.DistanceTo(Crossing(Span(unit.Point.Y)))<7)continue;
                if(unit.Group!=lane && deployed<7)continue;
                PathTo(unit,Across(CrossingZ(lane),Rnd(logic,-3,3),Rnd(logic,-1.65f,1.65f)));
                if(++deployed==13)break;
            }
        }
    }
    void BridgeCommand(int index)
    {
        var p=Crossing(CrossingZ(index));
        if(chosen.Count>0)Issue(p);
        else {follow=null; focus=p; targetSize=34; mouse=Vector2.Zero;}
    }
    void CallReserves()
    {
        if(time<reservesReady){Message("Reserves regrouping");return;}
        int i=Enumerable.Range(0,3).OrderBy(n=>owners[n]==0?10000:Crossing(CrossingZ(n)).DistanceSquaredTo(focus)).First();
        int z=CrossingZ(i);
        var group=units.Where(a=>a.Team==0 && a.Kind==0 && a.Alive && !a.Selected && a.Point.DistanceTo(Crossing(Span(a.Point.Y)))>7)
            .OrderBy(a=>a.Manual?1000:a.Point.DistanceTo(Crossing(z))).Take(16).ToArray();
        if(group.Length==0){Message("No reserves available");return;}
        Deselect(); foreach(var u in group)Select(u);
        Issue(Crossing(z)); reservesReady=time+14;
        Message("Reserves to "+posts[i]); Chime(1.1f);
    }
    void Bombard(Vector2 p)
    {
        targeting=false;
        if(time<supportReady || !Seen(p)){Message("Target outside vision");return;}
        supportReady=time+22; marker=p; orderTime=1.25f;
        for(int i=0;i<9;i++)
        {
            var target=Ground(p+Vector2.FromAngle(i*2.4f)*(.34f*i));
            shots.Add(new Shot{From=target+new Vector3(-13,19,-22),To=target,Type=4,Team=0,Life=1.06f+i*.149f,Power=92});
            launches++;
        }
        Message("Barrage inbound"); Chime(.88f);
    }
    void ShellDamage(Vector3 at)
    {
        Blow(at,.98f);
        foreach(var u in units)
        {
            if(!u.Alive || u.Team==0 || u.Kind==2 || u.Pos.DistanceSquaredTo(at)>8.5f)continue;
            Hit(new Shot{To=u.Pos,Target=u,Power=82});
        }
        foreach(var b in sites)
        {
            if(b.Team==0 || b.Down || b.Pos.DistanceTo(Xz(at))>Footprint(b)+1)continue;
            if(b.Hp<=280) Wreck(b); else b.Hp-=280;
        }
    }
    void RunMissionChecks()
    {
        // Exercise navigation without random combat casualties. Follow actual
        // grid orders from one dry bank to the other, including the sloped decks.
        foreach(int z in new[]{-29,0,29})
        {
            ResetBattle(); var u=units[1];
            u.Pos=Ground(Across(z,-12));
            var end=Across(z,12);
            Select(u); Issue(end); RequestPaths();
            bool crossed=false;
            for(int i=0;i<480;i++)
            {
                GroundMove(u,Step);
                crossed|=OnBridge(u.Point);
                RequireWalkable(u);
            }
            Require(crossed && u.Point.DistanceTo(end)<1.5f && u.Point.X>Bend(u.Point.Y),"bank to bank "+z);
        }
        void RequireWalkable(Fighter u)
        {
            if(!OnBridge(u.Point) && Abs(u.Pos.X-Bend(u.Pos.Z))<Bank(u.Pos.Z)-.2f)
                throw new InvalidOperationException("Path entered water "+u.Pos);
        }
        ResetBattle();
        var a=units[0]; a.Pos=Ground(Crossing(0));
        for(int i=0;i<360;i++) UpdateCampaign(Step);
        Require(owners[1]==0 && points[0]>1,"capture and score");
        var tank=units.First(f=>f.Team==1 && f.Kind==1);tank.Pos=Ground(Crossing(0));
        for(int i=0;i<240;i++)UpdateCampaign(Step);
        Require(owners[1]==1 && points[1]>0,"counterattack");
        points[1]=99.99f; UpdateCampaign(Step);
        Require(winner==1 && paused,"defeat");
        ResetBattle(); a.Pos=Ground(Crossing(0));points[0]=99.99f;
        for(int i=0;i<360;i++)UpdateCampaign(Step);
        Require(winner==0 && paused,"victory");
        Action(Key.R); Require(winner<0&&!paused&&points.All(p=>p==0),"new campaign");
        Action(Key.Q); Require(chosen.Count==16 && chosen.All(u=>u.Manual && u.Queued),"reserve orders");
        Deselect(); Action(Key.G);
        Require(targeting,"support targeting");
        var objective=sites[6]; Bombard(objective.Pos);
        var salvo=shots.ToArray(); foreach(var shot in salvo)Hit(shot);
        Require(salvo.Length==9 && objective.Down && time<supportReady,"barrage impacts and cooldown");
        ResetBattle();
        // Finish a normal skirmish from zero points with in-game orders.
        for(int i=0;i<30*225 && winner<0;i++)
        {
            if(i==45){Action(Key.Key2);Action(Key.Key5);Deselect();}
            if(i%540==120){Action(Key.Q);Deselect();}
            if(i%720==300)Bombard(Across(0,5));
            Tick(Step);
        }
        GD.Print(FormattableString.Invariant($"Skirmish {time:F1}s  West {points[0]:F1}  East {points[1]:F1}"));
        Require(winner>=0 && points[winner]>=Goal && paused,"complete skirmish");
    }
}
