# 大人の女性キャラ（オリジナル）v2：毛束・ツヤ・2色の髪・描き込んだ目。1人 600x800
import math,random
import girl as G
from girl import mix,uid,lg,rg,hx
def sh(c,t):return mix(c,'#3a1f5c',t)
def li(c,t):return mix(c,'#fffaf0',t)
def P(d,f='none',s=None,w=1.5,ex=''):return f'<path d="{d}" fill="{f}" '+(f'stroke="{s}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round" ' if s else '')+ex+'/>'
def bez(p,t):
    a,b,c,d=p;u=1-t;f=lambda i:u**3*a[i]+3*u*u*t*b[i]+3*u*t*t*c[i]+t**3*d[i];g=lambda i:3*u*u*(b[i]-a[i])+6*u*t*(c[i]-b[i])+3*t*t*(d[i]-c[i])
    x,y=g(0),g(1);l=math.hypot(x,y) or 1;return f(0),f(1),-y/l,x/l
def smooth(q):
    s=''
    for i in range(1,len(q)-1):
        mx,my=(q[i][0]+q[i+1][0])/2,(q[i][1]+q[i+1][1])/2;s+=f' Q{q[i][0]:.1f},{q[i][1]:.1f} {mx:.1f},{my:.1f}'
    return s+f' L{q[-1][0]:.1f},{q[-1][1]:.1f}'
def shape(p,w,w0=.25,peak=.45,a=0,b=1,off=0,n=16,wave=0,wn=0):
    '''中心の線pに沿った、先の細い毛束の輪郭'''
    L=[];R=[]
    for i in range(n+1):
        t=a+(b-a)*i/n;x,y,nx,ny=bez(p,t);s=(t-a)/(b-a)
        k=(w0+(1-w0)*math.sin(min(1,s/peak)*math.pi/2)) if s<peak else math.cos((s-peak)/(1-peak)*math.pi/2)**.8 if s<1 else 0
        o=off+wave*math.sin(t*math.pi*wn)*t;h=w*k/2
        L.append((x+nx*(o+h),y+ny*(o+h)));R.append((x+nx*(o-h),y+ny*(o-h)))
    return f'M{L[0][0]:.1f},{L[0][1]:.1f}'+smooth(L)+smooth([L[-1]]+R[::-1])+'Z'
def tress(p,w,c1,c2,ln,rnd,w0=.25,peak=.45,glo=(.3,.5),mixat=.55,wave=0,wn=0,dark=0,lw=1.5,lines=3):
    kw=dict(wave=wave,wn=wn);d=shape(p,w,w0,peak,**kw);a,b=p[0],p[3]
    b1=sh(c1,dark);b2=sh(c2,dark*.7)
    g,o=lg([(0,sh(b1,.16)),(.28,li(b1,.06)),(mixat,b1),(min(.97,mixat+.33),b2),(1,li(b2,.12))],a[0],a[1],b[0],b[1],'gradientUnits="userSpaceOnUse"')
    o+=P(d,f'url(#{g})')
    # 片側の影
    o+=P(shape(p,w*.42,w0,peak,.02,.97,off=w*.24,**kw),sh(b1,.42),None,0,'opacity=".33"')
    for k in range(lines):
        f=(k+1)/(lines+1)-.5+rnd.uniform(-.06,.06);s0=rnd.uniform(.03,.25);s1=rnd.uniform(.7,.95)
        o+=P(shape(p,max(1.1,w*.035),.3,.5,s0,s1,off=f*w*.8,**kw),sh(b1,.5),None,0,'opacity=".42"')
    if glo:
        t0,t1=glo
        for f,ww,op in((-.16,.34,.62),(.12,.16,.5),(-.33,.1,.5)):
            j=rnd.uniform(-.03,.03);o+=P(shape(p,w*ww,.05,.5,t0+j,t1+j+ww*.12,off=f*w,**kw),li(c1,.66),None,0,f'opacity="{op}"')
    return o+P(d,'none',ln,lw)
