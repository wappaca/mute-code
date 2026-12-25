# 宝石の流れ星 5種（コモン 白／レア 青／SR 金／UR 虹／シークレット 黒と金）
import bpy,math,sys,bmesh
W,SMP,OUT=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3];bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
def mk(x,k):
  me=bpy.data.meshes.new('s');bm=bmesh.new();n=10;P=[(( 1.0 if i%2==0 else .52)*math.sin(i*math.pi/5),(1.0 if i%2==0 else .52)*math.cos(i*math.pi/5)) for i in range(n)]
  R1=[bm.verts.new((a,0,b)) for a,b in P]
  for s in(-1,1):
    I=[bm.verts.new((a*.52,s*.30,b*.52)) for a,b in P];c=bm.verts.new((0,s*.42,0))
    for i in range(n):j=(i+1)%n;bm.faces.new((R1[i],R1[j],I[j]));bm.faces.new((R1[i],I[j],I[i]));bm.faces.new((I[i],I[j],c))
  bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);o=bpy.data.objects.new('s',me);sc.collection.objects.link(o);o.location=(x,0,0);o.rotation_euler=(.12,.0,.22);b_=o.modifiers.new('b','BEVEL');b_.width=.018;b_.segments=2
  m=bpy.data.materials.new('m');m.use_nodes=True;nt=m.node_tree;b=nt.nodes['Principled BSDF'];C=dict(c=(.72,.82,1),r=(.03,.25,1),sr=(1,.52,.05),ur=(1,1,1),sec=(.02,.008,.05))[k];b.inputs['Base Color'].default_value=(*C,1);b.inputs['Roughness'].default_value=.07;b.inputs['Coat Weight'].default_value=1;b.inputs['Metallic'].default_value=dict(c=.1,r=.25,sr=.75,ur=.1,sec=.4)[k];b.inputs['Emission Color'].default_value=(*C,1);b.inputs['Emission Strength'].default_value=dict(c=.22,r=.5,sr=.28,ur=.6,sec=0)[k]
  if k=='ur':
    N=nt.nodes;L=nt.links;t=N.new('ShaderNodeTexCoord');s=N.new('ShaderNodeSeparateXYZ');a=N.new('ShaderNodeMath');a.operation='ARCTAN2';L.new(t.outputs['Object'],s.inputs[0]);L.new(s.outputs[0],a.inputs[0]);L.new(s.outputs[2],a.inputs[1]);d=N.new('ShaderNodeMath');d.operation='MULTIPLY_ADD';d.inputs[1].default_value=1/math.tau;d.inputs[2].default_value=.5;L.new(a.outputs[0],d.inputs[0]);h=N.new('ShaderNodeCombineColor');h.mode='HSV';h.inputs[1].default_value=.85;h.inputs[2].default_value=1;L.new(d.outputs[0],h.inputs[0]);L.new(h.outputs[0],b.inputs['Base Color']);L.new(h.outputs[0],b.inputs['Emission Color'])
  if k=='sec':
    w=o.copy();sc.collection.objects.link(w);w.data=me.copy();q=w.modifiers.new('w','WIREFRAME');q.thickness=.05;g=bpy.data.materials.new('g');g.use_nodes=True;p=g.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(1,.68,.2,1);p.inputs['Metallic'].default_value=1;p.inputs['Roughness'].default_value=.15;p.inputs['Emission Color'].default_value=(1,.55,.1,1);p.inputs['Emission Strength'].default_value=.6;w.data.materials.append(g);b.inputs['Emission Color'].default_value=(.25,.02,.7,1);b.inputs['Emission Strength'].default_value=.25
  me.materials.append(m)
for i,k in enumerate(('c','r','sr','ur','sec')):mk((i-2)*2.4,k)
for loc,rot,e,s,c in(((-7,-8,8),(.8,0,-.7),1500,5,(1,.97,.9)),((8,-6,1),(1.4,0,.95),900,4,(.6,.75,1)),((0,-9,-6),(2.2,0,0),500,5,(1,.6,.9))):bpy.ops.object.light_add(type='AREA',location=loc,rotation=rot);l=bpy.context.object.data;l.energy=e;l.size=s;l.color=c
sc.world=bpy.data.worlds.new('W');sc.world.use_nodes=True;nt=sc.world.node_tree;t=nt.nodes.new('ShaderNodeTexCoord');z=nt.nodes.new('ShaderNodeTexNoise');z.inputs['Scale'].default_value=3;r=nt.nodes.new('ShaderNodeValToRGB');r.color_ramp.elements[0].position=.4;r.color_ramp.elements[0].color=(.02,.03,.12,1);r.color_ramp.elements[1].position=.62;r.color_ramp.elements[1].color=(1,.95,1,1);nt.links.new(t.outputs['Generated'],z.inputs[0]);nt.links.new(z.outputs[0],r.inputs[0]);nt.links.new(r.outputs[0],nt.nodes['Background'].inputs[0]);nt.nodes['Background'].inputs[1].default_value=.9
c=bpy.data.cameras.new('c');o=bpy.data.objects.new('c',c);sc.collection.objects.link(o);sc.camera=o;o.location=(0,-20,0);o.rotation_euler=(math.pi/2,0,0);c.type='ORTHO';c.ortho_scale=12
sc.render.engine='CYCLES';sc.cycles.samples=SMP;sc.cycles.use_denoising=True;sc.render.film_transparent=True;sc.view_settings.view_transform='Standard';sc.render.resolution_x=W;sc.render.resolution_y=W//5;sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA';sc.render.filepath=OUT;bpy.ops.render.render(write_still=True)
