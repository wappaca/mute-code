# ホーム画面の背景：夜景の見える、カードルーム（丸窓・ランプ・本棚・机）
import bpy,math,random,sys
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;rnd=random.Random(4)
def mat(n,c,r=.5,m=0,e=0,ec=None):
  a=bpy.data.materials.new(n);a.use_nodes=True;b=a.node_tree.nodes['Principled BSDF'];b.inputs['Base Color'].default_value=(*c,1);b.inputs['Roughness'].default_value=r;b.inputs['Metallic'].default_value=m
  if e:b.inputs['Emission Color'].default_value=(*(ec or c),1);b.inputs['Emission Strength'].default_value=e
  return a
def ob(o,m,b=0):
  o.data.materials.append(m)
  if b:q=o.modifiers.new('b','BEVEL');q.width=b;q.segments=3
  for p in o.data.polygons:p.use_smooth=False
  return o
def cube(x,y,z,sx,sy,sz,m,b=.02):bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=bpy.context.object;o.scale=(sx,sy,sz);bpy.ops.object.transform_apply(scale=True,location=False,rotation=False);return ob(o,m,b)
def cyl(x,y,z,r,h,m,rot=(0,0,0),v=48):bpy.ops.mesh.primitive_cylinder_add(radius=r,depth=h,location=(x,y,z),rotation=rot,vertices=v);return ob(bpy.context.object,m,.01)
def sph(x,y,z,r,m):bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=(x,y,z));o=ob(bpy.context.object,m);[setattr(p,'use_smooth',True) for p in o.data.polygons];return o
wood=mat('w',(.16,.055,.03),.35);wood2=mat('w2',(.30,.12,.055),.4);wall=mat('wa',(.045,.06,.17),.7);gold=mat('g',(.9,.58,.18),.25,1);red=mat('r',(.45,.03,.05),.85);navy=mat('n',(.03,.05,.18),.8);cream=mat('c',(.9,.82,.68),.8);lamp=mat('l',(1,.62,.28),.5,0,9);glassm=mat('gl',(.02,.03,.08),.05)
# 床・壁
cube(0,2,-.05,16,14,.1,wood2)
for i in range(16):cube(-8+i*1.0+.5,2,.004,.02,14,.01,wood,.0)
cube(0,8.1,3,16,.2,8,wall)
for x in (-6.8,-3.1,3.1,6.8):cube(x,7.9,3.2,.34,.3,7.6,wood,.04)
cube(0,7.86,.55,16,.3,1.1,wood,.04);cube(0,7.8,1.14,16,.4,.1,gold,.02);cube(0,7.8,6.6,16,.5,.22,wood,.04);cube(0,7.72,6.46,16,.4,.06,gold,.01)
# アーチの大きい窓（中央）＋空
sky=bpy.data.materials.new('sky');sky.use_nodes=True;nt=sky.node_tree;nt.nodes.clear();o_=nt.nodes.new('ShaderNodeOutputMaterial');em=nt.nodes.new('ShaderNodeEmission');rp=nt.nodes.new('ShaderNodeValToRGB');tc=nt.nodes.new('ShaderNodeTexCoord');sx=nt.nodes.new('ShaderNodeSeparateXYZ')
nt.links.new(tc.outputs['Generated'],sx.inputs[0]);nt.links.new(sx.outputs['Z'],rp.inputs[0]);nt.links.new(rp.outputs[0],em.inputs[0]);nt.links.new(em.outputs[0],o_.inputs[0]);em.inputs[1].default_value=1.5
cr=rp.color_ramp;cr.elements[0].position=.0;cr.elements[0].color=(1,.42,.30,1);cr.elements[1].position=1;cr.elements[1].color=(.03,.05,.24,1)
for p,c in((.22,(.85,.25,.42,1)),(.5,(.25,.14,.5,1)),(.75,(.07,.08,.36,1))):e=cr.elements.new(p);e.color=c
cube(0,7.70,3.55,5.0,.02,4.6,sky,0)
star=mat('st',(1,.95,.8),.5,0,14)
for i in range(110):sph(rnd.uniform(-2.4,2.4),7.66,rnd.uniform(3.2,5.8),rnd.choice([.008,.011,.016]),star)
moon=mat('mo',(1,.9,.7),.5,0,7);cyl(1.15,7.65,4.9,.36,.02,moon,(math.pi/2,0,0),64)
# 街の灯
city=mat('ci',(.05,.035,.12),.9)
for i in range(34):
  x=-2.5+i*.152;h=rnd.uniform(.25,1.15);cube(x,7.64,1.25+h/2,.15,.03,h,city,0)
  for j in range(int(h*9)):
    if rnd.random()<.5:cube(x+rnd.uniform(-.045,.045),7.62,1.3+rnd.random()*h*.9,.018,.01,.024,mat(f'k{i}{j}',rnd.choice([(1,.7,.3),(1,.85,.55),(.6,.8,1)]),.5,0,6),0)
