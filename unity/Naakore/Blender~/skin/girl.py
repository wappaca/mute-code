# 大人の女性キャラ（オリジナル）をSVGで描く。1枚 400x560
import math,random,colorsys
def hx(c):c=c.lstrip('#');return [int(c[i:i+2],16)/255 for i in(0,2,4)]
def mix(a,b,t):a,b=hx(a),hx(b);return '#%02x%02x%02x'%tuple(round(255*(x*(1-t)+y*t)) for x,y in zip(a,b))
def shade(c,t):# 影は青むらさき寄り、光は黄色寄り
    return mix(c,'#2a1748',t) if t>0 else mix(c,'#fff4dc',-t)
_n=[0]
def uid(p='i'):_n[0]+=1;return f'{p}{_n[0]}'
def P(d,fill='none',st=None,sw=2.2,ex=''):
    return f'<path d="{d}" fill="{fill}" '+(f'stroke="{st}" stroke-width="{sw}" stroke-linejoin="round" stroke-linecap="round" ' if st else '')+ex+'/>'
def lg(stops,x1=0,y1=0,x2=0,y2=1,units=''):
    i=uid('g');s=''.join(f'<stop offset="{o}" stop-color="{c}" stop-opacity="{a}"/>' for o,c,a in [(t+(1,))[:3] for t in stops])
    return i,f'<linearGradient id="{i}" x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" {units}>{s}</linearGradient>'
def rg(stops,ex=''):
    i=uid('r');s=''.join(f'<stop offset="{o}" stop-color="{c}" stop-opacity="{a}"/>' for o,c,a in [(t+(1,))[:3] for t in stops])
    return i,f'<radialGradient id="{i}" {ex}>{s}</radialGradient>'
def clip(d,inner):i=uid('c');return f'<clipPath id="{i}"><path d="{d}"/></clipPath><g clip-path="url(#{i})">{inner}</g>'
def mir(d):return f'<g transform="translate(400 0) scale(-1 1)">{d}</g>'
def lock(x0,y0,x1,y1,w,b1=0,b2=0,tip=.0):
    '''毛束：根元(x0,y0)から先(x1,y1)へ。w=太さ、b1,b2=前半と後半のふくらみ'''
    dx,dy=x1-x0,y1-y0;L=math.hypot(dx,dy);nx,ny=-dy/L,dx/L
    pt=lambda t,o:(x0+dx*t+nx*o,y0+dy*t+ny*o)
    a=pt(0,-w/2);b=pt(0,w/2);f=lambda *p:' '.join(f'{x:.1f},{y:.1f}' for x,y in p)
    return f'M{f(a)} C{f(pt(.33,-w*.62+b1),pt(.7,-w*.5+b2),(x1,y1))} C{f(pt(.66,w*.42+b2),pt(.33,w*.62+b1),b)} Z'
def locks(ls,base,line,hi=True,sw=1.8):
    o='';dfs=''
    for l in ls:
        d=lock(*l);g,df=lg([(0,shade(base,.18)),(.35,base),(.8,shade(base,.12)),(1,shade(base,.34))]);o+=df+P(d,f'url(#{g})',line,sw)
        if hi and l[4]>13:
            x0,y0,x1,y1,w=l[:5];b=(l+(0,0))[5:7];o+=P(lock(x0+(x1-x0)*.12-w*.1,y0+(y1-y0)*.12,x0+(x1-x0)*.72,y0+(y1-y0)*.72,w*.2,b[0]*.8,b[1]*.8),shade(base,-.45),None,0,'opacity=".5"')
    return o
FACE='M141,152 C138,188 141,212 150,234 C160,254 185,281 200,283 C215,281 240,254 250,234 C259,212 262,188 259,152 C255,104 145,104 141,152Z'
def eye(col,kind,wink=False):
    line='#33203f'
    if kind=='closed':
        return P('M-18,1 C-10,11 10,12 20,-1','none',line,4)+P('M13,6 L19,10 M18,2 L25,4','none',line,2.2)
    sy,rot={'soft':(1,0),'round':(1.06,2),'sharp':(.84,-7),'cool':(.78,-3)}[kind]
    W='M-17,5 C-14,-9 -4,-15 4,-15 C13,-14 19,-6 19,2 C16,12 8,15 0,15 C-8,15 -14,11 -17,5Z'
    g,d1=lg([(0,shade(col,.72)),(.45,shade(col,.12)),(1,shade(col,-.5))])
    iris=f'<ellipse cx="1" cy="0" rx="12.4" ry="15.6" fill="{shade(col,.75)}"/><ellipse cx="1" cy=".6" rx="11" ry="14.2" fill="url(#{g})"/><ellipse cx="1" cy="0" rx="4.8" ry="7" fill="{shade(col,.86)}"/><path d="M-7,8 A9,10 0 0 0 9,8 A9,7 0 0 1 -7,8Z" fill="{shade(col,-.75)}" opacity=".75"/>'
    s=d1+P(W,'#fffdfb')+clip(W,iris+'<path d="M-20,-18 H24 V-8 C10,-13 -6,-12 -20,0Z" fill="#6a4a80" opacity=".33"/>')
    s+=P('M-19.5,6 C-16,-11 -5,-18.5 4,-18.5 C14,-18 20,-10 26,-7 C24,-3 22,-1 20,3 C16,-8 10,-12.6 3,-12.8 C-6,-12.6 -13,-7 -19.5,6Z',line)
    s+=P('M-13,-20 C-5,-26 9,-25 18,-17','none',shade('#c98a80',.25),1.6)+P('M-6,16 C2,18 11,16 16,10','none',shade('#b5707a',.35),1.7)
    return f'<g transform="rotate({rot}) scale(1 {sy})">{s}</g>'
