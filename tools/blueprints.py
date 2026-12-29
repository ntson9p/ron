"""Shared authoring data for the sunlit mesh and the destructible frame.
Lengths use city coordinates. Placements are [pattern, east, south, degrees].
"""
from dataclasses import dataclass, asdict, replace
from math import isfinite
import json
from pathlib import Path

PORTS = ("Saffron", "Bellhaven", "Azure")

@dataclass(frozen=True)
class Plan:
    name: str
    width: float
    depth: float
    levels: list
    bays: int
    wall: str
    facing: str
    roof: str
    frame: str
    accent: str
    use: str = "home"
    rise: float = 0
    cover: str = "none"
    thickness: float = 2.4
    course: float = 0
    unit: float = 0

    def __post_init__(self):
        def number(value, low, high):
            return type(value) in (int, float) and isfinite(value) and low <= value <= high
        def require(ok, note):
            if not ok:
                raise ValueError(f"{self.name} — {note}")
        require(self.name and len(self.name.encode("ascii")) <= 24, "use a short ASCII name")
        require(number(self.width,32,140) and number(self.depth,30,120), "footprint out of range")
        require(isinstance(self.levels,list) and 1 <= len(self.levels) <= 6 and
                all(number(y,14,38) for y in self.levels), "invalid floor heights")
        require(type(self.bays) is int and 3 <= self.bays <= 11 and self.bays%2==1 and
                self.width/self.bays>=10, "use odd front bay count with at least 10 units per bay")
        require(self.wall in ("brick","stone","concrete","timber"), "unknown wall core")
        require(self.facing in ("sand","cream","ochre","rose","brick","cement","white","plank"), "unknown finish")
        require(self.use in ("home","storage") and self.frame in ("concrete","steel","oak"), "unknown use or frame")
        require(self.roof in ("terrace","flat","gable","hip"), "unknown roof")
        if self.roof in ("hip","gable"):
            require(number(self.rise,6,30) and self.cover in ("slate","clay","zinc"), "invalid pitched roof")
        else:
            require(self.rise==0 and self.cover=="none", "flat roofs cannot have pitched coverings")
        require(number(self.thickness,1.6,4.2), "invalid wall thickness")
        require(number(self.course,0,4) and number(self.unit,0,9) and
                (not self.unit or self.unit>=2) and (not self.course or self.course>=1), "invalid bond")
        require(len(bytes.fromhex(self.accent))==3, "invalid accent")

    @property
    def eaves(self):
        return 2 + sum(self.levels)

    def describe(self, key, pose, site, faces, attachments):
        x,z,y,angle = pose
        # Store the actual composed transform used by quay.at, including rotation.
        return dict(asdict(self), key=key, site=site, faces=faces, origin=[x,y,z],
                    angle=angle, attachments=attachments)

class Catalog:
    def __init__(self, path=Path(__file__).with_suffix(".json")):
        def unique(pairs):
            obj={}
            for key,value in pairs:
                if key in obj: raise ValueError("duplicate key "+key)
                obj[key]=value
            return obj
        data=json.loads(path.read_text(encoding="utf8"),object_pairs_hook=unique)
        self.patterns={k:Plan(**v) for k,v in data["patterns"].items()}
        self.assemblies={}
        for key,item in data.get("assemblies",{}).items():
            if key in self.patterns or not 2<=len(item["parts"])<=8:
                raise ValueError("invalid assembly "+key)
            sections=[]
            for part in item["parts"]:
                opts=dict(part)
                base=self.patterns[opts.pop("base")]
                x,z,a=opts.pop("at")
                if a not in (0,90,180,270) or not all(isfinite(t) and abs(t)<=170 for t in (x,z)):
                    raise ValueError("invalid wing pose "+key)
                plan=replace(base,name=item["name"],**opts)
                sections.append((plan,x,z,a))
            self._validate(key,sections)
            self.assemblies[key]=sections
        self.districts=data["districts"]
        if set(self.districts)!=set(PORTS): raise ValueError("missing or unknown port")
        for port,places in self.districts.items():
            if set(places)!={"inland","wharf"}: raise ValueError(port+" has unknown blocks")
            used=set()
            for rows in places.values():
                for key,x,z,a in rows:
                    if key not in self.patterns and key not in self.assemblies: raise ValueError("unknown pattern "+key)
                    if not all(isfinite(t) for t in (x,z,a)) or (x,z) in used:
                        raise ValueError(f"invalid or duplicate plot in {port} at {x}, {z}")
                    used.add((x,z))

    @staticmethod
    def _validate(key,sections):
        # Quarter turns keep the local footprints axis aligned. Require
        # connected edges, allowing a narrow seam between the two finishes.
        graph=[set() for _ in sections]
        rects=[]
        for i,(p,x,z,a) in enumerate(sections):
            w,d=(p.width,p.depth) if a%180==0 else (p.depth,p.width)
            for j,(u,v,l,b) in enumerate(rects):
                dx=abs(u-x)-(l+w)/2
                dz=abs(v-z)-(b+d)/2
                if max(dx,dz)<-.01: raise ValueError("overlapping wings "+key)
                if max(dx,dz)<=1.5 and min(dx,dz)<=-6:
                    graph[i].add(j)
                    graph[j].add(i)
            rects.append((x,z,w,d))
        seen={0}
        for _ in sections: seen.update(set.union(*(graph[i] for i in seen)))
        if len(seen)!=len(sections):raise ValueError("disconnected wings "+key)

    def sections(self,key):
        if key in self.assemblies:return self.assemblies[key]
        return [(self.patterns[key],0,0,0)]

    def plots(self, age, block):
        for key,x,z,a in self.districts[PORTS[age]][block]:
            yield key,self.sections(key)[0][0],x,z,a

if __name__=="__main__":
    catalog=Catalog()
    for port,blocks in catalog.districts.items():
        print(port, sum(map(len,blocks.values())), "buildings")
