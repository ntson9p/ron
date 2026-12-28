"""Flight deck models. +X nose, +Y starboard, +Z up. Fighter dimensions in metres."""
import sys,gzip
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from quay import *
haze=paint('88939c',2)
salt=paint('d2d5ce',2)
graphite=paint('343c42',2)
deck=paint('505960',3)
stripe=paint('f6c14d',3)
signal=paint('d34e32',3)
lens=paint('143b49',1)
gold=paint('c08439',1)
jewel=paint('65f2ff',11)
port=paint('ff3b20',11)
gear=paint('292c2d',3)
def skin(seq,y,c,n=16,sharp=1.0):
    # Closed variable elliptical cross sections. Shorter stations for the chine and radome.
    for i,(x,z,w,h) in enumerate(seq):
        def power(v):return (1 if v>0 else -1)*abs(v)**sharp
        b=[(x,y+w*power(cos(j*tau/n)),z+h*power(sin(j*tau/n))) for j in range(n)]
        if i:
            shell(c[i-1] if isinstance(c,list) else c,a,b)
        if i in (0,len(seq)-1):
            for k in range(n):
                t=(b[k-1],b[k]) if i else (b[k],b[k-1])
                face(c[-1 if i else 0] if isinstance(c,list) else c,(x,y,z),*t)
        a=b
def foil(points,s,c,thick=.13):
    # Double surface with a shallow crown.
    vs=[(a,b*s,h) for a,b,h in points]
    if sum(p[0]*v[1]-p[1]*v[0] for p,v in zip(vs[-1:]+vs,vs))<0:vs.reverse()
    bottom=[plus(p,(0,0,-thick)) for p in vs]
    shell(c,bottom,vs)
    for ring in (vs,bottom[::-1]):
        mid=tuple(sum(p[k] for p in ring)/len(ring) for k in range(3))
        for j,p in enumerate(ring):
            face(c,plus(mid,(0,0,thick*.41 if ring is vs else 0)),ring[j-1],p)
