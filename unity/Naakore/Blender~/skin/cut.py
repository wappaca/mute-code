import onnxruntime as ort,cv2,numpy as np
s=ort.InferenceSession('/home/claude/seg/isnet-anime.onnx');nm=s.get_inputs()[0].name;print(s.get_inputs()[0].shape)
for k in('purple','green','navy','red'):
  im=cv2.imread(f'ai/{k}.jpg');h,w=im.shape[:2];x=cv2.resize(cv2.cvtColor(im,cv2.COLOR_BGR2RGB),(1024,1024)).astype(np.float32)
  x=(x/max(x.max(),1e-6)-np.float32([.485,.456,.406]))/1.;y=s.run(None,{nm:x.transpose(2,0,1)[None]})[0][0,0]
  y=(y-y.min())/(y.max()-y.min());a=cv2.resize(y,(w,h),interpolation=cv2.INTER_CUBIC);a=np.clip((a-.12)/.76,0,1)
  # ふちに残る背景の色を、内側の色で置きかえる
  m=(a>.92).astype(np.float32);f=im.astype(np.float32);W=cv2.GaussianBlur(m,(0,0),3)[...,None];C=cv2.GaussianBlur(f*m[...,None],(0,0),3)/np.maximum(W,1e-3);t=np.clip(W*4,0,1)*(1-m[...,None]);f=f*(1-t)+C*t
  cv2.imwrite(f'ai/{k}_cut.png',np.dstack([f.clip(0,255),a*255]).astype(np.uint8))
