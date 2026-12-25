import numpy as np,wave,os
S=44100;rg=np.random.default_rng(3);A='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Audio/'
T=lambda d:np.arange(int(S*d))/S
def bp(x,lo,hi):F=np.fft.rfft(x);f=np.fft.rfftfreq(len(x),1/S);F*=1/(1+(f/hi)**6)*(1-1/(1+(f/max(lo,1))**6));return np.fft.irfft(F,len(x))
nz=lambda d,lo=20,hi=18000:bp(rg.standard_normal(int(S*d)),lo,hi)
ph=lambda f:2*np.pi*np.cumsum(f)/S
def rev(x,d=1.2,mix=.3):
  n=int(S*d);ir=rg.standard_normal(n)*np.exp(-np.arange(n)/S/(d/5));ir/=np.sqrt((ir**2).sum());L=len(x)+n;y=np.fft.irfft(np.fft.rfft(x,L)*np.fft.rfft(ir,L),L);y[:len(x)]+=0;o=y*mix;o[:len(x)]+=x;return o
def bell(f,d,a=1,k=(1,2.76,5.4,8.9)):t=T(d);return a*sum(np.sin(2*np.pi*f*q*t)*np.exp(-t*(3+2.2*i)/d*1.6)/(1+i*1.3) for i,q in enumerate(k))
def put(buf,x,t,g=1):
  i=int(t*S);e=min(len(buf),i+len(x));buf[i:e]+=x[:e-i]*g
def save(n,x,p=.9):
  x=x/np.abs(x).max()*p;f=int(S*.02);x[-f:]*=np.linspace(1,0,f);w=wave.open(A+n+'.wav','wb');w.setparams((1,2,S,0,'NONE',''));w.writeframes((x*32767).astype('<i2').tobytes());w.close();print(n,round(len(x)/S,2))
def boom(d=2.2,f0=120,f1=30):t=T(d);return np.tanh(2.4*np.sin(ph(f1+(f0-f1)*np.exp(-t*9)))*np.exp(-t*2.2))+nz(d,30,900)*np.exp(-t*5)*.7+nz(d,1500,9000)*np.exp(-t*11)*.35
# ハンドルを回す
b=np.zeros(int(S*1.0))
for i in range(9):put(b,nz(.05,700,5000)*np.exp(-T(.05)*90)+np.sin(2*np.pi*(310+i*22)*T(.05))*np.exp(-T(.05)*70)*.6,.03+i*.1,.8+.05*i)
save('g_crank',b)
b=np.zeros(int(S*1.0))
for t,g in((0,1),(.26,.55),(.43,.3),(.54,.16)):put(b,(np.sin(ph(520*np.exp(-T(.16)*6)+170))*np.exp(-T(.16)*26)+nz(.16,900,6000)*np.exp(-T(.16)*80)*.5),t,g)
save('g_drop',b)
b=np.zeros(int(S*.8));put(b,nz(.09,1200,9000)*np.exp(-T(.09)*50),0);put(b,np.sin(ph(np.linspace(380,1300,int(S*.13))))*np.exp(-T(.13)*14),.01,.8);put(b,bell(1568,.6),.09,.4);put(b,bell(2093,.6),.15,.35);save('g_open',b,.8)
def arp(ns,st,d,g=1,pad=0):
  L=int(S*(st*len(ns)+d+.2));b=np.zeros(L)
  for i,n in enumerate(ns):
    f=440*2**((n-69)/12);t=T(d);x=bell(f,d,.7)+(np.sin(2*np.pi*f*t)+.4*np.sin(4*np.pi*f*t)+.25*np.sin(6*np.pi*f*t))*np.exp(-t*3/d)*.5;put(b,x,i*st,g)
  return b
save('g_r',rev(arp([72,76,79,84],.07,.7),.9,.25),.8)
b=np.zeros(int(S*3.2));put(b,boom(1.6),0,.8);put(b,arp([67,72,76,79,84,88],.075,1.3),.1,.5)
for q in(60,64,67,72):t=T(2.2);f=440*2**((q-69)/12);put(b,sum(np.sin(2*np.pi*f*k*t+k)/k for k in range(1,9))*np.minimum(1,t/.02)*np.exp(-t*1.7),.55,.17)
save('g_sr',rev(b,1.5,.3))
# ノイズまみれの「バグ音」
b=np.zeros(int(S*1.5));t0=0
while t0<1.35:
  d=rg.uniform(.02,.11);t=T(d);f=rg.choice([90,140,220,880,1760,3000]);x=np.sign(np.sin(2*np.pi*f*t))*.5 if rg.random()<.6 else rg.standard_normal(len(t))*.4
  h=int(rg.integers(4,40));x=np.repeat(x[::h],h)[:len(t)];put(b,x,t0,rg.uniform(.4,1));t0+=d*rg.uniform(.9,1.6)
