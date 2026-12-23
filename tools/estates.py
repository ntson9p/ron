"""Author and bake the Aurelia buildings with Blender in background mode.

Blender X, Y, Z correspond to Godot X, -Z, Y. All lengths in the scene,
the height pass and the support footprint share one scale. No add-ons.
"""
import bpy, math, os, sys, time, random, struct, zlib, json
import numpy as np
from math import sin, cos, pi, sqrt
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "assets" / "estates"
CACHE = ROOT / "build" / "forge-cache"
MODELS = ROOT / "build" / "blender"
for p in (OUT,CACHE,MODELS): p.mkdir(exist_ok=True,parents=True)
(ROOT/'build'/'.gdignore').touch(exist_ok=True)
TILT = .59
SUN = Vector((-.66,-.52,1)).normalized()
# name, support width, length, clockwise rotation in plan
DESIGNS = [
    ("castello",6.9,6.6,35), ("basilica",5.85,7.35,34),
    ("piazza",7.95,4.45,30), ("mill",7.3,5.45,31),
    ("villa",7.1,5.55,33), ("exchange",7.4,5.25,37),
    ("camp",7.2,5.8,31), ("tower",5.25,5.05,37), ("battery",7.35,5.85,33),
    ("loggia",7.65,4.65,34), ("locanda",7.55,5.26,24)
]
r=random.Random()
verts=[]; faces=[]; colors=[]
local=Matrix.Identity(4)
def rgb(t):
    if type(t)!=str:return t
    return tuple((k/255)**2.2 for k in bytes.fromhex(t))
def dye(c,t):
    return tuple(k*t for k in rgb(c))
def vary(c,a=.23):
    return dye(c,r.uniform(1-a,1+a))
from contextlib import contextmanager
@contextmanager
def shift(x,y,z=0,a=0):
    global local
    old=local
    local=old @ Matrix.Translation((x,y,z)) @ Matrix.Rotation(a,4,'Z')
    yield
    local=old

def mesh(v,fs,col):
    k=len(verts)
    verts.extend(tuple(local@Vector(q)) for q in v)
    for j,f in enumerate(fs):
        faces.append(tuple(k+i for i in f))
        colors.append(rgb(col[j] if isinstance(col,list) else col))
def quad(a,b,c,d,col):mesh([a,b,c,d],[(0,1,2,3)],col)
def box(x,y,z,w,d,h,c):
    a=x-w/2;b=x+w/2;e=y-d/2;f=y+d/2;q=z+h
    mesh([(a,e,z),(b,e,z),(b,f,z),(a,f,z),(a,e,q),(b,e,q),(b,f,q),(a,f,q)],
        [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],c)
def rod(start,end,a,c,b=None,n=8):
    if b==None:b=a
    p=Vector(start);q=Vector(end);v=(q-p).normalized()
    t=v.orthogonal().normalized();s=v.cross(t)
    circle=[cos(i*2*pi/n)*t+sin(i*2*pi/n)*s for i in range(n)]
    mesh([p+u*a for u in circle]+[q+u*b for u in circle],
        [tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],c)