def face(c):
    sk=c.get('skin','#ffe6d8');ln=shade('#b0605a',.25);o=''
    g,d=lg([(0,sk),(.75,sk),(1,shade(sk,.05))]);o+=d
    # 耳
    for m in(0,1):
        e=P('M141,190 C128,180 126,206 134,214 C139,220 145,218 147,212Z',sk,ln,1.6)+P('M138,194 C132,194 132,206 139,210','none',shade('#e08a80',.05),1.6)
        o+=mir(e) if m else e
    o+=P(FACE,f'url(#{g})',ln,2)
    # ほお
    r,d=rg([(0,'#ff7f86',.5),(1,'#ff7f86',0)]);o+=d
    for x in(157,243):o+=f'<ellipse cx="{x}" cy="225" rx="17" ry="10" fill="url(#{r})"/>'
    k=c['eye'];kd=c.get('ek','soft')
    for m in(-1,1):
        kk='closed' if (c.get('wink') and m==c['wink']) or kd=='closed' else kd
        o+=f'<g transform="translate({200+m*30} 200) scale({m*.93} .9)">{eye(k,kk)}</g>'
        if kk!='closed':
            sy=.8 if kd in('sharp','cool') else 1
            x=200+m*30;o+=f'<ellipse cx="{x-4.5}" cy="{199-6*sy}" rx="3.6" ry="{4.2*sy}" fill="#fff"/><circle cx="{x+5}" cy="{199+7*sy}" r="1.9" fill="#fff" opacity=".9"/>'
    bt=c.get('brow',0);bc=shade(c['hair'],.45)
    for m in(-1,1):o+=f'<g transform="translate({200+m*31} 168) scale({m} 1) rotate({bt})">'+P('M-15,3 C-6,-4 8,-5 19,1 C8,-1 -5,0 -15,3Z',bc,bc,1)+'</g>'
    o+=P('M199,227 C200,230 202,231 204,230','none',ln,1.8)
    lip='#d9606c';m=c.get('mouth','smile')
    o+='<g transform="translate(0 5)">'+{'smile':P('M187,243 C194,250 207,250 214,242','none','#a03f50',2.2)+P('M195,253 C199,255 204,255 207,253','none','#e08a88',1.8),
     'open':P('M185,240 C194,243 207,243 216,239 C214,256 206,260 200,260 C193,260 187,254 185,240Z','#8f2f45','#8a2f42',1.8)+P('M188,242 C196,245 206,245 213,241.5 L212,245 C205,248 196,248 189,246Z','#fff')+P('M192,256 C196,250 206,250 209,255 C205,260 196,260 192,256Z','#f0808c'),
     'smirk':P('M189,247 C197,250 208,248 216,239','none','#a03f50',2.2)+P('M197,254 C201,255 204,255 207,253','none','#e08a88',1.8),
     'calm':P('M190,246 C196,247 205,247 211,245','none','#a03f50',2.2)+P('M196,253 C199,254.5 203,254.5 206,253','none','#e08a88',1.8),
     'lip':P('M186,244 C192,240 197,239 200,241 C203,239 209,240 215,243 C208,253 194,254 186,244Z','#d8485e',None)+P('M186,244 C194,246 207,246 215,243','none','#8a2f42',1.6)+P('M196,249 C199,250 203,250 206,249','none','#ffb4bc',1.8)}[m]+'</g>'
    if c.get('mole'):o+='<circle cx="222" cy="240" r="1.8" fill="#6a3a40"/>'
    return o
def zig(pts):
    '''前髪の下の線：[(x,y),…] 谷と毛先を交互に'''
    s=''
    for i in range(1,len(pts)):
        (x0,y0),(x1,y1)=pts[i-1],pts[i];dn=y1>y0
        s+=f' C{x0+(x1-x0)*(.12 if dn else .5):.1f},{y0+(y1-y0)*.5:.1f} {x0+(x1-x0)*(.45 if dn else .9):.1f},{y0+(y1-y0)*(.85 if dn else .45):.1f} {x1:.1f},{y1:.1f}'
    return s
