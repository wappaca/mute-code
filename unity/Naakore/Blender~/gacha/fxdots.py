from patt3 import leaf
import math
L=leaf(54);p=[]
def cell(n,b):p.append(f'<g transform="translate({n%4*128+64} {n//4*128+64})">{b}</g>')
d='<radialGradient id="s"><stop offset="0" stop-color="#fff"/><stop offset=".25" stop-color="#fff" stop-opacity=".62"/><stop offset=".6" stop-color="#fff" stop-opacity=".16"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient><radialGradient id="b" cx=".38" cy=".32"><stop offset="0" stop-color="#fff" stop-opacity=".75"/><stop offset=".5" stop-color="#9fdcff" stop-opacity=".16"/><stop offset=".86" stop-color="#ffb8f0" stop-opacity=".42"/><stop offset="1" stop-color="#8fe6ff" stop-opacity=".95"/></radialGradient><linearGradient id="g" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#fff6c0"/><stop offset=".45" stop-color="#ffcb3a"/><stop offset="1" stop-color="#d88a12"/></linearGradient><radialGradient id="r"><stop offset=".72" stop-color="#fff" stop-opacity="0"/><stop offset=".86" stop-color="#fff" stop-opacity=".95"/><stop offset=".9" stop-color="#fff" stop-opacity=".95"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient><radialGradient id="f" cx=".5" cy=".72" r=".62"><stop offset="0" stop-color="#fff"/><stop offset=".6" stop-color="#fff" stop-opacity=".7"/><stop offset="1" stop-color="#fff" stop-opacity=".15"/></radialGradient>'
cell(0,'<circle r="62" fill="url(#s)"/>')
cell(1,'<circle r="40" fill="url(#s)" opacity=".6"/><path d="M0,-60 Q5,-5 60,0 Q5,5 0,60 Q-5,5 -60,0 Q-5,-5 0,-60Z" fill="#fff"/>')
cell(2,'<path d="M0,52 C-40,20 -38,-34 -14,-52 L0,-36 L14,-52 C38,-34 40,20 0,52Z" fill="#fff"/><path d="M0,44 C-6,10 -4,-10 0,-30" stroke="#e8c0d0" stroke-width="4" fill="none" opacity=".7"/>')
cell(3,f'<path d="{L}" fill="#fff"/>'+''.join(f'<path d="M0,6L{40*math.sin(math.radians(t)):.0f},{-40*math.cos(math.radians(t)):.0f}" stroke="#c8a890" stroke-width="3"/>' for t in(0,33,-33,72,-72,180)))
cell(4,'<circle r="56" fill="url(#b)"/><path d="M-36,-20A42,42 0 0 1 -12,-40" stroke="#fff" stroke-width="8" stroke-linecap="round" fill="none"/><circle cx="26" cy="28" r="5" fill="#fff" opacity=".8"/>')
cell(5,'<path d="M-14,36 A19,14 -20 1 1 -18,24 V-46 L38,-56 V22 A19,14 -20 1 1 30,14 V-30 L-10,-22 V30Z" fill="#fff"/>')
cell(6,'<path d="M0,-56 C10,-26 32,-2 32,22 A32,32 0 0 1 -32,22 C-32,-2 -10,-26 0,-56Z" fill="#fff"/><path d="M-18,22A18,18 0 0 0 -4,38" stroke="#cfeeff" stroke-width="7" stroke-linecap="round" fill="none"/>')
cell(7,'<g stroke="#fff" stroke-width="7" stroke-linecap="round" fill="none">'+''.join(f'<path transform="rotate({i*60})" d="M0,0V-54M0,-24L-14,-38M0,-24L14,-38M0,-40L-9,-50M0,-40L9,-50"/>' for i in range(6))+'</g>')
cell(8,'<path d="M12,-62 L-34,8 L-6,6 L-18,62 L36,-14 L6,-12 L30,-62Z" fill="#fff" stroke="#fff" stroke-width="3" stroke-linejoin="round"/>')
cell(9,'<path d="M2,-60 C10,-30 44,-12 38,26 A40,36 0 0 1 -38,26 C-42,4 -22,-4 -20,-26 C-8,-20 -6,-8 -8,2 C8,-14 10,-36 2,-60Z" fill="url(#f)"/>')
cell(10,'<path d="'+'M'+' L'.join(f'{(56 if i%2==0 else 26)*math.sin(i*math.pi/5):.1f},{-(56 if i%2==0 else 26)*math.cos(i*math.pi/5):.1f}' for i in range(10))+'Z" fill="#fff" stroke="#fff" stroke-width="8" stroke-linejoin="round"/>')
cell(11,'<circle r="56" fill="#a8620a"/><circle r="52" fill="url(#g)"/><circle r="40" fill="none" stroke="#c07c14" stroke-width="5"/><path d="M-15,16V-6A6,6 0 0 1 -5,-10A6,6 0 0 1 6,-10A6,6 0 0 1 16,-6V8A18,18 0 0 1 -2,24A16,16 0 0 1 -15,16Z" fill="#c07c14"/><path d="M-34,-26A44,44 0 0 1 -8,-42" stroke="#fff" stroke-width="7" stroke-linecap="round" fill="none"/>')
cell(12,'<path d="M0,50 C-60,8 -56,-44 -26,-44 C-10,-44 0,-32 0,-24 C0,-32 10,-44 26,-44 C56,-44 60,8 0,50Z" fill="#fff"/>')
cell(13,'<path d="M-30,-48 L44,-14 L-8,52Z" fill="#fff" opacity=".8"/><path d="M-30,-48 L44,-14 L-4,-6Z" fill="#fff"/>')
cell(14,'<circle r="62" fill="url(#r)"/>')
cell(15,'<rect x="-34" y="-46" width="68" height="92" rx="6" fill="#fff"/>')
open('fxdots.html','w').write(f'<style>body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 512 512" style="display:block"><defs>{d}</defs>{"".join(p)}</svg>')
# レコード12枚と「いつもの」演出
R=[('#3b6bc4','♪'),('#e88a3c','♪'),('#e0603c','♨'),('#7a5be0','♪'),('#c8324a','♪'),('#23305e','✊'),('#2b4bd8','★'),('#b0842c','♪'),('#d84a9a','♪'),('#d82838','！'),('#1b1b22','♫'),('#8a1c3a','♪'),('#1e3f7a',''),('#b5542a',''),('#7a4a22',''),('#c22a9a',''),('#ff3d7f',''),('#5a10b8',''),('#c9962a',''),('#1f9c8a',''),('#e0561a','')]
FT="@font-face{font-family:MR;src:url('file:///home/claude/wappaca/mute-code/unity/Naakore/Resources/Naakore/Fonts/MPLUSRounded1c-ExtraBold.ttf')}"
o=''
for n,(c,g) in enumerate(R):
  o+=f'<g transform="translate({n*192+96} 96)"><circle r="88" fill="#000" opacity=".3" cy="4"/><circle r="86" fill="#15161d"/>'+''.join(f'<circle r="{q}" fill="none" stroke="#fff" stroke-opacity=".10" stroke-width="1.5"/>' for q in range(42,84,5))+f'<path d="M0,0L-60,-60A85,85 0 0 1 -20,-82Z M0,0L60,60A85,85 0 0 1 20,82Z" fill="#fff" opacity=".13"/><circle r="36" fill="{c}"/><circle r="36" fill="none" stroke="#fff" stroke-width="2.5"/><circle r="5" fill="#fff" cy="0"/><g transform="translate(0 -17) scale(.17)"><path d="M-14,36 A19,14 -20 1 1 -18,24 V-46 L38,-56 V22 A19,14 -20 1 1 30,14 V-30 L-10,-22 V30Z" fill="#fff"/></g><rect x="-14" y="15" width="28" height="4" rx="2" fill="#fff" opacity=".8"/></g>'
open('rec.html','w').write(f'<style>{FT}body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="{192*21}" height="192" style="display:block">{o}</svg>')
