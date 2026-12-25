import vt
from cards import *
U=100 # 1マス=100
def Xp(x):return (x+9)*U
def Zp(z):return (7.5-z)*U
MATS=dict(
 pink=dict(a='#ffc9e6',b='#e58ac8',c='#8d4fae',edge='#4b2468',girls=['purple','green','red','navy'],h='#fff0fa',mo='heart'),
 sky=dict(a='#c4f3ff',b='#62bdea',c='#3569bd',edge='#1b3a7a',girls=['navy','red','green','purple'],h='#f2fdff',mo='star'))
def mat(k):
  m=MATS[k];w,h=1800,1350
  i,d=rg([(0,m['a']),(.45,m['b']),(.8,m['c']),(1,m['edge'])],f'cx="{Xp(0)}" cy="{Zp(.6)}" r="{950}" gradientUnits="userSpaceOnUse"')
  o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="5" stdDeviation="9" flood-color="#2a1048" flood-opacity=".4"/></filter>'+d+f'<rect width="{w}" height="{h}" fill="url(#{i})"/>'
  cx,cy=Xp(0),Zp(0);ray=''
  for n in range(28):
    t=n*math.tau/28;q=.055;ray+=f'M{cx},{cy} L{cx+1300*math.cos(t-q):.0f},{cy+1300*math.sin(t-q):.0f} L{cx+1300*math.cos(t+q):.0f},{cy+1300*math.sin(t+q):.0f}Z '
  o+=f'<path d="{ray}" fill="#fff" opacity=".1"/>'
  for r in range(-1,16):
    for c in range(-1,20):
      x=c*104+(r%2)*52;y=r*96+20;o+=heart(x,y,17,m['h'],.2,-14 if(r+c)%2 else 14) if m['mo']=='heart' else f'<path transform="translate({x} {y}) rotate({(r*7+c*13)%40-20}) scale(1.5)" d="M0,-14 L4,-5 14,-4 6.5,2.5 9,13 0,7.5 -9,13 -6.5,2.5 -14,-4 -4,-5Z" fill="{m["h"]}" opacity=".22" stroke="{m["h"]}" stroke-width="3" stroke-linejoin="round"/>'
  o+=f'<circle cx="{cx}" cy="{cy}" r="395" fill="none" stroke="{m["h"]}" stroke-width="5" opacity=".55"/><circle cx="{cx}" cy="{cy}" r="412" fill="none" stroke="{m["h"]}" stroke-width="2.5" stroke-dasharray="3 12" stroke-linecap="round" opacity=".6"/>'
  # (拡大, 頭の上のy, 顔の中心x, 消え始め, 消え終わり)
  G4=dict(purple=(.52,4,372,450,590),green=(.5,34,405,640,860),navy=(.54,18,415,620,840),red=(.40,0,400,600,730))
  for n,(g,x,zt) in enumerate(zip([],(-3.8,3.8,-6.6,6.6),(5.25,5.25,1.9,1.9))):
    s,ty,fx,f0,f1=G4[g];gi,gd=lg([(0,'#fff'),((f0)/1248,'#fff'),(f1/1248,'#000')])
    o+=gd+f'<mask id="mk{n}" maskUnits="userSpaceOnUse" x="0" y="0" width="832" height="1248"><rect width="832" height="1248" fill="url(#{gi})"/></mask><g filter="url(#sh)"><g transform="translate({Xp(x)-fx*s:.1f} {Zp(zt)-ty*s:.1f}) scale({s})"><g mask="url(#mk{n})"><image href="file:///home/claude/skin/ai/{g}_cut.png" width="832" height="1248"/></g></g></g>'
  rnd=random.Random(k)
  for n in range(46):
    x,z=rnd.uniform(-8.5,8.5),rnd.uniform(-5.6,7)
    if abs(x)<2.3 and abs(z)<3 or abs(abs(x)-3.7)<.9 and 2<z<4.9:continue
    o+=star(Xp(x),Zp(z),rnd.uniform(7,22),rnd.uniform(.5,.95))
  # 盤の影
  o+=f'<filter id="bl"><feGaussianBlur stdDeviation="16"/></filter><g filter="url(#bl)" fill="#2a1048" opacity=".5"><rect x="{Xp(-1.9)}" y="{Zp(2.6)}" width="390" height="535" rx="40"/><rect x="{Xp(-3.8)}" y="{Zp(1.8)}" width="160" height="210" rx="24"/><rect x="{Xp(2.1)}" y="{Zp(1.2)}" width="160" height="210" rx="24"/></g>'
  for t,x,z in(('山札',-3.05,2.08),('すて札',2.85,-1.12)):o+=f'<text x="{Xp(x)}" y="{Zp(z)+(0 if z>0 else 14)}" font-family="MR" font-size="27" text-anchor="middle" fill="#fff" stroke="{m["edge"]}" stroke-width="7" stroke-linejoin="round" paint-order="stroke">{t}</text>'
  open(f'mat_{k}.html','w').write(f'<style>{FT} body{{margin:0}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" viewBox="0 0 {w} {h}" preserveAspectRatio="none" style="display:block">{o}</svg>')
for k in MATS:mat(k)
# キャラだけの絵（盤の左右に、選んだキャラを重ねて出す）。1マス 4.8×4.8、上端が z=5.4、顔の中心が真ん中
G4=dict(navy=(.54,18,415,620,840),red=(.50,0,400,600,730),green=(.5,34,405,640,860),purple=(.52,4,372,450,590))
o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="5" stdDeviation="9" flood-color="#2a1048" flood-opacity=".4"/></filter>'
for n,(g,(s,ty,fx,f0,f1)) in enumerate(G4.items()):
  gi,gd=lg([(0,'#fff'),((f0)/1248,'#fff'),(f1/1248,'#000')])
  o+=gd+f'<mask id="mk{n}" maskUnits="userSpaceOnUse" x="0" y="0" width="832" height="1248"><rect width="832" height="1248" fill="url(#{gi})"/></mask><svg x="{n%2*1024}" y="{n//2*1024}" width="1024" height="1024" viewBox="0 0 480 480"><g filter="url(#sh)"><g transform="translate({240-fx*s:.1f} {15-ty*s:.1f}) scale({s})"><g mask="url(#mk{n})"><image href="file:///home/claude/skin/ai/{g}_cut.png" width="832" height="1248"/></g></g></g></svg>'
open('mat_chars.html','w').write(f'<style>body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" style="display:block">{o}</svg>')