BANGS={ # 右端から左端へ
 'even':[(268,196),(258,214),(252,168),(240,190),(230,156),(215,186),(206,152),(193,187),(183,154),(170,189),(160,158),(148,212),(134,196)],
 'part':[(268,205),(260,226),(256,176),(243,196),(232,146),(214,128),(206,112),(192,130),(174,150),(160,196),(148,176),(142,226),(132,205)],
 'sweep':[(268,196),(261,218),(254,166),(236,184),(226,150),(196,190),(192,154),(168,194),(166,160),(146,208),(133,192)],
 'side':[(269,200),(262,228),(256,172),(244,190),(238,144),(226,124),(214,150),(188,182),(186,150),(164,196),(160,164),(144,218),(132,198)],
 'blunt':[(267,210),(257,216),(254,180),(240,182),(238,177),(218,180),(216,176),(196,180),(194,176),(174,181),(172,177),(152,182),(148,216),(133,210)]}
def bangs(c):
    b=c['hair'];ln=shade(b,.62);pts=BANGS[c['bangs']];x0,y0=pts[-1];x1,y1=pts[0]
    top=c.get('top',84)
    d=f'M{x1},{y1} '+zig(pts)+f' C124,140 146,{top} 200,{top} C254,{top} 276,140 {x1},{y1}Z'
    g,df=lg([(0,shade(b,-.12)),(.45,b),(1,shade(b,.14))])
    inner=''
    apex=(226,96) if c['bangs']=='side' else (206,92) if c['bangs']=='part' else (200,92)
    for i in range(2,len(pts)-2,2):
        x,y=pts[i];inner+=P(f'M{x},{y} C{x+(x-200)*.12:.0f},{y-26} {apex[0]+(x-apex[0])*.6:.0f},{y-52} {apex[0]+(x-apex[0])*.12:.0f},{apex[1]+4}','none',ln,1.4,'opacity=".55"')
    # 毛先の影
    s,ds=lg([(0,shade(b,.4),0),(1,shade(b,.4),.55)],0,130,0,215,'gradientUnits="userSpaceOnUse"')
    inner+=ds+P(d,f'url(#{s})')
    # 天使の輪
    hi=shade(b,-.62);r='M134,146 '
    n=12
    for i in range(n+1):
        t=i/n;x=134+132*t;y=146-34*math.sin(math.pi*t);r+=f'L{x:.1f},{y+(7 if i%2 else -1):.1f} '
    for i in range(n,-1,-1):
        t=i/n;x=134+132*t;y=133-34*math.sin(math.pi*t);r+=f'L{x:.1f},{y-(6 if i%2 else -2):.1f} '
    inner+=P(r+'Z',hi,None,0,'opacity=".5"')
    sh=clip(FACE,P(d,shade('#e79a90',.1),None,0,'transform="translate(2 8)" opacity=".5"'))
    return sh+df+P(d,f'url(#{g})')+clip(d,inner)+P(d,'none',ln,2.2)
def hair_back(c):
    b=c['hair'];ln=shade(b,.62);k=c['back'];dk=shade(b,.22);o=''
    if k in('long','straight'):
        d='M128,170 C120,90 280,90 272,170 C280,250 300,330 304,430 C260,470 140,470 96,430 C100,330 120,250 128,170Z';o+=P(d,shade(b,.35),ln,2.2)
        o+=locks([(152,120,92,440,46,26,-4),(248,120,308,440,46,-26,4),(160,150,120,470,44,12,-4),(240,150,280,470,44,-12,4)],dk,ln)
    if k=='wavy':
        o+=P('M126,170 C118,90 282,90 274,170 C300,220 280,260 304,300 C330,350 290,380 310,430 C250,470 150,470 90,430 C110,380 70,350 96,300 C120,260 100,220 126,170Z',shade(b,.33),ln,2.2)
        o+=locks([(150,120,84,360,46,34,-18),(250,120,316,360,46,-34,18),(136,200,78,460,44,30,-22),(264,200,322,460,44,-30,22),(150,220,126,470,44,18,-16),(250,220,274,470,44,-18,16)],dk,ln)
    if k=='pony':
        o+=locks([(238,96,350,350,74,-52,-20),(250,104,332,390,52,-46,-10),(228,92,372,280,46,-60,-34)],b,ln)
        o+=P('M130,190 C118,92 282,92 270,190 C262,240 138,240 130,190Z',shade(b,.35),ln,2.2)
    if k=='side':
        o+=P('M130,190 C118,92 282,92 270,190 C262,240 138,240 130,190Z',shade(b,.35),ln,2.2)
    if k=='bob':
        o+=P('M126,170 C118,88 282,88 274,170 C286,220 288,256 280,292 C262,306 244,300 236,290 L164,290 C156,300 138,306 120,292 C112,256 114,220 126,170Z',shade(b,.33),ln,2.2)
    if k=='short':
        o+=P('M126,170 C118,88 282,88 274,170 C282,206 282,236 270,262 C258,270 246,262 240,252 L160,252 C154,262 142,270 130,262 C118,236 118,206 126,170Z',shade(b,.33),ln,2.2)
    if k=='bun':
        o+=f'<g transform="translate(0 -6)"><circle cx="252" cy="92" r="38" fill="{b}" stroke="{ln}" stroke-width="2.2"/>'+P('M222,84 C236,60 270,58 284,84 M226,106 C246,122 272,116 286,98 M236,72 C250,92 256,110 252,128','none',ln,1.6,'opacity=".6"')+P('M234,70 C246,60 262,60 272,68','none',shade(b,-.6),5,'opacity=".6"')+'</g>'
        o+=P('M130,190 C118,92 282,92 270,190 C262,240 138,240 130,190Z',shade(b,.35),ln,2.2)
    if k=='braid':
        o+=P('M130,190 C118,92 282,92 270,190 C262,250 138,250 130,190Z',shade(b,.35),ln,2.2)
    return o
