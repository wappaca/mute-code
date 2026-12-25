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
