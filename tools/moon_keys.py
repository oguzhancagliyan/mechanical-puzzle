"""Build the two captive key locks from integer solids, then bevel in Blender."""
import json
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Game/Assets/MoonKey/Art'


def part(name, color, lane, cells, fixed=False, lane2=None):
    axis = [0, 0, 0]
    axis[lane] = 1
    d = dict(name=name, color=color, anchor=fixed, axis=dict(zip('xyz', axis)),
             cells=[dict(zip('xyz', point)) for point in sorted(cells)])
    if lane2 is not None:
        a2 = [0, 0, 0]
        a2[lane2] = 1
        d['axis2'] = dict(zip('xyz', a2))
    return d


def lock(second):
    key = {(x,y,0) for x in (-4,-3,-2) for y in (-1,0,1) if (x,y)!=(-3,0)}
    key.update((x,0,0) for x in range(-1,3))
    key.add((2,-1,0))
    # Rear bridge and upper rail. The bow cannot slide through the upper rail.
    frame = {(x,y,1) for x in range(-1,2) for y in range(-3,2)}
    frame.update((x,1,0) for x in range(-1,2))
    frame.update((x,-3,z) for x in range(-1,2) for z in (-1,0))
    frame.add((0,-2,0))
    # The lower rail traps the crossbar at offsets 0 and +1.
    if second:
        frame.update((-2,-3,z) for z in (-1,0,1))
        for x in (-2,3):
            frame.update((x,-2,z) for z in range(-2,2))
            frame.update((u,-2,1) for u in range(-2,4))
    else:
        frame.update((x,-2,0) for x in (-1,))
        frame.update((-1,y,-1) for y in (-2,-1,0,1))
    parts = [part('Anahtar','FFB329',0,key),part('Gövde','9380E9',0,frame,True)]
    for x in ([1,-1] if second else [1]):
        gate = {(x,y,-1) for y in range(-1,3)}
        gate.add((x,-1,0))
        parts.append(part('Kırmızı' if x==1 else 'Mavi','FF6656' if x==1 else '53B6F5',1,gate))
    if second:
        rail = {(x,-2,-2) for x in range(-1,2)}
        rail.update((x,-2,-1) for x in (-1,0))
        parts.append(part('Yeşil','42D9B0',0,rail))
    return parts



def key(tip):
    bow = {(x,y,0) for x in (-4,-3,-2) for y in (-1,0,1) if (x,y)!=(-3,0)}
    return bow | {(x,0,0) for x in range(-1,tip+1)}


def shadow():
    # A sealed face and an open back. Three interlocking bolts share a single empty corner.
    frame = {(x,y,-1) for x in range(-2,3) for y in range(-3,3)}
    frame.update((x,y,1) for x in range(-2,3) for y in range(-3,3)
                 if abs(x)==2 or y in (-3,2))
    frame.update((x,y,0) for x in range(-2,3) for y in (-3,2))
    frame.add((0,1,0))
    return [part('Anahtar','FFB329',0,key(2)|{(2,-1,0)}),
            part('Gövde','7763DB',0,frame,True),
            part('Mavi','4DCFFF',1,{(-1,y,1) for y in (-2,-1,0)}),
            part('Yeşil','4FDEA6',0,{(0,-2,1),(1,-2,1)}),
            part('Kırmızı','FF6053',1,{(1,y,1) for y in (-1,0,1)}|{(1,-1,0)})]


def tide():
    # One rigid shuttle. Its centre tooth enters the same channel vacated by both outer teeth.
    comb = {(x,y,-1) for x in range(-1,4) for y in (-2,2)}
    comb.update((x,y,-1) for x in (-1,3) for y in (-1,0))
    comb.add((1,1,-1))
    comb.update((1,y,0) for y in (-2,2))
    comb.update((1,y,1) for y in range(-2,3))
    frame = {(x,y,2) for x in range(-1,4) for y in range(-3,3)}
    frame.update((x,y,1) for x in (-1,3) for y in range(-3,3))
    frame.update((x,y,0) for x in (-1,3) for y in (-3,-2,-1,1,2))
    frame.update((1,y,z) for y in (-4,3) for z in (1,2))
    frame.update((x,-4,2) for x in (0,2))
    frame.update((x,3,2) for x in (0,2))
    return [part('Anahtar','FFB329',0,key(4)|{(4,0,-1)}),
            part('Gövde','437EC1',0,frame,True),
            part('Pembe','F45683',1,comb)]


def maze():
    # A gold pin in a milled slot. Rails prevent lifting the key out of the board.
    track = {(4,y) for y in range(-1,3)} | {(2,y) for y in range(-2,3)}
    track |= {(0,y) for y in range(-2,2)} | {(3,2),(1,-2),(-1,0)}
    frame = {(x,y,-1) for x in range(-1,6) for y in range(-3,4) if (x,y) not in track}
    frame.update((x,y,0) for x in range(-1,6) for y in (-3,3))
    frame.update((5,y,0) for y in range(-2,3))
    frame.update((x,y,1) for x in range(-1,6) for y in range(-3,4))
    star = part('Yıldız','FFB329',0,key(4)|{(4,0,-1),(4,0,-2)})
    star['axis2']=dict(x=0,y=1,z=0)
    # A bridge must leave the middle lane and then return to free the exit.
    frame.update({(-1,1,-2),(3,1,-2)})
    bridge = {(x,y,-2) for x in (1,2) for y in (0,1)}
    return [star,part('Gövde','19A99C',0,frame,True),part('Turuncu','FF7544',0,bridge)]


def lantern():
    # Three captive window frames, each with a single notch in the pin's plane.
    case = {(x,y,2) for x in range(-1,4) for y in range(-4,5)}
    case |= {(x,y,1) for x in range(-1,4) for y in (-4,4)}
    case |= {(x,0,2) for x in (4,5)} | {(5,0,1),(5,0,0)}
    parts=[part('Anahtar','FFB329',0,key(4)|{(4,0,-1)}),part('Gövde','6250A8',0,case,True)]
    for x,bias,name,color in [(-1,1,'Mavi','4ACBFF'),(1,-1,'Pembe','FA5D8C'),(3,1,'Yeşil','47DDB0')]:
        bar = {(x,y+bias,1) for y in range(-2,3)}
        bar |= {(x,y+bias,-1) for y in (-2,-1,1,2)}
        bar |= {(x,y+bias,0) for y in (-2,2)}
        parts.append(part(name,color,1,bar))
    return parts


def return_lock():
    # Pressing the cap into the case clears the hooked catch.
    # The key must move deeper first so the hook can cross its old position.
    case={(x,y,1) for x in range(0,5) for y in range(-3,4)}
    case |= {(x,y,z) for x in range(0,5) for y in (-3,3) for z in (0,-1)}
    case |= {(0,1,0),(4,0,0)}
    case |= {(2,-2,-2),(2,-3,-2)}
    case |= {(1,2,-1),(1,2,0),(0,2,0)}
    return [part('Anahtar','FFB329',0,key(2)|{(2,0,-1)}),
            part('Gövde','348BBF',0,case,True),
            part('Kanca','FF6353',1,{(1,0,-1),(1,1,-1),(2,1,-1)}),
            part('Düğme','7DE08B',2,{(2,-1,-1),(2,-2,-1)})]


def twins():
    # A silver cross-key is itself removable. Moving its latch back frees the gold key.
    case={(x,y,1) for x in range(-1,4) for y in range(-3,4)}
    case |= {(x,y,0) for x in range(-1,4) for y in (-3,3)}
    case |= {(x,-3,-1) for x in range(-1,4)}
    case |= {(-1,-2,-1),(-1,3,-1),(2,2,-1),(2,2,0),(-1,1,0),(3,0,0)}
    case |= {(-2,2,-1),(-2,3,-1),(-2,3,0),(-2,2,0),(-1,2,0)}
    silver={(x,y,-2) for x in (0,1,2) for y in (3,4,5) if (x,y)!=(1,4)}
    silver |= {(1,y,-1) for y in range(-2,2)} | {(1,1,-2),(1,2,-2)}
    return [part('Anahtar','FFB329',0,key(2)|{(2,0,-1)}),
            part('Gövde','7658C5',0,case,True),
            part('Gümüş anahtar','D3E6FF',1,silver),
            part('Kırmızı','FF5962',0,{(0,1,-1),(0,2,-1),(1,2,-1)}),
            part('Yeşil','34D7AD',1,{(-1,-1,-1),(-1,0,-1)})]


def mosaic():
    # Tile lengths and rows share the same physical boundaries as the pin.
    case={(x,y,1) for x in range(-2,5) for y in range(-3,4)}
    case |= {(x,y,z) for x in range(-2,5) for y in (-3,3) for z in (0,-1)}
    case |= {(x,y,-1) for x in (-2,4) for y in range(-2,3) if x==4 or y!=0}
    case |= {(4,y,0) for y in range(-2,3)}
    parts=[part('Anahtar','FFB329',0,key(3)|{(3,0,-1)}),part('Gövde','50488B',0,case,True)]
    for v,t,a,name,color in [(1,3,2,'Kırmızı','FF6058'),(0,3,1,'Mavi','4CABF7'),
            (1,1,1,'Yeşil','31DAB2'),(1,0,3,'Pembe','FF78AD'),(1,3,0,'Mor','A078F9'),
            (0,0,1,'Turuncu','FF8438'),(0,4,3,'Açık yeşil','A4DB41'),(1,0,1,'Açık mavi','53DAF4')]:
        cells={(t-1,a+i-2,-1) if v else (a+i-1,t-2,-1) for i in (0,1)}
        parts.append(part(name,color,v,cells))
    return parts


def orbit():
    # Each split ring is beveled as a continuous arc, not approximated by a block grid.
    case={(x,y,1) for x in range(-3,6) for y in range(-4,5) if (x-1)**2+y*y<=20}
    case.add((2,0,0))
    bow={(x,y,0) for x in (-6,-5,-4) for y in (-1,0,1) if (x,y)!=(-5,0)}
    pin=bow | {(x,0,0) for x in range(-3,2)} | {(1,0,-1)}
    parts=[part('Anahtar','FFB329',0,pin),part('Gövde','564696',0,case,True)]
    for index,(name,color) in enumerate([('İç halka','FF6081'),('Orta halka','50D7BD'),('Dış halka','7799FF')]):
        ring=part(name,color,1,[])
        ring['ring']=index+1
        parts.append(ring)
    return parts


def echo():
    # The tips of the six tuned bars obstruct the same longitudinal pin.
    case={(x,y,1) for x in range(-1,6) for y in range(-1,5)}
    case |= {(x,y,z) for x in range(-1,6) for y in (-1,4) for z in (-1,0)}
    case |= {(6,0,0),(6,0,1),(6,-1,0),(6,-1,1)}
    parts=[part('Anahtar','FFB329',0,key(5)|{(5,0,-1)}),part('Gövde','51459E',0,case,True)]
    for i,(first,color) in enumerate(zip((1,0,0,1,1,0),
          ('FF6382','FF8B4B','B3D94B','35D6AA','52B4FF','AF84FF'))):
        parts.append(part(f'{i+1}. tuş',color,1,{(i-1,y,-1) for y in range(first,first+3)}))
    return parts


def second_axis(piece, lane):
    piece['axis2']={k:int(i==lane) for i,k in enumerate('xyz')}
    return piece


def lift():
    # Two open cars bridge three different floor heights.
    case={(x,y,1) for x in range(-1,6) for y in range(-3,5)}
    case |= {(x,y,z) for x in range(-1,6) for y in (-3,4) for z in (-1,0)}
    case |= {(x,y,-1) for x,gap in [(-1,-1),(1,2),(3,0),(5,8)]
             for y in range(-2,4) if y!=gap}
    case.add((2,-2,-1))
    parts=[second_axis(part('Anahtar','FFB329',0,key(4)|{(4,0,-1)}),1),
           part('Gövde','435EA6',0,case,True)]
    for x,y,name,color in [(2,0,'Kırmızı','FF6258'),(0,2,'Yeşil','3CCFB0')]:
        car={(x,y+v,z) for v in (-1,1) for z in (-1,-2)}
        car |= {(x+1,y+v,-2) for v in (-1,0,1)}
        parts.append(part(name,color,1,car))
    return parts


def cocoon():
    # Three interlocking layers come off on different axes. A fourth latch stays in its slot.
    case={(x,y,1) for x in range(-1,5) for y in range(-2,4)}
    case |= {(x,-2,z) for x in range(-1,5) for z in (-1,0)}
    case |= {(-1,2,z) for z in (-1,0)} | {(4,0,0),(0,1,0),(0,2,0)}
    case |= {(x,3,z) for x in (2,3,4) for z in (-2,-1,0)}
    case |= {(2,-2,-2),(2,-1,-2)}
    shell={(x,y,-1) for x in (0,1) for y in (-1,0,1)}
    bolt={(x,2,-1) for x in (0,1,2)}
    peg={(3,2,z) for z in (-1,0)} | {(4,2,0),(4,2,-1)}
    latch={(2,1,-1),(2,1,-2),(2,2,-2),(3,2,-2)}
    return [part('Anahtar','FFB329',0,key(2)|{(2,0,-1)}),part('Gövde','7858AD',0,case,True),
            part('Kapak','59AEFF',1,shell),part('Sürgü','FF635C',0,bolt),
            part('Pim','40DAAA',2,peg),part('Mandal','F982BB',1,latch)]


