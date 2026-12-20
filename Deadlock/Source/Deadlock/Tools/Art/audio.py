"""Generate Deadlock's original mono sound bank. Requires numpy."""
from pathlib import Path
import numpy as np
import wave
root=Path(__file__).resolve().parents[2]/'Assets/_Game/Resources/Sound'
root.mkdir(parents=True,exist_ok=True)
rate=24000
rng=np.random.default_rng(706)
def render(name,dur,fn):
    t=np.arange(int(rate*dur))/rate
    x=fn(t)
    x=x*np.clip(t*650,0,1)*np.clip((dur-t)*160,0,1)
    x=(x/np.max(abs(x))*24500).astype('<i2')
    assert np.max(abs(x))<=24501 and np.std(x)>400
    with wave.open(str(root/(name+'.wav')),'wb') as f:
        f.setparams((1,2,rate,len(x),'NONE',''))
        f.writeframes(x.tobytes())
def sine(freq,t):return np.sin(2*np.pi*freq*t)
def noise(t,w=1):return np.convolve(rng.normal(size=t.size),np.ones(w)/np.sqrt(w),'same')
def hit(t):return sine(48+130*np.exp(-t*24),t)*np.exp(-t*9)
render('Motor',2,lambda t:np.tanh(1.6*sine(48,t)+.6*sine(96,t)+.3*sine(147,t)+.18*noise(t,60)))
render('Shot',.18,lambda t:(noise(t,4)+hit(t))*np.exp(-t*38))
render('Launch',.54,lambda t:(sine(380-340*t,t)+noise(t,7))*np.exp(-t*5))
render('Blast',1.12,lambda t:(noise(t,94)+.28*noise(t,5)+hit(t))*np.exp(-t*3.5))
render('Crash',.47,lambda t:(noise(t,20)+.6*sine(260,t)+noise(t,4))*np.exp(-t*10))
render('Slide',.36,lambda t:noise(t,6)+.7*sine(820+16*sine(6,t),t))
for name,notes in [('Tick',[430]),('Start',[480,770]),('Win',[220,330,440,550,660,880]),('Lose',[260,220,164,110,82]),('Pickup',[730,1095]),('Upgrade',[330,495,660]),('Danger',[164,155,164])]:
    def tune(t):
        u=t%.142
        return sine(np.array(notes)[np.minimum((t/.142).astype(int),len(notes)-1)],u)*np.exp(-10*u)*np.minimum(u*500,1)
    render(name,.142*len(notes),tune)
def track(t):
    n=(t*8).astype(int)
    sub=t%.125
    f=np.array([55,55,65.406,49,55,73.416,65.406,49])[(n//16)%8]
    bass=np.tanh(2*sine(f,sub)+.7*sine(2*f,sub))*np.exp(-sub*10)*(n%8!=3)
    lead=sine(f*np.array([4,6,4,8,6,4,3,4])[(n//2)%8],t%.25)*np.exp(-9*(t%.25))
    return .6*bass+hit(t%.5)+.22*noise(t,6)*np.exp(-16*(t%.5))*((n//4)%2)+.11*noise(t)*np.exp(-48*sub)+.34*lead
render('Pulse',16,track)
print('Checked',len(list(root.glob('*.wav'))),'WAV files')
