# VRoid の CC0 モデルを読み、大人の体型・髪・衣装に組みかえて、1枚の絵と1つの骨組みにまとめる
import json,struct,io,numpy as np,cv2
SRC='/home/claude/madjin/vrm-samples/vroid/beta/'
CT={5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'};NC=dict(SCALAR=1,VEC2=2,VEC3=3,VEC4=4,MAT4=16)
class Vrm:
  def __init__(s,n):
    b=open(SRC+n+'.vrm','rb').read();l=struct.unpack('<I',b[12:16])[0];s.j=json.loads(b[20:20+l]);s.b=b[20+l+8:];s.N=s.j['nodes'];s.name=n
    s.par={c:i for i,x in enumerate(s.N) for c in x.get('children',[])};s.W={}
    for i in range(len(s.N)):s.pos(i)
  def pos(s,i):
    if i not in s.W:
      t=np.array(s.N[i].get('translation',[0,0,0]),float);r=s.N[i].get('rotation',[0,0,0,1]);assert abs(r[3])>.9999,(s.name,s.N[i]['name'],r)
      s.W[i]=t+(s.pos(s.par[i]) if i in s.par else 0)
    return s.W[i]
  def acc(s,k):
    a=s.j['accessors'][k];v=s.j['bufferViews'][a['bufferView']];t=np.dtype(CT[a['componentType']]);n=NC[a['type']];o=v.get('byteOffset',0)+a.get('byteOffset',0);st=v.get('byteStride',0)
    if st and st!=t.itemsize*n:return np.array([np.frombuffer(s.b,t,n,o+i*st) for i in range(a['count'])])
    return np.frombuffer(s.b,t,a['count']*n,o).reshape(-1,n)
  def img(s,k):
    v=s.j['bufferViews'][s.j['images'][k]['bufferView']];o=v.get('byteOffset',0);im=cv2.imdecode(np.frombuffer(s.b[o:o+v['byteLength']],'u1'),-1)
    if im.shape[2]==3:im=np.dstack([im,np.full(im.shape[:2],255,'u1')])
    return im
  def prims(s,want):
    out=[]
    for ni,nd in enumerate(s.N):
      if 'mesh' not in nd:continue
      sk=s.j['skins'][nd['skin']]['joints'] if 'skin' in nd else None
      for p in s.j['meshes'][nd['mesh']]['primitives']:
        m=s.j['materials'][p['material']];key=next((w for w in want if w in m['name']),None)
        if not key:continue
        A=p['attributes'];ix=s.acc(p['indices']).ravel().astype(int);u,inv=np.unique(ix,return_inverse=True)
        d=dict(key=key,mat=m['name'],tri=inv.reshape(-1,3),P=s.acc(A['POSITION'])[u].astype(float),N=s.acc(A['NORMAL'])[u].astype(float),UV=s.acc(A['TEXCOORD_0'])[u].astype(float),src=s.j['textures'][m['pbrMetallicRoughness']['baseColorTexture']['index']]['source'])
        J=s.acc(A['JOINTS_0'])[u].astype(int);d['J']=np.array(sk)[J];d['Wt']=s.acc(A['WEIGHTS_0'])[u].astype(float)
        if 'targets' in p:d['T']={k:s.acc(p['targets'][k]['POSITION'])[u].astype(float) for k in MORPH.values()}
        out.append(d)
    return out
MORPH=dict(blink=12,angry=0,fun=1,joy=2,sorrow=3,a=29)
FACE=['FaceMouth','EyeWhite','FaceEyeline','FaceEyelash','FaceBrow','EyeIris','EyeHighlight','Face_00_SKIN'];BODY=['Body_00_SKIN','Tops_01','Shoes_01','HairBack']
hx=lambda h:np.array([int(h[i:i+2],16) for i in(4,2,0)],np.float32)
def lum(im):return (im[...,:3].astype(np.float32)@np.float32([.114,.587,.299]))/255
def ramp(l,cols):# 明るさ→色（暗い, 中, 明るい）
  l=np.clip(l,0,1)[...,None];a,b,c=[hx(x) for x in cols];return np.where(l<.5,a+(b-a)*l*2,b+(c-b)*(l*2-1))
def hairtex(im,cols,tip=None,streak=None):
  l=lum(im);lo,hi=np.percentile(l[im[...,3]>100],[3,97]);l=np.clip((l-lo)/max(hi-lo,.05),0,1);o=ramp(l*.85+.08,cols);h,w=l.shape
  if tip:
    t=np.clip((np.linspace(0,1,h)-.55)/.4,0,1)[:,None,None];o=o*(1-t)+ramp(l*.85+.1,tip)*t
  # ツヤ
  y=np.linspace(0,1,h)[:,None];rng=np.random.default_rng(3);j=cv2.GaussianBlur(rng.random((1,w)).astype(np.float32),(0,0),w/90)[0];j=(j-j.min())/(j.max()-j.min());g=np.exp(-((y-.30-j[None]*.05)/.045)**2)*np.clip(j*2-.5,0,1)[None]*.55;o=o*(1-g[...,None])+hx(cols[2])*.25*g[...,None]+np.float32([255,255,255])*.75*g[...,None]
  return np.dstack([o,im[...,3]]).clip(0,255).astype(np.uint8)
def hsv(im):return cv2.cvtColor(im[...,:3],cv2.COLOR_BGR2HSV).astype(np.float32)
def dressV(im,main,sub):# Victoria のドレス：ピンクと生成りを塗りかえ、白と金は残す
  H=hsv(im);h,s,v=H[...,0],H[...,1]/255,H[...,2]/255;f=im[...,:3].astype(np.float32);l=lum(im)
  gold=((h>10)&(h<26)&(s>.55));pk=np.clip((s-.06)/.14,0,1)*((h>140)|(h<4));cr=np.clip((s-.045)/.05,0,1)*((h>=4)&(h<=30))*(~gold)
  a=ramp(np.clip((l-.45)/.55,0,1),main);b=ramp(np.clip((l-.5)/.5,0,1),sub);o=f*(1-pk[...,None])+b*pk[...,None];o=o*(1-cr[...,None])+a*cr[...,None]
  return np.dstack([o,im[...,3]]).clip(0,255).astype(np.uint8)
def dressD(im,cols,pat):# Darkness のドレス：青→指定の色、赤い模様→金
  H=hsv(im);h,s=H[...,0],H[...,1]/255;l=lum(im);red=np.clip((s-.35)/.2,0,1)*((h>165)|(h<8));red=cv2.GaussianBlur(red.astype(np.float32),(0,0),.8)[...,None]
  o=ramp(np.clip(l*1.5+.1,0,1),cols);o=o*(1-red)+(hx(pat)*(.55+.6*np.clip(l*2,0,1)[...,None]))*red;return np.dstack([o,im[...,3]]).clip(0,255).astype(np.uint8)
def tint(im,cols):l=lum(im);return np.dstack([ramp(l,cols),im[...,3]]).clip(0,255).astype(np.uint8)
def eyes(im,c1,c2):
  a=im[...,3]>40;ys,xs=np.where(a);y0,y1=ys.min(),ys.max();l=lum(im);t=np.clip((np.arange(im.shape[0])-y0)/(y1-y0),0,1)[:,None,None]
  base=hx(c1)*(1-t)+hx(c2)*t;o=base*(.35+1.0*np.clip(l*1.5,0,1))[...,None];return np.dstack([o,im[...,3]]).clip(0,255).astype(np.uint8)
CH=dict(
 navy=dict(hair='Sendagaya_Shino',hc=('0a0c1c','1a2146','4c62ae'),tip=('142468','2748b0','7fa6ff'),eye=('2c2f86','8fa0ff'),dress=lambda V,D,I:dressV(V,('10183e','22306c','4a60b0'),('16204e','2a3b86','6f8ae0')),shoe=('0c1024','232d5c','6a7cc0'),tights=('15151f','23232f','44445a'),lip=0),
 red=dict(hair='Sendagaya_Shibu',hc=('4a0a14','a81c2c','ff8a80'),tip=None,eye=('a04a10','ffd24a'),dress=lambda V,D,I:dressD(D,('2a0610','8f1626','d8404a'),'ffc95a'),shoe=('180608','5c1018','c8404a'),tights=('161214','241c20','4c4046'),lip=1),
 green=dict(hair='Victoria_Rubin',hc=('4aa58c','8fe0c4','f0fff4'),tip=None,eye=('0f7a58','a8ffd0'),dress=lambda V,D,I:I,shoe=('3a2a20','7a5638','c89a6c'),tights=('d8d2d8','f2eef4','ffffff'),lip=0),
 purple=dict(hair='Sendagaya_Shino',hc=('4f3a86','9a7ad8','efe0ff'),tip=('6a4ab0','b894f0','fff0ff'),eye=('5a2fa8','d8a8ff'),dress=lambda V,D,I:dressV(V,('4a2f8a','7a55c8','b89af0'),('5a3a9c','9a78dc','e0ccff')),shoe=('3a2470','7a55c8','d0b8ff'),tights=('d4cee4','ece8f6','ffffff'),lip=1),
 sky=dict(hair='Victoria_Rubin',hc=('4a86b8','9fd4f4','f4fcff'),tip=('2a62b0','5aa4ea','d0f0ff'),eye=('1f5fb8','9fe8ff'),dress=lambda V,D,I:dressD(D,('2c5c9c','86bcec','eef8ff'),'fdfdff'),shoe=('1c3a68','4a7cc0','c8e4ff'),tights=('20283c','2f3a54','56658a'),lip=1),
 gold=dict(hair='Vita',hc=('8a5a1c','e0ac4c','fff2c0'),tip=None,eye=('a03a2a','ffb05a'),dress=lambda V,D,I:dressV(V,('0e0c12','24202c','5a5266'),('5a3a10','c08a2c','ffe08a')),shoe=('120e10','2c262e','c89a4a'),tights=('121014','1e1a20','463e48'),lip=1))
SIZE=dict(Tops_01=(512,512),Face_00_SKIN=(384,384),Body_00_SKIN=(320,320),HairBack=(192,192),Shoes_01=(128,128),EyeWhite=(128,64),EyeIris=(256,112),EyeHighlight=(160,64),FaceEyeline=(256,64),FaceEyelash=(256,64),FaceBrow=(192,48),FaceMouth=(128,128))
A=2048;K=2
ALPHA=['FaceEyeline','FaceEyelash','FaceBrow','EyeHighlight','EyeIris']
def pack(items):# 高さ順に棚へ
  x=y=h=0;pos={}
  for k,(w,hh) in sorted(items.items(),key=lambda e:(-e[1][1],-e[1][0])):
    w*=K;hh*=K
    if x+w>A:x=0;y+=h;h=0
    pos[k]=(x,y,w,hh);x+=w;h=max(h,hh)
  assert y+h<=A,(y+h);return pos
V={n:Vrm(n) for n in('Darkness_Shibu','Sendagaya_Shino','Victoria_Rubin','Vivi','Sendagaya_Shibu','Vita')};D=V['Darkness_Shibu']
name=lambda v,i:v.N[i]['name'];node=lambda v,n:next(i for i,x in enumerate(v.N) if x['name']==n)
hipY=D.W[node(D,'J_Bip_L_UpperLeg')][1];neck=D.W[node(D,'J_Bip_C_Neck')];headP=D.W[node(D,'J_Bip_C_Head')]
LEG,TOR,HEADS=1.15,1.05,np.array([.90,.93,.90])
def adult(P,hw):# 脚を伸ばし、胴を少し伸ばし、頭を小さく。hw=頭の重み
  P=P.copy();y=P[:,1];g=lambda y:np.where(y<hipY,y*LEG,hipY*LEG+(y-hipY)*TOR);q=P.copy();q[:,1]=g(y)
  hb=headP.copy();hb[1]=g(headP[1]);r=(P-headP)*HEADS+hb;return q*(1-hw[:,None])+r*hw[:,None]
def build(c):
  C=CH[c];hv=V[C['hair']];pr=D.prims(FACE+BODY);hp=hv.prims(['_Hair_00_HAIR'])
  off=headP-hv.W[node(hv,'J_Bip_C_Head')]
  if c=='gold':# 頭の飾り（耳）は使わない
    k1=max(p['src'] for p in hp);hp=[p for p in hp if p['src']!=k1]
  for p in hp:p['P']=p['P']+off
  # ---- 絵
  tex={}
  def dim(k):return next(p['src'] for p in pr if p['key']==k)
  vv,vi=V['Victoria_Rubin'],V['Vivi'];tops=lambda v:v.img(next(i for i,m in enumerate(v.j['images']) if 'Onepiece_01' in m['name']));byname=lambda v,n:v.img(next(i for i,m in enumerate(v.j['images']) if m['name']==n))
  tex['Tops_01']=C['dress'](tops(vv),tops(D),tops(vi));tex['Shoes_01']=tint(D.img(dim('Shoes_01')),C['shoe'])
  b=D.img(dim('Body_00_SKIN'));f=byname(vv,'F00_000_Face_00');bs=hsv(b);dark=(lum(b)<.62)
  skin=b.copy();s2=b[...,:3].astype(np.float32);sk=s2*np.float32([.97,1.0,1.03])+np.float32([-8,0,4]);tl=np.clip((lum(b)-.05)/.35,0,1);tt=ramp(tl*.6+.25,C['tights']);m=cv2.GaussianBlur(dark.astype(np.float32),(0,0),1.2)[...,None];skin[...,:3]=(sk*(1-m)+tt*m).clip(0,255);tex['Body_00_SKIN']=skin
  # 顔：ほおの赤みを弱めて大人っぽく
  df=D.img(dim('Face_00_SKIN'))[...,:3].astype(np.float32);vf=cv2.resize(f[...,:3],(df.shape[1],df.shape[0])).astype(np.float32);ff=df*.62+vf*.38;ff=ff*np.float32([.985,1.0,1.02]);
  if C['lip']:
    h,w=ff.shape[:2];yy,xx=np.mgrid[0:h,0:w]/float(h);q=np.exp(-(((xx-.5)/.055)**2+((yy-.752)/.018)**2)**1.5)[...,None]*.45;ff=ff*(1-q)+hx('d8485e')*q
  tex['Face_00_SKIN']=np.dstack([ff.clip(0,255),np.full(ff.shape[:2],255)]).astype(np.uint8)
  tex['HairBack']=hairtex(D.img(dim('HairBack')),C['hc'])
  tex['EyeWhite']=byname(vv,'F00_000_EyeWhite_00');tex['EyeIris']=eyes(byname(vv,'F00_000_EyeIris_00'),*C['eye']);tex['EyeHighlight']=byname(vv,'F00_000_EyeHighlight_00');tex['EyeHighlight'][...,:3]=255
  dk=lambda im,k:np.dstack([np.tile(hx(k),(im.shape[0],im.shape[1],1))*(.55+.5*lum(im)[...,None]),im[...,3]]).clip(0,255).astype(np.uint8)
  tex['FaceEyeline']=dk(D.img(dim('FaceEyeline')),'2a1a2c');tex['FaceEyelash']=dk(D.img(dim('FaceEyelash')),'2a1a2c');tex['FaceBrow']=dk(D.img(dim('FaceBrow')),C['hc'][1]);tex['FaceMouth']=byname(vv,'F00_000_FaceMouth_00')
  hk=sorted({p['src'] for p in hp});size=dict(SIZE)
  for n,k in enumerate(hk):
    im=hv.img(k);tex[f'H{k}']=hairtex(im,C['hc'],C['tip'] if n==0 else None) if n==0 or c in('navy','purple') and False else (tint(im,('b07a20','ffcf5a','fff4c8')) if n>0 else im);size[f'H{k}']=(128,256) if n==0 else (64,128)
  if c=='gold':
    for k in hk:tex[f'H{k}']=hairtex(hv.img(k),C['hc'])
  if c in('green','sky'):
    for n,k in enumerate(hk):tex[f'H{k}']=hairtex(hv.img(k),C['hc']) if n<2 else tint(hv.img(k),('9a78d0','d8c0f4','ffffff') if c=='green' else ('8a94a8','dfe6f2','ffffff'))
  for p in hp:p['key']=f"H{p['src']}"
  allp=pr+hp;pos=pack(size);atlas=np.zeros((A,A,4),np.uint8)
  # UVの使っている範囲だけ切り出す
  box={}
  for k in size:
    U=np.vstack([p['UV'] for p in allp if p['key']==k]);u0,v0=np.floor(U.min(0)*128)/128,None
    lo=np.maximum(U.min(0)-.012,0);hi=np.minimum(U.max(0)+.012,1) if U.max()<=1.001 else U.max(0);box[k]=(lo,hi)
    im=tex[k];h,w=im.shape[:2];x0,y0,x1,y1=int(lo[0]*w),int(lo[1]*h),int(np.ceil(hi[0]*w)),int(np.ceil(hi[1]*h))
    if hi.max()>1.001:im=np.tile(im,(int(np.ceil(hi[1])),int(np.ceil(hi[0])),1))
    cr=im[y0:y1,x0:x1].astype(np.float32);al=cr[...,3:]/255
    # 透明な所の色を広げておく（ふちが黒くならない）
    B=cv2.GaussianBlur(cr[...,:3]*al,(0,0),6);bw=cv2.GaussianBlur(al,(0,0),6)[...,None];fill=B/np.maximum(bw,1e-3);cc=np.where(al>.03,cr[...,:3],np.where(bw>1e-3,fill,cr[...,:3].mean((0,1))))
    if k in('Tops_01','Body_00_SKIN') :pass
    X,Y,wd,hh=pos[k];atlas[Y:Y+hh,X:X+wd]=cv2.resize(np.dstack([cc,cr[...,3]]),(wd,hh),interpolation=cv2.INTER_AREA if wd<cr.shape[1] else cv2.INTER_CUBIC).clip(0,255).astype(np.uint8);box[k]=(np.array([x0/w,y0/h]),np.array([x1/w,y1/h]))
  # ---- 骨：使う物だけ
  bones=[];idx={}
  keep=lambda n:not n.endswith('_end') and n not in('Face','Body','Hairs','Hair001','secondary') and 'Bust' not in n and 'FaceEye' not in n and 'Toe' not in n
  def add(v,i,tag):
    n=name(v,i);k=(n if n.startswith('J_') or n=='Root' else tag+n)
    if k in idx:return idx[k]
    if not keep(n):return add(v,v.par[i],tag)
    pi=add(v,v.par[i],tag) if i in v.par else -1
    idx[k]=len(bones);bones.append([k,pi,(v.W[i]+(off if v is hv and v is not D and not n.startswith('J_') else 0))]);return idx[k]
  for i in range(len(D.N)):
    if name(D,i).startswith('J_') and keep(name(D,i)):add(D,i,'')
  Pn=[];Nn=[];Un=[];Jn=[];Wn=[];tri=[[],[]];T={k:[] for k in MORPH};o=0;grp=[]
  for p in allp:
    v=hv if p['key'][0]=='H' and p['key']!='HairBack' else D
    J=np.vectorize(lambda i:add(v,int(i),'h:'))(p['J']);lo,hi=box[p['key']];X,Y,wd,hh=pos[p['key']];uv=(p['UV']-lo)/(hi-lo);uv=np.stack([(X+.5+uv[:,0]*(wd-1))/A,1-(Y+.5+uv[:,1]*(hh-1))/A],1)
    Pn.append(p['P']);Nn.append(p['N']);Un.append(uv);Jn.append(J);Wn.append(p['Wt']);tri[1 if p['key'] in ALPHA else 0].append((p['key'],p['tri']+o));grp+=[p['key']]*len(uv)
    for k,q in MORPH.items():T[k].append(p['T'][q] if 'T' in p else np.zeros_like(p['P']))
    o+=len(uv)
  P=np.vstack(Pn);J=np.vstack(Jn);W=np.vstack(Wn);W/=W.sum(1,keepdims=True)
  # 頭にぶら下がる骨の重み
  hi=idx['J_Bip_C_Head'];under=np.zeros(len(bones),bool)
  for i,b_ in enumerate(bones):under[i]=i==hi or (b_[1]>=0 and under[b_[1]])
  hw=(under[J]*W).sum(1);P2=adult(P,hw);TT={k:np.vstack(x)*HEADS for k,x in T.items()}
  BP=np.array([b_[2] for b_ in bones]);BP=adult(BP,under.astype(float))
  # glTF → Unity（z を反転）
  F=np.array([1,1,-1.]);order=dict(FaceMouth=0,Face_00_SKIN=0)
  t0=np.vstack([t for k,t in tri[0]])[:,::-1];al=['EyeIris','EyeHighlight','FaceEyeline','FaceEyelash','FaceBrow'];t1=np.vstack([t for a in al for k,t in tri[1] if k==a])[:,::-1]
  return dict(P=P2*F,N=np.vstack(Nn)*F,UV=np.vstack(Un),J=J,W=W,T={k:x*F for k,x in TT.items()},t0=t0,t1=t1,bones=[b_[0] for b_ in bones],par=np.array([b_[1] for b_ in bones]),BP=BP*F,atlas=atlas,grp=np.array(grp),soft=np.array([1. if k in FACE else 0. for k in grp]))
if __name__=='__main__':
  import pickle
  import sys
  for c in sys.argv[1:] or CH:
    m=build(c);cv2.imwrite(f'/home/claude/vr/{c}_atlas.png',m['atlas']);pickle.dump(m,open(f'/home/claude/vr/{c}.pkl','wb'));print(c,len(m['P']),len(m['t0']),len(m['t1']),'bones',len(m['bones']),'h',m['P'][:,1].max().round(2),{b:m['BP'][m['bones'].index(b)].round(2).tolist() for b in('J_Bip_L_Hand','J_Bip_C_Head','J_Bip_L_Foot')})