def auger():
    case={(x,-3,z) for x in range(-1,4) for z in (-1,0,1)}
    case |= {(5,0,0),(5,-1,0),(5,-2,0),(5,-3,0),(4,-3,0)}
    parts=[second_axis(part('Anahtar','FFB329',0,key(4)|{(4,0,-1),(4,0,-2)}),1),
           part('Gövde','525496',0,case,True)]
    for x,hole,color in [(3,(2,0),'FB6468'),(1,(-2,0),'3CD6B0'),(-1,(0,-2),'9D7CF7')]:
        gate={(x,y,z) for y in range(-2,3) for z in range(-2,3)
              if max(abs(y),abs(z))==2 and (y,z)!=hole}
        parts.append(part('Halka',color,0,gate,True))
    return parts


def duet():
    # The common stem must satisfy both tracks. Each track alone admits a false shortcut.
    path={(4,y) for y in range(-2,1)} | {(x,-2) for x in range(5)}
    path |= {(0,-1),(0,0),(1,0),(2,0),(2,1)} | {(x,2) for x in range(-1,3)}
    upper={(x,y+3) for x,y in path} | {(4,4),(1,2),(2,2)}
    lower={(x,y-3) for x,y in path} | {(3,-1),(4,-1),(0,-2),(1,-2)}
    case={(x,y,-1) for x in range(-1,6) for y in range(-6,7) if (x,y) not in upper|lower}
    case |= {(x,y,1) for x in range(-1,6) for y in range(-6,7)}
    case |= {(x,y,0) for x in range(-1,6) for y in (-6,6)}
    case |= {(5,y,0) for y in range(-5,6)}
    case |= {(1,y,-2) for y in (-4,0,4)}
    pin=key(4)|{(4,y,0) for y in range(-3,4)}|{(4,y,z) for y in (-3,3) for z in (-1,-2)}
    return [second_axis(part('Anahtar','FFB329',0,pin),1),part('Gövde','356899',0,case,True),
            part('Pembe','FD6194',1,{(1,1,-2),(1,2,-2)}),
            part('Yeşil','4BE0B3',1,{(1,-1,-2),(1,-2,-2)})]


def kutup():
    # Three orthogonal interlocking polar bolts (Y-Blue, Y-Purple, X-Red, Z-Green) in a compact crystal frame.
    k = key(4) | {(4, -1, 0), (4, 1, 0)}
    frame = {(x, y, 1) for x in range(-1, 5) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 5) for z in (-2, -1, 0)}
    frame |= {(x, 3, z) for x in range(-1, 5) for z in (-2, -1, 0)}
    frame |= {(-1, -2, z) for z in (-2, -1, 0)} | {(-1, 2, z) for z in (-1, 0)}
    frame |= {(4, -2, 0)} | {(4, 2, z) for z in (-1, 0)}
    frame |= {(4, 3, -3), (4, 2, -3), (4, 1, -3), (4, -3, -3), (4, -2, -3)}
    blue = {(2, y, -1) for y in (-1, 0, 1, 2)} | {(2, -1, 0)}
    purple = {(0, y, -1) for y in (-1, 0, 1, 2)} | {(0, -1, 0)}
    red = {(x, -2, -2) for x in (0, 1, 2)} | {(0, -2, -1), (1, -2, -1)}
    green = {(4, 1, -1), (4, 1, -2), (4, 0, -2), (4, -1, -2), (4, -2, -2), (3, -2, -2)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '3B6EA5', 0, frame, True),
            part('Mavi', '4BC8FF', 1, blue), part('Mor', '9B6EFF', 1, purple),
            part('Kırmızı', 'FF5A52', 0, red), part('Yeşil', '42DFA8', 2, green)]


def kemer():
    # Double-arch alternating gate: close the front arch after passing so the keystone can swap back.
    k = key(6) | {(1, 1, 0), (6, -1, 0), (6, -1, -1)}
    frame = {(x, y, 1) for x in range(-1, 7) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 7) for z in (-1, 0)}
    frame |= {(x, 3, z) for x in range(-1, 7) for z in (-2, -1, 0)}
    frame |= {(-1, y, z) for y in range(-2, 3) for z in (-1, 0) if y not in (-1, 0, 1)}
    frame |= {(6, y, z) for y in range(-2, 3) for z in (-1, 0) if y not in (0, -1)}
    frame |= {(-1, 2, -2), (5, 2, -2), (6, 2, -2), (3, -2, -1)}
    frame |= {(0, 0, -2), (0, -1, -2), (0, -2, -2), (0, -3, -2), (-1, -2, -2), (-1, -3, -2)}
    red = {(0, 0, -1), (0, 1, -1), (0, 1, 0), (0, 1, -2)}
    green = {(3, y, -1) for y in (0, 1, 2)}
    blue = {(x, 2, -2) for x in range(0, 4)} | {(0, 2, -1), (2, 2, -1)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '287D7B', 0, frame, True),
            part('Kırmızı', 'FF5A52', 1, red), part('Yeşil', '42DFA8', 1, green),
            part('Mavi', '4BC8FF', 0, blue)]


def sarkac():
    # Counter-swinging pendulums coupled with a horizontal escapement rail and a Z-axis pin.
    blue = {(x, -2, -2) for x in range(0, 3)} | {(0, -2, -1), (1, -2, -1)}
    green = {(3, -1, 0), (3, -1, -1), (3, -2, -1)}
    pink = {(0, -1, -1), (0, 0, -1), (0, -1, 0), (0, -1, -2)}
    orange = {(2, y, -1) for y in (-2, -1, 0)}
    frame = {(x, y, 1) for x in range(-1, 7) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 7) for z in (-2, -1, 0)}
    frame |= {(x, 3, z) for x in range(-1, 7) for z in (-2, -1, 0)}
    frame |= {(-1, y, z) for y in (-2, 2) for z in (-1, 0)}
    frame |= {(6, y, z) for y in range(-2, 3) for z in (-1, 0) if y not in (-1, 0, 1)}
    frame |= {(-1, -2, -2), (4, -2, -2), (5, -2, -2), (6, -2, -2), (2, 2, -1)}
    frame |= {(0, 0, -2), (0, 1, -2), (0, 2, -2), (-1, 2, -2), (3, -3, -3), (3, -2, -3), (4, -2, -3), (4, -3, -3)}
    k = key(6) | {(1, -1, 0), (6, -1, 0), (6, 1, 0), (6, 1, -1)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '4E4491', 0, frame, True),
            part('Pembe', 'F65C8E', 1, pink), part('Turuncu', 'FF7B42', 1, orange),
            part('Mavi', '4BC8FF', 0, blue), part('Yeşil', '42DFA8', 2, green)]


def pusula():
    # Two-axis compass maze with dual crossing gates and a central pocket.
    track = {(4, 0), (4, -1), (4, -2), (3, -2), (2, -2), (1, -2), (1, -1), (1, 0), (2, 0),
             (1, 1), (1, 2), (0, 2), (0, 1), (0, 0), (-1, 0)}
    frame = {(x, y, -1) for x in range(-1, 6) for y in range(-3, 4) if (x, y) not in track}
    frame |= {(x, y, 0) for x in range(-1, 6) for y in (-3, 3)}
    frame |= {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, 1) for x in range(-1, 6) for y in range(-3, 4)}
    frame |= {(2, 1, -2), (5, 1, -2), (0, -3, -2), (0, 3, -2)}
    star = second_axis(part('Yıldız', 'FFB329', 0, key(4) | {(4, 0, -1), (4, 0, -2)}), 1)
    red = {(1, -1, -2), (2, -1, -2), (2, 0, -2), (3, 0, -2), (3, 1, -2)}
    green = {(0, 0, -2), (0, 1, -2), (1, 1, -2)}
    return [star, part('Gövde', '2A6F8C', 0, frame, True),
            part('Kırmızı', 'FF5A52', 0, red), part('Yeşil', '42DFA8', 1, green)]


def kervan():
    # Three vertical caravan gates chained by a horizontal bar.
    k = key(6) | {(0, -1, 0), (2, 1, 0), (6, 1, 0), (6, 1, -1)}
    frame = {(x, y, 1) for x in range(-2, 7) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-2, 7) for z in (-2, -1, 0)}
    frame |= {(x, 3, z) for x in range(-2, 7) for z in (-2, -1, 0)}
    frame |= {(-2, y, z) for y in (-2, 2) for z in (-1, 0)}
    frame |= {(6, y, z) for y in range(-2, 3) for z in (-1, 0) if y not in (0, 1)}
    frame |= {(-2, -2, -2), (4, -2, -2), (5, -2, -2), (6, -2, -2), (3, 2, -1)}
    frame |= {(-1, 0, -2), (-1, 1, -2), (-1, 2, -2), (-2, 2, -2)}
    orange = {(-1, -1, -1), (-1, 0, -1), (-1, -1, 0), (-1, -1, -2)}
    blue = {(1, -2, -1), (1, -1, -1), (1, 1, -1), (1, 1, 0), (1, -1, -2), (1, 0, -2), (1, 1, -2)}
    green = {(3, y, -1) for y in (-2, -1, 0)}
    pink = {(x, -2, -2) for x in (-1, 0, 1, 2)} | {(-1, -2, -1), (0, -2, -1), (2, -2, -1)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '7D5C99', 0, frame, True),
            part('Turuncu', 'FF7B42', 1, orange), part('Mavi', '4BC8FF', 1, blue),
            part('Yeşil', '42DFA8', 1, green), part('Pembe', 'F65C8E', 0, pink)]


def kiragi():
    # Twin depth-pin frost vault: two Z-axis pins interlocking with two vertical sliders.
    k = key(3) | {(3, 1, 0), (3, -1, 0), (3, -2, 0), (3, -2, -1), (3, -2, -2), (4, -2, -2)}
    frame = {(x, y, 1) for x in range(-1, 6) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 6) for z in (-3, -2, -1, 0)}
    frame |= {(x, 3, z) for x in range(-1, 6) for z in (-3, -2, -1, 0)}
    frame |= {(-1, 2, 0)} | {(5, y, z) for y in range(-2, 3) for z in (-1, 0)}
    frame |= {(2, 3, -3), (2, 2, -3), (-1, 3, -3), (-1, 3, -4), (-1, 2, -4)}
    pink = {(0, y, -1) for y in (-2, -1, 0, 1)} | {(0, 1, 0)}
    orange = {(1, y, -1) for y in (-2, -1, 0, 1)} | {(1, 1, 0), (1, 0, -2), (1, 0, -3), (0, 0, -3), (0, 1, -3), (-1, 1, -3)}
    blue = {(0, 2, -1), (-1, 2, -1), (-1, 1, -1), (-1, 1, -2)}
    green = {(1, 2, -1), (2, 2, -1), (3, 2, -1), (4, 2, -1), (4, 1, -1), (4, 0, -1), (4, -1, -1), (4, -2, -1)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '3D809E', 0, frame, True),
            part('Pembe', 'F65C8E', 1, pink), part('Turuncu', 'FF7B42', 1, orange),
            part('Mavi', '4BC8FF', 2, blue), part('Yeşil', '42DFA8', 2, green)]


def koz():
    # Split-key crucible: push the gold key deeper first, extract the crimson ember-wedge upward, then return.
    k = key(4) | {(4, -1, 0), (4, -1, -1), (2, 0, -1)}
    frame = {(x, y, 1) for x in range(-1, 6) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 6) for z in (-1, 0)}
    frame |= {(x, 3, z) for x in (-1, 0, 3, 4, 5) for z in (-2, -1, 0)}
    frame |= {(-1, y, z) for y in range(-2, 3) for z in (-1, 0) if not (z == 0 and y in (-1, 0, 1)) and not (z == -1 and y in (-1, 0))}
    frame |= {(5, y, z) for y in range(-2, 3) for z in (-1, 0) if y not in (-1, 0)}
    frame |= {(-1, 2, -2), (5, 2, -2), (0, 2, -2), (0, 3, -2), (1, -2, -1), (2, -2, -1)}
    frame |= {(6, y, z) for y in (-2, -1, 0, 1) for z in (-1, 0, 1)} | {(4, -2, -1)}
    red = {(1, -1, -1), (2, -1, -1), (1, 0, -1), (1, 1, -1), (1, 2, -1),
           (1, 3, -1), (2, 3, -1), (1, 4, -1), (2, 4, -1), (1, 1, -2)}
    orange = {(1, 2, -2), (2, 2, -2), (3, 2, -2)}
    green = {(4, 0, -1), (4, 1, -1), (4, 2, -1), (4, 2, -2)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '5C4B78', 0, frame, True),
            part('Kırmızı', 'FF5A52', 1, red), part('Turuncu', 'FF7B42', 0, orange),
            part('Yeşil', '42DFA8', 1, green)]


