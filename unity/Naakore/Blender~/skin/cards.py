import re,sys,base64
from girl import *
from shapely.geometry import box,Point,Polygon
from shapely import affinity
from shapely.ops import unary_union
R='/home/claude/wappaca/mute-code/unity/Naakore/'
src=open(R+'Rules/NaakoreCards.cs').read()
def polys(b):
  g=Polygon()
  for k,a in re.findall(r'Shape\.(Circle|Rect)\(([^)]*)\)',b):
    v=[x.strip().rstrip('f') for x in a.split(',')];cut=v[-1]=='true';n=[float(x) for x in v[:-1]]
    if k=='Circle':s=Point(n[0],n[1]).buffer(n[2],quad_segs=16)
    else:
      r=min(n[4],n[2]/2-.01,n[3]/2-.01);s=box(n[0]+r,n[1]+r,n[0]+n[2]-r,n[1]+n[3]-r)
      s=s.buffer(r,quad_segs=8) if r>0 else s
      if n[5]:s=affinity.rotate(s,n[5],origin=(n[6],n[7]))
    g=g.difference(s) if cut else unary_union([g,s])
  return g
def path(g):# 48マスの座標のまま
  o=''
  for p in (g.geoms if hasattr(g,'geoms') else [g]):
    for r in [p.exterior,*p.interiors]:o+='M'+' L'.join(f'{x:.2f},{y:.2f}' for x,y in r.coords[:-1])+'Z '
  return o
HANDS=path(polys(re.search(r'Hands = new\[\]\{(.*?)\};',src,re.S)[1]))
defs=re.findall(r'Add\("(\w+)","([^"]+)",CardColor\.(\w+),"[^"]*","([^"]*)",new\[\]\{(.*?)\}\);',src,re.S)
DEF={d[0]:(d[1],d[2],path(polys(d[4]))) for d in defs}
COL=dict(Navy=('#6f8be0','#2a3a86','#1f2b63','#ffc23d'),Red=('#ffb59a','#e8493c','#c22f28','#fff6e6'),Blue=('#b9e6ff','#3f83ea','#1f58bd','#fff6e6'),Green=('#d4f7c8','#2fae6c','#147a45','#fff6e6'),Yellow=('#fff0a8','#f7a72b','#e38a10','#22305f'))
FT=f'@font-face{{font-family:MR;src:url(file://{R}Resources/Naakore/Fonts/MPLUSRounded1c-ExtraBold.ttf)}}'
CW,CH=363,521
def star(x,y,r,o=1):return f'<path d="M{x},{y-r} Q{x+r*.14},{y-r*.14} {x+r},{y} Q{x+r*.14},{y+r*.14} {x},{y+r} Q{x-r*.14},{y+r*.14} {x-r},{y} Q{x-r*.14},{y-r*.14} {x},{y-r}Z" fill="#fff" opacity="{o}"/>'
def bg(id_,k):
  a,b,d,_=COL[k];rnd=random.Random(id_);i,df=rg([(0,mix(a,'#ffffff',.35)),(.45,a),(1,b)],'cx=".5" cy=".36" r=".8"');o=df+f'<rect width="{CW}" height="{CH}" fill="url(#{i})"/>'
  cx,cy=181,190;ray=''
  for n in range(18):
    t=n*math.tau/18;w=.09;ray+=f'M{cx},{cy} L{cx+600*math.cos(t-w):.0f},{cy+600*math.sin(t-w):.0f} L{cx+600*math.cos(t+w):.0f},{cy+600*math.sin(t+w):.0f}Z '
  o+=f'<path d="{ray}" fill="#fff" opacity=".17"/><circle cx="{cx}" cy="{cy}" r="150" fill="none" stroke="#fff" stroke-width="5" opacity=".55"/><circle cx="{cx}" cy="{cy}" r="164" fill="none" stroke="#fff" stroke-width="2" opacity=".5" stroke-dasharray="3 9"/>'
  for n in range(16):o+=f'<circle cx="{rnd.uniform(0,CW):.0f}" cy="{rnd.uniform(0,430):.0f}" r="{rnd.uniform(4,17):.0f}" fill="#fff" opacity="{rnd.uniform(.12,.3):.2f}"/>'
  return o
