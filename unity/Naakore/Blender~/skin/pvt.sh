PY=/home/claude/av/bin/python; $PY vt.py && sed -i 's/width="3000" height="2400"/width="6000" height="4800"/' vt.html && node shot.js $PWD/vt.html $PWD/vt_raw.png 6000 4800 && $PY light.py && $PY - <<'P'
import cv2,numpy as np,vt
ks=list(vt.C);o=np.full((3*620,5*400,3),(232,184,169),np.float32)
for n,k in enumerate(ks):
  i=cv2.resize(cv2.imread(f'ch/{k}.png',-1),(600,800),interpolation=3)[40:660,100:500].astype(np.float32);A=i[...,3:]/255;y,x=n//5*620,n%5*400;o[y:y+620,x:x+400]=o[y:y+620,x:x+400]*(1-A)+i[...,:3]*A
cv2.imwrite('v.jpg',o)
P
