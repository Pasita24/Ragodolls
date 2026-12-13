"""Editable UV artwork for ice. Outputs linear data maps."""
import math
from pathlib import Path
import random
import struct
import zlib

out=Path(__file__).resolve().parents[1]/"Textures"
size=384
thick=[0.]*(size*size)
thin=[0.]*(size*size)
rng=random.Random(7349)

def clamp(x): return max(0,min(1,x))
def write(name,w,h,data):
    def chunk(tag,values):
        return struct.pack(">I",len(values))+tag+values+struct.pack(">I",zlib.crc32(tag+values))
    raw=b"".join(b"\x00"+data[y*w*4:(y+1)*w*4] for y in range(h))
    header=struct.pack(">IIBBBBB",w,h,8,6,0,0,0)
    (out/(name+".png")).write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)+chunk(b"IDAT",zlib.compress(raw,9))+chunk(b"IEND",b""))

# Point values are hand placed, keeping intervening regions of solid ice readable.
primary=[
 (.10,.96,.36,.60,.14,.12), (.37,.91,.59,.57,.80,.43), (.62,1.03,.68,.68,.36,.37),
 (.90,.76,.72,.51,.95,.09), (.21,.55,.39,.47,.53,-.08), (.44,.76,.28,.33,.26,.16),
 (.03,.45,.19,.34,.05,.11), (.81,.42,.70,.20,.57,.06), (.39,.36,.52,.21,.36,.08)]
def ink(field,a,b,width,value):
    ax,ay=(i*size for i in a)
    bx,by=(i*size for i in b)
    dx,dy=bx-ax,by-ay
    l=max(dx*dx+dy*dy,1.)
    w=max(width*size,1.)
    for y in range(max(0,int(min(ay,by)-w)),min(size,int(max(ay,by)+w+1))):
        for x in range(max(0,int(min(ax,bx)-w)),min(size,int(max(ax,bx)+w+1))):
            t=clamp(((x-ax)*dx+(y-ay)*dy)/l)
            d=math.hypot(x-ax-t*dx,y-ay-t*dy)
            signal=clamp(1-d/w)**1.5*value
            offset=y*size+x
            field[offset]=max(field[offset],signal)

for i,points in enumerate(primary):
    a,m,z=(points[j:j+2] for j in (0,2,4))
    joints=[a]
    for pt,q in ((m,.46),(z,.45)):
        p=joints[-1]
        elbow=(p[0]+(pt[0]-p[0])*q+rng.uniform(-.06,.06),p[1]+(pt[1]-p[1])*q)
        joints.extend((elbow,pt))
    for j in range(len(joints)-1):
        p,q=joints[j:j+2]
        ink(thick,p,q,(.008-j*.0013)*(1 if i<5 else .7),.74+rng.uniform(-.15,.19))
        if j in (1,2):
            ox=rng.uniform(.07,.16)*(1 if (i+j)%2 else -1)
            tip=(q[0]+ox,q[1]-.13-rng.uniform(0,.09))
            fork=(q[0]+ox*.77,q[1]-.055)
            ink(thin,q,fork,.0045,.68);ink(thin,fork,tip,.0032,.50)
            ink(thin,fork,(tip[0]+ox*.46,tip[1]+.05),.003,.43)

fract=bytearray();surface=bytearray();normal=bytearray()
def scalar(field,i): return round(clamp(field)*255)
def height(x,y):
    p=y*size+x
    return thick[p]*.09+thin[p]*.14+.05*math.sin(x*.16+y*.09)+.026*math.sin(x*.31-y*.28)
for y in range(size):
    for x in range(size):
        p=y*size+x
        u=x/(size-1);v=y/(size-1)
        field=.5+.25*math.sin(u*12+v*14)*math.cos(v*16-u*9)+.13*math.cos(u*39+v*27)+.07*math.sin(u*100-v*41)
        patch=clamp(.88*math.exp(-((u-.18)**2/.017+(v-.84)**2/.039))+
            .61*math.exp(-((u-.76)**2/.037+(v-.22)**2/.008))+
            .68*math.exp(-((u-.58)**2/.025+(v-.77)**2/.022)))
        frost=clamp((patch*.78+field*.35-.24)*1.55)
        rough=clamp(.19+frost*.61+thin[p]*.43+.1*field)
        erosion=clamp(.16+.74*field + .095*math.cos(u*64-v*31))
        fract.extend((scalar(thick[p],p),scalar(thin[p],p),0,255))
        surface.extend((scalar(frost,p),scalar(rough,p),scalar(erosion,p),255))
        nx=(height(max(0,x-1),y)-height(min(size-1,x+1),y))*1.6
        ny=(height(x,min(size-1,y+1))-height(x,max(0,y-1)))*1.6
        length=math.sqrt(nx*nx+ny*ny+1)
        normal.extend((scalar(.5+.5*nx/length,p),scalar(.5+.5*ny/length,p),scalar(.5+.5/length,p),255))
write("T_VD_Ice_InternalFractures",size,size,fract)
write("T_VD_Ice_SurfacePack",size,size,surface)
write("T_VD_Ice_SurfaceNormal",size,size,normal)
