# 手のスキン：ネイル（素肌・赤いネイル・フリルの袖・真珠）と、レースの手袋（黒・金の指輪・むらさきのリボン）
s=open('/home/claude/model/parts.py').read();a=s.index("cu=lathe(CUFF");exec(s[:a])
import cv2
def frill(z0,z1,r0,r1,m,name,waves=14,amp=.05,n=168,rows=7):
  v=[];f=[]
  for j in range(rows):
    t=j/(rows-1);
    for i in range(n):
      q=i/n*math.tau;r=r0+(r1-r0)*t+amp*t*math.sin(q*waves);v.append((r*math.cos(q),r*math.sin(q)+.12,z0+(z1-z0)*t+.02*math.cos(q*waves)*t))
  k=len(v)
  for x,y,z in v[:k]:
    r=math.hypot(x,y-.12);v_=(x*(1-.045/r),(y-.12)*(1-.045/r)+.12,z);v.append(v_)
  for j in range(rows-1):
    for i in range(n):
      p,q,r_,s_=j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i
      f+=[(p,q,r_,s_),(k+p,k+s_,k+r_,k+q)]
  j=rows-1
  for i in range(n):f.append((j*n+i,j*n+(i+1)%n,k+j*n+(i+1)%n,k+j*n+i))
  me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.materials.append(m);o=bpy.data.objects.new(name,me);sc.collection.objects.link(o)
  bm=me;bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');bpy.ops.object.shade_smooth_by_angle(angle=math.radians(60));return o
def ball(p,r,m,sc_=(1,1,1),rot=(0,0,0),seg=16):
  bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=seg//2,radius=r,location=(0,0,0));o=bpy.context.object;o.data.materials.append(m)
  o.data.transform(Matrix.Translation(p)@__import__('mathutils').Euler(rot).to_matrix().to_4x4()@Matrix.Diagonal((*sc_,1)));bpy.ops.object.shade_smooth();return o
def ring(p,r,t,m,rot):
  bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=36,minor_segments=8);o=bpy.context.object;o.data.materials.append(m)
  o.data.transform(Matrix.Translation(p)@__import__('mathutils').Euler(rot).to_matrix().to_4x4());bpy.ops.object.shade_smooth();return o
skin=mat('Skin','FFD9C2',.5,.08,.15);nail=mat('Nail','F0436E',.15,.7);wh=mat('Wh','FFFAF5',.5,.05);pink=mat('Pk','F07FB0',.5,.05);pearl=mat('Pearl','FFF6EE',.15,.7);gold=mat('Gld','FFC23A',.22,.5)
glove=mat('Gl','3B2D55',.42,.2);lace=mat('Lace','B58BEB',.5,.1);pur=mat('Pur','6B47B5',.5,.05);gem=mat('Gem','FF5C8A',.1,.9)
def bow(z,m,k):
  y=-.66;ps=[]
  for d in(-1,1):ps.append(ball((d*.2,y,z),.19,m,(1,.42,.7),(0,d*.3,0)));ps.append(ball((d*.12,y+.0,z-.24),.16,m,(.4,.25,1),(0,d*.35,0)))
  ps.append(ball((0,y-.05,z),.085,k));return ps
def nails(m):return [ball((.205,-.80,-.135),.115,m,(1.18,.36,.86),(math.radians(-8),math.radians(-10),math.radians(8)))]
def parts(kind,hi):
  n=1 if hi else .5
  if kind=='nail':
    ps=[frill(-.86,-1.16,.5,.8,wh,'f1',12,.055,168 if hi else 84),frill(-1.08,-1.42,.56,.86,pink,'f2',12,.055,168 if hi else 84),lathe([(.3,-1.2),(.6,-1.22),(.62,-9 if not hi else -2.6)],pink,'s',32)]
    ps+=[ball((.5*math.cos(i/18*math.tau),.12+.45*math.sin(i/18*math.tau),-.84),.062,pearl,seg=12) for i in range(18)]
    return ps+nails(nail)+bow(-1.2,nail,pearl)
  ps=[frill(-.9,-1.2,.5,.78,lace,'f1',16,.04,176 if hi else 96),lathe([(.3,-1.05),(.58,-1.08),(.6,-1.2),(.62,-9 if not hi else -2.6)],glove,'s',32)]
  ps+=[ring((-.193,-.33,.3),.262,.034,gold,(0,0,0)),ball((-.193,-.6,.3),.092,gem,(1,.8,1))]
  return ps+bow(-1.14,lace,gold)
def col(o):return [((c/1.055+.055/1.055)**2.4 if 0 else c) for c in srgb(o.data.materials[0].diffuse_color)]
def srgb(c):return [x*12.92 if x<=.0031308 else 1.055*x**(1/2.4)-.055 for x in list(c)[:3]]
HANDCOL=dict(nail='FFD9C2',glove='43335F')
bpy.data.objects.remove(f)if 0 else None
for k in('nail','glove'):
  ps=parts(k,False);save('fist_'+k,*merge([grab(f,hexl(HANDCOL[k]),ao)]+[grab(o,srgb(o.data.materials[0].diffuse_color)) for o in ps]))
  for o in ps:bpy.data.objects.remove(o)
b=s.index("  for o in list(sc.objects):bpy.data.objects.remove(o)");c=s.index("  white=mat('White'")
import textwrap;exec(textwrap.dedent(s[b:c]))
from mathutils import Euler
for k,m in(('nail',skin),('glove',glove)):
  f=mkfist(.35);f.data.materials.append(m);ps=[f]+parts(k,True)
  for o in ps:o.rotation_euler=(math.radians(-6),0,math.radians(-10))
  shot('ui_fist_'+k,512,512,2.62,-.03,-.42,64);clear()
R2=R+'Resources/Naakore/Art3D/';import shutil
for k in('nail','glove'):
  shutil.copy(f'{OUT}/fist_{k}.bytes',R2);im=cv2.imread(f'{OUT}/ui_fist_{k}.png',-1);a_=im[...,3].astype(np.float32)*np.clip((512-6-np.arange(512))/95,0,1)[:,None]
  rgb=im[...,:3].copy();m=im[...,3]>8;kk=np.ones((3,3),np.uint8)
  for _ in range(10):
    w=cv2.blur(m.astype(np.float32),(3,3));q=cv2.blur(rgb.astype(np.float32)*m[...,None],(3,3));new=(w>0)&~m;rgb[new]=q[new]/w[new][:,None];m|=new
  cv2.imwrite(R2+f'fist_{k}.png',np.dstack([rgb,a_.astype(np.uint8)]))
