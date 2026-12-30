"""Three original waterfronts. The ground plan uses metres in map units, Z up.
Run with Python to write the lighting inputs or with Blender to save editable scenes too.
"""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from quay import *
import quay as q
import json
from math import radians
from blueprints import Catalog

catalog=Catalog()
capital=False
blueprints=[]

ANGLE=-.71
cache=ROOT/'build'/'cities-cache'
models=ROOT/'build'/'cities-models'
cache.mkdir(exist_ok=True,parents=True)
models.mkdir(exist_ok=True,parents=True)
# Material numbers are shared by masonry.gdshader.
ashlar=paint('c69e74')
ivory=paint('f5e3bb')
cut=paint('dfc5a0')
basalt=paint('817065')
travertine=paint('dec9aa')
cream=paint('e4d8bf',12)
porcelain=paint('efe5cd',12)
gold=paint('dfaa50',10)
bronze=paint('a2753a',10)
azure=paint('24849a',15)
turq=paint('41bdba',15)
navy=paint('113d52',15)
verdigris=paint('78a799',2)
lead=paint('454c50',2)
slate=paint('474943',9)
roofred=paint('bb643c',6)
chestnut=paint('74402b',4)
teak=paint('ab733e',4)
wood=paint('553321',4)
redbrick=paint('a34d34',5)
umber=paint('352923',3)
blackhole=paint('171b1c',3)
pane=paint('28404b',1)
waterglass=paint('366e75',1)
linen=paint('f4e7c4',7)
berry=paint('b4392b',7)
saffron=paint('f7bc4f',7)
canvas=paint('eddfb3',16)
cement=paint('bfb6a2',12)
flags=[paint('19a8ac',11),paint('214485',11),paint('c03828',11)]
pave=paint('b5ab91',14)

def block(x,y,w,d,h,c=ashlar):
    slab(x,y,0,w,d,h,c,.43)
def frame(x,y,z,w,d,h,c):
    slab(x,y,z,w,d,h,c,min(.26,h*.19))
def basecourse(w,d,z,h,c=cut):
    slab(0,0,z,w+3,d+3,h,c,.5,1)
    slab(0,0,z+h-.42,w+4,d+4,.87,ivory,.16)
def stairs(w,depth,n,h):
    for i in range(n):
        frame(0,(i+.5)*depth/n,.012,w+1.19*i,depth/n+.17,h*(1-i/n),travertine)
    for k in [-1,1]:
        for j in range(3):
            frame(k*(w*.5+2.5),depth*(j+.5)/3,0,4.6,depth/3,h*(1-j/3)+2.63,cut)
def pennant(x,y,z,h,wide=10):
    bar((x,y,z),(x,y,z+h),.34,iron)
    drum(x,y,z+h,.74,1.61,gold,7,.18)
    for i in range(5):
        def p(j,k):
            return (x+j*wide*.2,y+.82*sin(j*1.48),z+h-1-k*wide*.52+.48*sin(j*2))
        face(flags[era],p(i,0),p(i+1,0),p(i+1,1),p(i,1))
    slab(x+.68,y,z+h-wide*.52-1,1.26,.33,wide*.52,linen)
def arch(x,z,w,h,edge=ivory,fill=blackhole,door=False):
    r=w*.5
    top=z+h-r
    t=max(.69,min(2.6,w*.129))
    c=chestnut if door else fill
    slab(x,.44,z,w,.92,h-r,c)
    for s in [-1,1]:
        frame(x+s*(r+t*.5),.98,z,t,1.91,h-r+.17,edge)
        frame(x+s*(r+t*.5),1.21,top-1.13,t*1.6,2.71,1.48,edge)
    def p(i,rad,y):return (x+cos(pi*i/10)*rad,y,top+sin(pi*i/10)*rad)
    for j in range(10):
        face(c,(x,.92,top),p(j,.01+r,.92),p(j+1,.01+r,.92))
        face(fade(edge,1+(j%2)*.08),p(j,r,1.94),p(j+1,r,1.94),p(j+1,r+t,1.94),p(j,r+t,1.94))
        face(base,p(j,r,1.94),p(j,r,.84),p(j+1,r,.84),p(j+1,r,1.94))
    frame(x,1.48,z+h-.41,t*1.42,1.54,t*1.82,edge)
    frame(x,.96,z-.83,w+t*2.7,2.5,1.15,edge)
    if door:
        for u in [-.25,.25]:
            frame(x+u*w,1.23,z,w*.462,.73,h-r,teak)
            for frac in (.23,.8):
                frame(x+u*w,1.73,z+(h-r)*frac,w*.46,.39,.91,iron)
            drum(x+u*w*.33,1.86,z+h*.39,.69,1.4,bronze,6)
    elif w>6:
        slab(x,1.22,z,.59,.74,h,bronze)
        slab(x,1.32,top-.42,w,.62,.63,bronze)
def col(x,y,z,h,r=2.27):
    slab(x,y,z,3*r,3*r,1.81,travertine,.29)
    drum(x,y,z+1.8,r*1.24,1.36,ivory,8,r)
    drum(x,y,z+2.84,r,h-5.17,cream,9,r*.811)
    drum(x,y,z+h-2.45,r*1.04,1.52,ivory,8,r*1.33)
    slab(x,y,z+h-1.17,r*2.95,2.95*r,1.32,ivory,.19)
def hip(w,d,z,h,color,cap=.53):
    a=w/2+2;b=d/2+2;m=w*.5*cap
    corners=[(-a,-b,z),(a,-b,z),(a,b,z),(-a,b,z)]
    ridge=[(-m,0,z+h),(m,0,z+h),(m,0,z+h),(-m,0,z+h)]
    for i in range(4):
        tri=[corners[i-1],corners[i],ridge[i]]
        if ridge[i-1]!=ridge[i]:tri.append(ridge[i-1])
        face(color,*tri)
        beam(corners[i],ridge[i],1.35,fade(color,1.3))
    slab(0,0,z-.96,w+4,d+4,1.2,wood,.29)
    if m>0:slab(0,0,z+h-.51,2*m+1,1.76,1.64,fade(color,1.32),.33)
def gable(w,d,z,h,c,edge=ivory):
    for k in [-1,1]:
        with at(a=0 if k==1 else pi):
            a=(-w/2-1,d/2+2,z);b=(w/2+1,d/2+2,z);v=(0,d/2+2,z+h)
            face(edge,a,v,b)
            beam(a,v,2.19,edge);beam(b,v,2.19,edge)
            slab(0,d/2+1,z-1.36,w+4,3,2.55,edge,.36)
            face(c,v,a,(a[0],-a[1],z),(0,-a[1],z+h))
            slab(-w/2-1,0,z-1.1,1.53,d+5,1.97,edge)
            if h>9:pipe((0,d/2+2,z+h*.42),(0,d/2+2.68,z+h*.42),min(4,h*.178),lead,12)
    beam((0,-d*.5-2,z+h),(0,d*.5+2,z+h),1.68,edge)
def deck(w,d,z):
    basecourse(w,d,z,2.7,ivory)
    frame(0,0,z+2.78,w-1,d-1,.77,old)
    curb(0,0,z+3.32,w+3,d+3,1.87,2.39,cut)
def dome(x,y,z,r,color,fluted=False):
    n=28 if r>15 else 14
    def ring(t):
        return [(x+r*cos(t)*cos(tau*j/n),y+r*cos(t)*sin(tau*j/n),z+1.1*r*sin(t)) for j in range(n)]
    drum(x,y,z-.39,r*1.09,1.53,ivory,n)
    drum(x,y,z+.94,r*1.037,1.02,gold,n)
    oldring=ring(0)
    for i in range(1,10):
        newring=ring(1.553*i/9)
        for j in range(n):
            c=fade(color,1+.11*(j%2))
            face(c,oldring[j-1],oldring[j],newring[j],newring[j-1])
            if fluted and j%2==0:
                bar(oldring[j],newring[j],.54,gold if j%4==0 else fade(color,1.63))
        oldring=newring
    drum(x,y,z+r*1.079,r*.151,r*.16,gold,10,r*.079)
    drum(x,y,z+r*1.23,r*.058,r*.258,gold,9,.13)
