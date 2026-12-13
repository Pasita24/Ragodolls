"""Editable directional ink masks for the energy studies."""
from pathlib import Path
import math,struct,zlib

root=Path(__file__).resolve().parents[1]/"Textures"
size=256
def sat(x):return max(0,min(1,x))
def feather(value,limit,width): return sat((limit-value)/width)
def ridge(v,mid,span): return sat(1-abs(v-mid)/span)
def stroke(u,v,variant):
    if variant==0:
        mid=.48+.091*math.sin(u*5.6-.44)+.041*math.sin(u*11)
        taper=(math.sin(math.pi*u)**.67)*(.29+.13*u)
        bite=.04*math.sin(u*44+1.1)+.029*math.sin(u*82-1.7)
        w=taper+(bite if v>mid else bite*.39)
    elif variant==1:
        mid=.46+.06*math.sin(u*8)+.06*u
        taper=(math.sin(math.pi*u)**.70)*(.20+.18*(1-u))
        serration=.09*max(0,math.sin(u*46+u*u*18))**3
        w=taper+serration if v>mid else taper-.05*math.sin(u*29)
    else:
        mid=.49+.075*math.sin(u*5.4+.9)
        span=abs(u-.52)*2
        taper=.36*sat(1-span**.68)
        w=taper+.039*math.cos(u*59)
    clipped=feather(abs(v-mid),max(0,w),.055)
    linear=sat(u*13)*sat((1-u)*12)
    split=math.exp(-((u-.58)**2/.026+(v-mid+.083)**2/.0034))
    split+=.70*math.exp(-((u-.34)**2/.011+(v-mid-.12)**2/.0016))
    shape=clipped*linear*(1-sat(split*.96))
    filament=max(ridge(v,mid+.018*math.sin(u*28),max(.04,taper*.46))**2,
                 .61*ridge(v,mid-.105,taper*.21+.024))
    border=shape*sat((abs(v-mid)-w*.46)/max(.03,w*.42))
    return shape,filament*shape,border

def flow(u,v):
    a=.53+.25*math.sin(u*28+6*math.sin(v*9))+.17*math.sin(u*61+v*23)
    b=max(0,math.cos(v*36+u*8+math.sin(u*19)))**9
    c=.45+.32*math.sin(u*44-v*25)+.17*math.sin(u*94+v*54)
    return sat(a),sat(b),sat(c)

def save(name,paint):
    def block(key,bytes_): return struct.pack(">I",len(bytes_))+key+bytes_+struct.pack(">I",zlib.crc32(key+bytes_))
    pixels=bytearray()
    for y in range(size):
        pixels.append(0)
        for x in range(size):
            values=paint(x/(size-1),1-y/(size-1))
            pixels.extend(tuple(round(sat(v)*255) for v in values)+(255,))
    header=struct.pack(">IIBBBBB",size,size,8,6,0,0,0)
    (root/(name+".png")).write_bytes(b"\x89PNG\r\n\x1a\n"+block(b"IHDR",header)+block(b"IDAT",zlib.compress(pixels,9))+block(b"IEND",b""))

for index,name in enumerate(("T_VD_Energy_SharpRibbon","T_VD_Energy_FlameEdge","T_VD_Energy_ImpactSlash")):
    save(name,lambda u,v:stroke(u,v,index))
save("T_VD_Energy_LongitudinalFlow",flow)
