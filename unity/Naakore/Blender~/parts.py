import sys;sys.path.insert(0,'/home/claude/model')
from kit import *
import os
from mathutils.bvhtree import BVHTree
OUT='/home/claude/model/out';bpy.context.view_layer.update()
hexl=lambda h:[int(h[i:i+2],16)/255 for i in(0,2,4)]
def save(name,V,I):
  V=np.array(V,'<f4');I=np.array(I,'<i4');open(f'{OUT}/{name}.bytes','wb').write(np.array([len(V),len(I)],'<i4').tobytes()+V.tobytes()+I.tobytes());print(name,len(V),len(I)//3)
def grab(o,col,ao=None,xf=None):
  """Blender(x,y,z) → Unity(x,z,y)。三角形の向きも入れ替える"""
  me=o.data;me.calc_loop_triangles();v=[];ix=[];key={}
  for t in me.loop_triangles:
    tri=[]
    for li,vi in zip(t.loops,t.vertices):
      p=me.vertices[vi].co;n=me.corner_normals[li].vector;k=(vi,round(n.x,2),round(n.y,2),round(n.z,2))
      if k not in key:
        key[k]=len(v);a=ao[vi] if ao is not None else 1;v.append((p.x,p.z,p.y,n.x,n.z,n.y,0,0,col[0]*a,col[1]*a,col[2]*a))
      tri.append(key[k])
    ix+=[tri[0],tri[2],tri[1]]
  return v,ix
def merge(ps):
  V=[];I=[]
  for v,i in ps:I+=[x+len(V) for x in i];V+=v
  return V,I
# ---- こぶし
def mkfist(ratio):
  d=np.load('fist.npz');me=bpy.data.meshes.new('Fist');me.from_pydata(d['v'].tolist(),[],d['f'].tolist());me.update()
  o=bpy.data.objects.new('Fist',me);sc.collection.objects.link(o);bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=o;o.select_set(True)
  s=o.modifiers.new('s','SMOOTH');s.factor=.5;s.iterations=3;m=o.modifiers.new('d','DECIMATE');m.ratio=ratio
  for k in('s','d'):bpy.ops.object.modifier_apply(modifier=k)
  bpy.ops.object.shade_smooth()
  if sum((p.center.dot(p.normal)) for p in o.data.polygons)<0:o.data.flip_normals()
  o.data.update();return o
def lathe(pts,m,name,n=40,cy=.12):
  v=[(r*math.cos(i/n*math.tau),r*math.sin(i/n*math.tau)+cy,z) for r,z in pts for i in range(n)]
  f=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n) for j in range(len(pts)-1) for i in range(n)]
  me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.materials.append(m);o=bpy.data.objects.new(name,me);sc.collection.objects.link(o)
  bpy.ops.object.select_all(action='DESELECT');bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.shade_smooth_by_angle(angle=math.radians(50));return o
CUFF=[(.46,-.9),(.6,-.87),(.665,-.9),(.7,-.98),(.7,-1.22),(.67,-1.29),(.58,-1.31)]
f=mkfist(.1);b=BVHTree.FromObject(f,bpy.context.evaluated_depsgraph_get())
rng=np.random.default_rng(1);dirs=rng.normal(size=(96,3));dirs/=np.linalg.norm(dirs,axis=1)[:,None]
ao=[]
for v in f.data.vertices:
  n=v.normal;h=0;w=0
  for q in dirs:
    c=n.x*q[0]+n.y*q[1]+n.z*q[2]
    if c<.05:continue
    w+=c;r=b.ray_cast(v.co+n*.012,Vector(q),.7)
    if r[0] is not None:h+=c*(1-r[3]/.7)
  ao.append(max(.42,1-1.15*h/w))
cu=lathe(CUFF,M['Cream'],'c');sl=lathe([(.3,-1.08),(.585,-1.1),(.6,-1.2),(.62,-9)],M['Navy'],'s',32)
for nm,c1,c2,c3 in(('fist_me','F7AE2E','F6F1E6','2A3B75'),('fist_op','EEF1F8','F5A623','B4372A')):
  save(nm,*merge([grab(f,hexl(c1),ao),grab(cu,hexl(c2)),grab(sl,hexl(c3))]))
# ---- ドーム（バリア）
n=40;pts=[(math.cos(t/14*math.pi/2),math.sin(t/14*math.pi/2)) for t in range(15)]
dm=lathe([(r if r>1e-4 else .001,z) for r,z in pts],M['Blue'],'d',n,0)
if sum(p.center.dot(p.normal) for p in dm.data.polygons)<0:dm.data.flip_normals()
save('dome',*grab(dm,(1,1,1)))
# ---- カード（表0〜1・裏・ふちを1つのUVに：材質で分けるため3つ）
W,H,T=1.2,1.68,.03;PX=330
ring=lambda ins:list(rr(W-2*ins,H-2*ins,max(.02,.12-ins)).exterior.coords)[:-1]
def disc(z,up,ins):
  r=ring(ins);v=[(0,z,0,0,up,0,.5,.5,1,1,1)];s=1 if up>0 else -1
  for x,y in r:v.append((x,z,y,0,up,0,.5+s*x/W,.5+y/H,1,1,1))
  I=[];m=len(r);area=sum(r[i][0]*r[(i+1)%m][1]-r[(i+1)%m][0]*r[i][1] for i in range(m))
  for i in range(m):
    a,c=i+1,(i+1)%m+1
    if (area>0)==(up>0):a,c=c,a
    I+=[0,a,c]
  return v,I
