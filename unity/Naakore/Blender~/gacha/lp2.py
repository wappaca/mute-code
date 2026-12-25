import numpy as np,subprocess,os
exec(open('lp.py').read().split('for src,o,L')[0])
S=44100
# 出だし(秒), 長さ, クロスフェード。拍に合わせて切る
for src,o,bpm,st,bars in(('espelhar.ogg','espelhar',144,0,52),('heavy.ogg','heavy',185,0,68),('electont.mp3','electont',129,0,46),('funkyhouse.mp3','house',129,0,36),('twisted.ogg','twisted',152,20,56),('misterblues.mp3','blues',123,0,44),('jazzcity.ogg','jazzcity',103,0,None),('cafe.wav','cafe',99,0,36),('nightclub.ogg','club',99,0,36),('sky.ogg','sky',140,0,52)):
  x=ld('s2/'+src).copy();nz=np.where(np.abs(x).max(1)>.01)[0];x=x[nz[0]:nz[-1]];s=int(st*S);n=int((bars*240/bpm)*S) if bars else len(x)-s;f=int(.06*S)
  if s+n+f>len(x):n=len(x)-s;y=x[s:].copy();y[-int(S*1.2):]*=np.linspace(1,0,int(S*1.2))[:,None]
  else:y=x[s:s+n].copy();k=np.linspace(0,1,f)[:,None];y[:f]=y[:f]*k+x[s+n:s+n+f]*(1-k)
  r=np.sqrt((y**2).mean());y*=10**(-18.5/20)/r;y=np.tanh(y)
  subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ac','2','-ar','44100','-i','-','-c:a','libmp3lame','-b:a','112k',D+f'bgm_{o}.mp3'],input=y.astype('<f4').tobytes());print(o,round(len(y)/S,1),os.path.getsize(D+f'bgm_{o}.mp3')//1024)
os.remove(D+'bgm_gacha.mp3')