# 窓わく（上は丸）
for x in(-2.55,-.85,.85,2.55):cube(x,7.52,3.2,.13,.16,4.1,gold if abs(x)>2 else wood,.02)
for z in(1.22,2.7,4.15):cube(0,7.54,z,5.1,.12,.09,wood,.02)
bpy.ops.mesh.primitive_torus_add(location=(0,7.52,4.2),rotation=(math.pi/2,0,0),major_radius=2.55,minor_radius=.09,major_segments=96);ob(bpy.context.object,gold)
import bmesh
_o=bpy.context.object;_b=bmesh.new();_b.from_mesh(_o.data);bmesh.ops.delete(_b,geom=[v for v in _b.verts if v.co.y<-.02],context='VERTS');_b.to_mesh(_o.data)
# 丸の外側の壁をふさぐ
import bmesh
me=bpy.data.meshes.new('sp');bm=bmesh.new();N=48
for s in(-1,1):
  arc=[bm.verts.new((s*2.55*math.sin(a),7.56,4.2+2.55*math.cos(a))) for a in [math.pi/2*k/N for k in range(N+1)]];c=bm.verts.new((s*2.62,7.56,6.9));t=bm.verts.new((0,7.56,6.9))
  for k in range(N):bm.faces.new((arc[k],arc[k+1],c))
  bm.faces.new((arc[0],t,c))
bm.to_mesh(me);o=bpy.data.objects.new('sp',me);sc.collection.objects.link(o);me.materials.append(wall)
# カーテン
for s in(-1,1):
  for k in range(9):
    x=s*(2.72+k*.115);cyl(x,7.35+.05*math.sin(k*2),3.45,.085+.02*(k%2),5.4,red,(0,0,0),20)
  bpy.ops.mesh.primitive_torus_add(location=(s*3.15,7.3,2.4),major_radius=.52,minor_radius=.05);q=bpy.context.object;q.scale=(1,.35,1);ob(q,gold)
cyl(0,7.3,6.25,.05,7.6,gold,(0,math.pi/2,0))
# 天井・はり・壁かざり・ひも電球
cube(0,3,8.05,16,12,.1,wall)
for y in(0,2.5,5,7.6):cube(0,y,7.86,16,.35,.34,wood,.04)
for x in(-4.6,0,4.6):cube(x,3,7.9,.3,12,.3,wood,.04)
cube(-7.9,3,3.5,.2,12,9,wall);cube(7.9,3,3.5,.2,12,9,wall)
bulb=mat('bu',(1,.75,.4),.5,0,16)
for a,b,y,d in((-7.6,0,6.6,.9),(0,7.6,6.6,.9),(-7.6,7.6,4.2,1.1)):
  n=22;pr=None
  for i in range(n+1):
    t=i/n;x=a+(b-a)*t;z=7.55-d*4*t*(1-t);sph(x,y,z,.055,bulb)
    if pr:
      q=cyl((x+pr[0])/2,y,(z+pr[1])/2+.05,.01,math.hypot(x-pr[0],z-pr[1]),wood,(0,math.pi/2-math.atan2(z-pr[1],x-pr[0]),0),8)
    pr=(x,z)
