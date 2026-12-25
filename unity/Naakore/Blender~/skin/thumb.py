# 選ぶ画面の小さい絵（256pxが4×2）
import cv2,numpy as np
R='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Art3D/'
o=np.zeros((512,1024,4),np.float32)
def fit(im,w,h):return cv2.resize(im,(w,h),interpolation=cv2.INTER_AREA)
def pre(im):im=im.astype(np.float32);a=im[...,3:]/255;return np.dstack([im[...,:3]*a,im[...,3]])
def put(n,p):# pは乗算ずみ、中央へ
  h,w=p.shape[:2];x=n%4*256+128-w//2;y=n//4*256+128-h//2;q=o[y:y+h,x:x+w];o[y:y+h,x:x+w]=q*(1-p[...,3:]/255)+p
def card(t,i):
  im=cv2.imread(R+t+'.png',-1);cx=(i%5+.5)*409.6;cy=(i//5+.5)*682.67;return pre(im[int(cy-277):int(cy+277),int(cx-198):int(cx+198)])
def tilt(p,ang,dx):
  M=cv2.getRotationMatrix2D((p.shape[1]/2,p.shape[0]/2),ang,.38);M[0,2]+=128-p.shape[1]/2+dx;M[1,2]+=128-p.shape[0]/2
  return cv2.warpAffine(cv2.GaussianBlur(p,(0,0),1.1),M,(256,256),flags=1)
for n,t in((0,'cards'),(1,'cards_girls')):
  put(n,tilt(card(t,3),9,-42));put(n,tilt(card(t,2),-7,38))
for n,t in((2,'table'),(3,'table_pink'),(4,'table_sky')):
  im=cv2.resize(cv2.imread(R+t+'.png'),(1024,768),interpolation=3)[60:560,190:834];im=fit(im,244,190);y,x=np.mgrid[0:190,0:244];q=np.hypot(np.maximum(abs(x-121.5)-104,0),np.maximum(abs(y-94.5)-77,0));a=np.clip(18-q,0,1)[...,None]
  put(n,np.dstack([im*a,a*255]).astype(np.float32))
for n,t in((5,'fist'),(6,'fist_nail'),(7,'fist_glove')):put(n,fit(pre(cv2.imread(R+t+'.png',-1)),244,244))
a=o[...,3:]/255;cv2.imwrite(R+'skins.png',np.dstack([np.where(a>.004,o[...,:3]/np.maximum(a,.004),0),o[...,3]]).clip(0,255).astype(np.uint8))
b=np.full((512,1024,3),(150,90,60),np.float32);cv2.imwrite('/tmp/t.jpg',b*(1-a)+o[...,:3])
