# ポーズと動き。向きは Unity と同じ（x右 y上 z前、キャラは +z を向く。キャラの左手は -x）
import numpy as np
def Q(ax,deg):a=np.radians(deg)/2;ax=np.array(ax,float);ax/=np.linalg.norm(ax);return np.array([*(ax*np.sin(a)),np.cos(a)])
def mul(a,b):
  x,y,z,w=a;X,Y,Z,W=b;return np.array([w*X+x*W+y*Z-z*Y,w*Y-x*Z+y*W+z*X,w*Z+x*Y-y*X+z*W,w*W-x*X-y*Y-z*Z])
inv=lambda q:np.array([-q[0],-q[1],-q[2],q[3]])
def rot(q,v):u=np.array(q[:3]);v=np.array(v,float);return v+2*np.cross(u,np.cross(u,v)+q[3]*v)
def arc(a,b):
  a=np.array(a,float)/np.linalg.norm(a);b=np.array(b,float)/np.linalg.norm(b);c=np.cross(a,b);w=1+a@b
  if w<1e-4:c=np.cross(a,[0,1,0] if abs(a[1])<.9 else [1,0,0]);w=0
  q=np.array([*c,w]);return q/np.linalg.norm(q)
def slerp(a,b,t):
  d=a@b
  if d<0:b=-b;d=-d
  if d>.9995:q=a+(b-a)*t;return q/np.linalg.norm(q)
  o=np.arccos(d);return (np.sin((1-t)*o)*a+np.sin(t*o)*b)/np.sin(o)
def eul(p=0,y=0,r=0):return mul(mul(Q([0,1,0],y),Q([1,0,0],p)),Q([0,0,1],r))# p+：前かがみ y+：左足前へひねる向き(右を向く) r+：左へかたむく
ID=np.array([0,0,0,1.]);FI=['Index','Middle','Ring','Little']
BN=['Hips','Spine','Chest','UpperChest','Neck','Head']
def pose(hip=(0,0,0),hr=(0,0,0),sp=(0,0,0),ch=(0,0,0),nk=(0,0,0),hd=(0,0,0),L=((-.35,-1,.1),(-.1,-1,.35)),R=((.35,-1,.1),(.1,-1,.35)),HL=None,HR=None,cl=.25,cr=.25,lL=(0,0,0),kL=0,fL=0,lR=(0,0,0),kR=0,fR=0,face={},sL=0,sR=0,tw=(0,0)):
  '''腕は胸から見た向き（上腕, 前腕）。lL/lR=ももの(前へ上げる, 外へ, ひねり)、k=ひざ、f=足首、c=にぎり具合'''
  b={}
  b['J_Bip_C_Hips']=eul(*hr);b['J_Bip_C_Spine']=eul(*sp);b['J_Bip_C_Chest']=eul(*(np.array(ch)*.5));b['J_Bip_C_UpperChest']=eul(*(np.array(ch)*.5));b['J_Bip_C_Neck']=eul(*nk);b['J_Bip_C_Head']=eul(*hd)
  for s,sg,A,H,c,l,k,f,sh,t in(('L',-1,L,HL,cl,lL,kL,fL,sL,tw[0]),('R',1,R,HR,cr,lR,kR,fR,sR,tw[1])):
    S=Q([0,0,1],sg*sh);b[f'J_Bip_{s}_Shoulder']=S;rest=np.array([sg,0,0.]);G=arc(rest,A[0]);G=mul(G,Q(rest,t));b[f'J_Bip_{s}_UpperArm']=mul(inv(S),G)
    d=rot(inv(G),A[1]);E=arc(rest,d);b[f'J_Bip_{s}_LowerArm']=E;GE=mul(G,E)
    if H is None:h=ID
    else:# H=(手の向き, 手のひらの向き)
      hdir,pal=np.array(H[0],float),np.array(H[1],float);hdir/=np.linalg.norm(hdir);g=arc(rest,hdir);p0=rot(g,[0,-1,0]);pal=pal-hdir*(pal@hdir);pal/=np.linalg.norm(pal);an=np.degrees(np.arctan2(np.cross(p0,pal)@hdir,p0@pal));g=mul(Q(hdir,an),g);h=mul(inv(GE),g)
    b[f'J_Bip_{s}_Hand']=h
    # 手首のひねりを前腕に半分わける
    for fi in FI:
      for n,m in((1,72),(2,95),(3,60)):b[f'J_Bip_{s}_{fi}{n}']=Q([0,0,1],-sg*m*c)
    b[f'J_Bip_{s}_Thumb1']=Q([0,1,0],-sg*-28*c);b[f'J_Bip_{s}_Thumb2']=Q([0,1,0],sg*30*c);b[f'J_Bip_{s}_Thumb3']=Q([0,1,0],sg*45*c)
    T=mul(mul(Q([0,1,0],sg*l[2]),Q([0,0,1],sg*l[1])),Q([1,0,0],-l[0]));b[f'J_Bip_{s}_UpperLeg']=T;b[f'J_Bip_{s}_LowerLeg']=Q([1,0,0],k);b[f'J_Bip_{s}_Foot']=Q([1,0,0],f)
    # スカートがももに付いていく
    for z,m in(('Front',.0),('Back',-.55 if l[0]>0 else -.1)):b[f'J_Sec_{s}_Skirt{z}0']=Q([1,0,0],-l[0]*m)
    b[f'J_Sec_{s}_SkirtSide0']=mul(Q([0,0,1],sg*l[1]*.7),Q([1,0,0],-l[0]*.35))
  b['hip']=np.array(hip,float);b['face']=face;return b