def cylinder(x,y,z,a,h,c,b=None,n=14):rod((x,y,z),(x,y,z+h),a,c,b,n)
def ball(x,y,z,w,d,h,c,n=7):
    u=r.random()*pi
    mesh([(x+w*cos(i*2*pi/n+u+f*.22)*m,y+d*sin(i*2*pi/n+u+f*.22)*m,z+h*f)
           for f,m in [(-.97,.18),(-.4,.94),(.5,.84),(.99,.18)] for i in range(n)],
         [(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(3) for i in range(n)]
         +[tuple(reversed(range(n))),tuple(range(n*3,n*4))],c)
def line(x,y,z,x1,y1,z1,a,c):rod((x,y,z),(x1,y1,z1),a,c,n=6)
stone='cfb99a';edge='f5e1b4';oak='794129';wood='995e33';dark='432b20';iron='303239'
blue='184da3';azure='3474d5';gold='ffbb43';black='211922';glass='213741';clay='bb562a'
cream='ffdfa1';sage='598078';plant='59752c'
def bricks(x,y,z,w,d,h,c=stone,row=.214):
    box(x,y,z,w-.022,d-.022,h,dye(c,.60))
    rows=max(1,round(h/row));dh=h/rows
    for k in range(rows):
        for ox,oy,length,angle in [(x,y-d/2,w,0),(x+w/2,y,d,pi/2)]:
            with shift(ox,oy,z+k*dh,angle):
                p=-length/2
                while p<length/2-.02:
                    dx=min(length/2-p,r.uniform(1.33,2.5)*dh)
                    if length/2-p-dx<.12:dx=length/2-p
                    box(p+dx/2,0,0,dx-.009,r.uniform(.027,.054),dh-.012,vary(c,.205))
                    p+=dx

def mould(x,y,z,w,d,amt=.14,c=edge):
    box(x,y,z,w,d,amt*.48,dye(c,.68))
    box(x,y,z+amt*.48,w+.055,d+.055,amt*.52,c)

def ashlar(x,y,z,h,wide=.24,c=edge):
    for j in range(round(h/.235)):
        box(x,y,z+j*.235,wide*(1 if j%2 else 1.28),wide,.223,vary(c,.13))

# A hipped roof built out of overlapping clay courses and curved ridge tiles.
def roof(x,y,z,w,d,h,hip=.24,base='a94723'):
    if d>w:
        with shift(x,y,z,pi/2):roof(0,0,0,d,w,h,hip,base)
        return
    a=w/2; b=d/2; peak=max(.02,a-min(b,hip*w))
    box(x,y,z-.137,w-.05,d-.05,.14,dark)
    box(x,y,z-.082,w,d,.067,wood)
    corners=[(-a,-b),(a,-b),(a,b),(-a,b)]
    for j in range(4):
        l=corners[j];rr=corners[(j+1)%4]
        tl=(-peak if l[0]<0 else peak,0);tr=(-peak if rr[0]<0 else peak,0)
        def point(t,u,up=0):
            left=Vector(l).lerp(Vector(tl),t);right=Vector(rr).lerp(Vector(tr),t)
            p=left.lerp(right,u)
            return (x+p.x,y+p.y,z+t*h+up)
        quad(point(0,0),point(0,1),point(.9999,1),point(.9999,0),dye(base,.62))
        m=max(3,round(sqrt(h*h+(b if j%2==0 else a-peak)**2)/.167))
        for k in range(m):
            t=k/m; t1=(k+1)/m
            n=max(1,round((Vector(point(t,0))-Vector(point(t,1))).length/.145))
            for i in range(n):
                u=i/n; v=(i+1)/n
                c=vary(base,.53)
                quad(point(t,u,.029),point(t,v,.029),point(t1,v,.012),point(t1,u,.012),c)
                q=(v-u)*.36
                quad(point(t,u,.030),point(t,u+q,.055),point(t1,u+q,.038),point(t1,u,.013),dye(c,1.2))
                quad(point(t,u+q,.055),point(t,u+q*2,.03),point(t1,u+q*2,.013),point(t1,u+q,.038),dye(c,1.05))
        rod(point(0,0,.032),point(1,0,.042),.072,dye(base,1.23))
    rod((x-peak,y,z+h+.045),(x+peak,y,z+h+.045),.084,dye(base,1.25))
def chimney(x,y,z,h):
    bricks(x,y,z,.39,.37,h,'bf7953',.133)
    box(x,y,z+h,.53,.52,.083,edge)
    for i in (-1,1):
        for j in (-1,1):box(x+i*.153,y+j*.149,z+h+.082,.087,.081,.197,wood)
    roof(x,y,z+h+.37,.68,.61,.17,.44)

def arch(x,y,z,w,h,entry=False,trim=edge):
    # front is -Y. The outer voussoirs and inset frame are separate stonework.
    radius=w*.5
    thick=w*(.12 if entry else .143)
    mid=z+h-radius
    col=oak if entry else glass
    box(x,y-.027,z,w,.064,h-radius,black)
    for j in range(10):
        a=j*pi/10;b=(j+1)*pi/10
        def v(ang,rad,off):return (x+rad*cos(ang),y+off,mid+rad*sin(ang))
        mesh([(x,y-.053,mid),v(a,radius,-.053),v(b,radius,-.053)],[(0,1,2)],col)
        quad(v(a,radius,-.1),v(a,radius+thick,-.1),v(b-.012,radius+thick,-.1),v(b-.012,radius,-.1),vary(trim,.14))
        quad(v(a,radius,-.1),v(b,radius,-.1),v(b,radius,0),v(a,radius,0),dye(trim,.62))
    for s in (-1,1):
        box(x+s*(radius+thick/2),y-.057,z,thick,.13,h-radius,trim)
        box(x+s*(radius+thick/2),y-.071,mid-.07,thick*1.43,.17,.088,edge)
    box(x,y-.075,z-.062,w+thick*2.6,.184,.078,trim)
    if entry:
        for j in range(9):
            box(x+(j-4)*w/9,y-.069,z,w/9-.014,.025,h-radius+.017,vary(wood,.28))
        for k in (.18,.77):
            for s in (-1,1):
                box(x+s*w*.27,y-.098,z+(h-radius)*k,.43*w,.037,.054,iron)
                ball(x+s*w*.12,y-.12,z+(h-radius)*k+.012,.031,.032,.031,gold)
    else:
        box(x,y-.064,z+.072,.04,.04,h-.088,wood)
        box(x,y-.064,mid-.026,w,.043,.034,wood)

def window(x,y,z,w=.55,h=.92,shutter=sage,flowers=False):
    box(x,y-.015,z,w+.142,.10,h+.14,edge)
    box(x,y-.07,z,w,.059,h,black)
    for i in (-1,1):
        box(x+i*w*.226,y-.102,z+.056,w*.398,.027,h-.1,glass)
        if shutter:
            q=x+i*w*.849
            box(q,y-.103,z,w*.44,.12,h,dye(shutter,.69))
            for j in range(7):box(q,y-.173,z+.05+j*h/7,w*.4,.037,h*.095,vary(shutter))
    box(x,y-.13,z+.49*h,w,.045,.04,wood)
    box(x,y-.093,z-.1,w+.247,.265,.096,edge)
    if flowers:
        box(x,y-.219,z-.045,w+.15,.183,.149,oak)
        garland(x,y-.23,z+.14,w+.16,.125,37)

def garland(x,y,z,w,h,n=48,purple=False):
    for i in range(n):
        t=r.uniform(-.5,.5)
        px=x+t*w;py=y+r.uniform(-.097,.09);pz=z+r.uniform(-h,h)*(.45+.54*cos(t*5))
        f=r.random()<.24
        c=r.choice(['be53cd','9843d2','ec9fff'] if purple else ['e51937','ffa2a5','fff1b6','db1764']) if f else r.choice(['87a22f','4f7621','364b18','779e3c'])
        a=r.uniform(.032,.073) if f else r.uniform(.075,.138)
        ball(px,py-.067*f,pz,a,a*.86,a*.84,vary(c),5)
def ivy(x,y,z,h,width=.22):
    for i in range(round(h*35)):
        f=r.random()
        px=x+sin(f*8)*.102+r.uniform(-width,width)*(1-f*.63)
        s=r.uniform(.044,.125)
        ball(px,y-r.uniform(.03,.175),z+h*f,s,s*.83,s*1.62,vary(r.choice(['4d7322','688429','849e23','344e21'])),5)
def barrel(x,y,z,rad=.224,h=.56):
    cylinder(x,y,z,rad*.84,h*.45,wood,rad)
    cylinder(x,y,z+h*.45,rad,h*.55,vary(wood),rad*.86)
    for k in (.1,.81):cylinder(x,y,z+h*k,rad*.965,h*.088,iron)
    cylinder(x,y,z+h,rad*.74,.012,'b48450')
def crate(x,y,z,w=.56):
    box(x,y,z,w,w,.82*w,wood)
    for k in [-1,1]:
        for j in [-1,1]:box(x+k*.48*w,y+j*.48*w,z,.092*w,.092*w,.85*w,'c78f54')
    for h in [.065,.69]:box(x,y,z+h*w,w*1.044,w*1.044,w*.096,'d2a268')
    line(x-.42*w,y-w*.55,z+.1*w,x+.42*w,y-w*.55,z+.73*w,w*.056,'ce9956')
def cypress(x,y,z,h):
    cylinder(x,y,z,h*.033,h*.65,oak)
    for j in range(80):
        t=r.uniform(.13,1)
        a=h*.121*(.78+.45*sin(t*pi))*(1-t*.77)
        b=r.random()*pi*2
        ball(x+a*sin(b)*.58,y+a*cos(b)*.58,z+h*t,a*.64,a*.65,a*1.72,vary(r.choice(['455924','495f26','596d27','314c1f']),.33),5)
def flag(x,y,z,scale=1):
    h=1.68*scale
    cylinder(x,y,z,.032*scale,h,oak)
    ball(x,y,z+h,.077*scale,.077*scale,.097*scale,gold)
    with shift(x,y,z+h-.12*scale,.25):
        def v(i,t):
            return (i*1.36*scale,.12*scale*sin(i*8),scale*(.08*sin(i*7)-t*.71+.16*i**3))
        for i in range(15):
            for t,t1,color in [(0,.067,gold),(.067,.93,azure),(.93,1,gold)]:
                quad(v(i/15,t),v((i+1)/15,t),v((i+1)/15,t1),v(i/15,t1),color)
def banner(x,y,z,w,h):
    line(x-w*.68,y,z,x+w*.68,y,z,.042,gold)
    for j in range(15):
        a=j/15-.5;b=a+1/15
        def v(u,t):
            return (x+w*u,y-.036*sin(u*14)-.078*t,z-h*t*(1-.244*abs(u)))
        quad(v(a,0),v(b,0),v(b,1),v(a,1),gold if j in [0,14] else blue)
    ball(x,y-.128,z-h*.36,.17*w,.027,.17*w,gold)
    box(x,y-.14,z-h*.52,.066*w,.04,h*.33,gold)
    box(x,y-.14,z-h*.37,.65*w,.04,.074*w,gold)

def villa():
    # Main house, loggia and wine terrace
    box(-.16,.84,0,5.73,2.97,3.76,'ecb975')
    bricks(-.16,.84,0,5.77,3.02,.65)
    mould(-.16,.84,1.74,5.81,3.055)
    mould(-.16,.84,3.57,5.85,3.097,.21)
    roof(-.16,.84,3.96,6.33,3.58,1.12,.255)
    chimney(1.69,1.1,4.27,1.42)
    chimney(-2.29,.83,4.25,.91)
    for x in [-2.56,-1.27,-.02,1.42,2.26]:
        window(x,-.652,2.31,.44,.91,'547562',True)
    with shift(2.723,.84,0,pi/2):
        for k in (-.57,.57): window(k,0,2.25,.48,.88,'486859',True)
        arch(0,0,.02,.81,1.32,True)
    arch(-.39,-.671,.285,.88,1.55,True)
    for i in range(3):
        box(-.39,-1.02-(2-i)*.31,i*.098,1.65-i*.097,.78,.105,stone)
    box(-2.18,-1.21,0,1.83,2.1,2.9,'dba16c')
    arch(-2.18,-2.28,.036,.72,1.33,True)
    window(-2.18,-2.26,1.895,.55,.83,'507566',True)
    mould(-2.18,-1.21,1.52,1.98,2.19)
    roof(-2.18,-1.21,3.04,2.42,2.55,.78,.38)
    # A timber pergola over barrels, supported on a stone plinth
    box(1.93,-1.5,0,2.24,1.99,.136,stone)
    for x in [.94,2.87]:
        for y in [-2.34,-.83]:
            box(x,y,0,.26,.26,.32,edge)
            box(x,y,.32,.137,.137,1.6,wood)
            box(x,y,1.66,.24,.24,.15,oak)
        box(x,-1.6,1.79,.155,2.03,.144,oak)
    for i in range(7):
        box(1.89,-2.51+i*.31,1.92,2.4,.113,.095,wood)
        garland(1.89,-2.51+i*.31,2.046,2.33,.13,62,True)
    for i in range(12):
        x=r.uniform(.83,2.96)
        garland(x,-2.586,1.84,.32,r.uniform(.16,.53),25,True)
    for x,y in [(1.39,-1.91),(1.76,-1.44),(2.23,-1.61),(1.21,-1.15)]:
        barrel(x,y,.136)
    for x,y in [(.36,-1.33),(.53,-.88),(-1.62,-2.49)]:
        barrel(x,y,0,.17,.44)
    ivy(-1.4,-2.29,0,2.79)
    ivy(2.8,-.67,0,3.71)
    cypress(-3.22,-1.08,0,3.47)
    banner(.57,-.81,3.64,.41,1.19)

def battlements(x,y,z,w,d,h=.43,spacing=.61):
    mould(x,y,z-.19,w+.15,d+.15,.186)
    for dx,dy,length,a in [(0,-d/2,w,0),(0,d/2,w,pi),(w/2,0,d,pi/2),(-w/2,0,d,-pi/2)]:
        with shift(x+dx,y+dy,z,a):
            box(0,0,0,length,.21,.213,stone)
            n=max(2,round(length/spacing))
            for j in range(1,n) if dx else range(n+1):
                p=length*(j/n-.5)
                box(p,0,.208,spacing*.57,.29,h,vary(stone))
                box(p,0,.2+h,spacing*.63,.333,.062,edge)
                box(p,.03,-.45,.165,.302,.29,stone)
                box(p,.061,-.547,.121,.214,.116,stone)
def slit(x,y,z):
    box(x,y-.029,z,.124,.069,.47,black)
    box(x,y-.048,z+.26,.246,.055,.085,black)
    box(x,y-.063,z-.052,.232,.116,.06,edge)
def conical(x,y,z,rr,h):
    for k in range(10):
        a=rr*(1-k*.1)
        cylinder(x,y,z+k*h/10,a,h*.106,vary('994626',.23),a-rr*.1,28)
    for j in range(18):
        a=j*pi/9
        line(x+rr*cos(a),y+rr*sin(a),z,x,y,z+h,.023,vary('cd6530'))
    cylinder(x,y,z+h-.07,.048,.26,iron)
    ball(x,y,z+h+.19,.074,.074,.088,gold)
def round_tower(x,y,h):
    cylinder(x,y,0,.896,1,stone,.729,24)
    cylinder(x,y,.98,.733,h-1,dye(stone,.6),n=26)
    for j in range(round((h-1)/.22)):
        for i in range(12):
            a=(i+.5*(j%2))*pi/6
            with shift(x,y,1+j*.22,a):box(0,-.72,0,.377,.098,.208,vary(stone))
    for dy,rad in [(-.36,.827),(-.181,.895),(0,.936),(.526,.903)]:
        cylinder(x,y,h+dy,rad,.157,edge,n=24)
    cylinder(x,y,h,.869,.63,stone,n=24)
    for i in range(12):
        a=i*pi/6
        with shift(x,y,h,a):
            box(0,-.806,-.64,.142,.16,.31,stone)
            box(0,-.871,.134,.125,.03,.274,black)
            if i%2==0:slit(0,-.766,-1.32)
    conical(x,y,h+.659,1.005,1.07)
def castello():
    # High keep, four round turrets, gatehouse, drawbridge, stepped parapets.
    bricks(0,.74,0,3.44,3.08,5.228,'c9b192')
    battlements(0,.74,5.22,3.61,3.244)
    for i in range(9):
        for j in range(8):box((i-4)*.37,.74+(j-3.5)*.38,5.22,.359,.369,.036,vary("ba9976"))
    bricks(-.72,1.23,5.23,1.56,1.418,.901)
    roof(-.72,1.23,6.23,1.836,1.734,.687,.438)
    arch(-.752,.50,5.36,.435,.588)
    flag(-.72,1.23,6.78,.84)
    for x in [.28,.86]:
        barrel(x,.931,5.26)
        crate(x,1.55,5.26,.45)
    for x in [-1.22,-.7,.64,1.18]:
        arch(x,-.809,3.75,.29,.696)
    banner(0,-.928,4.93,.744,1.58)
    with shift(1.75,.74,0,pi/2):
        for i in [-.99,0,.99]:arch(i,0,3.33,.442,.991)
    for s in (-1,1):
        bricks(0,s*2.215,0,5.4,.492,2.41)
        battlements(0,s*2.215,2.41,5.39,.471,.33)
        bricks(s*2.568,0,0,.523,4.71,2.41)
        battlements(s*2.568,0,2.41,.517,4.71,.33)
        for t in (-1,1):round_tower(s*2.523,t*2.121,3.11 if t<0 else 3.91)
        banner(s*1.55,-2.531,2.32,.52,1.54)
    bricks(0,-2.165,0,2.44,1.48,3.385)
    battlements(0,-2.165,3.372,2.479,1.63,.343,.51)
    arch(0,-2.916,.122,1.211,2.127,True)
    for x in [-.981,.981]:
        ashlar(x,-2.928,0,2.91)
        slit(x,-3.04,1.74)
        line(x*.728,-3.021,1.883,x*.728,-3.328,.094,.036,iron)
    for j in range(6):box(0,-2.99-j*.067,.086-j*.016,1.476,.065,.061,wood)
    for j in range(3):slit((j-1)*.46,-2.927,2.56)
    for k in [-1,1]:
        line(k*.96,-3.08,1.23,k*.96,-3.23,1.7,.04,iron)
        cylinder(k*.96,-3.23,1.66,.092,.135,iron,.117)
        ball(k*.96,-3.23,1.88,.075,.075,.139,'ff9a10')
    with shift(2.96,0,0,pi/2):
        banner(0,0,2.36,.743,1.844)
        for x in (-1.07,1.07):slit(x,0,1.16)
    for x in (-2.539,2.469):ivy(x,-2.985,0,1.82,.143)

def tower():
    bricks(0,0,0,3.6,3.58,.597,'ba9371')
    bricks(0,0,.596,3.36,3.28,4.687)
    mould(0,0,.59,3.592,3.494)
    battlements(0,0,5.27,3.82,3.793,.472,.635)
    arch(-.175,-1.825,.194,1.071,1.77,True)
    mould(0,0,2.39,3.413,3.385,.129)
    for j in range(3):
        box(-.153,-2.38+.215*j,.065*j,1.73-.096*j,.253,.072,stone)
    for j in range(8):
        for k in range(8):box((j-3.5)*.42,(k-3.5)*.41,5.266,.413,.403,.038,vary('b59b75'))
    crate(-.961,.74,5.3)
    barrel(-.38,.891,5.3)
    barrel(-.727,.284,5.3)
    for x in (-1.611,1.611):
        ashlar(x,-1.559,.726,3.89)
        ashlar(x,1.579,.726,3.89)
    for x in (-.81,.81):
        arch(x,-1.66,3.31,.36,.893)
    with shift(1.713,0,0,pi/2):
        for x in (-.85,.85):
            slit(x,0,1.293)
            arch(x,0,3.43,.404,.762)
        banner(0,-.06,4.857,.77,2.273)
    flag(.123,.44,5.27,1.04)
    cypress(-2.123,-1.35,0,3.934)
    cypress(-2.036,-1.942,0,2.591)
    ivy(1.47,-1.795,0,4.19,.269)
    ivy(-1.28,-1.836,0,2.3,.11)
    for i in range(12):
        ball(r.uniform(1.881,2.144),r.uniform(-2,1.169),.126,.268,.314,.244,vary('5d7635'),7)
    barrel(-1.26,-2.063,0)

def field_png(path,field):
    # A linear, single-channel data texture. Never run through a display transform.
    h,w=field.shape
    def part(k,p):return struct.pack(">I",len(p))+k+p+struct.pack(">I",zlib.crc32(k+p))
    scan=b''.join(b'\x00'+row.tobytes() for row in np.clip(np.rint(field*255),0,255).astype('uint8'))
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+part(b'IHDR',struct.pack('>IIBBBBB',w,h,8,0,0,0,0))+
                     part(b'IDAT',zlib.compress(scan,8))+part(b'IEND',b''))

