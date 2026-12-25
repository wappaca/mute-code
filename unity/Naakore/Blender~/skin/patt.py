# 絵柄だけのカード（キャラなし）：和柄・星空・ポップ。 python patt.py → patt_{wa,hoshi,pop}.html
import cards2
from cards2 import *
FX=cards2.FX
T=dict(Navy='n',Red='r',Blue='b',Green='g',Yellow='y')
def tw(t):return sum(.62 if c in '1234+' else 1 for c in t)
def icon(ic,x,y,s,f,ex=''):return f'<g transform="translate({x} {y}) scale({s}) translate(-24 -24)" {ex}><path d="{ic}" fill="{f}" fill-rule="evenodd"/></g>'
def txt(t,x,y,fs,f,ex=''):return f'<text x="{x}" y="{y+fs*.36:.1f}" font-family="MR" font-size="{fs:.1f}" text-anchor="middle" fill="{f}" {ex}>{t}</text>'
def pat(w,h,body,op=1,tr=''):
  i=uid();return f'<pattern id="{i}" width="{w}" height="{h}" patternUnits="userSpaceOnUse" patternTransform="{tr}">{body}</pattern><rect width="{CW}" height="{CH}" fill="url(#{i})" opacity="{op}"/>'
def grad(a,b,cy=.36,r=.8):
  i,df=rg([(0,a),(1,b)],f'cx=".5" cy="{cy}" r="{r}"');return df+f'<rect width="{CW}" height="{CH}" fill="url(#{i})"/>'
def gold(x1=0,y1=0,x2=1,y2=1):return lg([(0,'#fff0b8'),(.3,'#e0ac45'),(.52,'#fff3c4'),(.75,'#c98d2c'),(1,'#f6d98a')],x1,y1,x2,y2)
MX,MY=CW/2,176
# ---------------- 和柄 ----------------
WA=dict(n=('#34509c','#16224f'),r=('#d8433a','#8e1c22'),b=('#3b8fdc','#1550a0'),g=('#2f9c68','#0d5638'),y=('#f0a92c','#c9720f'))
def wagara(k,c):
  L=lambda d,w=2.2:f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"/>'
  if k=='n':# 青海波
    r=36;b=''
    for j in range(-1,4):
      for i in range(-1,3):
        x=i*2*r+(j%2)*r;y=j*r/2+r/2
        b+=f'<circle cx="{x}" cy="{y+r/2}" r="{r}" fill="#22336e"/>'+''.join(f'<circle cx="{x}" cy="{y+r/2}" r="{q}" fill="none" stroke="{c}" stroke-width="2.4"/>' for q in(r-1.5,r-11,r-20.5))
    return pat(2*r,r,b)
  if k=='r':# 麻の葉
    s=44;h=s*math.sqrt(3)/2;o=''
    pt=lambda i,j:(i*s+(j%2)*s/2,j*h)
    for j in range(-1,3):
      for i in range(-1,3):
        a=pt(i,j);b_=(a[0]+s,a[1]);c1=(a[0]+s/2,a[1]+h);c0=(a[0]+s/2,a[1]-h)
        for t in((a,b_,c1),(a,b_,c0)):
          g=(sum(p[0] for p in t)/3,sum(p[1] for p in t)/3);o+=''.join(L(f'M{p[0]:.2f},{p[1]:.2f} L{g[0]:.2f},{g[1]:.2f}',1.9) for p in t)+L('M'+' L'.join(f'{p[0]:.2f},{p[1]:.2f}' for p in t)+'Z',1.9)
    return pat(s,2*h,o,1,'scale(1.15)')
  if k=='b':# 七宝
    r=34;o=''
    for x in(0,1,2):
      for y in(0,1,2):o+=f'<circle cx="{x*r}" cy="{y*r}" r="{r}" fill="none" stroke="{c}" stroke-width="2.3"/>' if (x+y)%2==0 else f'<path d="M{x*r},{y*r-6} L{x*r+6},{y*r} L{x*r},{y*r+6} L{x*r-6},{y*r}Z" fill="{c}"/>'
    return pat(2*r,2*r,o)
  if k=='g':# 籠目
    s=52;h=s*math.sqrt(3)/2;o=''
    for d in(-9,9):
      o+=L(f'M-9,{h/2+d*.45} H{s+9}',2)+L(f'M-9,{h*1.5+d*.45} H{s+9}',2)
      for q in(-2,-1,0,1,2):o+=L(f'M{q*s+d*.5+s/4},{0} L{q*s+s+d*.5+s/4},{2*h}',2)+L(f'M{q*s+d*.5+s/4},{0} L{q*s-s+d*.5+s/4},{2*h}',2)
    return pat(s,2*h,o)
  # 亀甲
  s=29;w=s*math.sqrt(3);o=''
  hx_=lambda x,y,q:'M'+' L'.join(f'{x+q*math.sin(t*math.pi/3):.2f},{y-q*math.cos(t*math.pi/3):.2f}' for t in range(6))+'Z'
  for x,y in((0,0),(w,0),(w/2,1.5*s),(0,3*s),(w,3*s)):o+=L(hx_(x,y,s),2.6)+L(hx_(x,y,s-8),1.6)+f'<circle cx="{x}" cy="{y}" r="5" fill="{c}"/>'
  return pat(f'{w:.3f}',3*s,o)
