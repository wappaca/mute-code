import cv2,numpy as np,sys
O='/home/claude/model/out/';R='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Art3D/'
def dil(im,n=24):
  a=im[...,3]>250;rgb=im[...,:3].copy();k=np.ones((3,3),np.uint8);m=a.copy()
  for _ in range(n):
    w=cv2.blur(m.astype(np.float32),(3,3));s=cv2.blur(rgb.astype(np.float32)*m[...,None],(3,3));new=(w>0)&~m
    rgb[new]=(s[new]/w[new][:,None]).clip(0,255).astype(np.uint8);m|=new
  return rgb,m
a=cv2.imread(O+'cards_raw.png',-1);rgb,m=dil(a);rgb[~m]=(200,215,225)
# 紺が明るすぎないよう、少しだけ締める
cv2.imwrite(R+'cards.png',np.dstack([rgb,a[...,3]]))
n=cv2.imread(O+'cards_nraw.png',-1);nr,m=dil(n);nr[~m]=(255,128,128);cv2.imwrite(R+'cards_n.png',nr)
t=cv2.imread(O+'table_raw.png').astype(np.float32)/255
h,w=t.shape[:2];y,x=np.mgrid[0:h,0:w].astype(np.float32);X=x/w*18-9;Z=7.5-y/h*13.5
d=np.sqrt((X/9.4)**2+((Z-.1)/7.0)**2)[...,None]
c1=np.array([0x59,0x2C,0x14],np.float32)/255
t=(t*np.array([1.0,.93,.86],np.float32))**1.12*(1.14-.16*np.clip(d,0,1)**1.5)
k=np.clip((d-.42)/.55,0,1);k=k*k*(3-2*k);inner=(np.abs(X)<4.05)&(Z>-2.75)&(Z<2.85);k=np.where(inner[...,None],k*.35,k)
e=np.clip((np.maximum(np.abs(X)/9,np.abs((Z-.75)/6.75))-.8)/.18,0,1)[...,None];k=np.maximum(k*.94,e*e*(3-2*e))
t=t*(1-k)+c1*k
t=t*255+np.random.default_rng(0).normal(0,.7,t.shape);t=np.clip(t,0,255).astype(np.uint8)
cv2.imwrite(R+'table.png',cv2.resize(t,(2048,2048),interpolation=cv2.INTER_CUBIC))
for s,k,sz in(('ui_fist','fist',512),('ui_fist_op','fist_op',512),('ui_heart','heart',128),('ui_charge','charge',128)):
  im=cv2.imread(O+s+'.png',-1).astype(np.float32);al=im[...,3:]/255;pm=im[...,:3]*al
  if im.shape[0]!=sz:pm=cv2.resize(pm,(sz,sz),interpolation=3);al=cv2.resize(al,(sz,sz),interpolation=3)[...,None]
  o=np.dstack([np.where(al>.004,pm/np.maximum(al,.004),0),al*255]).clip(0,255).astype(np.uint8);
  if k.startswith('fist'):o[...,3]=(o[...,3]*np.clip((sz-6-np.arange(sz))/95,0,1)[:,None]).astype(np.uint8)
  r2,mm=dil(o,12);o[...,:3]=np.where((o[...,3:]>250),o[...,:3],np.where(mm[...,None]&(o[...,3:]<8),r2,o[...,:3]));cv2.imwrite(R+k+'.png',o)
# タイトルの扇
CX,CY=2048/5,2048/3
def cell(n):c,r=n%5,n//5;return (c+.5)*CX,(r+.5)*CY
W2,H2=2048,1024;fan=np.zeros((H2,W2,4),np.float32)
src=np.dstack([rgb,a[...,3]]).astype(np.float32)
for k in range(10):
  ang=-72+16*k;rad=np.radians(ang);R0=760;cx,cy=1024+np.sin(rad)*R0,960-np.cos(rad)*R0+30;sx,sy=cell(3+k);s=.56
  Mx=cv2.getRotationMatrix2D((sx,sy),-ang,s);Mx[0,2]+=cx-sx;Mx[1,2]+=cy-sy
  one=np.zeros_like(src);x0,x1,y0,y1=int(sx-CX/2),int(sx+CX/2),int(sy-CY/2),int(sy+CY/2);one[y0:y1,x0:x1]=src[y0:y1,x0:x1]
  al=one[...,3:]/255;pm=np.dstack([one[...,:3]*al,al]);p=cv2.warpAffine(cv2.GaussianBlur(pm,(0,0),.7),Mx,(W2,H2),flags=cv2.INTER_LINEAR)
  sh=cv2.GaussianBlur(p[...,3],(0,0),12);Ms=np.float32([[1,0,6],[0,1,14]]);sh=cv2.warpAffine(sh,Ms,(W2,H2))*.38
  fan[...,:3]=fan[...,:3]*(1-sh[...,None]);fan[...,3]=fan[...,3]*(1-sh)+sh
  fan=fan*(1-p[...,3:])+p
f=cv2.resize(fan,(1024,512),interpolation=3);al=f[...,3:];o=np.dstack([np.where(al>.004,f[...,:3]/np.maximum(al,.004),0),al*255]).clip(0,255).astype(np.uint8);cv2.imwrite(R+'fan.png',o)
# 確認用
bgc=np.full((512,2048+0,3),(97,48,22),np.float32)
def over(b,i,x,y):h_,w_=i.shape[:2];A=i[...,3:].astype(np.float32)/255;b[y:y+h_,x:x+w_]=b[y:y+h_,x:x+w_]*(1-A)+i[...,:3]*A
over(bgc,o,0,0);over(bgc,cv2.imread(R+'fist.png',-1),1024,0);over(bgc,cv2.imread(R+'fist_op.png',-1),1450,0);over(bgc,cv2.imread(R+'heart.png',-1),1910,60);over(bgc,cv2.imread(R+'charge.png',-1),1910,260)
cv2.imwrite('/home/claude/model/v3.jpg',bgc);cv2.imwrite('/home/claude/model/v4.jpg',cv2.resize(t,(1000,750),interpolation=3))