save('g_glitch',b,.55)
b=np.zeros(int(S*.7));put(b,nz(.35,2500,14000)*np.exp(-T(.35)*22),0);[put(b,bell(rg.uniform(2500,6500),.2,.4),rg.uniform(0,.22)) for _ in range(9)];save('g_crack',b,.75)
b=np.zeros(int(S*3.0));put(b,boom(2.4,160,28),0,1);put(b,nz(1.6,2200,15000)*np.exp(-T(1.6)*3.4),.0,.9);[put(b,bell(rg.uniform(1800,7500),.5,.5),rg.uniform(.02,1.9)**1.0,rg.uniform(.15,.6)) for _ in range(70)];save('g_shatter',rev(b,1.2,.2))
b=np.zeros(int(S*.8));[put(b,np.sin(ph(38+50*np.exp(-T(.3)*20)))*np.exp(-T(.3)*11),t,g) for t,g in((0,1),(.24,.7))];save('g_heart',b)
t=T(2.4);u=t/2.4;x=nz(2.4,200,9000)*u**3*.6+sum(np.sin(ph(f*2**(u*u*3)))*u**1.5 for f in(110,138.6,164.8))*.35;x*=np.where(t>2.34,np.linspace(1,0,len(t))*0+np.maximum(0,(2.4-t)/.06),1);save('g_rise',x,.8)
def fan(d,ch,tm,bo):
  b=np.zeros(int(S*d));put(b,boom(3,190,26),0,1.1)
  for c,at in zip(ch,tm):
    for q in c:
      L=d-at-.05 if at==tm[-1] else .42;t=T(L);f=440*2**((q-69)/12)*(1+.004*np.sin(2*np.pi*5.5*t)*np.minimum(1,t));x=sum(np.sin(ph(f*(1+z))*k)/k**1.1 for k in range(1,10) for z in(-.0025,.003))*np.minimum(1,t/.015)*np.exp(-t*(1.0 if at==tm[-1] else 2));put(b,x,at,.05)
  put(b,arp([72,76,79,84,88,91,96,100,103],.06,1.6),tm[-1]+.05,.22);put(b,boom(2.4,150,30),tm[-1],bo);put(b,nz(2.6,4000,16000)*np.exp(-T(2.6)*1.6),tm[-1],.35);return rev(b,2.2,.3)
save('g_ur',fan(6,[(60,64,67,72),(60,64,67,72),(60,65,69,72),(62,67,71,74),(48,60,64,67,72,76,79,84)],[0,.3,.45,.75,1.1],.9))
save('g_sec',fan(7.5,[(57,60,64,69),(57,60,64,69),(53,57,60,65),(55,59,62,67),(56,59,64,68),(45,57,61,64,69,73,76,81)],[0,.32,.5,.95,1.4,1.95],1.2))
save('g_stamp',boom(.9,210,45)*1.0,.95)
b=np.zeros(int(S*.6));put(b,bell(1318,.4),0,.6);put(b,bell(1760,.5),.08,.7);save('coin',b,.6)
# ---- 流れ星のガチャ
t=T(1.0);u=t/1.0;x=nz(1.0,900,11000)*np.sin(np.pi*u)**2*(1-u*.4)*.6+np.sin(ph(3200*np.exp(-u*1.7)+300))*np.sin(np.pi*u)**2*.25;save('g_fall',rev(x,.8,.3),.7)
b=np.zeros(int(S*1.1));put(b,boom(.5,160,60),0,.5);[put(b,bell(f,.8),i*.035,.5) for i,f in enumerate((1568,2093,3136))];save('g_land',rev(b,.9,.3),.7)
b=np.zeros(int(S*1.3));put(b,nz(.5,2400,15000)*np.exp(-T(.5)*13),0,1);put(b,boom(.4,240,70),0,.45);[put(b,bell(rg.uniform(2200,7800),.45,.5),rg.uniform(0,.5),rg.uniform(.2,.7)) for _ in range(26)];save('g_break',rev(b,.9,.25),.8)
