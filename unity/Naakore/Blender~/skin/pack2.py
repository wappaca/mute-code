# 絵柄のカード13種 → 軽いデータ（選んだときだけ読む）。 Cards/cards_*.bytes=JPG、fan_*.bytes=PNG、cards_a.bytes=形（白黒PNG）、一覧の小さい絵
import re,cv2,numpy as np,os
from PIL import Image
src=open('pattcomp.py').read();exec(src[:src.index("cv2.imwrite(R+'cards_pat_n.png'")])
exec(src[src.index('def fan('):src.index("for name,cell in")])
C=R.replace('Art3D/','Cards/');os.makedirs(C,exist_ok=True)
al=base[...,3];Image.fromarray(al).save(C+'cards_a.png',optimize=True);os.rename(C+'cards_a.png',C+'cards_a.bytes')
N=['wa','hoshi','pop','sakura','yuki','neon','umi','honoo','glass','gem','marble','pixel','retro'];th=np.zeros((1024,1024,4),np.uint8)
g0=base;t=un(fan(g0,(3,2),2,256,256,(128,328),200,.38,-10,20));th[:256,:256]=t
for n,name in enumerate(N):
  art=cv2.imread(f'patt_{name}.png')[...,:3].astype(np.float32);o=base[...,:3].astype(np.float32)
  for cx,cy,sl,h,w in cells():
    m=rmask(h,w,cx,cy,181.5,260.5,26);o[sl]=o[sl]*(1-m)+art[sl]*m;e=(m-rmask(h,w,cx,cy,178,257,23))*.28;o[sl]*=1-e
  o=o.clip(0,255).astype(np.uint8);g=np.dstack([o,al])
  # 使わない所はふちの色にしてムダを減らす
  o2=o.copy();o2[al<8]=(244,246,248);cv2.imwrite(C+'x.jpg',o2,[1,82,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_422,cv2.IMWRITE_JPEG_OPTIMIZE,1]);os.replace(C+'x.jpg',C+f'cards_{name}.bytes')
  f=un(cv2.resize(fan(g,list(range(3,13)),10,2048,1024,(1024,990),760,.56,-72,16),(1024,512),interpolation=3));Image.fromarray(cv2.cvtColor(f,cv2.COLOR_BGRA2RGBA)).quantize(256,method=2).save(C+'x.png');os.replace(C+'x.png',C+f'fan_{name}.bytes')
  k=n+1;th[k//4*256:k//4*256+256,k%4*256:k%4*256+256]=un(fan(g,(3,2),2,256,256,(128,328),200,.38,-10,20))
  for q in(f'cards_{name}.png',f'fan_{name}.png'):
    if os.path.exists(R+q):os.remove(R+q)
cv2.imwrite(R+'skins_cards.png',th)
sk=cv2.imread(R+'skins.png',-1);y,x=np.mgrid[0:232,0:232];q=np.hypot(np.maximum(abs(x-115.5)-90,0),np.maximum(abs(y-115.5)-90,0));a=np.clip(26-q,0,1)*255
for c,k in(('sky',1),('gold',13)):
  im=cv2.resize(cv2.imread(f'/tmp/th_{c}.jpg'),(232,232),interpolation=3);Y,X=k//4*256,k%4*256;sk[Y:Y+256,X:X+256]=0;sk[Y+12:Y+244,X+12:X+244]=np.dstack([im,a]).astype(np.uint8)
sk[768:1024,512:768]=0;cv2.imwrite(R+'skins.png',sk)
# マットに出す絵（新しい2人は立体から）
o=np.zeros((1024,2048,4),np.float32)
for i,c in enumerate(('sky','gold')):
  im=cv2.imread(f'/tmp/bu_{c}.png',-1).astype(np.float32);al_=im[...,3:]/255;im[...,:3]=np.where(al_>.02,im[...,:3],0);yy=np.arange(1024)[:,None];fd=np.clip((860-yy)/230,0,1);fd=fd*fd*(3-2*fd);im[...,3]*=fd
  sh_=cv2.GaussianBlur(im[...,3],(0,0),14)*.4;sh_=np.roll(sh_,10,0);A=im[...,3]/255;S=sh_/255*(1-A);T=A+S;im[...,:3]=np.where(T[...,None]>.004,(im[...,:3]*A[...,None]+np.float32([72,16,42])*S[...,None])/np.maximum(T,.004)[...,None],0);im[...,3]=T*255;o[:,i*1024:i*1024+1024]=im
cv2.imwrite(R+'mat_chars2.png',o.clip(0,255).astype(np.uint8))