def facade(w,d,z,h,c,style=0,entrance=True):
    slab(0,0,z,w,d,h,c,.35,1.22)
    for j in range(4):
        l,b=(w,d) if j%2==0 else (d,w)
        with at(a=j*pi/2),at(0,b/2):
            for k in [-1,1]:
                frame((l/2-1.18)*k,0,z,2.86,2.52,h,cut if style==0 else cream)
            num=max(1,round(l/16))
            if entrance and j==0 and num%2==0:num-=1
            for i in range(num):
                a=((i+.5)/num-.5)*(l-4)
                gate=entrance and j==0 and i==num//2
                ww=min(10,(l-4)/num*.6)
                if gate:arch(a,z+.42,min(ww*1.32,(l-4)/num*.8),h*.79,ivory,door=True)
                elif style==0:
                    arch(a,z+h*.234,ww,h*.55,cut,pane)
                else:
                    window(a,z+h*.23,ww*.93,h*.57,2 if ww>5 else 1)
                    slab(a,1.06,z+h*.52,ww,.49,.53,cream)
                    for s in (-1,1):
                        slab(a+s*ww*.54,.63,z+h*.23,.89,1.14,h*.58,cream)
    frame(0,0,z+h-2.81,w+1.64,d+1.64,1.56,band)
    slab(0,0,z+h-1.13,w+3,d+3,1.31,ivory,.14)
def sentry(x,y,z,r,h):
    with at(x,y,z):
        drum(0,0,0,r*1.21,4,basalt,12,r*1.09)
        drum(0,0,4,r,h-16,cut,12,r*.87)
        for atz in (h*.27,h-18,h-12):drum(0,0,atz,r*1.07,1.49,azure,12)
        drum(0,0,h-12,r*1.28,2.87,ivory,12)
        drum(0,0,h-9.14,r*1.12,8.74,navy,12)
        for i in range(8):
            a=tau*i/8;drum(cos(a)*r*1.12,sin(a)*r*1.12,h-9.44,r*.127,9.68,ivory,6)
        drum(0,0,h-1,r*1.3,1.57,cut,12)
        dome(0,0,h,r*1.18,azure)

def citadel():
    basecourse(163,112,0,6,basalt)
    basecourse(154,106,6,4,cut)
    facade(114,82,10,38,ashlar)
    deck(114,82,48)
    for k in (-1,1):
        with at(63*k,2):
            facade(34,92,10,31,travertine)
            deck(34,92,41)
            for p in [-23,16]:dome(0,p,45,13,cream)
        sentry(75*k,-48,8,8.61,100)
        sentry(74*k,51,8,8,70)
        for i in range(5):col(k*44,i*15-29,51,19,1.62)
        frame(k*44,0,70,6.3,69,2.7,cut)
        for i in range(3):dome(k*44,20*i-20,72,5.9,ivory)
    with at(0,47):
        slab(0,0,10,44,16,53,cut,1)
        with at(0,8):
            arch(0,10.18,24,42,azure,door=True)
            for s in [-1,1]:
                col(s*17,1.77,10,49,2.5)
            frame(0,0,56.33,45,4,2.8,azure)
        deck(44,16,63)
        with at(0,9):stairs(31,23,7,10)
    drum(0,-4,50,34,6,ivory,24)
    drum(0,-4,56,31,18,navy,28)
    for i in range(22):
        with at(0,-4,a=tau*i/22),at(0,30.47):
            slab(0,.43,56,1.26,1.58,17,ivory)
            slab(4.36,1.14,59,3.41,.62,10.53,turq)
            slab(4.36,1.49,60,1.94,.21,8,ink)
    drum(0,-4,73,33,4,cut,28)
    dome(0,-4,77,32.55,azure,True)
    pennant(-71,5,45,34,17)
def capitol():
    basecourse(169,94,0,6,old)
    basecourse(165,89,6,4,porcelain)
    standing=porcelain
    facade(152,78,10,37,cream,1)
    for s in (-1,1):
        with at(54*s,0):
            for j in range(5):
                for t in [-1,1]:col(j*9-18,42*t,9,40)
            slab(0,0,49,47,93,2,standing)
            hip(46,91,51,11,verdigris,.4)
    with at(0,6):
        deck(66,92,47)
        for i in range(8):col((i-3.5)*8.1,48,10,40.3,2.03)
        gable(64,100,50,13,porcelain)
        with at(0,51):stairs(59,24,9,10)
    for z,r,h,c in [(57,33,6,ivory),(63,30,5,cream),(68,29,19,base),(87,31,3,porcelain),(90,27,5,ivory)]:
        drum(0,-6,z,r,h,c,32)
    for j in range(24):
        a=tau*j/24
        col(cos(a)*29,-6+sin(a)*29,68,19,1.55)
    dome(0,-6,95,26,porcelain,True)
    pennant(43,54,0,57,19)
def highrise(w,d,n,fancy=False,style='office'):
    # Low podium below a stepped glazed facade. Keep the skyline low.
    assert n<=9
    basecourse(w+6,d+6,0,2,base)
    facade(w,d,2,17,cement,1)
    h=19+(n-1)*13.5
    bank=style=='bank'
    radio=style=='radio'
    flats=style in ('flats','terrace')
    glazing=paint('16716d',1) if bank else dusk if radio else waterglass if fancy else pane
    slab(0,0,19,w,d,h-19,glazing)
    for i in range(n-1):
        z=i*13.5+19
        edge=paint('174449',2) if bank else porcelain if radio or flats else cement if fancy else zinc
        slab(0,0,z,w+2,d+2,2.83,edge)
        slab(0,0,z+2.86,w+.77,d+.77,1.1,black if bank else navy)
        if fancy and not bank:
            slab(0,0,z+10.8,w+1,d+1,2.74,old)
        for k in (0,1,2,3):
            l,b=(w,d) if k%2==0 else (d,w)
            with at(a=k*pi*.5),at(0,b*.5):
                count=round(l/11.36)
                for j in range(count):
                    if (i*2+j+k)%5==1:slab(((j+.5)/count-.5)*l,.15,z+4,l/count-.89,.47,6.75,fade(waterglass,1+jitter(.27)))
    for k in range(4):
        l,b=(w,d) if k%2==0 else (d,w)
        with at(a=k*pi/2),at(0,b/2):
            count=round(l/11.36)
            for j in range(count+1):
                width=1.24 if j not in (0,count) else 2.95
                if bank:width=2.97 if j%2==0 else .82
                slab((j/count-.5)*l,0,17,width,3.48 if bank else 2.48,h-16,bronze if bank else lead if radio else cream if fancy else zinc)
            if flats:
                for s in (-1,1):
                    slab(s*l*.44,0,17,l*.14,4,h-16,redbrick)
                for m in range(n-1):
                    z=19+m*13.5
                    frame(0,3,z,l*.69,7.3,1.36,cream)
                    slab(0,6,z+1.38,l*.68,1.21,3.91,waterglass)
                    slab(0,6,z+5.31,l*.7,1.26,.51,metal)
            if fancy and not bank and not radio:
                for s in (-1,1):slab(s*l*.264,0,18,2.73,4.41,h-17,porcelain)
            if bank:
                for s in (-1,1):
                    frame(s*(l/2-2),0,3,5.2,6.1,h+4,cut)
                    slab(s*(l/2-2),3.1,9,1.7,1.5,h-8,bronze)
    slab(0,0,h-2,w+2,d+2,2,bronze if bank else band)
    deck(w,d,h)
    if bank:
        # Recessed mechanical penthouse with copper louvers and a clerestory.
        for i in range(3):
            z=h+3.55+4.27*i
            slab(0,0,z,w-17-4*i,d-17-4*i,3.55,lead)
            slab(0,0,z+3.5,w-15-4*i,d-15-4*i,.94,bronze)
        frame(0,0,h+16.36,41,43,2.6,verdigris)
        for x in range(-2,3):frame(x*7,0,h+19,5.9,31,1.1,waterglass)
        frame(0,d*.5+3,14,31,11,1.58,bronze)
        for s in (-1,1):col(s*13,d*.5+7,0,14,1.37)
        return
    if radio:
        hvac(10,-11,h+3.56,19,9)
        dish(9,10,h+3.56,8,.43)
        mast(-12,0,h+3.56,36,4.49,True)
        return
    if style in ('podium','terrace'):return
    blocksize=min(w,d)*.4
    for k in [-1,1]:
        hvac(w*.23*k,-d*.2,h+3.65,blocksize*.9,11)
    frame(w*.1,d*.19,h+3.4,w*.47,d*.3,6.3,cement)
    slab(w*.1,d*.19,h+9.7,w*.49,d*.3+1,1.28,ivory)
    if fancy:mast(-w*.31,d*.29,h+3.91,21,2.22)
