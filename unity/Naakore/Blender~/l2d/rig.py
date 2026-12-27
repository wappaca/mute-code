# うごきの式（ゲームのC#と同じ）
import numpy as np,cv2,sys
from build_p import P
S=1.5;W,H=1248,1560
ss=lambda a,b,x:np.clip((x-a)/(b-a),0,1)**2*(3-2*np.clip((x-a)/(b-a),0,1))
def weights(k,x,y):
  p=P[k];cx,cy=p['face'];px,py=p['pivot'];ch,ear,tip=p['chin'],p['ear'],p['tip'];R=(ch-cy)*1.25
  d=np.hypot(x-cx,(y-cy)*.9)/R
  sway=np.clip((y-ear)/(tip-ear),0,1)**1.25                      # 髪のゆれやすさ
  dome=np.clip(1-d*d*.55,0,1)                                      # 顔の丸み
  hw=1-.72*ss(ch-10,ch+(tip-ch)*.85+30,y)                              # 頭についていく強さ
  neck=ss(py+45,ch-25,y)                                              # 首
  return sway,dome,hw,neck
def fields(k,x,y,t,st):
  p=P[k];px,py=p['pivot'];sway,dome,hw,neck=weights(k,x,y)
  br=st.get('br',0);lean=st.get('lean',0)
  up=np.clip((1040-y)/(1040-py),0,1.6)
  bx=lean*up*up*26;by=-br*3.6*ss(1040,py,y)
  # 体：首から上は頭につなぐ
  def head(a,yaw,pit):
    c,s=np.cos(a),np.sin(a);dx,dy=x-px,y-py;return dx*c-dy*s-dx+yaw*7,dx*s+dy*c-dy+pit*5
  a=np.radians(st.get('roll',0));hx,hy=head(a,st.get('yaw',0),st.get('pit',0))
  body=(bx+hx*neck,by+hy*neck)
  B0=bx,by
  face=(bx+hx+st.get('yaw',0)*7*dome,by+hy+st.get('pit',0)*5*dome)
  a2=np.radians(st.get('roll2',st.get('roll',0)));lx,ly=head(a2,st.get('yaw2',0),st.get('pit',0))
  m=ss(0,.7,sway);qx=hx*(1-m)+lx*m;qy=hy*(1-m)+ly*m
  # 長い髪は回転で大きくずれすぎないように
  wd=st.get('wind',1);ph=x*.011+np.sin(y*.006)*.9
  wx=wd*sway*(9*np.sin(t*1.5-sway*2.6+ph)+4.5*np.sin(t*2.7-sway*4.2+ph*2.3)+st.get('push',0))
  wy=wd*sway*2.2*np.sin(t*1.9-sway*2+ph*1.7)
  hair=(bx+qx*hw+wx,by+qy*hw+wy)
  return dict(B=body,A=face,K=hair,H=hair)
if __name__=='__main__':
  o=[]
  for k in sys.argv[2:]:
    Z=np.load(k+'_parts.npz');sc=.5;w,h=int(W*sc),int(H*sc);gx,gy=np.meshgrid(np.arange(w),np.arange(h));x=gx/(S*sc);y=gy/(S*sc)
    im={n:cv2.resize(Z[n],(w,h),interpolation=cv2.INTER_AREA) for n in Z.files if n!='O'}
    for t,st in ((0,{}),(1.1,dict(roll=5,roll2=2,yaw=1.2,pit=-.6,br=1,lean=.5)),(3.0,dict(roll=-5,roll2=-1,yaw=-1.4,pit=.8,lean=-.6,push=8)),):
      f=fields(k,x,y,t,st);c=np.zeros((h,w,3),np.float32)+np.float32([60,34,26])
      for n in ['K','B','A']+(['E0','E1'] if t<2 else ['C0','C1'])+['M','H']:
        dx,dy=f[n if n in f else 'A'];l=cv2.remap(im[n],np.float32(gx-dx*S*sc),np.float32(gy-dy*S*sc),cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT).astype(np.float32);a=l[...,3:]/255;c=c*(1-a)+l[...,:3]*a
      o.append(c)
  n=int(sys.argv[1]);cv2.imwrite('/tmp/rig.jpg',np.vstack([np.hstack(o[i:i+n]) for i in range(0,len(o),n)]))