def hair_front(c):
    b=c['hair'];ln=shade(b,.62);k=c['back'];o=''
    if k in('long','wavy','straight'):
        w=12 if k=='wavy' else 3
        o+=locks([(141,140,120,380,27,w+3,-w),(259,140,280,380,27,-w-3,w),(146,150,143,312,15,5,-3),(254,150,257,312,15,-5,3)],b,ln)
    elif k=='bob':o+=locks([(140,140,146,300,33,13,8),(260,140,254,300,33,-13,-8)],b,ln)
    elif k=='short':o+=locks([(140,140,143,258,25,10,4),(260,140,257,258,25,-10,-4)],b,ln)
    elif k=='side':
        o+=locks([(141,140,139,276,17,7,-3),(259,140,261,276,17,-7,3)],b,ln)
        o+=locks([(262,238,298,440,52,-26,14),(268,236,274,420,34,-18,8)],b,ln)
    elif k=='braid':
        o+=locks([(141,140,141,268,16,7,-3),(259,140,259,268,16,-7,3)],b,ln)
        for m in(-1,1):
            for i in range(6):
                x=200+m*(70+6*math.sin(i*.7)+i*1.5);y=262+i*26;r=20-i*1.3
                g,d=lg([(0,shade(b,-.15)),(1,shade(b,.25))]);o+=d+P(f'M{x},{y-r*.95} C{x+r*1.25},{y-r*.8} {x+r*.95},{y+r*.6} {x},{y+r*1.0} C{x-r*.95},{y+r*.6} {x-r*1.25},{y-r*.8} {x},{y-r*.95}Z',f'url(#{g})',ln,1.9)+P(f'M{x},{y-r*.7} C{x-3*m},{y} {x+3*m},{y+r*.4} {x},{y+r*.9}','none',ln,1.3,'opacity=".6"')
            o+=locks([(200+m*81,416,200+m*84,462,20,3,-3)],b,ln)
            o+=P(f'M{200+m*81-13},410 h26 v11 h-26Z',c.get('rib','#fff'),ln,1.6)
    else:o+=locks([(141,140,135,296,18,8,-4),(259,140,265,296,18,-8,4)],b,ln)
    return o
# ---------- 服 ----------
BODY='M184,262 L184,300 C176,316 140,322 112,338 C88,352 78,400 70,470 L70,570 L330,570 L330,470 C322,400 312,352 288,338 C260,322 224,316 216,300 L216,262Z'
SH='M172,312 C150,322 128,328 112,338 C88,352 78,400 70,470 L70,570 L330,570 L330,470 C322,400 312,352 288,338 C272,328 250,322 228,312'
def body(c):
    sk=c.get('skin','#ffe6d8');ln=shade('#b0605a',.25);o=P(BODY,sk,ln,2)
    o+=P('M184,268 C190,284 210,284 216,268 L216,290 C206,298 194,298 184,284Z',shade('#f0a898',.08),None,0,'opacity=".75"')
    return '<g transform="translate(200 14) scale(1.06 1) translate(-200 0)">'+o+OUT[c['fit']](c)+'</g>'
def cloth(d,col,l=None,ex=''):
    g,df=lg([(0,shade(col,-.12)),(.5,col),(1,shade(col,.25))]);return df+P(d,f'url(#{g})',l or shade(col,.6),2.2,ex)