# ---------- 目 ----------
def eye(col,c2,kind,hair,side):
    dk='#2a1734';tint=sh(hair,.55)
    if kind=='closed':
        return P('M-28,0 C-16,17 14,18 31,-3 C15,11 -13,10 -28,0Z',dk,dk,2.6)+P('M22,8 L31,13 M29,2 L38,5 M12,13 L17,20','none',dk,2.6)+P('M-18,-9 C-6,-1 12,-1 24,-11','none',sh('#d49a90',.2),1.5)
    sy,rot={'soft':(.95,-2),'sharp':(.8,-7),'cool':(.76,-2),'round':(1,1)}[kind]
    W='M-25,7 C-22,-14 -8,-23 6,-23 C20,-22 28,-10 28,4 C25,20 12,25 0,25 C-12,25 -21,18 -25,7Z'
    g0,o=lg([(0,'#d9cfe8'),(.35,'#fbf8ff'),(1,'#ffffff')]);o+=P(W,f'url(#{g0})')
    g1,d1=lg([(0,sh(col,.78)),(.38,sh(col,.3)),(.68,col),(1,li(c2,.35))]);g2,d2=rg([(0,li(c2,.85),.95),(.6,li(c2,.55),.55),(1,c2,0)])
    ir=d1+d2+f'<ellipse cx="1" cy="1" rx="20.5" ry="25" fill="{sh(col,.82)}"/><ellipse cx="1" cy="2" rx="18.6" ry="22.8" fill="url(#{g1})"/>'
    for i in range(15):
        a=math.pi*(.08+.84*i/14);ir+=f'<path d="M{1+7*math.cos(a):.1f},{3+9*math.sin(a):.1f} L{1+16.5*math.cos(a):.1f},{2+20*math.sin(a):.1f}" stroke="{li(c2,.7) if i%2 else sh(col,.35)}" stroke-width="1.1" opacity=".5"/>'
    ir+=f'<ellipse cx="1" cy="15" rx="14" ry="9.5" fill="url(#{g2})"/><ellipse cx="1" cy="1" rx="7.6" ry="11" fill="{sh(col,.9)}"/><ellipse cx="1" cy="6" rx="4.4" ry="4.6" fill="{sh(col,.45)}" opacity=".8"/>'
    ir+='<path d="M-30,-30 H34 V-9 C16,-17 -8,-15 -30,2Z" fill="#4a2f6a" opacity=".42"/>'
    o+=G.clip(W,ir)
    # 光（左右で同じ向き）
    m=side;hl=f'<g transform="scale({m} 1)"><ellipse cx="-7" cy="-8.5" rx="6.2" ry="8" transform="rotate(14 -7 -8)" fill="#fff"/><ellipse cx="8.5" cy="11" rx="3.6" ry="4.4" fill="#fff" opacity=".95"/><circle cx="-10" cy="9" r="2" fill="#fff" opacity=".85"/><circle cx="9" cy="-10" r="1.8" fill="#fff" opacity=".8"/></g>'
    g3,d3=lg([(0,mix(dk,tint,.6)),(.25,dk),(.7,dk),(1,tint)],0,0,1,0)
    l=d3+P('M-29,10 C-25,-15 -9,-28 7,-28.5 C21,-28 29,-19 39,-15 C35,-10.5 33,-7.5 31.5,-3.5 L37,-3 C33.5,2 31,5 29,9 C27,-7 19,-19 5,-20 C-9,-19.5 -20,-8 -29,10Z',f'url(#{g3})')
    l+=P('M26,-19 L34,-25 M19,-24 L25,-31','none',dk,2)
    l+=P('M-20,-31 C-8,-39 12,-38 27,-27','none',sh('#d08c84',.3),1.7)+P('M-10,26.5 C2,29.5 16,26 24,16 M16,24 L19,28 M21,19 L25,22','none',mix(dk,'#b06a72',.45),1.7)
    return f'<g transform="rotate({rot}) scale(1 {sy})">{o}{l}{hl}</g>'
def face_path(t,ft=170):# t：顔の向き
    a,b=-83+5*max(0,t),83+5*min(0,t)
    return f'M{300+a},240 C{300+a-3},288 {300+a+3},318 {300+a+15},346 C{300+a+27},376 {283+6*t},412 {300+7*t},413 C{317+6*t},412 {300+b-27},376 {300+b-15},346 C{300+b-3},318 {300+b+3},288 {300+b},240 C{300+b},{ft} {300+a},{ft} {300+a},240Z'