def maps(index,name,fw,fd,angle,size,mid,res):
    tree=BVHTree.FromPolygons(verts,faces)
    # Rays have exactly the same origin and axes as the orthographic camera.
    eye=Vector((0,-cos(TILT),sin(TILT)))
    up=Vector((0,sin(TILT),cos(TILT)))
    z=np.full((res,res),-1.,dtype=np.float32)
    steps=[((i+.5)/res-.5)*size for i in range(res)]
    for j in range(res):
        p=eye*24+up*(mid-steps[j])
        for i,x in enumerate(steps):
            p.x=x
            hit=tree.ray_cast(p,-eye)[0]
            if hit is not None:z[j,i]=max(0,hit.z/size)
    assert z.max()<1 and (z>0).sum()>.1*res**2
    # Extend edge depths into antialiased silhouette samples.
    for _ in range(3):
        z=np.where(z>=0,z,np.maximum.reduce([np.roll(z,k,a) for k in (-1,1) for a in (0,1)]))
    field_png(OUT/(name+"_height.png"),z)
    n=320
    # Project every arch, chimney and battlement onto the support plane.
    shade=np.zeros((n,n),dtype=np.float32)
    near=np.zeros_like(shade)
    for j in range(n):
        p=Vector((0,(.5-(j+.5)/n)*size*2+.18*size,.006))
        for i in range(n):
            p.x=((i+.5)/n-.5)*size*2+.19*size
            ray=tree.ray_cast(p,SUN)[0]
            if ray is not None:shade[j,i]=1
            hit=tree.ray_cast((p.x,p.y,-.125),(0,0,1))[0]
            if hit is not None:near[j,i]=max(0,1-hit.z/1.1)
    def blur(a,radius):
        for k in [0,1]*2:
            a=sum(np.roll(a,t,k) for t in range(-radius,radius+1))/(2*radius+1)
        return a
    field_png(OUT/(name+"_shade.png"),.56*blur(shade,2)+.53*blur(near,6)+.42*blur(near,1))
    (CACHE/(name+".json")).write_text(json.dumps([name,fw,fd,angle,size,mid,float(z.max())]))
    if all((CACHE/(n+".json")).exists() for n,*_ in DESIGNS):
        rows=[json.loads((CACHE/(n+".json")).read_text()) for n,*_ in DESIGNS]
        lines=['// Generated by tools/estates.py. Lengths are in the Blender model coordinate system.',
               'namespace Farwater;','internal readonly record struct Estate(string Name, float Width, float Depth, float Yaw, float Cell, float Lift, float Top)',
               '{','    public static readonly Estate[] Library = [']
        for n,x,y,a,s,m,h in rows:
            lines.append(f'        new("{n}",{x}f,{y}f,{math.radians(a):.8f}f,{s:.7f}f,{m:.7f}f,{h:.6f}f),')
        lines+=['    ];','}']
        if globals().get("CATALOG")=="Epochs":
            lines[0]='// Baked in Blender by tools/epochs.py. X and depth are the local plan dimensions.'
            lines[2]='internal static class Epochs'
        (ROOT/'src'/(globals().get('CATALOG','Estate')+'.cs')).write_text('\n'.join(lines)+'\n',encoding="utf8")