def folds(col,ds):return ''.join(P(d,'none',shade(col,.5),1.7,'opacity=".5"') for d in ds)
ARM=['M108,400 C106,440 104,480 106,560','M292,400 C294,440 296,480 294,560']
def suit(c):
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth(SH+' L200,430Z',a)+folds(a,ARM)
    o+=cloth('M172,308 C180,322 190,330 200,338 C210,330 220,322 228,308 L240,350 L200,470 L160,350Z',b)
    o+=cloth('M176,300 C166,304 162,316 164,330 L186,352 L200,336Z',b)+cloth('M224,300 C234,304 238,316 236,330 L214,352 L200,336Z',b)
    o+=cloth('M164,318 L140,336 L148,372 L136,382 L196,476 L200,440 C188,410 172,372 164,318Z',shade(a,-.08))+cloth('M236,318 L260,336 L252,372 L264,382 L204,476 L200,440 C212,410 228,372 236,318Z',shade(a,-.08))
    o+=cloth('M193,338 h14 l5,14 -7,9 h-10 l-7,-9Z',t)+cloth('M195,361 h10 l10,60 -15,22 -15,-22Z',t);return o
def coat(c):# 立ち襟のコート
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth(SH+' L200,330Z',a)+folds(a,ARM)
    o+=cloth('M170,278 C180,296 220,296 230,278 L240,318 C226,338 174,338 160,318Z',a)
    o+=P('M172,286 C182,303 218,303 228,286','none',t,4)+P('M200,304 V560','none',shade(a,.6),2)
    for y in(352,392,432):
        for x in(178,222):o+=f'<circle cx="{x}" cy="{y}" r="6" fill="{t}" stroke="{shade(t,.6)}" stroke-width="1.8"/><circle cx="{x-2}" cy="{y-2}" r="1.8" fill="#fff" opacity=".8"/>'
    for m in(0,1):
        e=cloth('M116,332 C92,336 78,356 74,384 C90,376 112,366 132,360 C130,348 126,338 116,332Z',b)+P('M80,378 C94,371 112,362 130,357','none',t,4);o+=mir(e) if m else e
    return o
def armor(c):
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth(SH+' L200,330Z',b)+cloth('M172,282 C182,298 218,298 228,282 L236,318 C224,332 176,332 164,318Z',b)
    o+=cloth('M150,336 C170,350 230,350 250,336 C268,372 262,420 252,470 L252,570 L148,570 L148,470 C138,420 132,372 150,336Z',a)+P('M200,348 V560 M150,410 C170,436 230,436 250,410','none',shade(a,.5),2)+P('M156,342 C174,354 226,354 244,342','none',t,5)
    o+=P('M200,372 L214,392 L200,416 L186,392Z',t,shade(t,.6),2)+P('M200,379 L208,392 L200,392Z','#fff',None,0,'opacity=".7"')
    for m in(0,1):
        e=cloth('M146,326 C108,318 74,340 66,390 C86,400 116,398 136,384 C146,366 150,346 146,326Z',a)+cloth('M70,392 C62,410 60,430 62,450 C80,456 100,452 112,440 C116,424 116,408 112,396Z',a)+P('M72,384 C92,391 116,388 132,378','none',t,5)+P('M92,340 C104,332 120,330 134,334','none','#fff',5,'opacity=".75"');o+=mir(e) if m else e
    return o
def robe(c):
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth('M168,306 C180,330 220,330 232,306 L250,340 L250,570 L150,570 L150,340Z',b)+P('M176,322 C190,338 210,338 224,322','none',t,4)
    for m in(0,1):
        e=cloth('M172,302 C150,318 126,326 110,338 C86,352 74,400 64,470 L64,570 L176,570 C182,480 186,400 168,340Z',a)+P('M171,306 C186,380 184,480 178,570','none',t,6)+folds(a,ARM[:1]+['M140,360 C146,420 142,500 138,560']);o+=mir(e) if m else e
    o+=f'<circle cx="200" cy="350" r="12" fill="{t}" stroke="{shade(t,.6)}" stroke-width="2.2"/><circle cx="200" cy="350" r="7" fill="{c["eye"]}"/><circle cx="197" cy="347" r="2.4" fill="#fff"/>';return o
def jacket(c):# 革ジャン＋タートル
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth('M178,282 C188,294 212,294 222,282 L230,310 L262,340 L262,570 L138,570 L138,340 L170,310Z',b)+folds(b,['M176,298 C190,308 210,308 224,298','M170,360 C188,372 212,372 230,360'])
    for m in(0,1):
        e=cloth('M166,312 C146,322 126,330 110,338 C86,352 76,400 68,470 L68,570 L170,570 C166,500 172,440 180,400Z',a)+cloth('M166,310 L140,330 L132,372 L152,368 L150,384 L182,424 C180,380 172,340 166,310Z',shade(a,-.14))+P('M150,384 L182,424','none',t,2)+P('M177,430 L171,560','none',t,3.5,'stroke-dasharray="4 4"')+folds(a,ARM[:1])+f'<circle cx="146" cy="352" r="4" fill="{t}"/>';o+=mir(e) if m else e
    return o