def fighter(su):
    silver=paint('a5b4bc' if not su else '809fb1',2)
    edge=paint('c5c9c5' if not su else 'c4c1b8',2)
    patch=paint('6a777f' if not su else '4c708a',2)
    tip=7.35 if su else 6.8
    group('Su-30SME' if su else 'F-22A',22 if su else 21)
    if su:
        seq=[(-10.95,.12,.05,.05),(-9.8,.14,.32,.29),(-7,.12,.53,.46),(-5,.14,1.4,.6),
             (-3,.13,2.24,.68),(0,.2,2.03,.72),(2,.18,1.66,.82),(4.1,.21,1.15,.91),(6,.18,.93,.87),
             (7.9,.08,.73,.68),(9.4,-.01,.47,.42),(10.95,-.22,.018,.018)]
        canopy=[(2.3,1.01,.21,.14),(3.7,1.21,.68,.55),(4.8,1.18,.69,.71),(6,1.1,.61,.67),
                (7.12,.98,.6,.58),(8.31,.7,.09,.06)]
    else:
        seq=[(-8.2,.03,1.55,.39),(-7,.09,2.19,.62),(-4,.04,2.44,.88),(-1,.02,2.64,.97),
             (2,.07,2.41,1.05),(3.55,.06,1.95,1.02),(4.49,.1,1.38,.81),(6,.07,1.07,.69),
             (7.2,.08,.83,.57),(8.56,.12,.42,.28),(9.45,.15,.014,.012)]
        canopy=[(2,1.06,.18,.07),(3.2,1.11,.57,.42),(4.33,1.09,.66,.65),(5.2,.97,.6,.65),
                (6.33,.78,.49,.42),(7,.62,.08,.06)]
    skin(seq,0,[edge if i>=len(seq)-3 else silver for i in range(len(seq)-1)],20,1 if su else .76)
    skin(canopy,0,lens if su else gold,20)
    for j in ([1,3,4] if su else [1,4]):
        x,z,w,h=canopy[j]
        skin([(x-.046,z,w+.018,h+.021),(x+.046,z,w+.018,h+.021)],0,graphite)
    for s in (-1,1):
        if su:
            foil([(3.6,1,.36),(1.87,2.09,.29),(-3.47,7.28,.14),(-5,7.28,.14),(-5.78,2.02,.21),(-4,1,.21)],s,silver,.24)
            foil([(1.59,2.12,.39),(-3.49,7.31,.19),(-3.8,7.31,.19),(-1.61,3.54,.46)],s,patch)
            foil([(-3.5,1.85,.38),(-2.74,3.69,.35),(-4.32,5.78,.29),(-5.05,3.24,.32)],s,patch)
            foil([(4.64,1,.38),(2.41,3.2,.41),(1.28,3.12,.33),(1.47,1.22,.31)],s,patch)
            foil([(-4.64,1.67,.02),(-8,4.87,-.22),(-9.13,4.75,-.23),(-9.2,1.01,.02)],s,silver,.16)
            y=s*1.32
            skin([(-9.1,-.14,.54,.58),(-8,-.14,.71,.7),(-6,-.13,.88,.85),(-4,-.21,.89,.9),
                  (-1,-.38,.83,.96),(1.53,-.42,.8,.82)],y,[metal,graphite,patch,silver,silver],16,.83)
            skin([(1.54,-.42,.79,.79),(1.62,-.42,.73,.7)],y,ink,12,.5)
            pipe((-9.17,y,-.14),(-9.15,y,-.14),.49,black,18)
            for j in range(16):
                a=tau*j/16
                bar((-8,y+.707*cos(a),-.14+.702*sin(a)),(-9.07,y+.55*cos(a),-.14+.589*sin(a)),.031,metal)
            pipe((-5,7.28*s,.16),(-3.24,7.28*s,.16),.07,edge,8)
            for k in (3.45,5.11):
                slab(-3.81,s*k,-.49,1.47,.12,.58,metal)
                pipe((-5.58,s*k,-.55),(-2.41,s*k,-.55),.12,salt,8)
                pipe((-2.41,s*k,-.55),(-1.94,s*k,-.55),.12,salt,8,.008)
                for r in (-1,1):
                    foil([(-5.5,k,-.55),(-5.56,k+.28*r,-.55),(-5.07,k,-.55)],s,salt,.04)
            fin=[(-4.03,1.74,.22),(-6.69,1.92,3.81),(-8.14,1.94,3.79),(-8.02,1.72,.21)]
        else:
            foil([(3.91,1.29,.22),(-1.85,6.8,.16),(-3.37,6.8,.13),(-5.74,3.26,.11),(-6,1.46,.11)],s,silver,.22)
            foil([(3.7,1.49,.25),(-1.86,6.8,.19),(-2.19,6.8,.19),(2.94,1.47,.26)],s,edge)
            foil([(-2,2.36,.35),(-1.18,4.82,.32),(-2.44,6.48,.22),(-4.78,3.35,.25)],s,patch)
            foil([(-4.15,2.34,.02),(-7.04,4.69,-.06),(-7.61,4.69,-.06),(-9.45,2.31,-.01),(-8.1,1.12,.03)],s,silver)
            foil([(-4.91,2.53,.25),(-3.07,6.75,.17),(-3.37,6.78,.17),(-5.7,3.28,.15)],s,edge)
            y=1.06*s
            skin([(-8.42,-.13,.8,.32),(-7.39,-.11,.93,.57),(-5.48,0,1.09,.94),(-1,.02,1.38,.86),
                  (2.78,-.13,1.02,.74)],y,[graphite,metal,patch,silver],10,.59)
            slab(-8.47,y,-.4,.12,1.52,.53,black)
            for j in range(6):slab(-7.9,y+.26*j-.65,.175,1.18,.19,.12,metal)
            v=[(4.22,1.08,.37),(3.29,2.51,.34),(2.21,2.18,-.76),(3.45,1.13,-.82)]
            face(ink,*[(x,b*s,z) for x,b,z in (v if s==1 else v[::-1])])
            foil([(5.21,.63,.29),(3.37,2.61,.41),(-1,2.52,.46),(1,.58,.72)],s,patch)
            fin=[(-3.05,1.73,.51),(-5.79,3.19,3.12),(-7.66,3.21,3.12),(-6.4,1.75,.15)]
        a=[(x,y*s,z) for x,y,z in fin]
        b=[plus(p,(0,.122*s,0)) for p in a]
        shell(edge,a,b)
        face(patch,*a);face(silver,*b[::-1])
        for j in range(3):
            u=mul(minus(b[0],b[1]),.047*j)
            bar(plus(b[1],u),plus(b[2],u),.068,signal if su else graphite)
        for j in (0,1):
            bar(plus(b[1],mul(minus(b[0],b[1]),.24+j*.08)),plus(b[2],mul(minus(b[3],b[2]),.24+j*.08)),.047,salt)
        x=-3.64 if su else -2
        pipe((x,s*(tip-.14),.22),(x,s*tip,.22),.083,port if s<0 else jewel,7)
        for k in range(5):slab(-4.6+.24*k,s*1.03,.88,.12,.53,.071,graphite)
    group('Flanker gear' if su else 'Raptor gear',24 if su else 23)
    for x,y in [(5.04,0),(-1.35,1.44),(-1.35,-1.44)]:
        pipe((x,y,-.45),(x-.2,y,-2.09),.105,haze)
        bar((x-1,y,-.49),(x-.17,y,-1.81),.079,salt)
        for r in (-1,1):
            pipe((x-.2,y,-2.08),(x-.2,y+.19*r,-2.08),.42,gear,12)
            pipe((x-.2,y+.18*r,-2.08),(x-.2,y+.206*r,-2.08),.23,salt,10)
    bar((-6,0,-.44),(-8.29,0,-2.36),.072,metal)
    bar((-8.29,0,-2.36),(-8,0,-2.38),.09,metal)
