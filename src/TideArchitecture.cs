using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using static System.MathF;

namespace Farwater;
internal partial class Battle
{
    internal partial class Tide
    {
        readonly record struct Attachment(int First,int End,Vector3 Base,float Radius);
        sealed record BuildingPlan(string Key,string Wall,string Frame,string Roof,string Cover,bool Storage,
            float Thickness,float Course,float Unit,float Rise,float Eaves,float[] Heights,Attachment[] Mounts);
        int[] plots=Array.Empty<int>();
        int plotIndex=-1;
        void VisitPlot(int step){
            if(plots.Length==0)return;
            plotIndex=(plotIndex+step+plots.Length)%plots.Length;
            var site=sites[plots[plotIndex]];
            if(!Armed)selected=100;
            helm=false;tracking=0;pan=false;
            focus=site.Bounds.GetCenter()+Vector2.Down*3;
            float fit=Min(870/site.Bounds.Size.X,490/site.Bounds.Size.Y);
            if(Plans[site.Id].Wings!=null)fit=Min(902/site.Bounds.Size.X,536/site.Bounds.Size.Y);
            zoom=goal=Math.Clamp(fit*(FleetAction?1.16f:1),3,8.5f);
            Notice($"{site.Name}    /    Right-click to fire");
        }

        // The authoring pass appends the exact plans to the geometry stream
        // before lighting. A stale split into lots must fail before play.
        void LoadPlans(BinaryReader reader){
            Plans.Clear();
            if(age==2)foreach(var (id,plan) in Profiles.All)Plans.Add(id,plan);
            if(reader.ReadUInt32()!=0x31444c42)throw new InvalidDataException("Missing BLD1 building catalog");
            using var json=JsonDocument.Parse(reader.ReadBytes(reader.ReadInt32()));
            FramePlan ReadSection(JsonElement spec,Site site,int first){
                string Name(string key)=>spec.GetProperty(key).GetString();
                float Value(string key)=>spec.GetProperty(key).GetSingle();
                var id=spec.GetProperty("site").GetInt32();
                var count=spec.GetProperty("faces").GetInt32();
                if(site.Id!=id||site.Name!=Name("name")||count<=0||count>site.Points.Length/4-first)
                    throw new InvalidDataException($"Lot {id} does not match its baked plan. Rebuild this port.");
                var origin=spec.GetProperty("origin");
                var center=new Vector3(origin[0].GetSingle(),origin[1].GetSingle(),origin[2].GetSingle());
                var heights=spec.GetProperty("levels").EnumerateArray().Select(x=>x.GetSingle()).ToArray();
                var mounts=new List<Attachment>();
                foreach(var m in spec.GetProperty("attachments").EnumerateArray()){
                    var a=new Attachment(m[0].GetInt32(),m[1].GetInt32(),
                        new(m[2].GetSingle(),m[4].GetSingle(),m[3].GetSingle()),m[5].GetSingle());
                    if(a.First<0||a.End>count||a.End<=a.First)throw new InvalidDataException("Invalid roof support range");
                    mounts.Add(a with{First=a.First+first,End=a.End+first});
                }
                float w=Value("width"),d=Value("depth");
                string wall=Name("wall");
                bool stone=wall=="stone";
                float course=Value("course"),unit=Value("unit");
                var design=new BuildingPlan(Name("key"),wall,Name("frame"),Name("roof"),Name("cover"),
                    Name("use")=="storage",Value("thickness"),course>0?course:stone?2.54f:1.54f,
                    unit>0?unit:stone?5.9f:3.85f,Value("rise"),2+heights.Sum(),heights,mounts.ToArray());
                if(!center.IsFinite()||heights.Length==0||w<=0||d<=0||!float.IsFinite(design.Eaves))
                    throw new InvalidDataException("Invalid dimensions for "+site.Name);
                float radius=Math.Clamp(Min(w,d)*.29f,9.8f,16.5f);
                return new FramePlan(center,Yaw(Value("angle")),w*.5f,d*.5f,2,heights[0],heights.Length,
                    spec.GetProperty("bays").GetInt32(),radius,true,design){Start=first,End=first+count};
            }
            foreach(var spec in json.RootElement.EnumerateArray()){
                var site=sites[spec.GetProperty("site").GetInt32()];
                var main=ReadSection(spec,site,0);
                int next=main.End;
                if(spec.TryGetProperty("wings",out var wings)){
                    var list=new List<FramePlan>();
                    foreach(var part in wings.EnumerateArray()){
                        var wing=ReadSection(part,site,next);
                        list.Add(wing);next=wing.End;
                    }
                    main=main with{Wings=list.ToArray()};
                }
                if(next!=site.Points.Length/4)throw new InvalidDataException("Unassigned faces on "+site.Name);
                Plans.Add(site.Id,main);
            }
            // Prefer clear street frontages in the first tour cycle. Test
            // using the same projection as the player's right click.
            int Visibility(KeyValuePair<int,FramePlan> item){
                int points=0;
                var f=item.Value;
                for(int i=-2;i<=2;i++){
                    var front=f.World(new Vector3(i*.32f*f.X,.53f*f.Roof,f.Z));
                    var side=f.World(new Vector3(-f.X,.53f*f.Roof,i*.32f*f.Z));
                    if(Aim(Chart(front),out _)?.Id==item.Key)points+=3;
                    if(Aim(Chart(side),out _)?.Id==item.Key)points++;
                }
                return points;
            }
            plots=Plans.Where(p=>p.Value.Design!=null)
                .GroupBy(p=>p.Value.Design.Key)
                .OrderByDescending(g=>g.First().Value.Wings!=null)
                .ThenByDescending(g=>g.First().Value.Design.Storage&&g.First().Value.Design.Frame=="steel")
                .SelectMany(g=>g.OrderByDescending(Visibility).Select((item,rank)=>(item.Key,rank)))
                .OrderBy(p=>p.rank).Select(p=>p.Key).ToArray();
            plotIndex=-1;
        }

