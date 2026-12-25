# ガチャマシン（透明の絵）とカプセル（5レア × 閉じた／上／下）
import bpy,math,random,sys
MODE,SZ,SMP,OUT=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4]
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;R=random.Random(5)
def mat(c,r=.3,m=0,e=0,a=1,tr=0,coat=.5):
  q=bpy.data.materials.new('m');q.use_nodes=True;b=q.node_tree.nodes['Principled BSDF'];b.inputs['Base Color'].default_value=(*c,1);b.inputs['Roughness'].default_value=r;b.inputs['Metallic'].default_value=m;b.inputs['Alpha'].default_value=a;b.inputs['Transmission Weight'].default_value=tr;b.inputs['Coat Weight'].default_value=coat
  if e:b.inputs['Emission Color'].default_value=(*c,1);b.inputs['Emission Strength'].default_value=e
  return q
def add(o,m,b=0,sm=1):
  o.data.materials.append(m)
  for p in o.data.polygons:p.use_smooth=bool(sm)
  if b:q=o.modifiers.new('b','BEVEL');q.width=b;q.segments=5;q.limit_method='ANGLE'
  return o
def cube(x,y,z,sx,sy,sz,m,b=.08):bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=bpy.context.object;o.scale=(sx,sy,sz);bpy.ops.object.transform_apply(scale=True,location=False);return add(o,m,b,0)
def cyl(x,y,z,r,h,m,rot=(0,0,0),b=.03,r2=None):bpy.ops.mesh.primitive_cone_add(radius1=r,radius2=r if r2 is None else r2,depth=h,location=(x,y,z),rotation=rot,vertices=72);return add(bpy.context.object,m,b,0)
def sph(x,y,z,r,m,rot=(0,0,0)):bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=(x,y,z),rotation=rot,segments=64,ring_count=32);return add(bpy.context.object,m)
def tor(x,y,z,a,b,m,rot=(0,0,0)):bpy.ops.mesh.primitive_torus_add(location=(x,y,z),rotation=rot,major_radius=a,minor_radius=b,major_segments=96,minor_segments=20);return add(bpy.context.object,m)
import bmesh
def half(x,y,z,r,m,up,rot=(0,0,0)):
  o=sph(x,y,z,r,m,rot);b=bmesh.new();b.from_mesh(o.data);bmesh.ops.delete(b,geom=[v for v in b.verts if (v.co.z<-1e-4 if up else v.co.z>1e-4)],context='VERTS');b.to_mesh(o.data);q=o.modifiers.new('s','SOLIDIFY');q.thickness=.07*r;return o