def face(c):
    t=c.get('turn',0);sk=c.get('skin','#fff0e6');ln='#a5605c';F=face_path(t,84 if c['tips'] in(T['part'],T['long']) else 170);o=''
    for m in(-1,1):
        e=P('M214,292 C196,276 192,312 204,328 C211,336 219,334 222,326Z',sk,ln,1.5)+P('M210,298 C201,298 202,316 211,322','none','#e59a92',2)
        o+=e if m<0 else f'<g transform="translate(600 0) scale(-1 1)">{e}</g>'
    g,d=lg([(0,mix(sk,'#ffd2c4',.25)),(.5,sk),(1,mix(sk,'#ffd9cc',.55))]);o+=d+P(F,f'url(#{g})',ln,1.6)
    x0=300+11*t
    r,d=rg([(0,'#ff7a86',.55),(.6,'#ff8a92',.25),(1,'#ff8a92',0)]);o+=d
    for m in(-1,1):o+=f'<ellipse cx="{x0+m*57}" cy="341" rx="24" ry="13" fill="url(#{r})"/>'+P(f'M{x0+m*57-9},345 l4,-7 M{x0+m*57-1},346 l4,-7 M{x0+m*57+7},345 l4,-7','none','#f0707e',1.5,'opacity=".55"')
    far=-1 if t<0 else 1
    for m in(-1,1):
        k='closed' if c.get('wink')==m else c.get('ek','soft');sx=(1-.13*abs(t)) if m==far else 1
        o+=f'<g transform="translate({x0+m*(42.5-(3*abs(t) if m==far else 0)):.1f} 304) scale({m*sx*1.02} .95)">{eye(c["eye"],c.get("eye2",c["eye"]),k,c["hair"],m)}</g>'
        b=c.get('brow',0);bc=sh(c['hair'],.38);o+=f'<g transform="translate({x0+m*44} 257) scale({m*sx} 1) rotate({b})">'+P('M-24,5 C-10,-6 10,-8 28,2 C12,-3 -8,-1 -24,5Z',bc,bc,1.2)+'</g>'
    nx=x0+4*t;o+=P(f'M{nx-1.5},357 C{nx},360 {nx+2},360.5 {nx+3.5},359','none','#c9756c',1.8)+f'<ellipse cx="{nx-.5}" cy="349" rx="1.8" ry="3" fill="#fff" opacity=".85"/>'
    mx=x0+3*t;ln='#9c4354';m=c.get('mouth','smile')
    o+=f'<g transform="translate({mx} 379) scale(1.06)">'+{
     'smile':P('M-14,-2 C-7,5 7,5 14,-2','none',ln,2)+P('M-15,-3 l-2,-1.5 M15,-3 l2,-1.5','none',ln,1.8)+P('M-5,9 C-2,11 3,11 6,9','none','#ef9c9a',2.4,'opacity=".8"'),
     'open':P('M-16,-5 C-7,-1 7,-1 16,-5 C15,10 7,16 0,16 C-7,16 -15,10 -16,-5Z','#a33a52',ln,1.8)+P('M-13,-3 C-5,0 5,0 13,-3 L12,1 C5,4 -5,4 -12,1Z','#fff')+P('M-9,11 C-5,5 6,5 9,10 C5,15.5 -5,15.5 -9,11Z','#ff8d98'),
     'smirk':P('M-13,2 C-4,5 8,3 16,-5','none',ln,2)+P('M16,-6 l2,-2','none',ln,1.8)+P('M-4,9 C-1,11 4,10.5 7,8.5','none','#ef9c9a',2.4,'opacity=".8"'),
     'calm':P('M-10,0 C-4,2 4,2 10,0','none',ln,2)+P('M-5,7 C-2,9 3,9 6,7','none','#ef9c9a',2.6,'opacity=".8"'),
     'lip':P('M-14,0 C-8,-5 -3,-6 0,-3.5 C3,-6 8,-5 14,0 C8,9 -8,9 -14,0Z','#e0485f')+P('M-14,0 C-6,3 6,3 14,0','none','#8a2a40',1.6)+P('M-4,5 C-1,6 2,6 5,4.6','none','#fff',2,'opacity=".8"')}[m]+'</g>'
    if c.get('mole'):o+=f'<circle cx="{x0+34}" cy="357" r="2.2" fill="#7a4048"/>'
    return o,F