def awning(x,y,z,w,col=blue):
    for i in range(11):
        a=x-w*.5+i*w/11;b=a+w/11
        c=col if i%3 else 'ffe1a1'
        quad((a,y,z),(b,y,z),(b,y-.85,z-.33),(a,y-.85,z-.33),c)
        quad((a,y-.85,z-.33),(b,y-.85,z-.33),(b,y-.85,z-.481),(a,y-.85,z-.481),c)
        rod((a,y-.85,z-.473),(b,y-.85,z-.473),.048,c)
    for k in [-1,1]:cylinder(x+k*w*.49,y-.823,0,.034,z-.339,wood)
    box(x,y-.65,0,w*.93,.47,.53,wood)
    for h in [.02,.456]:box(x,y-.65,h,w*.973,.494,.084,'d2965a')
    for j in range(4):
        ix=x+(j-1.5)*w*.222
        box(ix,y-.669,.534,.211*w,.429,.07,oak)
        color=['d53219','f5b731','809a18','c63931'][j]
        for n in range(12):
            ball(ix+r.uniform(-.148,.148),y-.65+r.uniform(-.133,.133),r.uniform(.633,.757),.072,.065,.079,vary(color),5)
def railing(x,y,z,w):
    box(x,y-.24,z,w,.572,.096,stone)
    for j in range(12):cylinder(x+(j/11-.5)*w,y-.501,z+.08,.017,.411,iron)
    box(x,y-.51,z+.48,w+.044,.07,.055,dark)
    garland(x,y-.519,z+.259,w,.095,43)