def wa_frame(gid):
  o=f'<rect x="13" y="13" width="{CW-26}" height="{CH-26}" rx="18" fill="none" stroke="url(#{gid})" stroke-width="4.5"/>'
  return o
def ume(x,y,r,f,g):# 梅
  return ''.join(f'<circle cx="{x+r*.62*math.sin(t*math.tau/5):.1f}" cy="{y-r*.62*math.cos(t*math.tau/5):.1f}" r="{r*.46:.1f}" fill="{f}"/>' for t in range(5))+f'<circle cx="{x}" cy="{y}" r="{r*.2}" fill="{g}"/>'
def wa(id_):
  nm,k,ic=DEF[id_];k=T[k];a,b=WA[k];gi,gd=gold();o=gd+grad(a,b)+f'<g opacity=".62">{wagara(k,"#f3cf7c" if k!="y" else "#fff0b4")}</g>'
  i,df=lg([(0,b,0),(.5,b,.15),(1,b,.95)]);o+=df+f'<rect width="{CW}" height="{CH}" fill="url(#{i})"/>'+wa_frame(gi)
  # 雪輪の台
  R=122;d=''.join(f'<circle cx="{MX+R*.86*math.sin(t*math.tau/12):.1f}" cy="{MY-R*.86*math.cos(t*math.tau/12):.1f}" r="{R*.27:.1f}"/>' for t in range(12))
  o+=f'<g filter="url(#sh)"><g fill="url(#{gi})">{d}<circle cx="{MX}" cy="{MY}" r="{R*.95}"/></g></g><circle cx="{MX}" cy="{MY}" r="{R*.94}" fill="#fff9ea"/><circle cx="{MX}" cy="{MY}" r="{R*.84}" fill="none" stroke="url(#{gi})" stroke-width="3"/>'
  o+=icon(ic,MX,MY,3.75,b if k!='y' else '#8a4300')
  o+=txt(nm,MX,350,{2:92,3:80}[len(nm)],'#fff9ea',f'stroke="{shade(b,.45)}" stroke-width="13" stroke-linejoin="round" paint-order="stroke"')
  t=FX[id_];o+=f'<path d="M34,414 H{CW-34} Q{CW-34},424 {CW-24},424 V482 Q{CW-34},482 {CW-34},492 H34 Q34,482 24,482 V424 Q34,424 34,414Z" fill="#fff9ea" stroke="url(#{gi})" stroke-width="3.5"/>'
  return o+txt(t,MX,453,min(48,290/tw(t)),shade(b,.25) if k!='y' else '#5c2c00')
def wa_b(sp):
  k='y' if sp else 'n';a,b=WA[k];gi,gd=gold();o=gd+grad(a,b,.5)+f'<g opacity=".75">{wagara(k,"#f3cf7c" if not sp else "#fff0b4")}</g>'+wa_frame(gi)
  R=140;d=''.join(f'<circle cx="{MX+R*.86*math.sin(t*math.tau/12):.1f}" cy="{CH/2-R*.86*math.cos(t*math.tau/12):.1f}" r="{R*.27:.1f}"/>' for t in range(12))
  o+=f'<g filter="url(#sh)"><g fill="url(#{gi})">{d}</g><circle cx="{MX}" cy="{CH/2}" r="{R*.95}" fill="{b}"/><circle cx="{MX}" cy="{CH/2}" r="{R*.86}" fill="none" stroke="url(#{gi})" stroke-width="3"/></g>'
  o+=icon(HANDS,MX,CH/2,4.5,'#ffd77a' if not sp else '#fff9ea')
  for x,y in((50,52),(CW-50,52),(50,CH-52),(CW-50,CH-52)):o+=ume(x,y,24,'#fff9ea','#d8433a')
  return o