def mercan():
    # Sunken coral reef sliding-tile board around a fixed reef spur.
    arena = {(x, y) for x in range(0, 4) for y in range(-2, 3)} | {(-1, 0)}
    arena.remove((1, -2))
    frame = {(x, y, -1) for x in range(-1, 5) for y in range(-3, 4) if (x, y) not in arena}
    frame |= {(x, y, 0) for x in range(-1, 5) for y in (-3, 3)}
    frame |= {(4, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, 1) for x in range(-1, 5) for y in range(-3, 4)}
    frame |= {(x, y, -2) for x in (-1, 4) for y in range(-3, 4) if (x, y) != (-1, 0)}
    frame |= {(x, y, -2) for x in range(0, 4) for y in (-3, 3)} | {(1, -2, -2)}
    star = second_axis(part('Yıldız', 'FFB329', 0, key(3) | {(3, 0, -1), (3, 0, -2)}), 1)
    tile = lambda cells: {(x, y, z) for x, y in cells for z in (-1, -2)}
    return [star, part('Gövde', '1F7C8C', 0, frame, True),
            part('Pembe', 'F65C8E', 1, tile([(0, 0), (0, 1)])),
            part('Mavi', '4BC8FF', 0, tile([(0, 2), (1, 2)])),
            part('Turuncu', 'FF7B42', 1, tile([(2, 1), (2, 2)])),
            part('Yeşil', '42DFA8', 0, tile([(1, -1), (2, -1)])),
            part('Mor', '9B6EFF', 1, tile([(0, -2), (0, -1)]))]


def kubbe():
    # Three nested observatory window-arches coupled by an upper emerald keystone bar.
    case = {(x, y, 2) for x in range(-1, 5) for y in range(-4, 5)}
    case |= {(x, y, 1) for x in range(-1, 5) for y in (-4, 4)}
    case |= {(5, 0, 2), (5, 0, 1), (5, 0, 0), (4, 0, 2)}
    case |= {(-2, 4, z) for z in (-2, -1, 0, 1, 2)} | {(-2, 3, -2), (4, 3, -2)}
    case |= {(x, 4, -2) for x in range(-1, 5)}
    parts = [part('Anahtar', 'FFB329', 0, key(4) | {(4, 0, -1)}),
             part('Gövde', '3A5CA8', 0, case, True)]
    for x, bias, name, color, spire in [
        (-1, -1, 'Mavi', '4BC8FF', True),
        (1, 1, 'Mor', '9B6EFF', False),
        (3, -1, 'Turuncu', 'FF7B42', True),
    ]:
        bar = {(x, y + bias, 1) for y in range(-2, 3)}
        bar |= {(x, y + bias, -1) for y in (-2, -1, 1, 2)}
        bar |= {(x, y + bias, 0) for y in (-2, 2)}
        if spire:
            bar.add((x, 2, -1))
        parts.append(part(name, color, 1, bar))
    green = {(x, 3, -2) for x in (0, 1, 2, 3)} | {(0, 3, -1), (3, 3, -1)}
    parts.append(part('Yeşil', '42DFA8', 0, green))
    return parts


def firtina():
    # Lightning zigzag 2-axis maze guarded by three crossing storm shuttles.
    track = {(4, 0), (4, 1), (4, 2), (3, 2), (2, 2), (2, 1), (2, 0),
             (2, -1), (2, -2), (1, -2), (0, -2), (0, -1), (0, 0), (-1, 0)}
    frame = {(x, y, -1) for x in range(-1, 6) for y in range(-3, 4) if (x, y) not in track}
    frame |= {(x, y, 0) for x in range(-1, 6) for y in (-3, 3)}
    frame |= {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, 1) for x in range(-1, 6) for y in range(-3, 4)}
    frame |= {(-1, 1, -2), (5, 1, -2), (1, -1, -2), (5, -1, -2), (5, 0, -2), (0, -3, -2), (0, 3, -2)}
    star = second_axis(part('Yıldız', 'FFB329', 0, key(4) | {(4, 0, -1), (4, 0, -2)}), 1)
    orange = {(1, 1, -2), (2, 1, -2)}
    green = {(2, -1, -2), (3, -1, -2), (3, 0, -2)}
    blue = {(0, -1, -2), (0, 0, -2), (1, 0, -2)}
    return [star, part('Gövde', '49567A', 0, frame, True),
            part('Turuncu', 'FF7B42', 0, orange), part('Yeşil', '42DFA8', 0, green),
            part('Mavi', '4BC8FF', 1, blue)]


def buzul():
    # Sealed icy front crest hiding a 4-way pinwheel vault on the back face.
    frame = {(x, y, -1) for x in range(-2, 4) for y in range(-3, 4)}
    frame |= {(x, y, 1) for x in range(-2, 4) for y in range(-3, 4) if x in (-2, 3) or y in (-3, 3)}
    frame |= {(x, y, 0) for x in range(-2, 4) for y in (-3, 3)}
    frame |= {(3, y, 0) for y in (-2, -1, 2)} | {(-2, y, 0) for y in (-2, 2)}
    k = key(3) | {(3, 1, 0)}
    red = {(2, -1, 1), (2, 0, 1), (2, 1, 1), (2, 1, 0)}
    purple = {(0, 2, 1), (1, 2, 1), (2, 2, 1)}
    blue = {(-1, -1, 1), (-1, 0, 1), (-1, 1, 1), (-1, 2, 1), (-1, 2, 0)}
    green = {(-1, -2, 1), (0, -2, 1), (1, -2, 1)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '387A9E', 0, frame, True),
            part('Kırmızı', 'FF5A52', 1, red), part('Mor', '9B6EFF', 0, purple),
            part('Mavi', '4BC8FF', 1, blue), part('Yeşil', '42DFA8', 0, green)]


def sarnic():
    # Four submerged marble columns interlocking via side lugs beneath a red lintel bar.
    k = key(6) | {(6, 0, -1)}
    frame = {(x, y, 1) for x in range(-2, 7) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-2, 7) for z in (-2, -1, 0)}
    frame |= {(x, 3, z) for x in range(-2, 7) for z in (-2, -1, 0)}
    frame |= {(-2, y, z) for y in range(-2, 3) for z in (-1, 0) if not (z == 0 and y in (-1, 0, 1)) and not (z == -1 and y == 0)}
    frame |= {(6, y, z) for y in range(-2, 3) for z in (-1, 0) if y != 0}
    frame |= {(-2, 2, -2), (6, 2, -2), (-2, -2, -2), (-2, -1, -2), (-2, 1, -2)}
    blue = {(-1, y, -1) for y in (-2, 0, 1)} | {(-1, y, -2) for y in (-2, -1, 0, 1)} | {(0, 0, -2)}
    green = {(1, y, -1) for y in (-2, 0, 1)} | {(1, y, -2) for y in (-2, -1, 0)} | {(0, -1, -2), (2, 0, -2)}
    orange = {(3, y, -1) for y in (-2, 0, 1)} | {(3, y, -2) for y in (-2, -1, 0)} | {(2, -1, -2)}
    pink = {(5, y, -1) for y in (-1, 0, 2)} | {(5, y, -2) for y in (0, 1, 2)}
    red = {(x, 2, -2) for x in range(-1, 5)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '525B84', 0, frame, True),
            part('Mavi', '4BC8FF', 1, blue), part('Yeşil', '42DFA8', 1, green),
            part('Turuncu', 'FF7B42', 1, orange), part('Pembe', 'F65C8E', 1, pink),
            part('Kırmızı', 'FF5A52', 0, red)]


def can():
    # Double-clapper push-back lock: two opposing Z-clappers and a hooked bronze yoke.
    k = key(4) | {(2, 0, -1), (2, 0, -2), (2, 1, 0)}
    case = {(x, y, 1) for x in range(0, 7) for y in range(-3, 4)}
    case |= {(x, y, z) for x in range(0, 7) for y in (-3, 3) for z in (-1, 0)}
    case |= {(6, 0, 0), (6, 1, 0), (6, -1, 0)}
    case |= {(3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4)}
    case |= {(0, -3, -2), (0, -3, -3), (0, -2, -3), (1, 2, -1), (2, 2, -1)}
    orange = {(1, 0, -1), (1, 1, -1), (2, 1, -1), (1, 0, -2)}
    blue = {(3, 1, 0), (3, 1, -1), (3, 2, -1), (3, 2, -2)}
    green = {(1, -1, -1), (1, -2, -1), (0, -2, -1), (0, -2, -2)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '6E5490', 0, case, True),
            part('Turuncu', 'FF7B42', 1, orange), part('Mavi', '4BC8FF', 2, blue),
            part('Yeşil', '42DFA8', 2, green)]


def saat():
    # Dual-prong sundial lock: both linked prongs must clear three clockwork gates.
    path = {(4, 0), (4, 1), (3, 1), (2, 1), (2, 0), (2, -1), (1, -1), (0, -1), (0, 0), (-1, 0)}
    upper = {(x, y + 2) for x, y in path} | {(4, 1), (0, 3)}
    lower = {(x, y - 2) for x, y in path} | {(4, -1), (2, -1)}
    case = {(x, y, -1) for x in range(-1, 6) for y in range(-4, 5) if (x, y) not in upper | lower}
    case -= {(3, 1, -1), (3, 2, -1), (1, -2, -1), (1, -1, -1)}
    case |= {(x, y, 1) for x in range(-1, 6) for y in range(-4, 5)}
    case |= {(x, y, 0) for x in range(-1, 6) for y in (-4, 4)}
    case |= {(5, y, 0) for y in range(-3, 4)} | {(0, 0, -2), (4, 0, -2)}
    pin = key(4) | {(4, y, 0) for y in range(-2, 3)} | {(4, y, z) for y in (-2, 2) for z in (-1, -2)}
    red = {(3, 1, -2), (3, 2, -2), (3, 3, -2), (3, 2, -1)}
    green = {(1, -3, -2), (1, -2, -2), (1, -1, -2), (1, -2, -1)}
    blue = {(1, 0, -2), (2, 0, -2)}
    return [second_axis(part('Yıldız', 'FFB329', 0, pin), 1), part('Gövde', '7A5C48', 0, case, True),
            part('Kırmızı', 'FF5A52', 1, red), part('Yeşil', '42DFA8', 1, green),
            part('Mavi', '4BC8FF', 0, blue)]


def safak():
    # Grand 30th-level Dawn Vault: 2-axis star key, shaft-cleared Z-pin, removable Lunar Silver Dawn Seal & temple gates.
    track = {(4, 0), (4, -1), (4, -2), (3, -2), (2, -2), (2, -1), (2, 0), (2, 1), (2, 2),
             (1, 2), (0, 2), (0, 1), (0, 0), (-1, 0)}
    frame = {(x, y, -1) for x in range(-1, 6) for y in range(-3, 4) if (x, y) not in track}
    frame -= {(3, -1, -1), (3, 0, -1)}
    frame |= {(x, y, 0) for x in range(-1, 6) for y in (-3, 3)}
    frame |= {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, 1) for x in range(-1, 6) for y in range(-3, 4)}
    frame |= {(-1, 2, -2), (5, 2, -2), (3, 3, -2), (0, -1, -2)}
    frame |= {(3, -3, -2), (3, -3, -3), (3, -2, -3), (3, -1, -3)}
    star = second_axis(part('Yıldız', 'FFB329', 0, key(4) | {(4, 0, -1), (4, 0, -2)}), 1)
    silver = {(0, y, -2) for y in range(0, 5)} | {(1, 1, -2), (1, 3, -2), (1, 4, -2)}
    blue = {(1, 2, -2), (2, 2, -2)}
    red = {(3, 0, -2), (3, 1, -2), (3, 2, -2)}
    green = {(3, -1, -2), (3, -1, -1), (3, 0, -1)}
    return [star, part('Gövde', '3A5E9E', 0, frame, True),
            part('Gümüş', 'E3E8F2', 1, silver), part('Mavi', '4BC8FF', 0, blue),
            part('Kırmızı', 'FF5A52', 1, red), part('Yeşil', '42DFA8', 2, green)]


def usturlab():
    # L31: Captive twin-notch brass shuttle locked by a lower crimson bar (5 moves).
    k = key(4) | {(4, 0, -1)}
    blue = {(1, 1, -1), (1, 2, -1), (2, 2, -1), (3, 2, -1),
            (3, 2, -2), (3, 1, -2), (3, 0, -2), (3, 0, -1), (3, -1, -1)}
    red = {(2, -2, -1), (3, -2, -1), (2, -2, -2), (3, -2, -2)}
    frame = {(x, y, 1) for x in range(-1, 6) for y in range(-3, 4)}
    frame |= {(x, y, 0) for x in range(-1, 6) for y in (-3, 3)}
    frame |= {(x, -3, z) for x in range(-1, 6) for z in (-2, -1)}
    frame |= {(x, 3, z) for x in range(-1, 6) for z in (-2, -1)}
    frame |= {(-1, y, 0) for y in (-2, 2)} | {(5, y, 0) for y in range(-2, 3)}
    frame |= {(5, y, -1) for y in range(-2, 3)}
    frame |= {(-1, y, -1) for y in (-2, -1, 1, 2)}
    frame |= {(0, -2, -1), (0, -2, -2), (4, -2, -1), (4, -2, -2)}
    frame |= {(0, 2, -1), (4, 2, -1), (4, 2, -2)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '3A4F8C', 0, frame, True),
            part('Mavi', '4BC8FF', 1, blue), part('Kırmızı', 'FF5A52', 0, red)]