def piazza():
    for k in range(3):
        x=(k-1)*2.475
        y=[.12,.464,.218][k]
        h=[3.712,5.283,4.68][k]
        with shift(x,y):
            box(0,0,0,2.465,3.013,h,['e39c66','ffdb94','dc895f'][k])
            bricks(0,0,0,2.475,3.042,.557)
            mould(0,0,1.796,2.477,3.077)
            mould(0,0,h-.19,2.491,3.114)
            roof(0,0,h+.14,2.69,3.49,.918,.37,['983c23','bd5329','923e26'][k])
            chimney(.496,.54,h+.55,1.184)
            for s in (-1,1):
                window(s*.531,-1.53,2.163,.515,1,['35584b','557165','40604b'][k],k==0)
                if k==1:window(s*.536,-1.53,3.865,.482,.948,'626e5f')
            if k!=0:railing(0,-1.56,2.006,1.906)
            if k==2:
                with shift(1.254,0,0,pi/2):
                    for j in [-.787,.533]:
                        window(j,0,2.26,.628,1,'587763',True)
                        window(j,0,3.594,.395,.651,'47605a')
                    arch(.122,0,.028,.961,1.506,True)
                ivy(1.137,-1.583,0,4.23,.111)
            if k!=1:
                arch(.06,-1.536,.069,1.404,1.46,True)
                awning(0,-1.635,1.694,2.029,'277c87' if k==0 else '9a3329')
            else:
                arch(0,-1.531,.083,.887,1.594,True)
                for s in (-1,1):barrel(s*.858,-1.847,0)
                banner(0,-1.77,5.155,.347,.983)
                mould(0,0,3.427,2.487,3.049,.073)
                ivy(-1.118,-1.616,0,3.85,.114)
    crate(-.526,-1.802,0,.486)
def exchange():
    box(0,.51,0,6.374,3.409,3.38,'e6b782')
    bricks(0,.51,0,6.401,3.452,.687)
    mould(0,.51,1.928,6.448,3.578)
    mould(0,.51,3.214,6.518,3.601)
    roof(0,.51,3.575,6.899,3.922,1.215,.243)
    chimney(2.264,.523,4.014,1.174)
    for x in [-.414,.913,2.264]:
        arch(x,-1.224,.078,1.016,1.599,True)
        arch(x,-1.232,2.205,.53,.875)
    awning(.954,-1.364,1.934,3.903)
    with shift(3.209,.53,0,pi/2):
        arch(.255,0,.1,1.107,1.633,True)
        for u in [-.72,.684]:window(u,0,2.209,.537,.794,'76513a',True)
        crate(-.836,-.312,0)
    bricks(-2.193,-.941,0,2.243,2.166,4.643,'d8b98e')
    for h in [2.692,4.351]:mould(-2.193,-.941,h,2.399,2.264,.192)
    for k in [-1,1]:
        for j in [-1,1]:
            box(-2.193+k*.784,-.941+j*.702,4.604,.213,.214,1.14,edge)
    cylinder(-2.193,-.941,4.819,.339,.576,'ad7731',.166)
    cylinder(-2.193,-.941,4.761,.39,.112,gold,.34)
    box(-2.193,-.941,5.697,2.136,2.017,.183,edge)
    roof(-2.193,-.941,6.014,2.379,2.247,.81,.49)
    flag(-2.193,-.941,6.961,.78)
    arch(-2.193,-2.042,.096,1.261,2.148,True)
    banner(-2.193,-2.102,4.233,.871,1.277)
    for k in (-1,1):ashlar(-2.193+k,-2.044,.079,4.19)
    for j in [2.06,2.548]:barrel(j,-2.176,0)
    crate(3.159,-1.823,0)
    ivy(3.15,-1.208,0,3.126)
    cypress(-3.397,.973,0,3.035)
def basilica():
    # Central nave, lower aisles and a ribbed verdigris cupola.
    verd='498379'
    box(-.33,-.168,0,3.122,5.59,3.494,'eddbbf')
    mesh([(-2.07,-3.141,3.566),(1.41,-3.141,3.566),(-.33,-3.141,4.62)],[(0,1,2)],'eddbbf')
    roof(-.33,-.168,3.677,3.644,5.927,1.03,.005)
    for s in [-1,1]:
        a=-.33+s*1.86
        box(a,0,0,1.376,5.56,2.203,'e3c49a')
        mould(a,0,.49,1.401,5.663)
        roof(a,0,2.366,1.737,5.659,.617,.051)
        arch(a,-2.81,.807,.436,1.013)
    for y in (-2.321,-1.157,.007,1.171,2.335):
        with shift(2.225,y,0,pi/2):
            arch(0,0,.767,.457,1.128,False,'ba7453')
            ashlar(.579,0,0,2.236,.161)
    for j in range(5):
        box(-.33,-3.523+j*.122,j*.077,2.42-.148*j,.302,.09,stone)
    arch(-.33,-2.993,.364,1.103,1.743,True)
    for k in [-1,1]:
        for j in range(2):
            x=-.33+k*(.787+j*.213)
            cylinder(x,-3.094,.29,.076,1.827,edge)
            box(x,-3.103,2.059,.189,.226,.116,stone)
        line(-.33,-3.077,2.53,-.33+k*1.154,-3.077,2.105,.088,'a25634')
        line(-.33,-3.166,4.586,-.33+k*1.827,-3.166,3.519,.087,edge)
        ashlar(-.33+1.492*k,-2.951,.02,3.622,.19)
    with shift(-.33,-3.038,3.16):
        for (rad,off,c) in [(.603,0,stone),(.53,-.045,edge),(.465,-.094,glass)]:
            rod((0,off,0),(0,off-.081,0),rad,c,n=32)
        for i in range(14):
            a=i*pi/7
            line(0,-.189,0,cos(a)*.478,-.189,sin(a)*.478,.027,edge)
        rod((0,-.2,0),(0,-.25,0),.113,gold)
    x=-.374;y=1.332
    cylinder(x,y,3.197,1.523,1.766,stone,n=24)
    for k in range(12):
        with shift(x,y,0,k*pi/6):
            arch(0,-1.537,4.021,.324,.712)
    for j in range(10):
        a=j*pi/20;b=a+pi/20
        cylinder(x,y,4.878+1.45*sin(a),1.565*cos(a),1.45*(sin(b)-sin(a)),vary(verd,.068),1.565*cos(b),32)
        for k in range(16):
            def v(t):return (x+1.574*cos(t)*cos(k*pi/8),y+1.574*cos(t)*sin(k*pi/8),4.878+1.46*sin(t))
            rod(v(a),v(b),.033,'90ac91')
    cylinder(x,y,4.846,1.621,.139,edge,n=32)
    cylinder(x,y,6.253,.314,.56,edge)
    ball(x,y,6.745,.369,.369,.342,verd,16)
    cylinder(x,y,6.98,.045,.32,gold)
    ball(x,y,7.324,.097,.097,.117,gold)
    bricks(2.017,-1.815,0,1.492,1.537,5.095,'e4c39b')
    for z in (1.865,3.689,5.053):mould(2.017,-1.815,z,1.647,1.691,.155)
    for a in [0,pi/2]:
        with shift(2.017,-1.815,0,a):
            for u in [-.33,.33]:arch(u,-.814,4.13,.372,.764)
            arch(0,-.801,2.394,.473,.947)
    conical(2.017,-1.815,5.191,.998,1.413)
    for x,y in [(-2.437,-3.125),(1.236,-3.041)]:
        cypress(x,y,0,1.938)
        garland(x,y-.299,.259,.794,.222,66)

