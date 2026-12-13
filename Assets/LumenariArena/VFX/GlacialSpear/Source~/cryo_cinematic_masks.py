"""Organic and irregular alpha masks for the cinematic cryo pass."""
from pathlib import Path
import math,struct,zlib

size=192
out=Path(__file__).resolve().parents[1]/"Textures"
def clip(v): return max(0,min(1,v))
def cloud(x,y):
    a=math.atan2(y,x)
    r=math.hypot(x,y)
    roll=.068*math.sin(a*5+2*r)+.039*math.cos(a*9-3*r)+.026*math.sin(a*15+r*5)
    lobes=sum(math.exp(-4.5*((x-i)**2+(y-j)**2)/w**2)*s
              for i,j,w,s in ((-.26,.07,.7,.82),(.27,.27,.58,.68),(.34,-.23,.54,.62),
                              (-.19,-.32,.59,.65),(-.42,.32,.44,.36),(.06,.02,.70,.56)))
    density=.72+.16*math.sin(x*25+y*18+3*math.sin(y*10))+.11*math.cos(y*34-x*18)
    return clip(lobes*1.05)*density*clip((.94-r+roll)*5.1)
def flash(x,y):
    a=math.atan2(y,x)
    r=math.hypot(x,y)
    spikes=(.34+.66*abs(math.cos(a*3+.36*math.sin(a*7)))**8)
    return max(clip(1-r*3.4)**1.8,clip(1-r/max(.06,spikes))**2.7)
def wave(x,y):
    a=math.atan2(y,x);r=math.hypot(x,y)
    k=.69+.045*math.sin(a*11)+.025*math.cos(a*19)+.021*math.sin(a*3)
    ink=clip(1-abs(r-k)*(16+5*math.sin(a*6)))
    return ink*(.48+.52*abs(math.sin(a*5-.7))**1.5)

def save(name,fn):
    def chunk(tag,data):
        return struct.pack(">I",len(data))+tag+data+struct.pack(">I",zlib.crc32(tag+data))
    raw=bytearray()
    for row in range(size):
        raw.append(0)
        for col in range(size):
            a=round(clip(fn(2*col/(size-1)-1,2*row/(size-1)-1))*255)
            raw.extend((255,255,255,a))
    header=struct.pack(">IIBBBBB",size,size,8,6,0,0,0)
    (out/(name+".png")).write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",header)+chunk(b"IDAT",zlib.compress(raw,9))+chunk(b"IEND",b""))

for name,fn in (("T_CryoChurn",cloud),("T_CryoRupture",flash),("T_CryoTornWave",wave)): save(name,fn)