# ---------- 髪 ----------
def hair(c):
    rnd=random.Random(c['seed']);b,i2=c['hair'],c.get('hair2',c['hair']);ln=sh(b,.62);bk=c['back'];t=c.get('turn',0)
    L={'long':430,'straight':450,'wavy':430,'pony':150,'side':160,'bob':215,'short':170,'bun':150,'braid':160,'twin':160}[bk]
    wv,wn=(11,5) if bk=='wavy' else (3,2);back=''
    sp={'long':1.12,'straight':.98,'wavy':1.3,'bob':1.08,'short':1.0}.get(bk,.86)
    N=15
    ks=sorted(range(N),key=lambda k:-abs(k-(N-1)/2))
    back+=f'<ellipse cx="300" cy="262" rx="112" ry="122" fill="{sh(b,.42)}"/>'
    for k in ks:
        s=(k/(N-1)-.5)*2;x1=300+s*(122 if L>300 else 108);x2=300+s*(128*sp+(26 if L>300 else 0))+rnd.uniform(-9,9);y2=165+L*(1-.1*abs(s))+rnd.uniform(-14,14)
        curl=(-s*26 if L<300 else s*16)
        p=((300+s*52,152+abs(s)*22),(300+s*(136 if L>300 else 122)*min(1.1,sp),215),(x1+s*(10*sp if L>300 else -4),165+L*.62),(x2+curl,y2))
        back+=tress(p,54 if L>300 else 46,b,i2,ln,rnd,.5,.45,None,.5,wv*(1 if k%2 else -1),wn,dark=.3-.12*abs(s),lines=3)
    if bk in('pony','side'):
        sd=c.get('pside',1)
        for k in range(7):
            f=k/6;q=(lambda x,y:(300+sd*(x-300),y))
            if bk=='pony':p=(q(352,150),q(430+f*60,70+f*40),q(470+30*f-40*(1-f),300),q(400+90*f+rnd.uniform(-8,8),470-abs(f-.4)*90))
            else:p=(q(392,330),q(440+f*30,360),q(452+14*f-30*(1-f),460),q(400+66*f+rnd.uniform(-6,6),620-abs(f-.4)*80))
            back+=tress(p,40,b,i2,ln,rnd,.4,.5,(.28,.42),.5,5*(1 if k%2 else -1),3,dark=.1*(1-f),lines=3)
    if bk=='twin':
        for sd in(-1,1):
            for k in range(6):
                f=k/5;q=(lambda x,y:(300+sd*(x-300),y));p=(q(388,196),q(470+f*40,170+f*30),q(470+f*36,360),q(420+f*76+rnd.uniform(-8,8),560-abs(f-.5)*90))
                back+=tress(p,38,b,i2,ln,rnd,.4,.5,(.26,.4),.5,6*(1 if k%2 else -1),3.4,dark=.08*(1-f),lines=3)
    if bk=='bun':
        for r,(x,y,a) in enumerate(((368,138,0),(368,138,60),(368,138,120))):
            back+=f'<g transform="rotate({a} {x} {y})">'+tress(((x-42,y+6),(x-34,y-44),(x+34,y-44),(x+42,y+8)),46,b,i2,ln,rnd,.6,.5,(.35,.6),.8,lines=4)+'</g>'
        back+=f'<circle cx="368" cy="138" r="13" fill="{sh(b,.2)}" stroke="{ln}" stroke-width="1.5"/>'
    # 前：横の束
    side='';ln2=ln;ys={'long':560,'straight':560,'wavy':560,'bob':395,'short':352}.get(bk,430)
    for m in(-1,1):
        q=lambda x,y:(300+m*(x-300),y)
        for k,(dx,w,yy,) in enumerate(((22,30,ys),(10,24,ys-52),(0,17,ys-105 if ys>450 else ys-34))):
            e=(16 if ys>450 else -6)
            p=(q(358,176),q(404+dx*.4,226),q(392+dx*.6,(ys+260)/2),q(384+dx+e+rnd.uniform(-5,5),yy))
            side+=tress(p,w,b,i2,ln2,rnd,.5,.4,(.2,.32),.55,wv*.7*(1 if k%2 else -1),wn,dark=.06*k,lines=2)
        if bk=='braid':
            for i in range(8):
                x=300+m*(104+6*math.sin(i*.8)+i*1.2);y=400+i*28;r=25-i*1.4;cc=mix(b,i2,i/8)
                g,d=lg([(0,li(cc,.35)),(.5,cc),(1,sh(cc,.35))])
                dd=f'M{x},{y-r*.95} C{x+r*1.25},{y-r*.8} {x+r*.95},{y+r*.6} {x},{y+r} C{x-r*.95},{y+r*.6} {x-r*1.25},{y-r*.8} {x},{y-r*.95}Z'
                side+=d+P(dd,f'url(#{g})',ln,1.5)+P(f'M{x-r*.6},{y-r*.55} C{x-r*.3},{y} {x-r*.1},{y+r*.4} {x},{y+r*.85} M{x+r*.6},{y-r*.55} C{x+r*.3},{y} {x+r*.1},{y+r*.4} {x},{y+r*.85} M{x},{y-r*.8} V{y+r*.8}','none',sh(cc,.5),1.1,'opacity=".6"')+P(f'M{x-r*.75},{y-r*.45} C{x-r*.7},{y-r*.1} {x-r*.55},{y+r*.1} {x-r*.4},{y+r*.3}','none',li(cc,.8),2.4,'opacity=".6"')
            x=300+m*113;side+=tress(((x,628),(x+8*m,650),(x+4*m,676),(x+10*m,706)),24,i2,i2,ln,rnd,.6,.4,None)
            side+=f'<rect x="{x-14}" y="616" width="28" height="15" rx="6" fill="{c.get("rib","#fff")}" stroke="{ln}" stroke-width="1.4"/>'
    # 頭のてっぺん
    ap=c.get('apex',300);pk=140 if c['tips'] in(T['part'],T['long']) else 176
    cap=f'M194,262 C176,120 262,92 300,92 C338,92 424,120 406,262 C394,204 {ap+44},{pk+34} {ap},{pk} C{ap-44},{pk+34} 206,204 194,262Z'
    g,d=lg([(0,li(b,.1)),(.5,b),(1,sh(b,.1))]);top=d+P(cap,f'url(#{g})',ln,1.6)
    ap=c.get('apex',300);tips=c['tips'];fr=''
    order=sorted(range(len(tips)),key=lambda k:-abs(tips[k][0]-ap))
    for k in order:
        x,y,w=tips[k][:3];s=(x-ap)/110;mid=tips[k][3] if len(tips[k])>3 else 0
        p=((ap+s*20,104+abs(s)*10),(ap+(x-ap)*.86+s*14,118+abs(s)*30),(ap+(x-ap)*1.12+mid,188+abs(s)*14),(x,y))
        fr+=('',(p,w))[1] and tress(p,w,b,i2 if c.get('tipcol') else mix(b,i2,.35),ln,rnd,.42,.55,(.36,.52),.72,lines=3)
    shadow=''.join(P(shape(((ap+(x-ap)/110*20,104),(ap+(x-ap)*.86,118),(ap+(x-ap)*1.12,190),(x+4,y+13)),w*1.05,.42,.55),'#e58f92') for x,y,w,*_ in tips)
    # はねた細い毛
    fly=''
    for q in (c.get('fly') or ([((300,96),(284,58),(316,40),(340,58))] if c['fit'] in('jacket','labcoat') else [])):fly+=P(shape(q,8,.5,.3),b,ln,1.3)
    for m in(-1,1):fly+=P(shape(((300+m*104,210),(300+m*128,250),(300+m*124,300),(300+m*140,330)),4,.4,.3),b,ln,.9)
    return back,side,top,fr,shadow,fly