def mill():
    cylinder(-.741,.31,0,1.724,4.679,'edd1a2',1.206,29)
    for k in range(5):cylinder(-.741,.31,k*.17,1.746-k*.016,.162,vary(stone),1.742-k*.016,31)
    cylinder(-.741,.31,4.452,1.341,.225,wood)
    cylinder(-.741,.31,4.327,1.302,.097,oak)
    conical(-.741,.31,4.638,1.563,1.346)
    arch(-.741,-1.414,.079,.862,1.678,True)
    for k in [-.47,.88,1.63]:
        with shift(-.741,.31,0,k):
            arch(0,-1.522,1.923,.339,.698,False,'945132')
            slit(0,-1.363,3.42)
    x=-.74;y=-1.29;z=4.382
    rod((x,.031,z),(x,y-.31,z),.201,dark)
    for k in range(4):
        a=k*pi*.5+.72
        def v(u,t,b=0):return (x+u*cos(a)-t*sin(a),y+b,z+u*sin(a)+t*cos(a))
        rod(v(0,0),v(3.412,0),.086,oak,.064)
        for j in range(9):
            u=1+j*.272
            if j<8:
                quad(v(u,.02),v(u+.277,.02),v(u+.277,.746),v(u,.746),vary('f9e7b5',.077))
            rod(v(u,-.095,-.04),v(u,.833,-.04),.023,wood)
        for i in [.384,.761]:
            rod(v(.956,i,-.059),v(3.324,i,-.059),.024,wood)
    rod((x,y-.13,z),(x,y-.324,z),.264,wood)
    rod((x,y-.31,z),(x,y-.383,z),.138,iron)
    box(1.874,.751,0,2.506,2.793,1.964,'d09a5a')
    bricks(1.874,.751,0,2.539,2.831,.59)
    roof(1.874,.751,2.07,3,3.478,.962,.142)
    window(2.169,-.673,.789,.676,.883,'65765d',True)
    with shift(3.174,.73,0,pi/2):arch(0,0,.032,.923,1.653,True)
    for x,y,z in [(1.691,-1.197,0),(2.691,-1.198,0),(2.191,-1.134,.759)]:
        rod((x,y-.471,z+.47),(x,y+.484,z+.47),.465,vary('e7b85d'),n=24)
        for a in [-.296,.306]:rod((x,y+a,z+.47),(x,y+a+.039,z+.47),.473,wood,n=24)
        for j in range(3):rod((x,y-.469-j*.014,z+.47),(x,y-.488-j*.014,z+.47),.371-.123*j,vary('dba449'),n=26)
    for j in range(6):box(3.367-.764*j,-2.261,0,.117,.117,.793,vary(wood))
    for h in [.233,.56]:box(1.441,-2.257,h,3.964,.085,.087,wood)
    ivy(-1.726,-1.19,0,1.534)
    cypress(-2.851,.676,0,2.674)
    for y in [-1.303,-.781]:barrel(-2.212,y,0)

def sandbags(x,y,n,a=0,h=3):
    with shift(x,y,0,a):
        for j in range(h):
            for i in range(n-j%2):
                ball((i+.5*(1-n+j%2))*.562,r.uniform(-.014,.014),.127+j*.18,.317,.197,.135,vary('b59b62'),8)
def camp():
    for x,y,w,d,h in [(-2.048,.383,2.064,3.294,2.273),(.869,.733,3.066,3.128,2.692)]:
        with shift(x,y):
            col='86834f' if x>0 else '807348'
            box(0,0,0,w*.923,d,1.458,col)
            for k in [-1,1]:
                a=k*w*.537
                quad((0,-d*.565,h),(0,d*.565,h),(a,d*.565,1.323),(a,-d*.565,1.323),vary(col,.08))
                mesh([(0,-d*.501,h),(a,-d*.501,1.32),(0,-d*.501,1.32)],[(0,1,2)],col)
                for j in range(6):
                    b=d*(j/5-.5)
                    rod((0,b,h+.022),(a,b,1.331),.027,'afa369')
                    cylinder(a,b,0,.029,1.323,wood)
                    if j in [0,5]:rod((a,b,1.321),(a*1.211,b+.25*(j/5-.5),0),.017,stone)
                line(a,-d*.561,1.348,a,d*.57,1.348,.055,oak)
                box(.5*a,-d/2-.082,0,.114,.106,1.29,wood)
            box(0,-d/2-.048,0,w*.432,.067,1.37,black)
            box(0,-d/2-.114,1.315,w*.553,.17,.131,oak)
            line(0,-d*.603,h,0,d*.605,h,.054,wood)
            if x>0:
                quad((-.97,-1.655,1.53),(.97,-1.655,1.53),(.97,-2.731,1.265),(-.97,-2.731,1.265),'a58b58')
                for i in [-1,1]:cylinder(i*.965,-2.73,0,.036,1.26,oak)
                box(0,-2.131,0,1.14,.497,.59,wood)
                box(.003,-2.131,.59,1.243,.511,.054,cream)
    for j in range(5):
        cylinder(-.689,.994,j*.927,.048,.977,iron)
        for k in [1,-1]:
            line(-.689,.994,j*.927,-.689+.327*k,.994,(j+1)*.927,.024,iron)
            line(-.689+.327*k,.994,j*.927,-.689+.327*k,.994,(j+1)*.927,.026,iron)
            line(-.689+.327*k,.994,j*.927,-.689,.994,j*.927,.023,iron)
        if j>2:line(-1.399,.994,j*.927+.072,.041,.994,j*.927+.072,.035,iron)
    flag(-.689,.994,4.593,.946)
    for j in [-2.8,-2.201,-1.601]:crate(j,-1.809,0)
    crate(-2.371,-1.825,.472)
    for j in [0,.54,1.08]:barrel(2.875,-1.682+j,0)
    sandbags(-1.96,-2.461,5);sandbags(2.061,-2.382,4)
    sandbags(3.31,-.287,7,pi/2)
    for j in range(4):crate(2.873,.228+j*.557,0)
    cylinder(-1.225,-2.391,0,.07,1.842,iron)
    for j in range(7):
        box(-1.218+.33*j,-2.391,1.125,.335,.117,.178,'f1d5a6' if j%2 else blue)
