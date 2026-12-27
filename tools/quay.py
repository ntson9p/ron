"""North Quay model authoring. Run in Blender or with standard Python.
Local X points right, Y away from the rear wall, Z up. A ground unit is one
pixel across in the reference frame. A facility consists of named solid parts.
"""
from pathlib import Path
from math import sin,cos,atan2,pi,tau,sqrt,hypot
from contextlib import contextmanager
from random import Random
import sys,struct
try:
    import bpy
except ImportError:
    bpy=None

ROOT=Path(__file__).resolve().parents[1]
work=ROOT/'build'/'dock-cache'
work.mkdir(exist_ok=True,parents=True)
out=ROOT/'build'/'quay-models'
out.mkdir(exist_ok=True,parents=True)
S=sin(.59)
rng=Random(29841)
def jitter(n):return rng.uniform(-n,n)

# Pigments are given under diffuse light. The last byte is the material.
def paint(s,k=0):
    return (*bytes.fromhex(s),k)
def fade(c,f):
    return (*(min(255,int(max(0,q*f))) for q in c[:3]),c[3])
lime=paint('d2c5ad')
stucco=paint('c4baa3')
wall=paint('b7ab96')
base=paint('797362')
old=paint('a59c86')
lip=paint('dfd4bb')
seal=paint('58574d',3)
soot=paint('282a29',3)
ink=paint('14191a',3)
zinc=paint('89908a',2)
metal=paint('5d625e',2)
pale=paint('bdbeb1',2)
black=paint('303736',2)
brass=paint('b48645',2)
iron=paint('4d4940',2)
white=paint('e3e0d4',2)
rust=paint('955233',2)
red=paint('aa492d',2)
sand=paint('dcaa4f',2)
oak=paint('a08454',4)
glass=paint('3a525d',1)
ocean=paint('254452',1)
dusk=paint('273638',1)
brick=paint('a67151',5)
roof=paint('a55235',6)
blue=paint('405f6a',2)
drab=paint('655e40',7)
tar=paint('636054',3)
bark=paint('58462e',4)
moss=paint('526226',8)
groups=[]
pose=(0,0,0,0)
def group(label,site=-1):
    groups.append((label,site,[]))
def pt(p):
    x,y,h,a=pose
    u,v,w=p
    return (x+u*cos(a)-v*sin(a),y+u*sin(a)+v*cos(a),h+w)
@contextmanager
def at(x=0,y=0,h=0,a=0):
    global pose
    prev=pose
    pose=(*pt((x,y,h)),pose[3]+a)
    try:yield
    finally:pose=prev
def lot(x,y,a=-.64):
    return at(x,y/S,0,a)
def face(col,*v):
    groups[-1][2].append((col,tuple(pt(q) for q in v)))
def plus(a,b):return tuple(x+y for x,y in zip(a,b))
def minus(a,b):return tuple(x-y for x,y in zip(a,b))
def mul(a,t):return tuple(x*t for x in a)
def cross(a,b):
    x,y,z=a;u,v,w=b
    return (y*w-z*v,z*u-x*w,x*v-y*u)
def unit(a):return mul(a,1/max(.000001,sqrt(sum(x*x for x in a))))
def shell(c,a,b):
    for i in range(len(a)):face(c,a[i-1],a[i],b[i],b[i-1])
def slab(x,y,z,w,d,h,c,bevel=0,cut=0):
    # Width, depth, height. Base is at z. Optional chamfer at top and corners.
    def ring(at,b):
        u=w/2-b;v=d/2-b
        k=min(cut,u*.5,v*.5)
        arr=[(-u,-v),(u,-v),(u,v),(-u,v)] if k<=0 else [(-u+k,-v),(u-k,-v),(u,-v+k),(u,v-k),(u-k,v),(-u+k,v),(-u,v-k),(-u,-v+k)]
        return [(x+i,y+j,at) for i,j in arr]
    b=min(bevel,h*.78,w*.23,d*.23)
    a=ring(z,0);e=ring(z+h-b,0)
    shell(c,a,e)
    if b:
        f=ring(z+h,b);shell(fade(c,1.09),e,f);e=f
    if cut<=0:
        face(c,*e)
        if z>.05:face(c,*a[::-1])
    else:
        for i in range(len(e)):
            face(c,(x,y,z+h),e[i-1],e[i])
            if z>.05:face(c,(x,y,z),a[i],a[i-1])
def pipe(a,b,r,c,n=6,t=None,cap=True):
    t=r if t is None else t
    ax=unit(minus(b,a))
    side=unit(cross(ax,(0,1,0) if abs(ax[2])>.9 else (0,0,1)))
    up=cross(ax,side)
    def loop(p,rad):
        return [plus(p,plus(mul(side,rad*cos(tau*i/n)),mul(up,rad*sin(tau*i/n)))) for i in range(n)]
    lo=loop(a,r);hi=loop(b,t)
    shell(c,lo,hi)
    if cap:
        for i in range(n):
            face(c,b,hi[i-1],hi[i])
            if a[2]>.05:face(c,a,lo[i],lo[i-1])
def drum(x,y,z,r,h,c,n=24,t=None):
    pipe((x,y,z),(x,y,z+h),r,c,n,t)
def beam(a,b,w,c):pipe(a,b,w*.65,c,4,cap=False)
def bar(a,b,r,c=iron):pipe(a,b,r,c,5,cap=False)
def line(a,b,w,h,z,c,bvl=0):
    with at((a[0]+b[0])/2,(a[1]+b[1])/2,z,atan2(b[1]-a[1],b[0]-a[0])):
        slab(0,0,0,hypot(b[0]-a[0],b[1]-a[1]),w,h,c,bvl)
def rim(x,y,z,r,w,c,n=32):
    for i in range(n):
        a=i*tau/n;b=(i+1)*tau/n
        face(c,(x+r*cos(a),y+r*sin(a),z),(x+r*cos(b),y+r*sin(b),z),
            (x+(r-w)*cos(b),y+(r-w)*sin(b),z),(x+(r-w)*cos(a),y+(r-w)*sin(a),z))
def rail(x,y,z,w,h=4.5,n=0):
    n=n or max(2,int(w/6))
    for i in range(n+1):slab(x-w/2+i*w/n,y,z,.35,.35,h,iron)
    for j in (.53,1):slab(x,y,z+h*j,w+.32,.37,.28,metal)
def curb(x,y,z,w,d,t,h,c=lime):
    for s in (-1,1):
        slab(x,y+s*(d-t)*.5,z,w,t,h,c,.13)
        slab(x+s*(w-t)*.5,y,z,t,d-t*2,h,c,.13)