# ---------------- 星空 ----------------
HO=dict(n=('#4a63d8','#0b1038','#ffd35c','#8a6cff'),r=('#e0405c','#2c0620','#ffe1c2','#ff8a4a'),b=('#2b93ff','#041d4a','#e2f6ff','#4ff0ff'),g=('#1fae78','#03291f','#e6ffe0','#9dff7a'),y=('#ffab2e','#4a1a08','#fff2c0','#ff6a88'))
def sky(k,seed,cy):
  a,b,ink,c2=HO[k];rnd=random.Random(seed);f,m=uid(),uid();n=int(rnd.uniform(1,900));o=grad(mix(a,b,.35),b,cy,.85)
  # もやもやした星雲
  for q,(col,op) in enumerate(((a,1),(c2,.8))):
    f=uid();v=[int(col[i:i+2],16)/255 for i in(1,3,5)]
    o+=f'<filter id="{f}" x="0" y="0" width="100%" height="100%" color-interpolation-filters="sRGB"><feTurbulence type="fractalNoise" baseFrequency=".0075 .0055" numOctaves="5" seed="{n+q*31}"/><feColorMatrix values="0 0 0 0 {v[0]:.3f} 0 0 0 0 {v[1]:.3f} 0 0 0 0 {v[2]:.3f} {3.4 if q==0 else 0} {0 if q==0 else 3.6} 0 0 {-1.45 if q==0 else -1.75}"/></filter><rect width="{CW}" height="{CH}" filter="url(#{f})" opacity="{op}"/>'
  for _ in range(110):
    r=rnd.choice([.9,1.1,1.4,1.4,2,2.6]);o+=f'<circle cx="{rnd.uniform(4,CW-4):.1f}" cy="{rnd.uniform(4,CH-4):.1f}" r="{r}" fill="#fff" opacity="{rnd.uniform(.45,1):.2f}"/>'
  return o
def glow(s,c,w=9):f=uid();return f'<filter id="{f}" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="{w}"/></filter><g filter="url(#{f})" opacity=".95">{s(c)}</g>'
def orbit(cx,cy,R,c,rnd):
  o=f'<circle cx="{cx}" cy="{cy}" r="{R}" fill="#050716" opacity=".5"/><circle cx="{cx}" cy="{cy}" r="{R}" fill="none" stroke="{c}" stroke-width="3.5"/><circle cx="{cx}" cy="{cy}" r="{R+13}" fill="none" stroke="{c}" stroke-width="1.6" opacity=".8" stroke-dasharray="1 9" stroke-linecap="round"/>'
  for t in range(24):
    q=t*math.tau/24;l=9 if t%6 else 15;o+=f'<path d="M{cx+(R-3)*math.cos(q):.1f},{cy+(R-3)*math.sin(q):.1f} L{cx+(R-3-l)*math.cos(q):.1f},{cy+(R-3-l)*math.sin(q):.1f}" stroke="{c}" stroke-width="{1.6 if t%6 else 3}" opacity=".75"/>'
  q=rnd.uniform(0,math.tau)
  for d,r in((0,9),(2.3,6),(4.2,7.5)):o+=f'<circle cx="{cx+(R+13)*math.cos(q+d):.1f}" cy="{cy+(R+13)*math.sin(q+d):.1f}" r="{r}" fill="{c}"/>'
  return o
