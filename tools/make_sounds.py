# Original chiptune cues, synthesised from scratch.
import wave, struct, math, sys
R=22050
def tone(f0,f1,ms,vol=.22,shape='square'):
    n=int(R*ms/1000); out=[]; ph=0
    for i in range(n):
        f=f0+(f1-f0)*i/n; ph=(ph+f/R)%1
        v=(1 if ph<.5 else -1) if shape=='square' else 4*abs(ph-.5)-1
        env=min(1,i/(R*.008),(n-i)/(R*.03))
        out.append(v*vol*env)
    return out
def gap(ms): return [0]*int(R*ms/1000)
S={
 'happy':tone(660,660,80)+tone(880,880,130),
 'excited':tone(523,523,70)+tone(659,659,70)+tone(784,784,70)+tone(1047,1047,190),
 'bored':tone(330,330,140,.5,'tri')+gap(60)+tone(330,247,240,.5,'tri'),
 'sad':tone(392,370,220,.45,'tri')+tone(311,233,380,.45,'tri'),
 'sleepy':tone(440,196,650,.3,'tri'),
 'click':tone(900,1300,60,.15),
}
for name,s in S.items():
    with wave.open(f'{sys.argv[1]}/{name}.wav','wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(R)
        w.writeframes(b''.join(struct.pack('<h',int(x*32767)) for x in s))
