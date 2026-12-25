import numpy as np,subprocess,sys
D='/home/claude/wappaca/mute-code/unity/Naakore/Data~/'
def ld(f):return np.frombuffer(subprocess.run(['ffmpeg','-v','error','-i',f,'-ac','2','-ar','44100','-f','f32le','-'],capture_output=True).stdout,np.float32).reshape(-1,2)
for src,o,L in(('onsen.mp3','onsen',90),('lofi.mp3','lofi',90),('koto.ogg','koto',90),('rock.mp3','rock',88),('bosskoto.mp3','bosskoto',88)):
  x=ld('src/'+src).copy();S=44100;nz=np.where(np.abs(x).max(1)>.01)[0];x=x[nz[0]:nz[-1]];f=int(2.5*S);n=int(L*S);y=x[f:n+f].copy();k=np.linspace(0,1,f)[:,None];y[-f:]=y[-f:]*np.cos(k*np.pi/2)+x[:f]*np.sin(k*np.pi/2)
  r=np.sqrt((y**2).mean());y*=10**(-19/20)/r;y=np.tanh(y*1.05)
  subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ac','2','-ar','44100','-i','-','-c:a','libmp3lame','-b:a','96k',D+f'bgm_{o}.mp3'],input=y.astype('<f4').tobytes());print(o,len(y)/S)
