# 立体キャラの声（Kokoro-82M の日本語・Apache-2.0）。聞き取りチェックつきで作る
import numpy as np,json,sys,os,difflib,soundfile as sf,sherpa_onnx,pyopenjtalk
from kokoro_onnx import Kokoro
from misaki import ja
G=ja.JAG2P();K=Kokoro('kokoro-v1.0.onnx','voices-v1.0.bin')
A='asr/sherpa-onnx-sense-voice-zh-en-ja-ko-yue-2024-07-17/'
R=sherpa_onnx.OfflineRecognizer.from_sense_voice(model=A+'model.int8.onnx',tokens=A+'tokens.txt',language='ja',use_itn=False)
def hear(x,sr):
  s=R.create_stream();s.accept_waveform(sr,np.r_[np.zeros(sr//4),x,np.zeros(sr//4)].astype('f4'));R.decode_stream(s);return s.result.text
kana=lambda t:''.join(c for c in pyopenjtalk.g2p(t,kana=True) if 'ァ'<=c<='ー')
def f0(x,sr):
  o=[]
  for i in range(0,len(x)-1024,512):
    w=x[i:i+1024]*np.hanning(1024)
    if np.sqrt((w**2).mean())<.03:continue
    c=np.correlate(w,w,'full')[1023:];a,b=sr//450,sr//110;j=a+c[a:b].argmax()
    if c[j]>.4*c[0]:o.append(sr/j)
  return np.median(o) if o else 0
def say(t,v,sp):
  p=G(t);p=p[0] if isinstance(p,tuple) else p
  st=sum(K.get_voice_style(n)*w for n,w in v);x,sr=K.create(p,voice=st.astype('f4'),speed=sp,is_phonemes=True)
  e=np.convolve(np.abs(x),np.ones(240)/240,'same');i=np.where(e>.012)[0]
  if len(i)==0:return x,sr
  x=x[max(0,i[0]-360):i[-1]+1400].copy();x[:120]*=np.linspace(0,1,120);x[-900:]*=np.linspace(1,0,900);return x,sr
if __name__=='__main__':
  for n in [k for k in K.get_voices() if k[0]=='j']:
    for t in('では、始めましょう。','わたしの勝ちですね。','そこです！'):
      x,sr=say(t,[(n,1)],1.05);h=hear(x,sr);print(n,t,h,round(len(x)/sr,2),round(f0(x,sr)),difflib.SequenceMatcher(None,kana(t),kana(h)).ratio())
