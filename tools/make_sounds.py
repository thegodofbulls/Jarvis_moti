# Original synthesised fox-style calls (no recordings used).
import wave, struct, math, random, sys
R=22050; random.seed(3)
def call(pts,ms,vol=.5,rough=0.0,vib=0.0):
    n=int(R*ms/1000); ph=0; out=[]
    for i in range(n):
        t=i/n; k=t*(len(pts)-1); j=min(int(k),len(pts)-2); f=pts[j]+(pts[j+1]-pts[j])*(k-j)
        f*=1+vib*math.sin(2*math.pi*11*i/R); ph+=f/R
        v=(math.sin(2*math.pi*ph)+.45*math.sin(4*math.pi*ph)+.25*math.sin(6*math.pi*ph))/1.7
        v=v*(1-rough)+random.uniform(-1,1)*rough
        out.append(v*vol*min(1,t*14,(1-t)*5))
    return out
gap=lambda ms:[0]*int(R*ms/1000)
yip=lambda v=.5:call([600,1250,850],110,v,.06)
S={
 'happy':yip()+gap(60)+yip(),                      # signature "yip-yip"
 'excited':yip()+gap(40)+yip()+gap(40)+call([700,1500,1350,900],280,.55,.05,.05),
 'bored':call([520,600,380],420,.35,.03)+gap(80)+call([380,330],180,.25,.03),
 'sad':call([850,900,520],600,.3,0,.04)+gap(120)+call([700,420],500,.25,0,.04),
 'sleepy':call([420,700,300],800,.25,.12)+gap(150)+call([260,220],300,.15,.2),
 'click':call([800,1100],70,.3,.04),
}
for k,s in S.items():
    with wave.open(f'{sys.argv[1]}/{k}.wav','wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes(b''.join(struct.pack('<h',int(x*32000)) for x in s))
