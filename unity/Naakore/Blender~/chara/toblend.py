# 4人の体・骨・8つの動き（アクション）を .blend にまとめる
import bpy,pickle,numpy as np,anim,os
bpy.ops.wm.read_factory_settings(use_empty=True)
M=np.array([[-1,0,0],[0,0,-1],[0,1,0]],float);sc=bpy.context.scene;sc.render.fps=30;sc.frame_end=100
def act(ob,names,n):
  T=anim.CLIP[n][1][-1][0];F=int(round(T*30))+1;a=bpy.data.actions.new(n);a.use_fake_user=True
  ob.animation_data_create();ob.animation_data.action=a;prev={}
  for f in range(F):
    p=anim.sample(n,f/30)
    for k in names:
      x=np.array(p[k]);v=-M@x[:3];q=np.array([x[3],*v])
      if k in prev and prev[k]@q<0:q=-q
      prev[k]=q;b=ob.pose.bones[k];b.rotation_quaternion=q;b.keyframe_insert('rotation_quaternion',frame=f+1,group=k)
    h=ob.pose.bones['J_Bip_C_Hips'];h.location=M@np.array(p['hip']);h.keyframe_insert('location',frame=f+1,group='J_Bip_C_Hips')
  return a
acts=[]
for i,c in enumerate(('navy','red','green','purple')):
  m=pickle.load(open(c+'.pkl','rb'));P=m['P']@M.T;BP=np.array(m['BP'])@M.T
  me=bpy.data.meshes.new(c);tri=np.r_[m['t0'],m['t1']][:,::-1];me.from_pydata(P.tolist(),[],tri.tolist())
  uv=me.uv_layers.new(name='UV');vi=np.zeros(len(me.loops),int);me.loops.foreach_get('vertex_index',vi);uv.data.foreach_set('uv',m['UV'][vi].astype('f4').ravel())
  me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
  im=bpy.data.images.load(os.path.abspath(c+'_atlas.png'));im.pack()
  mt=bpy.data.materials.new(c);mt.use_nodes=True;nt=mt.node_tree;bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED');tx=nt.nodes.new('ShaderNodeTexImage');tx.image=im;tx.location=(-400,200)
  nt.links.new(tx.outputs[0],bs.inputs['Base Color']);nt.links.new(tx.outputs[1],bs.inputs['Alpha']);bs.inputs['Roughness'].default_value=.8;me.materials.append(mt)
  o=bpy.data.objects.new(c,me);sc.collection.objects.link(o)
  o.shape_key_add(name='Basis')
  for k,d in m['T'].items():
    s=o.shape_key_add(name=k);s.value=0;s.data.foreach_set('co',(P+d@M.T).astype('f4').ravel())
  ar=bpy.data.armatures.new(c+'_rig');r=bpy.data.objects.new(c+'_rig',ar);sc.collection.objects.link(r);bpy.context.view_layer.objects.active=r;bpy.ops.object.mode_set(mode='EDIT');E=[]
  for n,p,x in zip(m['bones'],m['par'],BP):
    b=ar.edit_bones.new(n);b.head=x;b.tail=x+np.array([0,.04,0]);b.roll=0
    if p>=0:b.parent=E[p]
    E.append(b)
  names=[b.name for b in E];bpy.ops.object.mode_set(mode='OBJECT')
  g=[o.vertex_groups.new(name=n) for n in names]
  for v in range(len(P)):
    for j,w in zip(m['J'][v],m['W'][v]):
      if w>1e-3:g[j].add([v],float(w),'ADD')
  o.parent=r;md=o.modifiers.new('Armature','ARMATURE');md.object=r;r.location.x=(i-1.5)*1.1
  if i==0:
    kn=[k for k in anim.stand if k[0]=='J' and k in names];acts=[act(r,kn,n) for n in anim.CLIP]
  r.animation_data_create();r.animation_data.action=acts[i%4]
  try:r.animation_data.action_slot=acts[i%4].slots[0]
  except Exception as e:print(e)
bpy.ops.object.light_add(type='SUN',location=(2,-3,5),rotation=(.7,.3,0));bpy.context.object.data.energy=3
sc.world=bpy.data.worlds.new('W');sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.35,.42,.7,1)
bpy.ops.object.camera_add(location=(0,-7,1.0),rotation=(1.5708,0,0));sc.camera=bpy.context.object;sc.camera.data.lens=50
bpy.ops.wm.save_as_mainfile(filepath='blend/naakore_characters.blend',compress=True)
sc.render.engine='CYCLES';sc.cycles.samples=8;sc.view_settings.view_transform='Standard';sc.render.resolution_x=900;sc.render.resolution_y=480;sc.render.filepath='/tmp/bl.png';sc.frame_set(20);bpy.ops.render.render(write_still=True)
