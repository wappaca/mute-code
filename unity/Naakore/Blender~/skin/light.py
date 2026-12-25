# 光と影を足す：上からのやわらかい光、右のふちの青い光、下の落ち着いた影、明るい所のにじみ
import cv2,numpy as np
def light(im,k=1.):# im: BGRA uint8、1200x1600
  a=im[...,3].astype(np.float32)/255;c=im[...,:3].astype(np.float32)/255;s=im.shape[1]/1200*k
  bl=lambda x,r:cv2.GaussianBlur(x,(0,0),max(.6,r*s));sf=lambda x,dx,dy:cv2.warpAffine(x,np.float32([[1,0,dx*s],[0,1,dy*s]]),(x.shape[1],x.shape[0]))
  # 内側の影（左下）と、ふちの光（右上）
  sd=np.clip(a-sf(bl(a,26),26,-22),0,1)[...,None]*a[...,None];c=c*(1-sd*.34*(1-np.float32([.62,.38,.72])))
  rim=np.clip(bl(a,2.2)-sf(bl(a,3.5),-9,6),0,1)[...,None]*a[...,None];c=1-(1-c)*(1-rim*np.float32([1,.88,.66])*.62)
  h,w=a.shape;y=np.linspace(0,1,h,dtype=np.float32)[:,None,None];c=1-(1-c)*(1-np.float32([.72,.86,1.])*.13*np.clip(1-y*2.2,0,1));c=c*(1-np.float32([.14,.28,.24])*np.clip(y*1.6-.8,0,.7))
  l=(c.max(2)-.8).clip(0,1)[...,None]*c*a[...,None];c=1-(1-c)*(1-.75*np.dstack([bl(l[...,i],9) for i in range(3)]))
  g=c.mean(2,keepdims=True);c=g+(c-g)*1.1
  return np.dstack([(c.clip(0,1)*255),a*255]).astype(np.uint8)
if __name__=='__main__':
  im=cv2.imread('vt_raw.png',-1);import os;os.makedirs('ch',exist_ok=True)
  import vt
  for n,k in enumerate(vt.C):cv2.imwrite(f'ch/{k}.png',light(im[n//5*1600:n//5*1600+1600,n%5*1200:n%5*1200+1200]))
