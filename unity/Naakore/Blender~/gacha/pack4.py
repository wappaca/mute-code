# ガチャの追加分をまとめる：カード7柄・場11種 → Data~、部屋/マシン/カプセル/粒/一覧の絵 → Resources/Naakore/Cards/pic_*
import cv2,numpy as np,os,shutil,glob,sys
from PIL import Image,ImageDraw,ImageFont
B='/home/claude/wappaca/mute-code/unity/Naakore/';R=B+'Resources/Naakore/Art3D/';C=B+'Resources/Naakore/Cards/';D=B+'Data~/';M='/home/claude/mats/'
src=open('pattcomp.py').read();g=src.index('def rmask');h=src.index("base=cv2");exec(src[g:h]);CX,CY=2048/5,2048/3
base=cv2.imread(R+'cards.png',-1);al=base[...,3];exec(src[src.index('def cells'):src.index('for cx,cy,sl,h,w in cells():m=')]);exec(src[src.index('def fan('):src.index("for name,cell in")])
def jpg(im,p,q,s420=True):cv2.imwrite('/tmp/x.jpg',im,[1,q,cv2.IMWRITE_JPEG_OPTIMIZE,1]+([] if s420 else [cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444]));shutil.move('/tmp/x.jpg',p)
def png(a,p):Image.fromarray(a).save('/tmp/x.png');shutil.move('/tmp/x.png',p)
def pic(im,name,q=88):# 色＋形
  o=im[...,:3].copy();a=im[...,3];k=(a>8).astype(np.uint8);d,lab=cv2.distanceTransformWithLabels(1-k,cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL);yy,xx=np.nonzero(k);m=np.zeros(lab.max()+1,np.int64);m[lab[yy,xx]]=yy*o.shape[1]+xx;o=o.reshape(-1,3)[m[lab]].reshape(o.shape) # 形の外は、ふちの色をのばす
  jpg(o,C+name+'.bytes',q,False);png(a,C+name+'_a.bytes');print(name,os.path.getsize(C+name+'.bytes')//1024,os.path.getsize(C+name+'_a.bytes')//1024)
S=192;new=np.zeros((8*S,8*S,4),np.uint8)
def put(n,im):y,x=n//8*S,n%8*S;new[y:y+S,x:x+S]=im
def fitin(im,w,h):o=np.zeros((S,S,4),np.uint8);q=cv2.resize(im,(w,h),interpolation=cv2.INTER_AREA);o[(S-h)//2:(S-h)//2+h,(S-w)//2:(S-w)//2+w]=q;return o
for f in glob.glob(C+'cards_*.bytes')+glob.glob(C+'fan_*')+glob.glob(C+'mat_chars*')+glob.glob(C+'table_*'):
  if not f.endswith('cards_a.bytes'):shutil.move(f,D+os.path.basename(f))
for n,name in enumerate(['check','candy','momiji','onpu','kaminari','kin','gokusai']):
  art=cv2.imread(f'patt_{name}.png')[...,:3].astype(np.float32);o=base[...,:3].astype(np.float32)
  for cx,cy,sl,h,w in cells():
    m=rmask(h,w,cx,cy,181.5,260.5,26);o[sl]=o[sl]*(1-m)+art[sl]*m;e=(m-rmask(h,w,cx,cy,178,257,23))*.28;o[sl]*=1-e
  o=o.clip(0,255).astype(np.uint8);gg=np.dstack([o,al]);o2=o.copy();o2[al<8]=(244,246,248);jpg(o2,D+f'cards_{name}.bytes',81)
  f=un(cv2.resize(fan(gg,list(range(3,13)),10,2048,1024,(1024,990),760,.56,-72,16),(1024,512),interpolation=3));Image.fromarray(cv2.cvtColor(f,cv2.COLOR_BGRA2RGBA)).quantize(256,method=2).save('/tmp/x.png');shutil.move('/tmp/x.png',D+f'fan_{name}.bytes')
  put(n,cv2.resize(un(fan(gg,(3,2),2,256,256,(128,328),200,.38,-10,20)),(S,S),interpolation=3));print(name,os.path.getsize(D+f'cards_{name}.bytes')//1024)
# ---- 場
t=cv2.imread(R+'table.png');hsv=cv2.cvtColor(t,cv2.COLOR_BGR2HSV).astype(np.float32);PX=lambda x:(x+9)/18*2048;PZ=lambda z:(7.5-z)/13.5*1536
def rm(sh,cx,cy,hw,hh,r):y,x=np.mgrid[0:sh[0],0:sh[1]].astype(np.float32);qx=np.abs(x+.5-cx)-(hw-r);qy=np.abs(y+.5-cy)-(hh-r);return np.clip(.5-(np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-r),0,1)
mk=np.zeros((1536,2048),np.float32)
for x,z,hw,hh,r in((0,.025,1.85,2.6,.4),(-3.05,.8,.77,1.01,.27),(2.85,.2,.77,1.01,.27)):mk=np.maximum(mk,rm(mk.shape,PX(x),PZ(z),hw*113.78,hh*113.78,r*113.78))
sd=cv2.GaussianBlur(np.roll(mk,(16,6),(0,1)),(0,0),20)[...,None]*.62;mk2=cv2.resize(mk,(2048,2048))[...,None]
FN=ImageFont.truetype(B+'Resources/Naakore/Fonts/MPLUSRounded1c-ExtraBold.ttf',30)
T=dict(tatami=(-38,.75,1,'7C7F4A'),picnic=(-52,.8,1,'2C5A1E'),wood=(-95,.7,.75,'3A2416'),beach=(-14,1,1,'B89664'),yozakura=(18,.95,.9,'0E1230'),snow=(-6,1,1.1,'9FB2D8'),neon=(22,1.1,.45,'07070F'),lava=(66,1.05,.55,'160A08'),space=(20,1,.8,'0C0820'),kinbyobu=(0,1.1,.7,'8A6420'),ginga=(34,1,.8,'123A50'),bar=(-100,.8,.42,'1C0A06'),casino=(-32,1,.55,'0A2A16'),club=(36,.9,.4,'0A0A12'))
for n,(k,(sh,sa,va,ed)) in enumerate(T.items()):
  if not os.path.exists(M+k+'.png'):print('まだ',k);continue
  a=cv2.resize(cv2.imread(M+k+'.png')[...,:3],(2048,1536),interpolation=cv2.INTER_CUBIC).astype(np.float32);a*=1-sd*np.float32([.55,.75,.8])
  im=Image.fromarray(cv2.cvtColor(a.clip(0,255).astype(np.uint8),cv2.COLOR_BGR2RGB));dr=ImageDraw.Draw(im);ec=tuple(int(int(ed[i:i+2],16)*.45) for i in(0,2,4))
  for s,x,z in(('山札',-3.05,2.08),('すて札',2.85,-1.12)):dr.text((PX(x),PZ(z)),s,font=FN,fill='white',anchor='mm',stroke_width=5,stroke_fill=ec)
  a=cv2.resize(cv2.cvtColor(np.array(im),cv2.COLOR_RGB2BGR),(2048,2048),interpolation=cv2.INTER_CUBIC).astype(np.float32)
  q=hsv.copy();bl=(q[...,0]>90)&(q[...,0]<135);q[...,0]=np.where(bl,(q[...,0]+sh)%180,q[...,0]);q[...,1]=np.where(bl,(q[...,1]*sa).clip(0,255),q[...,1]);q[...,2]=np.where(bl,(q[...,2]*va).clip(0,255),q[...,2]);bd=cv2.cvtColor(q.astype(np.uint8),cv2.COLOR_HSV2BGR).astype(np.float32);o=a*(1-mk2)+bd*mk2
  y,x=np.mgrid[0:2048,0:2048].astype(np.float32)/2048;e=np.clip((np.maximum(np.abs(x-.5),np.abs(y-.5))*2-.86)/.13,0,1)[...,None];e=e*e*(3-2*e);c=np.float32([int(ed[i:i+2],16) for i in(4,2,0)]);o=(o*(1-e)+c*e).clip(0,255).astype(np.uint8);jpg(o,D+f'table_{k}.bytes',80);print(k,os.path.getsize(D+f'table_{k}.bytes')//1024)
  th=cv2.resize(o,(1024,768),interpolation=3)[50:570,170:854];th=cv2.resize(th,(184,140),interpolation=cv2.INTER_AREA);A=(rm((140,184),92,70,91,69,14)*255).astype(np.uint8);put(7+n if n<11 else 31+n,fitin(np.dstack([th,A]),184,140));cv2.imwrite(f'/tmp/tb_{k}.jpg',cv2.resize(o,(720,540)))
# ---- 演出の小さい絵
dots=cv2.imread('fxdots.png',-1).astype(np.float32)/255;hx=lambda s:np.float32([int(s[i:i+2],16)/255 for i in(4,2,0)])
FX=[('23305E',[(12,'ffffff')][:0]),('5AB8E8',[(4,'ffffff')]),('8A3A1A',[(3,'F5A52A'),(3,'E8502A')]),('E07AA0',[(2,'FFE3EE'),(2,'FFB7D0')]),('1E6AC8',[(6,'8FE0FF'),(6,'ffffff')]),('6A3AB8',[(5,'FFE94D'),(5,'4DFFB8'),(5,'FF8ACB')]),('4A8AD0',[(7,'ffffff')]),('3A2A8A',[(8,'FFF27A')]),('5A0E08',[(9,'FF6A1E'),(9,'FFC22E')]),('1E2A7A',[(10,'FFF1A0'),(1,'ffffff')]),('8A5A10',[(11,'ffffff')]),('120828',[(1,'FF4D6D'),(1,'4DD8FF'),(1,'FFE94D'),(1,'FF6BE8')])]
PL=[(96,92,1),(48,52,.55),(142,54,.5),(50,140,.5),(144,138,.6),(98,38,.35),(96,156,.35)]
for n,(bg,ds) in enumerate(FX):
  c=hx(bg);im=np.zeros((S,S,3),np.float32);y,x=np.mgrid[0:S,0:S]/S;v=1.45-1.0*np.hypot(x-.5,y-.45)[...,None];im[:]=c;im*=v
  if not ds:ds=[(0,'FFD86B'),(1,'FFFFFF')]
  for j,(px,py,sc) in enumerate(PL):
    i,co=ds[j%len(ds)];w=int(118*sc);q=cv2.resize(dots[i//4*256:i//4*256+256,i%4*256:i%4*256+256],(w,w),interpolation=cv2.INTER_AREA);ang=[0,-20,18,30,-14,10,-8][j] if i not in(9,6) else 0;q=cv2.warpAffine(q,cv2.getRotationMatrix2D((w/2,w/2),ang,.95),(w,w));y0,x0=py-w//2,px-w//2;ys,xs=max(0,y0),max(0,x0);ye,xe=min(S,y0+w),min(S,x0+w);q=q[ys-y0:ye-y0,xs-x0:xe-x0];aa=q[...,3:];im[ys:ye,xs:xe]=im[ys:ye,xs:xe]*(1-aa)+q[...,:3]*hx(co)*aa
  A=rm((S,S),96,96,88,88,26);put(18+n,np.dstack([im.clip(0,1)*255,A*255]).astype(np.uint8))
rec=cv2.imread('rec.png',-1)
for n in range(21):put(30+n if n<12 else 33+n,rec[:,n*192:n*192+192])
pic(new,'pic_new',88);pic(cv2.imread('fxdots.png',-1),'pic_fx',92)
rm_=cv2.imread('/home/claude/home/room.png')[...,:3];jpg(rm_,C+'pic_room.bytes',86);print('room',os.path.getsize(C+'pic_room.bytes')//1024)
st=cv2.imread(M+'stars.png',-1);pic(st,'pic_stars',92);jpg(cv2.imread('/home/claude/sky/sky.png'),C+'pic_sky.bytes',84);print('sky',os.path.getsize(C+'pic_sky.bytes')//1024)
for f in ('pic_machine','pic_caps'):
  for e in ('','_a'):
    if os.path.exists(C+f+e+'.bytes'):os.remove(C+f+e+'.bytes')