        sealed partial class WallCut
        {
            float[] supportLimits;
            void CheckAttachments(Vector3[] p){
                var mounts=frame.Design.Mounts;
                supportLimits=new float[mounts.Length];
                Array.Fill(supportLimits,float.MaxValue);
                for(int j=0;j<mounts.Length;j++){
                    var mount=mounts[j];
                    float top=mount.Base.Y;
                    for(int i=4*mount.First;i<4*mount.End;i++)top=Max(top,p[i].Y);
                    for(float h=0;h<top-mount.Base.Y;h+=1.25f){
                        int carried=0;
                        for(int i=0;i<10;i++){
                            var d=Vector2.FromAngle(i*Tau/10)*mount.Radius;
                            if(Sdf(mount.Base+new Vector3(d.X,h,d.Y),1)>0)carried++;
                        }
                        if(carried>=4)continue;
                        supportLimits[j]=mount.Base.Y+h-.1f;break;
                    }
                }
            }
            float AttachmentLimit(int face){
                var mounts=frame.Design.Mounts;
                for(int i=0;i<mounts.Length;i++)
                    if(face>=mounts[i].First&&face<mounts[i].End)return supportLimits[i];
                return float.MaxValue;
            }
            float BuildingStrength(int material,Vector3 a,Vector3 b,Vector3 c){
                if(Max(a.Y,Max(b.Y,c.Y))<2.11f)return 5;
                if(material==1)return -2.7f;
                if(material is 6 or 9 or 20)return -.9f;
                if(material==4)return .5f;
                return frame.Design.Wall switch{"concrete"=>1.25f,"timber"=>-.7f,"brick"=>-1.4f,_=>-.45f};
            }

