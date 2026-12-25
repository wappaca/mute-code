# すその飾り玉を、きれいな金色のひし形に塗り直す（vb.py のあとに1回）
import cv2,numpy as np
import sys
for c in sys.argv[1:] or('navy','purple'):
  im=cv2.imread(c+'_atlas.png',-1)
  for cx in(348,677):
    y,x=np.mgrid[960:1010,cx-20:cx+20];d=np.abs(x-cx)/15+np.abs(y-984)/21
    r=im[960:1010,cx-20:cx+20];on=(r[...,3]>40)&(y>962+0)&(d<1.3)
    lx=(x-cx)/15;ly=(y-984)/21;k=np.where(d>.8,.62,np.clip(.95-.25*lx-.35*ly,.6,1.25))
    r[...,:3][on]=np.clip(np.float32([95,190,245])*k[on][:,None],0,255)
  cv2.imwrite(c+'_atlas.png',im)