T=dict( # 前髪の毛先 (x,y,太さ[,ふくらみ])
 full=[(206,318,34),(226,290,36),(250,272,38),(275,284,38),(300,268,36),(325,284,38),(350,270,38),(374,290,36),(394,318,34)],
 sweep=[(206,322,34),(222,296,40),(246,290,44,-8),(276,296,46,-12),(306,284,44,-14),(336,266,42,-10),(362,262,38),(384,290,36),(396,322,32)],
 part=[(204,330,36,-6),(218,306,40,-10),(236,272,40,-14),(262,236,34,-14),(338,236,34,14),(364,272,40,14),(382,306,40,10),(396,330,36,6)],
 hime=[(206,340,30),(220,280,34),(242,276,36),(264,278,36),(287,276,36),(310,278,36),(333,276,36),(356,278,36),(379,280,34),(394,340,30)],
 long=[(204,332,34),(216,304,38,-8),(240,300,46,-14),(270,306,44,-20),(296,282,38,-18),(358,240,38,12),(382,292,42,10),(397,330,34)])
C=dict(
 barrier=dict(hair='#4a6fd8',hair2='#8fd4ff',back='long',tips=T['sweep'],eye='#3f86f0',eye2='#8ff0ff',mouth='calm',brow=1,turn=-.6,rot=-3,fit='armor',c1='#e6ecf8',c2='#2c4a94',c3='#ffc94d',acc=['tiara']),
 charge=dict(hair='#f6cf74',hair2='#ff9ec4',back='wavy',tips=T['part'],eye='#e8902f',eye2='#ffe27a',mouth='smile',turn=.5,rot=4,fit='robe',c1='#4b3d8f',c2='#fbeed6',c3='#ffd166',acc=['moon','ear']),
 attack=dict(hair='#e8473f',hair2='#ffae4a',back='pony',tips=T['full'],eye='#f0562f',eye2='#ffd34a',mouth='open',brow=5,turn=-.6,rot=-5,fit='jacket',c1='#f0a02c',c2='#2b2f4e',c3='#fff0c8',acc=['tie'],pside=1),
 pierce=dict(hair='#dfe3f2',hair2='#ff8fa8',back='short',tips=T['long'],eye='#d8344f',eye2='#ff9a8a',ek='sharp',mouth='calm',brow=8,turn=.5,rot=4,apex=330,fit='coat',c1='#7a1f33',c2='#2d2238',c3='#e9d6a0',acc=['ear','clip']),
 amp=dict(hair='#ff8cc0',hair2='#a06cf0',back='bob',tips=T['sweep'],eye='#9a4bf0',eye2='#ff9af0',mouth='open',brow=3,wink=1,turn=-.5,rot=6,fit='jacket',c1='#2f2742',c2='#ef4f6b',c3='#ffd34d',acc=['phone']),
 revo=dict(hair='#3a3350',hair2='#d8344f',back='straight',tips=T['long'],eye='#e23c3c',eye2='#ffb05a',ek='sharp',mouth='smirk',brow=7,turn=.5,rot=-4,apex=330,fit='coat',c1='#a5252f',c2='#241d30',c3='#ffcf5a',acc=['beret'],fly=[]),
 reflect=dict(hair='#b9e2fb',hair2='#8fa6ff',back='straight',tips=T['hime'],eye='#3a7fe8',eye2='#9af0ff',ek='cool',mouth='calm',brow=2,turn=-.5,rot=3,fit='suit',c1='#29468f',c2='#f4f8ff',c3='#6cb6ff',acc=['glasses','snow']),
 dodge=dict(hair='#35b8b4',hair2='#a8ffd8',back='side',tips=T['sweep'],eye='#18a894',eye2='#a8ffd0',ek='sharp',mouth='smirk',brow=4,turn=.5,rot=-5,fit='ninja',c1='#232f5c',c2='#3b4f8e',c3='#7fd6ff',acc=['clip','tie2']),
 heal=dict(hair='#a4e4b8',hair2='#fff2a8',back='braid',tips=T['full'],eye='#35a35c',eye2='#d8ff8a',mouth='smile',turn=.5,rot=4,fit='labcoat',c1='#f7fbff',c2='#5fbf8a',c3='#ffcf6a',rib='#fff',acc=['flower']),
 store=dict(hair='#a06a48',hair2='#f0b878',back='bun',tips=T['part'],eye='#9a5f28',eye2='#ffcf7a',mouth='smile',mole=1,turn=-.5,rot=-4,fit='apron',c1='#2f7d57',c2='#f6ead0',c3='#e2574c',acc=['ear','pin']),
 swap=dict(hair='#ff9a4a',hair2='#ffe08a',back='wavy',tips=T['sweep'],eye='#22a070',eye2='#c8ff9a',mouth='open',wink=-1,brow=3,turn=.5,rot=-5,fit='tux',c1='#2b3266',c2='#c9343f',c3='#ffce4a',acc=['hat'],fly=[]),
 steal=dict(hair='#8a5cd0',hair2='#ff8fd0',back='long',tips=T['long'],eye='#f2a22c',eye2='#fff08a',ek='sharp',mouth='lip',brow=4,turn=-.5,rot=5,apex=330,fit='coat',c1='#2c2350',c2='#5d3aa0',c3='#ffd05a',acc=['mask','ear']),
 null=dict(hair='#46386a',hair2='#b08cff',back='bob',tips=T['hime'],eye='#8f62e8',eye2='#f0b0ff',ek='cool',mouth='calm',turn=.5,rot=-3,fit='goth',c1='#2c2440',c2='#f3eefc',c3='#7a52c0',acc=['ribbon']))
