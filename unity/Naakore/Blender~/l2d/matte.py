import cv2,numpy as np,sys
from pymatting import estimate_alpha_cf,estimate_foreground_ml
A='/home/claude/skin/ai/'
def poly(sh,ps):
  m=np.zeros(sh,np.uint8)
  for p in ps:cv2.fillPoly(m,[np.int32(p)],1)
  return m>0
HH=1040
for k in sys.argv[1:]:
  im=cv2.imread(A+k+'.jpg')[:HH].astype(np.float32)/255;a=cv2.imread(A+k+'_cut.png',-1)[:HH,:,3].astype(np.float32)/255
  g=im.mean(2);hsv=cv2.cvtColor(im,cv2.COLOR_BGR2HSV);sat=hsv[...,1];sh=g.shape
  E=lambda m,r:cv2.erode(m.astype(np.uint8),cv2.getStructuringElement(2,(2*r+1,)*2))>0;Dl=lambda m,r:cv2.dilate(m.astype(np.uint8),cv2.getStructuringElement(2,(2*r+1,)*2))>0
  c=a>.5;fg=E(a>.95,7);bg=~Dl(a>.05,9)
  if k=='navy':
    zone=poly(sh,[[(575,170),(832,170),(832,1040),(690,1040),(600,640),(560,420)],[(0,0),(225,0),(215,60),(182,130),(150,190),(205,250),(228,300),(212,395),(110,480),(62,570),(68,700),(150,790),(212,800),(150,1040),(0,1040)],[(300,0),(600,0),(620,300),(560,200),(480,20),(300,40)]])&~poly(sh,[[(480,380),(560,400),(620,640),(680,880),(680,960),(560,960),(480,600)]])
    fg=np.where(zone,(g<.24)&(a>.3),fg);bg=np.where(zone,bg|((g>.62)&~Dl(poly(sh,[[(90,520),(200,480),(235,760),(130,800),(60,700)]]),3)),bg)
    shelf=poly(sh,[[(0,380),(110,480),(62,570),(68,700),(150,790),(205,805),(140,1040),(0,1040)]]);bg|=shelf&((im[...,0]-im[...,2]<.03)|(g>.42));fg&=~(shelf&(im[...,0]-im[...,2]<.03))
    # 左のそでは体
    s=poly(sh,[[(100,500),(160,480),(230,560),(230,720),(150,785),(72,700)]]);fg|=s&(a>.9);bg&=~s
  if k=='red':
    zone=poly(sh,[[(0,0),(832,0),(832,600),(740,560),(640,560),(520,560),(400,560),(300,600),(60,700),(0,800)]])&~poly(sh,[[(330,20),(560,80),(620,300),(560,560),(330,560),(200,440),(140,200)]])
    cut=poly(sh,[[(0,0),(262,0),(205,40),(160,110),(138,170),(124,240),(126,330),(128,420),(112,470),(122,540),(160,600),(150,640),(60,760),(0,800)]]);bg|=cut
    red=(im[...,2]-im[...,0]);fg=np.where(zone,(red>.36)&(g<.42)&(a>.4)&E(a>.3,2)&~cut,fg);bg=np.where(zone,bg|((g>.72)&(sat<.35)),bg)
  if k=='purple':
    zone=~poly(sh,[[(200,60),(480,60),(540,300),(620,560),(700,700),(760,900),(832,1040),(120,1040),(260,760),(260,420),(160,200)]]);b_=im[...,0]-im[...,1]
    fg=np.where(zone,(b_>.27)&(a>.6)&E(a>.5,3),fg);bg=np.where(zone,bg|((a<.75)&(g>.80)),bg)
  if k=='green':
    zone=~poly(sh,[[(300,60),(500,60),(600,300),(620,1040),(250,1040),(250,700),(300,300)]]);fg=np.where(zone,E(a>.95,4),fg)
  tri=np.full(sh,.5);tri[fg]=1;tri[bg]=0;tri[fg&bg]=.5
  al=estimate_alpha_cf(im[...,::-1].astype(np.float64),tri,laplacian_kwargs=dict(epsilon=1e-6));al=np.clip((al-.06)/.86,0,1)
  if k=='navy':
    z2=zone&~poly(sh,[[(170,50),(310,50),(310,370),(190,370)]])&~s;gg=cv2.GaussianBlur(g,(0,0),.8);al=np.where(z2,al*(1-np.clip((gg-.34)/.2,0,1)),al)
  if k=='red':al=np.where(cut,0,al);al=cv2.GaussianBlur(al.astype(np.float32),(0,0),.6).astype(np.float64)
  # 本体から離れた切れはしを消す
  n,lab,st,_=cv2.connectedComponentsWithStats((al>.15).astype(np.uint8));m=lab==1+np.argmax(st[1:,4]);al=al*Dl(m,3)
  big=cv2.imread(k+'_2x.png').astype(np.float32)/255;A2=cv2.resize(al.astype(np.float32),(1664,HH*2),interpolation=cv2.INTER_CUBIC).clip(0,1)
  gf=cv2.cvtColor(big,cv2.COLOR_BGR2GRAY);r=9;eps=2e-4;B=lambda x:cv2.boxFilter(x,-1,(r,r));mI,mP=B(gf),B(A2);cv=B(gf*A2)-mI*mP;v=B(gf*gf)-mI*mI;q=cv/(v+eps);A3=(B(q)*gf+B(mP-q*mI)).clip(0,1);A3=np.where((A2>.985)|(A2<.015),A2,A3)
  F=estimate_foreground_ml(big[...,::-1].astype(np.float64),A3.astype(np.float64))[...,::-1].astype(np.float32);F=np.where(A3[...,None]>.985,big,F)
  cv2.imwrite(k+'_rgba.png',np.dstack([F.clip(0,1)*255,A3*255]).round().astype(np.uint8));np.save(k+'_tri.npy',tri);print(k,flush=True)
  o=[]
  for bgc in ((.25,.12,.10),(.95,.95,.95)):o.append(F*A3[...,None]+np.float32(bgc)*(1-A3[...,None]))
  cv2.imwrite(f'/tmp/mt_{k}.jpg',(cv2.resize(np.hstack(o),None,fx=.57,fy=.57,interpolation=cv2.INTER_AREA)*255).clip(0,255))