            // Dimensions, joist locations, room spacing and roof planes all
            // follow the same plan used to draw the facade. No site IDs here.
            void BuildInterior(BuildingPlan plan){
                float w=frame.X-plan.Thickness,d=frame.Z-plan.Thickness;
                bool wood=plan.Frame=="oak",metal=plan.Frame=="steel";
                var post=wood?oak:metal?steel:beam;
                var floor=wood?Tone("755337",Timber):slab;
                float pitch=2*w/frame.Bays;
                float resist=wood?2:metal?6:5;
                float y=2;
                Block(new(0,1.84f,0),new(2*w,.5f,2*d),dark,6);
                foreach(float height in plan.Heights){
                    float high=y+height;
                    float middle=y+.5f*height;
                    // A warehouse needs clear spans and storage racks. The
                    // houses have cross-walls with a doorway to each room.
                    for(int i=1;i<frame.Bays;i++){
                        float x=-w+i*pitch;
                        if(!plan.Storage&&i%2==1){
                            Block(new(x,middle,-d*.55f),new(1,height,d*.9f),wall,1);
                            Block(new(x,middle,d*.63f),new(1,height,d*.74f),wall,1);
                            Block(new(x,high-2,0),new(1,4,d*.63f),beam,1.5f);
                        }
                        for(int side=-1;side<=1;side+=2){
                            float z=side*(d-1.3f);
                            Block(new(x,middle,z),new(1.44f,height,1.64f),post,resist);
                            if(plan.Storage){
                                Block(new(x,y+2.1f,z*.63f),new(pitch*.66f,4.2f,6),oak,.4f);
                                Block(new(x-1,y+5.8f,z*.63f),new(pitch*.42f,3.2f,5),beam,.5f);
                            }
                        }
                    }
                    Block(new(0,high-.73f,0),new(2*w,1.43f,2*d),floor,wood?1:3.5f);
                    for(float x=-w+3.5f;x<w;x+=wood?5.4f:8.1f)
                        Block(new(x,high-1.96f,0),new(1.14f,1.39f,2*d),post,resist);
                    y=high;
                }
                if(plan.Wall is "stone" or "brick"){
                    Courses(Vector3.Back,frame.Z,frame.X);Courses(Vector3.Forward,frame.Z,frame.X);
                    Courses(Vector3.Left,frame.X,frame.Z);Courses(Vector3.Right,frame.X,frame.Z);
                }else{
                    for(int side=-1;side<=1;side+=2){
                        float h=y-2.1f;
                        var mat=plan.Wall=="timber"?oak:slab;
                        Block(new(0,2+h/2,side*d),new(2*w,h,.78f),mat,2.1f);
                        Block(new(side*w,2+h/2,0),new(.78f,h,2*d),mat,2.1f);
                    }
                }
                if(plan.Rise<=0)return;
                float ridge=y+plan.Rise-1.15f;
                if(plan.Roof=="gable"){
                    Block(new(0,ridge,0),new(1.25f,1.3f,2*d),post,resist);
                    int count=(int)Ceiling(d*2/6);
                    for(int j=0;j<=count;j++){
                        float z=d*(2f*j/count-1);
                        for(int side=-1;side<=1;side+=2)
                            Rafter(new(side*w,y,z),new(0,ridge,z),.63f,post);
                        if(j%2==0)Block(new(0,y+.5f,z),new(2*w,1,1.25f),post,resist);
                    }
                }else{
                    float end=frame.X*.48f;
                    Block(new(0,ridge,0),new(end*2,1.24f,1.34f),post,resist);
                    for(int side=-1;side<=1;side+=2){
                        for(float x=-w;x<=w;x+=5.5f)
                            Rafter(new(x,y,side*d),new(Math.Clamp(x,-end,end),ridge,0),.63f,post);
                        for(float z=-d+4;z<d;z+=5.5f)
                            Rafter(new(side*w,y,z),new(side*end,ridge,0),.63f,post);
                    }
                }
            }
        }
    }
}