for n,k in enumerate(C):C[k]['seed']=n+1
def obj(d,col,ln=None,w=1.6):g,df=lg([(0,li(col,.3)),(.45,col),(1,sh(col,.28))]);return df+P(d,f'url(#{g})',ln or sh(col,.6),w)
def gem(x,y,r,col):return obj(f'M{x},{y-r*1.3} L{x+r},{y} L{x},{y+r*1.3} L{x-r},{y}Z',col)+P(f'M{x},{y-r*1.3} L{x+r*.4},{y-r*.1} L{x},{y+r*.1} L{x-r*.4},{y-r*.1}Z','#fff',None,0,'opacity=".7"')
def acc(c,layer):
    o='';c3=c['c3'];gold='#ffcf5a'
    for a in c['acc']:
        if layer=='f':
            if a=='tiara':o+=obj('M218,190 C246,150 354,150 382,190 C352,168 326,164 316,164 L300,186 L284,164 C274,164 248,168 218,190Z',gold)+gem(300,150,13,'#5fd0ff')+gem(262,164,6,'#9fe6ff')+gem(338,164,6,'#9fe6ff')
            if a=='moon':o+=f'<g transform="translate(388 196) rotate(20)">'+obj('M0,-26 A26,26 0 1 0 18,18 A21,21 0 1 1 0,-26Z',gold)+gem(22,-14,6,'#ff9ec4')+'</g>'
            if a=='ear':
                for x in(205,395):o+=f'<circle cx="{x}" cy="334" r="4.6" fill="{gold}" stroke="#9a6a20" stroke-width="1.2"/>'+P(f'M{x},339 v9','none',gold,2)+gem(x,358,7,c['eye'])
            if a=='clip':o+=obj('M372,214 L402,238 L397,245 L367,221Z',c3)+obj('M364,227 L394,251 L389,258 L359,234Z',c3)
            if a=='tie':o+=f'<g transform="translate(356 142) rotate(28)">'+obj('M0,0 C-34,-30 -52,-10 -44,14 C-34,28 -14,12 0,2Z',c3)+obj('M0,0 C34,-30 52,-10 44,14 C34,28 14,12 0,2Z',c3)+obj('M-8,-9 h16 v18 h-16Z',sh(c3,.1))+'</g>'
            if a=='tie2':o+=f'<g transform="translate(396 338) rotate(20)"><rect x="-20" y="-9" width="40" height="18" rx="8" fill="{c3}" stroke="{sh(c3,.6)}" stroke-width="1.5"/></g>'
            if a=='phone':
                o+=P('M192,280 C170,60 430,60 408,280','none','#2a2240',17)+P('M192,276 C172,66 428,66 408,276','none',c3,6)+P('M214,160 C250,104 330,96 368,130','none','#fff',4,'opacity=".6"')
                for x in(170,392):o+=obj(f'M{x+14},252 h10 a14,14 0 0 1 14,14 v42 a14,14 0 0 1 -14,14 h-10 a14,14 0 0 1 -14,-14 v-42 a14,14 0 0 1 14,-14Z',c3,'#2a2240',2.2)+f'<circle cx="{x+19}" cy="287" r="10" fill="#fff" opacity=".85"/><circle cx="{x+19}" cy="287" r="5" fill="#ff6fae"/>'
                for x,s in((226,-1),(374,1)):o+=obj(f'M{x-26},{134+4*s} C{x-14},100 {x+s*12},78 {x+s*18},68 C{x+s*24},88 {x+22},110 {x+28},{134-4*s}Z','#2f2742','#1c1530',2)+obj(f'M{x-12},122 C{x-4},106 {x+s*12},94 {x+s*14},86 C{x+s*18},98 {x+12},108 {x+14},122Z','#ff8cc0')
            if a=='beret':o+=obj('M200,182 C164,118 224,54 320,56 C412,60 446,122 398,178 C352,142 252,142 200,182Z',c['c1'],None,2)+obj('M202,186 C256,146 350,144 396,182 L393,163 C346,128 256,130 205,168Z',sh(c['c1'],.3))+P('M262,80 C304,64 352,70 382,96','none','#ff9a94',7,'opacity=".55"')+obj('M300,96 l8,17 19,2 -14,13 4,19 -17,-9 -17,9 4,-19 -14,-13 19,-2Z',gold)
            if a=='snow':
                o+='<g transform="translate(218 212)">'+''.join(f'<g transform="rotate({k*60})">'+P('M0,0 V-22 M0,-13 L-6,-19 M0,-13 L6,-19','none','#5a86d8',4.6)+P('M0,0 V-22 M0,-13 L-6,-19 M0,-13 L6,-19','none','#fff',2.6)+'</g>' for k in range(6))+'</g>'
            if a=='flower':
                for x,y,s,col in((214,196,1,'#ffd76a'),(238,172,.72,'#fff4d0'),(203,226,.6,'#ffb0c4')):o+=f'<g transform="translate({x} {y}) scale({s})">'+''.join(f'<ellipse cx="0" cy="-15" rx="10" ry="15" transform="rotate({k*72})" fill="{col}" stroke="{sh(col,.5)}" stroke-width="1.5"/>' for k in range(5))+'<circle r="7" fill="#ff9a4a"/></g>'
            if a=='pin':o+=gem(232,214,9,c3)+gem(222,232,6,gold)
            if a=='hat':o+='<g transform="rotate(12 330 130)">'+obj('M272,128 L262,30 C292,12 372,12 402,30 L392,128Z',c['c1'],None,2)+obj('M268,96 L396,96 L393,128 L271,128Z',c['c2'])+obj('M224,132 C252,112 412,112 440,132 C436,156 228,156 224,132Z',c['c1'],None,2)+P('M286,34 L294,88','none','#fff',8,'opacity=".28"')+gem(300,112,12,gold)+obj('M312,104 C330,60 372,44 392,52 C384,84 350,108 318,114Z','#ff6f7a')+'</g>'
            if a=='ribbon':o+='<g transform="translate(378 178) rotate(26)">'+obj('M0,0 C-46,-44 -70,-16 -62,20 C-48,42 -18,18 0,4Z',c3)+obj('M0,0 C46,-44 70,-16 62,20 C48,42 18,18 0,4Z',c3)+obj('M-6,6 L-26,58 L-8,48 L2,60 L4,8Z',sh(c3,.12))+obj('M6,6 L26,58 L10,48 L2,60 L0,8Z',sh(c3,.12))+gem(0,3,11,'#f0b0ff')+'</g>'
        if layer=='g':
            t=c.get('turn',0);x0=300+11*t
            if a=='glasses':
                for m in(-1,1):o+=f'<rect x="{x0+m*44-34}" y="284" width="68" height="52" rx="21" fill="#dff2ff" fill-opacity=".14" stroke="#2f3b66" stroke-width="3"/>'+P(f'M{x0+m*44-20},294 l-7,15 M{x0+m*44-10},292 l-9,20','none','#fff',3,'opacity=".75"')
                o+=P(f'M{x0-10},304 C{x0-4},299 {x0+4},299 {x0+10},304','none','#2f3b66',3)
            if a=='mask':
                h=lambda m:' '.join(f'{"M" if i==0 else "C" if i in(1,) else ""}{x0+m*x},{y}' for i,(x,y) in enumerate([(13,308),(18,276),(66,272),(80,292),(78,326),(58,336),(42,335),(24,333),(14,322),(13,308)]))+'Z'
                b=f'M{x0},280 C{x0-26},256 {x0-76},254 {x0-108},268 C{x0-102},322 {x0-76},346 {x0-44},345 C{x0-20},343 {x0-8},326 {x0},318 C{x0+8},326 {x0+20},343 {x0+44},345 C{x0+76},346 {x0+102},322 {x0+108},268 C{x0+76},254 {x0+26},256 {x0},280Z'
                o+=f'<path d="{b} {h(-1)} {h(1)}" fill-rule="evenodd" fill="#fdf9ff" stroke="#5a3a8a" stroke-width="2"/>'+P(f'M{x0-104},272 C{x0-74},260 {x0-26},262 {x0},286 C{x0+26},262 {x0+74},260 {x0+104},272','none',gold,4)+gem(x0,286,7,'#ff6fae')
    return o
def girl(c):
    '''600x800 の中に描く。髪・顔・服の重なりはここで決める'''
    back,side,top,fr,sd,fly=hair(c);f,F=face(c);r=c.get('rot',0);h=f'<g transform="rotate({r} 300 420)">'
    c1=dict(c);body=G.body(c1)
    o=h+back+'</g>'
    o+=f'<g transform="translate(300 392) scale(1.3 1.36) translate(-200 -283)">{body}</g>'
    # 首の影
    o+=h+f+G.clip(F,f'<g opacity=".40">{sd}</g>')+acc(c,'g')+side+top+fr+fly+acc(c,'f')+'</g>'
    return o
def doc(items,w,h,vb):
    return f'<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="{vb}">{items}</svg>'
if __name__=='__main__':
    o='';
    for n,(k,c) in enumerate(C.items()):o+=f'<svg x="{n%5*600}" y="{n//5*800}" width="600" height="800" viewBox="0 0 600 800">{girl(c)}</svg>'
    open('vt.html','w').write(doc(o,3000,2400,'0 0 3000 2400'))