def mercek():
    # L32: Two-axis observatory lens channel guarded by a crossing sapphire bridge and amber shutter (6 moves).
    track = {(4, 0), (4, 1), (4, 2), (3, 2), (2, 2), (2, 1), (2, 0), (1, 0), (0, 0), (-1, 0)}
    frame = {(x, y, -1) for x in range(-1, 6) for y in range(-3, 4) if (x, y) not in track}
    frame |= {(x, y, 0) for x in range(-1, 6) for y in (-3, 3)}
    frame |= {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, 1) for x in range(-1, 6) for y in range(-3, 4)}
    frame |= {(1, 1, -2), (5, 1, -2), (5, 0, -2), (0, 3, -2), (0, -1, -2)}
    star = second_axis(part('Yıldız', 'FFB329', 0, key(4) | {(4, 0, -1), (4, 0, -2)}), 1)
    blue = {(2, 1, -2), (3, 1, -2), (3, 0, -2)}
    orange = {(0, 0, -2), (0, 1, -2)}
    return [star, part('Gövde', '2B5B8E', 0, frame, True),
            part('Mavi', '4BC8FF', 0, blue), part('Turuncu', 'FF7B42', 1, orange)]


def muhur():
    # L33: Three-stop vertical bolt interlocked with a Z-axis depth seal and upper latch (7 moves).
    k = key(4) | {(4, 0, -1)}
    blue = {(1, 0, -1), (1, 1, -1), (1, 2, -1),
            (1, 1, -2), (2, 1, -2), (3, 1, -2), (3, 0, -2),
            (3, 0, -1), (3, -1, -1)}
    red = {(1, 3, -1), (2, 3, -1), (2, 3, -2), (3, 3, -2)}
    green = {(4, y, -2) for y in range(-1, 4)} | {(4, -1, -3), (3, -1, -3)}
    frame = {(x, y, 1) for x in range(-1, 6) for y in range(-3, 5)}
    frame |= {(x, y, 0) for x in range(-1, 6) for y in (-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 6) for z in (-3, -2, -1)}
    frame |= {(x, 4, z) for x in range(-1, 6) for z in (-2, -1)}
    frame |= {(5, y, 0) for y in range(-2, 4)}
    frame |= {(5, y, -1) for y in range(-2, 4)}
    frame |= {(5, y, -2) for y in (-2, -1, 2, 3)}
    frame |= {(-1, y, 0) for y in (-2, 2, 3)}
    frame |= {(-1, y, -1) for y in (-2, -1, 1, 2, 3)}
    frame |= {(0, 3, -1), (0, 3, -2), (4, 3, 0)}
    frame |= {(4, -3, -4), (4, -2, -4), (4, -1, -4)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '6E4B7E', 0, frame, True),
            part('Mavi', '4BC8FF', 1, blue), part('Kırmızı', 'FF5A52', 0, red),
            part('Yeşil', '42DFA8', 2, green)]


def mahzen():
    # L34: Sealed stone front vault hiding three reversible rear bolts (8 moves).
    k = key(3) | {(2, -1, 0)}
    frame = {(x, y, -1) for x in range(-2, 4) for y in range(-3, 3)}
    frame |= {(x, y, 1) for x in range(-2, 4) for y in range(-3, 3) if x in (-2, 3) or y in (-3, 2)}
    frame |= {(x, y, 0) for x in range(-2, 4) for y in (-3, 2)}
    frame |= {(3, y, 0) for y in (-2, -1, 1)} | {(-2, -2, 0), (2, -2, 1), (0, 1, 0)}
    blue = {(-1, -2, 1), (-1, -1, 1), (-1, 0, 1), (-1, -2, 0)}
    green = {(0, -2, 1), (1, -2, 1)}
    red = {(1, -1, 1), (1, 0, 1), (1, 1, 1), (1, -1, 0)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '525E8A', 0, frame, True),
            part('Mavi', '4BC8FF', 1, blue), part('Yeşil', '42DFA8', 0, green),
            part('Kırmızı', 'FF5A52', 1, red)]


def kopru():
    # L35: Two-stage suspension bridge lock: pull halfway to unpin the far arch, then reset both arches (9 moves).
    k = key(7) | {(2, 1, 0), (3, -1, 0), (3, -1, -1), (7, -1, 0), (7, -1, -1)}
    frame = {(x, y, 1) for x in range(-1, 8) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 8) for z in (-1, 0)}
    frame |= {(x, 3, z) for x in range(-1, 8) for z in (-2, -1, 0)}
    frame |= {(-1, y, z) for y in (-2, 2) for z in (-1, 0)}
    frame |= {(7, y, z) for y in (-2, 1, 2) for z in (-1, 0)}
    frame |= {(-1, 2, -2), (5, 2, -2), (6, 2, -2), (7, 2, -2), (3, -2, -1), (3, 1, 0)}
    frame |= {(0, 0, -2), (0, -1, -2), (0, -2, -2), (0, -3, -2), (-1, -2, -2), (-1, -3, -2)}
    red = {(0, 0, -1), (0, 1, -1), (0, 1, 0), (0, 1, -2)}
    green = {(3, y, -1) for y in (0, 1, 2)}
    blue = {(x, 2, -2) for x in range(0, 4)} | {(0, 2, -1), (2, 2, -1)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '1F7270', 0, frame, True),
            part('Kırmızı', 'FF5A52', 1, red), part('Yeşil', '42DFA8', 1, green),
            part('Mavi', '4BC8FF', 0, blue)]


def cini():
    # L36: Compact Iznik ceramic sliding-tile courtyard with twin archway spurs (10 moves).
    arena = {(x, y) for x in range(0, 4) for y in range(-2, 3)} | {(-1, 0)}
    arena.remove((2, -2))
    arena.remove((2, 2))
    frame = {(x, y, -1) for x in range(-1, 5) for y in range(-3, 4) if (x, y) not in arena}
    frame |= {(x, y, 0) for x in range(-1, 5) for y in (-3, 3)}
    frame |= {(4, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, 1) for x in range(-1, 5) for y in range(-3, 4)}
    frame |= {(x, y, -2) for x in (-1, 4) for y in range(-3, 4) if (x, y) != (-1, 0)}
    frame |= {(x, y, -2) for x in range(0, 4) for y in (-3, 3)} | {(2, -2, -2), (2, 2, -2)}
    star = second_axis(part('Yıldız', 'FFB329', 0, key(3) | {(3, 0, -1), (3, 0, -2)}), 1)
    tile = lambda cs: {(x, y, z) for x, y in cs for z in (-1, -2)}
    return [star, part('Gövde', '1B6B82', 0, frame, True),
            part('Pembe', 'F65C8E', 1, tile([(0, -1), (0, 0)])),
            part('Mavi', '4BC8FF', 0, tile([(1, -1), (2, -1)])),
            part('Turuncu', 'FF7B42', 1, tile([(2, 0), (2, 1)])),
            part('Yeşil', '42DFA8', 0, tile([(0, 2), (1, 2)]))]


def kama():
    # L37: Push-back crucible with a removable silver wedge and triple-notch emerald comb (11 moves).
    k = key(5) | {(5, -1, 0), (5, -1, -1), (1, 1, 0)}
    silver = {(0, 1, 0), (0, 1, -1), (0, 2, -1), (0, 3, -1), (0, 4, -1), (0, 1, -2)}
    orange = {(x, 2, -2) for x in range(0, 5)}
    green = {(x, 1, -1) for x in range(1, 6)} | {(1, 0, -1), (5, 0, -1), (5, 2, -1), (5, 2, -2),
             (3, 1, -2), (3, 0, -2), (3, -1, -2), (3, -1, -1)}
    frame = {(x, y, 1) for x in range(-1, 8) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 8) for z in (-2, -1, 0)}
    frame |= {(x, 3, z) for x in range(-1, 8) for z in (-2, -1, 0) if x != 0}
    frame |= {(-1, -2, 0), (-1, 2, 0), (-1, -2, -1), (-1, 0, -1), (-1, 1, -1), (-1, 2, -1), (-1, 2, -2)}
    frame |= {(-1, 0, -2), (-1, 1, -2), (0, 0, -2)}
    frame |= {(7, y, z) for y in range(-2, 3) for z in (-1, 0)}
    frame |= {(6, 2, -2), (6, 2, -1), (6, 3, -2)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '5A3B5E', 0, frame, True),
            part('Gümüş Kama', 'DCE6F5', 1, silver), part('Turuncu', 'FF7B42', 0, orange),
            part('Yeşil', '42DFA8', 1, green)]


def terazi():
    # L38: Dual-prong balance scale where a swinging blue beam couples opposing ruby and jade gates (12 moves).
    path = {(4, 0), (4, 1), (3, 1), (2, 1), (2, 0), (2, -1), (1, -1), (0, -1), (0, 0), (-1, 0)}
    upper = {(x, y + 2) for x, y in path} | {(4, 1), (0, 3)}
    lower = {(x, y - 2) for x, y in path} | {(4, -1), (2, -1)}
    case = {(x, y, -1) for x in range(-1, 6) for y in range(-4, 5) if (x, y) not in upper | lower}
    case -= {(3, 1, -1), (3, 2, -1), (1, -2, -1), (1, -1, -1)}
    case |= {(x, y, 1) for x in range(-1, 6) for y in range(-4, 5)}
    case |= {(x, y, z) for x in range(-1, 6) for y in (-4, 4) for z in (-2, 0)}
    case |= {(5, y, z) for y in range(-3, 4) for z in (-2, 0)}
    case |= {(-1, -3, -2), (-1, -1, -2), (-1, 0, -2), (-1, 3, -2)}
    pin = key(4) | {(4, y, 0) for y in range(-2, 3)} | {(4, y, z) for y in (-2, 2) for z in (-1, -2)}
    red = {(3, 1, -2), (3, 2, -2), (3, 3, -2), (3, 2, -1)}
    green = {(1, -3, -2), (1, -2, -2), (1, -1, -2), (1, -2, -1), (-1, 1, -2)}
    green |= {(x, y, -3) for x in (-1, 0, 1) for y in (-1, 0, 1)}
    blue = {(1, 0, -2), (2, 0, -2), (3, 0, -2)}
    return [second_axis(part('Yıldız', 'FFB329', 0, pin), 1), part('Gövde', '6E4D3B', 0, case, True),
            part('Kırmızı', 'FF5A52', 1, red), part('Yeşil', '42DFA8', 1, green),
            part('Mavi', '4BC8FF', 0, blue)]


def kule():
    # L39: Three-axis (X+Y+Z) celestial watchtower vault with a removable silver cap (13 moves).
    k = key(5) | {(5, -1, 0), (5, -1, -1), (1, 1, 0)}
    silver = {(0, 1, 0), (0, 1, -1), (0, 2, -1), (0, 3, -1), (0, 4, -1), (0, 1, -2)}
    red = {(x, 1, -1) for x in range(1, 6)} | {(1, 0, -1), (5, 0, -1),
           (3, 1, -2), (3, 0, -2), (3, -1, -2), (3, -1, -1),
           (5, 1, -2), (5, 1, -3), (5, 2, -3)}
    blue = {(x, 2, -2) for x in range(0, 5)}
    green = {(5, 2, -2), (6, 2, -2)}
    frame = {(x, y, 1) for x in range(-1, 8) for y in range(-3, 4)}
    frame |= {(x, -3, z) for x in range(-1, 8) for z in (-3, -2, -1, 0)}
    frame |= {(x, 3, z) for x in range(-1, 8) for z in (-3, -2, -1, 0) if x != 0}
    frame |= {(-1, -2, 0), (-1, 2, 0), (-1, -2, -1), (-1, 0, -1), (-1, 1, -1), (-1, 2, -1), (-1, 2, -2)}
    frame |= {(-1, 0, -2), (-1, 1, -2), (0, 0, -2)}
    frame |= {(7, y, z) for y in range(-2, 3) for z in (-2, -1, 0)}
    frame |= {(6, 2, -1), (6, 3, -4), (6, 2, -4)}
    return [part('Anahtar', 'FFB329', 0, k), part('Gövde', '423D7E', 0, frame, True),
            part('Gümüş Kapak', 'DCE6F5', 1, silver), part('Kırmızı', 'FF5A52', 1, red),
            part('Mavi', '4BC8FF', 0, blue), part('Yeşil', '42DFA8', 2, green)]


