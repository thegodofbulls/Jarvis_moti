import sys
from PIL import Image, ImageDraw
O=(58,34,20,255); G=(250,162,36,255); D=(206,120,20,255); C=(255,246,214,255); P=(255,140,140,255); W=(255,255,255,255)
def outline(im):
    a=im.getchannel('A').load(); out=im.copy()
    for y in range(32):
        for x in range(32):
            if a[x,y] and any(not(0<=x+i<32 and 0<=y+j<32) or not a[x+i,y+j] for i,j in((1,0),(-1,0),(0,1),(0,-1))): out.putpixel((x,y),O)
    return out
def fox(mood,stage=2,col=0,held=False,zzz=True):
    im=Image.new('RGBA',(32,32)); low=mood in('sad','sleepy','bored')
    def part(f):
        nonlocal im
        l=Image.new('RGBA',(32,32)); f(ImageDraw.Draw(l)); im.alpha_composite(outline(l))
    def tail(pts,tip):
        sway={1:1,2:-1}.get(col,0)*(2 if mood=='excited' else 1)
        move=lambda p:[(x+sway if y<27 else x,y) for x,y in p] if mood not in('bored','sad','sleepy') else [(x,y-(col==2 and x>26)) for x,y in p]
        pts,tip=move(pts),move(tip)
        def f(d): d.polygon(pts,fill=D); d.polygon(tip,fill=C)
        part(f)
    def T(base,side=1):
        # side -1 mirrors the tail to the left
        m=lambda p:[(x if side==1 else 31-x,y) for x,y in p]
        tail(m(base[0]),m(base[1]))
    UP=([(19,27),(24,23),(24,15),(27,10),(31,14),(31,24),(27,29),(20,30)],[(25,14),(27,10),(31,14),(31,17),(28,16)])
    MID=([(19,27),(25,25),(27,19),(31,21),(30,27),(25,30),(20,30)],[(26,22),(27,19),(31,21),(30,25)])
    FLAT=([(19,26),(26,26),(31,28),(27,31),(19,30)],[(27,26),(31,28),(27,31)])
    DROOP=([(19,27),(25,27),(28,31),(23,31),(19,30)],[(25,29),(28,31),(23,31)])
    shape={'excited':UP,'happy':MID,'bored':FLAT,'sad':DROOP,'sleepy':FLAT,'focused':MID}[mood]
    if stage==3:
        T(UP,1); T(UP,-1); T(MID,1); T(MID,-1)
    elif mood!='sleepy': T(shape)
    small=stage==1
    part(lambda d:(d.ellipse((10 if small else 9,19,21 if small else 22,30),fill=G)))
    def head(d):
        if low: d.polygon([(7,13),(2,7),(12,9)],fill=G); d.polygon([(24,13),(29,7),(19,9)],fill=G)
        else:
            t=6 if small else 2
            d.polygon([(6,13),(7,t),(13,9)],fill=G); d.polygon([(25,13),(24,t),(18,9)],fill=G)
        d.ellipse((6,8,25,22),fill=G); d.polygon([(6,15),(3,19),(9,20)],fill=G); d.polygon([(25,15),(28,19),(22,20)],fill=G)
    part(head)
    d=ImageDraw.Draw(im)
    if not low and not small: d.line((8,5,9,8),fill=O); d.line((23,5,22,8),fill=O)
    d.polygon([(6,18),(11,17),(15,19),(16,19),(20,17),(25,18),(20,21),(11,21)],fill=C); d.ellipse((13,23,18,29),fill=C)
    for x in(10,19):
        if mood=='sleepy' or col==3: d.line((x,15,x+2,15),fill=O)
        elif mood=='bored': d.line((x,14,x+2,14),fill=O); d.rectangle((x,15,x+2,16),fill=O)
        else:
            look={1:1,2:-1}.get(col,0) if mood in('happy','excited') else 0
            d.rectangle((x+look,13,x+2+look,16),fill=O); d.point((x+look,13),fill=W)
    d.line((15,18,16,18),fill=O)
    if held: d.rectangle((15,20,16,21),fill=O)
    elif mood=='focused': d.point([(14,20),(17,20)],fill=O); d.line((15,21,16,21),fill=O)
    elif mood=='happy': d.point([(14,20),(17,20)],fill=O); d.line((15,21,16,21),fill=O)
    elif mood=='excited':
        d.rectangle((14,20,17,21),fill=O); d.line((15,21,16,21),fill=P); d.line((8,18,9,18),fill=P); d.line((22,18,23,18),fill=P)
        d.line((3,2,3,6),fill=W); d.line((1,4,5,4),fill=W)
    elif mood=='sad': d.line((14,21,17,21),fill=O); d.point([(13,22),(18,22)],fill=O); d.line((9,17,9,18),fill=(110,180,255,255))
    else: d.line((14,20,17,20),fill=O)
    if mood=='sleepy' and zzz: d.line((26,2,29,2),fill=W); d.line((29,2,26,5),fill=W); d.line((26,5,29,5),fill=W)
    for x in(11,18): d.rectangle((x,29,x+2,30),fill=O)
    if mood=='sleepy' and stage!=3:
        part(lambda d:d.polygon([(23,23),(27,27),(24,31),(10,31),(7,28),(12,26),(21,27)],fill=D))
        part(lambda d:d.polygon([(7,28),(12,26),(12,31),(10,31)],fill=C))
    return im
