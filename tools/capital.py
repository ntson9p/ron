"""Find street blocks on Bellhaven's unbuilt land for the large-city scenario."""
from dataclasses import replace
from math import sin, cos
from random import Random
def extend(catalog, limit=192):
    blocks=catalog.districts['Bellhaven']
    rows=blocks['inland']
    # Isometric district coordinates, reserved half-extents for civic
    # buildings, fields, ramparts and props outside the housing catalog.
    occupied=[(0,0,277,237),(60,-325,411,41),(-370,-182,61,52),
              (-240,253,60,61),(336,271,31,35),(368,231,20,19),
              (-312,49,19,20),(398,58,20,20),(-384,-82,30,11)]
    for group in blocks.values():
        for key,x,z,a in group:
            for p,u,v,r in catalog.sections(key):
                w,d=(p.width,p.depth) if not r%180 else (p.depth,p.width)
                occupied.append((x+u,z+v,w/2+2,d/2+2))
    rng=Random(5546)
    spots=[]
    for i in range(-22,27):
        for j in range(-25,13):
            x=45*i+9
            z=45*j
            u=504+cos(.71)*x+sin(.71)*z
            v=380+sin(.59)*(-sin(.71)*x+cos(.71)*z)
            if not(34<u<1310 and 59<v<720):continue
            coast=270+sin(x*.013+.26)*21+sin(x*.033)*9+max(0,abs(x)-280)*.26
            if z>coast-47:continue
            if any(abs(x-cx)<w+25 and abs(z-cz)<h+25 for cx,cz,w,h in occupied):continue
            spots.append((x,z))
    if len(spots)+sum(map(len,blocks.values()))<limit:
        raise ValueError('Insufficient clear plots in the capital')
    # Vary the smaller townhouses while keeping their roof overhangs
    # inside the street blocks. All use the standard construction rules.
    for key,name,w,d in [('town','Lane house',35,36),('guild','Print shop',38,37),
                          ('inn','Tavern',39,36),('salt','Cooperage',37,35)]:
        catalog.patterns['small_'+key]=replace(catalog.patterns[key],name=name,width=w,depth=d)
    rng.shuffle(spots)
    for x,z in spots:
        if sum(map(len,blocks.values()))>=limit:break
        key=rng.choice(['guild','inn','town','town','inn','salt'])
        rows.append(['small_'+key,x,z,rng.choice([0,0,90,-90,180])])
