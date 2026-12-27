# パーツを1枚にまとめて、ゲーム用の live_名前.bytes（設定＋JPG＋すきとおり具合）にする。アイコンと場の絵も作る
import cv2,numpy as np,struct,sys,os
from build_p import P
from eyes import EYE,I,cl
S=1.5;W,H=1248,1560;G='/home/claude/wappaca/mute-code/unity/Naakore/'
SRC=dict(navy='navy',red='red',purple='purple',green='green',sky='navy',gold='red');SC=dict(navy=1,sky=1,red=.86,gold=.86,purple=1,green=.97)
def ramp(g,st):
  xs=[s[0] for s in st];return np.dstack([np.interp(g,xs,[s[1][c]/255 for s in st]) for c in(2,1,0)])
def recolor(k,n,im):
  f=im[...,:3].astype(np.float32)/255;b,g,r=f[...,0],f[...,1],f[...,2];l=f.mean(2);S_=lambda a,b_,x:np.clip((x-a)/(b_-a),0,1)
  if k=='sky':
    gold=S_(.04,.12,r-b)
    if n in 'KH':o=ramp(l,[(0,(30,58,104)),(.1,(78,134,192)),(.2,(128,186,228)),(.4,(182,222,246)),(.7,(226,244,255)),(1,(255,255,255))]);m=1-gold
    elif n=='B':o=ramp(l,[(0,(10,46,60)),(.1,(24,92,112)),(.25,(58,150,168)),(.5,(150,214,222)),(1,(255,255,255))]);m=S_(.55,.38,l)*(1-gold)
    elif n[0]=='E':h=cv2.cvtColor(f,cv2.COLOR_BGR2HSV);h[...,0]-=38;h[...,2]=np.clip(h[...,2]*1.05,0,1);o=cv2.cvtColor(h,cv2.COLOR_HSV2BGR);m=S_(.05,.15,b-r)
    else:return im
  else:
    red=S_(.24,.36,r-g)
    if n in 'KH':o=ramp(l,[(0,(66,34,10)),(.13,(128,78,24)),(.25,(200,142,52)),(.4,(240,196,104)),(.6,(255,232,168)),(1,(255,252,236))]);m=np.maximum(S_(.10,.2,r-g)*S_(.10,.03,g-b),S_(.3,.12,l))
    elif n=='B':o=ramp(l,[(0,(8,10,22)),(.15,(26,34,66)),(.3,(48,62,112)),(.5,(96,116,170)),(1,(255,255,255))]);m=S_(.06,.16,r-g)*S_(.56,.68,cv2.cvtColor(f,cv2.COLOR_BGR2HSV)[...,1])*S_(.13,.07,g-b)
    elif n[0]=='E':h=cv2.cvtColor(f,cv2.COLOR_BGR2HSV);h[...,0]=np.where(h[...,0]>300,h[...,0]-360,h[...,0])+165;h[...,1]*=.85;o=cv2.cvtColor(h%[[[360,9,9]]],cv2.COLOR_HSV2BGR) if False else cv2.cvtColor(np.dstack([h[...,0]%360,h[...,1],h[...,2]]).astype(np.float32),cv2.COLOR_HSV2BGR);m=S_(.34,.5,r-b)*S_(.55,.75,cv2.cvtColor(f,cv2.COLOR_BGR2HSV)[...,1])
    else:return im
  m=m[...,None];out=im.copy();out[...,:3]=np.clip((f*(1-m)+o*m)*255,0,255).round();return out
ORDER=['K','B','A','E0','E1','W0','W1','L0','L1','M','O','H']
def comp(Z,bg=None,names=('K','B','A','E0','E1','W0','W1','L0','L1','M','H')):
  c=np.zeros((H,W,3),np.float32);a=np.zeros((H,W,1),np.float32)
  for n in names:q=Z[n].astype(np.float32)/255;x=q[...,3:];c=c*(1-x)+q[...,:3]*x;a=a*(1-x)+x
  return np.dstack([c/np.maximum(a,1e-3),a])
