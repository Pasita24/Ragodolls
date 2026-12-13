"""Bake coherent smoke atlases from art-directed moving density lobes.
R = optical depth, G = internal light window, B = density breakup.
"""
from math import cos,exp,hypot,sin
from pathlib import Path
import struct,zlib

OUT=Path(__file__).resolve().parents[1]/"Textures"
TILE=128
GRID=4
SIZE=TILE*GRID

def sat(x): return max(0,min(1,x))
def block(key,data):
    return struct.pack(">I",len(data))+key+data+struct.pack(">I",zlib.crc32(key+data))

# Each lobe specifies birth XY, expansion widths, drift XY, and density.
heavy=[(-.31,-.11,.36,.34,-.21,.33,.89),(.22,-.13,.39,.38,.19,.32,.98),
       (-.08,.16,.41,.32,-.11,.32,.87),(.37,.20,.29,.32,.19,.20,.64),
       (-.39,.29,.24,.29,-.16,.25,.72),(.05,-.34,.45,.23,.11,.12,.66),
       (.12,.41,.31,.24,.09,.29,.57),(-.24,.46,.26,.20,-.08,.28,.38)]
thin=[(-.36,-.01,.40,.20,-.31,.09,.72),(.24,.10,.43,.22,.30,.12,.73),
      (.02,-.19,.40,.13,.16,.03,.62),(.32,-.13,.32,.13,.39,.06,.46),
      (-.49,.18,.30,.17,-.22,.07,.37),(.02,.24,.36,.20,.02,.11,.39)]

def frame(local_x,local_y,phase,light_smoke):
    decay=1-.54*phase
    drift=phase*.54
    x=local_x+.066*sin(local_y*7+local_x*10+phase*3)+.031*sin(local_y*22-local_x*9+phase*2.5)
    y=local_y+.058*cos(local_x*8-local_y*9+phase*4)+.028*cos(local_y*19+local_x*17)
    bounds=sat((.98-hypot(local_x,local_y*(.85 if light_smoke else 1)))*6)
    if bounds<=0:return (0,0,0,255)
    volume=0;rim=0
    for k,(cx,cy,wx,wy,dx,dy,w) in enumerate(thin if light_smoke else heavy):
        scale=.64+.45*sin(phase*1.7)+phase*.24
        qx=(x-cx-dx*drift)/(wx*scale)
        qy=(y-cy-dy*drift)/(wy*scale)
        q=qx*qx+qy*qy
        if q>4.4:continue
        lobe=exp(-q*1.93)*w
        volume+=lobe
        # Light illuminates cavities concentrically but is occluded in the thick lobes.
        rim+=lobe*sat(.48-qy*.32+qx*.24+(k%3)*.11)
    density=(1-exp(-volume*2.22))*decay*bounds
    eddies=sat(.64+.16*cos(x*24-y*19+phase*5)+.14*sin(y*43+x*29)+.062*cos(x*82-y*46))
    breakup=.66+.34*eddies
    density*=breakup
    glow=sat(rim*.71)*sat(1-density*.66)*sat((.77-abs(x))*1.2)*bounds
    return (int(sat(density)*255),int(glow*255),int(eddies*255),255)

def bake(name,light_smoke):
    pixels=bytearray()
    for y in range(SIZE):
        pixels.append(0)
        for x in range(SIZE):
            row,col=y//TILE,x//TILE
            t=(row*GRID+col)/15
            px=2*((x%TILE+.5)/TILE)-1
            py=1-2*((y%TILE+.5)/TILE)
            pixels.extend(frame(px,py,t,light_smoke))
    header=struct.pack(">IIBBBBB",SIZE,SIZE,8,6,0,0,0)
    (OUT/(name+".png")).write_bytes(b"\x89PNG\r\n\x1a\n"+block(b"IHDR",header)+
        block(b"IDAT",zlib.compress(pixels,9))+block(b"IEND",b""))

bake("T_VD_Smoke_DarkFlipbook",False)
bake("T_VD_Smoke_FrozenFlipbook",True)