def window(x,z,w,h,n=2,band=False):
    # All windows are built in the local Y+ wall.
    slab(x,.08,z,w+.68,.53,h+.48,soot)
    slab(x,.46,z+.24,w,.34,h-.48,fade(rng.choice((glass,ocean,dusk)),1+jitter(.175)))
    slab(x,.51,z+h-.33,w+.76,1.18,.62,lip if not band else metal)
    slab(x,.65,z-.39,w+1.19,1.56,.73,old if not band else zinc)
    for i in range(1,n):
        slab(x-w/2+w*i/n,.85,z+.12,.47,.46,h-.31,black)
    if w>10:
        slab(x,.79,z+h*.74,w,.4,.28,seal)
def hvac(x,y,z,w=11,d=7):
    with at(x,y,z):
        slab(0,0,0,w+.76,d+.6,.8,seal)
        slab(0,0,.78,w,d,3.69,zinc)
        slab(0,0,4.4,w+.21,d+.13,.46,pale,.15)
        slab(.75,d*.5,1.4,w*.69,.29,2.3,black)
        for j in range(3):slab(.75,d*.5+.23,1.63+j*.68,w*.7,.27,.16,metal)
        for i in (-1,1):
            x=i*w*.234
            drum(x,0,4.86,w*.177,.23,black,12)
            drum(x,0,5.09,.57,.34,metal,8)
            rim(x,0,5.16,w*.146,.16,iron,12)
def pedestal(w,d,col=base):
    slab(0,0,-.34,w+3.8,d+3.8,1.22,col,.32,.7)
    slab(0,0,.88,w+1.64,d+1.64,1.02,old,.22)
def roofdeck(w,d,z):
    slab(0,0,z,w+.73,d+.73,.78,seal)
    slab(0,0,z+.77,w+1.91,d+1.91,1.41,lip,.24)
    slab(0,0,z+2.12,w-1,d-1,.22,tar)
    curb(0,0,z+2.18,w+.83,d+.83,1.2,1.76,lime)
    curb(0,0,z+3.92,w+1.35,d+1.35,1.58,.4,pale)
    for i in range(1,int(w/11)+1):
        slab(i*11-w/2,0,z+2.36,.18,d-2,.08,seal)
def ladder(x,y,z,h):
    for k in [-1,1]:
        bar((x+k*1.96,y,z),(x+k*1.96,y,z+h),.24,zinc)
        for j in (0,.42,.86):bar((x+k*1.96,y,z+j*h),(x+k*1.96,y-1.7,z+j*h),.23,iron)
    for i in range(int(h/1.68)):
        bar((x-1.93,y,z+i*1.68),(x+1.93,y,z+i*1.68),.19,metal)
def flood(x,y,z):
    slab(x,y,z,3.6,1.68,1.71,black,.17)
    slab(x,y+.96,z+.32,2.94,.36,1.14,lip)
def conduit(u,v,z,w,drop):
    bar((u,v,z),(u+w,v,z),.33,metal)
    for x in (u,u+w):
        bar((x,v,z),(x,v,z-drop),.33,metal)
        slab(x,v,z-drop,2.29,1.46,3.08,iron,.24)
def entry(x,z,w,h):
    slab(x,.5,z,w+2,1.06,h+1,seal,.21)
    slab(x,1.1,z,w,.4,h,iron)
    for k in (-1,1):
        slab(x+k*w*.24,1.44,z+1,w*.44,.42,h-.85,ocean)
        slab(x+k*.7,1.77,z+3,.23,.29,2.3,pale)
        slab(x+k*(w/2+.5),1.32,z-1,1.06,2.64,h+2,old,.2)
    slab(x,3.3,z+h,w+5,7.55,1.28,lime,.24)
    for j in range(3):slab(x,1.72+j*1.58,.04,w+3.5,1.69,1.66-j*.46,old,.14)
def boxstore(w,d,h,c=stucco,door=True):
    pedestal(w,d)
    slab(0,0,1.8,w,d,h-1.8,c)
    slab(0,0,2.2,w+1,d+1,1.36,base)
    roofdeck(w,d,h)
    for side in range(4):
        length,depth=(d,w) if side%2 else (w,d)
        with at(a=side*pi/2),at(0,depth/2):
            for k in (-1,1):slab(k*(length/2-1.03),0,1.59,2.23,1.68,h-1.59,old,.23)
            slab(0,.22,h-1.35,length,1.17,.84,seal)
            slab(0,.34,h*.43,length,1.04,.67,old)
            bar((length/2-2,.96,2),(length/2-2,.96,h),.55,zinc)
            if length>38:
                for y in (-.33,.33):
                    slab(length*y,.17,2,2.14,1.83,h-2,old,.2)
                if side!=0:
                    for j in range(2):
                        slab(length*.225,1.11,h*.21+1.27*j,6.11,1.07,.8,black)
                    slab(-length*.23,.48,1.23,8.8,1.08,min(13,h*.35),metal)
                    slab(-length*.23,1.04,1.59,7.55,.57,min(12,h*.33),fade(oak,.69))
                    slab(-length*.23,1.12,min(14,h*.39),10,3,.8,zinc)
            count=max(1,int(length/14))
            for i in range(count):
                x=length*((i+.5)/count-.5)
                if not (side==0 and abs(x)<10 and door):window(x,h*.49,length/count-4,h*.29)
            if door and side==0:entry(0,1.3,7.5,10)
    hvac(-w*.17,-d*.19,h+2.36,min(11,w*.36))
    slab(w*.22,d*.18,h+2.35,5.4,5.3,1.2,zinc,.24)
    for j in range(2):
        bar((-w*.21,-d*.22,h+2.95+j*.74),(w*.23,-d*.22,h+2.95+j*.74),.36,metal)
        bar((w*.23,-d*.22,h+2.95+j*.74),(w*.23,d*.18,h+2.95+j*.74),.36,metal)
    slab(w*.22,d*.18,h+3.54,4,3.88,.25,black)
def crate(x,y,s=6):
    with at(x,y,a=jitter(.16)):
        c=fade(oak,1+jitter(.19))
        slab(0,0,.12,s,s,s,c,.23)
        for i in (-1,1):slab(s*.31*i,0,.16,.63,s+.22,s+.21,fade(c,.68))
        beam((-s/2,s*.53,.25),(s/2,s*.53,s),.48,fade(c,.67))
