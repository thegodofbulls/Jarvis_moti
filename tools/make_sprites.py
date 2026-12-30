import sys
from PIL import Image, ImageDraw
W=32
OUT=(27,48,44,255)
PAL={ # body, shade, light
 'happy':((255,214,64),(224,168,32),(255,242,170)),
 'focused':((244,186,44),(204,142,20),(255,226,140)),
 'sleepy':((232,212,136),(192,170,98),(250,240,196)),
 'sad':((200,178,92),(160,140,66),(228,214,150)),
 'excited':((255,220,60),(228,170,28),(255,246,184)),
 'bored':((222,200,120),(182,160,88),(244,232,184)),
}
def c(t): return t+(255,)
def frame(mood,col,held=False):
    body,shade,light=map(c,PAL[mood])
    blink=col==3
    bob=1 if col in (1,2) else 0
    droop=mood in('sad','sleepy')
    m=Image.new('L',(W,W),0); d=ImageDraw.Draw(m)
    top=9+bob
    if held: d.ellipse((8,8,23,27),fill=255)
    else: d.ellipse((6,top,25,28),fill=255)
    # ears
    ey=top+(3 if droop else 0)
    if not held:
        d.polygon([(7,ey+6),(6,ey-1),(12,ey+2)],fill=255)
        d.polygon([(24,ey+6),(25,ey-1),(19,ey+2)],fill=255)
    else:
        d.polygon([(9,13),(7,6),(14,9)],fill=255); d.polygon([(22,13),(24,6),(17,9)],fill=255)
    # feet
    if held: d.rectangle((11,27,13,29),fill=255); d.rectangle((18,27,20,29),fill=255)
    else: d.rectangle((9,27,13,29),fill=255); d.rectangle((18,27,22,29),fill=255)
    img=Image.new('RGBA',(W,W),(0,0,0,0)); p=img.load(); mp=m.load()
    for y in range(W):
        for x in range(W):
            if mp[x,y]:
                edge=any(not(0<=x+a<W and 0<=y+b<W) or not mp[x+a,y+b] for a,b in((1,0),(-1,0),(0,1),(0,-1)))
                p[x,y]=OUT if edge else (shade if (y>=25 or x>=22) else body)
    d=ImageDraw.Draw(img)
    def px(x,y,col_): img.putpixel((x,y),col_)
    T=8 if held else top
    # belly and shine
    d.ellipse((12,21,19,26),fill=light)
    px(10,T+3,light); px(11,T+3,light); px(9,T+4,light)
    # sprout: the part that will grow as Moti evolves
    leaf=(120,200,90,255)
    if droop and not held:
        d.line((15,T,15,T-2),fill=OUT); d.line((16,T-3,18,T-3),fill=OUT)
        d.rectangle((19,T-3,20,T-1),fill=leaf)
    else:
        d.line((15,T,15,T-3),fill=OUT)
        d.rectangle((16,T-5,18,T-4),fill=leaf); px(19,T-5,leaf)
        d.rectangle((12,T-4,14,T-3),fill=leaf)
    ye=T+7
    WH=(255,255,255,255)
    def eye(x):
        if blink or mood=='sleepy': d.line((x,ye+2,x+2,ye+2),fill=OUT)
        elif mood=='bored':
            d.line((x,ye+1,x+2,ye+1),fill=OUT); d.rectangle((x,ye+2,x+2,ye+3),fill=OUT)
        else:
            d.rectangle((x,ye,x+2,ye+3),fill=OUT); px(x,ye,WH)
    eye(10); eye(19)
    if held:
        d.rectangle((15,ye+5,16,ye+6),fill=OUT)
    elif mood=='happy':
        px(13,ye+4,OUT); px(18,ye+4,OUT); d.line((14,ye+5,17,ye+5),fill=OUT)
        pink=(255,150,160,255)
        d.line((8,ye+4,9,ye+4),fill=pink); d.line((22,ye+4,23,ye+4),fill=pink)
    elif mood=='focused':
        px(14,ye+4,OUT); px(17,ye+4,OUT); d.line((15,ye+5,16,ye+5),fill=OUT)
    elif mood=='excited':
        d.rectangle((13,ye+4,18,ye+5),fill=OUT); d.rectangle((15,ye+6,16,ye+6),fill=OUT); d.line((15,ye+5,16,ye+5),fill=(255,130,140,255))
        pink=(255,140,150,255)
        d.line((8,ye+4,9,ye+4),fill=pink); d.line((22,ye+4,23,ye+4),fill=pink)
        sx,sy=(3,6) if col!=2 else (27,5)
        d.line((sx,sy-2,sx,sy+2),fill=WH); d.line((sx-2,sy,sx+2,sy),fill=WH)
    elif mood=='bored':
        d.line((14,ye+5,17,ye+5),fill=OUT)
    elif mood=='sleepy':
        d.rectangle((15,ye+4,16,ye+5),fill=OUT)
        z=(235,240,255,255); zx,zy=(24,6) if col!=2 else (25,4)
        for a,b in((0,0),(1,0),(2,0),(3,0),(2,1),(1,2),(0,3),(1,3),(2,3),(3,3)): px(zx+a,zy+b,z)
    else:
        d.line((14,ye+4,17,ye+4),fill=OUT); px(13,ye+5,OUT); px(18,ye+5,OUT)
        d.line((10,ye-1,12,ye-2),fill=OUT); d.line((19,ye-2,21,ye-1),fill=OUT)
        if col==2: px(9,ye+4,(120,190,255,255)); px(9,ye+5,(120,190,255,255))
    return img
moods=['happy','focused','sleepy','sad','excited','bored']
sheet=Image.new('RGBA',(W*4,W*12),(0,0,0,0))
for r,mo in enumerate(moods):
    for k in range(4):
        sheet.paste(frame(mo,k),(k*W,r*W))
        sheet.paste(frame(mo,k,True),(k*W,(r+6)*W))
sheet.save(sys.argv[1])
if len(sys.argv)>2:
    bg=Image.new('RGBA',sheet.size,(60,70,95,255)); bg.alpha_composite(sheet)
    bg.resize((W*4*6,W*12*6),Image.NEAREST).save(sys.argv[2])
