import torch,torch.nn as nn,torch.nn.functional as F,cv2,numpy as np,sys,time
class RDB(nn.Module):
  def __init__(s,n=64,g=32):
    super().__init__()
    for i in range(4):setattr(s,f'conv{i+1}',nn.Conv2d(n+i*g,g,3,1,1))
    s.conv5=nn.Conv2d(n+4*g,n,3,1,1)
  def forward(s,x):
    f=[x]
    for i in range(4):f.append(F.leaky_relu(getattr(s,f'conv{i+1}')(torch.cat(f,1)),.2))
    return s.conv5(torch.cat(f,1))*.2+x
class RR(nn.Module):
  def __init__(s):super().__init__();s.rdb1,s.rdb2,s.rdb3=RDB(),RDB(),RDB()
  def forward(s,x):return s.rdb3(s.rdb2(s.rdb1(x)))*.2+x
class Net(nn.Module):
  def __init__(s):
    super().__init__();s.conv_first=nn.Conv2d(3,64,3,1,1);s.body=nn.Sequential(*[RR() for _ in range(6)]);s.conv_body=nn.Conv2d(64,64,3,1,1);s.conv_up1=nn.Conv2d(64,64,3,1,1);s.conv_up2=nn.Conv2d(64,64,3,1,1);s.conv_hr=nn.Conv2d(64,64,3,1,1);s.conv_last=nn.Conv2d(64,3,3,1,1)
  def forward(s,x):
    f=s.conv_first(x);f=f+s.conv_body(s.body(f));L=lambda t:F.leaky_relu(t,.2);f=L(s.conv_up1(F.interpolate(f,scale_factor=2)));f=L(s.conv_up2(F.interpolate(f,scale_factor=2)));return s.conv_last(L(s.conv_hr(f)))
n=Net();n.load_state_dict(torch.load('/home/claude/seg/RealESRGAN_x4plus_anime_6B.pth',map_location='cpu')['params_ema']);n.eval();torch.set_num_threads(2)
for k in sys.argv[1:]:
  t0=time.time();im=cv2.imread(f'/home/claude/skin/ai/{k}.jpg')[:1040];H,W=im.shape[:2];out=np.zeros((H*2,W*2,3),np.float32);T=208;pd=12
  x=torch.from_numpy(im[...,::-1].copy()).permute(2,0,1)[None].float()/255;x=F.pad(x,(pd,pd,pd,pd),mode='reflect')
  with torch.no_grad():
    for y in range(0,H,T):
      for z in range(0,W,T):
        q=n(x[...,y:y+T+2*pd,z:z+T+2*pd])[...,pd*4:-pd*4,pd*4:-pd*4];q=F.interpolate(q,scale_factor=.5,mode='area')[0].permute(1,2,0).numpy();out[y*2:y*2+q.shape[0],z*2:z*2+q.shape[1]]=q
  cv2.imwrite(f'{k}_2x.png',(out[...,::-1].clip(0,1)*255).round().astype(np.uint8));print(k,time.time()-t0,flush=True)