def institute():
    # University with brick stair towers, continuous lab windows and a roof observatory.
    basecourse(119,76,0,2,base)
    facade(109,68,2,17,redbrick,1)
    slab(0,0,19,104,65,40,glass)
    for i in range(3):
        z=19+i*13
        frame(0,0,z,110,70,4.92,travertine)
        slab(0,0,z+4.9,111,71,.76,ivory)
    for k in range(4):
        l,b=(104,65) if k%2==0 else (65,104)
        with at(a=k*pi/2),at(0,b/2):
            for i in range(1,12):slab((i/12-.5)*l,0,19,1,1.7,40,iron)
    deck(109,69,58)
    for s in (-1,1):
        with at(47*s,-1):
            frame(0,0,2,16,74,63,redbrick)
            for f in range(4):
                for x in (-2.8,2.8):slab(x,37,8+14*f,3.3,1.23,8,dusk)
            deck(17,75,65)
        hvac(-26,16*s,61.6,17,11)
    drum(15,-6,61.55,19,7,cream,24)
    drum(15,-6,68.55,20,2,lead,24)
    dome(15,-6,70,17,zinc)
    for i in range(-2,3):col(i*9,43,2,25,1.79)
    frame(0,41,27,47,18,3.8,travertine)
    frame(0,41,30.8,49,19,1.38,ivory)
    with at(0,46):stairs(42,9,4,2)
def customs():
    basecourse(92,63,0,2,base)
    facade(88,57,2,21,travertine,1)
    facade(88,57,23,18,cream,1,False)
    hip(90,59,41,14,verdigris,.48)
    for i in range(6):col(i*14-35,36,2,19,1.59)
    frame(0,34,21,80,14,2.56,ivory)
    for i in (-1,1):
        frame(i*28,-6,43,7,8,12,redbrick)
        frame(i*28,-6,55,8,9,2,cream)
        pennant(i*35,42,0,39,12)
    with at(0,4,48):
        drum(0,0,0,10,14,cream,8)
        drum(0,0,14,11,7,glass,8)
        drum(0,0,21,13,8,verdigris,8,.75)
        bar((0,0,29),(0,0,35),.59,bronze)
def newhall():
    basecourse(166,110,0,3,old)
    for s in (-1,1):
        with at(s*49,-10):
            highrise(56,77,5,True)
        pennant(46*s,51,0,33,17)
    with at(0,6):
        highrise(67,81,7)
        with at(0,25):
            drum(0,0,4,32,71,waterglass,36)
            for k in range(6):
                drum(0,0,6+13*k,33.11,3.24,porcelain,36)
                drum(0,0,9+13*k,33,.79,band,36)
            for k in range(16):
                a=pi*k/15
                slab(cos(a)*32,sin(a)*32,7,1.21,1.21,67,zinc)
        with at(0,57):
            frame(0,0,3,22,5,13.5,pane)
            for i in range(6):slab(i*4-10,3,3,.79,1.48,13.71,white)
            slab(0,1,15,38,15,2.77,cream)
            slab(0,1,17.77,38.16,15.27,1.43,band)
            stairs(32,15,4,4)
def rotunda():
    for r,z,h,c in [(51,0,6,basalt),(49,6,19,cut),(50,25,2,ivory),(46,27,21,ashlar),(47,48,4,ivory),(44,52,21,cut),(46,73,3,ivory),(46,76,3,azure),(48,79,3,ivory)]:
        drum(0,0,z,r,h,c,36)
    for j in range(18):
        with at(a=j*tau/18):
            for radius,z in [(45.7,30),(43.8,55)]:
                with at(0,radius):arch(0,z,8,14,ivory,umber)
            with at(0,49):
                if j%6==0:arch(0,1,12,21,ivory,door=True)
                else:slab(0,.19,8,3,.36,12,basalt)
            slab(0,46,82,9,3.41,3.6,cut,.5)
            drum(0,43,82,1.3,6,ivory,6)
    drum(0,0,82,41,.29,old,36)
    drum(0,0,82.3,18,6,cut,28)
    for i in range(12):
        with at(a=i*tau/12):
            col(0,16,88,10,1.33)
            beam((0,16,98),(7.99,13.85,98),1.36,ivory)
    dome(0,0,99,16,azure,True)
def spire(z=0,r=11):
    drum(0,0,z,r,15,cream,8)
    for i in range(8):
        with at(a=pi*i/4):
            slab(0,r*.94,z+3,r*.34,1.53,8,ink)
    drum(0,0,z+15,r+2,2,ivory,8)
    drum(0,0,z+17,r+1.32,24,slate,8,.54)
    bar((0,0,z+41),(0,0,z+47),.43,gold)
def campus():
    for s in (-1,1):
        with at(39*s,-5):
            facade(36,81,1,30,redbrick,1)
            facade(36,81,31,22,redbrick,1,False)
            hip(38,82,53,14,slate,.21)
            for j in range(4):
                with at(20*s,21*j-35):
                    slab(0,0,0,2.35,2.6,54,ivory)
    with at(0,-25):
        facade(54,44,0,45,redbrick,1)
        hip(54,45,45,18,slate,.37)
        with at(0,19):
            facade(23,23,40,28,cream,1,False)
            spire(68)
    for i in range(5):frame(-12+i*6,18,.23,3.55,27,1.81,moss)
def church():
    facade(51,81,1,38,porcelain,1)
    gable(51,81,39,20,slate)
    with at(0,35):
        facade(27,24,0,63,cream,1)
        spire(63,12)
        stairs(19,20,5,5)
    for k in (-1,1):
        with at(k*30,-13):facade(18,49,0,22,cream,1,False);hip(17,49,22,9,slate,.11)
def temple():
    basecourse(93,90,0,6,old)
    facade(82,73,6,31,travertine)
    deck(82,73,37)
    dome(0,-2,41,25,turq,True)
    for k in (-1,1):
        sentry(k*39,30,3,7,63)
        sentry(k*39,-30,3,7,55)
    with at(0,38):stairs(21,13,5,6)
def stonehouse(w,d,h):
    facade(w,d,0,h,ashlar)
    deck(w,d,h)
    style=rng.randrange(4)
    if style==0:
        frame(0,-d*.19,h+3.36,w*.84,d*.55,15,cut)
        hip(w*.86,d*.59,h+18.36,9.45,roofred)
        for k in range(3):slab(k*11-11,d*.086,h+6.81,4.8,.61,8,ink)
    elif w>42 and style==1:
        frame(-w*.16,-d*.17,h+3.4,w*.51,d*.48,13,cut)
        dome(-w*.16,-d*.17,h+16.44,min(9,w*.23),ivory)
    else:
        if style==2:
            for s in (-1,1):dome(s*w*.233,0,h+3.5,8.5,cream)
        else:
            frame(5,-5,h+3.46,15,18,6,cut)
            curb(0,0,h+5.24,w,d,1,1.81,ashlar)
            for i in range(4):drum(-10,5+3*i,h+3.41,1.33,5.25,oak,6)
    if style in (0,3):
        with at(-w*.5-4,-2):stairs(6.1,d*.57,11,h+4)
    else:
        frame(-w*.52,-4,0,9.1,21,h*.41,old)
        frame(-w*.52,-4,h*.41,11,23,1.64,cut)
    fabric=[band,berry,saffron,chestnut][style]
    with at(0,d*.5):
        for i in (-1,1):slab(i*8,9,0,1,1,h*.65,chestnut)
        for i in range(6):
            def p(j,y):return (-9+3*j,y,h*.72-y*.239)
            face(linen if i%2 else fabric,p(i,0),p(i,10),p(i+1,10),p(i+1,0))
        for j in range(3):crate(13,j*5.55,5.7)
def cottage(w,d,h):
    if era==0:
        stonehouse(w,d,h)
    elif era==1:
        facade(w,d,0,h,redbrick if w>43 else cream,1)
        if d>46:gable(w,d,h,18,slate if w>43 else roofred)
        else:hip(w,d,h,17,slate if w>43 else roofred,.51)
        if w>44:
            with at(0,d*.5+5):
                for x in [-13,-5,5,13]:col(x,0,0,h*.56,1.01)
                slab(0,0,h*.56,31,12,1.77,ivory)
                rail(0,5,h*.56+1.81,28,4.2,6)
        slab(w*.28,-d*.11,h,4.44,5.1,24,redbrick)
        slab(w*.28,-d*.11,h+23,5.46,6.1,2,cut)
    else:boxstore(w,d,h,cement)
