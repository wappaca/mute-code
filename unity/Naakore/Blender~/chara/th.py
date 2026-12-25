import subprocess,cv2,numpy as np
R='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Art3D/'
s=cv2.imread(R+'skins.png',-1)[:512];o=np.zeros((1024,1024,4),np.uint8);o[:512]=s
for n,c in enumerate(('navy','red','green','purple')):
  subprocess.run(['/home/claude/av/bin/python','show.py',f'/tmp/th_{c}.jpg',f'[["{c}","idle",0.6,10]]','1','512','[0.0,1.56,0.50,0.50]'],capture_output=True)
  im=cv2.resize(cv2.imread(f'/tmp/th_{c}.jpg'),(232,232),interpolation=3);y,x=np.mgrid[0:232,0:232];q=np.hypot(np.maximum(abs(x-115.5)-90,0),np.maximum(abs(y-115.5)-90,0));a=np.clip(26-q,0,1)*255
  o[512+12:512+244,n*256+12:n*256+244]=np.dstack([im,a]).astype(np.uint8)
cv2.circle(o,(128,896),70,(200,170,140,255),14,cv2.LINE_AA);cv2.line(o,(80,944),(176,848),(200,170,140,255),14,cv2.LINE_AA)
cv2.imwrite(R+'skins.png',o);cv2.imwrite('/tmp/sk.jpg',(o[...,:3]*(o[...,3:]/255.)+np.float32([110,60,35])*(1-o[...,3:]/255.)).astype(np.uint8))