FULL={}
for k in sys.argv[1:] or SRC:
  s=SRC[k];mir=k!=s;R=np.load(s+'_parts.npz');Z={n:R[n] for n in R.files}
  if mir:Z={n:recolor(k,n,v) for n,v in Z.items()};Z={n:(v[:,::-1] if n!='O' else v) for n,v in Z.items()}
  fd=np.clip((1039-np.mgrid[0:H,0:W][0]/S)/40.,0,1)
  for n in 'KBH':Z[n]=Z[n].copy();Z[n][...,3]=np.minimum(Z[n][...,3],fd*255).astype(np.uint8)
  FULL[k]=comp(Z);X=lambda x:832-x if mir else x
  items=[]
  for n in ORDER:
    v=Z[n]
    if n=='O':items.append((n,v,0,0));continue
    ys,xs=np.where(v[...,3]>3);y0,y1,x0,x1=max(0,ys.min()-3),min(H,ys.max()+4),max(0,xs.min()-3),min(W,xs.max()+4);items.append((n,v[y0:y1,x0:x1],x0,y0))
  TW=2048;pos={};y=0;x=0;sh=0  # 棚に並べる
  best=None
  from itertools import permutations
  def lay(order,TW):
    sk=np.zeros(TW,int);pos={}  # skyline
    for i in order:
      h,w=items[i][1].shape[:2];w+=4;h+=4;b=None
      for x in range(0,TW-w+1,8):
        y=sk[x:x+w].max()
        if b is None or y<b[0]:b=(y,x)
      pos[i]=(b[1]+2,b[0]+2);sk[b[1]:b[1]+w]=b[0]+h
    return sk.max(),pos
  od=sorted(range(len(items)),key=lambda i:-items[i][1].shape[0]);TW=max(2048,0)
  hh,pos=lay(od,TW);TH=int(np.ceil(hh/64)*64);print(k,TW,TH,{items[i][0]:items[i][1].shape[:2] for i in pos})
  sheet=np.zeros((TH,TW,3),np.uint8);al=np.zeros((TH,TW),np.uint8)
  for i,(x,y) in pos.items():
    v=items[i][1];h,w=v.shape[:2];rgb=v[...,:3].copy();a=v[...,3]
    m=(a>8).astype(np.float32);bl=cv2.GaussianBlur(rgb.astype(np.float32)*m[...,None],(0,0),4)/np.maximum(cv2.GaussianBlur(m,(0,0),4),1e-3)[...,None];rgb=np.where((a>8)[...,None],rgb,bl.clip(0,255)).astype(np.uint8)
    sheet[y:y+h,x:x+w]=rgb;al[y:y+h,x:x+w]=a
  p=P[s];L=[];F=lambda *a:L.append(' '.join(str(round(float(v),4)) if not isinstance(v,str) else v for v in a))
  F('size',832,1040,SC[k],TW,TH);F('rig',X(p['pivot'][0]),p['pivot'][1],X(p['face'][0]),p['face'][1],p['chin'],p['ear'],p['tip'])
  for i,(n,v,x0,y0) in enumerate(items):
    x,y=pos[i];h,w=v.shape[:2];F('part',n,x0/S,y0/S,w/S,h/S,x,y,w,h)
  for i in(0,1):
    e=EYE[s][i];x0=min(e['U'][0][0],e['T'][0][0])-3;x1=max(e['U'][-1][0],e['T'][-1][0])+3;N=20;xs=np.linspace(x0,x1,N)
    rows=[(X(x),float(I(e['U'],x)),float(cl(e,x)),float(cl(e,x,1)),float(I(e['L'],x)),float(I(e['T'],x))-9) for x in xs]
    if mir:rows=rows[::-1]
    F('eye',i,N,*[v for r in rows for v in r])
  mo=p['mouth'];mo=[(X(a),b) for a,b in mo];mo=mo[::-1] if mir else mo;F('mouth',1 if s=='green' else 0,*[v for q in mo for v in q],{'navy':1,'red':1.25,'purple':1,'green':1}[s])
  meta='\n'.join(L).encode();j=cv2.imencode('.jpg',sheet,[1,90,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])[1].tobytes();aa=cv2.imencode('.jpg',al,[1,88])[1].tobytes()
  open(G+f'Data~/live_{k}.bytes','wb').write(struct.pack('<iii',len(meta),len(j),len(aa))+meta+j+aa);print(len(j)//1024,len(aa)//1024)
if len(FULL)==6:
  sk=cv2.imread('/home/claude/l2d/skins_old.png',-1) if os.path.exists('/home/claude/l2d/skins_old.png') else cv2.imread(G+'Resources/Naakore/Art3D/skins.png',-1)
  cv2.imwrite('/home/claude/l2d/skins_old.png',sk);C=sk.shape[0]//4
  th={}
  for k,cell in dict(navy=8,red=9,green=10,purple=11,sky=1,gold=13).items():
    p=P[SRC[k]];cx,cy=p['face'];cx=832-cx if k!=SRC[k] else cx;r=(p['chin']-cy)*1.85;cy-=r*.1;f=FULL[k];M=cv2.warpAffine(f,np.float32([[C/(2*r*S),0,C/2-cx*C/(2*r)],[0,C/(2*r*S),C/2-cy*C/(2*r)]]),(C,C),flags=cv2.INTER_AREA);
    old=sk[2*C:3*C,0:C,3];col=dict(navy=(232,196,170),red=(190,190,240),green=(200,236,196),purple=(240,200,220),sky=(244,220,180),gold=(170,214,244))[k];g=np.linspace(1.04,.82,C)[:,None,None];bg=np.float32(col)*g*np.ones((C,C,1));o=bg*(1-M[...,3:])+M[...,:3]*255*M[...,3:]
    yy,xx=cell//4*C,cell%4*C;mg=int(C*.04);mask=np.zeros((C,C),np.uint8);rr=int(C*.13);cv2.rectangle(mask,(mg+rr,mg),(C-mg-rr,C-mg),255,-1);cv2.rectangle(mask,(mg,mg+rr),(C-mg,C-mg-rr),255,-1)
    for ax in(mg+rr,C-mg-rr):
      for ay in(mg+rr,C-mg-rr):cv2.circle(mask,(ax,ay),rr,255,-1,cv2.LINE_AA)
    sk[yy:yy+C,xx:xx+C]=np.dstack([o.clip(0,255),mask])
  cv2.imwrite(G+'Resources/Naakore/Art3D/skins.png',sk)
  # 場のキャラ（mat_chars 2×2, mat_chars2 2×1。1マス1024）
  def cellimg(k):
    f=FULL[k];q=cv2.resize(f,None,fx=960/1560,fy=960/1560,interpolation=cv2.INTER_AREA);h,w=q.shape[:2];o=np.zeros((1024,1024,4),np.float32);o[50:50+h,(1024-w)//2:(1024-w)//2+w]=q;a=o[...,3];ol=cv2.GaussianBlur(cv2.dilate(a,cv2.getStructuringElement(2,(19,19))),(0,0),3);col=np.float32([70,20,40])/255;ra=np.maximum(a,ol);c=(o[...,:3]*a[...,None]+col*(1-a[...,None]));return np.dstack([c,ra])
  a=np.vstack([np.hstack([cellimg('navy'),cellimg('red')]),np.hstack([cellimg('green'),cellimg('purple')])]);b=np.hstack([cellimg('sky'),cellimg('gold')])
  for n,v in(('mat_chars',a),('mat_chars2',b)):
    cv2.imwrite('/tmp/x.jpg',(v[...,:3]*255).round().clip(0,255).astype(np.uint8),[1,88]);cv2.imwrite('/tmp/xa.jpg',(v[...,3]*255).clip(0,255).astype(np.uint8),[1,85]);os.replace('/tmp/x.jpg',G+f'Data~/{n}.bytes');os.replace('/tmp/xa.jpg',G+f'Data~/{n}_a.bytes')
  bg=np.float32([110,60,50]);cv2.imwrite('/tmp/all.jpg',cv2.resize(np.vstack([np.hstack([bg*(1-FULL[k][...,3:])+FULL[k][...,:3]*255*FULL[k][...,3:] for k in r]) for r in(('navy','red','purple'),('green','sky','gold'))]),None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA))