def card(id_):
  nm,k,ic=DEF[id_];a,b,d,ink=COL[k];rnd=random.Random(id_+'s')
  o=bg(id_,k)+f'<g filter="url(#sh)">{girl(C[id_],1.17,-52,-34+(20 if id_=="swap" else 12 if id_=="revo" else 0))}</g>'
  for n in range(7):
    x=rnd.choice([rnd.uniform(16,70),rnd.uniform(295,350)]);o+=star(x,rnd.uniform(110,390),rnd.uniform(7,17),.95)
  # 名前の帯
  i,df=lg([(0,mix(d,b,.35)),(1,d)]);o+=df+f'<path d="M0,430 L{CW},408 V{CH} H0Z" fill="#fff"/><path d="M0,438 L{CW},416 V{CH} H0Z" fill="url(#{i})"/>'
  o+=f'<text x="{CW/2}" y="{CH-26}" font-family="MR" font-size="{70 if len(nm)<3 else 62}" text-anchor="middle" fill="{ink}" stroke="{'#fff3cf' if k=='Yellow' else shade(d,.55)}" stroke-width="10" stroke-linejoin="round" paint-order="stroke">{nm}</text>'
  # 記号
  o+=f'<circle cx="58" cy="60" r="50" fill="#fff" filter="url(#sh)"/><circle cx="58" cy="60" r="43" fill="{d}"/><g transform="translate(58 60) scale(1.42) translate(-24 -24)"><path d="{ic}" fill="{ink}" fill-rule="evenodd"/></g>'
  return o
def heart(x,y,r,c,o=1,rot=0):return f'<path transform="translate({x} {y}) rotate({rot}) scale({r})" d="M0,.95 C-1.5,-.1 -.95,-1 -.42,-.95 C-.15,-.92 0,-.7 0,-.55 C0,-.7 .15,-.92 .42,-.95 C.95,-1 1.5,-.1 0,.95Z" fill="{c}" opacity="{o}"/>'
def back(sp):
  a,b,ink,h=('#ffd98a','#f59d2a','#3a2a6b','#fff2c4') if sp else ('#6a5bc4','#2d2a72','#ffc23d','#a99af0')
  i,df=rg([(0,a),(1,b)],'cx=".5" cy=".5" r=".75"');o=df+f'<rect width="{CW}" height="{CH}" fill="url(#{i})"/>'
  for r in range(-1,10):
    for c in range(-1,7):o+=heart(c*62+(r%2)*31+5,r*58+8,13,h,.38,-12 if (r+c)%2 else 12)
  o+=f'<rect x="20" y="20" width="{CW-40}" height="{CH-40}" rx="20" fill="none" stroke="{h}" stroke-width="5"/><rect x="31" y="31" width="{CW-62}" height="{CH-62}" rx="13" fill="none" stroke="{h}" stroke-width="2" stroke-dasharray="2 8" stroke-linecap="round"/>'
  o+=heart(CW/2,CH/2+6,142,h)+heart(CW/2,CH/2+5,130,b)+f'<g transform="translate({CW/2} {CH/2-8}) scale(4.3) translate(-24 -24)"><path d="{HANDS}" fill="{ink}" fill-rule="evenodd"/></g>'
  for x,y in((52,52),(CW-52,52),(52,CH-52),(CW-52,CH-52)):o+=star(x,y,15)
  return o
if __name__=='__main__':
  ids=[d[0] for d in defs]+['back_b','back_s'];o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="4" stdDeviation="5" flood-color="#1a1040" flood-opacity=".38"/></filter>'
  for n,id_ in enumerate(ids):
    x=(n%5+.5)*2048/5-CW/2;y=(n//5+.5)*2048/3-CH/2
    o+=f'<svg x="{x:.2f}" y="{y:.2f}" width="{CW}" height="{CH}" viewBox="0 0 {CW} {CH}">'+(back(id_=='back_s') if id_[:4]=='back' else card(id_))+f'<rect x="-6" y="-6" width="{CW+12}" height="{CH+12}" rx="31" fill="none" stroke="#1a1040" stroke-width="16" opacity=".16"/></svg>'
  open('cards.html','w').write(f'<style>{FT} body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" style="display:block">{o}</svg>')
