import cv2,numpy as np
R='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Art3D/'
def rmask(shape,cx,cy,hw,hh,r,ss=4):# 角丸の四角（なめらか）
  y,x=np.mgrid[0:shape[0],0:shape[1]].astype(np.float32)
  qx=np.abs(x+.5-cx)-(hw-r);qy=np.abs(y+.5-cy)-(hh-r)
  d=np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r
  return np.clip(.5-d,0,1)[...,None]
# ---- カード
base=cv2.imread(R+'cards.png',-1);art=cv2.imread('cards_art.png')[...,:3];n0=cv2.imread(R+'cards_n.png').astype(np.float32)
o=base[...,:3].astype(np.float32);n=n0.copy();out=o.copy()
for i in range(15):
  cx=(i%5+.5)*2048/5;cy=(i//5+.5)*2048/3;y0,y1,x0,x1=int(cy-290),int(cy+290),int(cx-204),int(cx+204);sl=(slice(y0,y1),slice(x0,x1))
  m=rmask((y1-y0,x1-x0),cx-x0,cy-y0,363/2,521/2,26);out[sl]=o[sl]*(1-m)+art[sl]*m
  m2=rmask((y1-y0,x1-x0),cx-x0,cy-y0,363/2-3,521/2-3,24);n[sl]=n0[sl]*(1-m2)+np.float32([255,128,128])*m2
cv2.imwrite(R+'cards_girls.png',np.dstack([out.clip(0,255).astype(np.uint8),base[...,3]]));cv2.imwrite(R+'cards_girls_n.png',n.clip(0,255).astype(np.uint8))
# ---- プレイマット
t=cv2.imread(R+'table.png');hsv=cv2.cvtColor(t,cv2.COLOR_BGR2HSV)
S=lambda x,z:((x+9)/18*2048,(7.5-z)/13.5*2048)
mk=np.zeros((2048,2048,1),np.float32)
for x,z,hw,hh,r in((0,.025,1.85,2.6,.4),(-3.05,.8,.77,1.01,.27),(2.85,.2,.77,1.01,.27)):
  # 横と縦で縮尺が違うので、正しい比で作ってから伸ばす
  cx,_=S(x,z);cy=(7.5-z)/13.5*1536;m=rmask((1536,2048),cx,cy,hw*113.78,hh*113.78,r*113.78);mk=np.maximum(mk,cv2.resize(m,(2048,2048),interpolation=cv2.INTER_LINEAR)[...,None])
for k,sh,edge in(('pink',28,'4b2468'),('sky',0,'1b3a7a')):
  a=cv2.imread(f'mat_{k}.png')[...,:3].astype(np.float32);h=hsv.copy().astype(np.int32);blue=(h[...,0]>90)&(h[...,0]<135);h[...,0]=np.where(blue,(h[...,0]+sh)%180,h[...,0])
  if sh:h[...,1]=np.where(blue,h[...,1]*.85,h[...,1])
  b=cv2.cvtColor(h.astype(np.uint8),cv2.COLOR_HSV2BGR).astype(np.float32);im=a*(1-mk)+b*mk
  y,x=np.mgrid[0:2048,0:2048].astype(np.float32)/2048;e=np.clip((np.maximum(np.abs(x-.5),np.abs(y-.5))*2-.84)/.15,0,1)[...,None];e=e*e*(3-2*e)
  c=np.float32([int(edge[i:i+2],16) for i in(4,2,0)]);cv2.imwrite(R+f'table_{k}.png',(im*(1-e)+c*e).clip(0,255).astype(np.uint8))
# ---- タイトルの扇
g=cv2.imread(R+'cards_girls.png',-1);CX,CY=2048/5,2048/3;W2,H2=2048,1024;fan=np.zeros((H2,W2,4),np.float32);src=g.astype(np.float32)
for k in range(10):
  ang=-72+16*k;rad=np.radians(ang);cx,cy=1024+np.sin(rad)*760,990-np.cos(rad)*760;q=3+k;sx,sy=(q%5+.5)*CX,(q//5+.5)*CY
  Mx=cv2.getRotationMatrix2D((sx,sy),-ang,.56);Mx[0,2]+=cx-sx;Mx[1,2]+=cy-sy;one=np.zeros_like(src);b=(slice(int(sy-CY/2),int(sy+CY/2)),slice(int(sx-CX/2),int(sx+CX/2)));one[b]=src[b]
  al=one[...,3:]/255;pm=np.dstack([one[...,:3]*al,al]);p=cv2.warpAffine(cv2.GaussianBlur(pm,(0,0),.7),Mx,(W2,H2));sh=cv2.warpAffine(cv2.GaussianBlur(p[...,3],(0,0),12),np.float32([[1,0,6],[0,1,14]]),(W2,H2))*.38
  fan[...,:3]*=(1-sh[...,None]);fan[...,3]=fan[...,3]*(1-sh)+sh;fan=fan*(1-p[...,3:])+p
f=cv2.resize(fan,(1024,512),interpolation=3);al=f[...,3:];cv2.imwrite(R+'fan_girls.png',np.dstack([np.where(al>.004,f[...,:3]/np.maximum(al,.004),0),al*255]).clip(0,255).astype(np.uint8))
