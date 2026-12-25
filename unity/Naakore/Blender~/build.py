import bpy,re,math,sys,numpy as np
from mathutils import Matrix,Vector
from shapely.geometry import box,Point,Polygon
from shapely import affinity
from shapely.ops import unary_union
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
R='/home/claude/wappaca/mute-code/unity/Naakore/'
src=open(R+'Rules/NaakoreCards.cs').read()
font=bpy.data.fonts.load(R+'Resources/Naakore/Fonts/MPLUSRounded1c-ExtraBold.ttf')
lin=lambda c:c/12.92 if c<=.04045 else ((c+.055)/1.055)**2.4
def mat(n,h,rough=.38,coat=.1,sss=0):
  m=bpy.data.materials.new(n);
  if not m.node_tree:m.use_nodes=True
  b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
  c=[lin(int(h[i:i+2],16)/255) for i in(0,2,4)]+[1];b.inputs['Base Color'].default_value=c;m.diffuse_color=c
  b.inputs['Roughness'].default_value=rough;b.inputs['Coat Weight'].default_value=coat;b.inputs['Coat Roughness'].default_value=.2
  if sss:b.inputs['Subsurface Weight'].default_value=sss;b.inputs['Subsurface Radius'].default_value=(.12,.05,.02)
  return m
M={'Navy':mat('Navy','23305E'),'Yellow':mat('Yellow','F5A623'),'Red':mat('Red','E0412F'),'Blue':mat('Blue','2B6CD4'),'Green':mat('Green','1F9A5A'),'Cream':mat('Cream','F6F1E6')}
Hand=mat('Hand','F7AE2E',.42,.15,.12);Table=mat('Table','2C5AA8',.6,0)
def polys(b):
  g=Polygon()
  for k,a in re.findall(r'Shape\.(Circle|Rect)\(([^)]*)\)',b):
    v=[x.strip().rstrip('f') for x in a.split(',')];cut=v[-1]=='true';n=[float(x) for x in v[:-1]]
    if k=='Circle':s=Point(n[0],n[1]).buffer(n[2],quad_segs=7)
    else:
      r=min(n[4],n[2]/2-.01,n[3]/2-.01);s=box(n[0]+r,n[1]+r,n[0]+n[2]-r,n[1]+n[3]-r)
      s=s.buffer(r,quad_segs=4) if r>0 else s
      if n[5]:s=affinity.rotate(s,n[5],origin=(n[6],n[7]))
    g=g.difference(s) if cut else unary_union([g,s])
  return affinity.affine_transform(g,[1/48,0,0,-1/48,-.5,.5])
def rr(w,h,r):return box(-w/2+r,-h/2+r,w/2-r,h/2-r).buffer(r,quad_segs=6)
def tomesh(o,m):
  bpy.context.collection.objects.link(o);bpy.context.view_layer.update()
  me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()));bpy.data.objects.remove(o)
  me.materials.clear();me.materials.append(m);x=bpy.data.objects.new('p',me);bpy.context.collection.objects.link(x);return x
def ext(g,z0,z1,bev,m):
  """2D図形を z0〜z1 の厚みに。角は bev で丸める"""
  g=g.buffer(-bev*.0).simplify(.0008);c=bpy.data.curves.new('c','CURVE');c.dimensions='2D';c.fill_mode='BOTH'
  c.extrude=(z1-z0)/2-bev;c.bevel_depth=bev;c.bevel_resolution=1;c.offset=-bev
  for p in (g.geoms if hasattr(g,'geoms') else [g]):
    for ring in [p.exterior,*p.interiors]:
      q=list(ring.coords)[:-1];s=c.splines.new('POLY');s.points.add(len(q)-1);s.use_cyclic_u=True
      for i,(x,y) in enumerate(q):s.points[i].co=(x,y,0,1)
  o=tomesh(bpy.data.objects.new('c',c),m);o.data.transform(Matrix.Translation((0,0,(z0+z1)/2)));return o
