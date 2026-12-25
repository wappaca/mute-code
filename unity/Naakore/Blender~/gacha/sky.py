# ガチャの夜空：天の川・星・山なみ・湖に映る空（1536×2048）
import numpy as np,cv2
W,H=1536,2048;r=np.random.default_rng(12)
def fbm(w,h,s,o=6,sx=1,sy=1):
  z=np.zeros((h,w),np.float32);a=1;t=0
  for i in range(o):
    k=2**i;g=r.random((int(s*k*sy)+3,int(s*k*sx)+3),np.float32);z+=a*cv2.resize(g,(w,h),interpolation=cv2.INTER_CUBIC);t+=a;a*=.55
  return z/t
HZ=1560 # 水平線
y=np.linspace(0,1,HZ,dtype=np.float32)[:,None,None];st=[(0,(6,5,26)),(.35,(14,14,58)),(.65,(38,30,104)),(.85,(96,58,150)),(1,(190,110,170))]
sky=np.stack([np.interp(y[:,0,0],[s[0] for s in st],[s[1][c] for s in st]) for c in range(3)],-1).astype(np.float32)[:,None,:].repeat(W,1)
yy,xx=np.mgrid[0:HZ,0:W].astype(np.float32);d=((xx-W*.5)*.62+(yy-HZ*.42)*.78);band=np.exp(-(d/260)**2);n=fbm(W,HZ,4);n2=fbm(W,HZ,7);n3=fbm(W,HZ,3)
m=band*np.clip((n-.32)*2.6,0,1.4);dark=np.clip((n2-.5)*5,0,1)*np.exp(-(d/110)**2)
sky+=m[...,None]*np.float32([120,96,190])+(band**3*np.clip((n3-.4)*4,0,1.2))[...,None]*np.float32([150,120,120]);sky*=1-.6*dark[...,None]
sky+=np.clip((n3-.55)*4,0,1)[...,None]*np.float32([10,50,70])*(1-y)
S=np.zeros((HZ,W,3),np.float32)
def star(x,yv,q,c):cv2.circle(S,(int(x*8),int(yv*8)),int(q*8),tuple(float(v) for v in c),-1,cv2.LINE_AA,3)
N=0
while N<5200:
  x,v=r.random()*W,r.random()*HZ
  if r.random()<.25+.75*band[int(v),int(x)]:
    b=r.random()**3;col=np.array([[255,255,255],[190,215,255],[255,225,190],[225,200,255]][r.integers(4)])*(.35+.65*b);star(x,v,.45+1.1*b*r.random(),col);N+=1
G=np.zeros_like(S)
for _ in range(60):
  x,v,q=r.random()*W,r.random()*HZ*.9,r.uniform(1.6,3);star(x,v,q,(255,255,255));l=int(q*r.uniform(5,9));cv2.line(G,(int(x-l),int(v)),(int(x+l),int(v)),(150,170,230),1,cv2.LINE_AA);cv2.line(G,(int(x),int(v-l)),(int(x),int(v+l)),(150,170,230),1,cv2.LINE_AA)
S+=G;sky+=S+cv2.GaussianBlur(S,(0,0),5)*.9
im=np.zeros((H,W,3),np.float32);im[:HZ]=sky
def ridge(base,amp,s,c0,c1,seed):
  z=cv2.resize(np.random.default_rng(seed).random((1,s)).astype(np.float32),(W,1),interpolation=cv2.INTER_CUBIC)[0]+.35*cv2.resize(np.random.default_rng(seed+1).random((1,s*4)).astype(np.float32),(W,1),interpolation=cv2.INTER_CUBIC)[0]+.12*cv2.resize(np.random.default_rng(seed+2).random((1,s*16)).astype(np.float32),(W,1),interpolation=cv2.INTER_CUBIC)[0]
  t=base-amp*z;Y=np.arange(HZ,dtype=np.float32)[:,None];a=np.clip(Y-t[None],0,1)[...,None];k=np.clip((Y-t[None])/220,0,1)[...,None];im[:HZ]=im[:HZ]*(1-a)+(np.float32(c0)*(1-k)+np.float32(c1)*k)*a
ridge(1545,210,6,(70,52,122),(150,92,160),3);ridge(1562,150,8,(38,32,86),(92,60,130),9);ridge(1572,85,10,(16,16,48),(34,26,72),21)
# 木
Y0=HZ-6
for _ in range(230):
  x=r.integers(0,W);h=int(r.uniform(18,62)*(1.5 if abs(x-W/2)>W*.33 else .7));w=h*.26
  for q in range(4):a=q/4;cv2.fillPoly(im,[np.int32([(x,Y0-h*(1-a*.72)),(x-w*(.4+a*.6),Y0-h*(.62-a*.62)),(x+w*(.4+a*.6),Y0-h*(.62-a*.62))])],(9,10,30),cv2.LINE_AA)
# 湖
ref=cv2.resize(im[HZ-2*(H-HZ)+60:HZ][::-1],(W,H-HZ));wy=np.arange(H-HZ,dtype=np.float32)[:,None];wave=(fbm(W,H-HZ,5,4,1,9)-.5)*np.linspace(4,60,H-HZ)[:,None];mx=(np.arange(W,dtype=np.float32)[None]+wave).astype(np.float32);my=np.clip(wy+wave*.35,0,H-HZ-1).astype(np.float32);ref=cv2.remap(ref.astype(np.float32),mx,my.repeat(1,1) if my.shape[1]==W else my,cv2.INTER_LINEAR,borderMode=cv2.BORDER_REFLECT)
im[HZ:]=ref*np.linspace(.8,.38,H-HZ)[:,None,None]+np.float32([6,8,26]);im[HZ-3:HZ+3]+=np.float32([60,45,80])
o=im.clip(0,255).astype(np.uint8)[...,::-1];cv2.imwrite('sky.png',o);cv2.imwrite('/tmp/sky.jpg',cv2.resize(o,(720,960),interpolation=cv2.INTER_AREA))