save('card_face',*disc(T/2+.004,1,.008));save('card_back',*disc(-T/2-.004,-1,.008))
V=[];I=[];prof=[(.008,T/2+.004,.8),(.0,T/2-.004,.35),(.0,-T/2+.004,-.35),(.008,-T/2-.004,-.8)];R=[ring(p[0]) for p in prof];m=len(R[0])
for (ins,z,ny),r in zip(prof,R):
  for i in range(m):
    x0,y0=r[i-1];x1,y1=r[(i+1)%m];nx,nz=(y1-y0),-(x1-x0);l=math.hypot(nx,nz) or 1
    if nx*r[i][0]+nz*r[i][1]<0:nx,nz=-nx,-nz
    k=math.sqrt(1-ny*ny);V.append((r[i][0],z,r[i][1],nx/l*k,ny,nz/l*k,0,0,.93,.90,.83))
for j in range(3):
  for i in range(m):
    a,b_,c,d=j*m+i,j*m+(i+1)%m,(j+1)*m+(i+1)%m,(j+1)*m+i
    p=np.array([V[a][:3],V[b_][:3],V[c][:3]]);nn=np.cross(p[1]-p[0],p[2]-p[0]);q=[a,b_,c,a,c,d]
    # Unity は時計回りが表（左手系）
    if nn@np.array(V[a][3:6])<0:q=[a,c,b_,a,d,c]
    I+=q
save('card_edge',V,I)
t=np.load(OUT+'/table_mesh.npz');save('table',t['v'],t['i'])
# ================= 絵 =================
if len(sys.argv)>1:
  for o in list(sc.objects):bpy.data.objects.remove(o)
  for m_ in M.values():
    pass
  sc.render.engine='CYCLES';sc.cycles.use_denoising=True;sc.view_settings.view_transform='Standard';sc.render.film_transparent=True;sc.cycles.max_bounces=5
  sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA'
  sc.world=bpy.data.worlds.new('W');sc.world.use_nodes=True;bg=sc.world.node_tree.nodes['Background'];bg.inputs[0].default_value=(.6,.72,1,1);bg.inputs[1].default_value=.45
  def area(loc,tgt,size,e,col):
    l=bpy.data.lights.new('L','AREA');l.size=size;l.energy=e;l.color=col;o=bpy.data.objects.new('L',l);o.location=loc;o.rotation_euler=(Vector(tgt)-Vector(loc)).to_track_quat('-Z','Y').to_euler();sc.collection.objects.link(o)
  area((-4,-6,5),(0,0,0),3,560,(1,.96,.9));area((5,-4,1),(0,0,0),3,110,(.7,.82,1));area((2.5,4,4),(0,0,0),2,420,(1,.85,.6))
  cam=bpy.data.cameras.new('C');cam.type='ORTHO';co=bpy.data.objects.new('C',cam);co.location=(0,-12,0);co.rotation_euler=(math.pi/2,0,0);sc.collection.objects.link(co);sc.camera=co
  def shot(name,w,h,ow,cx,cz,spp=64):
    co.location=(cx,-12,cz);cam.ortho_scale=ow;r=sc.render;r.resolution_x=w;r.resolution_y=h;sc.cycles.samples=spp;r.filepath=f'{OUT}/{name}.png';bpy.ops.render.render(write_still=True)
  def clear():
    for o in list(sc.objects):
      if o.type=='MESH':bpy.data.objects.remove(o)
  white=mat('White','EEF1F8',.42,.15);gold=mat('Gold','FFB61E',.22,.5);red=mat('HeartRed','FF4A3D',.22,.6);rs=mat('RedSl','B4372A',.5,0)
  for nm,skin,cuff,slv in(('fist',Hand,M['Cream'],M['Navy']),('fist_op',white,M['Yellow'],rs)):
    f=mkfist(.35);f.data.materials.append(skin);c=lathe(CUFF,cuff,'c',96);s=lathe([(.62,-2.6),(.6,-1.2),(.585,-1.12)],slv,'s',96)
    for o in(f,c,s):o.rotation_euler=(math.radians(-6),0,math.radians(-10))
    shot('ui_'+nm,512,512,2.62,-.03,-.42);clear()
  heart=unary_union([Point(-.4,.28).buffer(.44,quad_segs=24),Point(.4,.28).buffer(.44,quad_segs=24),affinity.rotate(box(-.56,-.56,.56,.56),45,origin=(0,0)).buffer(0).intersection(box(-1,-1,1,.3))])
  heart=heart.union(affinity.translate(affinity.rotate(box(-.56,-.56,.56,.56),45,origin=(0,0)),0,-.08)).buffer(-.12).buffer(.12)
  h=ext(heart,-.2,.2,.19,red);sub=h.modifiers.new('r','REMESH');sub.mode='VOXEL';sub.voxel_size=.025;sm=h.modifiers.new('s','SMOOTH');sm.iterations=18;h.data.polygons.foreach_set('use_smooth',[True]*len(h.data.polygons));sub.use_smooth_shade=True
  h.rotation_euler=(math.radians(84),0,math.radians(-8));shot('ui_heart',256,256,2.0,0,.02);clear()
  # チャージ：いなずまの付いた金のコイン
  disc_=Point(0,0).buffer(.86,quad_segs=32);bolt=Polygon([(.12,.62),(-.38,-.08),(-.06,-.08),(-.14,-.62),(.38,.1),(.06,.1)]).buffer(.05,quad_segs=6)
  ps=[ext(disc_,-.12,.1,.05,gold),ext(disc_.difference(Point(0,0).buffer(.7,quad_segs=32)),.05,.2,.05,gold),ext(bolt,.05,.2,.035,M['Navy'])];c=join(ps,'coin');c.rotation_euler=(math.radians(84),0,math.radians(-8))
  shot('ui_charge',256,256,1.9,0,0);clear()