MOODS=['happy','focused','sleepy','sad','excited','bored']  # same order as the Mood enum
sheet=Image.new('RGBA',(32*4,32*36))
for stage in range(3):
    for h in range(2):
        for m,mood in enumerate(MOODS):
            for col in range(4):
                im=fox(mood,stage+1,col,bool(h))
                dy=-1 if h else (1 if col in(1,2) else 0)
                cell=Image.new('RGBA',(32,32))
                # breathing moves the head and body, the feet stay put
                cell.paste(im.crop((0,0,32,29)),(0,dy)); cell.alpha_composite(im.crop((0,28,32,32)),(0,28+(dy if h else 0)))
                sheet.paste(cell,(col*32,(stage*12+h*6+m)*32))
sheet.save(sys.argv[1])

def curl(stage,k):
    # Leaving: 0 tail wrapped in front, 1 tail up over the face, 2 curled into a ball.
    sit=fox('sleepy',stage,zzz=False)
    if k==0: return sit
    im=Image.new('RGBA',(32,32))
    def part(f):
        l=Image.new('RGBA',(32,32)); f(ImageDraw.Draw(l)); im.alpha_composite(outline(l))
    extra=[(5,17),(26,17),(15,12)] if stage==3 else []
    if k==1:
        im.alpha_composite(sit.crop((0,0,32,28)),(0,3))
        for x,y in extra[:2]: part(lambda d:d.ellipse((x-3,y,x+3,y+12),fill=D))
        part(lambda d:d.polygon([(27,30),(29,22),(24,18),(16,20),(9,19),(5,23),(6,29),(12,31),(22,31)],fill=D))
        part(lambda d:d.polygon([(9,19),(5,23),(6,28),(11,25),(12,20)],fill=C))
    else:
        for x,y in extra: part(lambda d:d.ellipse((x-3,y+4,x+3,y+13),fill=D))
        part(lambda d:(d.polygon([(8,23),(7,16),(14,21)],fill=G),d.polygon([(23,23),(25,16),(18,21)],fill=G)))
        part(lambda d:d.ellipse((5,19,27,31),fill=D))
        part(lambda d:d.polygon([(5,25),(9,21),(17,25),(13,29),(7,29)],fill=C))
    return im
out=Image.new('RGBA',(96,96))
for stage in range(3):
    for k in range(3): out.paste(curl(stage+1,k),(k*32,stage*32))
out.save(sys.argv[1].replace('moti-sprites','moti-curl'))
