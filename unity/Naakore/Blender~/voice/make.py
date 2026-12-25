# 4人のセリフ → 声（wav）・口の動き（voice.bytes）・セリフの表（NaakoreLines.cs）
from voice import *
import struct,subprocess
N='/home/claude/wappaca/mute-code/unity/Naakore/';OUT=N+'Resources/Naakore/Voice/';os.makedirs(OUT,exist_ok=True)
CH={'navy':dict(name='ルリ',v=[('jf_alpha',.6),('bf_emma',.4)],sp=1.04,p=1),
 'red':dict(name='アカネ',v=[('jf_nezumi',.6),('af_bella',.4)],sp=1.12,p=1.04),
 'green':dict(name='ワカバ',v=[('jf_tebukuro',.6),('bf_emma',.4)],sp=1.0,p=.92),
 'purple':dict(name='スミレ',v=[('jf_gongitsune',.55),('af_nicole',.45)],sp=1.08,p=.97)}
KEYS=['hello','start','charge1','charge2','barrier1','barrier2','attack1','attack2','special','hit1','hit2','dodge','block','heal','tie','win','lose']
# (画面の文字, 読み)。読みを省くと同じ
L={'navy':['ルリです。よろしくお願いします。','では、始めましょう。','力を、溜めます。','まだ、動きません。','通しません。','守りを固めます。','そこです！','いきます！','これで、決めます！','まだ、平気です。','油断しました…','見えています。','防ぎました。','落ち着きました。','互角、ですね。','私の勝ちですね。|わたしの勝ちですね。','次は、負けません。'],
 'red':['アカネだ。手加減は、しないぞ！','さあ、勝負だ！','力が、みなぎる！','もっと、もっとだ！','来い、受けてやる！','ここは、通さない！','もらった！','とどめだ！','全力で、いくぞ！','やるじゃないか！','まだまだ、これからだ！','遅い、遅い！','その程度か？','よし、元気が出た！','いい勝負だな！','どうだ、あたしの勝ちだ！','くそ、もう一回だ！'],
 'green':['わかばだよ。楽しく遊ぼうね！'.replace('わかば','ワカバ'),'よし、がんばるね！','ためて、ためて。','じっくり、いこうね。','守っちゃうよ！|まもっちゃうよ！','ここは、がまんだね。','あたって！','いくよ！','とっておき、いくよ！','いたたた。','わあ、やられちゃった。','ひらり、とね。','ふう、間に合った。','うん、元気いっぱい！','おなじだったね！','やった、勝っちゃった！','負けちゃった。また遊ぼうね。'],
 'purple':['スミレよ。お手やわらかにね。','ふふ、楽しみましょう。','少し、待っていてね。','あせらない、あせらない。','あら、残念でした。','お見通しよ。','すきあり。','こちらから、いくわね。','本気を、見せてあげる。','あら、やるじゃない。','少し、痛かったわ。','どこを、見ているの？','読んでいたわ。','生き返るわね。','あら、気が合うわね。','わたしの勝ち。いい勝負だったわ。','あら、負けちゃった。お見事ね。']}
cs='''// なあ、これ✊やろうぜ：立体キャラのセリフ（Blender~/voice/make.py が作るので、直すときはそちらを）
using System.Collections.Generic;

namespace RCJ.Games.Naakore
{
 public static class NaakoreLines
 {
  static readonly string[] Keys = { %s };
  static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]>
  {
%s  };
  static readonly Dictionary<string, string> Names = new Dictionary<string, string> { %s };

  public static string NameOf(string id) { string n; return Names.TryGetValue(id, out n) ? n : ""; }
  /// <summary>「attack」のように頼むと、attack1 か attack2 をくじ引き</summary>
  public static string Pick(string key) { return System.Array.IndexOf(Keys, key) >= 0 ? key : key + UnityEngine.Random.Range(1, 3); }
  public static string Of(string id, string key) { string[] t; int k = System.Array.IndexOf(Keys, key); return k >= 0 && Text.TryGetValue(id, out t) ? t[k] : ""; }
 }
}
'''
if __name__=='__main__':
  env=b'';cnt=0;bad=[]
  for c,d in CH.items():
    assert len(L[c])==len(KEYS)
    for k,s in zip(KEYS,L[c]):
      yomi=s.split('|')[-1];best=None
      for m in(1,.94,1.07,.88,1.14):
        for t in(yomi,yomi.replace('、','')):
          x,sr=say(t,d['v'],d['sp']*m*(1.05 if k[:2] in('at','sp') else 1)/d['p']);h=hear(x,sr);r=difflib.SequenceMatcher(None,kana(yomi),kana(h)).ratio()
          if best is None or r>best[0]+.001:best=(r,x,h)
        if best[0]>.99:break
      r,x,h=best
      if r<.95:bad.append((c,k,yomi,h,round(r,2)))
      f=f'{OUT}v_{c}_{k}.wav';sf.write('/tmp/v.wav',x,sr)
      up=1.03 if k[:2] in('at','sp') else 1;q=d['p']*up
      subprocess.run(['ffmpeg','-y','-v','error','-i','/tmp/v.wav','-af',f'asetrate={sr*q:.0f},aresample=32000,highpass=f=110,equalizer=f=3200:t=q:w=1.2:g=2.5,acompressor=threshold=-20dB:ratio=3:attack=4:release=80:makeup=2,alimiter=limit=.89','-ac','1','-c:a','pcm_s16le',f],check=True)
      y,q2=sf.read(f);rms=np.sqrt((y[np.abs(y)>.02]**2).mean());y=np.clip(y*(.17/rms),-.93,.93);sf.write(f,y,q2,subtype='PCM_16')
      n=int(np.ceil(len(y)/q2*30));e=np.array([np.sqrt((y[int(i*q2/30):int((i+1)*q2/30)]**2).mean()+1e-9) for i in range(n)]);e=np.clip((e-.02)/.17,0,1)**.7;e=np.convolve(np.pad(e,1),[.2,.6,.2],'valid')
      nm=f'{c}_{k}'.encode();env+=struct.pack('<B',len(nm))+nm+struct.pack('<H',n)+(e*255).astype('u1').tobytes();cnt+=1
      print(c,k,s,'|',h,round(r,2),f'{len(y)/q2:.2f}s F0 {f0(y,q2):.0f}',flush=True)
  open(OUT+'voice.bytes','wb').write(struct.pack('<i',cnt)+env)
  open(N+'Runtime/NaakoreLines.cs','w').write(cs%(', '.join(f'"{k}"' for k in KEYS),''.join('   { "%s", new[] { %s } },\n'%(c,', '.join('"%s"'%s.split('|')[0] for s in L[c])) for c in CH),', '.join('{ "%s", "%s" }'%(c,d['name']) for c,d in CH.items())))
  print('BAD',*bad,sep='\n')