def text(t,size,z0,z1,m):
  c=bpy.data.curves.new('t','FONT');c.body=t;c.font=font;c.size=size;c.align_x='CENTER';c.align_y='CENTER';c.resolution_u=2
  b=.004;c.extrude=(z1-z0)/2-b;c.bevel_depth=b;c.bevel_resolution=0;c.offset=-b*.5
  o=tomesh(bpy.data.objects.new('t',c),m);v=[x.co for x in o.data.vertices];cx=(min(a.x for a in v)+max(a.x for a in v))/2;cy=(min(a.y for a in v)+max(a.y for a in v))/2
  o.data.transform(Matrix.Translation((-cx,-cy,(z0+z1)/2)));return o
def join(ps,name,smooth=True):
  bpy.ops.object.select_all(action='DESELECT')
  for p in ps:p.select_set(True)
  bpy.context.view_layer.objects.active=ps[0];bpy.ops.object.join();o=ps[0];o.name=o.data.name=name
  if smooth:bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))
  return o
W,H=1.2,1.678;T=.03
hands=polys(re.search(r'Hands = new\[\]\{(.*?)\};',src,re.S)[1])
outer=rr(W,H,.105);inner=rr(W-.064,H-.064,.075)
mv=lambda g,s,y,f=1:affinity.translate(affinity.scale(g,s*f,s,origin=(0,0)),0,y)
defs=re.findall(r'Add\("(\w+)","([^"]+)",CardColor\.(\w+),"[^"]*","([^"]*)",new\[\]\{(.*?)\}\);',src,re.S)
cards={}
for id_,nm,col,_,b in defs:
  basic=col=='Navy';ink=M['Yellow'] if basic else M['Navy'] if col=='Yellow' else M['Cream']
  bk,bi=(M['Navy'],M['Yellow']) if basic else (M['Yellow'],M['Navy'])
  ps=[ext(outer,-T,T,.012,M['Cream']),ext(inner,T-.01,T+.006,.003,M[col]),ext(inner,-T-.006,-T+.01,.003,bk),
   ext(mv(polys(b),.72,.18),T-.002,T+.022,.005,ink),ext(mv(hands,1.02,0,-1),-T-.02,-T+.002,.004,bi)]
  t=text(nm,.27,T-.002,T+.02,ink);t.data.transform(Matrix.Translation((0,-.42,0)));ps.append(t)
  cards[id_]=join(ps,'Card_'+id_)
# --- 手
d=np.load('/home/claude/model/fist.npz');me=bpy.data.meshes.new('Fist');me.from_pydata(d['v'].tolist(),[],d['f'].tolist());me.update()
fist=bpy.data.objects.new('Fist',me);sc.collection.objects.link(fist);me.materials.append(Hand)
bpy.context.view_layer.objects.active=fist;fist.select_set(True)
s=fist.modifiers.new('s','SMOOTH');s.factor=.5;s.iterations=3;dm=fist.modifiers.new('d','DECIMATE');dm.ratio=.14
for m in('s','d'):bpy.ops.object.modifier_apply(modifier=m)
bpy.ops.object.shade_smooth()
if fist.data.polygons and sum((p.center-Vector((0,0,0))).dot(p.normal) for p in fist.data.polygons)<0:fist.data.flip_normals()
def lathe(pts,m,name,n=64):
  v=[];f=[]
  for r,z in pts:
    for i in range(n):a=i/n*math.tau;v.append((r*math.cos(a),r*math.sin(a)+.12,z))
  for j in range(len(pts)-1):
    for i in range(n):f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
  me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.materials.append(m);o=bpy.data.objects.new(name,me);sc.collection.objects.link(o);return o
sl=lathe([(.62,-2.2),(.6,-1.2),(.585,-1.12)],M['Navy'],'a');cu=lathe([(.46,-.9),(.6,-.87),(.665,-.9),(.7,-.98),(.7,-1.22),(.67,-1.29),(.58,-1.31)],M['Cream'],'b')
sleeve=join([sl,cu],'Sleeve');sleeve.parent=fist
# --- コレクション
def coll(n):c=bpy.data.collections.new(n);sc.collection.children.link(c);return c
C1,C2,C3=coll('Cards'),coll('Fist'),coll('Stage')
def mvc(o,c):
  for x in list(o.users_collection):x.objects.unlink(o)
  c.objects.link(o)