COL=dict(c=((.62,.68,.78),(.95,.96,1)),r=((.03,.22,.9),(.75,.9,1)),sr=((1,.55,.04),(1,.93,.6)),ur=((.95,.05,.55),(1,.95,.7)),sec=((.02,.01,.05),(1,.75,.2)))
gold=mat((1,.62,.16),.18,1);wh=mat((.95,.95,.97),.25)
def capsule(x,y,z,r,k,rot,part='all'):
  A,B=COL[k];met=k in('sr','sec')
  a=mat(A,.16,.75 if k=='sr' else 0,0,1,0,1);
  if k=='ur':# 虹色の上半分
    n=a.node_tree.nodes;l=a.node_tree.links;t=n.new('ShaderNodeTexCoord');s=n.new('ShaderNodeSeparateXYZ');mt=n.new('ShaderNodeMath');mt.operation='ARCTAN2';l.new(t.outputs['Object'],s.inputs[0]);l.new(s.outputs[0],mt.inputs[0]);l.new(s.outputs[1],mt.inputs[1]);d=n.new('ShaderNodeMath');d.operation='MULTIPLY_ADD';d.inputs[1].default_value=2/math.tau;d.inputs[2].default_value=.5;l.new(mt.outputs[0],d.inputs[0]);h=n.new('ShaderNodeCombineColor');h.mode='HSV';f=n.new('ShaderNodeMath');f.operation='FRACT';l.new(d.outputs[0],f.inputs[0]);l.new(f.outputs[0],h.inputs[0]);h.inputs[1].default_value=.88;h.inputs[2].default_value=1;b=n['Principled BSDF'];l.new(h.outputs[0],b.inputs['Base Color']);l.new(h.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=.35
  bt=mat(B,.12,1 if k=='sec' else 0,0,1,0,1)
  if part!='bot':half(x,y,z,r,a,True,rot)
  if part!='top':half(x,y,z,r*.985,bt,False,rot)
  if part!='top':tor(x,y,z,r*1.0,r*.045,gold if k in('sr','ur','sec') else wh,rot)
  if k=='sec' and part!='bot':
    for i in range(5):t=i*math.tau/5;q=sph(x+r*.72*math.cos(t),y+r*.72*math.sin(t),z+r*.69,r*.075,gold)
def light():
  for loc,rot,e,s,c in(((-4,-6,7),(.75,0,-.5),900,4,(1,.96,.9)),((5,-4,3),(1.1,0,.9),420,4,(.75,.85,1)),((0,4,6),(-.8,0,0),600,3,(1,.6,.85))):bpy.ops.object.light_add(type='AREA',location=loc,rotation=rot);l=bpy.context.object.data;l.energy=e;l.size=s;l.color=c
def run(cam,look,lens,w,h,out):
  c=bpy.data.cameras.new('c');o=bpy.data.objects.new('c',c);sc.collection.objects.link(o);sc.camera=o;o.location=cam;from mathutils import Vector;o.rotation_euler=(Vector(look)-Vector(cam)).to_track_quat('-Z','Y').to_euler();c.lens=lens
  sc.render.engine='CYCLES';sc.cycles.samples=SMP;sc.cycles.use_denoising=True;sc.cycles.max_bounces=8;sc.cycles.transparent_max_bounces=16;sc.render.film_transparent=True;sc.view_settings.view_transform='Standard';sc.render.resolution_x=w;sc.render.resolution_y=h;sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA';sc.render.filepath=out;bpy.ops.render.render(write_still=True)
sc.world=bpy.data.worlds.new('W');sc.world.use_nodes=True;q=sc.world.node_tree.nodes['Background'];q.inputs[0].default_value=(.55,.5,.8,1);q.inputs[1].default_value=.55
light()
if MODE=='machine':
  pk=mat((.9,.05,.3),.22,0,0,1,0,1);dk=mat((.12,.03,.28),.3);ye=mat((1,.7,.1),.25,.2);nv=mat((.05,.05,.2),.4)
  cube(0,0,1.1,3.1,2.4,2.2,pk,.22);cube(0,0,2.28,3.35,2.65,.22,gold,.08);cube(0,0,-.05,3.4,2.7,.24,gold,.08)
  cube(0,-1.2,.62,1.25,.12,.75,dk,.1);cube(0,-1.27,.62,1.0,.06,.52,mat((.01,.005,.03),.6),.08);cube(0,-1.42,.3,1.3,.45,.08,gold,.03) # 出口
  cyl(0,-1.25,1.55,.55,.16,gold,(math.pi/2,0,0),.04);cyl(0,-1.36,1.55,.42,.14,wh,(math.pi/2,0,0),.04);cube(0,-1.5,1.55,.72,.16,.17,ye,.06)
  for x in(-1.1,1.1):
    cyl(x,-1.23,1.55,.24,.08,ye,(math.pi/2,0,0),.03);cyl(x,-1.25,.6,.17,.1,mat((1,.85,.4),.4,0,3),(math.pi/2,0,0),.03)
  for i in range(9):sph(-1.4+i*.35,-1.36,2.28,.07,mat((1,.9,.6),.4,0,6))
  cyl(0,0,2.5,1.45,.3,dk,b=.05)
  ks=['c','r','sr','ur','c','r','r','c','sr','ur','sec','c','r','sr']
  P=[];n=0
  while len(P)<46 and n<60000:
    n+=1;x,y,z=R.uniform(-1.5,1.5),R.uniform(-1.5,1.5),R.uniform(2.95,4.35)
    if math.hypot(x,y,(z-4.05))>1.36 or (z>4.0 and R.random()<.8):continue
    if all(math.dist((x,y,z),p)>.62 for p in P):P.append((x,y,z))
  for i,p in enumerate(sorted(P,key=lambda p:p[2])):capsule(*p,.32,ks[i%14],(R.uniform(-1,1),R.uniform(-1,1),R.uniform(0,6)))
  g=mat((.85,.93,1),.02,0,0,.13,0,1);sph(0,0,4.05,1.78,g);tor(0,0,2.72,1.42,.1,gold);cyl(0,0,5.88,.5,.16,gold,b=.05);cyl(0,0,6.02,.34,.2,pk,b=.05);sph(0,0,6.28,.2,ye)
  run((0,-11,4.1),(0,0,3.05),50,SZ*3//4,SZ,OUT)
else:# capsule: 3段（閉・上・下）×5色
  for i,k in enumerate(('c','r','sr','ur','sec')):
    for j,part in enumerate(('all','top','bot')):capsule((i-2)*2.4,0,(1-j)*2.4,1,k,(.35,-.12,0),part)
  c=bpy.data.cameras.new('c');o=bpy.data.objects.new('c',c);sc.collection.objects.link(o);sc.camera=o;o.location=(0,-20,0);o.rotation_euler=(math.pi/2,0,0);c.type='ORTHO';c.ortho_scale=12
  sc.render.engine='CYCLES';sc.cycles.samples=SMP;sc.cycles.use_denoising=True;sc.render.film_transparent=True;sc.view_settings.view_transform='Standard';sc.render.resolution_x=SZ;sc.render.resolution_y=SZ*3//5;sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA';sc.render.filepath=OUT;bpy.ops.render.render(write_still=True)