def bazaar():
    if era==2:
        boxstore(89,46,30,cream)
        for i in range(6):
            with at(i*14-36,24):
                slab(0,0,2,12,1.23,10,ocean)
                slab(0,5,12.28,14.01,12,1.31,band)
    else:
        for s in (-1,1):
            with at(42*s,-25):
                if era==0:
                    stonehouse(36,38,32)
                else:cottage(33,46,31)
        with at(0,-27):
            facade(52,32,0,24,cut if era==0 else redbrick,era)
            hip(52,36,24,10,roofred if era==0 else slate)
    for j in range(4):
        with at(-42+j*28,22+4*(j%2),0,.09*j):
            slab(0,0,1,23,12,5,wood)
            frame(0,0,6,24.53,12.91,1.55,teak)
            for s in (-1,1):
                for v in [-1,1]:bar((s*10,6*v,0),(s*10,6*v,22),.61,wood)
            for i in range(7):
                def p(k,q,z):return (k*3.66-12.81,q,z)
                colr=linen if i%2 else [berry,band,saffron,turq][j]
                for a,b,h,l in [(-9,0,18.6,23),(0,10,23,18),(10,10,18,15)]:
                    face(colr,p(i,a,h),p(i,b,l),p(i+1,b,l),p(i+1,a,h))
            for x in range(6):
                for y in range(2):drum(x*3.31-8.2,y*4.51-1,7.6,1.94,2.42,rng.choice((berry,moss,saffron,linen)),6,.66)
    for j in range(5):crate(62,j*9-14,7)

def mill():
    drum(0,0,0,22,43,ashlar,12,15)
    drum(0,0,43,18,19,chestnut,12,14)
    drum(0,0,62,17,18,slate,12,.81)
    for j in range(4):
        with at(a=j*pi/2):
            with at(0,20.68):arch(0,0,10,18,cut,door=True)
            slab(0,17.16,36,5,2.26,6.31,ink)
    for k in (-1,1):
        for j in range(4):slab(k*32,6.83*j-18,0,13,6,11,teak,.81)
    pipe((0,8,55),(0,31,55),2.3,metal,9)
def vanes():
    drum(0,0,0,1,1,old,6)
    for j in range(4):
        a=j*pi*.5+.298
        def p(u,v,y=0):return (cos(a)*u-sin(a)*v,y,sin(a)*u+cos(a)*v)
        beam((0,0,0),p(48,0),1.84,wood)
        for k in range(7):
            u=9+k*5
            face(linen,p(u,0),p(u+5,0),p(u+5,9,1.1),p(u,9,1.1))
            bar(p(u,0),p(u,10,1.1),.42,wood)
        beam(p(9,9,1),p(45,9,1),.91,wood)
    pipe((0,-3,0),(0,5,0),3.72,bronze,10,2.74)
def works():
    if era==2:
        workshop(92,74,38,3)
        for i in [-1,1]:
            with at(31*i,-30):
                drum(0,0,24,8,45,redbrick,12,6)
                for j in range(5):drum(0,0,68+j*6,6,6,cream if j%2 else red,12)
        for j in range(3):
            with at(59,j*26-28):
                drum(0,0,0,12,26,white,20)
                drum(0,0,26,13,2,old,20,11)
                for z in (4,22):drum(0,0,z,12.22,1.1,rust,20)
    else:
        frame(0,0,0,92,68,8,basalt)
        for s in (-1,1):
            with at(29*s,0):
                block(0,0,27,61,26,chestnut)
                gable(27,61,26,13,roofred if era==0 else slate,teak)
                for i in (-1,1):
                    for j in range(4):slab(13.51*i,j*19-28,0,1.54,2.12,26,wood)
                with at(0,31):arch(0,0,16,24,teak,door=True)
                frame(0,0,26,8,14,22,ashlar)
                frame(0,0,48,9,15,2,cut)
        for j in range(4):
            slab(0,33-j*8,1,28,7,7,teak)
            for k in range(2):pipe((-13,33-j*8,9+k*4),(12,33-j*8,9+k*4),2,oak,6)
def light():
    drum(0,0,0,36,5,basalt,18,31)
    drum(0,0,4,31,9,cut,18,26)
    for i in range(5):
        drum(0,0,13+i*14,20-2*i,14,cut if era==0 or i%2==0 else band,14,18-2*i)
        drum(0,0,13+i*14,21-2*i,2,ivory,14,20-2*i)
    drum(0,0,83,14,4,old)
    drum(0,0,87,17,2.3,ivory)
    drum(0,0,89,10,14,gold,14)
    for k in range(12):
        with at(a=k*tau/12):
            bar((10,0,89),(10,0,103),.81,metal)
            bar((16,0,89),(16,0,95),.39,metal)
            bar((16,0,95),(13.86,8,95),.38,metal)
    if era==0:dome(0,0,103,12,turq)
    else:drum(0,0,103,15,11,lead,14,1)
    with at(0,19):arch(0,13,9,15,ivory,door=True)
def jetty(w,d):
    if era==2:
        slab(0,0,-1,w,d,7,old,.25)
        for s in [-1,1]:
            slab(s*(w/2-1),0,5.69,1.97,d,1.17,lip)
            for j in range(int(d/20)):
                y=10+j*20-d*.5
                drum(s*w*.48,y,6,.93,3,sand,7)
                drum(s*w*.48,y,9,1.62,.69,iron,7)
                slab(s*w*.5,y,0,2.82,4.11,5.69,black)
        return
    for side in (-1,1):
        for j in range(int(d/13)+1):
            drum(side*w*.48,j*13-d*.5,-6,1.56,18,wood,7)
            drum(side*w*.48,j*13-d*.5,10,1.84,1.66,metal,7)
        slab(side*w*.45,0,2,2.6,d,4,chestnut)
    for i in range(int(d/4)):slab(0,(i+.5)*4-d/2,5,w,3.94,1+jitter(.14),fade(teak,1+jitter(.18)))