def ninja(c):
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth(SH+' L200,350Z',a)+folds(a,ARM)+cloth('M168,316 L200,372 L232,316 L262,332 L206,440 L194,440 L138,332Z',b)+P('M168,316 L200,372 L232,316','none',t,3)
    o+=cloth('M160,276 C180,300 220,300 240,276 C256,300 250,326 232,338 C210,346 184,344 164,334 C146,322 146,298 160,276Z',t)+folds(t,['M166,296 C184,316 216,316 238,298','M160,314 C184,332 214,330 244,314'])
    o+=cloth('M236,322 C262,326 300,300 344,318 C330,336 322,344 340,366 C300,360 262,362 230,340Z',t);return o
def labcoat(c):
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth('M168,306 C184,330 216,330 232,306 L256,340 L256,570 L144,570 L144,340Z',b)
    o+=cloth('M172,304 L188,346 L200,330 L212,346 L228,304 L236,316 L216,362 L200,342 L184,362 L164,316Z','#ffffff',shade('#8fa8b8',.35))
    for m in(0,1):
        e=cloth('M164,314 C146,322 126,330 110,338 C86,352 76,400 68,470 L68,570 L160,570 C156,480 162,420 178,380Z',a,shade('#8fa8b8',.35))+cloth('M164,312 L138,334 L136,366 L150,370 L176,430 C178,390 172,350 164,312Z','#ffffff',shade('#8fa8b8',.35))+folds('#9fb4c4',ARM[:1]);o+=mir(e) if m else e
    o+=P('M150,330 C146,400 176,420 178,440 M250,330 C254,400 224,420 222,440 M178,440 C180,462 220,462 222,440','none',shade('#46606e',.1),4.5)+f'<circle cx="200" cy="468" r="11" fill="{t}" stroke="{shade(t,.6)}" stroke-width="2"/>';return o
def apron(c):
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth(SH+' L200,338Z',a)+folds(a,ARM)+cloth('M170,302 L198,334 L180,352 L160,322Z','#ffffff',shade(a,.6))+cloth('M230,302 L202,334 L220,352 L240,322Z','#ffffff',shade(a,.6))
    o+=cloth('M148,390 C176,402 224,402 252,390 L270,570 L130,570Z',b)+cloth('M150,392 L132,334 L144,328 L164,394Z',b)+cloth('M250,392 L268,334 L256,328 L236,394Z',b)+P('M151,397 C178,409 222,409 249,397','none',t,4)
    o+=cloth('M200,344 C186,332 172,334 172,346 C172,360 188,358 200,350 C212,358 228,360 228,346 C228,334 214,332 200,344Z',t)+f'<circle cx="200" cy="347" r="6" fill="{shade(t,.15)}" stroke="{shade(t,.6)}" stroke-width="1.8"/>';return o
def tux(c):
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth('M170,304 L200,330 L230,304 L256,340 L250,570 L150,570 L144,340Z','#fffaf2',shade(a,.5))+cloth('M160,392 L200,440 L240,392 L250,570 L150,570Z',b)
    for m in(0,1):
        e=cloth('M166,312 C146,322 126,330 110,338 C86,352 76,400 68,470 L68,570 L160,570 C150,470 156,420 176,400Z',a)+cloth('M166,310 C142,330 134,352 138,372 C150,400 176,420 194,440 C188,390 174,350 166,310Z',shade(b,-.1))+folds(a,ARM[:1]);o+=mir(e) if m else e
    o+=cloth('M200,336 L168,318 L166,356Z',t)+cloth('M200,336 L232,318 L234,356Z',t)+cloth('M191,327 h18 v18 h-18Z',shade(t,-.1));return o
def goth(c):
    a,b,t=c['c1'],c['c2'],c['c3']
    o=cloth(SH+' L200,320Z',a)+folds(a,ARM)+cloth('M172,276 C184,292 216,292 228,276 L234,312 C220,326 180,326 166,312Z',b)
    fr='M150,322 '+''.join(f'q6,14 12.5,0 ' for _ in range(8));o+=cloth('M166,310 C180,326 220,326 234,310 L268,336 C262,352 254,350 250,360 C240,354 232,364 224,372 C216,364 208,372 200,380 C192,372 184,364 176,372 C168,364 160,354 150,360 C146,350 138,352 132,336Z',b)
    o+=P('M174,290 C186,304 214,304 226,290','none',t,4)+cloth('M200,330 L176,316 C168,330 170,344 176,350Z',t)+cloth('M200,330 L224,316 C232,330 230,344 224,350Z',t)+cloth('M196,334 L182,392 L196,386 L200,340Z',t)+cloth('M204,334 L218,392 L204,386 L200,340Z',t)+f'<ellipse cx="200" cy="331" rx="9" ry="11" fill="{c["eye"]}" stroke="{shade(t,.6)}" stroke-width="2"/><circle cx="197" cy="327" r="2.6" fill="#fff"/>';return o