def battery():
    concrete='958777'
    cylinder(0,0,0,2.751,1.094,concrete,2.673,12)
    cylinder(0,0,.973,2.691,.143,stone,n=12)
    for j in range(12):
        with shift(0,0,0,pi*j/6):
            if j!=0:
                box(0,-2.41,1.07,1.289,.398,.678,vary(concrete))
                box(0,-2.41,1.723,1.32,.452,.128,stone)
            box(0,-2.661,.534,.63,.095,.183,black)
            if j%3==0 and j!=0:box(0,-2.679,.339,1.,.149,.179,blue)
            if j!=0:box(.666,-2.532,0,.222,.484,1.101,vary(concrete))
    box(0,-2.762,.028,.977,.081,1.076,iron)
    for h in range(5):box(0,-2.81,h*.223,1,.081,.046,concrete)
    cylinder(0,0,1.094,1.178,.361,'4c5242')
    with shift(0,-.033,1.448,-.981):
        box(0,0,0,1.688,1.811,.559,'656d52')
        for k in [-1,1]:
            box(k*.586,0,.417,.317,1.572,.864,'777555')
            box(k*.586,0,1.282,.347,1.601,.111,blue)
            for a,b,rad,c in [(0,.365,.223,'585041'),(.335,1.615,.16,'636449'),(1.609,3.498,.097,iron),(3.447,3.792,.144,'444239')]:
                def muzzle(f):return (k*.374,-f,.842+f*.673)
                rod(muzzle(a),muzzle(b),rad,c,n=12)
            rod(muzzle(3.792),muzzle(3.805),.104,black)
        box(0,.731,.36,.682,.381,.891,iron)
    for i in range(6):crate(2.956,-1.66+.62*i,0,.597)
    for i in range(3):crate(2.956,-1.301+.629*i,.497)
    sandbags(1.997,-2.414,4)
    sandbags(-2.071,-2.066,5,.0,4)
    flag(-1.772,1.598,1.149,1.43)

def loggia():
    # Council hall with open lower arcade, bell tower and a gilt clock face.
    box(-.53,.658,0,5.943,2.838,3.832,'deb786')
    bricks(-.53,.658,0,5.964,2.842,.61)
    for k in range(4):
        x=-2.699+1.439*k
        arch(x,-.814,.17,.805,1.564,k in (0,3))
        arch(x,-1.635,2.464,.783,1.015)
    box(-.53,-1.121,1.994,5.965,1.048,1.887,'d79055')
    mould(-.53,.228,1.907,6.057,3.889)
    mould(-.53,.228,3.755,6.057,3.889)
    for j in range(3):
        box(-.53,-1.004-j*.188,.127-j*.064,6.067,1.611,.077,stone)
    for k in range(5):
        x=-3.417+k*1.439
        cylinder(x,-1.56,.211,.116,1.719,stone,.091,12)
        for z in [.176,1.643,1.801]:box(x,-1.56,z,.31,.313,.144,edge)
        if k==4:continue
        for j in range(14):
            a=pi*j/14;b=pi*(j+1)/14
            def v(u,rad,y):return(x+.72+rad*cos(u),y,1.326+rad*sin(u))
            quad(v(a,.612,-1.719),v(b,.612,-1.719),v(b,.757,-1.719),v(a,.757,-1.719),vary(edge))
            quad(v(a,.612,-1.719),v(a,.612,-1.382),v(b,.612,-1.382),v(b,.612,-1.719),stone)
    roof(-.53,.228,4.063,6.463,4.201,1.202,.244,'884128')
    banner(-.522,-1.824,3.55,.516,1.596)
    with shift(2.608,-.03):
        bricks(0,0,0,1.998,3.263,5.153,'cf975b')
        mould(0,0,.421,2.12,3.338)
        mould(0,0,2.104,2.12,3.338)
        mould(0,0,5.058,2.12,3.338)
        arch(0,-1.687,.13,.937,1.802,True)
        for s in (-1,1):ashlar(.891*s,-1.643,.07,5.053,.181)
        for rad,off,c in [(.857,.02,stone),(.734,.095,edge),(.651,.159,'244354')]:
            rod((0,-1.668-off,3.688),(0,-1.793-off,3.688),rad,c,n=40)
        for j in range(12):
            a=2*pi*j/12
            line(cos(a)*.49,-1.987,3.688+sin(a)*.49,cos(a)*.591,-1.987,3.688+sin(a)*.591,.033,gold)
        for x,h in [(-.235,.182),(.205,.424)]:line(0,-2.023,3.688,x,-2.023,3.688+h,.045,gold)
        with shift(1.055,0,0,pi/2):
            for z in [1.144,3.351]:
                for x in [-.731,.731]:arch(x,0,z,.431,1.12)
        for x in (-.677,.677):
            for y in (-.923,.923):cylinder(x,y,5.168,.138,1.141,edge)
        for y in [-.771,.651]:
            cylinder(0,y,5.487,.338,.564,'a76e26',.19)
            cylinder(0,y,6.025,.072,.421,iron)
        roof(0,0,6.367,2.343,3.145,.896,.42,'367769')
        flag(0,0,7.181,.751)
    ivy(-3.349,-1.687,.031,3.246,.113)
    for u in [-2.764,-2.24]:barrel(u,-1.981,.074)

