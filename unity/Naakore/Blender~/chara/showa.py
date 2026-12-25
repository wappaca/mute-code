import bpy,sys,pickle,numpy as np,math,json
sys.path.insert(0,'/home/claude/vr');import anim
# 使い方: show.py 出力 [[キャラ,動き,時刻,回転],…] 列数 幅
out,spec,cols,W=sys.argv[1],json.loads(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4]);zoom=json.loads(sys.argv[5]) if len(sys.argv)>5 else None
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;M={};MA={}
def mat(c,al):
  m=bpy.data.materials.new(c);m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();im=bpy.data.images.load(f'/home/claude/vr/{c}_atlas.png',check_existing=True);t=nt.nodes.new('ShaderNodeTexImage');t.image=im;v=nt.nodes.new('ShaderNodeVertexColor');v.layer_name='C';x=nt.nodes.new('ShaderNodeMix');x.data_type='RGBA';x.blend_type='MULTIPLY';x.inputs[0].default_value=1
  e=nt.nodes.new('ShaderNodeEmission');tr=nt.nodes.new('ShaderNodeBsdfTransparent');mx=nt.nodes.new('ShaderNodeMixShader');o=nt.nodes.new('ShaderNodeOutputMaterial');L=nt.links.new;L(t.outputs[0],x.inputs[6]);L(v.outputs[0],x.inputs[7]);L(x.outputs[2],e.inputs[0])
  if al:L(t.outputs[1],mx.inputs[0])
  else:g=nt.nodes.new('ShaderNodeMath');g.operation='GREATER_THAN';g.inputs[1].default_value=.5;L(t.outputs[1],g.inputs[0]);L(g.outputs[0],mx.inputs[0])
  L(tr.outputs[0],mx.inputs[1]);L(e.outputs[0],mx.inputs[2]);L(mx.outputs[0],o.inputs[0]);return m
for n,(c,clip,t,yaw) in enumerate(spec):
  if c not in M:M[c]=pickle.load(open(f'/home/claude/vr/{c}.pkl','rb'));MA[c]=(mat(c,0),mat(c,1))
  m=M[c];P,N=anim.skin(m,anim.sample(clip,t));q=anim.Q([0,1,0],yaw);a=math.radians(yaw);R=np.array([[math.cos(a),0,math.sin(a)],[0,1,0],[-math.sin(a),0,math.cos(a)]]);P=P@R.T;N=N@R.T
  P=P+np.array([(n%cols)*1.5,-(n//cols)*2.25,0]);B=lambda v:np.stack([-v[:,0],-v[:,2],v[:,1]],1) # +z向き→手前
  T=np.vstack([m['t0'],m['t1']]);me=bpy.data.meshes.new('x');me.from_pydata(B(P).tolist(),[],T.tolist());u=me.uv_layers.new();u.data.foreach_set('uv',m['UV'][T.ravel()].astype('f4').ravel())
  L=np.array([.35,.75,.6]);L/=np.linalg.norm(L);d=N@L;k=1/(1+np.exp(-(d-.12)*16))[:,None];k=k+(1-k)*m['soft'][:,None]*.8;col=np.array([.64,.57,.76])*(1-k)+np.array([1,1,1.])*k;col=np.where(col<=.04045,col/12.92,((col+.055)/1.055)**2.4)
  ca=me.color_attributes.new('C','FLOAT_COLOR','POINT');ca.data.foreach_set('color',np.hstack([col,np.ones((len(col),1))]).astype('f4').ravel())
  for x in MA[c]:me.materials.append(x)
  me.polygons.foreach_set('material_index',[0]*len(m['t0'])+[1]*len(m['t1']));o=bpy.data.objects.new('x',me);sc.collection.objects.link(o)
rows=(len(spec)-1)//cols+1;cam=bpy.data.cameras.new('c');cam.type='ORTHO';co=bpy.data.objects.new('c',cam);sc.collection.objects.link(co);sc.camera=co
w,h=cols*1.5,rows*2.25;cx,cy=-(cols-1)*.75,1.0-(rows-1)*1.125
if zoom:cx,cy,w,h=-zoom[0],zoom[1],zoom[2],zoom[3]
co.location=(cx,-8,cy);co.rotation_euler=(math.pi/2,0,0);cam.ortho_scale=max(w,h);r=sc.render;r.resolution_x=W;r.resolution_y=int(W*h/w);r.filepath=out
sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.transparent_max_bounces=24;sc.view_settings.view_transform='Standard';sc.world=bpy.data.worlds.new('w');sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.35,.42,.75,1);r.image_settings.file_format='PNG';r.film_transparent=True;r.image_settings.color_mode='RGBA';bpy.ops.render.render(write_still=True)
