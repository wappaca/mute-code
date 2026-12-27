# 「じぶんの写真」カード：写真の上に重ねる枠・名前・効果・小さいアイコン（すきとおった絵）→ Data~/cards_over.bytes
import patt2,subprocess,shutil,os
from patt2 import *
from PIL import Image
D='/home/claude/wappaca/mute-code/unity/Naakore/Data~/'
def over(id_):
  bk=id_[:4]=='back';k=('y' if id_=='back_s' else 'n') if bk else T[DEF[id_][1]];a,b,d,h=B0[k];o=''
  hexa=lambda x,y,r:'M'+' L'.join(f'{x+r*math.sin(j*math.tau/6):.1f},{y-r*math.cos(j*math.tau/6):.1f}' for j in range(6))+'Z'
  fr=f'<rect x="5" y="5" width="{CW-10}" height="{CH-10}" rx="24" fill="none" stroke="{mix(b,a,.45)}" stroke-width="13"/><rect x="13" y="13" width="{CW-26}" height="{CH-26}" rx="18" fill="none" stroke="#fff" stroke-width="4"/>'
  if bk:return fr+f'<g filter="url(#sh)"><path d="{hexa(MX,CH-78,58)}" fill="#fff" stroke="{mix(b,a,.45)}" stroke-width="5"/></g>'+icon(HANDS,MX,CH-78,1.95,d)
  i,df=lg([(0,mix(b,'#000000',.45),0),(.45,mix(b,'#000000',.45),.72),(1,mix(b,'#000000',.5),.96)]);o+=df+f'<rect y="300" width="{CW}" height="{CH-300}" fill="url(#{i})"/>'
  nm=DEF[id_][0];o+=txt(nm,MX,381,{2:86,3:74}[len(nm)],'#fff',f'stroke="{mix(b,"#000000",.6)}" stroke-width="13" stroke-linejoin="round" paint-order="stroke"')
  t=FX[id_];o+=f'<rect x="24" y="434" width="{CW-48}" height="64" rx="14" fill="#fffdf6"/>'+txt(t,MX,466,min(42,280/tw(t)),mix(d,'#000000',.15))
  return o+fr+f'<g filter="url(#sh)"><path d="{hexa(62,66,47)}" fill="#fff" stroke="{mix(b,a,.45)}" stroke-width="5"/></g>'+icon(DEF[id_][2],62,66,1.5,d)
ids=[d[0] for d in defs]+['back_b','back_s'];o='<filter id="sh" x="-20%" y="-20%" width="140%" height="140%"><feDropShadow dx="0" dy="3" stdDeviation="4" flood-color="#140a20" flood-opacity=".5"/></filter>'+f'<clipPath id="cp"><rect width="{CW}" height="{CH}" rx="26"/></clipPath>'
for n,i in enumerate(ids):o+=f'<svg x="{(n%5+.5)*2048/5-CW/2:.2f}" y="{(n//5+.5)*2048/3-CH/2:.2f}" width="{CW}" height="{CH}" viewBox="0 0 {CW} {CH}"><g clip-path="url(#cp)">{over(i)}</g></svg>'
open('photo.html','w').write(f'<style>{FT} body{{margin:0;background:transparent}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" style="display:block">{o}</svg>')
sj='/home/claude/wappaca/mute-code/unity/Naakore/Blender~/skin/shot.js';subprocess.check_call(['node',sj,os.path.abspath('photo.html'),os.path.abspath('photo.png'),'2048','2048'])
im=Image.open('photo.png').convert('RGBA');im.save('/tmp/x.png',compress_level=9);shutil.move('/tmp/x.png',D+'cards_over.bytes');print(CW,CH,ids,os.path.getsize(D+'cards_over.bytes')//1024)
bg=Image.new('RGBA',im.size,(150,190,170,255));bg.alpha_composite(im);bg.convert('RGB').resize((1100,1100)).save('/tmp/ov.jpg')