def dolunay():
    # L40: Grand Full Moon finale — 2-axis star, Z-depth pin, removable lunar silver seal & resetting exit gate (14 moves).
    track = {(6, 0), (6, -1), (6, -2), (5, -2), (4, -2), (4, -1), (4, 0), (4, 1), (4, 2),
             (3, 2), (2, 2), (2, 1), (2, 0), (2, -1), (2, -2), (1, -2), (0, -2), (0, -1), (0, 0), (-1, 0)}
    frame = {(x, y, -1) for x in range(-1, 8) for y in range(-3, 4) if (x, y) not in track}
    frame -= {(5, -1, -1), (5, 0, -1)}
    frame |= {(x, y, 0) for x in range(-1, 8) for y in (-3, 3)}
    frame |= {(7, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, 1) for x in range(-1, 8) for y in range(-3, 4)}
    frame |= {(1, 2, -2), (7, 2, -2), (5, 3, -2), (3, 0, -2)}
    frame |= {(5, -3, -2), (5, -3, -3), (5, -2, -3), (5, -1, -3)}
    star = second_axis(part('Yıldız', 'FFB329', 0, key(6) | {(6, 0, -1), (6, 0, -2)}), 1)
    silver = {(2, y, -2) for y in range(0, 5)} | {(3, 1, -2), (3, 3, -2), (3, 4, -2)}
    blue = {(3, 2, -2), (4, 2, -2)}
    red = {(5, 0, -2), (5, 1, -2), (5, 2, -2), (-1, 1, -2)} | {(x, 1, -3) for x in range(-1, 6)}
    green = {(5, -1, -2), (5, -1, -1), (5, 0, -1)}
    return [star, part('Gövde', '2B3F7A', 0, frame, True),
            part('Gümüş Mühür', 'E3E8F2', 1, silver), part('Mavi', '4BC8FF', 0, blue),
            part('Kırmızı', 'FF5A52', 1, red), part('Yeşil', '42DFA8', 2, green)]


def emanet_base(housing_color='2E4A84', left_color='4BC8FF', right_color='FF6278'):
    bow = {(x, y, 0) for x in (-5, -4, -3) for y in (-1, 0, 1) if (x, y) != (-4, 0)}
    k = bow | {(x, 0, 0) for x in range(-2, 4)}
    frame = {(x, y, 1) for x in range(-2, 5) for y in range(-2, 3)}
    frame |= {(x, y, z) for x in range(-2, 5) for y in (-2, 2) for z in (-1, 0)}
    frame |= {(4, y, 0) for y in (-1, 0, 1)} | {(4, -1, -1), (4, 1, -1)}
    left_dial = {(x, y, -1) for x in range(-2, 1) for y in range(-1, 2) if (x, y) != (0, 0)}
    right_dial = {(x, y, -1) for x in range(1, 4) for y in range(-1, 2) if (x, y) != (3, 0)}
    pearl = {(0, 0, -1)}
    return [part('Anahtar', 'FFB329', 0, k),
            part('Gövde', housing_color, 0, frame, True),
            part('Sol Çark', left_color, 1, left_dial),
            part('Sağ Çark', right_color, 1, right_dial),
            part('İnci', 'EEF4FF', 0, pearl)]


def emanet():
    # L41: Seri IX — Emanet (6 moves).
    return emanet_base('2E4A84', '4BC8FF', 'FF6278')


def nobet():
    # L42: Emanet + Nöbet Pimi (7 moves) — top emerald locking pawl alternates which dial can turn.
    parts = emanet_base('23557A', '52CFFF', 'FF6B72')
    pin = {(-2, 2, -2), (-1, 2, -2), (-1, 1, -2)}
    parts.append(part('Nöbet Pimi', '42DFA8', 0, pin))
    return parts


def iskele():
    # L43: Emanet + Aktarım Köprüsü (8 moves) — bottom amber drawbridge locks dials while bridging pearl.
    parts = emanet_base('3E3C7E', '4ACBFF', 'FA5D8C')
    bridge = {(0, -2, -2), (1, -2, -2)}
    parts.append(part('Köprü', 'FF9638', 1, bridge))
    return parts


def medcezir():
    # L44: Emanet + Nöbet Pimi + Köprü (9 moves) — both locking pin and drawbridge combined!
    parts = emanet_base('1F5E72', '53B8FF', 'FF6078')
    pin = {(-2, 2, -2), (-1, 2, -2), (-1, 1, -2)}
    bridge = {(0, -2, -2), (1, -2, -2)}
    parts.append(part('Nöbet Pimi', '42DFA8', 0, pin))
    parts.append(part('Köprü', 'FF9638', 1, bridge))
    return parts


def sedef():
    # L45: Seri IX Finali — Coupled Reverse-Gears (Yörünge x Emanet) + Pin + Bridge + Dual Alignment (11 moves).
    parts = emanet_base('2A356E', '58C8FF', 'E85D9A')
    pin = {(-2, 2, -2), (-1, 2, -2), (-1, 1, -2)}
    bridge = {(0, -2, -2), (1, -2, -2)}
    parts.append(part('Kavrama Pimi', '42DFA8', 0, pin))
    parts.append(part('Köprü', 'FF9638', 1, bridge))
    return parts


def pocket_key(peg_x):
    bow = {(x, y, 0) for x in (-5, -4, -3) for y in (-1, 0, 1) if (x, y) != (-4, 0)}
    return bow | {(x, 0, 0) for x in range(-2, peg_x + 1)} | {(peg_x, 0, -1)}


def yuva():
    # L46: 100% real Motion.cs physical Top-Pocket & Bottom-Latch lock (5 moves, 218 states, 0 dead ends).
    k = pocket_key(4)
    frame = {(x, y, 1) for x in range(-2, 6) for y in range(-3, 4)}
    frame |= {(x, y, 0) for x in range(-2, 6) for y in (-3, 3)} | {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, -1) for x in range(-2, 6) for y in (-3, 3)} | {(5, y, -1) for y in range(-2, 3)}
    frame |= {(-2, y, -1) for y in (-2, -1, 1, 2)}
    frame |= {(x, 2, -1) for x in (-1, 0, 1, 3, 4)}
    frame |= {(x, -2, -1) for x in (-1, 1, 2, 3, 4)}
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '30467A', 0, frame, True),
        part('Üst Sürgü', '42DFA8', 0, {(2, 1, -1), (3, 1, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(2, -1, -1), (2, 0, -1)}),
        part('Turuncu Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(0, 0, -1), (0, 1, -1)}),
    ]


def civi():
    # L47: 100% real Motion.cs physical Depth-Pin + Pocket lock (7 moves, 265 stops, 0 dead ends).
    k = pocket_key(4)
    frame = {(x, y, 1) for x in range(-2, 6) for y in range(-3, 4)}
    frame |= {(x, y, 0) for x in range(-2, 6) for y in (-3, -2, 2, 3)} | {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, -1) for x in range(-2, 6) for y in (-3, 3)} | {(5, y, -1) for y in range(-2, 3)}
    frame |= {(-2, y, -1) for y in (-2, -1, 1, 2)}
    frame |= {(x, 2, -1) for x in (-1, 0, 1, 4)}
    frame |= {(x, -2, -1) for x in (-1, 1, 2, 4)}
    frame |= {(3, -3, -2), (3, -3, -3), (3, -3, -4), (3, -2, -4)}
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2D5072', 0, frame, True),
        part('Derinlik Pimi', 'B084FF', 2, {(3, -2, -1), (3, -2, -2)}),
        part('Yeşil Pim', '42DFA8', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Üst Sürgü', 'FF9238', 0, {(1, 1, -1), (2, 1, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(2, -1, -1), (2, 0, -1)}),
        part('Turuncu Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(0, 0, -1), (0, 1, -1)}),
    ]


def soket():
    # L48: 100% real Motion.cs True Key-Pass & Return-Pin Reversal (8 moves, 114 states, 0 dead ends).
    k = pocket_key(4)
    frame = {(x, y, 1) for x in range(-2, 6) for y in range(-3, 4)}
    frame |= {(x, y, 0) for x in range(-2, 6) for y in (-3, 3)} | {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, -1) for x in range(-2, 6) for y in (-3, 3)} | {(5, y, -1) for y in range(-2, 3)}
    frame |= {(-2, y, -1) for y in (-2, -1, 1, 2)}
    frame |= {(x, 2, -1) for x in (-1, 0, 2, 4)}
    frame |= {(x, -2, -1) for x in (0, 1, 2, 3, 4)}
    frame |= {(0, 1, -1)}
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '44397A', 0, frame, True),
        part('Üst Sürgü', '42DFA8', 0, {(1, 1, -1), (2, 1, -1)}),
        part('Mor Pim', 'B084FF', 1, {(3, -1, -1), (3, 0, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(1, -1, -1), (1, 0, -1)}),
        part('Turuncu Mandal', 'FF9238', 0, {(-1, -1, -1), (0, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(-1, 0, -1), (-1, 1, -1)}),
    ]


def mengene():
    # L49: 100% real Motion.cs Key-Pass Reversal + Top Depth Pin (9 moves, 305 stops, 0 dead ends).
    k = pocket_key(4)
    frame = {(x, y, 1) for x in range(-2, 6) for y in range(-3, 4)}
    frame |= {(x, y, 0) for x in range(-2, 6) for y in (-3, -2, 2, 3)} | {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, -1) for x in range(-2, 6) for y in (-3, 3)} | {(5, y, -1) for y in range(-2, 3)}
    frame |= {(-2, y, -1) for y in (-2, -1, 1, 2)}
    frame |= {(x, 2, -1) for x in (-1, 0, 2, 4)}
    frame |= {(x, -2, -1) for x in (0, 1, 2, 3, 4)}
    frame |= {(0, 1, -1), (3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4)}
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '254B6E', 0, frame, True),
        part('Derinlik Pimi', '42DFA8', 2, {(3, 2, -1), (3, 2, -2)}),
        part('Üst Sürgü', 'FA6088', 0, {(1, 1, -1), (2, 1, -1)}),
        part('Mor Pim', 'B084FF', 1, {(3, -1, -1), (3, 0, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(1, -1, -1), (1, 0, -1)}),
        part('Turuncu Mandal', 'FF9238', 0, {(-1, -1, -1), (0, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(-1, 0, -1), (-1, 1, -1)}),
    ]


def hazne():
    # L50: Seri X Finali & 50. Bölüm — Dual Z-Depth Pins + True Key-Pass Reversal (10 moves, 522 stops, 0 dead ends).
    k = pocket_key(4)
    frame = {(x, y, 1) for x in range(-2, 6) for y in range(-3, 4)}
    frame |= {(x, y, 0) for x in range(-2, 6) for y in (-3, -2, 2, 3)} | {(5, y, 0) for y in range(-2, 3)}
    frame |= {(x, y, -1) for x in range(-2, 6) for y in (-3, 3)} | {(5, y, -1) for y in range(-2, 3)}
    frame |= {(-2, y, -1) for y in (-2, -1, 1, 2)}
    frame |= {(x, 2, -1) for x in (-1, 0, 2, 4)}
    frame |= {(x, -2, -1) for x in (0, 1, 2, 3, 4)}
    frame |= {(0, 1, -1), (3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4)}
    frame |= {(-1, -3, -2), (-1, -3, -3), (-1, -3, -4), (-1, -2, -4)}
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2D336B', 0, frame, True),
        part('Üst Pim', 'B084FF', 2, {(3, 2, -1), (3, 2, -2)}),
        part('Alt Pim', 'FA6088', 2, {(-1, -2, -1), (-1, -2, -2)}),
        part('Üst Sürgü', 'FF9238', 0, {(1, 1, -1), (2, 1, -1)}),
        part('Mor Pim', '42DFA8', 1, {(3, -1, -1), (3, 0, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(1, -1, -1), (1, 0, -1)}),
        part('Turuncu Mandal', 'FF78AD', 0, {(-1, -1, -1), (0, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(-1, 0, -1), (-1, 1, -1)}),
    ]


def gezgin_frame(open_top=(), open_bot=(), extra=()):
    f = {(x, y, 1) for x in range(-2, 6) for y in range(-3, 4)}
    f |= {(x, y, 0) for x in range(-2, 6) for y in (-3, -2, 2, 3)} | {(5, y, 0) for y in range(-2, 3)}
    f |= {(x, y, -1) for x in range(-2, 6) for y in (-3, 3)} | {(5, y, -1) for y in range(-2, 3)}
    f |= {(-2, y, -1) for y in (-2, -1, 1, 2)}
    f |= {(x, 2, -1) for x in range(-1, 5) if x not in open_top}
    f |= {(x, -2, -1) for x in range(-1, 5) if x not in open_bot}
    f |= set(extra)
    return f


def gezgin():
    # L51: Seri XI Giriş — 2-Axis Gezgin Taş (X+Y) corner weave (5 moves, 56 stops, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(3,), open_bot=(2,), extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2B3E72', 0, frame, True),
        part('Gezgin Taş', '42DFA8', 0, {(0, 0, -1), (0, 1, -1)}, lane2=1),
        part('Mavi Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
        part('Turuncu Mandal', 'FF9238', 0, {(2, -1, -1), (3, -1, -1)}),
    ]


def kavsak():
    # L52: Kavşak — Gezgin Taş (X+Y) + Dual-Pocket Junction (6 moves, 126 stops, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 3), open_bot=(2,), extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '343A78', 0, frame, True),
        part('Gezgin Taş', '42DFA8', 0, {(1, 0, -1), (1, 1, -1)}, lane2=1),
        part('Mavi Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
        part('Turuncu Mandal', 'FF9238', 0, {(1, -1, -1), (2, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(0, -1, -1), (0, 0, -1)}),
    ]


def kosegen():
    # L53: Köşegen — Dual 2-Axis Gezgin Taşlar (X+Y) Klotski choreography (7 moves, 143 stops, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(3,), open_bot=(0,), extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '24496D', 0, frame, True),
        part('Zümrüt Gezgin', '42DFA8', 0, {(1, 0, -1), (1, 1, -1)}, lane2=1),
        part('Safir Gezgin', '4BC8FF', 0, {(2, -1, -1), (2, 0, -1)}, lane2=1),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
        part('Üst Mandal', 'FA6088', 0, {(2, 1, -1), (3, 1, -1)}),
    ]


def labirent():
    # L54: İç Geçit — Dual Gezgin Taşlar (X+Y) + Top-Right Z-Depth Pin (8 moves, 236 stops, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(3,), open_bot=(0,), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '3D3476', 0, frame, True),
        part('Derinlik Pimi', 'B084FF', 2, {(3, 2, -1), (3, 2, -2)}),
        part('Zümrüt Gezgin', '42DFA8', 0, {(1, 0, -1), (1, 1, -1)}, lane2=1),
        part('Safir Gezgin', '4BC8FF', 0, {(2, -1, -1), (2, 0, -1)}, lane2=1),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
        part('Üst Mandal', 'FA6088', 0, {(2, 1, -1), (3, 1, -1)}),
    ]


def sancak():
    # L55: Seri XI Usta Kilit — Dual Gezgin Taşlar (X+Y) + Dual Z-Depth Pins (9 moves, 402 stops, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(3,), open_bot=(0,), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4),
        (0, -3, -2), (0, -3, -3), (0, -3, -4), (0, -2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '29326A', 0, frame, True),
        part('Üst Pim', 'B084FF', 2, {(3, 2, -1), (3, 2, -2)}),
        part('Alt Pim', 'FA6088', 2, {(0, -2, -1), (0, -2, -2)}),
        part('Zümrüt Gezgin', '42DFA8', 0, {(1, 0, -1), (1, 1, -1)}, lane2=1),
        part('Safir Gezgin', '4BC8FF', 0, {(2, -1, -1), (2, 0, -1)}, lane2=1),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
        part('Üst Mandal', 'FF5D62', 0, {(2, 1, -1), (3, 1, -1)}),
    ]


