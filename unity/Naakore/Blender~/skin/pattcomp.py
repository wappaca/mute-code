# patt_*.png → ゲーム用のカードの絵（ふち・影つき）、タイトルの扇、選ぶ画面の小さい絵
import cv2,numpy as np,os
R='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Art3D/'
def rmask(h,w,cx,cy,hw,hh,r):
  y,x=np.mgrid[0:h,0:w].astype(np.float32);qx=np.abs(x+.5-cx)-(hw-r);qy=np.abs(y+.5-cy)-(hh-r)
  return np.clip(.5-(np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r),0,1)[...,None]
base=cv2.imread(R+'cards.png',-1);n0=cv2.imread(R+'cards_n.png').astype(np.float32);n=n0.copy();CX,CY=2048/5,2048/3
def cells():
  for i in range(15):
    cx=(i%5+.5)*CX;cy=(i//5+.5)*CY;y0,y1,x0,x1=int(cy-290),int(cy+290),int(cx-204),int(cx+204);yield cx-x0,cy-y0,(slice(y0,y1),slice(x0,x1)),y1-y0,x1-x0
for cx,cy,sl,h,w in cells():m=rmask(h,w,cx,cy,178.5,257.5,24);n[sl]=n0[sl]*(1-m)+np.float32([255,128,128])*m
cv2.imwrite(R+'cards_pat_n.png',n.clip(0,255).astype(np.uint8))
sk=cv2.imread(R+'skins.png',-1)
def fan(g,q0,cnt,W2,H2,ctr,rad,sc,a0,da):
  f=np.zeros((H2,W2,4),np.float32);src=g.astype(np.float32)
  for k in range(cnt):
    ang=a0+da*k;t=np.radians(ang);cx,cy=ctr[0]+np.sin(t)*rad,ctr[1]-np.cos(t)*rad;q=q0[k];sx,sy=(q%5+.5)*CX,(q//5+.5)*CY
    M=cv2.getRotationMatrix2D((sx,sy),-ang,sc);M[0,2]+=cx-sx;M[1,2]+=cy-sy;one=np.zeros_like(src);b=(slice(int(sy-CY/2),int(sy+CY/2)),slice(int(sx-CX/2),int(sx+CX/2)));one[b]=src[b]
    al=one[...,3:]/255;pm=cv2.GaussianBlur(np.dstack([one[...,:3]*al,al]),(0,0),.4/sc);p=cv2.warpAffine(pm,M,(W2,H2));s=cv2.warpAffine(cv2.GaussianBlur(p[...,3],(0,0),12*W2/2048),np.float32([[1,0,6*W2/2048],[0,1,14*W2/2048]]),(W2,H2))*.38
    f[...,:3]*=1-s[...,None];f[...,3]=f[...,3]*(1-s)+s;f=f*(1-p[...,3:])+p
  return f
def un(f):al=f[...,3:];return np.dstack([np.where(al>.004,f[...,:3]/np.maximum(al,.004),0),al*255]).clip(0,255).astype(np.uint8)
for name,cell in(('wa',1),('hoshi',13),('pop',14)):
  art=cv2.imread(f'patt_{name}.png')[...,:3].astype(np.float32);o=base[...,:3].astype(np.float32)
  for cx,cy,sl,h,w in cells():
    m=rmask(h,w,cx,cy,181.5,260.5,26);o[sl]=o[sl]*(1-m)+art[sl]*m
    e=(m-rmask(h,w,cx,cy,178,257,23))*.28;o[sl]*=1-e # 内側のふちの影
  g=np.dstack([o.clip(0,255).astype(np.uint8),base[...,3]]);cv2.imwrite(R+f'cards_{name}.png',g)
  f=fan(g,list(range(3,13)),10,2048,1024,(1024,990),760,.56,-72,16);cv2.imwrite(R+f'fan_{name}.png',un(cv2.resize(f,(1024,512),interpolation=3)))
  t=un(fan(g,(3,2),2,256,256,(128,328),200,.38,-10,20));y,x=cell//4*256,cell%4*256;sk[y:y+256,x:x+256]=t
cv2.imwrite(R+'skins.png',sk)
for f in('cards_girls','cards_girls_n','fan_girls'):
  if os.path.exists(R+f+'.png'):os.remove(R+f+'.png')