def carrier():
    group('CV 72 Meridian',20)
    levels=[(-1,[(-202,26),(95,26),(162,18),(194,3)]),(5,[(-210,31),(105,30),(168,21),(206,3)]),
            (23,[(-213,36),(115,38),(173,23),(221,3)]),(34,[(-218,40),(120,40),(199,28),(230,5)])]
    for i,(z,vertices) in enumerate(levels):
        edge=[(x,y,z) for x,y in vertices]+[(x,-y,z) for x,y in vertices[::-1]]
        if i:shell([soot,metal,haze][i-1],low,edge)
        low=edge
    points=[(-232,-45),(-35,-72),(69,-73),(110,-48),(239,-44),(239,34),(107,38),(71,58),(-169,58),(-201,37),(-232,37)]
    deckloop=[(x,y,38) for x,y in points]
    shell(haze,[(x,y,33) for x,y in points],deckloop)
    for j,p in enumerate(deckloop):
        face(deck,(0,0,38),deckloop[j-1],p)
        line(points[j-1],points[j],1.45,.17,38,salt)
    for s in (-1,1):
        for i in range(30):
            x=i*10-192
            slab(x,s*35,16,8,3,15,fade(haze,.71+.16*(i%4)/3))
            slab(x,s*36.51,17,7,.91,2,graphite)
            for k in (0,1):slab(x+k*3-1.5,37*s,25,1.64,.62,1.11,ink)
        for i in range(12):
            x=i*23-173
            slab(x+3,41*s,26,15,11,1.9,metal)
            for k in range(3):
                pipe((x+2+4*k,42*s,28),(x+2+4*k,48*s,28),1.7,salt,7)
    for x in (-153,-66,56):
        slab(x,35,14,47,5,17,soot)
        for j in range(3):
            slab(x,38,15+j*5,38,.8,1.22,iron)
        for k in (-1,1):
            slab(x+k*23,45,14,2,20,19,haze)
            bar((x+k*23,37,11),(x+k*23,55,28),.98,metal)
        slab(x,48,37.9,47,20,.21,metal)
        curb(x,48,38.15,47,20,.58,.28,lime)
    for x,length in [(-109,37),(-6,57),(92,24)]:
        slab(x,56,25,length,5,4,metal)
        rail(x,58,29,length,3)
        for i in range(int(length/6)):
            slab(x-length/2+4+i*6,58.61,26,3,.71,1.66,ink)
    for i in range(12):
        slab(98+i*5,36.4-i*.53,21,2,.75,1.35,graphite)
    slab(-224,0,20,20,63,2,haze)
    for y in range(-27,29,9):slab(-212,y,12,4,7,9,graphite)
    # Starboard command island, armored gallery, air search arrays.
    for z,x,w,d,h in [(38,-16,78,19,13),(51,-18,64,17,14),(65,-17,54,19,8),(73,-12,43,16,9),(82,-15,30,16,7)]:
        with at(x,41,z):
            slab(0,0,0,w,d,h,haze,.51,3.3)
            slab(0,0,h-1,w+4,d+4,1.56,salt,.22,2)
            if z>=65:
                slab(0,0,h-5,w+2,d+2,3.62,lens,.22,2)
                for s in (-1,1):
                    for i in range(-int(w/8),int(w/8)+1):
                        slab(i*3.7,(d*.5+1)*s,h-5,.46,1,4,salt)
                    for i in (-1,0,1):slab(s*(w*.5+1),i*4,h-5,1,.59,4,salt)
            else:
                rail(0,d/2+1,h,w,2.15)
                for j in range(12):slab(w*(j-5.5)/13,d/2,h-6,2.38,1,2.1,ink)
    for x in (-43,11):
        mast(x,41,65,42 if x<0 else 34,4)
        dish(x,41,95 if x<0 else 87,6,.91)
    for x in (-23,-9):
        drum(x,41,89,2,23,haze,8)
        for i in range(4):
            slab(x,41,94+5*i,11-i,10-i,1.16,metal)
            for k in (-1,1):drum(x+4*k,44,94+5*i,.37,6,metal,6)
    for x,y,z in [(-24,41,113),(-52,41,53),(61,52,40),(-175,49,38),(-206,-42,38)]:
        drum(x,y,z,5,6,haze,10)
        skin([(x-4.96,z+9,.31,.31),(x-3.7,z+9,3.6,3.6),(x,z+9,5,5),(x+3.7,z+9,3.6,3.6),(x+4.96,z+9,.31,.31)],y,salt,12)
    for x in (-186,-147,-92,57,96):
        for y in (23,):
            for j in range(6):slab(x+3*j,y,38.2,1.6,7,.22,metal)
    for i in range(6):
        for j in range(28):
            slab(-215+j*15,(-40+i*14),38.04,.66,.88,.09,graphite)
    # Angled arrestor lane, steel cables, dashed edge stripes and two catapult tracks.
    with at(-139,2,38.21,-.137):
        for side in (-1,1):
            slab(75,21*side,0,327,1.47,.16,salt)
            for i in range(40):slab(-87+8.16*i,24*side,0,4.25,1.33,.19,stripe)
        for i in range(25):slab(-84+13*i,0,0,7,1.3,.26,salt)
        for i in range(4):
            line((-26+13*i,-19),(-26+13*i,19),.9,.38,.18,ink)
        for side in (-1,1):slab(-56,side*11,.08,23,4,.25,salt)
    for y in (-28,-5):
        slab(125,y,38.24,227,2.9,.22,iron)
        slab(125,y,38.49,227,.76,.17,soot)
        for s in (-1,1):
            slab(127,y+3*s,38.27,221,.81,.17,salt)
        for j in range(11):slab(123+j*10,y+6.8,38.27,6,.87,.19,stripe)
    slab(124,16,38.3,193,1,.17,stripe)
    for i in range(14):slab(28+14*i,12,38.25,6,.95,.23,salt)
    for i in range(20):
        x=-215+i*22
        for y in (-39,31):slab(x,y,38.2,1.1,1.11,.39,jewel)
    for x,y in [(184,25),(-180,-29)]:
        line((x-14,y-6),(x-3,y-6),2.55,.2,38.22,salt)
        line((x-3,y-6),(x-10,y+6),2.55,.2,38.22,salt)
        for j in (-6,0,6):slab(x+7,y+j,38.22,11,2.5,.2,salt)
        for j in (-1,1):slab(x+7-j*4,y+j*3,38.22,2.54,6,.2,salt)
    for x,y in [(-61,30),(-44,22),(42,27),(88,24),(-123,-34)]:
        slab(x,y,38.1,12,5.5,3.5,sand,.42)
        slab(x-3,y,41.61,4,5.3,3,lens)
        slab(x-3,y,44.7,4.31,5.8,.35,salt)
        for i in (-1,1):
            for j in (-1,1):pipe((x+4*i,y+2*j,39.6),(x+4*i,y+3.3*j,39.6),1.53,gear,7)
    for i in range(16):
        x,y=[(-143,31),(-96,29),(-4,20),(68,23),(104,20)][i%5]
        x+=rng.uniform(-8,7);y+=rng.uniform(-3,6)
        drum(x,y,38.1,.83,2.2,iron,5)
        drum(x,y,40.3,.91,1.65,[signal,stripe,salt][i%3],6)
        drum(x,y,42,.72,.93,salt,7)