for o in cards.values():mvc(o,C1)
mvc(fist,C2);mvc(sleeve,C2)
# --- 並べる：手のうしろに特殊10枚の扇、手前に基本3枚
sp=[i for i,*_ in defs if i not in('barrier','charge','attack')]
fist.scale=(1.55,)*3;fist.location=(0,-.1,3.25);fist.rotation_euler=(math.radians(-4),0,math.radians(-9))
for k,i in enumerate(sp):
  a=math.radians(-81+18*k);o=cards[i];rad=3.35
  o.matrix_world=Matrix.Translation((math.sin(a)*rad,1.15+k*.075,2.35+math.cos(a)*rad))@Matrix.Rotation(a,4,'Y')@Matrix.Rotation(math.radians(90),4,'X')@Matrix.Scale(.84,4)
for k,(i,z) in enumerate(zip(('barrier','charge','attack'),(12,0,-12))):
  x=(k-1)*1.7;o=cards[i];o.matrix_world=Matrix.Translation((x,-2.5+abs(k-1)*-.15,.72))@Matrix.Rotation(math.radians(z),4,'Z')@Matrix.Rotation(math.radians(62),4,'X')
# --- 舞台
v=[];n=20;prof=[(-14,0),(5,0)]+[(5+3*math.sin(t/n*math.pi/2),3-3*math.cos(t/n*math.pi/2)) for t in range(1,n+1)]+[(8,16)]
f=[]
for y,z in prof:v+= [(-22,y,z),(22,y,z)]
for j in range(len(prof)-1):f.append((2*j,2*j+1,2*j+3,2*j+2))
me=bpy.data.meshes.new('Table');me.from_pydata(v,[],f);me.materials.append(Table);tb=bpy.data.objects.new('Table',me);C3.objects.link(tb)
for p in me.polygons:p.use_smooth=True
def area(n,loc,tgt,size,e,col):
  l=bpy.data.lights.new(n,'AREA');l.size=size;l.energy=e;l.color=col;o=bpy.data.objects.new(n,l);o.location=loc;o.rotation_euler=(Vector(tgt)-Vector(loc)).to_track_quat('-Z','Y').to_euler();C3.objects.link(o)
area('Key',(-6,-8,9),(0,0,2.5),4,1150,(1,.95,.88));area('Fill',(8,-7,4),(0,0,2.5),6,330,(.75,.85,1));area('Rim',(4,5.5,8.5),(0,0,3),2.5,500,(1,.8,.5));area('Back',(0,2.4,3),(0,8,4),3,320,(.55,.75,1))
sc.world=bpy.data.worlds.new('World');sc.world.color=(.05,.08,.16)
cam=bpy.data.cameras.new('Camera');cam.lens=43;co=bpy.data.objects.new('Camera',cam);C3.objects.link(co);co.location=(0,-16.6,4.6);co.rotation_euler=(Vector((0,0,2.72))-co.location).to_track_quat('-Z','Y').to_euler();sc.camera=co
r=sc.render;r.engine='CYCLES';r.resolution_x=1920;r.resolution_y=1080;sc.view_settings.view_transform='Standard';sc.cycles.samples=96;sc.cycles.use_denoising=True;sc.cycles.max_bounces=6
font.pack()
tri=lambda o:sum(len(p.vertices)-2 for p in o.data.polygons)
print('TRIS',{k:tri(o) for k,o in cards.items()},'fist',tri(fist),tri(sleeve))
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/model/naakore_3d.blend',compress=True)

import os,io_scene_fbx
O='/home/claude/model/unity';os.makedirs(O,exist_ok=True)
sleeve.parent=fist
def ex(o,extra=()):
  keep=o.matrix_world.copy();o.matrix_world=Matrix.Identity(4);bpy.context.view_layer.update()
  bpy.ops.object.select_all(action='DESELECT')
  for x in (o,*extra):x.select_set(True)
  bpy.context.view_layer.objects.active=o
  bpy.ops.export_scene.fbx(filepath=f'{O}/{o.name}.fbx',use_selection=True,object_types={'MESH'},mesh_smooth_type='FACE',bake_anim=False,apply_scale_options='FBX_SCALE_ALL',path_mode='STRIP')
  o.matrix_world=keep
for o in cards.values():ex(o)
ex(fist,(sleeve,))