OUT=dict(suit=suit,coat=coat,armor=armor,robe=robe,jacket=jacket,ninja=ninja,labcoat=labcoat,apron=apron,tux=tux,goth=goth)
# ---------- 小物 ----------
def acc(c,layer):
    o='';ln='#33203f'
    for a in c.get('acc',[]):
        if a=='tiara' and layer=='f':o+=P('M150,124 C170,104 230,104 250,124 L244,130 C228,114 172,114 156,130Z','#ffd873','#9a6a20',1.8)+P('M200,84 L212,106 L200,120 L188,106Z','#7fd0ff','#9a6a20',2)
        if a=='glasses' and layer=='g':
            for x in(169,231):o+=f'<rect x="{x-24}" y="180" width="48" height="38" rx="14" fill="#dff4ff" fill-opacity=".16" stroke="#3a4668" stroke-width="3"/>'+P(f'M{x-14},188 l-5,10','none','#fff',3,'opacity=".9"')
            o+=P('M193,195 C197,191 203,191 207,195 M145,193 L137,190 M255,193 L263,190','none','#3a4668',3)
        if a=='headphone' and layer=='f':
            o+=P('M130,186 C116,70 284,70 270,186','none','#2c2440',13)+P('M130,184 C117,74 283,74 270,184','none',c['c3'],5)
            for m in(0,1):
                e=f'<rect x="112" y="172" width="28" height="50" rx="13" fill="{c["c3"]}" stroke="{ln}" stroke-width="2.4"/><rect x="118" y="180" width="7" height="24" rx="3.5" fill="#fff" opacity=".6"/>';o+=mir(e) if m else e
        if a=='beret' and layer=='f':
            col=c['c1'];o+=cloth('M134,138 C110,96 150,54 214,56 C276,58 300,96 270,134 C240,112 170,112 134,138Z',col)+cloth('M136,142 C170,114 236,112 268,136 L266,122 C234,100 170,102 138,128Z',shade(col,.25))+P('M178,72 C206,62 240,66 260,84','none',shade(col,-.4),6,'opacity=".5"')
            o+=P('M200,82 l5,11 12,1 -9,8 3,12 -11,-6 -11,6 3,-12 -9,-8 12,-1Z',c['c3'],shade(c['c3'],.6),1.8)
        if a=='hat' and layer=='f':
            col=c['c1'];o+=f'<g transform="rotate(10 220 90)">'+cloth('M176,96 L168,22 C190,8 252,8 274,22 L266,96Z',col)+cloth('M174,76 L268,76 L266,98 L176,98Z',c['c3'])+cloth('M140,98 C160,86 282,86 302,98 C300,114 142,114 140,98Z',col)+P('M184,30 L190,70','none','#fff',6,'opacity=".35"')+'</g>'
        if a=='mask' and layer=='g':
            m0='M200,184 C184,172 156,170 134,178 C136,206 152,220 172,219 C186,218 194,210 200,206 C206,210 214,218 228,219 C248,220 264,206 266,178 C244,170 216,172 200,184Z'
            h1='M190,199 C184,184 156,182 147,192 C150,210 162,216 172,215 C182,214 188,208 190,199Z';h2='M210,199 C216,184 244,182 253,192 C250,210 238,216 228,215 C218,214 212,208 210,199Z'
            o+=f'<path d="{m0} {h1} {h2}" fill-rule="evenodd" fill="#fdfaff" stroke="#4a2f70" stroke-width="2.4"/>'+P('M136,180 C156,172 184,174 200,186 C216,174 244,172 264,180','none','#ffcf5a',3)
        if a=='flower' and layer=='f':
            o+=''.join(f'<ellipse cx="146" cy="118" rx="9" ry="14" transform="rotate({k*72} 146 132)" fill="{c["c3"]}" stroke="{shade(c["c3"],.55)}" stroke-width="1.7"/>' for k in range(5))+'<circle cx="146" cy="132" r="6.5" fill="#ffe08a" stroke="#a87420" stroke-width="1.5"/>'
        if a=='ribbon' and layer=='f':
            col=c['c3'];o+=f'<g transform="translate(252 104) rotate(24)">'+cloth('M0,0 C-26,-26 -40,-10 -36,10 C-30,24 -12,12 0,2Z',col)+cloth('M0,0 C26,-26 40,-10 36,10 C30,24 12,12 0,2Z',col)+cloth('M-7,-8 h14 v16 h-14Z',shade(col,-.1))+'</g>'
        if a=='tie' and layer=='f':
            x,y=c.get('tiexy',(240,100));o+=f'<g transform="translate({x} {y}) rotate(30)"><rect x="-22" y="-8" width="44" height="17" rx="8" fill="{c["c3"]}" stroke="{shade(c["c3"],.6)}" stroke-width="2"/></g>'
        if a=='ear' and layer=='f':
            for x in(133,267):o+=f'<circle cx="{x}" cy="226" r="4.4" fill="#ffd873" stroke="#9a6a20" stroke-width="1.5"/>'+P(f'M{x},232 l5,9 -5,10 -5,-10Z',c['eye'],'#9a6a20',1.5)
        if a=='pin' and layer=='f':o+=P('M236,126 L262,146 M232,134 L258,154','none',c['c3'],6)
        if a=='pencil' and layer=='b':o+=P('M214,56 L300,120','none','#e8b04a',8)+P('M290,112 L302,121','none','#7a4a20',8)
    return o
