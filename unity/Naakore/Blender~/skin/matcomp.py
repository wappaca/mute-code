import cv2,numpy as np
R='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Art3D/'
def rmask(shape,cx,cy,hw,hh,r,ss=4):# 角丸の四角（なめらか）
  y,x=np.mgrid[0:shape[0],0:shape[1]].astype(np.float32)
  qx=np.abs(x+.5-cx)-(hw-r);qy=np.abs(y+.5-cy)-(hh-r)
  d=np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r
  return np.clip(.5-d,0,1)[...,None]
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

im=cv2.imread('mat_chars.png',-1).astype(np.float32);y,x=np.mgrid[0:1024,0:1024].astype(np.float32);e=np.clip((np.minimum(x,1023-x)-6)/70,0,1);e=e*e*(3-2*e)
for i in range(4):im[i//2*1024:i//2*1024+1024,i%2*1024:i%2*1024+1024,3]*=e
g=im[1024:,:1024,3];g*=1-np.clip((168-x)/14,0,1)*np.clip((y-490)/14,0,1)*np.clip((735-y)/14,0,1) # 背景の切り残し
im[...,:3][im[...,3]<1]=0;cv2.imwrite(R+'mat_chars.png',im.clip(0,255).astype(np.uint8))
# 選ぶ画面の小さい絵
sk=cv2.imread(R+'skins.png',-1)
for n,t in((3,'table_pink'),(4,'table_sky')):
  im=cv2.resize(cv2.imread(R+t+'.png'),(1024,768),interpolation=3)[60:560,190:834];im=cv2.resize(im,(244,190),interpolation=3);y,x=np.mgrid[0:190,0:244];q=np.hypot(np.maximum(abs(x-121.5)-104,0),np.maximum(abs(y-94.5)-77,0));a=np.clip(18-q,0,1)*255
  X,Y=n%4*256,n//4*256;sk[Y:Y+256,X:X+256]=0;sk[Y+33:Y+223,X+6:X+250]=np.dstack([im,a]).astype(np.uint8)
cv2.imwrite(R+'skins.png',sk)