FW=(0,0,1)
stand=pose(hr=(0,-18,0),ch=(3,8,0),hd=(0,10,0),L=((-.45,-1,.25),(.15,-.1,1)),R=((.5,-1,-.05),(-.1,-.05,1)),cl=.75,cr=.75,lL=(14,7,-8),kL=14,fL=-2,lR=(-12,8,14),kR=14,fR=2,hip=(0,-.025,0),face=dict(fun=.35))
def ad(p,**k):q=dict(p);q.update(k);return q
def breathe(p,a):q=dict(p);q['J_Bip_C_Chest']=mul(p['J_Bip_C_Chest'],Q([1,0,0],-1.6*a));q['J_Bip_C_UpperChest']=mul(p['J_Bip_C_UpperChest'],Q([1,0,0],-1.6*a));q['J_Bip_C_Head']=mul(p['J_Bip_C_Head'],Q([1,0,0],1.8*a));q['hip']=p['hip']+np.array([0,.006*a,0]);return q
gather=pose(hip=(0,-.13,0),hr=(10,0,0),sp=(8,0,0),ch=(10,0,0),hd=(-12,0,0),L=((-.9,-.75,-.25),(.35,-.12,1)),R=((.9,-.75,-.25),(-.35,-.12,1)),HL=((.5,.1,1),(1,0,0)),HR=((-.5,.1,1),(-1,0,0)),cl=.95,cr=.95,lL=(30,14,-14),kL=50,fL=-14,lR=(30,14,-14),kR=50,fR=-14,face=dict(angry=.5))
burst=pose(hip=(0,.03,0),hr=(-4,0,0),sp=(-6,0,0),ch=(-14,0,0),hd=(-10,0,0),L=((-1,-.15,.1),(-.7,1,.25)),R=((1,-.15,.1),(.7,1,.25)),cl=.95,cr=.95,lL=(4,15,-10),kL=6,lR=(4,15,-10),kR=6,sL=10,sR=10,face=dict(joy=.0,angry=.25,a=.7,fun=.4))
guard0=pose(hip=(0,-.06,-.03),hr=(6,-10,0),ch=(12,4,0),hd=(4,6,0),L=((-.5,-.6,.7),(.9,.75,.5)),R=((.5,-.6,.7),(-.9,.75,.5)),cl=.8,cr=.8,lL=(22,9,-8),kL=30,lR=(-10,10,12),kR=26,face=dict(angry=.6))
guard=pose(hip=(0,-.08,-.05),hr=(4,-16,0),sp=(4,0,0),ch=(4,14,0),hd=(-2,3,0),L=((-.35,.05,1),(.1,.32,1)),R=((.4,-.02,1),(-.1,.36,1)),HL=((.12,1,-.12),(0,.1,1)),HR=((-.12,1,-.12),(0,.1,1)),cl=.03,cr=.03,lL=(30,10,-8),kL=38,fL=-10,lR=(-20,12,14),kR=22,fR=8,sL=6,sR=6,face=dict(angry=.75))
wind=pose(hip=(-.01,-.1,-.1),hr=(6,42,0),sp=(2,10,0),ch=(4,16,0),nk=(0,-20,0),hd=(0,-40,0),L=((-.75,-.35,.6),(-.85,.45,.55)),R=((.85,-.5,-.25),(-.75,.3,.5)),HR=((-.75,.3,.5),(-.3,.2,-1)),cl=.9,cr=1,lL=(30,8,-6),kL=30,fL=-6,lR=(4,14,26),kR=42,fR=-10,face=dict(angry=.8))
punch=pose(hip=(0,-.17,.30),hr=(12,-44,0),sp=(4,-12,0),ch=(6,-18,0),nk=(-4,22,0),hd=(-8,44,0),L=((-.85,-.7,-.1),(.5,-.05,1)),R=((.95,.06,.28),(.96,.07,.26)),HR=((.96,.05,.27),(0,-1,0)),HL=((.6,.0,1),(1,0,-.6)),cl=1,cr=1,lL=(56,6,16),kL=62,fL=-10,lR=(-26,10,26),kR=14,fR=16,sR=6,face=dict(angry=.9,a=.9))
punch2=ad(punch,hip=np.array([0,-.18,.33]))
hitA=pose(hip=(0,-.05,-.16),hr=(-14,8,0),sp=(-12,0,0),ch=(-16,10,0),hd=(16,-6,8),L=((-1,.1,.5),(-.55,.1,1)),R=((1,.0,.55),(.5,.3,1)),cl=.2,cr=.2,lL=(28,6,-4),kL=26,lR=(-6,8,8),kR=20,face=dict(sorrow=1,a=.8,blink=.75))
hitB=pose(hip=(0,-.14,-.12),hr=(20,0,0),sp=(12,0,0),ch=(14,0,0),hd=(10,0,6),L=((-.45,-.8,.6),(.75,.05,.6)),R=((.5,-1,.35),(-.2,-.7,.8)),HL=((1,.0,.3),(0,0,-1)),cl=.4,cr=.5,lL=(26,8,-6),kL=48,fL=-10,lR=(8,10,12),kR=46,fR=-8,face=dict(sorrow=.9,blink=.35))
dodge=pose(hip=(-.34,-.2,-.05),hr=(4,24,20),sp=(0,4,8),ch=(0,4,8),nk=(0,0,-8),hd=(0,-24,-14),L=((-.8,-.5,-.3),(-.4,-.2,1)),R=((.8,.15,.3),(.3,.6,.8)),cl=.6,cr=.6,lL=(26,28,-10),kL=66,fL=-14,lR=(0,34,10),kR=4,fR=4,face=dict(fun=.8))
winA=pose(hip=(0,-.13,0),hr=(8,0,0),sp=(6,0,0),ch=(6,0,0),L=((-.6,-1,-.2),(.1,-.2,1)),R=((.6,-1,-.2),(-.1,-.2,1)),cl=.9,cr=.9,lL=(32,10,-8),kL=56,fL=-18,lR=(32,10,-8),kR=56,fR=-18,face=dict(joy=.6))
winB=pose(hip=(0,.24,0),hr=(-4,8,0),sp=(-4,0,0),ch=(-8,0,4),hd=(-8,0,-4),L=((-.7,-1,.1),(.55,-.35,.5)),R=((.32,1,.1),(.05,1,.12)),HR=((0,1,.05),(0,0,1)),cl=.9,cr=1,lL=(44,8,-6),kL=88,fL=24,lR=(-4,6,4),kR=24,fR=30,sR=16,face=dict(joy=1,a=.5))
winC=pose(hip=(0,-.01,0),hr=(0,-14,-3),ch=(-4,8,3),hd=(-2,6,-8),L=((-.8,-.7,-.15),(.72,-.55,.42)),R=((.42,.95,.18),(-.02,1,.14)),HL=((.9,-.4,.2),(0,-.2,-1)),HR=((0,1,.05),(0,0,1)),cl=.35,cr=1,lL=(4,7,-6),kL=4,lR=(-2,8,16),kR=12,fR=2,sR=14,face=dict(joy=1))
loseA=pose(hip=(0,-.12,-.03),hr=(16,0,0),sp=(12,0,0),ch=(16,0,0),nk=(10,0,0),hd=(16,0,0),L=((-.16,-1,.25),(.05,-1,.35)),R=((.16,-1,.25),(-.05,-1,.35)),cl=.35,cr=.35,lL=(22,5,-8),kL=44,fL=-12,lR=(22,5,-8),kR=44,fR=-12,face=dict(sorrow=1,blink=.4))
down=ad(stand)
E_=dict(io=lambda t:t*t*(3-2*t),o=lambda t:1-(1-t)**3,oo=lambda t:1-(1-t)**5,i=lambda t:t**3,back=lambda t:1+2.7*(t-1)**3+1.7*(t-1)**2,lin=lambda t:t)
def shake(p,a):q=dict(p);q['hip']=p['hip']+np.array([a*.008,0,0]);return q
sh=[(.34+.05*i,shake(ad(gather,hip=gather['hip']-np.array([0,.012*i/4,0])),(-1)**i),'lin') for i in range(12)]
CLIP=dict(
 idle=(1,[(0,breathe(stand,-1),'io'),(1.1,breathe(stand,1),'io'),(2.2,breathe(stand,-1),'io')]),
 charge=(0,[(0,stand,'io'),(.30,gather,'o')]+sh+[(1.02,burst,'back'),(1.45,ad(burst,hip=np.array([0,.02,0])),'io'),(1.8,stand,'io')]),
 barrier=(0,[(0,stand,'io'),(.16,guard0,'o'),(.34,guard,'back'),(1.35,ad(guard,hip=guard['hip']+np.array([0,-.012,-.01])),'io'),(1.7,stand,'io')]),
 attack=(0,[(0,stand,'io'),(.26,wind,'o'),(.38,ad(wind,hip=wind['hip']+np.array([0,-.02,-.03])),'io'),(.47,punch,'oo'),(.85,punch2,'o'),(1.25,stand,'io')]),
 hit=(0,[(0,stand,'io'),(.09,hitA,'o'),(.24,ad(hitA,hip=hitA['hip']+np.array([0,-.02,-.05])),'o'),(.50,hitB,'io'),(.95,ad(hitB,hip=hitB['hip']+np.array([0,.012,0])),'io'),(1.35,stand,'io')]),
 dodge=(0,[(0,stand,'io'),(.17,dodge,'oo'),(.62,ad(dodge,hip=dodge['hip']+np.array([-.015,0,0])),'o'),(1.0,stand,'io')]),
 win=(0,[(0,stand,'io'),(.22,winA,'o'),(.46,winB,'o'),(.72,winA,'i'),(1.0,winC,'back'),(1.6,breathe(winC,1),'io'),(2.4,breathe(winC,-1),'io'),(3.2,breathe(winC,1),'io')]),
 lose=(0,[(0,stand,'io'),(.5,loseA,'io'),(1.3,breathe(loseA,1),'io'),(2.3,breathe(loseA,-1),'io'),(3.3,breathe(loseA,1),'io')]))
