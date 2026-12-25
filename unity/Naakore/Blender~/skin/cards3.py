# ガールズのカード v3：上＝イラスト、下＝記号・名前・ひとことの効果
import cards2,vt
from cards2 import *
IMG=dict(Navy='navy',Blue='navy',Red='red',Green='green',Yellow='purple')
# (左, 上, 幅, 左右反転) 832x1248 の絵から切り取る範囲
CROP=dict(barrier=(100,8,630,0),charge=(170,20,520,0),attack=(120,30,580,1),reflect=(60,0,700,1),dodge=(150,10,560,1),
 pierce=(0,0,832,0),amp=(0,8,832,1),revo=(24,14,806,0),heal=(70,22,690,0),store=(130,50,590,1),
 swap=(45,0,660,0),steal=(110,60,560,0),null=(20,0,700,1))
def card3(id_):
  nm,k,ic=DEF[id_];a,b,d,ink=COL[k];x,y,w,fl=CROP[id_];s=CW/w;h=AH/s
  o=f'<clipPath id="ar"><rect width="{CW}" height="{AH}"/></clipPath><g clip-path="url(#ar)"><g transform="{f"translate({CW} 0) scale(-1 1)" if fl else ""}"><image href="file:///home/claude/skin/ai/{IMG[k]}.jpg" x="{-x*s:.2f}" y="{-y*s:.2f}" width="{832*s:.2f}" height="{1248*s:.2f}"/></g>'
  i,df=lg([(0,b,0),(.72,b,0),(1,d,.28)]);o+=df+f'<rect width="{CW}" height="{AH}" fill="url(#{i})"/></g>'
  full=card2(id_);return o+full[full.index('<linearGradient',full.index('</g>',full.index('<image'))):] 
if __name__=='__main__':
  ids=[d[0] for d in defs]+['back_b','back_s'];o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="4" stdDeviation="5" flood-color="#1a1040" flood-opacity=".38"/></filter>'
  for n,id_ in enumerate(ids):
    x=(n%5+.5)*2048/5-CW/2;y=(n//5+.5)*2048/3-CH/2
    o+=f'<svg x="{x:.2f}" y="{y:.2f}" width="{CW}" height="{CH}" viewBox="0 0 {CW} {CH}">'+(back(id_=='back_s') if id_[:4]=='back' else card3(id_))+f'<rect x="-6" y="-6" width="{CW+12}" height="{CH+12}" rx="31" fill="none" stroke="#1a1040" stroke-width="16" opacity=".1"/></svg>'
  open('cards.html','w').write(f'<style>{FT} body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" style="display:block">{o}</svg>')
