# 絵 → うごくパーツ（後ろ髪・体・顔・目・口・前髪）
import cv2,numpy as np,torch,sys,json,os
from eyes import EYE,I,cl
from seg import run,C,poly,D,E,HH
torch.set_num_threads(2);S=1.5;W1=832;W,H=int(W1*S),int(HH*S)
from torch.jit._serialization import load as jl
L=jl('/home/claude/seg/anime-manga-big-lama.pt',map_location='cpu').eval()
def lama(im,m):
  with torch.no_grad():o=L(torch.from_numpy(im[...,::-1].copy()).permute(2,0,1)[None].float(),torch.from_numpy(m.astype(np.float32))[None,None])[0].permute(1,2,0).numpy()[...,::-1]
  return np.where(m[...,None],o,im).astype(np.float32)
JAW=dict(navy=[(340,332),(350,343),(392,358),(425,339),(446,322)],red=[(300,478),(340,510),(385,530),(428,542),(468,522),(502,480),(512,455)],purple=[(332,350),(370,370),(440,373),(462,350),(472,330),(478,310)],green=[(345,381),(380,405),(443,420),(470,405),(492,386),(505,360)])
P={
'navy':dict(eye=[[(322,230),(355,262),(387,243)],[(437,254),(464,292),(498,264)]],mouth=[(383,308),(400,322),(414,314)],mw=1,pivot=(388,385),face=(405,235),tilt=8,chin=358,ear=250,tip=930,lash=(30, 22, 40)),
'red':dict(eye=[[(240,392),(290,424),(326,384)],[(408,331),(460,356),(512,294)]],mouth=[(370,466),(412,474),(442,443)],mw=1,pivot=(455,560),face=(385,330),tilt=-18,chin=542,ear=330,tip=625,lash=(48, 14, 16)),
'purple':dict(eye=[[(286,318),(328,336),(349,294)],[(395,238),(434,262),(464,202)]],mouth=[(397,337),(416,337),(428,319)],mw=1,pivot=(455,395),face=(385,245),tilt=-20,chin=373,ear=280,tip=870,lash=(56, 24, 50)),
'green':dict(eye=[[(308,331),(354,368),(380,322)],[(433,277),(482,326),(514,265)]],mouth=[(404,365),(426,366),(452,352)],mw=1,pivot=(455,430),face=(410,275),tilt=-16,chin=420,ear=320,tip=750,lash=(44, 28, 30))}
K_=lambda r:cv2.getStructuringElement(2,(2*r+1,)*2)
def fill(im,ok,n=7):  # 近くの色でなめらかにうめる
  w=ok.astype(np.float32);pr=[(im*w[...,None],w)]
  for i in range(n):a,b=pr[-1];pr.append((cv2.pyrDown(a),cv2.pyrDown(b)))
  a,b=pr[-1];o=a/np.maximum(b,1e-4)[...,None]
  for a,b in pr[-2::-1]:o=cv2.pyrUp(o,dstsize=(a.shape[1],a.shape[0]));t=np.clip(b*3,0,1)[...,None];o=o*(1-t)+a/np.maximum(b,1e-4)[...,None]*t
  return np.where(ok[...,None],im,o).astype(np.float32)
def bez(p,t):p=np.float32(p);t=np.asarray(t,np.float32)[...,None];return (1-t)**2*p[0]+2*t*(1-t)*p[1]+t*t*p[2]
def stroke(sz,pts,th,col,ss=4):  # 先細りの線
  m=np.zeros((sz[1]*ss,sz[0]*ss),np.uint8);n=len(pts)
  for i in range(n-1):cv2.line(m,tuple(np.int32(pts[i]*ss)),tuple(np.int32(pts[i+1]*ss)),255,max(1,int(th[i]*ss)),cv2.LINE_AA)
  return cv2.resize(m,sz,interpolation=cv2.INTER_AREA)
