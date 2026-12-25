import sys;sys.path.insert(0,'/home/claude/model')
from kit import *
import struct,os,cv2
from mathutils.bvhtree import BVHTree
OUT='/home/claude/model/out';os.makedirs(OUT,exist_ok=True)
W,H,T=1.2,1.68,.03
for m in bpy.data.materials:
  b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED');b.inputs['Roughness'].default_value=.9;b.inputs['Coat Weight'].default_value=0;b.inputs['Specular IOR Level'].default_value=.15
hands=polys(re.search(r'Hands = new\[\]\{(.*?)\};',src,re.S)[1])
defs=re.findall(r'Add\("(\w+)","([^"]+)",CardColor\.(\w+),"[^"]*","([^"]*)",new\[\]\{(.*?)\}\);',src,re.S)
mv=lambda g,s,x,y:affinity.translate(affinity.scale(g,s,s,origin=(0,0)),x,y)
def put(o,x,y):o.data.transform(Matrix.Translation((x,y,0)));return o
sc.render.engine='CYCLES';sc.cycles.use_denoising=True;sc.cycles.max_bounces=4;sc.view_settings.view_transform='Standard'
sun=bpy.data.lights.new('S','SUN');sun.energy=2.6;sun.angle=.25;so=bpy.data.objects.new('S',sun);so.rotation_euler=(math.radians(-38),math.radians(-30),0);sc.collection.objects.link(so)
sc.world=bpy.data.worlds.new('W');sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.8,.88,1,1);sc.world.node_tree.nodes['Background'].inputs[1].default_value=.55
cam=bpy.data.cameras.new('C');cam.type='ORTHO';co=bpy.data.objects.new('C',cam);co.location=(0,0,10);sc.collection.objects.link(co);sc.camera=co
def clear():
  for o in list(sc.objects):
    if o.type=='MESH':bpy.data.objects.remove(o)
def render(path,w,h,ow,spp,asp=1,nrm=False,transp=False):
  r=sc.render;r.resolution_x=w;r.resolution_y=h;r.pixel_aspect_y=asp;cam.ortho_scale=ow;sc.cycles.samples=spp;r.film_transparent=transp
  r.image_settings.file_format='PNG';r.image_settings.color_mode='RGBA' if transp else 'RGB';r.filepath=path;bpy.ops.render.render(write_still=True)
mode=sys.argv[1]
PX=330.;CX=2048/5;CY=2048/3
if mode=='cards':
  ids=[d[0] for d in defs]+['back_b','back_s']
  for n,id_ in enumerate(ids):
    c,r=n%5,n//5;x=(c-2)*CX/PX;y=(1-r)*CY/PX
    if id_.startswith('back'):
      bg,ink=(M['Navy'],M['Yellow']) if id_=='back_b' else (M['Yellow'],M['Navy'])
      ps=[ext(mv(hands,1.0,0,0),T-.002,T+.022,.006,ink)]
    else:
      _,nm,col,_,b=next(d for d in defs if d[0]==id_);ink=M['Yellow'] if col=='Navy' else M['Navy'] if col=='Yellow' else M['Cream'];bg=M[col]
      ps=[ext(mv(polys(b),.74,0,.2),T-.002,T+.026,.007,ink)]
      t=text(nm,.3 if len(nm)<3 else .28,T-.002,T+.022,ink);ps.append(put(t,0,-.47))
    ps+=[ext(rr(W,H,.12),-T,T,.012,M['Cream']),ext(rr(W-.09,H-.09,.085),T-.01,T-.0,.003,M['Cream'])]
    # 縁を立てて、内側の面を少しくぼませる
    rim=rr(W-.012,H-.012,.115).difference(rr(W-.1,H-.1,.08));ps+=[ext(rim,T-.004,T+.016,.006,M['Cream']),ext(rr(W-.09,H-.09,.085),T-.002,T+.003,.001,bg)]
    for p in ps:put(p,x,y)
  render(OUT+'/cards_raw.png',2048,2048,2048/PX,72,transp=True)
  # 法線：各軸を色にした発光材で上書きして撮る
  nm=bpy.data.materials.new('N');nm.use_nodes=True;nt=nm.node_tree;nt.nodes.clear();g=nt.nodes.new('ShaderNodeNewGeometry');a=nt.nodes.new('ShaderNodeVectorMath');a.operation='MULTIPLY_ADD';a.inputs[1].default_value=(.5,)*3;a.inputs[2].default_value=(.5,)*3
  e=nt.nodes.new('ShaderNodeEmission');o=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(g.outputs['Normal'],a.inputs[0]);nt.links.new(a.outputs[0],e.inputs[0]);nt.links.new(e.outputs[0],o.inputs[0])
  bpy.context.view_layer.material_override=nm;sc.view_settings.view_transform='Raw';sc.cycles.use_denoising=False
  sc.cycles.max_bounces=0;render(OUT+'/cards_nraw.png',2048,2048,2048/PX,16,transp=True)