def arch_frame(open_top=(), open_bot=(), bridge_gaps=(), extra=()):
    f = gezgin_frame(open_top=open_top, open_bot=open_bot)
    # Sculpted 3D front brass arch at y=2..3, z=-2..-3 with carved cutout windows at bridge_gaps!
    f |= {(x, 3, -2) for x in range(-2, 6)}
    f |= {(x, 3, -3) for x in range(-2, 6)}
    f |= {(x, 2, -3) for x in range(-2, 6)}
    f |= {(x, 2, -2) for x in range(-2, 6) if x not in bridge_gaps}
    f |= set(extra)
    return f


def derin():
    # L56: Seri XII Giriş — 3D X+Z Derinlik Gezgini + Front Brass Arch Window (5 moves, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(1, 2, 3), open_bot=(2,), bridge_gaps=(3,),
                       extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2B3B73', 0, frame, True),
        part('Derinlik Gezgini', '42DFA8', 0, {(1, 0, -1), (1, 1, -1), (1, 2, -1)}, lane2=2),
        part('Mavi Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
        part('Turuncu Mandal', 'FF9238', 0, {(2, -1, -1), (3, -1, -1)}),
    ]


def kademe():
    # L57: Kademe — 3D X+Z Derinlik Gezgini + Dual Vertical Pins (6 moves, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(0, 1, 2, 3), open_bot=(2,), bridge_gaps=(3,),
                       extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '353978', 0, frame, True),
        part('Derinlik Gezgini', '42DFA8', 0, {(1, 0, -1), (1, 1, -1), (1, 2, -1)}, lane2=2),
        part('Mavi Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
        part('Turuncu Mandal', 'FF9238', 0, {(1, -1, -1), (2, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(0, -1, -1), (0, 0, -1)}),
    ]


def esik():
    # L58: Eşik — Hybrid 3D X+Z Derinlik Gezgini + 2D X+Y Gezgin Taş (7 moves, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(2, 3), open_bot=(0, 3), bridge_gaps=(3,),
                       extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '244A6E', 0, frame, True),
        part('Derinlik Gezgini', '42DFA8', 0, {(2, 0, -1), (2, 1, -1), (2, 2, -1)}, lane2=2),
        part('Gezgin Taş', '4BC8FF', 0, {(1, 0, -1), (1, 1, -1)}, lane2=1),
        part('Alt Mandal', 'FF9238', 0, {(2, -1, -1), (3, -1, -1)}),
        part('Mor Pim', 'B084FF', 1, {(3, 0, -1), (3, 1, -1)}),
    ]


def dehliz():
    # L59: Dehliz — Dual 3D X+Z Derinlik Gezginleri with Dual Arch Windows (8 moves, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(0, 1, 2, 3), open_bot=(0, 3), bridge_gaps=(0, 3),
                       extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '3E3377', 0, frame, True),
        part('Zümrüt Gezgin', '42DFA8', 0, {(1, 0, -1), (1, 1, -1), (1, 2, -1)}, lane2=2),
        part('Safir Gezgin', '4BC8FF', 0, {(2, 0, -1), (2, 1, -1), (2, 2, -1)}, lane2=2),
        part('Kırmızı Pim', 'FF5D62', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Mor Pim', 'B084FF', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def mihrap():
    # L60: Seri XII Usta Kilit & 60. Bölüm — Z-Depth Pin + X+Y Gezgin Taş + 3D X+Z Arch Gezgini (9 moves, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(0, 2, 3), open_bot=(3,), bridge_gaps=(3,), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (3, -3, -2), (3, -3, -3), (3, -3, -4), (3, -2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '283268', 0, frame, True),
        part('Derinlik Pimi', 'FA6088', 2, {(3, -2, -1), (3, -2, -2)}),
        part('Derinlik Gezgini', '42DFA8', 0, {(2, 0, -1), (2, 1, -1), (2, 2, -1)}, lane2=2),
        part('Gezgin Taş', '4BC8FF', 0, {(1, 0, -1), (1, 1, -1)}, lane2=1),
        part('Alt Mandal', 'FF9238', 0, {(2, -1, -1), (3, -1, -1)}),
        part('Mor Pim', 'B084FF', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(0, -1, -1), (0, 0, -1)}),
    ]


def side_arch_frame(open_top=(), open_bot=(), right_gaps=(2,), extra=()):
    f = gezgin_frame(open_top=open_top, open_bot=open_bot)
    # Sculpted right-side vertical brass arch at x=4..5, z=-2..-3 with carved cutout at right_gaps!
    f |= {(5, y, -2) for y in range(-3, 4)}
    f |= {(5, y, -3) for y in range(-3, 4)}
    f |= {(4, y, -3) for y in range(-3, 4)}
    f |= {(4, y, -2) for y in range(-3, 4) if y not in right_gaps}
    f |= {(4, 1, 0), (4, -1, 0)}
    f |= set(extra)
    return f