def girl(c,sc=1,dx=0,dy=0,rot=0):
    r=c.get('rot',0)+rot;h=f'<g transform="rotate({r} 200 300)">'
    return f'<g transform="translate({dx} {dy}) scale({sc})">'+h+acc(c,'b')+hair_back(c)+'</g>'+body(c)+h+face(c)+acc(c,'g')+hair_front(c)+bangs(c)+acc(c,'f')+'</g></g>'
C=dict(
 barrier=dict(rot=-3,hair='#3f5fae',back='long',bangs='sweep',eye='#3f8fe0',ek='soft',mouth='calm',brow=2,fit='armor',c1='#e6ecf8',c2='#2c4a94',c3='#ffc94d',acc=['tiara']),
 charge=dict(rot=5,hair='#f4c566',back='wavy',bangs='part',eye='#e0913a',ek='soft',mouth='smile',fit='robe',c1='#4b3d8f',c2='#fbeed6',c3='#ffd166',acc=['ear']),
 attack=dict(rot=-6,hair='#d8433c',back='pony',bangs='even',eye='#e8572f',ek='soft',mouth='open',brow=6,fit='jacket',c1='#f0a02c',c2='#2b2f4e',c3='#fff0c8',acc=['tie']),
 pierce=dict(rot=4,hair='#cfd6e6',back='short',bangs='side',eye='#c23a52',ek='sharp',mouth='calm',brow=9,fit='coat',c1='#7a1f33',c2='#2d2238',c3='#e9d6a0',acc=['ear']),
 amp=dict(rot=7,hair='#f27fb2',back='bob',bangs='sweep',eye='#8c4be0',ek='soft',mouth='open',brow=4,wink=1,fit='jacket',c1='#2f2742',c2='#ef4f6b',c3='#ffd34d',acc=['headphone']),
 revo=dict(rot=-5,hair='#2f2a3e',back='straight',bangs='side',eye='#d64545',ek='sharp',mouth='smirk',brow=8,fit='coat',c1='#a5252f',c2='#241d30',c3='#ffcf5a',acc=['beret']),
 reflect=dict(rot=3,hair='#a9d8f5',back='straight',bangs='blunt',eye='#3a7fd8',ek='cool',mouth='calm',brow=3,fit='suit',c1='#29468f',c2='#f4f8ff',c3='#6cb6ff',acc=['glasses']),
 dodge=dict(rot=-6,hair='#2fa3a8',back='side',bangs='sweep',eye='#1f9f8d',ek='sharp',mouth='smirk',brow=4,fit='ninja',c1='#232f5c',c2='#3b4f8e',c3='#7fd6ff',acc=['pin'],tiexy=(262,238)),
 heal=dict(rot=5,hair='#8fd6a8',back='braid',bangs='even',eye='#3f9f62',ek='soft',mouth='smile',fit='labcoat',c1='#f7fbff',c2='#5fbf8a',c3='#e9c35a',rib='#ffffff',acc=['flower']),
 store=dict(rot=-5,hair='#8a5a3c',back='bun',bangs='part',eye='#8a5a2a',ek='soft',mouth='smile',mole=1,fit='apron',c1='#2f7d57',c2='#f6ead0',c3='#e2574c',acc=['pencil','ear']),
 swap=dict(rot=-6,hair='#f08a3c',back='wavy',bangs='sweep',eye='#2f9a6a',ek='soft',mouth='open',wink=-1,brow=3,fit='tux',c1='#2b3266',c2='#c9343f',c3='#ffce4a',acc=['hat']),
 steal=dict(rot=6,hair='#7a4fb8',back='long',bangs='side',eye='#f0a52c',ek='sharp',mouth='lip',brow=5,fit='coat',c1='#2c2350',c2='#5d3aa0',c3='#ffd05a',acc=['mask','ear']),
 null=dict(rot=-4,hair='#3a2f55',back='bob',bangs='blunt',eye='#8a63d8',ek='cool',mouth='calm',fit='goth',c1='#2c2440',c2='#f3eefc',c3='#6d4bb0',acc=['ribbon']),
)
