# 「勇者は声を手に入れた！」の音源 → 音量をそろえて Voice へ。セリフの表と口の動きも作る
import numpy as np,soundfile as sf,struct,subprocess,os,glob
N='/home/claude/wappaca/mute-code/unity/Naakore/';OUT=N+'Resources/Naakore/Voice/'
KEYS='hello start charge1 charge2 barrier1 barrier2 attack1 attack2 special1 special2 hit1 hit2 dodge block heal tie win lose'.split()
NAME=dict(navy='ルリ',red='アカネ',green='ワカバ',purple='スミレ',sky='ミズキ',gold='コハク')
CV=dict(navy='紫月むら',red='zero@',green='とまと',purple='密',sky='天音直央',gold='伊菜')
L=dict(
navy='00やるしか、ないか。/00やるしか、ないか。/16これか。/17まだ、いけるか。/07この程度か。/08甘いな。/02そこ！/04決める！/05これで終わりだ！/06見せたくは、なかったのだがな。/11これは…！/09くっ…！/08甘いな。/07この程度か。/18助かる。/22ふん。/13相手を間違えたな。/14ここまでか…',
red='00私に任せろ！/00私に任せろ！/16これだな。/22ふむ。/05見切った！/07甘い！/03でやっ！/04くらえ！/06後悔しても、知らないぞ！/06後悔しても、知らないぞ！/09うっ…！/11うあっ！/08遅い！/07甘い！/18助かった。/21あはは！/13出直してこい！/14不甲斐ない…',
green='00行きますか。/00行きますか。/16これだね。/24ふんふん♪/07おっと。/08遅い、遅い。/02せい！/04いくよ！/05これで、どう？/06こんなのも、あるよ！/10あいた！/11くうっ…/08遅い、遅い。/07おっと。/18助かるよ。/21ふふっ。/13こんなもんかな。/14がんばったんだけどな…',
purple='00はじめまして。そして、さようなら。/03行きましょ。/16どうぞ？/23そうね…/02怖くないわ。/07そよ風かしら？/01ほら！/04安息をあげる。/05これであなたも、一緒ね。/05これであなたも、一緒ね。/10うっ…！/11ああっ！/07そよ風かしら？/02怖くないわ。/18気が利くわね。/21まあ！/13また会いましょう。/14どうして…',
sky='00絶対、負けません！/04行きます！/16これですね。/22うん…/07甘いですね。/08遅いです！/02えい！/04行きます！/05これで、決めます！/06終わりにしましょう！/10うっ…！/11うあっ！/08遅いです！/07甘いですね。/18助かります！/21えへへ。/13やりましたね！/14なんてこと…',
gold='00私に勝てるかな？/00私に勝てるかな？/16どうぞ！/17サポートするよ！/07甘い、甘い！/08よっと！/02てい！/04耐えられるかな？/05これで、終わるよ！/06チェックメイトよ！/09くっ…！/11くうっ…！/08よっと！/07甘い、甘い！/18サンキュー！/21よっしゃ！/13オッケーオッケー、次に行こうか！/14まさか、負けるなんて…')
for f in glob.glob(OUT+'*.wav'):os.remove(f)
env=b'';cnt=0;rows='';tot=0
for c,s in L.items():
  t=s.split('/');assert len(t)==len(KEYS),(c,len(t))
  rows+='   { "%s", new[] { %s } },\n'%(c,', '.join(f'"{x[:2]}|{x[2:]}"' for x in t))
  for n in sorted({x[:2] for x in t}):
    x,sr=sf.read(f'src/{c}/{n}.wav');x=x.mean(1) if x.ndim>1 else x;x=x/abs(x).max()*.8
    e=np.convolve(abs(x),np.ones(400)/400,'same');i=np.where(e>.012)[0];x=x[max(0,i[0]-700):i[-1]+3000].copy();x[:200]*=np.linspace(0,1,200);x[-2000:]*=np.linspace(1,0,2000);sf.write('/tmp/v.wav',x,sr)
    f=f'{OUT}v_{c}_{n}.wav';subprocess.run(['ffmpeg','-y','-v','error','-i','/tmp/v.wav','-af','highpass=f=80,acompressor=threshold=-20dB:ratio=2.2:attack=5:release=90:makeup=1.5','-ar','44100','-ac','1','-c:a','pcm_s16le',f],check=True)
    y,q=sf.read(f);r=np.sqrt((y[abs(y)>.02]**2).mean());y=y*(.17/r);p=abs(y).max()
    if p>.93:y=np.tanh(y/.93*1.0)*.93
    sf.write(f,y,q,subtype='PCM_16');tot+=len(y)/q
    k=int(np.ceil(len(y)/q*30));e=np.array([np.sqrt((y[int(j*q/30):int((j+1)*q/30)]**2).mean()+1e-9) for j in range(k)]);e=np.clip((e-.02)/.17,0,1)**.7;e=np.convolve(np.pad(e,1),[.2,.6,.2],'valid')
    nm=f'{c}_{n}'.encode();env+=struct.pack('<B',len(nm))+nm+struct.pack('<H',k)+(e*255).astype('u1').tobytes();cnt+=1
open(OUT+'voice.bytes','wb').write(struct.pack('<i',cnt)+env);print(cnt,tot)
open(N+'Runtime/NaakoreLines.cs','w').write('''// なあ、これ✊やろうぜ：立体キャラのセリフ（声の番号|文字）。声は「勇者は声を手に入れた！」の音源に合わせてある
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
  static readonly Dictionary<string, string> Casts = new Dictionary<string, string> { %s };

  public static string NameOf(string id) { string n; return Names.TryGetValue(id, out n) ? n : ""; }
  /// <summary>声の人の名前</summary>
  public static string CastOf(string id) { string n; return Casts.TryGetValue(id, out n) ? n : ""; }
  /// <summary>必ず画面に出す表記（音源の利用規約）</summary>
  public const string Credit = "声：勇者は声を手に入れた！（%s）";
  /// <summary>「attack」のように頼むと、attack1 か attack2 をくじ引き</summary>
  public static string Pick(string key) { return System.Array.IndexOf(Keys, key) >= 0 ? key : key + UnityEngine.Random.Range(1, 3); }
  static string Raw(string id, string key) { string[] t; int k = System.Array.IndexOf(Keys, key); return k >= 0 && Text.TryGetValue(id, out t) ? t[k] : ""; }
  public static string Of(string id, string key) { var s = Raw(id, key); return s == "" ? "" : s.Substring(3); }
  public static string ClipOf(string id, string key) { var s = Raw(id, key); return s == "" ? "" : s.Substring(0, 2); }
 }
}
'''%(', '.join(f'"{k}"' for k in KEYS),rows,', '.join('{ "%s", "%s" }'%i for i in NAME.items()),', '.join('{ "%s", "%s" }'%i for i in CV.items()),'・'.join(CV.values())))