def galeri():
    # L61: Seri XIII Giriş — 3D Y+Z Dikey Derinlik Gezgini + Right Vertical Brass Arch (5 moves, 0 dead ends).
    k = pocket_key(4)
    frame = side_arch_frame(open_top=(0, 1, 2, 3, 4), open_bot=(1,), right_gaps=(2,),
                            extra={(-1, 1, -1), (-1, -1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2B4075', 0, frame, True),
        part('Dikey Gezgin', '42DFA8', 1, {(3, -1, -1), (3, 0, -1), (3, 1, -1), (4, 1, -1)}, lane2=2),
        part('Üst Mandal', 'FF9238', 0, {(2, 2, -1), (3, 2, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(1, 0, -1), (1, 1, -1)}),
    ]


def sundurma():
    # L62: Sundurma — Y+Z Vertical-Depth Gezgin + Bottom Latch (6 moves, 0 dead ends).
    k = pocket_key(4)
    frame = side_arch_frame(open_top=(0, 1, 2, 3, 4), open_bot=(1,), right_gaps=(2,),
                            extra={(-1, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '343A78', 0, frame, True),
        part('Dikey Gezgin', '42DFA8', 1, {(3, -1, -1), (3, 0, -1), (3, 1, -1), (4, 1, -1)}, lane2=2),
        part('Üst Mandal', 'FF9238', 0, {(2, 2, -1), (3, 2, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(1, 1, -1), (1, 2, -1)}),
        part('Alt Mandal', 'FA6088', 0, {(1, -1, -1), (2, -1, -1)}),
    ]


def gecit():
    # L63: Geçit — Y+Z Vertical-Depth Gezgin + Pin Return Reversal (7 moves, 0 dead ends).
    k = pocket_key(4)
    frame = side_arch_frame(open_top=(0, 1, 2, 3, 4), open_bot=(1,), right_gaps=(2,),
                            extra={(-1, 1, -1), (-1, -1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '244A6E', 0, frame, True),
        part('Dikey Gezgin', '42DFA8', 1, {(3, -1, -1), (3, 0, -1), (3, 1, -1), (4, 1, -1)}, lane2=2),
        part('Üst Mandal', 'FF9238', 0, {(2, 2, -1), (3, 2, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(1, 1, -1), (1, 2, -1)}),
        part('Alt Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def koridor():
    # L64: Koridor — Y+Z Reversal + Crimson Gate Pin (8 moves, 0 dead ends).
    k = pocket_key(4)
    frame = side_arch_frame(open_top=(0, 1, 2, 3, 4), open_bot=(0, 1), right_gaps=(2,),
                            extra={(-1, 1, -1), (-1, -1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '3F3377', 0, frame, True),
        part('Dikey Gezgin', '42DFA8', 1, {(3, -1, -1), (3, 0, -1), (3, 1, -1), (4, 1, -1)}, lane2=2),
        part('Üst Mandal', 'FF9238', 0, {(2, 2, -1), (3, 2, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(1, 1, -1), (1, 2, -1)}),
        part('Alt Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(0, 0, -1), (0, 1, -1)}),
    ]


def hisar():
    # L65: Seri XIII Usta Kilit — Bottom Z-Depth Pin + Y+Z Vertical-Depth Arch Gezgin + Full Reversal (9 moves, 0 dead ends).
    k = pocket_key(4)
    frame = side_arch_frame(open_top=(1, 2, 3, 4), open_bot=(0, 1), right_gaps=(2,), extra={
        (-1, 1, -1), (-1, -1, -1), (4, -1, -1),
        (0, -3, -2), (0, -3, -3), (0, -3, -4), (0, -2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '283268', 0, frame, True),
        part('Derinlik Pimi', 'B084FF', 2, {(0, -2, -1), (0, -2, -2)}),
        part('Dikey Gezgin', '42DFA8', 1, {(3, -1, -1), (3, 0, -1), (3, 1, -1), (4, 1, -1)}, lane2=2),
        part('Üst Mandal', 'FF9238', 0, {(2, 2, -1), (3, 2, -1)}),
        part('Mavi Pim', '4BC8FF', 1, {(1, 1, -1), (1, 2, -1)}),
        part('Alt Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1)}),
        part('Kırmızı Pim', 'FF5D62', 1, {(0, 0, -1), (0, 1, -1)}),
    ]


def makara():
    # L66: Seri XIV Giriş — Coupled Opposing Counterweights (5 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 3), open_bot=(), extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '234866', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def denge():
    # L67: Denge Taşı — Coupled Counterweights + Center Gate Pin (6 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 2, 3), open_bot=(), extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2B4472', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
        part('Orta Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
    ]


def kefe():
    # L68: Çifte Kefe — Intermediate Balance Stop (7 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 3), open_bot=(), extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '1F4F6B', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Uzun Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1), (2, -1, -1)}),
    ]


def askida():
    # L69: Askıda — Intermediate Balance + Center Gate Pin (8 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 2, 3), open_bot=(), extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2E3B75', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Uzun Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1), (2, -1, -1)}),
        part('Orta Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
    ]


def kantar():
    # L70: Seri XIV Usta Kilit — Ay Kantarı: Counterweights + Z-Depth Pin + Intermediate Balance (9 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 2, 3), open_bot=(), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '233568', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Derinlik Pimi', 'B084FF', 2, {(3, 2, -1), (3, 2, -2)}),
        part('Uzun Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1), (2, -1, -1)}),
        part('Orta Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
    ]


def janus_key(fp=4, rp=4):
    bow = {(x, y, 0) for x in (-5, -4, -3) for y in (-1, 0, 1) if (x, y) != (-4, 0)}
    return bow | {(x, 0, 0) for x in range(-2, max(fp, rp) + 1)} | {(fp, 0, -1), (rp, 0, 1)}


def janus_frame(open_top_f=(), open_bot_f=(), open_top_b=(), open_bot_b=(), bolt_holes=()):
    f = set()
    for z in (-1, 0, 1):
        f |= {(x, y, z) for x in range(-2, 6) for y in (-3, 3)}
        f |= {(5, y, z) for y in range(-2, 3)}
        f |= {(-2, y, z) for y in (-2, -1, 1, 2)}
    for x in range(-1, 5):
        for y in (-2, 2):
            if (x, y) not in bolt_holes:
                f.add((x, y, 0))
    f |= {(x, 2, -1) for x in range(-1, 5) if x not in open_top_f}
    f |= {(x, -2, -1) for x in range(-1, 5) if x not in open_bot_f}
    f |= {(x, 2, 1) for x in range(-1, 5) if x not in open_top_b}
    f |= {(x, -2, 1) for x in range(-1, 5) if x not in open_bot_b}
    for bx, by in bolt_holes:
        wy = 3 if by > 0 else -3
        for sz in (-2, -3, 2, 3):
            f.add((bx, wy, sz))
        f.add((bx, by, -3))
        f.add((bx, by, 3))
    return f


def percin():
    # L71: Seri XV Giriş — İki Yüzlü Mandal Through-Bolt (5 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(4, 4)),
        part('Gövde', '3A2C5E', 0, janus_frame(open_top_f=(-1, 0, 1, 2, 3), open_top_b=(1, 3), bolt_holes=((1, 2),)), True),
        part('Çift Perçin', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Mandal', 'FF9238', 0, {(2, 2, -1), (3, 2, -1)}),
        part('Ön Pim', '42DFA8', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Arka Pim', '4BC8FF', 1, {(3, 0, 1), (3, 1, 1)}),
    ]


def otekiyuz():
    # L72: Öteki Yüz — Push Through-Bolt Forward to Release Rear Face (6 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(4, 4)),
        part('Gövde', '3F2A56', 0, janus_frame(open_top_f=(1, 3), open_bot_f=(1,), open_top_b=(-1, 0, 1, 2, 3), bolt_holes=((1, 2),)), True),
        part('Çift Perçin', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Arka Mandal', 'FF9238', 0, {(2, 2, 1), (3, 2, 1)}),
        part('Arka Pim', '4BC8FF', 1, {(3, 0, 1), (3, 1, 1)}),
        part('Ön Pim', '42DFA8', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Alt Pim', 'B084FF', 1, {(1, -1, -1), (1, 0, -1)}),
    ]


def bogum():
    # L73: Boğum — Both Front and Rear Latches Cross One Central Through-Bolt (7 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(4, 4)),
        part('Gövde', '332C62', 0, janus_frame(open_top_f=(-1, 0, 1, 2, 3), open_top_b=(-1, 0, 1, 2, 3), bolt_holes=((1, 2),)), True),
        part('Çift Perçin', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Mandal', 'FF9238', 0, {(2, 2, -1), (3, 2, -1)}),
        part('Ön Pim', '42DFA8', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Arka Mandal', 'FA6088', 0, {(2, 2, 1), (3, 2, 1)}),
        part('Arka Pim', '4BC8FF', 1, {(3, 0, 1), (3, 1, 1)}),
    ]


def ciftemuhur():
    # L74: Çifte Mühür — Dual-Face Bolt Crossing + Front Lower Gate (8 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(4, 4)),
        part('Gövde', '2E2B66', 0, janus_frame(open_top_f=(-1, 0, 1, 2, 3), open_bot_f=(1,), open_top_b=(-1, 0, 1, 2, 3), bolt_holes=((1, 2),)), True),
        part('Çift Perçin', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Mandal', 'FF9238', 0, {(2, 2, -1), (3, 2, -1)}),
        part('Ön Pim', '42DFA8', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Arka Mandal', 'FA6088', 0, {(2, 2, 1), (3, 2, 1)}),
        part('Arka Pim', '4BC8FF', 1, {(3, 0, 1), (3, 1, 1)}),
        part('Alt Pim', 'B084FF', 1, {(1, -1, -1), (1, 0, -1)}),
    ]


def janus():
    # L75: Seri XV Usta Kilit — Janus Kapısı: Relock Front Face to Escape Rear Face (9 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(2, 4)),
        part('Gövde', '382552', 0, janus_frame(open_top_f=(1,), open_top_b=(1,), bolt_holes=((1, 2),)), True),
        part('Janus Perçini', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Pim', '42DFA8', 1, {(1, -1, -1), (1, 0, -1)}),
        part('Arka Pim', '4BC8FF', 1, {(1, -1, 1), (1, 0, 1)}),
        part('Ön Mandal', 'FF9238', 0, {(1, 1, -1), (2, 1, -1)}),
        part('Arka Mandal', 'B084FF', 0, {(1, 1, 1), (2, 1, 1)}),
    ]


def knot_key():
    bow = {(x, y, 0) for x in (-5, -4, -3) for y in (-1, 0, 1) if (x, y) != (-4, 0)}
    shaft = {(-2, 0, 0), (-1, 0, 0)}
    eye = {(x, y, 0) for x in range(0, 5) for y in (-1, 1)} | {(0, 0, 0), (4, 0, 0)}
    return bow | shaft | eye


def knot_canopy_frame(extra=()):
    f = {(x, y, z) for x in range(0, 7) for y in (-4, 4) for z in range(-4, 5)}
    f |= {(6, y, z) for y in range(-3, 4) for z in range(-4, 5)}
    f |= {(5, y, z) for y in range(-3, 4) for z in (-4, 4)}
    f |= set(extra)
    return f


def double_c_link_xz():
    c = {(x, 0, -2) for x in range(1, 6)} | {(5, 0, z) for z in range(-2, 3)} | {(x, 0, 2) for x in range(1, 6)}
    return c | {(3, 0, 0), (3, 0, 1), (1, 0, -1), (1, 0, 0)}


def yz_stirrup(x, z_gate, gap_y):
    z_rib = z_gate + (1 if z_gate > 0 else -1)
    c = {(x, y, z_rib) for y in range(-2, 3)} | {(x, 2, z_gate), (x, -2, z_gate)}
    for y in (-1, 0, 1):
        if y != gap_y:
            c.add((x, y, z_gate))
    return c


def halka():
    # L76: Seri XVI Giriş — Ay Düğümü: Interwoven Closed Key-Eye + XZ C-Link + YZ Stirrup (5 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '243063', 0, knot_canopy_frame(), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
    ]


def ilmek():
    # L77: İlmek — Key-Eye + XZ Knot + Opposing Back & Front YZ Stirrups (6 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '2A2E6A', 0, knot_canopy_frame(), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Ön İlmek', 'FA6088', 1, yz_stirrup(4, -3, -1)),
    ]


def zincir():
    # L78: Zincir — Key-Eye + XZ Knot + Triple Perpendicular YZ Stirrups (7 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '1F366A', 0, knot_canopy_frame(), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Sağ Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Sol Arka İlmek', 'B084FF', 1, yz_stirrup(2, 3, -1)),
        part('Ön İlmek', 'FA6088', 1, yz_stirrup(4, -3, -1)),
    ]


def kordugum():
    # L79: Kördüğüm — Key-Eye + XZ Knot + Four Opposing YZ Stirrups (8 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '2E2964', 0, knot_canopy_frame(), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Sağ Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Sol Arka İlmek', 'B084FF', 1, yz_stirrup(2, 3, -1)),
        part('Sağ Ön İlmek', 'FA6088', 1, yz_stirrup(4, -3, -1)),
        part('Sol Ön İlmek', 'FF9238', 1, yz_stirrup(2, -3, 1)),
    ]


def sonsuzluk():
    # L80: Seri XVI Usta Kilit & 80. Bölüm — Sonsuzluk: Quad-Stirrup 3D Knot + Front Lock Bar (9 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '20285A', 0, knot_canopy_frame(extra={(0, -3, -3)}), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Sağ Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Sol Arka İlmek', 'B084FF', 1, yz_stirrup(2, 3, -1)),
        part('Sağ Ön İlmek', 'FA6088', 1, yz_stirrup(4, -3, -1)),
        part('Sol Ön İlmek', 'FF9238', 1, yz_stirrup(2, -3, 1)),
        part('Kilit Çubuğu', 'FF5D62', 0, {(2, -3, -3), (3, -3, -3)}),
    ]


def kefekemer():
    # L81: Seri XVII Giriş — Counterweights + Top-Left Z-Depth Pin (6 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 3), open_bot=(), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (0, 3, -2), (0, 3, -3), (0, 3, -4), (0, 2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '244668', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Derinlik Pimi', 'B084FF', 2, {(0, 2, -1), (0, 2, -2)}),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def salkim():
    # L82: Salkım — Counterweights + Dual Z-Depth Pins (7 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 3), open_bot=(), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (0, 3, -2), (0, 3, -3), (0, 3, -4), (0, 2, -4),
        (3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2B3F72', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Sol Pim', 'B084FF', 2, {(0, 2, -1), (0, 2, -2)}),
        part('Sağ Pim', 'FA6088', 2, {(3, 2, -1), (3, 2, -2)}),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def dengekapi():
    # L83: Denge Kapısı — Counterweights + 2-Axis Gezgin Taş (7 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 1, 3), open_bot=(), extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '1E4B68', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Gezgin Taş', '42DFA8', 0, {(2, 0, -1), (2, 1, -1)}, lane2=1),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def salinim():
    # L84: Salınım — Counterweights + Intermediate Balance + Dual Z-Depth Pins (9 moves, 0 dead ends).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 3), open_bot=(), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (0, 3, -2), (0, 3, -3), (0, 3, -4), (0, 2, -4),
        (3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2B3874', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Sol Pim', 'B084FF', 2, {(0, 2, -1), (0, 2, -2)}),
        part('Sağ Pim', 'FA6088', 2, {(3, 2, -1), (3, 2, -2)}),
        part('Uzun Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1), (2, -1, -1)}),
    ]


def terazitac():
    # L85: Seri XVII Usta Kilit — Terazi Tacı: Counterweights + Intermediate Balance + Gezgin Taş + Z-Depth Pin (10 moves).
    k = pocket_key(4)
    frame = gezgin_frame(open_top=(0, 1, 3), open_bot=(), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (3, 3, -2), (3, 3, -3), (3, 3, -4), (3, 2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '223368', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Sağ Pim', 'B084FF', 2, {(3, 2, -1), (3, 2, -2)}),
        part('Gezgin Taş', '42DFA8', 0, {(2, 0, -1), (2, 1, -1)}, lane2=1),
        part('Uzun Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1), (2, -1, -1)}),
    ]


def ikizpercin():
    # L86: Seri XVIII Giriş — Pure Janus Relock (7 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(2, 4)),
        part('Gövde', '3A2B5E', 0, janus_frame(open_top_f=(1,), open_top_b=(1,), bolt_holes=((1, 2),)), True),
        part('Çift Perçin', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Pim', '42DFA8', 1, {(1, 0, -1), (1, 1, -1)}),
        part('Arka Pim', '4BC8FF', 1, {(1, 0, 1), (1, 1, 1)}),
    ]


def tersyuz():
    # L87: Ters Yüz — Janus Relock + Front Latch (8 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(2, 4)),
        part('Gövde', '412958', 0, janus_frame(open_top_f=(1,), open_top_b=(1,), bolt_holes=((1, 2),)), True),
        part('Çift Perçin', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Pim', '42DFA8', 1, {(1, -1, -1), (1, 0, -1)}),
        part('Arka Pim', '4BC8FF', 1, {(1, 0, 1), (1, 1, 1)}),
        part('Ön Mandal', 'FF9238', 0, {(1, 1, -1), (2, 1, -1)}),
    ]


def ayna():
    # L88: Ayna — Janus Relock + Front 2-Axis Gezgin Taş (8 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(2, 4)),
        part('Gövde', '322C64', 0, janus_frame(open_top_f=(1,), open_top_b=(1,), bolt_holes=((1, 2),)), True),
        part('Çift Perçin', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Gezgin', '42DFA8', 0, {(0, 0, -1), (0, 1, -1)}, lane2=1),
        part('Arka Pim', '4BC8FF', 1, {(1, 0, 1), (1, 1, 1)}),
    ]


def kilitliayna():
    # L89: Kilitli Ayna — Janus Relock + Front 2-Axis Gezgin + Rear Latch (9 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(2, 4)),
        part('Gövde', '2D2B66', 0, janus_frame(open_top_f=(1,), open_top_b=(1,), bolt_holes=((1, 2),)), True),
        part('Çift Perçin', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Gezgin', '42DFA8', 0, {(0, 0, -1), (0, 1, -1)}, lane2=1),
        part('Arka Pim', '4BC8FF', 1, {(1, -1, 1), (1, 0, 1)}),
        part('Arka Mandal', 'B084FF', 0, {(1, 1, 1), (2, 1, 1)}),
    ]


def kralkapi():
    # L90: Seri XVIII Usta Kilit — Kral Kapı: Janus Relock + Dual Latches + Rear Gate Pin (10 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(2, 4)),
        part('Gövde', '392452', 0, janus_frame(open_top_f=(1,), open_top_b=(1, 3), bolt_holes=((1, 2),)), True),
        part('Janus Perçini', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Pim', '42DFA8', 1, {(1, -1, -1), (1, 0, -1)}),
        part('Arka Pim', '4BC8FF', 1, {(1, -1, 1), (1, 0, 1)}),
        part('Ön Mandal', 'FF9238', 0, {(1, 1, -1), (2, 1, -1)}),
        part('Arka Mandal', 'B084FF', 0, {(1, 1, 1), (2, 1, 1)}),
        part('Arka Kapı', 'FA6088', 1, {(3, 0, 1), (3, 1, 1)}),
    ]


def dugumyolu():
    # L91: Seri XIX Giriş — 3D Knot + Back YZ Stirrup + Back Lock Bar (6 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '243063', 0, knot_canopy_frame(extra={(0, -3, 3)}), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Arka Kilit', 'FF9238', 0, {(3, -3, 3), (4, -3, 3)}),
    ]


def buka():
    # L92: Büke — 3D Knot + Back & Front Stirrups + Back Lock Bar (7 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '2B2E6A', 0, knot_canopy_frame(extra={(0, -3, 3)}), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Ön İlmek', 'FA6088', 1, yz_stirrup(4, -3, -1)),
        part('Arka Kilit', 'FF9238', 0, {(3, -3, 3), (4, -3, 3)}),
    ]


def cengel():
    # L93: Çengel — 3D Knot + Dual Stirrups + Dual Lock Bars (8 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '1F366A', 0, knot_canopy_frame(extra={(0, -3, 3), (0, 3, -3)}), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Ön İlmek', 'FA6088', 1, yz_stirrup(4, -3, -1)),
        part('Arka Kilit', 'FF9238', 0, {(3, -3, 3), (4, -3, 3)}),
        part('Ön Kilit', 'B084FF', 0, {(3, 3, -3), (4, 3, -3)}),
    ]


def halat():
    # L94: Halat — 3D Knot + Triple YZ Stirrups + Back Lock Bar (8 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '2E2964', 0, knot_canopy_frame(extra={(0, -3, 3)}), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Sağ Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Sol Arka İlmek', 'B084FF', 1, yz_stirrup(2, 3, -1)),
        part('Ön İlmek', 'FA6088', 1, yz_stirrup(4, -3, -1)),
        part('Arka Kilit', 'FF9238', 0, {(3, -3, 3), (4, -3, 3)}),
    ]


def burma():
    # L95: Seri XIX Usta Kilit — Burma: 3D Knot + Triple YZ Stirrups + Dual Lock Bars (9 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, knot_key()),
        part('Gövde', '20285A', 0, knot_canopy_frame(extra={(0, -3, 3), (0, 3, -3)}), True),
        part('Yatay Halka', '42DFA8', 2, double_c_link_xz()),
        part('Sağ Arka İlmek', '4BC8FF', 1, yz_stirrup(4, 3, 1)),
        part('Sol Arka İlmek', 'B084FF', 1, yz_stirrup(2, 3, -1)),
        part('Ön İlmek', 'FA6088', 1, yz_stirrup(4, -3, -1)),
        part('Arka Kilit', 'FF9238', 0, {(3, -3, 3), (4, -3, 3)}),
        part('Ön Kilit', 'FF5D62', 0, {(3, 3, -3), (4, 3, -3)}),
    ]


def rasat():
    # L96: Seri XX Giriş — Counterweights × 3D Front Brass Arch (7 moves, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(0, 1, 2, 3), open_bot=(), bridge_gaps=(2,),
                       extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '263B70', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Derinlik Gezgini', '42DFA8', 0, {(1, 0, -1), (1, 1, -1), (1, 2, -1)}, lane2=2),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def goktasi():
    # L97: Göktaşı — Counterweights × 3D Front Arch × Intermediate Balance (9 moves, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(0, 1, 2, 3), open_bot=(), bridge_gaps=(2,),
                       extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '2F3675', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Derinlik Gezgini', '42DFA8', 0, {(1, 0, -1), (1, 1, -1), (1, 2, -1)}, lane2=2),
        part('Uzun Mandal', 'FA6088', 0, {(0, -1, -1), (1, -1, -1), (2, -1, -1)}),
    ]


def yildiztaci():
    # L98: Yıldız Tacı — Counterweights × 3D Front Arch × Pin Return Reversal (9 moves, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(0, 1, 2, 3), open_bot=(2,), bridge_gaps=(2,),
                       extra={(-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1)})
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '23446D', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Derinlik Gezgini', '42DFA8', 0, {(1, 0, -1), (1, 1, -1), (1, 2, -1)}, lane2=2),
        part('Mavi Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def aytac():
    # L99: Ay Tacı — Janus Through-Bolt × Front Gezgin Taş × Rear Gate Pin (9 moves, 0 dead ends).
    return [
        part('Anahtar', 'FFB329', 0, janus_key(2, 4)),
        part('Gövde', '342862', 0, janus_frame(open_top_f=(1,), open_top_b=(1, 3), bolt_holes=((1, 2),)), True),
        part('Janus Perçini', 'E85D75', 2, {(1, 2, -1), (1, 2, 0), (1, 2, 1)}),
        part('Ön Gezgin', '42DFA8', 0, {(0, 0, -1), (0, 1, -1)}, lane2=1),
        part('Arka Pim', '4BC8FF', 1, {(1, 0, 1), (1, 1, 1)}),
        part('Arka Kapı', 'B084FF', 1, {(3, 0, 1), (3, 1, 1)}),
    ]


def yuzuncuay():
    # L100: 100. BÖLÜM FİNALİ — Yüzüncü Ay: Counterweights × 3D Front Arch × Z-Depth Pin × Pin Return Reversal (10 moves).
    k = pocket_key(4)
    frame = arch_frame(open_top=(0, 1, 2, 3), open_bot=(2,), bridge_gaps=(2,), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (2, -3, -2), (2, -3, -3), (2, -3, -4), (2, -2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '242B64', 0, frame, True),
        part('Sol Ağırlık', '2ED4C6', 1, {(0, 0, -1), (0, 1, -1)}),
        part('Sağ Ağırlık', '2ED4C6', 1, {(3, 0, -1), (3, 1, -1)}),
        part('Derinlik Pimi', 'FA6088', 2, {(2, -2, -1), (2, -2, -2)}),
        part('Derinlik Gezgini', '42DFA8', 0, {(1, 0, -1), (1, 1, -1), (1, 2, -1)}, lane2=2),
        part('Mavi Pim', '4BC8FF', 1, {(2, 0, -1), (2, 1, -1)}),
        part('Alt Mandal', 'FF9238', 0, {(0, -1, -1), (1, -1, -1)}),
    ]


def billur():
    # L101: Seri XXI · Billur Kubbe — 3D Front Brass Arch (X+Z Emerald) × Ruby X+Y Wandering Gem × Sapphire Pin × Amber Latch × Amethyst Z-Depth Pin (8 moves, 1047 states, 0 dead ends).
    k = pocket_key(4)
    frame = arch_frame(open_top=(1, 2, 3), open_bot=(2,), bridge_gaps=(3,), extra={
        (-1, 1, -1), (-1, -1, -1), (4, 1, -1), (4, -1, -1),
        (2, -3, -2), (2, -3, -3), (2, -3, -4), (2, -2, -4),
    })
    return [
        part('Anahtar', 'FFB329', 0, k),
        part('Gövde', '1F2A5A', 0, frame, True),
        part('Zümrüt Kemer', '34E0A8', 0, {(1, 0, -1), (1, 1, -1), (1, 2, -1)}, lane2=2),
        part('Yakut Gezgin', 'F0546E', 0, {(0, 0, -1), (0, 1, -1)}, lane2=1),
        part('Safir Pim', '46C2FF', 1, {(2, 0, -1), (2, 1, -1)}),
        part('Kehribar Mandal', 'FF9A3C', 0, {(1, -1, -1), (2, -1, -1)}),
        part('Ametist Pim', 'B886FF', 2, {(2, -2, -1), (2, -2, -2)}),
    ]


if __name__ == '__main__':
    import sys
    for index, (slug,title,create) in enumerate([
        ('dawn','Ay Kapısı',lambda:lock(False)), ('eclipse','Tutulma',lambda:lock(True)),
        ('shadow','Ayın Arka Yüzü',shadow), ('tide','Gelgit',tide), ('maze','Yıldız Yolu',maze),
        ('lantern','Fener',lantern), ('return','Ters Mandal',return_lock), ('twins','İkizler',twins),
        ('mosaic','Mozaik',mosaic), ('orbit','Yörünge',orbit),
        ('echo','Yankı',echo), ('lift','Asansör',lift), ('cocoon','Koza',cocoon),
        ('auger','Burgu',auger), ('duet','Çifte İz',duet),
        ('kutup','Kutup',kutup), ('kemer','Kemer',kemer), ('sarkac','Sarkaç',sarkac),
        ('pusula','Pusula',pusula), ('kervan','Kervan',kervan),
        ('kiragi','Kırağı',kiragi), ('koz','Köz',koz), ('mercan','Mercan',mercan),
        ('kubbe','Kubbe',kubbe), ('firtina','Fırtına',firtina),
        ('buzul','Buzul',buzul), ('sarnic','Sarnıç',sarnic), ('can','Çan',can),
        ('saat','Güneş Saati',saat), ('safak','İlk Şafak',safak),
        ('usturlab','Usturlab',usturlab), ('mercek','Mercek',mercek), ('muhur','Mühür',muhur),
        ('mahzen','Mahzen',mahzen), ('kopru','Asma Köprü',kopru),
        ('cini','Çini',cini), ('kama','Kama',kama), ('terazi','Terazi',terazi),
        ('kule','Kule',kule), ('dolunay','Dolunay',dolunay),
        ('emanet','Emanet',emanet), ('nobet','Nöbet',nobet), ('iskele','İskele',iskele),
        ('medcezir','Medcezir',medcezir), ('sedef','Son İnci',sedef),
        ('yuva','Yuva',yuva), ('civi','Çivi',civi), ('soket','Soket',soket),
        ('mengene','Mengene',mengene), ('hazne','Büyük Hazne',hazne),
        ('gezgin','Gezgin Taş',gezgin), ('kavsak','Kavşak',kavsak), ('kosegen','Köşegen',kosegen),
        ('labirent','İç Geçit',labirent), ('sancak','Büyük Sancak',sancak),
        ('derin','Derinlik Gezgini',derin), ('kademe','Kademe',kademe), ('esik','Eşik',esik),
        ('dehliz','Dehliz',dehliz), ('mihrap','Büyük Mihrap',mihrap),
        ('galeri','Galeri',galeri), ('sundurma','Sundurma',sundurma), ('gecit','Geçit',gecit),
        ('koridor','Koridor',koridor), ('hisar','Büyük Hisar',hisar),
        ('makara','Makara',makara), ('denge','Denge Taşı',denge), ('kefe','Çifte Kefe',kefe),
        ('askida','Askıda',askida), ('kantar','Ay Kantarı',kantar),
        ('percin','Perçin',percin), ('otekiyuz','Öteki Yüz',otekiyuz), ('bogum','Boğum',bogum),
        ('ciftemuhur','Çifte Mühür',ciftemuhur), ('janus','Janus Kapısı',janus),
        ('halka','Halka',halka), ('ilmek','İlmek',ilmek), ('zincir','Zincir',zincir),
        ('kordugum','Kördüğüm',kordugum), ('sonsuzluk','Sonsuzluk',sonsuzluk),
        ('kefekemer','Kefe Kemeri',kefekemer), ('salkim','Salkım',salkim), ('dengekapi','Denge Kapısı',dengekapi),
        ('salinim','Salınım',salinim), ('terazitac','Terazi Tacı',terazitac),
        ('ikizpercin','İkiz Perçin',ikizpercin), ('tersyuz','Ters Yüz',tersyuz), ('ayna','Ayna',ayna),
        ('kilitliayna','Kilitli Ayna',kilitliayna), ('kralkapi','Kral Kapı',kralkapi),
        ('dugumyolu','Düğüm Yolu',dugumyolu), ('buka','Büke',buka), ('cengel','Çengel',cengel),
        ('halat','Halat',halat), ('burma','Burma',burma),
        ('rasat','Rasat',rasat), ('goktasi','Göktaşı',goktasi), ('yildiztaci','Yıldız Tacı',yildiztaci),
        ('aytac','Ay Tacı',aytac), ('yuzuncuay','Yüzüncü Ay',yuzuncuay),
        ('billur','Billur',billur)]):
        if len(sys.argv)>1 and slug not in sys.argv[1:]:
            continue
        data=dict(id=slug,order=index+1,title=title,pieces=create())
        path=ART/slug/'Level.json'
        path.parent.mkdir(parents=True,exist_ok=True)
        path.write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n')
        subprocess.run(['blender','-b','--factory-startup','--python-exit-code','1',
                        '-P',str(ROOT/'tools/make_solids.py'),'--',str(path),str(path.parent)],check=True)