MO=['blink','angry','fun','joy','sorrow','a']
def sample(name,t):
  K=CLIP[name][1];t=min(t,K[-1][0])
  i=next((i for i in range(1,len(K)) if t<=K[i][0]),len(K)-1);a,b=K[i-1],K[i];u=0 if b[0]==a[0] else (t-a[0])/(b[0]-a[0]);u=E_[b[2]](np.clip(u,0,1));p,q=a[1],b[1]
  o={k:slerp(p[k],q[k],u) for k in p if k[0]=='J'};o['hip']=p['hip']+(q['hip']-p['hip'])*u;o['face']={m:p['face'].get(m,0)*(1-min(1,u))+q['face'].get(m,0)*min(1,u) for m in MO};return o
def fk(m,p):# 各骨の（回転, 位置）
  n=len(m['bones']);R=np.zeros((n,4));X=np.zeros((n,3))
  for i,b in enumerate(m['bones']):
    q=p.get(b,ID);pi=m['par'][i]
    if pi<0:R[i]=q;X[i]=m['BP'][i];continue
    d=m['BP'][i]-m['BP'][pi]
    if b=='J_Bip_C_Hips':d=d+p['hip']
    X[i]=X[pi]+rot(R[pi],d);R[i]=mul(R[pi],q);R[i]/=np.linalg.norm(R[i])
  return R,X
def skin(m,p,ground=True):
  R,X=fk(m,p);x,y,z,w=R.T;M=np.stack([1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w),2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w),2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)],1).reshape(-1,3,3)
  P=m['P'].copy()
  for k,v in p['face'].items():
    if v>0 and k in m['T']:P=P+m['T'][k]*v
  o=np.zeros_like(P);N=np.zeros_like(P)
  for k in range(4):
    j=m['J'][:,k];wt=m['W'][:,k][:,None];o+=wt*(np.einsum('nij,nj->ni',M[j],P-m['BP'][j])+X[j]);N+=wt*np.einsum('nij,nj->ni',M[j],m['N'])
  return o,N/np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-6)
