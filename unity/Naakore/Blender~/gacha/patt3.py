# カードの柄 第3弾：ガチャの新柄7種（チェック・キャンディ・もみじ・音符・稲妻・黄金・極彩）
import patt2
from patt2 import *
def b_check(k,s,c):
  a,b,d,h=c;o=grad(mix(a,'#ffffff',.25),a,.3,1);w=62
  o+=pat(w*2,w*2,f'<rect width="{w}" height="{w*2}" fill="{b}" opacity=".45"/><rect width="{w*2}" height="{w}" fill="{b}" opacity=".45"/><path d="M{w*1.5},0V{w*2}M0,{w*1.5}H{w*2}" stroke="{h}" stroke-width="5" opacity=".9"/><path d="M{w*.5},0V{w*2}M0,{w*.5}H{w*2}" stroke="#fff" stroke-width="2.5" opacity=".55"/>',1,'rotate(45) scale(.92)')
  return o+pat(5,5,'<path d="M0,5L5,0" stroke="#fff" stroke-width="1.1"/>',.22)
def b_candy(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=f'<rect width="{CW}" height="{CH}" fill="{mix(a,"#ffffff",.45)}"/>'+pat(70,70,f'<rect width="35" height="70" fill="{mix(a,"#ffffff",.12)}"/>',1,'rotate(32)')
  spots=[(52,60,38),(316,70,44),(38,232,30),(336,238,32),(60,392,36),(310,398,40),(182,30,24)]
  for x,y,q in spots:
    t=r.uniform(0,360);sw=''.join(f'<path d="M0,0 Q{q*.55*math.cos(j*math.tau/6+.6):.1f},{q*.55*math.sin(j*math.tau/6+.6):.1f} {q*math.cos(j*math.tau/6):.1f},{q*math.sin(j*math.tau/6):.1f} A{q},{q} 0 0 1 {q*math.cos((j+.5)*math.tau/6):.1f},{q*math.sin((j+.5)*math.tau/6):.1f} Q{q*.55*math.cos((j+.5)*math.tau/6+.6):.1f},{q*.55*math.sin((j+.5)*math.tau/6+.6):.1f} 0,0Z" fill="{b}"/>' for j in range(6))
    o+=f'<g transform="translate({x} {y}) rotate({t:.0f})" filter="url(#sh)"><rect x="-4" y="{q-3}" width="8" height="{q*1.5:.0f}" rx="4" fill="#fff"/><circle r="{q}" fill="{h}"/>{sw}<circle r="{q}" fill="none" stroke="#fff" stroke-width="4"/><path d="M{-q*.6:.1f},{-q*.35:.1f}A{q*.7:.1f},{q*.7:.1f} 0 0 1 {-q*.1:.1f},{-q*.68:.1f}" stroke="#fff" stroke-width="5" stroke-linecap="round" fill="none" opacity=".85"/></g>'
  for _ in range(46):
    x,y=r.uniform(0,CW),r.uniform(0,CH);o+=f'<rect x="{x:.0f}" y="{y:.0f}" width="15" height="5" rx="2.5" transform="rotate({r.uniform(0,180):.0f} {x:.0f} {y:.0f})" fill="{r.choice(["#ff7fae","#ffd35a","#7fd8ff","#8be8a8","#c9a0ff","#ffffff"])}"/>'
  return o
def leaf(q):
  P=[];L=[(0,1.0),(17,.42),(33,.86),(48,.36),(72,.78),(92,.30),(118,.60),(145,.18),(172,.16)]
  pts=[(t,r_) for t,r_ in L]+[(360-t,r_) for t,r_ in reversed(L) if t]
  return 'M'+' L'.join(f'{q*r_*math.sin(math.radians(t)):.1f},{-q*r_*math.cos(math.radians(t)):.1f}' for t,r_ in pts)+'Z'
def b_momiji(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=grad(mix(b,'#000000',.15),mix(b,'#000000',.5),.3,1)+blob(sd(s),a,.35,'.01',3,-1.4)
  for n in range(46):
    q=r.uniform(20,58) if n>12 else r.uniform(50,84);col=r.choice([a,h,mix(a,h,.5),mix(a,b,.4),'#ffb030','#e8501c']);x,y=r.uniform(0,CW),r.uniform(0,CH)
    o+=f'<g transform="translate({x:.0f} {y:.0f}) rotate({r.uniform(0,360):.0f})" opacity="{.55+.45*n/46:.2f}" filter="url(#sh)"><path d="{leaf(q)}" fill="{col}" stroke="{mix(col,"#ffffff",.4)}" stroke-width="1.5" stroke-linejoin="round"/>'+''.join(f'<path d="M0,{q*.1:.1f}L{q*e*math.sin(math.radians(t)):.1f},{-q*e*math.cos(math.radians(t)):.1f}" stroke="{mix(col,"#000000",.3)}" stroke-width="1.6" opacity=".7"/>' for t,e in((0,.85),(33,.7),(-33,.7),(72,.62),(-72,.62),(180,.42)))+'</g>'
  return o
def b_onpu(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=grad(mix(a,'#ffffff',.15),b,.25,1)
  for j,(y0,am) in enumerate(((70,34),(250,-40),(430,30))):
    for l in range(5):
      y=y0+l*13;o+=f'<path d="M-10,{y} C90,{y-am*2} 190,{y+am*2} 290,{y} S{CW+60},{y-am} {CW+90},{y}" fill="none" stroke="{h}" stroke-width="2.4" opacity=".6"/>'
  N=['M0,0 A11,8 -20 1 0 21,-5 V-50 C30,-38 40,-36 36,-18 C52,-42 30,-52 21,-74 V-12 A11,8 -20 0 0 0,0Z','M0,0 A10,7.5 -20 1 0 19,-5 V-46 L55,-54 V-18 A10,7.5 -20 1 0 60,-8 V-76 L15,-64 V-11 A10,7.5 -20 0 0 0,0Z']
  for n in range(20):
    x,y,q=r.uniform(-10,CW-20),r.uniform(40,CH),r.uniform(.6,1.45);col=r.choice(['#ffffff',h,h]);o+=f'<path d="{r.choice(N)}" transform="translate({x:.0f} {y:.0f}) rotate({r.uniform(-22,22):.0f}) scale({q:.2f})" fill="{col}" filter="url(#sh)"/>'
  return o
def bolt_(r,x0,y0,x1,y1,n=9,j=34):
  p=[(x0,y0)]
  for i in range(1,n):t=i/n;p.append((x0+(x1-x0)*t+r.uniform(-j,j),y0+(y1-y0)*t+r.uniform(-j*.3,j*.3)))
  return p+[(x1,y1)]
def b_kami(k,s,c):
  a,b,d,h=c;r=random.Random(s);dk=mix(b,'#03020c',.55);o=grad(mix(b,a,.25),dk,.3,.95)+blob(sd(s),a,.5,'.007 .012',4,-1.8)
  d_=lambda P:'M'+' L'.join(f'{x:.0f},{y:.0f}' for x,y in P);main=[];sub=[]
  for x0,x1 in((60,10),(300,372),(200,60),(20,230),(350,250)):
    P=bolt_(r,x0,-10,x1,CH+10);main.append(d_(P))
    for q in(2,4,6):x,y=P[q];sub.append(d_(bolt_(r,x,y,x+r.uniform(-120,120),y+r.uniform(50,130),5,16)))
  M=' '.join(main);S=' '.join(sub);o+=glow(lambda q:f'<path d="{M}" fill="none" stroke="{q}" stroke-width="9" stroke-linejoin="round"/>',a,12)+f'<path d="{S}" fill="none" stroke="{h}" stroke-width="2.2" opacity=".85"/><path d="{M}" fill="none" stroke="{h}" stroke-width="7" stroke-linejoin="round"/><path d="{M}" fill="none" stroke="#fff" stroke-width="3" stroke-linejoin="round"/>'
  return o
def b_kin(k,s,c):
  a,b,d,h=c;r=random.Random(s);o=''
  for y in range(-1,9):
    for x in range(-1,7):
      q=66;l=r.random();col=mix('#b87a1c','#ffe9a0',l);i,df=lg([(0,mix(col,'#ffffff',.35)),(1,mix(col,'#8a5208',.25))],0,0,1,1);o+=df+f'<rect x="{x*q+(y%2)*20}" y="{y*q}" width="{q+1}" height="{q+1}" fill="url(#{i})"/>'
  o+=blob(sd(s),'#fff6cc',.6,'.03 .05',4,-2)+blob(sd(s)+5,'#7a4a08',.4,'.02',4,-2.1)
  # 漆の色の大きな波と金の線
  for j,(y,op) in enumerate(((-10,1),(395,1))):
    for x in range(-1,6):
      for q,cc in((58,mix(b,'#000000',.35)),(47,'#e8b84a'),(43,mix(a,'#000000',.15)),(31,'#e8b84a'),(27,mix(b,'#000000',.2)),(14,'#ffe9a0')):o+=f'<circle cx="{x*88+(j%2)*44}" cy="{y}" r="{q}" fill="{cc}"/>'
  return o
def b_goku(k,s,c):
  import colorsys;r=random.Random(s);ofs=dict(n=.65,r=0,b=.52,g=.36,y=.12)[k];hx=lambda h,l,sa=1:'#%02x%02x%02x'%tuple(int(255*v) for v in colorsys.hls_to_rgb(h%1,l,sa));o=f'<rect width="{CW}" height="{CH}" fill="#0a0418"/>';cy=MY if not s.startswith('back') else CH/2
  for ring in range(7,0,-1):
    n=24;R=ring*62
    for j in range(n):
      t0=j*math.tau/n+ring*.21;t1=t0+math.tau/n*1.5;tm=(t0+t1)/2;h_=ofs+j/n+ring*.07;P=lambda R_,t:f'{MX+R_*math.cos(t):.1f},{cy+R_*math.sin(t):.1f}'
      o+=f'<path d="M{P(R*.35,t0)} Q{P(R*.95,t0-.12)} {P(R*1.05,tm)} Q{P(R*.8,t1)} {P(R*.35,t0)}Z" fill="{hx(h_,.42+.08*(ring%2))}" stroke="{hx(h_,.84)}" stroke-width="1.6"/>'
  for _ in range(60):
    x,y,q=r.uniform(0,CW),r.uniform(0,CH),r.uniform(2,11);o+=f'<path transform="translate({x:.0f} {y:.0f})" d="M0,{-q:.1f} Q{q*.12:.1f},{-q*.12:.1f} {q:.1f},0 Q{q*.12:.1f},{q*.12:.1f} 0,{q:.1f} Q{-q*.12:.1f},{q*.12:.1f} {-q:.1f},0 Q{-q*.12:.1f},{-q*.12:.1f} 0,{-q:.1f}Z" fill="#fff" opacity="{r.uniform(.6,1):.2f}"/>'
  return o
PA=pal(('#7f95ea','#4358b8','#2a3684','#e8eeff'),('#ff8b8b','#e04a5a','#a81f34','#ffeaea'),('#7cc6f8','#2f86d8','#1d5aa8','#e8f7ff'),('#86d8a0','#2f9c68','#1c6a44','#eaffef'),('#ffd070','#ee9a2c','#8a4300','#fff6d8'))
RB=pal(*[('#ff4fd8','#1a0838','#5a1a9a','#fff2a8')]*5)
SKIN.update(
 check=('チェック',b_check,PA,dict(shape='circle',dark=0,plate='#ffffff',line='#ffffff')),
 candy=('キャンディ',b_candy,PA,dict(shape='star',dark=0,plate='#fffafc',line='#ffffff')),
 momiji=('もみじ',b_momiji,B0,dict(shape='circle',dark=0,plate='#fff7e8')),
 onpu=('音符',b_onpu,B0,dict(shape='oct',dark=0,plate='#fffef6',line='#ffffff')),
 kaminari=('稲妻',b_kami,NE,dict(shape='hex',dark=1,glow=1,line='h')),
 kin=('黄金',b_kin,B0,dict(shape='oct',dark=0,plate='#fff6d8')),
 gokusai=('極彩',b_goku,RB,dict(shape='star',dark=1,glow=1)))
if __name__=='__main__':
  ids=[d[0] for d in defs]+['back_b','back_s'];import sys
  for name in sys.argv[1:] or ['check','candy','momiji','onpu','kaminari','kin','gokusai']:
    jp,F,C,st=SKIN[name];o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="4" stdDeviation="5" flood-color="#140a20" flood-opacity=".45"/></filter>'
    for n,id_ in enumerate(ids):o+=f'<svg x="{(n%5+.5)*2048/5-CW/2:.2f}" y="{(n//5+.5)*2048/3-CH/2:.2f}" width="{CW}" height="{CH}" viewBox="0 0 {CW} {CH}">{card_(id_,F,C,st)}</svg>'
    open(f'patt_{name}.html','w').write(f'<style>{FT} body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" style="display:block">{o}</svg>')