def wharf():
    jetty(132,156)
    for s in [-1,1]:
        with at(s*52,104):jetty(25,72)
    with at(-17,-16,6):
        if era==2:
            boxstore(68,66,32,cement)
            for i in range(2):
                slab(i*32-16,33.62,0,27,2,18,ink)
                for j in range(5):slab(i*32-16,34.72,4*j,25,.62,3.72,metal)
            for j in range(3):container(0,60+j*10)
        else:
            block(0,0,65,54,26,chestnut)
            for i in range(2):
                with at(-16+i*32,27):arch(0,0,22,24,cut,blackhole)
            for k in range(6):
                slab(-32.71,k*10-25,0,2.16,2.14,27,teak)
                sl=3.46+k*3.67
                slab(-32.87,0,sl,.94,54,.94,wood)
            gable(66,57,26,22,roofred if era==0 else slate,teak)
        pennant(-29,24,26,28,14)
    if era==2:
        with at(43,0,6):
            for s in (-1,1):
                for t in (-1,1):
                    beam((10*s,14*t,0),(4*s,7*t,54),2.38,sand)
                    beam((10*s,14*t,0),(-4*s,7*t,54),1.18,sand)
                for j in range(12):
                    y=-39+9*j
                    beam((4*s,y,51),(4*s,y+9,60),1.02,sand)
                    beam((4*s,y,60),(4*s,y+9,51),1.02,sand)
                for z in [51,60]:slab(s*4,15,z,1.77,108,2,sand)
                bar((s*4,61,51),(s*4,61,23),.39,black)
            frame(0,-31,44,14,16,9,old)
            frame(0,61,22,10,8,2,black)
            frame(0,61,12,11,21,10,red)
            frame(-7,5,37,11,16,12,blue)
            frame(-7,5,48,12,17,1.52,sand)
            for i in range(2):container(-45,51+i*11)
        return
    with at(34,15,6):
        drum(0,0,0,5,55,metal if era==2 else wood,8)
        beam((0,0,25),(0,45,53),3.75,bronze)
        bar((0,0,55),(0,45,53),.53,black)
        bar((0,0,22),(0,28,42),1.42,iron)
        bar((0,41,51),(0,41,19),.35,black)
        slab(0,41,11,9,9,9,oak,.32)
    with at(0,0,6):
        for j in range(9):crate(-51+j%4*10,22+j//4*11,8.14)
        for i in range(3):
            for j in range(3):drum(36+i*6,-33+j*7,0,2.81,7,bronze,8)
def fountain():
    for r,z,h,c in [(36,0,1.1,old),(33,1,1.2,cut),(28,2,3.5,ivory),(25,5.5,.16,azure),(7,4,16,cut),(14,18,3.33,ivory),(11,21,.23,turq),(3,21,11,ivory),(5,31,1.75,gold)]:
        drum(0,0,z,r,h,c,24)
    for i in range(8):
        with at(a=i*pi/4):
            p=(11,0,21.22)
            for j in range(1,8):
                t=j/7
                n=(12+10*t,0,21+10*t-26*t*t)
                bar(p,n,.415,paint('9ac6c1',2));p=n
def walls():
    for z,h,d,c in [(0,47,16,ashlar),(0,9,23,old),(9,1.2,23,ivory),(40,4,19,cut),(43,2.3,20,band),(46,2,21,cream)]:
        for x,w in [(-118,386),(289,285)]:frame(x,0,z,w,d,h,c)
    for j in range(75):
        x=-307+j*10
        if 69<x<150:continue
        slab(x,8.91,47,6.45,4.3,6.67,cut,.38)
        slab(x,-8.91,47,6.45,4.3,6.67,cut,.38)
        if j%4==1:slab(x,7,0,4.7,9,43,old)
    for x in [-255,-85,64,153,317,431]:
        with at(x,0):
            if era==0:
                drum(0,0,0,28,67,travertine,14,21)
                drum(0,0,55,26,3.17,azure,14)
                drum(0,0,65,26,4,ivory,14)
                for j in range(14):
                    with at(a=j*tau/14):
                        slab(0,23,69,6,4,6,cut,.24)
                        slab(0,22,42,1.82,1.07,7.61,ink)
                dome(0,0,69,17.44,azure)
            else:
                facade(37,41,0,44,ashlar,1)
                facade(41,45,44,21,redbrick,1,False)
                hip(41,46,65,25,slate,.11)
            pennant(-10,-14,74,32,14)
    with at(108,0):
        slab(0,0,46,65,17,13,cut,.3)
        rail(0,8,59,62,5)
        for s in [-1,1]:
            beam((12*s,6,47),(26*s,6,31),3.41,ivory)
            for j in range(5):
                slab(s*(29-j*2),0,27+j*3.84,8,16,4,cut)
        for j in range(13):slab(j*4-24,0,40,.69,1,7,metal)
def tree(r=15,palm=False):
    x,y,z=pt((0,0,0))
    u=(x-504)*cos(ANGLE)+(y-380/S)*sin(ANGLE)
    v=-(x-504)*sin(ANGLE)+(y-380/S)*cos(ANGLE)
    if v>coast(u)-8 or (abs(u-100)<13 and v<0):return
    # Keep trunks out of lots and the projected canopy off the facade.
    # Exclude both the billboard and the corresponding shadow caster.
    for px,py,sx,sy,w,d in clearances:
        dx=x-px;dy=y-py
        if abs(dx*sx+dy*sy)<w+.43*r and abs(dy*sx-dx*sy)<d+.43*r:return
        if 0<dy*S<r*(3.5 if palm else 3.1)+.31*(w+d) and abs(dx)<.93*r+.59*(w+d):return
    typ=3 if palm else (2 if era==1 and len(trees)%3 else len(trees)%2)
    trees.append((x,y,r,typ))
    # Keep shadow casters in Blender. The game draws pre-rendered crowns.
    groups.append(shadow_trees)
    canopy(r,palm)
    groups.pop()
def canopy(r,palm):
    if palm:
        pipe((0,0,0),(2,0,r*2.7),r*.113,bark,7,r*.075)
        with at(2,0,r*2.68):
            for i in range(14):
                a=tau*i/14; reach=r*rng.uniform(.78,1.5)
                with at(a=a):
                    h=r*jitter(.63)
                    for j in range(5):
                        def p(k,s):
                            t=k/5
                            return (reach*t,s*(.16+sin(t*pi)*r*.18),h*t+sin(t*pi)*r*.53-abs(s)*1.75)
                        for s in [-1,1]:face(fade(moss,1.11+jitter(.31)),p(j,0),p(j+1,0),p(j+1,s),p(j,s))
        return
    drum(0,0,0,r*.15,r*1.8,bark,6,r*.084)
    c=rng.choice(([paint('bc6325',8),paint('a89735',8),paint('696c27',8)]) if era==1 else [paint('4b661d',8),paint('676921',8),paint('566930',8)])
    for i in range(10):
        a=tau*i*.619;d=rng.uniform(.14,.9)*r
        z=2.68*r-d*1.27+jitter(r*.23)
        w=r*rng.uniform(.42,.79)
        b=fade(c,1+jitter(.23))
        with at(cos(a)*d,sin(a)*d,z):
            pipe((0,0,-w*.81),(0,0,0),w*.42,b,5,w,False)
            pipe((0,0,0),(0,0,w*1.24),w,fade(b,1.13),5,w*.11,False)
def green():
    for x,y,n,spread in [(-467,-144,25,91),(-314,-331,22,88),(-160,-524,26,78),(337,-438,18,133),
                        (686,-139,28,102),(597,129,12,53),(-470,226,16,60),(-411,351,8,46),(400,248,6,21),
                        (-110,216,5,15),(121,196,6,22),(270,84,5,22),(-255,99,7,16),(-246,-111,4,13),
                        (-99,-82,2,13),(430,-89,9,20),(249,-240,6,27),(743,191,10,49),(-296,250,6,23)]:
        for j in range(n):
            with at(x+jitter(spread),y+jitter(spread)):tree(rng.uniform(11,25) if n>10 else rng.uniform(7,15),era==0 and j%2==0)
    for j in range(107):
        with at(rng.choice([-1,1])*rng.uniform(120,700),rng.uniform(-595,-415)):tree(rng.uniform(13,24))
    for x,y,n,r in [(746,76,15,65),(602,-284,19,83),(-546,-14,15,75),(-425,79,7,35),
                    (-540,319,10,59),(779,279,13,42),(503,157,5,31),(431,217,4,26),
                    (-63,164,2,14),(-124,-34,2,8),(135,-54,2,16),(277,158,3,18),
                    (-246,-244,4,27),(17,-250,3,20),(-199,79,2,13),(0,-113,3,15)]:
        for i in range(n):
            with at(x+jitter(r),y+jitter(r)):tree(rng.uniform(9,16) if n<7 else rng.uniform(15,27),era==0 and i%2==0)
    for j in range(100):
        x=rng.uniform(-610,775)
        with at(x,coast(x)-rng.uniform(1,13)):
            r=rng.uniform(2,9)
            drum(0,0,-1,r,r*.78,old,6,r*.58)
def coast(x):
    return 270+sin(x*.013+.26)*21+sin(x*.033)*9+max(0,abs(x)-280)*.26
def farms():
    for a,b in [(-384,163),(-76,-446),(493,-153),(-547,111)]:
        if era==2 and a in (493,-384):continue
        with at(a,b):
            crop=paint('bd963c',17) if a in (-384,493) else paint('728238',17)
            slab(0,0,.11,155,121,1.12,paint('82603f',4))
            for j in range(30):
                x=j*5.06-73
                slab(x,0,1,4.94,115+jitter(5),2.28+jitter(.64),fade(crop,1+jitter(.135)),.83)
            for s in [-1,1]:
                for j in range(10):slab(j*17-76.5,61*s,0,1.43,1.43,6.1,wood)
                slab(0,61*s,3.61,156,1,1,oak)

parcels=[]
@contextmanager
def parcel(label):
    _,site,faces=groups[-1]
    start=len(faces)
    yield
    parcels.append((site,start,len(faces)-start,label))

def shell_from_plan(p):
    first=len(groups[-1][2])
    w,d,h=p.width,p.depth,p.eaves
    skin=dict(sand=paint('c89f71',21),cream=paint('e5d3af',21),ochre=paint('d9b284',21),
              brick=paint('aa5940',5),rose=paint('bf785d',21),plank=teak,
              white=paint('d7d2c5',12),cement=paint('b1aba0',21))[p.facing]
    accent=paint(p.accent,4 if p.frame=='oak' else 2)
    trim=chestnut if p.wall=='timber' else (cut if p.wall=='stone' else cream)
    store=p.use=='storage'
    pedestal(w,d)
    for side in range(4):
        l,b=(w,d) if side%2==0 else (d,w)
        bays=p.bays if side%2==0 else max(2,round(d*p.bays/w))
        with at(a=side*pi/2),at(0,b*.5):
            slab(0,-p.thickness*.5,1.8,l,p.thickness,h-1.8,skin)
            for sign in (-1,1):
                slab(sign*(l*.5-1),-.13,1.8,2.26,1.67,h-1.8,trim)
            slab(0,.22,2,l,1.13,1.16,base)
            y=2
            step=(l-4)/bays
            for floor,pitch in enumerate(p.levels):
                if floor:slab(0,.36,y-1.19,l,1.12,1.47,trim)
                for bay in range(bays):
                    x=(bay+.5-bays/2)*step
                    a=min(step*.60,12.5)
                    if side==0 and bay==bays//2 and floor==0:
                        if store:
                            gate=min(18,step*.99)
                            top=pitch*.72
                            slab(x,.52,y,gate+1.4,1.5,top+1.1,seal)
                            for s in (-1,1):
                                slab(x+s*gate/4,1.4,y,gate*.48,.63,top,accent)
                                slab(x+s*(gate/2+.89),1,y,1.4,2.5,top+1,trim)
                            for j in range(1,int(top/1.8)):
                                slab(x,1.73,y+1.8*j,gate,.34,.21,black)
                            slab(x,2.31,y+top,gate+5,6,1.05,trim)
                        elif p.frame=='oak':arch(x,y,min(10,a),pitch*.79,trim,door=True)
                        else:entry(x,y,7.5,10)
                        continue
                    if p.wall=='timber' and side!=0:
                        slab(x,.4,y,1.24,1.15,pitch,chestnut)
                    ht=min(pitch*.53,10)
                    sill=y+(pitch-ht)*(.74 if store else .52)
                    if p.wall=='stone' and side<2 and floor==0:
                        arch(x,sill,a*.87,ht,trim,pane)
                    else:
                        window(x,sill,a,ht,3 if store else 2,store)
                        if p.frame=='oak' and side<2:
                            for s in (-1,1):
                                sx=x+s*(a*.5+.86)
                                slab(sx,.69,sill,1.57,.69,ht,accent)
                                slab(sx,1.1,sill+ht*.19,1.65,.49,.41,wood)
                    if side==0 and floor==1 and bay==bays//2 and not store:
                        slab(0,1.84,y,step,5.32,1.13,trim,.23)
                        rail(0,4,y+1.13,step-1,3.67,6)
                y+=pitch
            slab(0,.36,h-2.16,l,1.37,1.21,trim)
            if store or p.frame!='oak':
                slab(0,.45,h-4.11,l,1.01,1.58,accent)
            if p.frame=='oak':
                for j in range(1,int(l/4)):
                    slab(j*4-l/2,.94,h-1.88,.98,1.69,1.12,wood)
    attachments=[]
    def support(x,z,y,r,fn):
        # The baker preserves face order. Tag the range belonging to this attachment.
        start=len(groups[-1][2])-first
        with at(x,z,y):fn()
        attachments.append([start,len(groups[-1][2])-first,x,z,y,r])
    if p.roof=='flat':
        roofdeck(w,d,h)
        support(-w*.21,d*.19,h+2.4,3.3,lambda:hvac(0,0,0,13,8))
        if store:
            support(w*.21,-d*.21,h+2.4,4,lambda:hvac(0,0,0,16,9))
            for j in (-1,1):slab(0,j*4,h+2.46,w*.7,1.36,1.43,zinc,.18)
    elif p.roof=='terrace':
        deck(w,d,h)
        def stairwell():
            frame(0,0,0,16,13,8,skin)
            slab(0,0,8,18,15,1.62,trim,.31)
            slab(0,6.6,0,5,.66,6.92,wood)
        support(-w*.19,-d*.17,h+3.5,5.7,stairwell)
        with at(0,d*.5,h*.46):
            for i in range(8):
                x=(i-4)*2.81
                face(accent if i%2 else linen,(x,0,2),(x,8,-.2),(x+2.81,8,-.2),(x+2.81,0,2))
            for i in (-1,1):beam((i*10.95,0,-3),(i*10.95,8,-.2),.55,wood)
    else:
        color=dict(slate=slate,clay=roofred,zinc=paint('66777c',20))[p.cover]
        if p.roof=='hip':hip(w,d,h,p.rise,color,.48)
        else:gable(w,d,h,p.rise,color,trim)
        if not store:
            def chimney():
                frame(0,0,0,4.66,5.12,p.rise*.77+4,redbrick)
                slab(0,0,p.rise*.77+4,5.7,6,1.54,trim,.24)
                for s in (-1,1):drum(1.18*s,0,p.rise*.77+5.54,.93,2,lead,7)
            support(w*.26,-d*.19,h,2.22,chimney)
    return attachments

def neighborhood(block):
    for key,p,x,z,a in catalog.plots(era,block):
        with parcel(p.name),at(x,z,0,radians(a)):
            state=rng.getstate()
            rng.seed(f'{era}/{key}/{x}/{z}')
            sections=[]
            for plan,sx,sz,rotation in catalog.sections(key):
                with at(sx,sz,0,radians(rotation)):
                    start=len(groups[-1][2])
                    supports=shell_from_plan(plan)
                    count=len(groups[-1][2])-start
                    sections.append(plan.describe(key,q.pose,30+len(parcels),count,supports))
            rng.setstate(state)
            blueprints.append(dict(sections[0],wings=sections[1:]) if len(sections)>1 else sections[0])

def quarters():
    if era==2:
        with parcel("Apartments"),at(-344,-16):
            highrise(86,74,5,style='terrace')
            with at(0,-9,76):highrise(52,46,3,True)
            with at(-46,27):boxstore(35,47,26,cream)
        with parcel("Apartments"),at(378,8):
            with at(0,-17):highrise(89,59,6,style='flats')
            with at(0,24):boxstore(87,29,22)
    neighborhood("inland")
    if era<2:
        for u,v in [(-344,-16),(341,-136),(378,8),(370,151),(520,11),(566,128),(680,141),(-203,-177),(-210,-429),(62,-464),(236,-447)]:
            with at(u,v):
                for j in range(3):crate(j*8-15,39,7)
                with at(65,-28):tree(14,era==0)
def site(id,name,x,y,fn,a=0):
    group(name,id)
    with at(x,y,0,a):fn()
def archive():
    if era==0:
        with at(0,-18):
            facade(92,58,0,39,cut)
            deck(92,58,39)
            dome(0,-8,43,18,ivory)
            for i in [-1,1]:
                dome(i*30,6,43,11,cream)
                with at(i*36,43):stonehouse(29,39,28)
            with at(0,29):
                for i in range(5):col(i*10-20,14,0,26,1.54)
                hip(44,36,26,7,roofred)
    elif era==1:
        facade(101,62,0,32,redbrick,1)
        facade(101,62,32,25,redbrick,1,False)
        hip(101,64,57,21,slate,.65)
        with at(0,31):
            for i in range(6):col(i*9-22.5,10,4,45)
            gable(52,24,49,11,ivory)
            stairs(42,19,5,7)
            spire(68,9)
    else:
        highrise(94,84,5,style='podium')
        with at(0,-9,76):highrise(57,53,4,False,'radio')
def district_extras():
    for u,v in [(-120,-188),(60,-180),(127,-158),(-251,27),(248,-7),(141,169),(-194,217),(-312,49),(398,58),(258,176),(-50,189),(-384,-82)]:
        with at(u,v):
            if era<2:
                for j in range(4):crate(7*(j%2),7*(j//2),6.81)
                for i in range(3):drum(15,5.2*i,0,2.48,6.22,chestnut,8)
                if u in (-120,60,-251,248,258,141,398,-312):
                    for a in [-12,12]:
                        for b in (-9,9):bar((a,b,0),(a,b,15),.71,teak)
                    hip(26,20,15,6,chestnut if era==0 else slate)
            else:
                slab(0,0,0,19,14,1.1,old,.33)
                for i in range(2):
                    frame(0,i*6.8-4,1,13.9,5.4,3.5,rng.choice([white,blue,red]))
                    slab(0,i*6.8-4,4.5,7.2,5.31,2.14,ocean)
                    slab(0,i*6.8-4,6.6,6.93,5.48,.61,zinc)
    for x,y in [(-151,-89),(-56,101),(70,107),(257,109),(-243,112),(114,-110),(185,-235),(368,231)]:
        with at(x,y):
            for j in range(3):
                drum(9*j,0,.11,4.72,2.6,cut,9)
                drum(9*j,0,2.7,4.07,4,moss,8,2.86)
    if era==2:
        for u in (-517,512,735):
            with at(u,230):container(0,0)
    neighborhood("wharf")
def harbour():
    with at(504,380/S,0,ANGLE):
        site(0,'City Center',0,0,[citadel,capitol,newhall][era])
        site(1,'Market',-174,151,bazaar)
        site(2,'University',-184,-3,[rotunda,campus,institute][era])
        site(3,['Sanctuary','Chapel','Finance tower'][era],193,1,[temple,church,lambda:highrise(77,81,9,True,'bank')][era])
        site(4,'Foundry',-21,-179,works)
        site(5,['Barracks','Garrison','Assembly plant'][era],-369,-186,lambda:workshop(93,76,29,3) if era==2 else cottage(91,59,31))
        site(6,'Customs house',187,149,customs if era==2 else lambda:cottage(84,62,36))
        site(7,'Shipyard',16,308,wharf)
        site(8,'Beacon',336,271,light)
        site(9,['Granary','Granary','Power station'][era],-240,244,mill if era!=2 else lambda:boxstore(66,44,32))
        site(10,['Library','Royal exchange','Maritime tower'][era],184,-178,archive)
        site(11,'Fountain court',3,148,fountain)
        if era!=2:
            site(12,'City gate',0,-325,walls)
            if not capital:site(13,'Fields',0,0,farms)
        else:
            site(12,'Warehouses',0,-325,lambda:workshop(121,73,30,3))
            site(13,'Estates',0,0,farms)
        site(14,'Town houses',0,0,quarters)
        site(15,'Coast',0,0,green)
        group('Promenade',16)
        district_extras()
        for x,y in [(-269,41),(-85,70),(88,69),(260,39),(114,158),(-89,166),(60,220),(-63,220),(-277,-68),(272,-113),(-266,200),(-87,-65)]:
            with at(x,y):
                drum(0,0,0,1.5,3,metal,6)
                drum(0,0,3,.58,18,black,6)
                drum(0,0,21,1.62,3.51,gold,6,2)
                drum(0,0,24,2.72,2,iron,6,.55)
        for x,y in [(190,300),(-158,311),(617,368)]:
            with at(x,y):
                jetty(36,124)
                for j in range(5):
                    with at(0,0,6):crate(jitter(8),j*9-18)
        if era==2:
            for x,y in [(-394,160),(477,-199),(541,279)]:
                with at(x,y):
                    for i in range(4):
                        with parcel("Storage tank"),at(30*(i%2),30*(i//2)):
                            drum(0,0,0,14,28,white,16)
                            drum(0,0,28,14.3,2.1,cream,16,11)
                            drum(0,0,19,14.36,2,band,16)
            with parcel("Office tower"),at(374,-311):highrise(87,84,6)
        if era<2:
            group('Windmill rotor',103)
            with at(-240,274,55):vanes()
def build_tide(age,destination=ROOT/'assets'/'tide'):
    global era,band,trees,shadow_trees,clearances
    trees=[]
    shadow_trees=('Woodland shadow casters',17,[])
    era=age
    clearances=[]
    with at(504,380/S,0,ANGLE):
        for section in ('inland','wharf'):
            for key,p,x,y,a in catalog.plots(age,section):
                with at(x,y,0,radians(a)):
                    for plan,u,v,r in catalog.sections(key):
                        px,py,_=pt((u,v,0))
                        yaw=ANGLE+radians(a+r)
                        clearances.append((px,py,cos(yaw),sin(yaw),plan.width/2,plan.depth/2))
    band=[azure,paint('325589',2),paint('ae3426',2)][era]
    rng.seed(1528+age);groups.clear();parcels.clear();blueprints.clear()
    harbour()
    with open(destination/f'lots{age}.dat','wb') as f:
        for g,start,count,label in parcels:
            f.write(struct.pack('<iii24s',g,start,count,label.encode()))
    if '--parcels' in sys.argv:return
    groups.append(shadow_trees)
    fleet()
    print(age,sum(len(f) for _,_,f in groups),'faces')
    write_geometry(cache/f'{age}.raw')
    with open(cache/f'{age}.raw','ab') as f:
        f.write(struct.pack('<i',len(trees)))
        for t in trees:f.write(struct.pack('<fffi',*t))
        data=json.dumps(blueprints,separators=(',',':'),allow_nan=False).encode()
        f.write(struct.pack('<4si',b'BLD1',len(data)))
        f.write(data)
    if bpy:write_blend(models/(['Saffron','Bellhaven','PortAzure'][age]+'.blend'),True)

def shipbody(typ):
    modern=era==2
    w=[16.6,14.6,11.1][typ]
    length=[81,63,42][typ]
    H=[16,13,9][typ] if not modern else [13,18,9][typ]
    def deckpoint(j,level=1,side=1):
        f=j/20
        width=(1-abs(f-.46)**3*3.7)*(1-f**8*.93)
        if f==1:width=.017
        return (length*(2*f-1)*(.93+.07*level),w*(.73+level*.27)*width*side,H*level+(f**6*6+(1-f)**6*5)*level)
    for s in [-1,1]:
        def edge(i,k):return deckpoint(i,k,s)
        for j in range(20):
            for lo,hi,c in [(-.12,.17,rust if modern else black),(.17,.31,navy if modern else chestnut),
                            (.31,.66,(zinc if typ==0 else ocean) if modern else wood),
                            (.66,.8,(white if typ==0 else red) if modern else gold),(.8,1,metal if modern else chestnut)]:
                pts=[edge(j,lo),edge(j+1,lo),edge(j+1,hi),edge(j,hi)]
                face(c,*(pts[::-1] if s>0 else pts))
            a=edge(j,1);b=edge(j+1,1)
            cap=metal if modern else teak
            beam(a,b,1.46,cap)
            bar(a,plus(a,(0,0,3.44)),.3,cap)
            for k in [1.64,3.4]:bar(plus(a,(0,0,k)),plus(b,(0,0,k)),.23 if modern else .34,cap)
            if modern and 2<j<18:
                x,y,z=edge(j,.621)
                with at(x,y,z):
                    pipe((0,-s,0),(0,s*.96,0),.82,zinc,7)
                    pipe((0,s*.96,0),(0,s*1.06,0),.55,black,7)
            if j in range(4,16) and not modern and typ!=2:
                x,y,z=edge(j,.726)
                with at(x,y,z):
                    slab(0,0,-1.41,3.55,1.22,2.89,blackhole)
                    pipe((0,0,0),(0,s*3.3,.23),.9,black,6,.61)
    for j in range(20):
        face(zinc if modern else teak,deckpoint(j,1,-1),deckpoint(j+1,1,-1),deckpoint(j+1),deckpoint(j))
    for j in (0,20):face(metal if modern else wood,deckpoint(j,-.1,-1),deckpoint(j,-.1),deckpoint(j),deckpoint(j,1,-1))
    for s in [-1,1]:
        with at(length*.698,s*w*.771,H-2.61):
            bar((0,0,0),(-1,s,6),.44,iron)
            bar((-2.5,0,1.7),(2.21,0,1.7),.42,black)
            bar((0,0,4),(-1.61,0,4),.54,black)
        for u in (-.65,.48):
            with at(length*u,s*w*.65,H+1):
                drum(0,0,0,.87,2.27,metal,7)
                drum(0,0,2,1.41,.67,black,7)
    return length,w,H

def yards(x,y,z,width,height,angle,junk=False):
    # Billowed sail, individual strips of cloth, bolt ropes and battens.
    with at(x,y,z,angle):
        def point(i,j):
            u=i/10;t=j/7
            furl=sin(t*pi)*sin(u*pi)
            taper=(.79+.21*(1-t)) if not junk else (.91+.21*sin(t*pi)-.32*t**4)
            return (width*(u-.5)*taper+(-t*11 if junk else 0),-6.4*furl-1.3*sin(u*pi),
                    t*height-2.81*sin(u*pi)+(10*u*t*t if junk else 0))
        for j in range(7):
            for i in range(10):
                pts=(point(i,j),point(i+1,j),point(i+1,j+1),point(i,j+1))
                c=canvas
                if j==0 or (i in (0,9) and junk):c=fade(band,1.21) if j==0 else fade(canvas,.76)
                face(fade(c,.948+.046*(i%3)),*pts)
                if i%2==0:bar(point(i,j),point(i,j+1),.13,fade(canvas,.77))
            for i in [0,10]:bar(point(i,j),point(i,j+1),.21,wood)
        for j in (range(8) if junk else [0,7]):
            bar(plus(point(0,j),(-2,0,0)),plus(point(10,j),(2,0,0)),.59 if j==7 or junk else .32,wood)
def sailboat(typ):
    l,w,h=shipbody(typ)
    junk=era==0
    with at(-l*.699,0,h-.21):
        slab(0,0,0,l*.48,w*1.42,9.63,chestnut,.73)
        slab(0,0,9.55,l*.51,w*1.59,1.74,teak,.23)
        for s in [-1,1]:
            for i in range(5):
                slab((i-2)*l*.083,s*w*.73,4.61,l*.054,1.56,3.85,pane)
            slab(0,w*.74*s,8.84,l*.49,1,1,bronze)
            rail(0,s*w*.722,11.27,l*.46,3.88,6)
        if junk:hip(l*.49,w*1.51,12,5,teak,.42)
        else:
            with at(-l*.245,0,a=pi/2):
                for j in range(-2,3):
                    slab(j*3.26,.24,5,2.34,1.48,3.48,pane)
                slab(0,.61,4.11,w*1.29,2.11,.52,gold)
            slab(0,0,11,9.74,6.38,1.44,chestnut)
            pipe((0,0,13),(1.5,0,13),2.1,bronze,10)
        pennant(-l*.163,0,11,25,14)
    for s in (-1,1):
        for x in [-.44,-.14,.32,.53]:
            with at(l*x,s*w*.64,h+.24):
                drum(0,0,0,1.97,4.22,chestnut,8)
                for z in [.74,3.63]:drum(0,0,z,2.1,.49,iron,8)
        beam((-l*.91,s*w*.61,h+11),(-l*.48,s*w*.66,h+1.56),.91,teak)
        bar((-l*.91,s*w*.61,h+14),(-l*.48,s*w*.66,h+4.56),.48,gold)
    for j in range(3):
        with at(19-j*14,0,h+.42):
            frame(0,0,0,10,11,1.73,wood)
            for i in range(4):slab(i*2-3,0,1.71,1,10,.53,iron)
    bar((l*.53,0,h),(l*1.37,0,h+16),1.38,teak)
    drum(l*.71,0,h,2.9,6.5,wood,8)
    masts=[[-39,5,45],[-24,24],[0]][typ]
    heights=[[75,108,83],[73,86],[56]][typ]
    for m,(x,H) in enumerate(zip(masts,heights)):
        with at(x,0,h):
            drum(0,0,0,1.78,H+4,chestnut,8,.61)
            drum(0,0,H*.68,4.12,1.27,teak,10)
            pennant(0,0,H,9,13.2)
            if m>0:bar((0,0,H+1),(masts[m-1]-x,0,heights[m-1]+3),.24,black)
            for s in [-1,1]:
                for p in (-7,0,7):
                    bar((p,s*w*.88,1),(0,0,H*.78),.27,wood)
                for j in range(1,11):
                    t=j/13
                    y=s*w*.88*(1-t)
                    bar((-7*(1-t),y,t*H*.78),(7*(1-t),y,t*H*.78),.16,wood)
                bar((0,0,H*.81),(-14,s*w*.81,3),.16,black)
            if junk:
                yards(0,0,H*(.238 if m==0 else .124),l*.65 if m==1 else l*.582,H*(.63 if m==0 else .712),-.346,True)
            else:
                cnt=3 if H>80 else 2
                for j in range(cnt):
                    yards(0,0,H*(.15+.806*j/cnt),w*(2.95-j*.53),H*.755/cnt,-.545+.06*m)
    x=masts[-1]
    for s in [-1,1]:
        bar((l*1.37,0,h+16),(x,s*.4,h+heights[-1]),.34,iron)
        bar((l*.68,w*.72*s,h+1),(x,0,h+heights[-1]*.84),.21,wood)
    a=(l*1.29,0,h+17);b=(x+5,0,h+heights[-1]*.87);c=(x+13,1,h+21)
    mid=((a[0]+b[0]+c[0])/3,-6,(a[2]+b[2]+c[2])/3)
    for p,e in [(a,b),(b,c),(c,a)]:face(canvas,p,mid,e);bar(p,e,.27,teak)
def steamship(typ):
    l,w,h=shipbody(typ)
    x=[-9,-34,-10][typ]
    with at(x,0,h-.2):
        block(0,0,w*2.14,w*1.38,10.21,zinc)
        frame(3,0,9.98,w*1.93,w*1.43,6,cream if typ!=0 else metal)
        frame(4,0,15.65,w*1.86,w*1.46,6,dusk)
        frame(4,0,21.4,w*2.13,w*1.64,1.58,pale)
        for s in [-1,1]:
            rail(0,w*.76*s,9.1,w*2,3,8)
            for i in range(6):slab(i*w*.33-w*.5,s*w*.74,15.4,.74,.83,6.56,zinc)
            for i in range(5):slab(i*w*.35-w*.67,s*w*.69,3.41,2.54,.73,3.35,pane)
        for i in range(6):slab(4+w*.94,i*w*.25-w*.61,15.72,.84,.76,5.9,pale)
        drum(-6,0,22.9,4.1,4.3,zinc,9)
        drum(-6,0,27.1,4.2,6.7,band,10)
        drum(-6,0,33.8,4.27,2.11,ink,10)
        mast(9,0,23,29 if not typ else 19,3.3,typ==2)
        bar((8,-9,39),(8,9,39),.58,black)
        slab(8,0,42,2.41,15,2,metal)
        pennant(-10,0,28,15,12)
        if typ==0:
            for side in (-1,1):
                with at(0,side*13.71,0,a=0 if side==1 else pi):
                    rail(3,0,22.64,33,3.28,11)
                    ladder(12,0,.31,23)
                    for j in range(3):
                        pipe((-9+j*6,0,11.1),(-5+j*6,0,11.1),1.27,linen,8)
                    for j in range(6):slab(j*2-13,.06,5.1,1.18,1.61,1.43,metal)
                bar((-14,side*10,22),(-13,side*10,39),.28,lead)
                pipe((-12,side*7,23),(-12,side*7,29),1.94,pale,8)
            drum(10,5,23,3.54,4,metal,10)
            dome(10,5,27,3.52,white)
    if typ==0:
        for x in (-46,26):
            for j in range(3):
                with at(x+j*4,-2,h):
                    pipe((0,0,0),(-4,0,7),2.13,black,6)
                    slab(-1,0,4,3,17,5,metal)
                    for s in (-1,1):slab(-1,8.54*s,4.52,2.51,.33,3.49,black)
                    for k in (1,5):slab(-1,k*2-6,8.87,3.21,.57,.16,sand)
        for x in [52,-58]:
            with at(x,0,h):
                drum(0,0,.73,7.48,4,metal,10)
                slab(0,0,4.61,13,12,6,pale,1.12,2.21)
                slab(0,0,10.66,5,6,1.13,metal,.4)
                for k in (-1,1):
                    slab(-2,6.12*k,6.57,5.71,.47,1.46,iron)
                    slab(1,6.12*k,5,1.77,.54,3.76,zinc)
                for s in [-1,1]:bar((0,2*s,8),(18*(1 if x>0 else -1),2*s,12),.97,black)
        dish(0,0,h+22,5.11,-1)
        for s in [-1,1]:
            for i in range(4):
                x=16+i*6.11
                frame(x,s*10,h+.1,4.7,4.02,1.21,blue)
                slab(x,s*10,h+1.34,3.46,2.73,.26,metal)
            with at(-30,s*9,h):
                slab(0,0,0,12.89,5.32,3.46,rust,.64,2.27)
                slab(0,0,3.4,10.88,4.93,1.31,white,.24,1.75)
                for j in (-1,1):slab(4*j,0,1,.66,5.55,4.08,black)
        pennant(-l*.93,0,h+3,16,9)
        rail(-73,0,h+3,6,3.3,4)
    else:
        for j in range(3 if typ==1 else 1):
            for i in range(3):
                with at(19*j-2 if typ==1 else 13,7*(i-1),h):
                    for layer in range(2 if typ==1 else 1):
                        c=[red,blue,drab,old,teak][(i+j+layer)%5]
                        slab(0,0,layer*7.34,18,6.89,7,c,.37)
                        for k in range(7):slab(k*2.5-7.5,0,layer*7.34+1,.6,7.32,5.37,fade(c,.7))
def fleet():
    names=[['Jade flagship','Coastal junk','Fishing dhow'],['Royal frigate','Trading brig','Packet sloop'],['Escort destroyer','Container ship','Harbor tug']][era]
    for typ,(x,y,a) in enumerate([(1072,594,-.37),(831,637,.39),(1206,375,-.65)]):
        group(names[typ],100+typ)
        with lot(x,y,a):
            if era==2:steamship(typ)
            else:sailboat(typ)
if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
    for age in map(int,[s for s in args if s!='--parcels'] or ['0','1','2']):build_tide(age)