def freight(x,y,a=-.64):
    with lot(x,y,a):
        for j in (0,1,2,3):crate(j%2*7.71,j//2*7.81,7.6)
        with at(0,0,7.48):crate(1.2,3.94,6.89)
        for j in range(3):
            u=-6.28-j%2*5;v=j//2*5
            drum(u,v,0,2.32,6.41,[rust,blue,metal][j],10)
            for z in (1.2,5.1):drum(u,v,z,2.5,.49,iron,10)
def lotpaint(x,y,n,ang=-.64):
    with lot(x,y,ang):
        for k in range(n+1):
            slab(k*18.32,0,.06,.76,32,.12,fade(lip,.86))
            if k<n:
                slab(k*18.32+9.16,-15.95,.06,18.3,.76,.12,fade(lip,.86))
                slab(k*18.32+9,-12.46,.13,10.3,1.83,1.6,old,.41)
def dish(x,y,z,r,a=0):
    with at(x,y,z,a):
        drum(0,0,0,r*.48,.72,seal,12)
        drum(0,0,.7,r*.227,r*.81,metal,10)
        v=(0,.71,.704);p=(0,0,r*.88)
        def q(i,t):
            u=t*r*cos(i*tau/20);b=t*r*sin(i*tau/20)
            return plus(p,plus((u,.704*b,-.71*b),mul(v,t*t*r*.366)))
        for i in range(20):
            face(lip,p,q(i-1,.53),q(i,.53))
            face(white,q(i-1,.53),q(i-1,1),q(i,1),q(i,.53))
            bar(q(i-1,1),q(i,1),.15,zinc)
        for i in [1,8,15]:bar(q(i,.92),plus(p,mul(v,r*.915)),.142,iron)
        pipe(plus(p,mul(v,r*.78)),plus(p,mul(v,r*1.12)),r*.085,black,7)
def mast(x,y,z,h,r=3,signal=False):
    with at(x,y,z):
        def q(i,j):
            t=j/7
            return (cos(tau*i/3)*r*(1-.8*t),sin(tau*i/3)*r*(1-.8*t),h*t)
        for j in range(7):
            c=red if signal and j%3!=2 else pale if signal else metal
            for i in range(3):
                bar(q(i,j),q(i,j+1),r*.086,c)
                bar(q(i,j),q(i+1,j),.216,c)
                bar(q(i,j),q(i+1,j+1),.17,c)
                if signal:bar(q(i+1,j),q(i,j+1),.165,c)
        drum(0,0,h,.273,h*.22,metal,6)
        drum(0,0,h*1.22,.53,1.12,red,6)
        if not signal:
            for i in range(3):
                a=tau*i/3
                p=(cos(a)*r,sin(a)*r,h*(.6+.119*i))
                pipe(p,plus(p,(cos(a)*1.1,sin(a)*1.1,0)),r*.716,white,10)

def ring_tower(r,z,h,n=16):
    drum(0,0,z,r+.52,1.8,seal,n)
    drum(0,0,z+1.8,r,h-1.8,glass,n)
    for i in range(n):
        a=tau*i/n
        x=cos(a)*r;y=sin(a)*r
        drum(x,y,z+1,.43,h,fade(metal,1.25),5)
    for j in (.28,.78):drum(0,0,z+j*h,r+.27,.43,iron,n)
    drum(0,0,z+h,r+1.08,1.54,lip,n)
    drum(0,0,z+h+1.54,r+.19,.36,tar,n)
def command():
    group('01 Operations wing',1)
    with lot(182,365,-.624):
        w,d=138,88
        pedestal(w,d)
        slab(0,0,1.39,w,d,60.61,wall,0,2)
        for j in range(3):
            z=j*19.8+2.6
            slab(0,0,z,w+1,d+1,1.75,old,.16)
            slab(0,0,z+1.76,w+.39,d+.39,1.02,fade(base,.88))
            for i in range(4):
                length,depth=(w,d) if i%2==0 else (d,w)
                with at(a=i*pi*.5),at(0,depth/2):
                    cols=5 if i%2==0 else 3
                    for k in range(cols):
                        u=(length-6)/cols
                        x=u*(k-cols/2+.5)
                        if j==0 and k==2 and i==0:continue
                        slab(x,.13,z+3.27,u-1.2,1.1,14.27,fade(stucco,1+jitter(.048)))
                        with at(0,.7):window(x,z+6.26,u-4,9.03,4)
                        slab(x,.93,z+4.43,u-3.84,.55,1.47,old)
        for i in range(4):
            length,depth=(w,d) if i%2==0 else (d,w)
            with at(a=i*pi*.5),at(0,depth/2):
                for k in (-1,1):
                    slab((length/2-1.9)*k,0,1.62,3.64,3.18,60.64,lime,.36)
                    slab((length/2-5.34)*k,1,2.76,.32,.9,58.7,metal)
        with at(0,44):
            entry(0,1.03,17.4,15.01)
            for k in (-1,1):
                slab(10.22*k,3.75,.07,1.94,7.26,16.74,lime)
                slab(9.1*k,7.28,.56,.95,.96,15.36,iron)
                flood(k*13,1.74,15)
                slab(k*16,1,1.91,2.72,1.53,5.67,metal,.33)
            slab(0,7.17,17.48,20.5,1.15,1.64,metal,.31)
            for j in range(3):slab(0,8.85+j*1.34,.14,21.5,1.46,1.18-j*.38,old,.14)
        with at(-69,0,a=pi*.5):
            ladder(-26,2,2,67)
            conduit(29,1.81,54,5,37)
            for x in [-15.6,13.1]:bar((x,1.14,2),(x,1.14,61),.68,metal)
        with at(0,-44,a=pi):
            entry(52,1.5,12,13)
            ladder(-63,2.28,1,67)
        roofdeck(w,d,62)
        slab(0,-2,64.38,75,52,3.45,old,.62)
        slab(0,-2,67.74,72,50,1.13,lip,.34)
        slab(0,-2,68.79,68.84,46.61,.58,stucco)
        for i in range(4):
            with at(0,-2,a=i*pi/2),at(0,23 if i%2==0 else 34):
                slab(0,0,68.68,67 if i%2==0 else 46,1.77,14.8,wall)
                with at(0,.93):window(0,71.81,63 if i%2==0 else 42,8.77,9)
        slab(0,-2,82.25,71,50,2,lip,.38)
        rail(0,22.22,84.26,69,3.25,14)
        rail(0,-26.21,84.26,69,3.25,14)
        for k in [-1,1]:
            with at(k*34.22,-2,a=pi/2):
                rail(0,0,84.26,48,3.25,10)
            hvac(k*26.43,-17,84.26,10,7)
            bar((k*23,-13,85.16),(k*23,12,85.16),.53,zinc)
            bar((k*23,12,85.16),(k*11,12,85.16),.53,zinc)
        ladder(-28,24.5,64.56,23)
        with at(-3,-2):
            drum(0,0,84,17.11,9.44,stucco,20)
            ring_tower(17.86,93,10,20)
            dish(-.8,0,105.25,12.3,.37)
            bar((-11,0,102),(-11,0,128),.33)
        mast(-58,12,64.38,57,2.5)
        dish(48,24,64.44,9.4,-1.24)
        dish(46,-6,64.4,8,.22)
        for j in range(3):
            hvac(-44,-29+j*10,64.37)
        hvac(51,-31,64.37,17,9)
        for j in range(5):
            drum(-53+j*5.84,35,64.42,1.45,2.4,zinc,8)
        for sx in (-1,1):
            for y in (-14,15):bar((sx*37,y,65),(sx*58,y,65),.51,zinc)
    group('02 Landing court')
    with lot(273,430,-.636):
        for k in (-1,1):
            slab(k*19.52,0,0,3.13,5.52,24,base)
            slab(k*19.52,0,24,4,6.1,1.26,lip)
            slab(k*14.53,0,0,8,1,18.52,metal)
            for j in range(5):slab(k*(10.59+j*1.93),.66,0,.43,.63,19,zinc)
            slab(k*22.31,2,0,1.3,1.3,8.81,red)
    freight(251,395)
    with lot(126,407):
        slab(0,0,0,19,11,10,old,.51)
        for i in range(3):slab(0,5.73,3.16+i*1.38,15,.83,.83,metal)
    pad=[(61,378),(215,306),(337,371),(337,403),(192,464),(61,407),(61,378)]
    for i in range(len(pad)-1):
        if i==3:
            barrier(pad[i],(294,421),22)
            barrier((254,438),pad[i+1],22)
        else:barrier(pad[i],pad[i+1],22)
    with lot(196,428):
        drum(0,0,0,34,1.14,wall,36)
        drum(0,0,1.14,32.64,.75,seal,36)
        rim(0,0,1.92,29,1.28,sand,48)
        for k in (-1,1):slab(k*6,0,1.92,3.09,21,.18,white)
        slab(0,0,1.94,10,3.4,.17,white)
        for i in range(8):
            a=tau*i/8
            drum(32*cos(a),32*sin(a),1.1,.84,1.04,red,6)
    with lot(290,388):
        boxstore(31,19,20,wall,False)
        crate(-20,7,6.9)
        for i in range(3):drum(19,11+i*4,.08,1.75,4.48,red,10)

def barrier(start,end,height,fort=False):
    x,y=start;u,v=end
    length=hypot(u-x,(v-y)/S)
    with lot((x+u)/2,(y+v)/2,atan2((v-y)/S,u-x)):
        w=10 if fort else 4.16
        count=max(1,round(length/(37 if fort else 24)))
        h=height
        for j in range(count):
            span=length/count
            with at(-length/2+(j+.5)*span):
                slab(0,0,0,span+.17,w,h,fade(wall,1+jitter(.055)))
                slab(0,0,h-.76,span+.29,w+1.74,1.46,lip,.21)
                slab(0,0,.09,span+.24,w+2.96,h*.19,old,.5)
                slab(-span/2,0,.01,2.65,w+2.17,h+.93,stucco,.2)
                slab(-span/2,0,h+.7,3.36,w+2.83,.7,lime)
                for k in (-1,1):
                    slab(0,k*(w/2+.15),h*.257,span,.47,h*.608,fade(stucco,1+jitter(.06)))
                    slab(0,k*(w/2+.38),h*.276,span,.248,.47,old)
                if not fort:continue
                for m in range(4):
                    a=-span*.4+m*span*.255
                    bar((a,0,h+.65),(a,-2.54,h+8),.25,iron)
                    slab(a,w*.5+.483,h*.78,.74,.232,.65,metal)
                    slab(a,w*.5+.483,h*.358,.74,.232,.65,metal)
                for n in range(3):
                    bar((-span*.5,-n*.86,h+2.6+n*2.14),(span*.5,-n*.86,h+2.6+n*2.14),.148,iron)
                # Loops of concertina wire. A thin ribbon avoids tiny cylinders.
                last=None
                for i in range(47):
                    a=i*.907
                    p=((i/46-.5)*span,cos(a)*2.7,h+4.21+sin(a)*3.1)
                    if last:face(iron,last,p,plus(p,(.21,0,.15)),plus(last,(.21,0,.15)))
                    last=p
def tower(x,y,side,gate=False):
    with lot(x,y,side):
        w=29 if gate else 27.4
        h=72 if gate else 78
        slab(0,0,0,w,w,h,wall,.62,1.4)
        slab(0,0,0,w+3,w+3,8.97,old,.85)
        slab(0,0,9,w+1.88,w+1.88,.97,lime,.22)
        for i in range(4):
            with at(a=i*pi/2),at(0,w/2):
                for k in (-1,1):slab(k*(w/2-1.25),0,2.5,1.68,1.46,h-3.1,old,.24)
                for z in (11,22,36,45,57):
                    slab(0,.128,z,w-3.46,.24,.26,base)
                slab(0,.31,h-7.5,w+1,1.91,1.35,seal,.2)
                for x in (-9,-4.5,0,4.5,9):
                    slab(x,1.23,h-9.33,1.57,2,5.78,wall)
                slab(2,.06,49,2.1,.23,6.7,ink)
                slab(2,.19,48.38,2.76,.52,.76,base)
                if i==2:entry(0,1.03,8,14)
        slab(0,0,h-5,w+2.68,w+2.68,4.99,old,.35)
        slab(0,0,h-1,w+7,w+7,1.82,lip,.42)
        slab(0,0,h+.83,w+1,w+1,12,glass)
        for i in range(4):
            with at(a=i*pi/2),at(0,(w+1)*.5):
                rail(0,2.39,h+.92,w+6,4.28)
                for k in (-2,-1,0,1,2):slab(k*w*.247,0,h+.78,1.43 if abs(k)==2 else .646,1.54,12,iron)
        slab(0,0,h+11.69,w+4,w+4,2.11,lip,.25)
        slab(0,0,h+13.83,w+2,w+2,.87,old)
        curb(0,0,h+14.67,w+4,w+4,1.15,1.22,stucco)
        if not gate:
            slab(-4,-4,h+14.7,6,5.5,1.25,metal,.22)
            bar((-7.32,-5,h+14.7),(-7.32,-5,h+26.7),.267,iron)
def gate(a,b):
    x,y=a;u,v=b
    d=hypot(x-u,(y-v)/S)
    angle=atan2((v-y)/S,u-x)
    with lot((x+u)*.5,(y+v)*.5,angle):
        slab(0,0,50.55,d-24,18,18.11,wall,.51)
        slab(0,0,68.61,d-24,20.6,2.11,lip,.43)
        slab(0,0,50.38,d-23,18.87,1.86,old)
        for k in (-1,1):
            slab(0,9*k,56.12,d-25,.92,9.84,old)
            slab(0,9.53*k,64.8,d-25,.84,1.32,lime)
            slab((d*.5-16.2)*k,0,.07,4.11,19,52,seal)
            beam(((d*.5-28)*k,8.72,51.34),((d*.5-16)*k,8.72,40.76),2.63,old)
            for j in range(5):
                slab((d*.5-16.4)*k,10,j*2.67,.01+2.97,1.26,2.66,black if j%2 else sand)
        for i in range(17):
            slab((i/16-.5)*(d-33),0,46.24,.54,.81,4.77,black)
        rail(0,-6,70.7,d-25,4.71)
        rail(0,7.26,70.7,d-25,4.71)
        for k in (-1,1):
            for i in range(16):
                slab((i-7.5)*5.92,9.67*k,57.1,.48,1.41,7.17,base)
            for i in (-1,0,1):flood(35*i,10.1*k,53.6)
            with at(k*48,0,a=-k*pi/2):
                for j in range(2):slab(-7.47+j*14.94,1.05,1.48,2,1.2,38.61,black)
def fortifications():
    group('03 Curtain walls')
    for a,b in [((259,354),(332,323)),((332,323),(387,323)),((518,323),(667,323)),((667,323),(802,261)),((802,261),(907,305)),((907,305),(1109,305)),((1109,305),(1143,321)),((1244,365),(1350,409))]:
        barrier(a,b,54,True)
    group('04 Guard towers and gates')
    for t in [(336,322,-.664),(384,324,0,True),(516,324,0,True),(669,325,-.624),
            (803,264,-.636),(905,311,-.65),(1105,310,-.704),(1141,322,.681,True),(1243,365,.681,True)]:tower(*t)
    gate((384,324),(516,324));gate((1141,322),(1243,365))
    group('05 Observation post')
    with lot(569,274,-.74):
        for i in range(4):
            with at(a=i*pi*.5):
                x=12.11
                slab(x,x,0,2.23,2.23,59,metal)
                for j in range(3):
                    z=18.39*j
                    line((-x,x),(x,x),1,1.1,z+.81,iron)
                    for k in (-1,1):beam((-x*k,x,z),(x*k,x,z+18.39),.96,iron)
        drum(0,0,55.36,21.56,2.88,old,20)
        ring_tower(16.6,58,13.8,20)
        drum(0,0,73.63,19.11,2.3,stucco,20,12)
        drum(0,0,75.83,12,1.18,lip)
        drum(0,0,76.94,.44,16,iron,6)

def fence(a,b,h=18):
    x,y=a;u,v=b
    d=hypot(u-x,(v-y)/S)
    with lot((x+u)/2,(y+v)/2,atan2((v-y)/S,u-x)):
        n=max(1,round(d/23))
        slab(0,0,0,d,1.73,1.38,old)
        for i in range(n+1):
            p=d*(i/n-.5)
            slab(p,0,1,.81,1,h-.2,black)
            bar((p,0,h),(p,-1.78,h+4.19),.238)
        for i in (2,h-.68,h+2.9):slab(0,-1.18 if i>h else 0,i,d,.44,.47,iron)
        for k in (-1,1):
            for i in range(int(d/5)):
                x=i*5-d/2
                u=x+k*min(10.2,(d/2-x if k==1 else x+d/2))
                face(iron,(x,0,1),(x+.19,0,1),(u+.19,0,h-.73),(u,0,h-.73))
def radar():
    group('06 Radar perimeter')
    p=[(995,550),(1161,472),(1319,549),(1320,580),(1151,662),(995,594),(995,550)]
    for a,b in zip(p,p[1:]):
        if b[0]==995 and a[0]==1151:
            fence(a,(1067,625));fence((1034,611),b)
        else:fence(a,b)
    with lot(1038,581):boxstore(26,23,19,old,False)
    group('07 Coastal radar',3)
    with lot(1167,560,-.57):
        drum(0,0,0,65,2,old,48,63)
        drum(0,0,2,60,40,stucco,48)
        drum(0,0,2,61.4,5.37,base,48)
        drum(0,0,6.85,61.9,.82,lip,48)
        drum(0,0,24,60.86,11.31,glass,48)
        drum(0,0,35.2,61,2.43,old,48)
        for i in range(36):
            with at(a=tau*i/36):
                slab(0,60.76,23.95,.84,.84,11.6,black)
                if i%4==0:
                    slab(0,60,7,2.44,2,34,wall)
                    slab(0,61.77,11,2.81,1.46,2.49,metal,.27)
                if i in [1,11,21,32]:slab(0,60.58,4,8.6,1.3,13.6,seal)
        drum(0,0,40,62.15,2.17,lip,48)
        drum(0,0,42.18,60,.56,base,48)
        rim(0,0,42.84,60,2,lime,48)
        for j in range(28):
            with at(a=tau*j/28):
                rail(0,59,42.96,13.4,3.94,2)
                if j%4==0:
                    flood(0,60.91,37.88)
                    slab(0,60.45,2.13,1.66,1.99,21.82,zinc,.18)
        ladder(1,63.18,1.65,46)
        with at(a=-1.3):
            entry_y=58.68
            with at(0,entry_y):entry(0,1.1,12,16)
        with at(-29,51):
            slab(0,0,2,39,32,32,old)
            roofdeck(39,32,34)
            slab(0,16.3,2,25,1,22.2,black)
            for i in range(11):slab(0,17.4,2.1+1.87*i,23,.8,1.71,metal)
            slab(0,18,25.6,30,7,1.4,lime)
        for i in range(4):hvac(-48+i*10,-11,42.76,8.2,8)
        drum(5,-5,42.55,34.6,12.41,old,36)
        drum(5,-5,54.91,35.5,2.21,lip,36)
        with at(5,-5):
            ring_tower(35.44,56.85,15.78,36)
            ladder(-4,37,42.89,45)
            conduit(1,35,52.71,13,8.6)
            drum(0,0,74.01,35.6,7.73,stucco,36)
            drum(0,0,81.76,37.32,2.31,lip,36)
            drum(0,0,84.09,35.43,.61,tar,36)
            drum(0,0,84.72,14.52,3.1,old)
            drum(0,0,87.74,9,6,metal)
            drum(0,0,93.58,7.7,3,black)
            drum(0,0,96.5,5.27,13.57,zinc)
            for i in range(4):
                with at(a=i*pi*.5):rail(0,21,84.83,31,5)
    group('08 Sweep antenna',3)
    with lot(1168.5,556.14,.559):
        z=109
        def q(i,j):
            x=i*2.06;h=j*2.63
            return (x,.0134*x*x+.016*h*h-4.8-h*.27,z+h)
        for j in range(-5,6):
            for i in range(-15,15):
                a,b=q(i,j),q(i+1,j)
                if j in (-5,5,0):bar(a,b,.48,metal)
                else:face(black,a,b,plus(b,(0,0,.49)),plus(a,(0,0,.49)))
        for i in range(-15,16):
            for j in range(-5,5):
                a,b=q(i,j),q(i,j+1)
                if i%5==0:bar(a,b,.418,metal)
                else:face(iron,a,b,plus(b,(.39,0,0)),plus(a,(.39,0,0)))
            if i%5==0:
                bar(q(i,0),(0,-5,z-9),.63,iron)
                bar(q(i,5),(0,-6,z-6),.45,metal)
        for i in [-12,12]:bar(q(i,-3),(0,13,z+2),.485,zinc)
        pipe((0,11,z+2),(0,17.6,z+2),1.43,black,8)
        drum(0,0,94,4.47,15,metal,12)
def pitched(w,d,h,r,c,seams=True):
    for k in (-1,1):
        y=k*(d/2+1)
        z=h+r
        side=[(-w/2-1,0,z),(-w/2-1,y,h),(w/2+1,y,h),(w/2+1,0,z)]
        face(c,*(side if k<0 else side[::-1]))
        slab(0,y,h-1.24,w+3,1.32,1.71,iron)
        tri=[(w*k/2,-d/2,h-.18),(w*k/2,d/2,h-.18),(w*k/2,0,z-.05)]
        face(old,*(tri if k>0 else tri[::-1]))
        n=max(3,int(w/4))
        if seams:
            for i in range(n+1):
                x=(w+2)*(i/n-.5)
                beam((x,0,z+.01),(x,y,h+.04),.425,pale)
            for i in range(1,int(d/18)+1):
                t=i/(int(d/18)+1.0)
                slab(0,t*y,z-r*t,w+1.94,.63,.26,metal)
        for i in (-1,1):beam((i*(w/2+.59),0,z+.01),(i*(w/2+.59),y,h),1.14,pale if seams else c)
    slab(0,0,h+r-.26,w+4,2.44,1.15,c,.33)
def workshop(w,d,h,n):
    slab(0,0,.04,w+2,d+2,1.81,base,.29)
    slab(0,-d/2+.75,1.8,w,2,h-1.86,wall)
    for k in (-1,1):
        slab(k*(w/2-.65),0,1.8,2,d,h-1.83,wall)
        with at(k*w/2,0,0,-k*pi/2):
            window(0,h*.655,.82*d,5.83,8)
            for j in (-1,1):
                slab(.44*j*d,.63,1.7,1.23,1.26,h-1.87,old)
                slab(.44*j*d,1.3,1.82,.81,1.52,6,rust)
    slab(0,1,1.84,w-3,d-6,.28,seal)
    slab(0,0,2,w-4,1,h*.63,ink)
    for i in range(n+1):
        x=(i/n-.5)*(w-4)
        slab(x,d*.5-2,.43,4.2,4.5,h,stucco,.35)
        slab(x,d*.5-2,.35,4.83,5.1,4.79,base)
        if i==n:break
        span=(w-4)/n
        u=x+span*.5
        with at(u,d/2):
            slab(0,-1.55,h*.59,span-4,3.1,h*.41,stucco)
            window(0,h*.74,span-7,4.42,max(3,int(span/6)))
            slab(0,-.03,h*.56,span-3,1.9,1.55,old)
            for k in (-1,1):
                slab(k*(span*.5-2.25),-1,1.2,.95,1.7,h*.54,black)
                drum(k*(span*.5-3.11),2,.08,.82,7.74,sand,7)
                for z in (2,4.63):drum(k*(span*.5-3.11),2,z,.84,1.63,iron,7)
                flood(k*(span*.5-4),.78,h*.637)
                slab(k*(span*.5-4.47),-d*.21,2.126,.52,d*.41,.09,sand)
            with at(0,-d*.38):
                slab(0,0,2,span-5,4,.67,metal)
                for j in (3.8,8.61,13.46):
                    slab(0,0,j,span-5,4.42,.56,zinc)
                    for rank in range(3):
                        slab((rank-1)*(span-6)*.324,0,j+.56,(span-6)*.3,4.05,2.81,
                             [oak,metal,blue,rust][(rank+int(j)+i)%4],.15)
                for k in [-1,1]:
                    slab(k*(span-5)*.5,1.86,2,.55,.82,15.32,iron)
                for j in range(i+1):
                    drum(3.47+j*3.27,4.49,2.29,1.51,4.53,red if j==0 else blue,10)
            slab(0,1.5,h*.647,span*.39,.89,1.09,black)
            for j in range(i+2):slab(0,-1.25,h*.595-j*1.4,span-4,.94,1.31,zinc)
    with at(-w*.5,0,a=pi/2):
        ladder(d*.31,2.29,1,h+7)
        conduit(-d*.39,1.08,h*.54,d*.22,h*.39)
        if n==3:
            with at(-3,.5):entry(0,1.78,9,13)
            for j in range(6):
                slab(d*.254,1.1,8+j*1.28,9,.89,.82,metal)
    pitched(w,d,h,9,zinc)
    for k in (-1,1):
        for j in [-1,0,1]:
            x=w*.297*j
            with at(x,d*.226*k,h+4.95):
                slab(0,0,0,7,4.61,1.53,iron,.43)
                slab(0,0,1.48,6.88,4.37,.63,pale,.15)
                for i in range(4):slab(.01,2.26,.38+i*.28,5.67,.22,.16,soot)
def container(x,y,a=0):
    with at(x,y,0,a):
        slab(0,0,.24,29,13,14.27,blue,.32)
        for i in range(16):slab(-13.5+1.8*i,0,.96,.61,13.7,13.87,fade(blue,1.17))
        for k in [-1,1]:
            slab(k*14.62,0,1,.46,12,12,fade(blue,.79))
            for j in [-1,1]:slab(k*14.9,2.9*j,1.41,.42,.52,11.88,zinc)
def industry():
    group('09 Maintenance hangar',2)
    freight(734,381)
    with lot(769,357,-.661):
        workshop(103,64,38.2,3)
        for i in range(3):crate(-59,-13+i*8,7.84)
        crate(57,21,8.6)
    group('10 Dispatch and logistics')
    for u,v in [(438,490),(506,520),(596,516),(873,465),(922,477),(796,488),(918,390),(766,664),(877,657),(1201,577),(1318,448)]:
        freight(u,v)
    lotpaint(818,662,4)
    lotpaint(831,485,3)
    lotpaint(576,532,2)
    lotpaint(1162,600,3)
    with lot(889,391):boxstore(39,30,31,lime)
    with lot(846,448,-.651):
        boxstore(79,52,38.51,stucco,False)
        with at(13,27):
            slab(0,0,.75,31,1.6,22.86,ink)
            slab(0,1,23.58,36,4,1.76,wall)
            for j in range(7):slab(0,1.11,13.4+j*1.46,29,.97,1.38,metal)
        with at(-54,7):boxstore(32,49,25,wall,False)
        for j in range(3):crate(-76,j*8,7.51)
        container(65,28,pi/2)
    with lot(727,440,.65):
        # Canvas field workshop with arched steel ribs.
        slab(0,0,.12,84,32,15.5,drab,.38)
        for i in range(10):
            a=pi*i/10;b=pi*(i+1)/10
            def q(x,a):return (x,16.6*cos(a),15.42+9.7*sin(a))
            face(fade(drab,1.14),q(-42,a),q(-42,b),q(42,b),q(42,a))
            for j in range(8):beam(q(j*12-42,a),q(j*12-42,b),.56,old)
            for j in (-42,42):face(drab,(j,0,15),q(j,a),q(j,b))
        for i in range(4):crate(-32+i*13,21,8)
    with lot(477,472):
        boxstore(84,58,42,stucco)
        with at(0,30):
            for k in (-1,1):
                slab(21*k,0,.86,27,1.91,17,iron)
                for i in range(7):slab(21*k,1.16,1.74+i*2.25,25.31,1,2.16,fade(old,.83))
                slab(21*k,2,17.57,29.6,4,1.57,lip,.38)
        hvac(18,-16,44.37,15)
        mast(-29,11,44.37,23,1.44)
    with lot(551,508):
        workshop(65,39,26,2)
        with at(44,9):boxstore(23,28,19,old)
        crate(-36,24)
        crate(-38,14)
        fence((487,506),(550,538),12)
    with lot(807,625):boxstore(48,37,32,wall)
    with lot(765,654):boxstore(43,26,19,stucco)
    for p,q in [((730,657),(825,701)),((830,703),(917,659)),((833,602),(920,634))]:fence(p,q,12)
    with lot(1286,414,.699):boxstore(63,44,37,stucco)
    with lot(1338,488,.69):boxstore(58,36,23,wall)
    with lot(1110,76,.647):
        slab(0,0,0,124,73,1.67,base,.6)
        curb(0,0,1.56,124,73,1.8,4.52,wall)
        for j,(x,y,r) in enumerate([(-29,0,22),(20,14,15),(34,-19,14)]):
            h=r*1.85
            drum(x,y,1.73,r,h,lime,32)
            for z in (3,h*.51,h+1.23):drum(x,y,z,r+.48,1.25,rust if z==3 else metal,32)
            drum(x,y,h+2.5,r+1,1.9,white,32,.55*r)
            drum(x,y,h+4.21,r*.55,.34,lime)
            for k in range(13):
                slab(x-1.9,y+r+.92,2+k*h/13,3.1,.56,.37,rust)
            for k in (-1,1):slab(x-1.9+k*1.51,y+r+.86,2,.51,.54,h+1,rust)
    group('11 Communications relay',0)
    freight(141,125)
    with lot(110,115,.626):
        boxstore(59,43,37,old,False)
        mast(10,3,39.4,68,3.67)
        mast(-9,-14,39.5,47,2.18)
    with lot(62,90,-.67):
        boxstore(42,39,35,stucco)
        mast(-6,2,37.37,52)
    with lot(28,133,.59):
        boxstore(64,32,24,wall)
        drum(16,4,25,5,3.12,metal,12)
        for i in range(7):drum(16,4,28+i*6.9,3.5-i*.128,6.91,red if i%2 else white,12,3.37-i*.128)
        rim(16,4,76.35,2.75,.53,metal,12)
        ladder(16,7.67,26.51,51)
    fence((-3,137),(60,166));fence((60,166),(186,109))

def office(w,d,n,high=False):
    pedestal(w,d)
    step=10 if high else 12.21
    h=13+n*step
    c=glass if high else stucco
    slab(0,0,.78,w,d,12.8,old if high else brick)
    slab(0,0,12,w+2,d+2,2,lip,.47)
    slab(0,0,13.5,w,d,h-13.5,c)
    for j in range(4):
        a,b=(w,d) if j%2==0 else (d,w)
        with at(a=j*pi/2),at(0,b*.5):
            for k in (-1,1):
                slab(k*(a/2-1),0,2.4,2.5,2.7,h-2.3,lip,.22)
            if j%2==0:entry(0,1.03,10,9)
            else:window(0,3,.74*a,8,6)
            m=max(3,round(a/(11 if high else 12.7)))
            if high:
                for i in range(1,m):slab(a*(i/m-.5),.14,13,.55,1.63,h-13,zinc)
                for i in (-1,1):slab(a*.284*i,.41,12,1.98,2.68,h-12,pale,.16)
            for s in range(n):
                if high:
                    slab(0,0,13.61+s*step,a+.28,1.53,1.35,metal)
                    slab(0,0,15.12+s*step,a+.12,1.11,.41,pale)
                    slab(0,0,16+s*step,a+.28,.69,1.49,fade(ocean,1+jitter(.27)))
                else:
                    for k in range(m):
                        x=(a-4)*((k+.5)/m-.5)
                        window(x,16.72+s*step,(a-4)/m*.557,6.65,2 if (k+s)%3 else 1)
    roofdeck(w,d,h)
    for i in [-1,1]:hvac(i*w*.23,0,h+2.38,w*.26,d*.3)
    slab(0,-d*.24,h+2.35,11,10,5.44,old,.28)
    if high:mast(-w*.36,d*.31,h+2.34,23,1.55)
def city():
    group('12 Waterfront city')
    for x,y,w,d,n,high in [(978,135,64,63,16,True),(888,77,66,60,15,True),(888,180,52,42,5,False),
                            (1029,218,59,44,4,False),(1100,182,49,49,6,False)]:
        with lot(x,y,-.647):office(w,d,n,high)
    with lot(950,209):
        slab(0,0,0,28,28,2.57,old,.24)
        mast(0,0,2.53,111,12.9,True)
    for j,(x,y) in enumerate([(1232,49),(1294,18),(1284,135),(1328,154),(1219,151),(1259,103)]):
        with lot(x,y,.647):
            slab(0,0,0,38,25,21.5,stucco if j%2 else lime)
            slab(0,0,0,39,26,3,old)
            for k in (-1,1):
                with at(a=pi if k==-1 else 0),at(0,12.47,0):
                    for i in (-1,0,1):window(i*12,12.26,5.83,5.89,1)
                    slab(0,.13,2,6,1,8,iron)
            pitched(39,26,21.46,8.6,roof if j%3 else metal,False)
            slab(12,-4,19.44,3.6,3.6,12,brick)
    group('13 Roadside fixtures')
    for x,y in [(405,421),(526,438),(611,393),(670,456),(962,551),(960,659),(875,576),(1045,388),(1202,339),(276,515),(120,554),(359,396),(619,477)]:
        with lot(x,y,-.68):
            drum(0,0,0,.99,5.41,old,7)
            bar((0,0,3),(0,0,26),.396,metal)
            bar((0,0,26),(-2,0,29),.337,metal)
            bar((-2,0,29),(-8,0,29),.337,metal)
            slab(-8,0,28.47,4.56,1.56,1.18,pale,.33)
    for x,y,r in [(1198,187,15),(1135,155,11),(1263,99,9),(1145,65,9),(1016,37,11),(1211,551,7),(945,157,10),(683,612,15),(732,629,9),(93,254,12),(1297,368,14),(341,482,9),(116,351,12),(1040,734,10),(15,446,14),(1243,575,7),(1203,129,12),(1247,151,11),(1300,166,9),(1327,128,12),(1285,84,10),(1166,103,11),(1184,86,9),(1034,102,12),(1003,211,11),(1124,201,8),(714,624,16),(737,611,12),(1015,746,11),(36,341,15),(89,360,9)]:
        with lot(x,y):
            drum(0,0,0,1.41,r*2.3,bark,7,.92)
            for i in range(46):
                a=tau*i*.618
                t=r*rng.random()
                h=r*2.71-t*.7+jitter(r*.48)
                radius=rng.uniform(.2,.57)*r
                col=fade(moss,1+jitter(.28)+.12*(h/r-2))
                u=t*cos(a);v=t*sin(a)
                pipe((u,v,h-radius*.88),(u,v,h),.34*radius,col,5,radius,False)
                pipe((u,v,h),(u,v,h+radius),radius,fade(col,1.17),5,.14*radius,False)
def rubble():
    for j,(x,y,w,d) in enumerate([(82,117,129,78),(179,367,136,94),(766,358,108,66),(1165,561,98,91)]):
        group('Debris '+str(j),j+4)
        with lot(x,y):
            slab(0,0,.11,w,d,1.66,base,.23,2)
            for i in range(128):
                u=jitter(w*.49);v=jitter(d*.49)
                with at(u,v,0,jitter(pi)):
                    h=1+9*rng.random()*(1-abs(v/d))
                    slab(0,0,.61,rng.uniform(3,18),rng.uniform(2.6,9),h,rng.choice([old,base,base,soot,seal,wall,brick]),.24,.73)
                    if i%3==0:beam((-6,0,h*.45),(12,0,h+8),1.73,iron)
def build():
    command();fortifications();radar();industry();city();rubble()
    write_geometry(work/'shell.raw')
def write_geometry(path):
    with open(path,'wb') as output:
        output.write(struct.pack('<i',len(groups)))
        for label,site,faces in groups:
            output.write(struct.pack('<40sii',label.encode(),site,len(faces)))
            for c,f in faces:
                output.write(bytes(c))
                output.write(struct.pack('<12f',*(x for p in (*f,f[-1])[:4] for x in p)))
            print(label,len(faces))
def write_blend(path=None,show_all=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    mats={}
    for label,site,faces in groups:
        verts=[];polys=[];colors=[];index={}
        for c,f in faces:
            order=[]
            for x,y,z in f[::-1]:
                p=(round(x*.1,5),round(-y*.1,5),round(z*.1,5))
                if p not in index:index[p]=len(verts);verts.append(p)
                order.append(index[p])
            if len(set(order))<3:continue
            polys.append(order);colors.append(c)
        mesh=bpy.data.meshes.new(label)
        mesh.from_pydata(verts,[],polys);mesh.update()
        obj=bpy.data.objects.new(label,mesh)
        scene.collection.objects.link(obj)
        obj['Facility']=site
        obj.hide_render=not show_all and site>=4
        obj.hide_set(not show_all and site>=4)
        material_index={}
        for polygon,c in zip(mesh.polygons,colors):
            if c not in mats:
                mat=bpy.data.materials.new('Finish %02d / %02x%02x%02x'%(c[3],*c[:3]))
                if bpy.app.version<(5,0,0):mat.use_nodes=True
                col=tuple((x/255.)**2.2 for x in c[:3])+(1,)
                b=mat.node_tree.nodes.get('Principled BSDF')
                mat.diffuse_color=col;b.inputs['Base Color'].default_value=col
                b.inputs['Metallic'].default_value=.39 if c[3]==2 else .19 if c[3]==1 else .02
                b.inputs['Roughness'].default_value=.18 if c[3]==1 else .52 if c[3]==2 else .78
                mats[c]=mat
            if c not in material_index:
                material_index[c]=len(mesh.materials)
                mesh.materials.append(mats[c])
            polygon.material_index=material_index[c]
    from mathutils import Vector
    bpy.ops.object.light_add(type='SUN',location=(153,23,104))
    sun=bpy.context.object
    sun.data.energy=4.8;sun.data.angle=.051;sun.data.color=(1,.865,.715)
    sun.rotation_euler=Vector((-.98,-.185,-1)).to_track_quat('-Z','Y').to_euler()
    scene.world=bpy.data.worlds.new('Cloudless sky')
    scene.world.color=(.395,.502,.662)
    bpy.ops.object.camera_add(location=(67.2,-37.8/S-180*cos(.59),180*S),rotation=(pi*.5-.59,0,0))
    cam=bpy.context.object
    cam.data.type='ORTHO';cam.data.ortho_scale=134.4;cam.data.clip_end=600;scene.camera=cam
    scene.render.resolution_x=1920;scene.render.resolution_y=1080;scene.render.resolution_percentage=100
    scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
    scene.render.film_transparent=True
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                area.spaces.active.region_3d.view_perspective='CAMERA'
                area.spaces.active.shading.color_type='MATERIAL'
                area.spaces.active.overlay.show_overlays=False
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(path or out/'NorthQuay.blend'),compress=True)
if __name__=='__main__':
    build()
    if bpy:write_blend()
