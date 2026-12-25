import numpy as np
from skimage import measure
S=.02
ax=np.arange(-1.15,1.15,S,dtype=np.float32);ay=np.arange(-1.05,.95,S,dtype=np.float32);az=np.arange(-1.5,1.25,S,dtype=np.float32)
X,Y,Z=np.meshgrid(ax,ay,az,indexing='ij')
def cap(a,b,r1,r2):
  a=np.array(a,np.float32);b=np.array(b,np.float32);d=b-a
  t=np.clip(((X-a[0])*d[0]+(Y-a[1])*d[1]+(Z-a[2])*d[2])/(d@d),0,1)
  return np.sqrt((X-a[0]-t*d[0])**2+(Y-a[1]-t*d[1])**2+(Z-a[2]-t*d[2])**2)-(r1+(r2-r1)*t)
def su(a,b,k):
  h=np.maximum(k-np.abs(a-b),0)/k;return np.minimum(a,b)-h*h*k*.25
def box(c,h,r):
  q=[np.abs(V-c[i])-(h[i]-r) for i,V in enumerate((X,Y,Z))]
  return np.sqrt(sum(np.maximum(v,0)**2 for v in q))+np.minimum(np.maximum.reduce(q),0)-r
palm=box((0,.16,.0),(.76,.37,.58),.3)
palm=su(palm,cap((0,.12,-.45),(0,.12,-1.35),.47,.41),.3)          # 手首
palm=su(palm,cap((-.5,-.02,-.38),(-.32,-.12,-.42),.33,.3),.2)      # 親指のつけ根
F=None
for x,r,h,l in [(-.58,.212,.0,.02),(-.193,.225,.07,.0),(.193,.22,.045,.0),(.568,.194,-.055,.05)]:
  p=[(x*.97,.3,.45+h),(x,-.3,.48+h),(x,-.43,.1+l),(x*.98,-.2,-.06+l)]
  f=cap(p[0],p[1],r*1.02,r*1.04);f=su(f,cap(p[1],p[2],r*1.04,r*.98),.07);f=su(f,cap(p[2],p[3],r*.98,r*.9),.07)
  F=f if F is None else su(F,f,.035)
hand=su(palm,F,.05)
th=su(cap((-.62,-.12,-.36),(-.4,-.56,-.3),.235,.225),cap((-.4,-.56,-.3),(.17,-.63,-.17),.225,.19),.08)
hand=su(hand,th,.045)
v,f,_,_=measure.marching_cubes(hand,0,spacing=(S,S,S));v+=np.array([ax[0],ay[0],az[0]])
keep=None
np.savez('/home/claude/model/fist.npz',v=v,f=f[:,::-1]);print(len(v),v.min(0),v.max(0))