def battery():
    group('Sentinel SAM',25)
    olive=paint('606444',3)
    drum(0,0,0,30,1.6,metal,12)
    rim(0,0,1.63,28,1.4,salt,20)
    slab(0,0,1.62,36,23,5,olive,1)
    drum(0,0,6,10,6,iron,12)
    for y in (-9,-3,3,9):
        for k in [0,6]:
            a=(-14+k*.72,y,6+k*.7);b=(7+k*.72,y,26+k*.7)
            pipe(a,b,2.91,olive,9)
            v=unit(minus(b,a))
            for t in [1,8,23,28]:
                pipe(plus(a,mul(v,t)),plus(a,mul(v,t+.88)),3.14,metal,9)
            pipe(b,plus(b,v),2.89,ink,10,2.54)
    drum(-14,12,4,1.32,24,haze,8)
    dish(-14,12,25,7,.42)
    for i in (-1,1):
        for j in (-1,1):slab(i*16,j*11,1,3,4,6,metal)
def save():
    path=ROOT/'assets'/'tide'/'air.dat'
    with gzip.GzipFile(str(path),'wb',mtime=0) as f:
        f.write(struct.pack('<i',len(groups)))
        for label,i,polys in groups:
            f.write(struct.pack('<40sii',label.encode(),i,len(polys)))
            print(label,len(polys))
            for c,vs in polys:
                a,b,d=vs[:3];n=unit(cross(minus(b,a),minus(d,a)))
                f.write(bytes(c))
                def xyz(v):return (v[0],v[2],v[1])
                f.write(struct.pack('<19f',*xyz(n),*(x for p in (*vs,vs[-1])[:4] for x in xyz(p)),0,0,0,0))
    if bpy:
        for label,i,polys in groups:
            x,y,z,s={20:(676,702,0,1.97),21:(355,1040,14,17),22:(944,1060,14,17),
                     23:(355,1040,14,17),24:(944,1060,14,17),25:(660,351,0,2)}[i]
            for j,(c,vs) in enumerate(polys):polys[j]=(c,tuple(plus(mul(p,s),(x,y,z)) for p in vs))
        write_blend(ROOT/'build'/'Meridian-Deck.blend',True)
if __name__=='__main__':
    groups.clear();fighter(False);fighter(True);carrier();battery();save()