def ims(k,im,m):cv2.imwrite(f'/tmp/b_{k}_{m}.jpg',im)
for k in sys.argv[1:]:
  im1,lab=run(k);p=P[k];c=C[k];R=cv2.imread(k+'_rgba.png',-1);R=cv2.resize(R,(W,H),interpolation=cv2.INTER_AREA).astype(np.float32)/255;A=R[...,3];rgb=R[...,:3];orig=cv2.resize(cv2.imread(k+'_2x.png'),(W,H),interpolation=cv2.INTER_AREA).astype(np.float32)/255
  up=lambda m:cv2.resize(m.astype(np.float32),(W,H),interpolation=cv2.INTER_CUBIC)>.5
  hair,body,face=[up(cv2.GaussianBlur((lab==i).astype(np.float32),(0,0),.7)) for i in(0,1,2)];B=up(poly(*c['body']));F=up(poly(*c['front']));FC=up(poly(*c['face']));inn=A>.6;q=lambda v:int(v*S)
  jm=np.zeros((HH,W1),np.uint8);cv2.polylines(jm,[np.int32(JAW[k])],False,1,8);jaw=up(jm)&D(FC,3);face|=jaw;body&=~jaw
  X=np.arange(W)/S;Yg=np.mgrid[0:H,0:W][0]/S;g0=orig.mean(2);tight=np.zeros((H,W),bool);LS=[];EB=[];UPS=[];band=np.zeros((H,W),bool);tips=np.zeros((H,W),bool)
  for e in EYE[k]:
    u,tp,lo=I(e['U'],X),I(e['T'],X),I(e['L'],X);x0,x1=min(e['U'][0][0],e['T'][0][0]),max(e['U'][-1][0],e['T'][-1][0]);inx=(X>=x0-1.5)&(X<=x1+1.5)
    up_=np.clip((u+1.6-Yg)*1.2,0,1)*np.clip((Yg-(tp-7))*.6,0,1)*inx;UPS.append(np.clip((u+1.6-Yg)*1.2,0,1)*np.clip((Yg-(tp-19))*.3,0,1)*inx);band|=(Yg>tp-18)&(Yg<u+1)&(X>=e['U'][0][0]-1)&(X<=e['U'][-1][0]+1);hi,lw=(.62,.34) if k!='navy' else (.56,.30)
    if k=='red':g_=orig[...,2]*.75+.02;hi,lw=.52,.30
    else:g_=g0
    la=np.clip((hi-g_)/(hi-lw),0,1)*up_;n,l,st,_=cv2.connectedComponentsWithStats((la>.3).astype(np.uint8));la*=D(l==1+np.argmax(st[1:,4]),2);LS.append(la.astype(np.float32))
    xi=(X>=e['U'][0][0])&(X<=e['L'][-1][0]);eb=np.clip((Yg-u+1.2)*1.2,0,1)*np.clip((lo+.6-Yg)*1.2,0,1)*xi;EB.append(eb.astype(np.float32))
    cx0,cx1=e['U'][0][0],e['U'][-1][0];r=(eb>.1)|(la>.12);mid=(X>=cx0-1)&(X<=cx1+1);tight|=r&mid;tips|=(la>.12)&~mid
  EYo=up(poly(*c['eyes']));hl0=hair|(EYo&~tight&((orig[...,2]-orig[...,1]>.32) if k=='red' else (g0<.42) if k=='navy' else (orig[...,0]-orig[...,1]>.12)&(orig[...,0]>orig[...,2]) if k=='purple' else (orig[...,1]-orig[...,2]>.05)))
  hair=(hl0|tips)&~tight&~jaw;face=(face|EYo|tight)&~hair
  op=cv2.morphologyEx(hair.astype(np.uint8),cv2.MORPH_OPEN,K_(3 if k!='navy' else 2))>0;thin=hair&band&~D(op,2)&FC
  n,l,st,_=cv2.connectedComponentsWithStats((hair&~thin).astype(np.uint8));sm=np.isin(l,[i for i in range(1,n) if st[i,4]<700])&FC;face|=thin|sm;hair&=~(thin|sm)
  hair&=~face&~body
  soft=lambda m,r=.9:cv2.GaussianBlur(m.astype(np.float32),(0,0),r)
  A=np.where(hair,np.clip((A-.16)/.68,0,1),A);y_,x_=np.mgrid[0:H,0:W]/S
  if k=='green':A=np.clip((A-.42)/.5,0,1);A=np.where((x_<78)&(y_>637),0,A)
  if k=='purple':A=np.where(up(poly([(0,880),(105,880),(110,930),(50,950),(12,985),(0,1005)])),0,A)
  n=22.;A=A*np.clip(np.minimum(x_,W1-1-x_)/n,0,1)*np.clip((HH-1-y_)/40.,0,1)
  if k=='navy':
    y_,x_=np.mgrid[0:H,0:W]/S;acc=(x_>150)&(x_<310)&(y_<365)&(y_>60);gg=cv2.GaussianBlur(rgb.mean(2),(0,0),.8);bl_=rgb[...,0]-rgb[...,2];A=np.where(hair&~acc&(bl_<.2),A*(1-np.clip((gg-.40)/.15,0,1)),A);A=np.where(up(poly([(180,850),(216,800),(300,900),(300,1040),(80,1040)])),np.where(body,1,A),A)
    n,l,st,_=cv2.connectedComponentsWithStats((A>.2).astype(np.uint8));A=A*(D(l==1+np.argmax(st[1:,4]),2))
    inn=A>.6
  if k=='purple':
    A=np.where(hair&(y_>300)&~((x_<235)&(y_<445))&~((x_>305)&(x_<352)&(y_<435))&~((x_>500)&(x_<545)&(y_<345)),A*np.clip((rgb[...,0]-rgb[...,1]-.07)/.09+np.clip((.72-rgb.mean(2))*9,0,1),0,1),A)
  # 体
  fn=k+'_bl.npy';bimg=np.load(fn) if os.path.exists(fn) else lama(orig,~E(body,2));np.save(fn,bimg);bext=body|(B&D(hair&F|face|(FC&~B),q(6)))|(D(B,q(34))&FC);bext|=B&D(hair&F,q(4))&F;ba=soft(bext)*np.where(E(B,3)&D(hair&F|face,q(6))|FC,1,A);bcol=np.where((E(body,2)|((body)&~D(hair|face,2)))[...,None],rgb,bimg)
  # 後ろ髪
  hs=hair&(A>.02);kimg=fill(rgb,E(hair,3)&(A>.95))*np.float32(.86);kext=D(E(hs&inn,2),q(20))&(body|face|D(body|face,3));kext&=inn;ka=np.maximum(np.where(hair,A,0),soft(kext));ka=np.where(hair&~D(body|face,2),A,ka);kcol=np.where((hair&~D(body|face,3))[...,None],rgb,kimg)
  # 顔（目と口を消す）
  EY=tight|(band&~D(hair,1));mb=bez(p['mouth'],np.linspace(0,1,12));mm=np.zeros((HH,W1),np.uint8);cv2.polylines(mm,[np.int32(mb)],False,1,14)
  if k=='green':mm=poly([(398,344),(458,344),(460,372),(440,394),(412,392),(398,372)]).astype(np.uint8)
  MO=up(mm);ok=E(face,4)&~D(EY,9)&~D(MO,4)&~D(hair,3);br=orig.mean(2);ok&=br>cv2.GaussianBlur(np.where(ok,br,0),(0,0),12)/np.maximum(cv2.GaussianBlur(ok.astype(np.float32),(0,0),12),1e-3)*.9;sk=fill(orig,ok);hin=hair&E(FC,q(5))&~jaw;keep=face&~D(EY,6)&~D(MO,3)&~D(hin,5);t_=(1-soft(~keep&D(EY,7)|D(MO,5)&~keep|D(hin,5),1.2))[...,None]*keep[...,None];sk=orig*t_+sk*(1-t_);fext=face|(FC&D(hair,3)&FC);fa=soft(fext)
  # 前髪
  reg=soft(D(FC,q(26))|D(F,4),6);ha=soft(hair,.8)*A*reg;mt=lambda lo_,hi_:np.clip((np.abs(orig-sk).max(2)-lo_)/(hi_-lo_),0,1);hcol=np.where(E(hair,2)[...,None],rgb,rgb)
  # 髪のふちの色もれを内側の色でうめる
  w=(E(hair,2)&(A>.8)).astype(np.float32);bl=lambda x:cv2.GaussianBlur(x,(0,0),2.2);fl_=bl(rgb*w[...,None])/np.maximum(bl(w),1e-3)[...,None];edge=hair&~E(hair,2)&D(face|body,3)&(bl(w)>.02);hcol=np.where(edge[...,None],rgb*.4+fl_*.6,rgb);hcol=np.where((~hair&(bl(w)>.02))[...,None],fl_,hcol)
  if tips.any():
    q_=fill(rgb,E(hair&~D(tips,2),1));t1=soft(D(tips,2)&hair,1)[...,None];hcol=hcol*(1-t1)+q_*t1;kcol=kcol*(1-t1)+q_*t1
  zone=D(hin,6)&~E(hair,3)&FC&~D(tight,2)&~D(MO,4)&~jaw;am=np.maximum(mt(.035,.15),0);am=np.where(E(hair,1),1,am)
  zs=soft(zone,1.)[...,None];un=np.clip((orig-(1-am[...,None])*sk)/np.maximum(am,.12)[...,None],0,1);hz=np.where(zone,am,ha);cz=np.where((zone&(am>.02))[...,None],un,hcol);ha=np.where(zone,am,ha);hcol=cz
  hb=soft(D(hair,2),1.)
  CORE=[]
  for i in(0,1):
    am=mt(.05,.22)*UPS[i]*(1-hb);CORE.append(LS[i]*(LS[i]>.5)*np.clip((LS[i]-.45)*3,0,1));LS[i]=np.maximum(am,LS[i])
  parts={'K':(kcol,ka),'B':(bcol,ba),'A':(sk,fa),'H':(hcol,ha)}
  # 目
  for i in(0,1):
    a_=LS[i];lc=np.clip((orig-(1-a_[...,None])*sk)/np.maximum(a_,.15)[...,None],0,1);w_=(a_>.6).astype(np.float32);q_=cv2.GaussianBlur(orig*w_[...,None],(0,0),2)/np.maximum(cv2.GaussianBlur(w_,(0,0),2),1e-3)[...,None];lc=np.where((a_>.03)[...,None],lc,q_);parts[f'E{i}']=(orig,EB[i]);parts[f'L{i}']=(lc,soft(CORE[i],.45));co=CORE[i];parts[f'W{i}']=(lc,np.where(D(co>.02,1),a_,a_))
  parts['M']=(orig,soft(D(MO,3),2.))
  # ひらいた口（横80×縦60の箱に描いて、ゲームで曲げる）
  bw,bh=120,96;big=np.zeros((bh*4,bw*4,3),np.float32)+np.float32([.20,.13,.42]);al=np.zeros((bh*4,bw*4),np.uint8);xs=np.linspace(0,1,60);top=np.stack([xs*bw*4*.94+bw*4*.03,np.full(60,10*4.)],1);bot=np.stack([top[::-1,0],10*4+(bh-16)*4*np.sin(np.pi*xs)**.62],1);pg=np.int32(np.vstack([top,bot]));cv2.fillPoly(al,[pg],255)
  tg=np.zeros_like(al);cv2.ellipse(tg,(bw*2,int(bh*3.6)),(int(bw*1.45),int(bh*1.55)),0,0,360,255,-1);tg=cv2.GaussianBlur(tg,(0,0),4)[...,None]/255.;big=big*(1-tg)+np.float32([.52,.50,.95])*tg
  te=np.zeros_like(al);cv2.fillPoly(te,[np.int32([(bw*.16*4,0),(bw*.84*4,0),(bw*.78*4,20*4),(bw*.22*4,20*4)])],255);te=cv2.GaussianBlur(te,(0,0),3)[...,None]/255.;big=big*(1-te)+np.float32([.96,.96,1])*te
  ol=np.zeros_like(al);cv2.polylines(ol,[pg],True,255,14,cv2.LINE_AA);o_=ol[...,None]/255.;big=big*(1-o_)+np.float32([.16,.12,.36])*o_;al=np.maximum(al,ol)
  parts['O']=(cv2.resize(big,(bw,bh),interpolation=cv2.INTER_AREA),cv2.resize(al,(bw,bh),interpolation=cv2.INTER_AREA)/255.)
  np.savez(k+'_parts.npz',**{n:np.dstack([np.clip(a,0,1)*255,np.clip(b,0,1)*255]).round().astype(np.uint8) for n,(a,b) in parts.items()})
  print(k,flush=True)