if mode=='table':
  base=mat('T0','2C5394',.9,0);emb=mat('T1','3560A8',.9,0);bd=mat('T2','1D3A78',.9,0);fl=mat('T3','162C5E',.9,0);lab=mat('T4','4A6CB4',.9,0);gold=mat('T5','F5A623',.9,0);cr=mat('T6','F1EADB',.9,0);opc=mat('T7','B9C7E6',.9,0)
  O=[];X0,X1,Z0,Z1=-9,9,-6,7.5
  o=ext(box(-17,-14,17,14),-.1,0,.001,base);noexp=[o]
  bx=box(-1.98,-2.62,1.98,2.68).buffer(.18)
  keep=[bx,box(-3.95,-.55,-2.15,2.2),box(1.95,-1.3,3.75,1.35)]
  for r in range(-6,7):
    for c in range(-8,9):
      x=c*1.55+(r%2)*.775;y=r*1.3+.75;s=mv(hands,.8,x,y)
      if any(s.intersects(k) for k in keep) or abs(x)>9.6:continue
      s=affinity.rotate(s,-14);noexp.append(ext(s,-.01,.012,.005,emb))
  O+=[ext(rr(3.5,5.0,.3),-.02,.004,.001,bd)]
  O[-1].data.transform(Matrix.Translation((0,.025,0)))
  frame=lambda w,h,r,t:rr(w+2*t,h+2*t,r+t).difference(rr(w,h,r))
  def fr(x,y,w,h,r,t,z,m,b=.02):O.append(put(ext(frame(w,h,r,t),-.01,z,b,m),x,y))
  fr(0,.025,3.5,5.0,.3,.1,.09,gold,.03);fr(0,.025,3.3,4.8,.22,.022,.02,cr,.006)
  sw,sh=W*1.1,H*1.08
  for s,yy in((0,-1.25),(1,1.3)):
    for k,xx in((0,-.78),(1,.78)):
      O.append(put(ext(rr(sw,sh,.15),-.01,.006,.001,fl),xx,yy));fr(xx,yy,sw,sh,.15,.045,.05,gold if s==0 else opc,.014)
      noexp.append(put(text('基本' if k==0 else '特殊',.34,.004,.016,lab),xx,yy))
  disc=lambda r:Point(0,0).buffer(r,quad_segs=16)
  O.append(put(ext(disc(.30),0,.035,.012,gold),0,.025));noexp.append(put(ext(mv(hands,.5,0,0),.03,.05,.004,M['Navy']),0,.025))
  for x,y,t in((-3.05,.8,'山札'),(2.85,.2,'すて札')):
    O.append(put(ext(rr(W+.2,H+.2,.2),-.01,.006,.001,fl),x,y));fr(x,y,W+.2,H+.2,.2,.07,.07,cr,.022)
  lt=mat('T8','C8D4F0',.9,0);noexp.append(put(text('山札',.26,0,.012,lt),-3.05,.8+H/2+.36));noexp.append(put(text('すて札',.26,0,.012,lt),2.85,.2-H/2-.36))
  co.location=(0,.75,10)
  render(OUT+'/table_raw.png',2048,2048,18,64,asp=1)if 0 else None
  # 18×13.5 を 2048×1536 で撮り、あとで正方形にする
  render(OUT+'/table_raw.png',2048,1536,18,64)
  for x in noexp:bpy.data.objects.remove(x)
  ob=join(O,'Table');me=ob.data;me.calc_loop_triangles();print('table tris',len(me.loop_triangles))
  v=[];ix=[];key={}
  for t in me.loop_triangles:
    if t.normal.z<-.3:continue
    tri=[]
    for li,vi in zip(t.loops,t.vertices):
      p=me.vertices[vi].co;nn=me.corner_normals[li].vector;k=(round(p.x,4),round(p.y,4),round(p.z,4),round(nn.x,1),round(nn.y,1),round(nn.z,1))
      if k not in key:key[k]=len(v);v.append((p.x,p.z,p.y,nn.x,nn.z,nn.y,(p.x-X0)/18,(p.y-Z0)/13.5,1,1,1))
      tri.append(key[k])
    ix+=[tri[0],tri[2],tri[1]]
  b=len(v)
  for x,z in((X0,Z0),(X1,Z0),(X1,Z1),(X0,Z1)):v.append((x,0,z,0,1,0,(x-X0)/18,(z-Z0)/13.5,1,1,1))
  ix+=[b,b+2,b+1,b,b+3,b+2]
  np.savez(OUT+'/table_mesh.npz',v=np.array(v,'f4'),i=np.array(ix));print('verts',len(v),'tri',len(ix)//3)