# 本棚（左右）
bc=[mat(f'b{i}',c,.7) for i,c in enumerate([(.4,.05,.06),(.05,.1,.35),(.05,.25,.14),(.5,.3,.08),(.25,.08,.3),(.7,.6,.45)])]
for s in(-1,1):
  X=s*5.0;cube(X,7.55,3.2,2.9,.1,5.2,wood,.02)
  for z in(1.1,2.15,3.2,4.25,5.3):
    cube(X,7.25,z,2.9,.6,.08,wood2,.015);x=X-1.35
    while x<X+1.3 and z<5:
      if rnd.random()<.12:x+=.3;sph(x,7.15,z+.2,.15,gold);x+=.3;continue
      w=rnd.uniform(.07,.16);h=rnd.uniform(.55,.85);cube(x+w/2,7.2,z+.04+h/2,w*.94,.42,h,rnd.choice(bc),.008);x+=w
  for x in(X-1.45,X+1.45):cube(x,7.25,3.2,.1,.62,5.2,wood,.02)
# つり下げランプ
for x,z,y in((-3.3,4.7,5.0),(3.3,4.7,5.0),(-6.0,4.1,3.4),(6.0,4.1,3.4)):
  cyl(x,y,z+1.6,.015,3,gold);cyl(x,y,z+.17,.12,.08,gold);sph(x,y,z,.2,lamp);bpy.ops.object.light_add(type='POINT',location=(x,y-.3,z));bpy.context.object.data.energy=330;bpy.context.object.data.color=(1,.6,.3);bpy.context.object.data.shadow_soft_size=.25
# 手前の丸テーブルとカード・チップ・じゅうたん
cyl(0,3.4,.015,4.6,.03,red,v=96);bpy.ops.mesh.primitive_torus_add(location=(0,3.4,.03),major_radius=4.35,minor_radius=.05,major_segments=96);ob(bpy.context.object,gold)
for x in(-4.2,4.2):
  cyl(x,4.4,.95,1.15,.12,wood,v=64);cyl(x,4.4,1.015,1.05,.03,navy,v=64);cyl(x,4.4,.45,.14,.95,wood);cyl(x,4.4,.05,.6,.08,wood)
  for i in range(5):
    q=cube(x-.5+i*.25,4.1+.04*i,1.045+i*.006,.26,.38,.008,cream if i%2 else mat(f'cd{x}{i}',(.95,.6,.1),.5),.004);q.rotation_euler=(0,0,-.5+i*.24)
  for i in range(3):
    for j in range(rnd.randint(3,7)):cyl(x+.15+i*.25,4.75-.1*i,1.05+j*.035,.1,.03,[red,gold,navy][i],v=32)
bpy.ops.object.light_add(type='AREA',location=(0,-1,5.5),rotation=(.6,0,0));l=bpy.context.object.data;l.energy=520;l.size=5;l.color=(.75,.8,1)
bpy.ops.object.light_add(type='AREA',location=(0,7.2,4),rotation=(-math.pi/2,0,0));l=bpy.context.object.data;l.energy=240;l.size=4;l.color=(1,.5,.55)
sc.world=bpy.data.worlds.new('W');sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.05,.06,.14,1)
cam=bpy.data.cameras.new('c');co=bpy.data.objects.new('c',cam);sc.collection.objects.link(co);sc.camera=co;co.location=(0,-4.9,2.5);co.rotation_euler=(math.radians(94),0,0);cam.lens=30;cam.dof.use_dof=True;cam.dof.focus_distance=5;cam.dof.aperture_fstop=.55
W=int(sys.argv[1]);sc.render.engine='CYCLES';sc.cycles.samples=int(sys.argv[2]);sc.cycles.use_denoising=True;sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Punchy' if True else '';sc.render.resolution_x=W;sc.render.resolution_y=W;sc.render.filepath=sys.argv[3];sc.render.image_settings.file_format='PNG';bpy.ops.render.render(write_still=True)
