# ガールズのカード v2：上＝キャラ（小さめ）、下＝大きい記号・名前・ひとことの効果
import vt
from cards import *
FX=dict(barrier='攻撃を防ぐ',charge='チャージ＋1',attack='1ダメージ',pierce='防御をつらぬく',amp='2ダメージ',revo='全部無効＋1ダメ',reflect='攻撃を返す',dodge='攻撃をよける',heal='ライフ＋1',store='もう1チャージ',swap='手札を入れかえ',steal='特殊をうばう',null='特殊を全部消す')
AH=236
def card2(id_):
  nm,k,ic=DEF[id_];a,b,d,ink=COL[k];rnd=random.Random(id_+'s');c=vt.C[id_]
  i,df=rg([(0,mix(a,'#ffffff',.55)),(.5,a),(1,b)],'cx=".5" cy=".42" r=".75"');o=df+f'<clipPath id="ar"><rect width="{CW}" height="{AH}"/></clipPath><g clip-path="url(#ar)"><rect width="{CW}" height="{AH}" fill="url(#{i})"/>'
  cx,cy=181,120;o+='<path d="'+''.join(f'M{cx},{cy} L{cx+400*math.cos(t-.09):.0f},{cy+400*math.sin(t-.09):.0f} L{cx+400*math.cos(t+.09):.0f},{cy+400*math.sin(t+.09):.0f}Z ' for t in [n*math.tau/16 for n in range(16)])+'" fill="#fff" opacity=".2"/>'
  for n in range(12):o+=f'<circle cx="{rnd.uniform(0,CW):.0f}" cy="{rnd.uniform(0,AH):.0f}" r="{rnd.uniform(4,14):.0f}" fill="#fff" opacity="{rnd.uniform(.15,.35):.2f}"/>'
  s=.5 if id_=='swap' else .56;y={'swap':4,'revo':-16,'amp':-18}.get(id_,-32)
  o+=f'<image href="file:///home/claude/skin/ch/{id_}.png" x="{CW/2-300*s}" y="{y}" width="{600*s}" height="{800*s}" filter="url(#sh)"/>'
  for n in range(6):o+=star(rnd.choice([rnd.uniform(12,62),rnd.uniform(300,352)]),rnd.uniform(24,200),rnd.uniform(6,14),.95)
  o+='</g>'
  # 下の板
  i,df=lg([(0,mix(d,b,.75)),(1,d)]);o+=df+f'<rect y="{AH}" width="{CW}" height="{CH-AH}" fill="url(#{i})"/><rect y="{AH-4}" width="{CW}" height="8" fill="#fff"/>'
  ol=f'stroke="{"#fff3cf" if k=="Yellow" else shade(d,.55)}" stroke-width="10" stroke-linejoin="round" paint-order="stroke"'
  n=len(nm);fs={2:98,3:66}[n];ix=74
  o+=f'<circle cx="{ix}" cy="333" r="66" fill="#fff" filter="url(#sh)"/><circle cx="{ix}" cy="333" r="58" fill="{shade(d,.12) if k!="Yellow" else "#ffb52e"}"/><g transform="translate({ix} 333) scale(1.98) translate(-24 -24)"><path d="{ic}" fill="{ink}" fill-rule="evenodd"/></g>'
  o+=f'<text x="248" y="{333+fs*.36:.0f}" font-family="MR" font-size="{fs}" text-anchor="middle" fill="{ink}" {ol}>{nm}</text>'
  t=FX[id_];w=sum(.62 if ch in '1234+' else 1 for ch in t);f=min(54,328/w)
  o+=f'<rect x="10" y="419" width="{CW-20}" height="84" rx="20" fill="{"#fffaf0"}"/><text x="{CW/2}" y="{461+f*.36:.0f}" font-family="MR" font-size="{f:.1f}" text-anchor="middle" fill="{shade(d,.35) if k!="Yellow" else "#5a2f00"}">{t}</text>'
  return o
if __name__=='__main__':
  ids=[d[0] for d in defs]+['back_b','back_s'];o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="4" stdDeviation="5" flood-color="#1a1040" flood-opacity=".38"/></filter>'
  for n,id_ in enumerate(ids):
    x=(n%5+.5)*2048/5-CW/2;y=(n//5+.5)*2048/3-CH/2
    o+=f'<svg x="{x:.2f}" y="{y:.2f}" width="{CW}" height="{CH}" viewBox="0 0 {CW} {CH}">'+(back(id_=='back_s') if id_[:4]=='back' else card2(id_))+f'<rect x="-6" y="-6" width="{CW+12}" height="{CH+12}" rx="31" fill="none" stroke="#1a1040" stroke-width="16" opacity=".13"/></svg>'
  open('cards.html','w').write(f'<style>{FT} body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" style="display:block">{o}</svg>')