def hoshi(id_):
  nm,k,ic=DEF[id_];k=T[k];a,b,ink,c2=HO[k];rnd=random.Random(id_+'q');o=sky(k,id_,.34)
  # 星座の線
  pts=[(26,44),(74,26),(40,300),(24,250),(CW-28,40),(CW-66,24),(CW-24,262),(CW-44,306)]
  for g in((0,1),(2,3),(4,5),(6,7)):o+=f'<path d="M{pts[g[0]][0]},{pts[g[0]][1]} L{pts[g[1]][0]},{pts[g[1]][1]}" stroke="#fff" stroke-width="1.5" opacity=".6"/>'
  for x,y in pts:o+=star(x,y,rnd.uniform(8,13),1)
  o+=orbit(MX,MY,118,ink,rnd)+glow(lambda c:icon(ic,MX,MY,3.55,c),a if k!='n' else c2)+icon(ic,MX,MY,3.55,ink)
  i,df=lg([(0,b,0),(.35,b,.8),(1,b,.96)]);o+=df+f'<rect y="285" width="{CW}" height="{CH-285}" fill="url(#{i})"/>'
  s=lambda c:txt(nm,MX,356,{2:94,3:80}[len(nm)],c);o+=glow(s,a if k!='n' else c2,8)+s('#fff' if k!='n' else ink)
  t=FX[id_];o+=f'<rect x="20" y="418" width="{CW-40}" height="76" rx="38" fill="#ffffff" opacity=".94"/>'+txt(t,MX,456,min(48,284/tw(t)),shade(b,.0) if k!='y' else '#4a1a08')
  return o+f'<rect x="8" y="8" width="{CW-16}" height="{CH-16}" rx="21" fill="none" stroke="{ink}" stroke-width="2.4" opacity=".75"/>'
def hoshi_b(sp):
  k='y' if sp else 'n';a,b,ink,c2=HO[k];rnd=random.Random(k);o=sky(k,'back'+k,.5);cy=CH/2
  for y,s in((62,1),(CH-62,-1)):
    for i in range(5):# 月の満ち欠け
      x=MX+(i-2)*56;r=17;q=(i-2)/2;o+=f'<circle cx="{x}" cy="{y}" r="{r}" fill="#fff" opacity=".22"/>'
      m=uid();o+=f'<mask id="{m}"><circle cx="{x}" cy="{y}" r="{r}" fill="#fff"/>'+(f'<circle cx="{x+(r*1.15 if q<0 else -r*1.15)*(1.15-abs(q))*(1 if abs(q)<1 else 4):.1f}" cy="{y}" r="{r}" fill="#000"/>' if q else '')+f'</mask><circle cx="{x}" cy="{y}" r="{r}" fill="{ink}" mask="url(#{m})"/>'
  o+=orbit(MX,cy,134,ink,rnd)+glow(lambda c:icon(HANDS,MX,cy,4.4,c),c2)+icon(HANDS,MX,cy,4.4,ink)
  return o+f'<rect x="8" y="8" width="{CW-16}" height="{CH-16}" rx="21" fill="none" stroke="{ink}" stroke-width="2.4" opacity=".75"/>'
# ---------------- ポップ ----------------
PO=dict(n=('#2d3a8c','#5566d6','#ffc62e','#ff5d8f'),r=('#ff4d3d','#ff8a5c','#ffe14d','#7a1fd1'),b=('#1f8bff','#6cc6ff','#ffe14d','#ff5d8f'),g=('#12b76a','#7be39a','#ffe14d','#1f6bff'),y=('#ffb81f','#ffdf6b','#ff4d6d','#2d3a8c'))
IK='#1b1b3a'
def geo(k,seed):
  a,b,c,d=PO[k];rnd=random.Random(seed);o=f'<rect width="{CW}" height="{CH}" fill="{a}"/>'
  body={'n':(44,44,f'<circle cx="11" cy="11" r="8" fill="{b}"/><circle cx="33" cy="33" r="8" fill="{b}"/>',''),'r':(46,46,f'<rect width="23" height="46" fill="{b}"/>','rotate(45)'),
   'b':(48,32,f'<path d="M-4,20 L12,4 L36,28 L52,12" fill="none" stroke="{b}" stroke-width="9" stroke-linejoin="miter"/>',''),'g':(56,56,f'<rect width="28" height="28" fill="{b}"/><rect x="28" y="28" width="28" height="28" fill="{b}"/>','rotate(45)'),
   'y':(54,48,f'<path d="M0,48 L27,0 L54,48Z" fill="{b}"/>','')}[k];o+=pat(*body[:3],1,body[3])
  return o