def locanda():
    # A coaching inn with a grape arbour, wine casks and shuttered rooms.
    box(-.692,.614,0,5.591,3.37,3.429,'dcb878')
    bricks(-.692,.614,0,5.638,3.421,.66)
    mould(-.692,.614,3.25,5.73,3.467)
    for i in range(4):
        x=-2.715+i*1.316
        arch(x,-1.109,.132,.765,1.571,True)
        window(x,-1.116,2.099,.64,.91,'3a6054',i%2==0)
    for z in [1.887,3.304]:
        box(-.692,-1.147,z,5.793,.158,.134,oak)
    roof(-.692,.614,3.607,6.13,3.86,1.379,.089,'763626')
    for x in [-2.655,.052]:chimney(x,.814,4.537,1.083)
    for k in range(5):
        x=-3.351+1.18*k
        cylinder(x,-2.189,0,.07,2.004,oak)
        box(x,-1.66,1.987,.16,1.554,.131,wood)
        line(x,-2.189,1.309,x+.408,-2.189,1.868,.056,wood)
    box(-.966,-2.189,1.818,5.314,.118,.169,oak)
    for k in range(5):
        box(-.966,-1.245-k*.234,2.075,5.254,.092,.089,wood)
        garland(-.966,-1.245-k*.234,2.203,5.18,.207,356,True)
    garland(-.966,-2.295,1.989,5.136,.244,292,True)
    for x in [-2.797,-2.153,-1.586]:barrel(x,-1.889,.013,.269,.732)
    with shift(2.381,-.415):
        box(0,0,0,2.325,3.407,4.331,'e4c29b')
        bricks(0,0,0,2.366,3.452,.663)
        arch(0,-1.784,.104,1.021,1.778,True)
        for x in [-.49,.49]:window(x,-1.747,2.558,.577,1.061,'59736b')
        railing(0,-1.789,2.327,2.041)
        for j in [-1,1]:ashlar(j*1.103,-1.743,0,4.25,.185)
        with shift(1.195,0,0,pi/2):
            for x in [-.731,.731]:
                window(x,0,2.497,.67,1.197,'515d43',True)
                window(x,0,.781,.652,.779,'515d43')
        mould(0,0,4.195,2.487,3.544)
        roof(0,0,4.542,2.889,3.803,1.182,.29,'89361d')
        ivy(1.176,-1.859,.023,3.902,.15)
    cypress(-3.467,-1.204,0,3.226)

def build(index, samples, resolution):
    global local,verts,colors,faces
    start=time.time()
    name,fw,fd,angle=DESIGNS[index]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    verts=[];faces=[];colors=[]
    local=Matrix.Rotation(-math.radians(angle),4,'Z')
    r.seed(741+index)
    globals()[name]()
    scene=bpy.context.scene
    data=bpy.data.meshes.new(name)
    data.from_pydata(verts,[],faces)
    data.update()
    pigment=data.color_attributes.new(name="Paint",type="FLOAT_COLOR",domain="CORNER")
    fc=np.asarray([(*v,1.) for v in colors],dtype=np.float32)
    pigment.data.foreach_set("color",np.repeat(fc,[len(f) for f in faces],axis=0).ravel())
    building=bpy.data.objects.new(name,data)
    scene.collection.objects.link(building)
    material=bpy.data.materials.new('Painted stone, terracotta and timber')
    nodes=material.node_tree.nodes; link=material.node_tree.links.new
    shader=nodes.get('Principled BSDF')
    shader.inputs['Roughness'].default_value=.84
    shader.inputs['Specular IOR Level'].default_value=.19
    paint=nodes.new('ShaderNodeVertexColor')
    paint.layer_name='Paint'
    geo=nodes.new('ShaderNodeNewGeometry')
    noise=nodes.new('ShaderNodeTexNoise')
    noise.inputs['Scale'].default_value=5.8
    noise.inputs['Detail'].default_value=5
    noise.inputs['Roughness'].default_value=.69
    link(geo.outputs['Position'],noise.inputs['Vector'])
    mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
    mul=nodes.new('ShaderNodeMath');mul.operation='MULTIPLY';mul.inputs[1].default_value=1.88
    link(noise.outputs['Fac'],mul.inputs[0])
    link(paint.outputs['Color'],mix.inputs[1])
    link(mul.outputs[0],mix.inputs[2])
    link(mix.outputs[0],shader.inputs['Base Color'])
    bump=nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value=.39;bump.inputs['Distance'].default_value=.03
    link(noise.outputs['Fac'],bump.inputs['Height'])
    link(bump.outputs[0],shader.inputs['Normal'])
    data.materials.append(material)
    sky=bpy.data.worlds.new("Skylight")
    bg=sky.node_tree.nodes.get('Background')
    bg.inputs[0].default_value=(.62,.747,1.,1)
    bg.inputs[1].default_value=.88
    scene.world=sky
    sun=bpy.data.lights.new("Afternoon",type='SUN')
    sun.energy=4.35;sun.angle=.092;sun.color=(1,.841,.655)
    lamp=bpy.data.objects.new("Afternoon",sun);scene.collection.objects.link(lamp)
    lamp.location=SUN*11
    lamp.rotation_euler=SUN.to_track_quat('Z','Y').to_euler()
    if globals().get("finish_material"):
        finish_material(material,bg,sun)
    # Camera-invisible bounce plane supplies occlusion at the foot of the walls.
    floor=bpy.data.meshes.new("Ground")
    floor.from_pydata([(-13,-13,-.016),(13,-13,-.016),(13,13,-.016),(-13,13,-.016)],[],[(0,1,2,3)])
    plane=bpy.data.objects.new("Ground",floor);scene.collection.objects.link(plane);plane.visible_camera=False
    dirt=bpy.data.materials.new("Earth");dirt.diffuse_color=(.27,.187,.103,1)
    floor.materials.append(dirt)
    cam_data=bpy.data.cameras.new("Aurelia")
    cam_data.type='ORTHO'
    cp=np.array(verts)
    vs=cp[:,1]*sin(TILT)+cp[:,2]*cos(TILT)
    size=max(9.2,max(abs(cp[:,0]))*2.09,(vs.max()-vs.min())*1.061,cp[:,2].max()*1.02)
    mid=(vs.max()+vs.min())*.5
    if samples==0:
        maps(index,name,fw,fd,angle,size,mid,resolution)
        return
    cam_data.ortho_scale=size
    cam=bpy.data.objects.new('Aurelia',cam_data);scene.collection.objects.link(cam)
    cam.location=(0,-cos(TILT)*24+mid*sin(TILT),sin(TILT)*24+mid*cos(TILT))
    cam.rotation_euler=(pi/2-TILT,0,0); scene.camera=cam
    scene.render.engine='CYCLES'
    scene.cycles.device='CPU'; scene.cycles.samples=samples
    scene.cycles.use_denoising=True
    scene.cycles.max_bounces=2;scene.cycles.diffuse_bounces=1
    scene.cycles.use_adaptive_sampling=True
    scene.cycles.adaptive_threshold=.047
    scene.render.film_transparent=True
    scene.render.resolution_percentage=100
    scene.render.resolution_x=scene.render.resolution_y=resolution
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGBA'
    scene.view_settings.view_transform='AgX'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.view_settings.exposure=.02
    scene.render.filepath=str(OUT/(name+".png"))
    print("MODEL",name,len(verts),len(faces),size,mid,flush=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(MODELS/(name+".blend")),compress=True)
    bpy.ops.render.render(write_still=True)
    maps(index,name,fw,fd,angle,size,mid,resolution)
    print("FINISHED",name,round(time.time()-start,2),flush=True)

if __name__=="__main__":
    args=sys.argv[sys.argv.index('--')+1:]
    for i in map(int,args[0].split(',')):
        build(i,int(args[1]),int(args[2]))
