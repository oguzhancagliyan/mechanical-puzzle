"""Build the two captive key locks from integer solids, then bevel in Blender."""
import json
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Game/Assets/MoonKey/Art'


def part(name, color, lane, cells, fixed=False):
    axis = [0, 0, 0]
    axis[lane] = 1
    return dict(name=name, color=color, anchor=fixed, axis=dict(zip('xyz',axis)),
                cells=[dict(zip('xyz', point)) for point in sorted(cells)])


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


if __name__ == '__main__':
    import sys
    for index, (slug,title,create) in enumerate([
        ('dawn','Ay Kapısı',lambda:lock(False)), ('eclipse','Tutulma',lambda:lock(True)),
        ('shadow','Ayın Arka Yüzü',shadow), ('tide','Gelgit',tide), ('maze','Yıldız Yolu',maze),
        ('lantern','Fener',lantern), ('return','Ters Mandal',return_lock), ('twins','İkizler',twins),
        ('mosaic','Mozaik',mosaic), ('orbit','Yörünge',orbit),
        ('echo','Yankı',echo), ('lift','Asansör',lift), ('cocoon','Koza',cocoon),
        ('auger','Burgu',auger), ('duet','Çifte İz',duet)]):
        if len(sys.argv)>1 and slug not in sys.argv[1:]:
            continue
        data=dict(id=slug,order=index+1,title=title,pieces=create())
        path=ART/slug/'Level.json'
        path.parent.mkdir(parents=True,exist_ok=True)
        path.write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n')
        subprocess.run(['blender','-b','--factory-startup','--python-exit-code','1',
                        '-P',str(ROOT/'tools/make_solids.py'),'--',str(path),str(path.parent)],check=True)