def confetti(k,seed,spots):
  a,b,c,d=PO[k];rnd=random.Random(seed);o=''
  for n,(x,y) in enumerate(spots):
    r=rnd.uniform(15,21);t=rnd.uniform(0,90);f=[c,d,'#fff'][n%3];s=f'stroke="{IK}" stroke-width="4.5" stroke-linejoin="round"'
    o+=f'<g transform="translate({x} {y}) rotate({t:.0f})">'+[f'<circle r="{r*.8:.1f}" fill="{f}" {s}/>',f'<path d="M0,{-r:.1f} L{r*.9:.1f},{r*.6:.1f} L{-r*.9:.1f},{r*.6:.1f}Z" fill="{f}" {s}/>',f'<rect x="{-r*.7:.1f}" y="{-r*.7:.1f}" width="{r*1.4:.1f}" height="{r*1.4:.1f}" rx="3" fill="{f}" {s}/>',f'<path d="M{-r},-5 H-5 V{-r} H5 V-5 H{r} V5 H5 V{r} H-5 V5 H{-r}Z" fill="{f}" {s}/>'][(n+len(seed))%4]+'</g>'
  return o
def burst(cx,cy,R,n,q):return 'M'+' L'.join(f'{cx+(R if t%2==0 else R*q)*math.sin(t*math.pi/n):.1f},{cy-(R if t%2==0 else R*q)*math.cos(t*math.pi/n):.1f}' for t in range(2*n))+'Z'
def pop(id_):
  nm,k,ic=DEF[id_];k=T[k];a,b,c,d=PO[k];o=geo(k,id_)
  p=burst(MX,MY,158,14,.82);o+=f'<path d="{p}" transform="translate(7 9)" fill="{IK}"/><path d="{p}" fill="{c}" stroke="{IK}" stroke-width="6" stroke-linejoin="round"/><circle cx="{MX}" cy="{MY}" r="106" fill="#fff" stroke="{IK}" stroke-width="6"/>'
  o+=icon(ic,MX,MY,3.7,a if k!='y' else d)
  o+=confetti(k,id_,[(36,38),(CW-38,42),(34,296),(CW-36,290)])
  o+=f'<path d="M0,402 L{CW},390 V{CH} H0Z" fill="{IK}"/>'
  o+=txt(nm,MX,352,{2:98,3:84}[len(nm)],'#fff',f'stroke="{IK}" stroke-width="20" stroke-linejoin="round" paint-order="stroke"')
  t=FX[id_];return o+f'<rect x="16" y="418" width="{CW-32}" height="82" rx="16" fill="{c if k!="y" else "#fff"}"/>'+txt(t,MX,459,min(50,300/tw(t)),IK)
def pop_b(sp):
  k='y' if sp else 'n';a,b,c,d=PO[k];cy=CH/2;o=geo(k,'b')+confetti(k,'bk',[(52,56),(CW-52,60),(CW/2,64),(54,CH-58),(CW-54,CH-56),(CW/2,CH-62)])
  p=burst(MX,cy,176,14,.84);o+=f'<path d="{p}" transform="translate(7 9)" fill="{IK}"/><path d="{p}" fill="{c}" stroke="{IK}" stroke-width="6" stroke-linejoin="round"/><circle cx="{MX}" cy="{cy}" r="124" fill="#fff" stroke="{IK}" stroke-width="6"/>'
  return o+icon(HANDS,MX,cy,4.2,a if not sp else d)
if __name__=='__main__':
  ids=[d[0] for d in defs]+['back_b','back_s']
  for name,f,bk in(('wa',wa,wa_b),('hoshi',hoshi,hoshi_b),('pop',pop,pop_b)):
    o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="4" stdDeviation="5" flood-color="#140a20" flood-opacity=".45"/></filter>'
    for n,id_ in enumerate(ids):
      x=(n%5+.5)*2048/5-CW/2;y=(n//5+.5)*2048/3-CH/2
      o+=f'<svg x="{x:.2f}" y="{y:.2f}" width="{CW}" height="{CH}" viewBox="0 0 {CW} {CH}">'+(bk(id_=='back_s') if id_[:4]=='back' else f(id_))+'</svg>'
    open(f'patt_{name}.html','w').write(f'<style>{FT} body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" style="display:block">{o}</svg>')
