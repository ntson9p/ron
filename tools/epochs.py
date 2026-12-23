"""Iron Meridian. Build original geometry and render aligned color, height and sun passes."""
import sys, math
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent))
import estates as E
from estates import (box,mesh,shift,quad,cylinder,rod,line,ball,r,vary,dye,pi,sin,cos,Vector)
E.OUT=E.ROOT/'assets'/'meridian'
E.CACHE=E.ROOT/'build'/'foundry-cache'
E.MODELS=E.ROOT/'build'/'meridian-models'
for path in [E.OUT,E.CACHE,E.MODELS]:path.mkdir(parents=True,exist_ok=True)
E.CATALOG="Epochs"
names="citadel duomo temple works offices cortile hangar bastion coil triumph spire".split()
E.DESIGNS=[(n,*d[1:]) for n,d in zip(names,E.DESIGNS)]

def surface(mat,bg,sun):
    # Differential erosion at three scales, runoff down the stone and a fine normal field.
    nodes=mat.node_tree.nodes;link=mat.node_tree.links.new
    def node(t):return nodes.new('ShaderNode'+t)
    geo=node("NewGeometry").outputs["Position"]
    def noise(coord,scale,detail):
        q=node("TexNoise")
        q.inputs["Scale"].default_value=scale;q.inputs["Detail"].default_value=detail
        q.inputs["Roughness"].default_value=.69
        link(coord,q.inputs["Vector"])
        return q.outputs["Fac"]
    def op(a,typ,b):
        q=node("Math");q.operation=typ
        for i,x in enumerate([a,b]):
            if isinstance(x,(float,int)):q.inputs[i].default_value=x
            else:link(x,q.inputs[i])
        return q.outputs[0]
    scaled=node('VectorMath');scaled.operation='MULTIPLY'
    link(geo,scaled.inputs[0]);scaled.inputs[1].default_value=(2.9,2.9,.39)
    grime=noise(scaled.outputs[0],3,4)
    salt=noise(geo,17,4)
    grain=noise(geo,87,2)
    speckle=op(op(grime,'MULTIPLY',1.77),'ADD',op(salt,'MULTIPLY',1.49))
    speckle=op(op(speckle,'ADD',op(grain,'MULTIPLY',1.6)),'SUBTRACT',1.42)
    speckle=op(speckle,'MAXIMUM',.143)
    shade=nodes.get('Principled BSDF')
    pigment=next(t for t in nodes if t.type=='VERTEX_COLOR')
    rgb=pigment.outputs['Color']
    split=node("SeparateXYZ");link(rgb,split.inputs[0])
    # Blue-green laminates catch the sky, bare steel catches a narrower highlight.
    coat=op(op(split.outputs[2],"SUBTRACT",split.outputs[0]),'GREATER_THAN',.049)
    power=op(op(coat,"MULTIPLY",-.64),'ADD',.87)
    link(power,shade.inputs["Roughness"])
    link(op(coat,"MULTIPLY",.42),shade.inputs["Metallic"])
    shade.inputs["Specular IOR Level"].default_value=.34
    mix=node('MixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=1
    link(rgb,mix.inputs[1]); link(speckle,mix.inputs[2]);link(mix.outputs[0],shade.inputs["Base Color"])
    bump=node('Bump');bump.inputs['Strength'].default_value=.52;bump.inputs['Distance'].default_value=.022
    link(op(grain,"ADD",salt),bump.inputs['Height']);link(bump.outputs[0],shade.inputs['Normal'])
    link(rgb,shade.inputs['Emission Color'])
    link(op(split.outputs[2],'GREATER_THAN',1.1),shade.inputs['Emission Strength'])
    bg.inputs[0].default_value=(.50,.65,.87,1);bg.inputs[1].default_value=.61
    sun.energy=4.6;sun.angle=.07;sun.color=(1,.887,.744)
E.finish_material=surface
cream='cdc4af';chalk='ddd6c5';oak='594337';ash='625f57';slate='434646';char='242424'
stone='918876';brass='957046';moss='686b56';steel='596266';oxide='72523c';zinc='9a9c93'
pane='364f5e';lit=(.58,1.93,2.49);copper='5a776e';tile='884b35';iron='333538'

def band(x,y,z,w,d,h,c=cream,amount=.1):
    for i,(a,b) in enumerate([(.2,.2),(.43,.47),(1,.17),(.77,.16)]):
        box(x,y,z,w+a*amount,d+a*amount,h*b,dye(c,[.6,.91,1,.85][i]));z+=h*b

def wall(w,d,h,c,step=.137):
    box(0,0,0,w-.01,d-.01,h,dye(c,.51))
    count=round(h/step);dz=h/count
    for f in range(count):
        col=dye(c,.79+.24*min(1,f/4))
        for x,y,l,a in [(0,-d/2,w,0),(w/2,0,d,pi/2)]:
            with shift(x,y,f*dz,a):
                u=-l/2
                while u<l/2-.01:
                    k=min(l/2-u,dz*r.uniform(1.45,2.98))
                    if l/2-u-k<.08:k=l/2-u
                    box(u+k*.5,0,0,k-.005,r.uniform(.016,.047),dz-r.uniform(.004,.012),vary(col,.31))
                    u+=k

def slats(x,y,z,w,h,n,c):
    for j in range(n):
        box(x+(j-(n-1)*.5)*w/n,y,z,w/n*.87,.031,h,vary(c))
def port(x,y,z,w,h,gate=False,c=cream):
    a=w/2;th=w*.127;v=z+h-a
    box(x,y-.012,z,w,.044,h-a,char)
    if gate:slats(x,y-.042,z,w,h-a,round(w*15),oak)
    for i in range(15):
        def p(t,rad,off):return (x+cos(t*pi/15)*rad,y-off,v+sin(t*pi/15)*rad)
        mesh([(x,y-.035,v),p(i,a,.035),p(i+1,a,.035)],[(0,1,2)],char)
        q=[p(j,k,f) for f in [.012,.094] for j,k in [(i,a),(i+.986,a),(i+.986,a+th),(i,a+th)]]
        mesh(q,[(4,5,6,7),(0,1,5,4),(2,3,7,6)],vary(c,.22))
    for k in [-1,1]:
        box(x+k*(a+th*.5),y-.047,z,th,.09,h-a,c)
        if gate:
            for t in [.2,.83]:box(x+k*a*.53,y-.062,z+t*(h-a),a*.77,.031,.038,iron)
def steps(w,y,n,z,c=stone):
    for i in range(n):box(0,y+i*.141,0,w-.048*i,.198,z*(i+1)/n,vary(c,.12))
def pitched(w,d,h,c):
    # Overlapping courses of clay or slate on two pitched slopes.
    for k in [-1,1]:
        x=w/2;y=d*.5
        quad((-x,0,h),(x,0,h),(x,k*y,0),(-x,k*y,0),dye(c,.47))
        rows=int(y*10)
        for i in range(rows):
            v=i/rows; u=(i+1.056)/rows
            a=-x
            while a<x-.002:
                b=min(x,a+r.uniform(.056,.123))
                p=r.uniform(.008,.024)
                quad((a,k*y*v,h*(1-v)+.01),(b,k*y*v,h*(1-v)+.01),(b,k*y*u,h*(1-u)+p),(a,k*y*u,h*(1-u)+p),vary(c,.38))
                a=b
        box(0,k*y,-.044,w,.055,.069,oxide)
    for s in [-1,1]:
        mesh([(s*x,-y,0),(s*x,y,0),(s*x,0,h)],[(0,1,2)],stone)
    line(-x,0,h,x,0,h,.047,c)

def column(x,y,z,a,h,c):
    with shift(x,y,z):
        box(0,0,0,a*2.69,a*2.69,.087,c)
        for j in range(4):cylinder(0,0,.088+j*.035,a*(1.265-.057*j),.035,c,n=24)
        for i in range(9):
            t=i/9;u=(i+1)/9
            def rad(t):return a*(1-.174*t+.04*sin(t*pi))
            cylinder(0,0,.222+(h-.497)*t,rad(t),(h-.497)/9-.004,vary(c,.104),rad(u),28)
        for j in range(20):
            u=2*pi*j/20
            rod((a*cos(u),a*sin(u),.194),(.826*a*cos(u),.826*a*sin(u),h-.26),.0115,c,n=5)
        for j in range(4):cylinder(0,0,h-.29+.05*j,a*(.994+.125*j),.05,c,n=24)
        box(0,0,h-.096,a*2.853,a*2.853,.096,c)
def temple():
    for j in range(6):
        box(0,.015,0,7.842-.153*j,4.414-.141*j,.071*(1+j),vary(cream,.135))
    with shift(0,.223,.424):wall(5.79,1.968,2.146,'bfb398',.228)
    box(0,-.83,.424,1.286,.227,1.833,cream)
    slats(0,-.965,.424,.986,1.643,15,oxide)
    for x in [-2.262,-1.43,1.43,2.262]:box(x,-.815,1.363,.36,.088,.873,'673d2b')
    for k in [-1,1]:
        for i in range(10):column((i-4.5)*.727,1.531*k,.426,.152,2.34,vary(cream,.136))
        for i in [-1,0,1]:column(3.2715*k,.768*i,.426,.152,2.34,vary(cream,.136))
    band(0,0,2.758,7,3.584,.21)
    box(0,0,2.969,6.987,3.561,.294,stone)
    for x,y,a,n in [(0,-1.804,0,35),(3.492,0,pi/2,18)]:
        with shift(x,y,2.98,a):
            for j in range(n):
                u=(j-(n-1)/2)*.195
                box(u,0,0,.174,.048,.277,vary(cream))
                if j%2:
                    for f in [-1,0,1]:box(u+.044*f,-.022,0,.031,.039,.263,stone)
    band(0,0,3.263,7.17,3.749,.166)
    with shift(0,0,3.414,pi/2):pitched(3.899,7.281,1.035,'8c6348')
    mesh([(-3.645,-1.96,3.42),(3.645,-1.96,3.42),(0,-1.96,4.472)],[(0,1,2)],stone)
    box(0,-1.966,3.394,7.408,.155,.092,chalk)
    for s in [-1,1]:
        for k in range(3):line(0,-1.991,4.442+k*.044,3.702*s,-1.991,3.378+k*.044,.044,vary(cream))
        for k in range(1,12):
            x=k*.251;h=.77-.222*x
            ball(s*x,-2.026,3.466+.381*h,.13,.067,.411*h,vary(cream))
            ball(s*x,-2.047,3.486+.84*h,.063,.069,.077,vary(cream))
    for j in range(19):line(0,-2.052,3.768,.577*cos(j*pi/18),-2.052,3.768+.45*sin(j*pi/18),.023,brass)
    ball(0,-2.085,3.733,.19,.113,.206,cream,12)

def turret(x,y,rad,H,cap=False):
    with shift(x,y):
        cylinder(0,0,0,rad*1.097,H,ash,rad*.935,36)
        rows=round(H/.113)
        for j in range(rows):
            a=rad*(1.11-.15*j/rows);dz=H/rows
            count=int(a*24)
            for i in range(count):
                at=(i+.49*(j%2))*2*pi/count
                with shift(a*sin(at),-a*cos(at),j*dz,at):
                    box(0,0,0,2*a*sin(pi/count)-.006,.058,dz-.006,vary(stone,.33))
            if j in [5,rows//2,rows-2]:cylinder(0,0,j*dz,a+.045,.062,stone,n=36)
        for j in range(8):
            at=j*pi/4
            with shift(0,0,0,at):
                for t in [.31,.696]:
                    u=rad*(1.11-t*.15)+.03
                    box(0,-u,H*t,.058,.042,.401,char)
                    box(0,-u,H*t+.222,.156,.044,.044,char)
        for j in range(24):
            with shift(0,0,H-.351,j*pi/12):
                for i in range(3):box(0,-rad-.041*i,.11*i,.086,.138,.115,vary(stone))
        cylinder(0,0,H-.05,rad+.14,.142,stone,n=32)
        cylinder(0,0,H+.08,rad+.135,.064,'4d4940',n=32)
        if cap:
            for j in range(24):
                cylinder(0,0,H+.108+j*.078,(rad+.22)*(1-j/24),.087,vary(slate,.245),(rad+.22)*(1-(j+1)/24),24)
            cylinder(0,0,H+1.97,.015,.531,iron)
            ball(0,0,H+2.16,.068,.068,.094,brass)
        else:
            for j in range(14):
                with shift(0,0,H+.132,j*pi/7):
                    box(0,-rad,.0,.412,.229,.129,vary(stone))
                    box(0,-rad,.119,.243,.227,.31,vary(stone))
                    box(0,-rad,.425,.258,.236,.046,cream)

def lancet(x,y,z,w,h):
    box(x,y,z,w,.053,h,char)
    for k in [-1,1]:box(x+k*(w/2+.037),y-.012,z,.077,.081,h,stone)
    box(x,y-.024,z-.045,w+.164,.134,.051,cream)
    box(x,y-.018,z+h,w+.159,.11,.073,stone)
    for j in range(3):box(x+(j-1)*.084,y-.041,z,.013,.032,h,oak)
def curtain(length,h):
    wall(length,.638,h,stone,.142)
    for y in [-.36,.35]:
        box(0,y,h-.422,length,.123,.083,stone)
        for j in range(10):
            x=(j-4.5)*length/10
            box(x,y,h,.304,.171,.348,vary(stone,.23))
            box(x,y,h+.349,.312,.195,.046,cream)
            if j%2==0:box(x,y,h-.971,.039,.094,.326,iron)

def citadel():
    with shift(0,.722):
        wall(3.883,3.599,5.174,'8d8677')
        for x,y,l,a in [(0,-1.837,3.63,0),(1.954,0,3.581,pi/2)]:
            with shift(x,y,0,a):
                for j in range(6):
                    for z in [2.969,4.111]:lancet((j-2.5)*.539,0,z,.212,.593)
                for j in range(17):box((j-8)*.205,0,4.916,.108,.139,.254,stone)
        for z in [2.714,3.86,5.104]:band(0,0,z,3.974,3.675,.132,stone)
        with shift(0,0,5.302):pitched(4.009,3.891,1.625,'414448')
        for k in [-1,1]:
            for u in [-1,1]:
                turret(k*1.919,u*1.731,.32,5.366,True)
            box(k*1.16,.215,6.64,.286,.405,.771,stone)
            box(k*1.16,.215,7.381,.337,.447,.099,ash)
    for k in [-1,1]:
        with shift(2.815*k,.102,0,pi/2):curtain(4.693,2.227)
        for t in [-1,1]:turret(2.57*k,.12+2.223*t,.71,3.105 if t<0 else 3.79,t>0)
    with shift(0,2.596):curtain(4.338,2.202)
    for k in [-1,1]:
        with shift(k*1.746,-2.067):curtain(1.929,2.242)
    with shift(0,-2.087):
        wall(2.119,1.281,3.077,'999183')
        port(0,-.672,.09,1.047,1.826,True,stone)
        for k in [-1,1]:
            lancet(k*.466,-.68,2.249,.218,.474)
            box(k*.905,-.705,.0,.206,.202,3.5,stone)
            for j in range(3):box(k*.905,-.724,.23+j*1.26,.273,.243,.074,cream)
        band(0,0,3.011,2.271,1.413,.146,stone)
        for j in range(6):box((j-2.5)*.364,-.591,3.153,.209,.224,.393,stone)
        steps(1.586,-1.123,3,.121)
    for x in [1.903,-1.903]:
        for j in range(4):E.ivy(x+.093*j,-2.694,0,r.uniform(.91,2.079),.088)

def bastion():
    with shift(-.276,.255):
        wall(3.363,3.338,5.494,'988d78',.169)
        band(0,0,.098,3.578,3.501,.184,stone)
        box(0,0,5.379,3.851,3.851,.162,ash)
        band(0,0,3.226,3.432,3.424,.125,stone)
        port(0,-1.702,.327,.923,1.717,True,stone)
        steps(1.36,-2.62,6,.356)
        for k in [-1,1]:
            for s in [-1,1]:box(1.829*k,1.829*s,5.38,.361,.361,.988,stone)
        for a in [0,pi/2,pi,1.5*pi]:
            with shift(0,0,0,a):
                for x in [-1.527,1.527]:
                    box(x,-1.714,0,.272,.236,4.984,ash)
                    for i in range(21):box(x,-1.756,i*.229,.286,.241,.221,vary(stone))
                for i in range(4):lancet((i-1.5)*.591,-1.714,3.916,.228,.884)
                for i in range(14):
                    for j in range(3):box((i-6.5)*.241,-1.741-j*.064,4.988+.127*j,.129,.192,.132,vary(stone))
                box(0,-1.889,5.365,3.867,.253,.473,stone)
                for j in range(7):
                    x=(j-3)*.555
                    box(x,-1.898,5.837,.309,.222,.497,vary(stone))
                    box(x,-1.898,6.33,.337,.268,.073,cream)
        with shift(0,.356,5.51):pitched(2.549,2.356,.978,slate)
    turret(1.482,.866,.682,5.894,True)
    for j in range(6):E.ivy(-1.941+.05*j,-1.516,0,r.uniform(1.5,3.7),.185)

def arcade(w,y,n,z,height,c):
    for i in range(n):
        x=((i+.5)/n-.5)*w;a=w/n*.617
        port(x,y,z,a,height,False,c)
        box(x,y-.064,z,.023,.056,height,brass)
        box(x,y-.059,z+height-a*.5,a,.051,.039,oxide)
        box(x,y-.079,z-.063,a*1.321,.187,.088,cream)
        box(x,y-.036,z+(height-a*.5)*.404,a,.056,.037,oak)
def cortile():
    wall(6.927,4.382,4.348,'b29977',.282)
    for z,h in [(.103,.161),(1.382,.111),(2.998,.081),(4.171,.262)]:
        band(0,0,z,7.078,4.535,h,stone,.292)
    for x,y,a,n,L in [(0,-2.236,0,9,6.708),(3.51,0,pi/2,6,4.157)]:
        with shift(x,y,0,a):
            arcade(L,0,n,1.793,.978,cream)
            arcade(L,0,n,3.331,.637,stone)
            for i in range(n):
                t=L*((i+.5)/n-.5)
                port(t,0,.102,L/n*.659,1.067,True,stone)
                for j in [-1,1]:line(t+j*.301,-.122,2.871,t,-.122,3.038,.032,cream)
            for j in range(n*5):box(L*((j+.5)/(n*5)-.5),-.105,4.007,.064,.203,.224,cream)
    with shift(0,-2.151):
        box(0,-.23,1.519,2.22,.448,.081,cream)
        for i in range(24):cylinder((i-11.5)*.085,-.394,1.59,.024,.329,stone)
        box(0,-.399,1.913,2.08,.074,.054,cream)
    with shift(0,0,4.464):pitched(7.349,4.911,1.117,tile)
    for x in [-2.627,1.824,2.358]:
        box(x,.439,5.26,.226,.255,.774,stone)
        box(x,.439,5.974,.279,.312,.089,oxide)
        cylinder(x,.439,6.058,.075,.216,tile)
    for k in [-1,1]:E.ivy(k*3.123,-2.363,0,1.978,.117)
def duomo():
    # Octagonal ribbed cupola with lantern over a striped marble crossing.
    box(0,.838,0,4.735,4.877,2.782,'b0a990')
    box(0,-2.154,0,4.753,1.909,2.746,cream)
    for z in [.189,.364,1.793,2.257,2.442,2.686]:
        box(0,.092,z,4.826,6.43,.046,moss)
    band(0,.075,2.736,4.942,6.478,.145)
    with shift(0,-1.901,2.892,pi/2):pitched(2.75,5.04,1.11,tile)
    with shift(2.417,.27,0,pi/2):
        for j in range(6):
            x=(j-2.5)*.917
            port(x,0,.672,.444,1.354,False,moss)
            box(x+.442,0,0,.094,.17,2.752,cream)
    with shift(0,-3.255):
        box(0,.019,0,4.732,.302,2.751,'c3bfad')
        mesh([(-2.407,0,2.725),(2.407,0,2.725),(0,0,4.109)],[(0,1,2)],cream)
        for k in [-1,1]:
            for t in [0,.125]:
                line(0,-.109,4.067-t,k*2.494,-.109,2.729-t,.062,stone if t==0 else moss)
            for j in range(2):
                x=k*(1.108+.845*j)
                for z in [.446,1.828]:
                    box(x,0,z,.691,.228,.694,moss)
                    box(x,-.122,z+.069,.573,.028,.554,chalk)
                    box(x,-.147,z+.147,.408,.029,.397,stone)
            for j in range(4):
                x=k*(.599+.57*j)
                box(x,-.01,0,.107,.31,2.897,cream)
                for z in [.345,1.352,2.563,2.886]:box(x,-.095,z,.134,.232,.067,moss)
                cylinder(x,-.08,2.893,.084,.395,cream,.003)
        for z in [.159,1.415,1.56,2.743]:box(0,0,z,4.775,.293,.059,moss)
        for k in [-1,0,1]:port(k*1.526,-.147,.158,.735 if k==0 else .582,1.765 if k==0 else 1.356,True,stone)
        for rad,off,c in [(.626,.174,moss),(.571,.213,cream),(.489,.247,char)]:
            rod((0,-off,2.704),(0,-off-.063,2.704),rad,c,n=40)
        for j in range(26):
            a=2*pi*j/26
            line(0,-.354,2.704,cos(a)*.493,-.354,2.704+sin(a)*.493,.016,cream)
        rod((0,-.336,2.704),(0,-.393,2.704),.149,stone,n=20)
        steps(4.572,-.344,3,.162,cream)
    with shift(0,.772):
        def octagon(z,rad,h,c,top=None):
            if top==None:top=rad
            v=[(R*cos(pi/4*i+pi/8),R*sin(pi/4*i+pi/8),Z) for Z,R in [(z,rad),(z+h,top)] for i in range(8)]
            mesh(v,[(j,(j+1)%8,8+(j+1)%8,8+j) for j in range(8)]+[tuple(range(8,16))],c)
        octagon(2.724,2.153,1.427,'c2b599')
        for z in [2.912,3.082,4.052,4.196]:octagon(z,2.222,.084,moss if z==3.082 else cream)
        for i in range(8):
            with shift(0,0,0,i*pi/4):
                rod((0,-1.919,3.636),(0,-2.057,3.636),.417,cream,n=32)
                rod((0,-2.047,3.636),(0,-2.095,3.636),.32,iron,n=32)
                for j in range(14):
                    a=pi*j/7;line(0,-2.118,3.636,.303*cos(a),-2.118,3.636+.302*sin(a),.016,brass)
                for k in [-1,1]:box(k*.714,-2.039,2.81,.196,.22,1.371,stone)
        def profile(t):return 4.275+2.563*t,2.159-1.71*t**1.96
        for j in range(33):
            z,a=profile(j/33);z2,b=profile((j+1)/33)
            octagon(z,a+.009,z2-z+.003,vary(tile,.114),b)
            for i in range(8):
                t=(i+.5)*pi/4
                line(a*cos(t),a*sin(t),z,b*cos(t),b*sin(t),z2,.064,cream)
        octagon(6.814,.534,.17,cream)
        cylinder(0,0,6.952,.31,.576,ash)
        for j in range(8):cylinder(.378*cos(pi*j/4),.378*sin(pi*j/4),6.957,.053,.594,cream)
        cylinder(0,0,7.518,.494,.091,cream)
        cylinder(0,0,7.609,.423,.518,copper,.071)
        cylinder(0,0,8.1,.027,.355,brass)
        ball(0,0,8.246,.091,.091,.11,brass)
def triumph():
    # Three proper open stone vaults with inset archivolts.
    box(0,0,0,7.348,3.487,.177,stone)
    for x,w in [(-2.982,1.234),(-1.381,.847),(1.381,.847),(2.982,1.234)]:
        with shift(x,0):wall(w,2.008,3.329,stone,.226)
        for z,h in [(0,.198),(1.619,.127),(3.063,.176)]:band(x,0,z,w+.054,2.087,h,cream)
        column(x,-1.33,.171,.193,3.236,cream)
        column(x,1.33,.171,.193,3.236,cream)
    for x,a,h in [(0,.978,2.004),(-2.082,.44,1.51),(2.082,.44,1.51)]:
        for i in range(25):
            def vert(j,y,k):
                b=pi*j/25
                return(x+a*cos(b),y,h+sin(b)*a if k==0 else 3.45)
            mesh([vert(j,y,k) for y in [-.986,.986] for j,k in [(i,0),(i+1,0),(i+1,1),(i,1)]],[(0,1,2,3),(0,1,5,4),(4,5,6,7)],vary(stone,.129))
            def v(j,s):return (x+s*cos(j*pi/25),-1.067,h+s*sin(j*pi/25))
            quad(v(i,a),v(i+.969,a),v(i+.969,a+.147),v(i,a+.147),vary(cream,.242))
    band(0,0,3.333,7.224,3.126,.249,cream)
    with shift(0,0,3.58):wall(7.039,2.799,1.043,'ac9c80',.32)
    for x in [-2.974,-1.43,1.43,2.974]:
        box(x,-1.417,3.623,.472,.219,.919,cream)
    box(0,-1.505,3.697,2.308,.134,.786,stone)
    for j in range(5):slats(0,-1.586,3.774+.13*j,2.127-.146*j,.044,21,ash)
    band(0,0,4.603,7.314,3.13,.313,cream)
    for x in [-2.966,-1.467,1.467,2.966]:
        box(x,-1.171,4.874,.549,.585,.303,stone)
        box(x,-1.173,5.172,.436,.459,.094,cream)
        cylinder(x,-1.173,5.26,.203,.096,brass,n=16)
        cylinder(x,-1.173,5.352,.156,.197,ash,.093,14)
        cylinder(x,-1.173,5.516,.115,.284,ash,.225,18)
        cylinder(x,-1.173,5.796,.228,.091,brass,.133,18)
        cylinder(x,-1.173,5.866,.136,.162,ash,.072,18)
        cylinder(x,-1.173,6.021,.171,.037,stone,n=16)
    steps(7.447,-2.184,4,.164)
    for j in range(11):E.ivy(-3.341+.028*j,-1.295,0,r.uniform(.55,1.763),.133)

def parapet(w,d,z,h,c=zinc):
    for t in [-1,1]:
        box(0,t*(d-.081)/2,z,w,.082,h,c)
        box(t*(w-.081)/2,0,z,.082,d,h,c)
def rail(w,y,z,h=.348):
    for i in range(1,3):box(0,y,z+.5*h*i,w,.022,.024,zinc)
    n=int(w*2)+1
    for i in range(n+1):box((i/n-.5)*w,y,z,.024,.023,h,steel)
def vent(x,y,z,w,d,h):
    box(x,y,z,w,d,h,vary(zinc))
    for k in [-1,1]:
        with shift(x+k*w*.235,y,z+h):
            a=min(w*.19,d*.401)
            cylinder(0,0,0,a+.033,.031,steel,n=18)
            cylinder(0,0,.029,a,.014,char,n=18)
            for i in range(-6,7):
                box(0,a*i*.141,.044,2*a*math.sqrt(1-(i*.141)**2),.013,.017,ash)
    for j in range(5):box(x,y-d*.5,z+h*(j*.137+.212),w*.843,.044,.017,iron)
def aerial(x,y,z,h):
    for j in range(3):cylinder(x,y,z+h*j/3,.04-.011*j,h/3,steel)
    for i in range(3):
        t=i*2*pi/3
        line(x,y,z+h*.52,x+.42*cos(t),y+.42*sin(t),z,.009,iron)
    cylinder(x,y,z+h,.027,.057,'ed4d12')
def curtainwall(w,d,H,n):
    box(0,0,0,w,d,H,iron)
    for x,y,a,L in [(0,-d/2,0,w),(w/2,0,pi/2,d)]:
        with shift(x,y,0,a):
            steps=round(L/.272)
            for i in range(n):
                z=i*H/n
                box(0,0,z,L,.127,.057,zinc)
                box(0,-.051,z+.067,L,.042,.078,steel)
                for k in range(steps):
                    x=L*((k+.5)/steps-.5)
                    c=dye(pane,(.63+.126*i+sin(.891*k+.44*i)*.269)*r.uniform(.74,1.54))
                    if r.random()<.046:c='ab977c'
                    box(x,-.022,z+.153,L/steps-.011,.041,H/n-.161,c)
                    if r.random()<.37:box(x,-.046,z+H/n-.088,L/steps-.018,.016,.071,steel)
            for i in range(steps+1):
                box(L*(i/steps-.5),-.054,.0,.019,.062,H,iron if i%4 else zinc)
    box(0,0,H,w+.122,d+.122,.074,ash)
    parapet(w+.112,d+.112,H+.067,.168)
def offices():
    box(0,0,0,6.867,5.203,.169,'7e807b')
    with shift(-.52,.136,.166):
        curtainwall(5.446,3.717,5.522,10)
        box(-1.514,.424,5.591,1.461,1.784,.628,zinc)
        vent(.632,-.75,5.593,1.82,.791,.334)
        vent(1.399,.332,5.593,1.387,.754,.312)
        for t in [-1,1]:line(-.891,.051+.25*t,5.756,.911,.051+.25*t,5.756,.047,steel)
        aerial(-1.578,.508,6.211,1.314)
    with shift(2.43,.943,.16):
        wall(1.762,3.155,6.181,'868780',.518)
        for i in range(11):
            box(.897,.052,.318+.51*i,.051,.565,.279,pane)
            box(.897,.052,.294+.51*i,.082,.742,.032,iron)
        parapet(1.86,3.2,6.181,.179)
        vent(0,0,6.193,1,.878,.323)
    box(-.57,-2.106,.924,3.41,.96,.09,zinc)
    for k in [-1,1]:box(-.57+1.48*k,-2.463,.171,.062,.079,.813,steel)
    for j in range(8):cylinder(-2.627+j*.593,-2.591,.07,.039,.224,iron)
def corrugated(x,y,z,w,d,h,c):
    box(x,y,z,w,d,h,c)
    for i in range(round(w/.091)):
        box(x-w/2+i*.091,y-d/2,z,.027,.042,h,vary(c))
    for i in range(round(d/.105)):
        box(x+w/2,y-d/2+i*.105,z,.037,.027,h,vary(c))
def works():
    with shift(-.81,-.55):
        wall(5.229,3.733,2.593,'844e39',.092)
        for x,y,a,L in [(0,-1.883,0,5.19),(2.611,0,pi/2,3.718)]:
            with shift(x,y,0,a):
                for i in range(6):
                    u=L*((i+.5)/6-.5)
                    box(u,0,1.314,L/6*.834,.065,.827,iron)
                    for j in range(4):
                        for k in range(3):box(u+L*.033*(k-1),-.042,1.341+j*.199,L*.03,.022,.188,vary(pane,.62))
                    box(u+L/12,0,0,.094,.145,2.564,'774731')
        box(0,-1.894,0,1.493,.146,1.318,iron)
        for j in range(16):box(0,-1.977,.072*j,1.299,.042,.069,vary(steel))
        box(0,-2.012,1.301,2.046,.257,.076,zinc)
        for j in range(3):
            with shift(0,-1.243+j*1.247,2.661):
                pitched(5.447,1.287,.356,'515857')
                for k in range(12):
                    for t in [-1,1]:line(-2.6+k*.471,0,.39,-2.6+k*.471,.635*t,.032,.024,zinc)
    with shift(2.612,-.421):
        corrugated(0,0,0,1.597,3.767,1.753,steel)
        vent(0,-.772,1.756,1.31,1.153,.379)
        vent(0,.722,1.756,1.31,.922,.315)
    for k in [-1,1]:
        x=1.479*k
        cylinder(x,1.744,0,.625,6.374,'6a5345',.334,32)
        for j in range(39):
            z=j*.164;rad=.654-z*.046
            c=stone if j in [30,31,32,36,37] else '8e533c'
            cylinder(x,1.744,z,rad,.161,vary(c,.185),rad-.007,36)
        for j in [1.974,3.52,5.109]:
            a=.795-j*.046
            cylinder(x,1.744,j,a,.086,steel,n=28)
            for i in range(20):
                t=i*pi*.1;u=t+pi*.1
                line(x+a*cos(t),1.744+a*sin(t),j+.072,x+a*cos(t),1.744+a*sin(t),j+.336,.012,iron)
                line(x+a*cos(t),1.744+a*sin(t),j+.336,x+a*cos(u),1.744+a*sin(u),j+.336,.013,zinc)
        cylinder(x,1.744,6.39,.338,.155,steel,n=32)
        cylinder(x,1.744,6.55,.288,.015,char,n=32)
        for j in [-1,1]:line(x+.128*j,1.105,.116,x+.128*j,1.363,6.502,.011,iron)
        for j in range(50):box(x,1.105+j*.0052,j*.129,.274,.023,.021,zinc)
    for j in range(4):line(-2.624,1.34+j*.212,.51,3.189,1.34+j*.212,.51,.097,steel)
    for j in range(4):cylinder(2.996,1.332+j*.313,0,.155,.84,oxide)

alloy='afb3af';ceramic='b9b9ae';armor='4b5359';seal='191f23';orange='b75820'
def panel(x,y,z,w,d,h,b,c,trim=.0):
    def ring(z,w,d,b):
        return [(x+i,y+j,z) for i,j in [(-w/2+b,-d/2),(w/2-b,-d/2),(w/2,-d/2+b),(w/2,d/2-b),(w/2-b,d/2),(-w/2+b,d/2),(-w/2,d/2-b),(-w/2,-d/2+b)]]
    mesh(ring(z,w,d,b)+ring(z+h,w-trim,d-trim,b),
         [tuple(range(7,-1,-1)),tuple(range(8,16))]+[(i,(i+1)%8,(i+1)%8+8,8+i) for i in range(8)],c)
def louvre(x,y,z,w,d,n):
    box(x,y,z,w,d,.021,seal)
    for i in range(n):box(x+w*((i+.5)/n-.5),y,z+.021,w/n*.51,d,.032,vary(steel))
def containers(x,y,z,n):
    for j in range(n):
        c=r.choice([steel,oxide,'615f4e','7e5033'])
        box(x,y,z+j*.382,.897,.426,.367,c)
        for i in range(12):box(x+(i-5.5)*.07,y-.213,z+j*.382,.019,.02,.353,dye(c,.61))
        for k in [-1,1]:
            box(x+.456,y+k*.179,z+j*.382,.014,.017,.352,zinc)
def hangar():
    panel(0,.04,0,6.898,5.411,.232,.32,steel)
    panel(0,.41,.222,6.295,4.6,2.329,.287,armor,.282)
    for i in range(18):box(0,-1.903,.179+i*.112,3.66,.059,.109,vary(steel,.19))
    panel(0,.292,2.544,6.41,4.401,.374,.473,zinc,.266)
    for k in [-1,1]:
        x=k*2.332
        panel(x,.06,.15,1.165,5.17,2.731,.159,iron,.072)
        for i in range(3):
            y=-1.456+1.492*i
            panel(x,y,.511,1.334,1.423,2.614,.092,vary(alloy,.081),.129)
            louvre(x,y,3.131,.621,.904,9)
            box(k*3.019,y,1.769,.083,1.014,.242,oxide)
            box(k*3.051,y,1.837,.044,.733,.045,lit)
        panel(x,-2.214,.211,1.405,.683,1.026,.079,steel,.198)
        box(x,-2.434,1.454,.412,.082,1.162,orange)
        for s in [-1,1]:box(x+s*.323,-2.449,1.611,.047,.056,.962,lit)
        for t in range(17):box(k*1.412,-1.781+.218*t,2.918,.325,.174,.09,armor)
        line(k*1.019,-1.572,2.981,k*1.019,1.856,2.981,.062,steel)
    panel(0,-1.997,2.218,3.756,.647,.337,.089,zinc)
    box(0,-2.326,2.287,3.502,.034,.043,lit)
    panel(0,.821,2.911,2.022,2.452,.539,.162,steel,.131)
    vent(0,1.21,3.454,1.737,.982,.224)
    louvre(0,.035,3.453,1.643,.401,28)
    aerial(-2.319,1.628,3.182,1.803)
    containers(2.958,-2.523,.03,2)

def coil():
    for rad,h,z,c in [(2.653,.187,0,steel),(2.389,.236,.17,armor),(1.91,.238,.39,seal),(1.883,.188,.617,zinc),(1.587,.322,.794,iron)]:
        cylinder(0,0,z,rad,h,c,n=36)
    for i in range(14):
        with shift(0,0,0,i*pi/7):
            panel(0,-2.14,.181,.93,.848,.431,.093,vary(steel),.159)
            box(0,-2.473,.463,.574,.072,.107,alloy)
            for a in range(4):box((a-1.5)*.127,-2.114,.611,.054,.273,.04,iron)
    with shift(0,0,0,-.248):
        panel(0,.257,.986,3.04,2.588,1.084,.399,steel,.451)
        panel(0,.269,2.071,2.433,1.683,.32,.143,alloy,.127)
        vent(0,.73,2.39,1.377,.522,.163)
        louvre(0,-.206,2.395,1.209,.421,18)
        for k in [-1,1]:
            x=.738*k
            def p(t):return (x,-.576-t,1.55+t*.566)
            for start,end,a,c in [(0,1.034,.299,seal),(.3,1.528,.231,zinc),(1.53,3.211,.151,iron),(3.22,4.225,.136,steel),(4.211,4.613,.22,armor)]:
                rod(p(start),p(end),a,c,n=14)
            rod(p(4.609),p(4.621),.167,char,n=14)
            for j in range(9):
                t=1.563+.194*j
                rod(p(t),p(t+.128),.239,steel,n=12)
                rod(p(t+.129),p(t+.146),.172,lit,n=12)
            for a,c in [(.449,iron),(.314,alloy),(.226,steel),(.076,lit)]:
                rod((1.31*k,.144,1.529),((1.791-a*.51)*k,.144,1.529),a,c,n=20)
    containers(3.03,.62,0,2)
    containers(-2.965,-1.581,0,1)
def spire():
    panel(0,0,0,7.234,4.862,.444,.521,steel,.218)
    panel(0,.353,.415,6.631,3.807,1.124,.62,zinc,.689)
    panel(0,.31,1.535,5.956,3.189,.166,.414,seal)
    cylinder(0,.16,1.67,1.43,5.124,iron,1.224,n=32)
    for j in range(16):
        a=1.886+j*.301;rad=1.534-j*.012
        cylinder(0,.16,a,rad,.176,pane,n=32)
        cylinder(0,.16,a+.175,rad+.062,.045,steel,n=32)
        if j%4==0:cylinder(0,.16,a+.24,rad,.024,lit,n=32)
    for k in [-1,1]:
        with shift(2.145*k,.254):
            H=7.386 if k==1 else 8.64
            panel(0,0,1.681,1.349,2.837,H-1.609,.18,steel,.35)
            for j in range(9):
                z=1.69+j*(H-1.609)/9
                panel(.18*k,0,z,.972,2.894-.057*j,(H-1.609)/9-.043,.118,vary(ceramic,.07))
                box(.689*k,.0,z+.036,.07,.885,.354,armor)
                box(.693*k,0,z+.104,.088,.586,.053,lit)
            for i in [-1,1]:
                line(-.443*k,i*1.334,1.68,-.443*k,i*1.128,H-.067,.053,lit)
            panel(.128*k,0,H,1.273,2.456,.533,.162,alloy,.295)
            louvre(0,0,H+.54,.509,1.743,7)
            aerial(-.12,.417,H+.564,.977)
        for j in range(3):panel(k*(.986+j*.777),-1.521,.51,.667,.702,1.106,.081,steel,.071)
    cylinder(0,.16,6.71,1.426,.364,zinc,n=36)
    cylinder(0,.16,7.074,1.17,.068,seal,n=36)
    for j in range(16):
        with shift(0,.16,0,j*pi/8):box(0,-1.077,7.146,.283,.047,.041,lit)
    for i in range(6):box(0,-2.306+i*.148,0,1.904,.189,.083*(i+1),alloy)
    box(0,-1.552,.469,1.326,.177,.857,pane)
    box(0,-1.669,1.302,1.931,.36,.062,lit)

if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    for i in map(int,args[0].split(',')):
        setattr(E,names[i],globals()[names[i]])
        E.build(i,int(args[1]),int(args[2]))
