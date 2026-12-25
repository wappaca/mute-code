import pickle,struct,numpy as np,cv2,anim,shutil
R='/home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Chr/'
S=lambda s:struct.pack('<B',len(s.encode()))+s.encode()
for c in('navy','red','green','purple','sky','gold'):
  m=pickle.load(open(f'/home/claude/vr/{c}.pkl','rb'));nv=len(m['P']);assert nv<65536
  b=struct.pack('<5i',len(m['bones']),nv,len(m['t0'])*3,len(m['t1'])*3,len(m['T']))
  for n,p,x in zip(m['bones'],m['par'],m['BP']):b+=S(n if n[0]=='J' or n=='Root' else 'h'+str(m['bones'].index(n)))+struct.pack('<i3f',int(p),*x)
  ow=np.array([0. if k in('EyeWhite','FaceMouth') else .55 if k=='Face_00_SKIN' else 1. for k in m['grp']])
  b+=np.hstack([m['P'],m['N'],m['UV'],m['soft'][:,None],ow[:,None]]).astype('<f4').tobytes()
  w=np.round(m['W']*255).astype(int);w[np.arange(nv),w.argmax(1)]+=255-w.sum(1);b+=np.hstack([m['J'],w]).astype('u1').tobytes()
  b+=m['t0'].astype('<u2').tobytes()+m['t1'].astype('<u2').tobytes()
  for k in anim.MO:
    d=m['T'][k];i=np.where(np.abs(d).max(1)>1e-5)[0];b+=S(k)+struct.pack('<i',len(i))+i.astype('<u2').tobytes()+d[i].astype('<f4').tobytes()
  open(R+f'chr_{c}.bytes','wb').write(b);shutil.copy(f'/home/claude/vr/{c}_atlas.png',R+f'chr_{c}.png');print(c,len(b))
B=[k for k in anim.stand if k[0]=='J'];b=struct.pack('<2i',len(B),len(anim.CLIP))+b''.join(S(k) for k in B)
for n,(loop,K) in anim.CLIP.items():
  T=K[-1][0];f=int(round(T*30))+1;b+=S(n)+struct.pack('<2i',loop,f);prev={}
  for i in range(f):
    p=anim.sample(n,i/30);b+=struct.pack('<9f',*p['hip'],*[p['face'][k] for k in anim.MO])
    q=[]
    for k in B:
      x=p[k]
      if k in prev and prev[k]@x<0:x=-x
      prev[k]=x;q.append(x)
    b+=np.round(np.array(q)*32767).astype('<i2').tobytes()
open(R+'chr_anim.bytes','wb').write(b);print('anim',len(b),len(B))
