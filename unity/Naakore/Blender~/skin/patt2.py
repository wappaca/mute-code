# 絵柄だけのカード 第2弾 10種。共通の並べ方（記号の台・名前・効果）＋柄ごとの背景
from patt import *
E_=lambda d,f,ex='':f'<path d="{d}" fill="{f}" {ex}/>'
def pal(n,r,b,g,y):return dict(n=n,r=r,b=b,g=g,y=y)
def blob(seed,f,op,bf='.012',c=3.2,k=-1.5):
  i=uid();v=[int(f[j:j+2],16)/255 for j in(1,3,5)];return f'<filter id="{i}" x="0" y="0" width="100%" height="100%" color-interpolation-filters="sRGB"><feTurbulence type="fractalNoise" baseFrequency="{bf}" numOctaves="4" seed="{seed}"/><feColorMatrix values="0 0 0 0 {v[0]:.3f} 0 0 0 0 {v[1]:.3f} 0 0 0 0 {v[2]:.3f} {c} 0 0 0 {k}"/></filter><rect width="{CW}" height="{CH}" filter="url(#{i})" opacity="{op}"/>'
sd=lambda s:sum(ord(c)*(i+3) for i,c in enumerate(s))%900+1
# ---- 背景（k=色, s=種, c=色の組）
def b_sakura(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=grad(a,b,.3,.95)
  def pet(x,y,q,t,op):return f'<path transform="translate({x:.0f} {y:.0f}) rotate({t:.0f}) scale({q:.2f})" d="M0,10 C-9,3 -8,-8 -3,-11 L0,-7 L3,-11 C8,-8 9,3 0,10Z" fill="{h}" opacity="{op:.2f}"/>'
  def fl(x,y,q,t,op):return ''.join(f'<g transform="translate({x:.0f} {y:.0f}) rotate({t+j*72:.0f})">{pet(0,-10*q,q,0,op)}</g>' for j in range(5))+f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{3.2*q:.1f}" fill="{b}" opacity="{op:.2f}"/>'
  for _ in range(16):o+=fl(r.uniform(0,CW),r.uniform(0,CH),r.uniform(1.1,2.7),r.uniform(0,72),r.uniform(.35,.95))
  for _ in range(34):o+=pet(r.uniform(0,CW),r.uniform(0,CH),r.uniform(.6,1.2),r.uniform(0,360),r.uniform(.4,.9))
  return o
def b_yuki(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=grad(a,b,.35,.9)
  def snow(x,y,q,t,op):
    p=''.join(f'<g transform="rotate({j*60})"><path d="M0,0 V-20 M0,-8 L-5,-13 M0,-8 L5,-13 M0,-14 L-4,-18 M0,-14 L4,-18"/></g>' for j in range(6));return f'<g transform="translate({x:.0f} {y:.0f}) rotate({t:.0f}) scale({q:.2f})" stroke="{h}" stroke-width="2.2" stroke-linecap="round" fill="none" opacity="{op:.2f}">{p}</g>'
  for _ in range(18):o+=snow(r.uniform(0,CW),r.uniform(0,CH),r.uniform(.6,2),r.uniform(0,60),r.uniform(.35,.95))
  for _ in range(60):o+=f'<circle cx="{r.uniform(0,CW):.0f}" cy="{r.uniform(0,CH):.0f}" r="{r.uniform(1,4):.1f}" fill="#fff" opacity="{r.uniform(.3,.8):.2f}"/>'
  return o
def b_neon(k,s,c):
  a,b,d,h=c;o=f'<rect width="{CW}" height="{CH}" fill="{b}"/>';hy=268
  i,df=lg([(0,a,0),(1,a,.55)]);o+=df+f'<rect width="{CW}" height="{hy}" fill="url(#{i})"/>'
  g=''.join(f'M{MX+(j)*26},{hy} L{MX+j*120},{CH} ' for j in range(-12,13))+''.join(f'M0,{hy+260*(q/9)**2.1:.0f} H{CW} ' for q in range(10))
  sun=''.join(f'<rect x="0" y="{y}" width="{CW}" height="{w}" fill="{b}"/>' for y,w in((190,5),(212,7),(236,10)))
  i2,d2=lg([(0,h),(1,a)]);o+=d2+f'<clipPath id="ns{i}"><rect width="{CW}" height="{hy}"/></clipPath><g clip-path="url(#ns{i})"><circle cx="{MX}" cy="{MY+4}" r="156" fill="url(#{i2})" opacity=".85"/>{sun}</g>'
  P=lambda c_:f'<path d="{g}" stroke="{c_}" stroke-width="2.2" fill="none"/>';return o+glow(P,a,5)+P(h)
def b_umi(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=grad(h,b,.0,1.05);o+=''.join(f'<path d="M{MX+q*70-20},0 L{MX+q*150-60},{CH} L{MX+q*150+20},{CH} L{MX+q*70+14},0Z" fill="#fff" opacity=".12"/>' for q in range(-3,4))
  for j in range(5):
    y=300+j*46;p=f'M-40,{y} '+''.join(f'q20,-26 40,0 t40,0 ' for _ in range(6))+f'V{CH+20} H-40Z';o+=E_(p,mix(a,b,j/5),f'opacity=".75" transform="translate({j%2*-20} 0)"')
  for _ in range(34):
    x,y,q=r.uniform(0,CW),r.uniform(0,CH),r.uniform(3,15);o+=f'<circle cx="{x:.0f}" cy="{y:.0f}" r="{q:.1f}" fill="#fff" fill-opacity=".16" stroke="#fff" stroke-width="1.8" opacity=".8"/><circle cx="{x-q*.35:.0f}" cy="{y-q*.35:.0f}" r="{q*.22:.1f}" fill="#fff"/>'
  return o
def b_honoo(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=grad(mix(b,'#000000',.25),mix(b,'#000000',.6),.6,.9)
  for j,(col,base,amp) in enumerate(((b,120,120),(a,210,110),(mix(a,h,.5),310,95),(h,410,70))):
    p=f'M-10,{CH+10} ';x=-10;up=[]
    while x<CW+20:
      w=r.uniform(34,62);t=base+r.uniform(-amp*.6,amp*.6);p+=f'L{x:.0f},{base+80:.0f} C{x+w*.1:.0f},{base+20:.0f} {x+w*.75:.0f},{t+40:.0f} {x+w*.45:.0f},{t-30:.0f} C{x+w*1.05:.0f},{t+30:.0f} {x+w*.9:.0f},{base+40:.0f} {x+w:.0f},{base+80:.0f} ';x+=w
    o+=E_(p+f'L{CW+20},{CH+10}Z',col,'opacity=".92"')
  for _ in range(30):o+=f'<circle cx="{r.uniform(0,CW):.0f}" cy="{r.uniform(0,330):.0f}" r="{r.uniform(1.2,4):.1f}" fill="{h}" opacity="{r.uniform(.5,1):.2f}"/>'
  return o
def vor(k,s,n):
  from scipy.spatial import Voronoi
  r=random.Random(s);p=[(r.uniform(-60,CW+60),r.uniform(-60,CH+60)) for _ in range(n)];p+=[(-900,-900),(1400,-900),(-900,1500),(1400,1500)];v=Voronoi(p);return [([tuple(v.vertices[j]) for j in v.regions[v.point_region[i]]],p[i]) for i in range(n) if -1 not in v.regions[v.point_region[i]]]
def b_glass(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=f'<rect width="{CW}" height="{CH}" fill="{b}"/>'
  for q,(x,y) in vor(k,s,62):
    t=r.random();col=mix(a,h,t) if t<.6 else mix(a,b,(t-.6)*2);i,df=rg([(0,mix(col,'#ffffff',.45)),(1,col)],f'cx="{x:.0f}" cy="{y:.0f}" r="52" gradientUnits="userSpaceOnUse"');o+=df+E_('M'+' L'.join(f'{u:.1f},{w:.1f}' for u,w in q)+'Z',f'url(#{i})','stroke="#17131f" stroke-width="6" stroke-linejoin="round"')
  return o
def b_gem(k,s,c):
  a,b,d,h=c;r=random.Random(s);o='';G=[[(x*61-1+(r.uniform(-20,20) if 0<x<6 else 0),y*66-3+(r.uniform(-20,20) if 0<y<8 else 0)) for x in range(7)] for y in range(9)]
  for y in range(8):
    for x in range(6):
      q=[G[y][x],G[y][x+1],G[y+1][x+1],G[y+1][x]]
      for t in((0,1,2),(0,2,3)) if (x+y)%2 else ((0,1,3),(1,2,3)):
        l=r.random();col=mix(b,a,l*1.6) if l<.62 else mix(a,h,(l-.62)*2.4);o+=E_('M'+' L'.join(f'{q[j][0]:.1f},{q[j][1]:.1f}' for j in t)+'Z',col,f'stroke="{h}" stroke-width=".9" stroke-opacity=".55"')
  return o
def b_marble(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=grad(mix(a,'#ffffff',.12),a,.3,1)+blob(sd(s),b,.75,'.009 .014',4,-1.7)+blob(sd(s)+77,'#ffffff',.35,'.012 .007',4,-2);gi,gd=gold();o+=gd
  for j in range(5):
    x,y=r.choice([(-10,r.uniform(0,CH)),(r.uniform(0,CW),-10)]);p=f'M{x:.0f},{y:.0f}'
    while x<CW+20 and y<CH+20:x+=r.uniform(18,46);y+=r.uniform(14,54);p+=f' L{x:.0f},{y:.0f}'
    o+=f'<path d="{p}" fill="none" stroke="url(#{gi})" stroke-width="{r.uniform(1.5,5):.1f}" stroke-linejoin="round"/>'
  return o
def b_pixel(k,s,c):
  a,b,d,h=c;r=random.Random(s);u=18;o=f'<rect width="{CW}" height="{CH}" fill="{a}"/>'
  for y in range(29):
    for x in range(21):
      t=y/29+r.uniform(-.16,.16);col=h if t<.12 else a if t<.42 else mix(a,b,.5) if t<.7 else b;o+=f'<rect x="{x*u}" y="{y*u}" width="{u+.4}" height="{u+.4}" fill="{col}"/>'
  for bx,by in((1,2),(15,1),(0,12),(17,13)):
    for j,row in enumerate(('0110','1111','1111','0110') if (bx+by)%2 else ('0100','1110','0100')):o+=''.join(f'<rect x="{(bx+i)*u}" y="{(by+j)*u}" width="{u}" height="{u}" fill="#fff" opacity=".85"/>' for i,v in enumerate(row) if v=='1')
  return o
def b_retro(k,s,c):
  a,b,d,h=c;o=f'<rect width="{CW}" height="{CH}" fill="{b}"/>'
  for n in range(24):
    t=n*math.tau/24;q=math.pi/48*2
    o+=E_(f'M{MX},{MY} L{MX+700*math.cos(t-q):.0f},{MY+700*math.sin(t-q):.0f} L{MX+700*math.cos(t+q):.0f},{MY+700*math.sin(t+q):.0f}Z',a if n%2 else h)
  o+=blob(sd(s),'#5a3a20',.28,'.5',2.2,-1.1)
  return o
# ---- 並べ方。st: 台の形, 記号の色, 名前の色/ふち, 帯
def card_(id_,F,C,st):
  back_=id_[:4]=='back';k=('y' if id_=='back_s' else 'n') if back_ else T[DEF[id_][1]];c=C[k];a,b,d,h=c;o=F(k,id_,c);gi,gd=gold();o+=gd;cy=CH/2 if back_ else MY;R=136 if back_ else 116
  ic=HANDS if back_ else DEF[id_][2];S=4.3 if back_ else 3.6;ln=st.get('line') or f'url(#{gi})'
  if ln=='h':ln=h
  dk=st['dark'];pf=mix(b,'#000000',.45) if dk else st.get('plate','#ffffff');inkc=h if dk else d
  if not back_:
    i,df=lg([(0,mix(b,'#000000',.35),0),(.38,mix(b,'#000000',.35),.72),(1,mix(b,'#000000',.45),.95)]);o+=df+f'<rect y="282" width="{CW}" height="{CH-282}" fill="url(#{i})"/>'
  sh=st['shape'];ex=f'fill="{pf}" fill-opacity="{.82 if dk else 1}" stroke="{ln}" stroke-width="6" stroke-linejoin="round"'
  poly=lambda n,r0,r1=None,t0=0:'M'+' L'.join(f'{MX+(r0 if j%2==0 or not r1 else r1)*math.sin(t0+j*math.tau/n):.1f},{cy-(r0 if j%2==0 or not r1 else r1)*math.cos(t0+j*math.tau/n):.1f}' for j in range(n))+'Z'
  p={'circle':f'<circle cx="{MX}" cy="{cy}" r="{R}" {ex}/>','hex':f'<path d="{poly(6,R*1.1)}" {ex}/>','oct':f'<path d="{poly(8,R*1.08,None,math.pi/8)}" {ex}/>','dia':f'<path d="{poly(4,R*1.32)}" {ex}/>','star':f'<path d="{poly(24,R*1.12,R*1.0)}" {ex}/>','sq':f'<rect x="{MX-R}" y="{cy-R}" width="{2*R}" height="{2*R}" {ex}/>'}[sh];o+=f'<g filter="url(#sh)">{p}</g>'
  if sh=='circle':o+=f'<circle cx="{MX}" cy="{cy}" r="{R-11}" fill="none" stroke="{ln}" stroke-width="2"/>'
  if sh=='dia':S*=.84
  if st.get('glow'):o+=glow(lambda q:icon(ic,MX,cy,S,q),a,8)
  o+=icon(ic,MX,cy,S,inkc)
  if back_:return o+f'<rect x="12" y="12" width="{CW-24}" height="{CH-24}" rx="{0 if sh=="sq" else 18}" fill="none" stroke="{ln}" stroke-width="5"/>'
  nm=DEF[id_][0];fs={2:94,3:80}[len(nm)];nt=lambda q,e='':txt(nm,MX,354,fs,q,e)
  if st.get('glow'):o+=glow(nt,a,7)
  o+=nt('#ffffff' if not st.get('glow') else mix(h,'#ffffff',.5),f'stroke="{mix(b,"#000000",.55)}" stroke-width="13" stroke-linejoin="round" paint-order="stroke"')
  t=FX[id_];rx=0 if sh=='sq' else {'circle':38,'star':16,'hex':12,'oct':8,'dia':4}[sh]
  o+=f'<rect x="20" y="418" width="{CW-40}" height="78" rx="{rx}" fill="#fffdf6" stroke="{ln}" stroke-width="4"/>'+txt(t,MX,457,min(48,286/tw(t)),mix(d,'#000000',.15))
  return o+f'<rect x="9" y="9" width="{CW-18}" height="{CH-18}" rx="{0 if sh=="sq" else 20}" fill="none" stroke="{ln}" stroke-width="4"/>'
B0=pal(('#4a63c8','#16205c','#1c2a70','#cdd8ff'),('#ef5a50','#8a1420','#a01824','#ffd9c8'),('#3f9cf0','#0f4a9c','#0f4a9c','#cfeeff'),('#35b57a','#0b5a3a','#0b5a3a','#d4ffe0'),('#ffb63a','#b05a08','#8a4300','#fff2b8'))
SK=pal(('#8f9be8','#3c4aa6','#2a3684','#ffd6e8'),('#ff9db0','#d8405f','#a81f42','#fff0f4'),('#9fd0ff','#3f86d8','#1d5aa8','#ffe3f0'),('#a8e0b4','#3c9a68','#1c6a44','#ffe3ee'),('#ffd58a','#e8902e','#8a4300','#fff0f2'))
NE=pal(('#5a6bff','#0c0a2c','#1c2a70','#ffd24a'),('#ff2d6f','#24061c','#a01040','#ffc0a0'),('#19b8ff','#04142e','#0f4a9c','#b8fbff'),('#1fe08a','#03201a','#0b5a3a','#d8ff9a'),('#ff9a1f','#2a0e04','#8a4300','#fff08a'))
SKIN=dict(
 sakura=('桜',b_sakura,SK,dict(shape='circle',dark=0,plate='#fff8fb')),
 yuki=('雪',b_yuki,B0,dict(shape='hex',dark=0,plate='#f6fbff',line='#ffffff')),
 neon=('ネオン',b_neon,NE,dict(shape='circle',dark=1,glow=1,line='h')),
 umi=('海',b_umi,B0,dict(shape='circle',dark=0,plate='#f4fdff',line='#ffffff')),
 honoo=('炎',b_honoo,NE,dict(shape='star',dark=1,glow=1)),
 glass=('ステンドグラス',b_glass,B0,dict(shape='oct',dark=0,plate='#fffbef',line='#17131f')),
 gem=('宝石',b_gem,B0,dict(shape='dia',dark=1,glow=1)),
 marble=('大理石',b_marble,B0,dict(shape='oct',dark=0,plate='#fffaf0')),
 pixel=('ドット絵',b_pixel,B0,dict(shape='sq',dark=0,line='#1b1b3a')),
 retro=('レトロ',b_retro,pal(('#3f5a94','#24386a','#24386a','#e8dcc0'),('#c8493a','#8a2a22','#8a2a22','#f0dcc0'),('#3f86a8','#205a78','#205a78','#ecdfc4'),('#4a8a5a','#265a38','#265a38','#ecdfc4'),('#d8942e','#9a5a10','#7a4208','#f4e4c0')),dict(shape='star',dark=0,plate='#fbf1dc')))
if __name__=='__main__':
  ids=[d[0] for d in defs]+['back_b','back_s'];import sys
  for name,(jp,F,C,st) in SKIN.items():
    if sys.argv[1:] and name not in sys.argv[1:]:continue
    o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="4" stdDeviation="5" flood-color="#140a20" flood-opacity=".45"/></filter>'
    for n,id_ in enumerate(ids):o+=f'<svg x="{(n%5+.5)*2048/5-CW/2:.2f}" y="{(n//5+.5)*2048/3-CH/2:.2f}" width="{CW}" height="{CH}" viewBox="0 0 {CW} {CH}">{card_(id_,F,C,st)}</svg>'
    open(f'patt_{name}.html','w').write(f'<style>{FT} body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" style="display:block">{o}</svg>')
