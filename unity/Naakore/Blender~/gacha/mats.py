# プレイマットの背景（真上から見たジオラマ）11種。 python mats.py 名前 幅 サンプル数 出力
# 1単位＝ゲームの1マス。見える範囲は x±9, y -6〜7.5（まん中の盤はあとで重ねる）
import bpy,math,random,sys,bmesh
from mathutils import noise,Vector
NAME,W,SMP,OUT=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4]
bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene;R=random.Random(NAME)
def mat(c=(.8,.8,.8),r=.5,m=0,e=0,tr=0):
  a=bpy.data.materials.new('m');a.use_nodes=True;b=a.node_tree.nodes['Principled BSDF'];b.inputs['Base Color'].default_value=(*c,1);b.inputs['Roughness'].default_value=r;b.inputs['Metallic'].default_value=m
  if e:b.inputs['Emission Color'].default_value=(*c,1);b.inputs['Emission Strength'].default_value=e
  if tr:b.inputs['Transmission Weight'].default_value=tr
  return a
def add(o,m,sm=1):
  o.data.materials.append(m)
  if sm:
    for p in o.data.polygons:p.use_smooth=True
  return o
def cube(x,y,z,sx,sy,sz,m,b=.02,rz=0):bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z),rotation=(0,0,rz));o=bpy.context.object;o.scale=(sx,sy,sz);bpy.ops.object.transform_apply(scale=True,location=False,rotation=False);q=o.modifiers.new('b','BEVEL');q.width=b;q.segments=2;return add(o,m,0)
def cyl(x,y,z,r,h,m,rot=(0,0,0),v=48,r2=None):
  bpy.ops.mesh.primitive_cone_add(radius1=r,radius2=r if r2 is None else r2,depth=h,location=(x,y,z),rotation=rot,vertices=v);return add(bpy.context.object,m,0)
def sph(x,y,z,r,m,s=(1,1,1)):bpy.ops.mesh.primitive_uv_sphere_add(radius=r,location=(x,y,z));o=bpy.context.object;o.scale=s;return add(o,m)
def tor(x,y,z,R_,r,m,rot=(0,0,0)):bpy.ops.mesh.primitive_torus_add(location=(x,y,z),rotation=rot,major_radius=R_,minor_radius=r,major_segments=64);return add(bpy.context.object,m)
def flat(P,m,z=0,h=.02,x=0,y=0,rz=0,s=1):# 多角形の板
  me=bpy.data.meshes.new('f');bm=bmesh.new();v=[bm.verts.new((a*s,b*s,0)) for a,b in P];f=bm.faces.new(v);e=bmesh.ops.extrude_face_region(bm,geom=[f]);bmesh.ops.translate(bm,verts=[q for q in e['geom'] if isinstance(q,bmesh.types.BMVert)],vec=(0,0,h));bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);o=bpy.data.objects.new('f',me);sc.collection.objects.link(o);o.location=(x,y,z);o.rotation_euler=(R.uniform(-.12,.12) if h<.03 else 0,R.uniform(-.12,.12) if h<.03 else 0,rz);me.materials.append(m);return o
def ground(m,hf=None,n=2,z=0):
  bpy.ops.mesh.primitive_grid_add(x_subdivisions=int(180*n),y_subdivisions=int(140*n),size=1,location=(0,.75,z));o=bpy.context.object;o.scale=(19,14.6,1);bpy.ops.object.transform_apply(scale=True,location=False)
  if hf:
    for v in o.data.vertices:v.co.z=hf(v.co.x,v.co.y+.75)
  return add(o,m)
N=lambda x,y,s,z=0:noise.fractal(Vector((x*s,y*s,z)),1,2,5)
def nodes(m):return m.node_tree.nodes,m.node_tree.links,m.node_tree.nodes['Principled BSDF']
def noisecol(m,scale,cols,bump=.3,detail=8,stretch=(1,1,1),kind='TEX_NOISE',rot=0,dist=0):
  n,l,b=nodes(m);tc=n.new('ShaderNodeTexCoord');mp=n.new('ShaderNodeMapping');mp.inputs['Scale'].default_value=stretch;mp.inputs['Rotation'].default_value=(0,0,rot);t=n.new('ShaderNode'+{'TEX_NOISE':'TexNoise','VOR':'TexVoronoi','WAVE':'TexWave'}[kind]);t.inputs['Scale'].default_value=scale
  if kind!='VOR':t.inputs['Detail'].default_value=detail
  if kind in('TEX_NOISE','WAVE'):t.inputs['Distortion'].default_value=dist
  rp=n.new('ShaderNodeValToRGB');cr=rp.color_ramp;cr.elements[0].position=cols[0][0];cr.elements[0].color=(*cols[0][1],1);cr.elements[1].position=cols[-1][0];cr.elements[1].color=(*cols[-1][1],1)
  for p,c in cols[1:-1]:e=cr.elements.new(p);e.color=(*c,1)
  l.new(tc.outputs['Object'],mp.inputs[0]);l.new(mp.outputs[0],t.inputs['Vector']);out=t.outputs['Distance'] if kind=='VOR' else t.outputs[0];l.new(out,rp.inputs[0]);l.new(rp.outputs[0],b.inputs['Base Color'])
  if bump:bp=n.new('ShaderNodeBump');bp.inputs['Strength'].default_value=bump;bp.inputs['Distance'].default_value=.1;l.new(out,bp.inputs['Height']);l.new(bp.outputs[0],b.inputs['Normal'])
  return rp
def free(x,y,mx=2.4,my=3.3):return abs(x)>mx or abs(y)>my
def spots(n,mind=.9,edge=1.0):# 盤・山札をよけた場所
  P=[];k=0
  while len(P)<n and k<9000:
    k+=1;x,y=R.uniform(-8.7,8.7),R.uniform(-5.6,7.2)
    if abs(x)<4.3 and -3.4<y<3.4 or abs(x)<2.6 and y<-3:continue
    if all(math.hypot(x-a,y-b)>mind for a,b in P):P.append((x,y))
  return P
def ring(n,f):return [(f(t)*math.cos(t),f(t)*math.sin(t)) for t in [i*math.tau/n for i in range(n)]]
PETAL=[(0,-.5),(.22,-.25),(.32,.1),(.22,.42),(.08,.5),(0,.36),(-.08,.5),(-.22,.42),(-.32,.1),(-.22,-.25)]
STAR5=[((.5 if i%2==0 else .22)*math.sin(i*math.pi/5),(.5 if i%2==0 else .22)*math.cos(i*math.pi/5)) for i in range(10)]
sun=(3,(1,.95,.85),(.5,-.45));world=(.5,.6,.8);wst=.55
_FC={}
def flower(x,y,z,s,m,mc,n=5):# 同じ花は形を使い回す（数が多いので）
  k=(m.name,mc.name,n)
  if k not in _FC:
    me=bpy.data.meshes.new('fl');bm=bmesh.new()
    for i in range(n):
      q=i*math.tau/n;c,d=math.cos(q-math.pi/2),math.sin(q-math.pi/2);tx,ty=.42*math.cos(q),.42*math.sin(q)
      ctr=bm.verts.new((tx,ty,.03));v=[bm.verts.new((tx+.8*(a*c-b_*d),ty+.8*(a*d+b_*c),.0+.10*max(0,b_))) for a,b_ in PETAL]
      for j in range(len(v)):bm.faces.new((ctr,v[j],v[(j+1)%len(v)]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);nf=len(bm.faces);bmesh.ops.create_uvsphere(bm,u_segments=10,v_segments=6,radius=.12)
    bm.faces.ensure_lookup_table()
    for f in bm.faces[nf:]:f.material_index=1
    bm.to_mesh(me);me.materials.append(m);me.materials.append(mc);_FC[k]=me
  o=bpy.data.objects.new('fl',_FC[k]);sc.collection.objects.link(o);o.location=(x,y,z);o.scale=(s,s,s);o.rotation_euler=(R.uniform(-.2,.2),R.uniform(-.2,.2),R.uniform(0,6));return o
if NAME=='tatami':
  t=mat((.62,.6,.3),.75);noisecol(t,9,[(.35,(.42,.44,.17)),(.65,(.66,.62,.32))],.25,3,(1,26,1))
  ground(t);bl=mat((.012,.04,.03),.7);go=mat((.75,.5,.15),.35,.8);t2=mat((.6,.6,.3),.75);noisecol(t2,9,[(.35,(.38,.42,.17)),(.65,(.6,.6,.3))],.25,3,(26,1,1))
  for x,y,a in((-6.2,5.3,0),(6.2,-3.2,0),(-6.2,-3.2,1),(6.2,5.3,1)):cube(x,y,.02,5.6,3.9,.03,t2 if a else t,.01)
  for y in(3.3,-1.2):
    cube(0,y,.05,19,.42,.03,bl,.01)
    for i in range(48):cube(-9.2+i*.39,y,.07,.17,.17,.012,go,.004,math.pi/4)
  for x in(-3.3,3.3):cube(x,1,.045,.42,14.6,.03,bl,.01);[cube(x,-6+i*.39,.065,.17,.17,.012,go,.004,math.pi/4) for i in range(36)]
  ur=mat((.5,.02,.03),.15);gr=mat((.05,.22,.07),.3);wh=mat((.9,.87,.8),.3);pk=mat((.95,.45,.58),.5)
  cyl(-6.6,4.9,.12,1.35,.1,ur,v=64);cyl(-7,5.1,.45,.42,.6,wh,r2=.52);cyl(-7,5.1,.76,.45,.02,gr);cyl(-6.05,4.6,.2,.42,.06,wh)
  for x,y,c in((-6.2,4.75,(.95,.5,.6)),(-5.9,4.72,(.95,.95,.9)),(-6.05,4.42,(.35,.6,.2))):sph(x,y,.38,.17,mat(c,.5))
  # 扇
  for s,X,Y,A in((1,6.6,4.6,.35),(1,-6.8,-3.4,-2.6)):
    for i in range(16):a=A+i*.13;m=mat((.8,.05,.06) if i%2 else (.92,.72,.3),.55,.2);flat([(0,0),(2.1*math.cos(a),2.1*math.sin(a)),(2.1*math.cos(a+.135),2.1*math.sin(a+.135))],m,.1+.02*(i%2),.03,X-1,Y-1.1)
  for x,y in spots(46,.6):flat(PETAL,pk,.09,.012,x,y,R.uniform(0,6),.42)
elif NAME=='picnic':
  g=mat((.1,.3,.05),.8);noisecol(g,3,[(.3,(.05,.2,.03)),(.55,(.16,.4,.06)),(.75,(.35,.55,.12))],.6);ground(g,lambda x,y:.18*N(x,y,.6))
  gl=[mat(c,.6) for c in((.12,.36,.05),(.22,.5,.09),(.08,.27,.04))];bl=[(-.03,0),(.03,0),(.012,.3),(0,.42),(-.012,.3)]
  me=bpy.data.meshes.new('b')
  for m in gl:
    bm=bmesh.new()
    for _ in range(5200):
      x,y=R.uniform(-9.3,9.3),R.uniform(-6.4,7.9)
      if abs(x)<4.7 and abs(y-.2)<4.1:continue
      a=R.uniform(0,6.28);h=R.uniform(.25,.5);c,s=math.cos(a),math.sin(a);z=.18*N(x,y,.6);v=[bm.verts.new((x-.035*s,y+.035*c,z)),bm.verts.new((x+.035*s,y-.035*c,z)),bm.verts.new((x+h*.75*c,y+h*.75*s,z+h*.55))];bm.faces.new(v)
    q=bpy.data.meshes.new('g');bm.to_mesh(q);o=bpy.data.objects.new('g',q);sc.collection.objects.link(o);q.materials.append(m)
  # ギンガムの布
  A=(.82,.05,.07);B=(.95,.92,.88)
  for i in range(18):
    for j in range(15):
      p,q=i%2,j%2;c=A if p and q else tuple((u+v)/2 for u,v in zip(A,B)) if p or q else B;x,y=-4.5+i*.53,-3.55+j*.53;cube(x,y,.33,.531,.531,.03,mat(c,.85),0)
  ws=mat((.97,.97,.95),.5);ye=mat((1,.7,.08),.5);pk=mat((.95,.4,.6),.5);bu=mat((.35,.45,.95),.5)
  for x,y in spots(44,.75):
    if abs(x)>5 or abs(y)>4.3:flower(x,y,.45,R.uniform(.45,.8),R.choice([ws,ws,pk,bu,ye]),ye,R.choice([5,6,8]))
  bk=mat((.45,.22,.08),.7);noisecol(bk,14,[(.4,(.28,.12,.04)),(.6,(.6,.34,.14))],.8,2,(1,3,1));tor(-6.7,5.3,.75,1.15,.16,bk);cyl(-6.7,5.3,.5,1.15,.6,bk)
  for i,(a,c) in enumerate(((0,(.8,.03,.03)),(1.3,(.95,.6,.05)),(2.6,(.35,.6,.08)),(3.9,(.8,.03,.03)),(5.2,(.9,.75,.5)))):sph(-6.7+.62*math.cos(a),5.3+.62*math.sin(a),.95,.42,mat(c,.25))
elif NAME=='wood':
  cs=[(.32,.15,.06),(.38,.19,.08),(.27,.12,.05),(.42,.22,.1)]
  for i in range(11):
    m=mat();c=R.choice(cs);noisecol(m,2.2,[(.3,tuple(v*.45 for v in c)),(.5,c),(.72,tuple(min(1,v*1.45) for v in c))],.35,9,(.35,7,1),dist=1.2);o=cube(0,-6.2+i*1.36,0,19,1.33,.2,m,.03);o.location.x=R.uniform(-.2,.2)
  mg=mat((.85,.25,.12),.2);cf=mat((.06,.02,.008),.1);wh=mat((.92,.88,.8),.35)
  cyl(-6.8,5.2,.15,1.25,.08,wh,v=64);cyl(-6.8,5.2,.6,.72,.9,mg,v=64);cyl(-6.8,5.2,1.055,.62,.01,cf,v=64);tor(-6.8,5.2,1.05,.67,.05,mg);tor(-7.65,5.45,.6,.3,.08,mg,(math.pi/2,0,2.9))
  hw=[tuple(p) for p in[(0,-.3),(.3,0),(.32,.18),(.18,.32),(0,.18),(-.18,.32),(-.32,.18),(-.3,0)]];flat(hw,mat((.9,.75,.55),.4),1.065,.006,-6.8,5.2,.3,1)
  ck=mat((.5,.25,.08),.8);noisecol(ck,8,[(.35,(.4,.17,.05)),(.7,(.7,.4,.16))],.6);ch=mat((.05,.02,.01),.4)
  for x,y in((-5.1,5.9),(-5.35,4.5),(-4.8,5.0)):
    cyl(x,y,.2,.55,.14,ck,v=40);[sph(x+R.uniform(-.35,.35),y+R.uniform(-.35,.35),.27,.075,ch) for _ in range(9)]
  lf=[mat(c,.6) for c in((.75,.2,.03),(.85,.45,.05),(.55,.08,.03),(.7,.55,.1))]
  L=[(0,1.0),(17,.42),(33,.86),(48,.36),(72,.78),(92,.30),(118,.60),(145,.18),(172,.16)];LP=[(r*math.sin(math.radians(t)),r*math.cos(math.radians(t))) for t,r in L+[(360-t,r) for t,r in reversed(L) if t]]
  for x,y in spots(26,1.0):
    if x<-4 and y>3.6:continue
    flat(LP,R.choice(lf),.13,.02,x,y,R.uniform(0,6),R.uniform(.35,.62))
  wx=mat((.95,.85,.65),.4);cyl(6.9,5.3,.5,.5,.8,wx);sph(6.9,5.3,1.15,.12,mat((1,.45,.08),.5,0,30),(1,1,1.6));cyl(6.9,5.3,.13,.8,.06,mat((.6,.4,.12),.3,1));bpy.ops.object.light_add(type='POINT',location=(6.9,5.3,1.9));l=bpy.context.object.data;l.energy=170;l.color=(1,.55,.2)
  sun=(2.1,(1,.85,.65),(.55,-.4))
elif NAME=='beach':
  sh=lambda x:4.3+.5*math.sin(x*.55)+.25*math.sin(x*1.3+1)
  sa=mat((.85,.66,.4),.9);noisecol(sa,2.5,[(.3,(.72,.5,.27)),(.7,(.93,.76,.5))],.2);hf=lambda x,y:.1*N(x,y,1.1)+.045*math.sin(y*7+1.6*math.sin(x*.7)+N(x,y,.4)*3)*(1 if y<sh(x)-1 else .1)-max(0,y-sh(x)+.6)*.35;ground(sa,hf,3)
  wt=mat((.05,.5,.62),.06,0,0,0);n,l,b=nodes(wt);b.inputs['Alpha'].default_value=.72;noisecol(wt,1.6,[(.3,(.02,.42,.6)),(.7,(.12,.72,.78))],.35,4);ground(wt,lambda x,y:.02*N(x,y,1.4)-.1,2)
  fo=mat((1,1,1),.8);bm=bmesh.new()
  for k,(d,w) in enumerate(((.1,.17),(.75,.09),(1.5,.07))):
    pv=None
    for i in range(380):
      x=-9.4+i*.05;y=sh(x)+d+.14*N(x,k*3,1.5);q=w*(.6+1.1*abs(N(x,k,3.2)));v=(bm.verts.new((x,y-q,.0+.01*k)),bm.verts.new((x,y+q,.0+.01*k)))
      if pv:bm.faces.new((pv[0],v[0],v[1],pv[1]))
      pv=v
  me=bpy.data.meshes.new('fo');bm.to_mesh(me);o=bpy.data.objects.new('fo',me);sc.collection.objects.link(o);o.location.z=.03;me.materials.append(fo)
  sc_=[mat(c,.5) for c in((.95,.5,.3),(.95,.7,.65),(.95,.9,.8),(.85,.35,.45))]
  for i,(x,y) in enumerate(spots(30,1.0)):
    if y>sh(x)-.6:continue
    z=hf(x,y)
    if i%3==0:
      m=R.choice(sc_);s=R.uniform(.5,.9);o=flat(STAR5,m,z,.09,x,y,R.uniform(0,6),s*1.3);q=o.modifiers.new('b','BEVEL');q.width=.04;q.segments=3
    else:
      m=R.choice(sc_);a=R.uniform(0,6)
      for j in range(9):q=a-.75+j*.187;o=sph(x+.16*math.cos(q),y+.16*math.sin(q),z+.06,.2,m,(1,.24,.35));o.rotation_euler=(0,0,q)
  # パラソルとうきわ
  for j in range(12):a=j*math.tau/12;m=mat((.92,.15,.18) if j%2 else (.97,.95,.9),.7);me=bpy.data.meshes.new('p');me.from_pydata([(0,0,1.5),(1.75*math.cos(a),1.75*math.sin(a),.9),(1.75*math.cos(a+math.tau/12),1.75*math.sin(a+math.tau/12),.9)],[],[(0,1,2)]);o=bpy.data.objects.new('p',me);sc.collection.objects.link(o);o.location=(-7,-2.6,0);me.materials.append(m)
  sph(-7,-2.6,1.55,.1,mat((.95,.8,.2),.3))
  for j in range(12):
    bpy.ops.mesh.primitive_torus_add(location=(6.9,-3.2,.3),major_radius=.85,minor_radius=.3,major_segments=60);o=bpy.context.object;bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.delete(bm,geom=[f for f in bm.faces if int((math.atan2(f.calc_center_median().y,f.calc_center_median().x)%math.tau)/math.tau*12)!=j],context='FACES');bm.to_mesh(o.data);add(o,mat((.1,.5,.9) if j%2 else (.97,.97,.97),.25))
  sun=(4,(1,.93,.8),(.6,-.5))
elif NAME=='yozakura':
  wt=mat((.01,.02,.07),.04);noisecol(wt,1.1,[(.3,(.008,.015,.06)),(.7,(.03,.03,.12))],.12,3);ground(wt)
  br=mat((.07,.03,.025),.8);pk=[mat(c,.6,0,e) for c,e in(((1,.5,.68),.25),((1,.68,.8),.3),((.95,.36,.58),.2))];ye=mat((1,.75,.3),.5,0,.5)
  segs=[]
  def branch(x,y,a,l,r,d):
    n=6
    for i in range(n):
      x2,y2=x+l/n*math.cos(a),y+l/n*math.sin(a);segs.append((x,y,x2,y2,r*(1-i/n*.5)));x,y=x2,y2;a+=R.uniform(-.25,.25)
      if d and R.random()<.75:branch(x,y,a+R.choice([-1,1])*R.uniform(.5,1),l*.5,r*.5,d-1)
      if d<2:
        for _ in range(4 if d else 5):
          fx,fy=x+R.uniform(-.45,.45),y+R.uniform(-.45,.45)
          if free(fx,fy,4.2,3.6) or abs(fx)>4.2:flower(fx,fy,1.4+R.uniform(0,.3),R.uniform(.3,.46),R.choice(pk),ye)
  branch(-9.6,7.2,-.45,5.2,.3,2);branch(9.6,7.4,3.6,5.2,.3,2);branch(-9.6,-4.4,.35,3.4,.22,2);branch(9.7,-3.5,2.9,3.4,.22,2)
  bm=bmesh.new()
  for x,y,u,v,r in segs:
    dx,dy=u-x,v-y;L_=math.hypot(dx,dy) or 1;nx,ny=-dy/L_,dx/L_;ringv=[[bm.verts.new((px+nx*r*math.cos(t),py+ny*r*math.cos(t),1.2+r*math.sin(t))) for t in [k*math.tau/8 for k in range(8)]] for px,py in((x-dx*.05,y-dy*.05),(u+dx*.05,v+dy*.05))]
    for k in range(8):bm.faces.new((ringv[0][k],ringv[0][(k+1)%8],ringv[1][(k+1)%8],ringv[1][k]))
  me=bpy.data.meshes.new('br');bm.to_mesh(me);o=bpy.data.objects.new('br',me);sc.collection.objects.link(o);me.materials.append(br)
  for x,y in spots(90,.35):flat(PETAL,R.choice(pk),.02,.01,x,y,R.uniform(0,6),R.uniform(.2,.36))
  for x,y in((-6.8,1.6),(6.9,1.1),(-5.4,4.9),(5.5,5.0)):
    cyl(x,y,.12,.62,.16,mat((.06,.03,.02),.6),v=6);cyl(x,y,.4,.46,.5,mat((1,.55,.2),.6,0,5),v=6);bpy.ops.object.light_add(type='POINT',location=(x,y,1));l=bpy.context.object.data;l.energy=90;l.color=(1,.5,.22);l.shadow_soft_size=.4
  o=sph(1.2,6.2,.02,.95,mat((1,.93,.75),.5,0,1.6),(1,1,.02));sun=(.55,(.6,.7,1),(.4,-.3));world=(.1,.12,.3);wst=.8
elif NAME=='snow':
  s=mat((.86,.91,1),.55);noisecol(s,30,[(.3,(.78,.86,1)),(.7,(.97,.98,1))],.12,3);h=lambda x,y:.55*N(x,y,.32)+.06*N(x,y,2.5);ground(s,h,3)
  tr=[mat(c,.8) for c in((.03,.2,.13),(.05,.28,.17))];ws=mat((.95,.97,1),.6)
  for x,y in[(-7.6,5.8),(-5.7,6.4),(-8.2,3.6),(7.7,5.9),(6,6.5),(8.3,3.7),(-8.1,-4.4),(8.2,-4.2),(-6.5,-5.2),(3.7,6.8),(-3.8,6.9)]:
    z=h(x,y)
    for j in range(4):
      r=1.15-j*.26;P=ring(28,lambda t,r=r,j=j:r*(1 if int(t/math.tau*28+.5)%2 else .74));flat(P,R.choice(tr),z+.3+j*.45,.12,x,y,j*.3);flat([(a*.78,b*.78) for a,b in P],ws,z+.43+j*.45,.05,x,y,j*.3)
    flat(STAR5,mat((1,.8,.2),.3,0,1.5),z+2.3,.08,x,y,.2,.5)
  z=h(-6.8,.8);sph(-6.8,.6,z+.4,.72,ws);sph(-6.8,1.15,z+.95,.5,ws);co=mat((.02,.02,.03),.5);sph(-6.98,1.0,z+1.42,.06,co);sph(-6.62,1.0,z+1.42,.06,co);cyl(-6.8,.85,z+1.45,.07,.5,mat((1,.35,.03),.6),(math.pi/2,0,0),16,0);tor(-6.8,.85,z+.85,.46,.1,mat((.85,.05,.08),.8));cyl(-6.8,1.45,z+1.35,.42,.05,co);cyl(-6.8,1.5,z+1.5,.28,.3,co)
  for i in range(16):t=i/16;x=8.8-5.2*t+.3*math.sin(t*6);y=1.6-2.8*t+(.14 if i%2 else -.14);o=sph(x,y,h(x,y)+.02,.15,mat((.5,.63,.86),.8),(1.4,.8,.25));o.rotation_euler=(0,0,2.6)
  ic=mat((.55,.8,1),.03,0,.1,.6)
  for x,y in((6.7,-1.6),(7.1,-1.2),(6.4,-1.1),(6.9,-.7)):o=cyl(x,y,h(x,y)+.5,.24,R.uniform(.9,1.6),ic,(R.uniform(-.4,.4),R.uniform(-.4,.4),0),6,.02)
  sun=(3.1,(1,.93,.88),(.75,-.55));world=(.35,.5,.9);wst=.7
elif NAME=='neon':
  g=mat((.015,.015,.03),.12);noisecol(g,2,[(.3,(.008,.008,.02)),(.7,(.03,.03,.06))],.08,6);ground(g);C=[(1,.05,.45),(0,.75,1),(.55,.15,1),(1,.55,.05),(.1,1,.5)]
  for i in range(-9,10):cube(i,.7,.004,.018,14.6,.01,mat((.05,.25,.7),.5,0,1.1),0)
  for j in range(-6,9):cube(0,j,.004,19,.018,.01,mat((.05,.25,.7),.5,0,1.1),0)
  def tube(P,c,r=.06,z=.16,e=2.2):
    m=mat(c,.4,0,e);k=len(P)
    for (x,y),(u,v) in zip(P,P[1:]):cyl((x+u)/2,(y+v)/2,z,r,math.hypot(u-x,v-y),m,(0,math.pi/2,math.atan2(v-y,u-x)),12)
    for x,y in P:sph(x,y,z,r,m)
  for x,s in((-6.5,-1),(6.5,1)):
    for q in range(3):tube([(x+s*(1.9-q*.4),-5.7),(x+s*(1.9-q*.4),1.4-q*.5),(x-s*(.5+q*.0),3.6-q*.5+.0),(x-s*.5,6.9)],C[(q+(s>0))%5])
  c=ring(33,lambda t:1.05);tube(c+[c[0]],C[0]);tube([(a*1.15-6.6+0,b*1.15+5) for a,b in ring(3,lambda t:.9)]+[(-6.6+.9*1.15,5)],C[1])
  tube([(.42*a+6.7,.42*b+4.9) for a,b in[(0,3),(-1.7,-.3),(-.2,-.3),(-1,-3),(1.7,.6),(.2,.6),(0,3)]],C[3],.07)
  for P,cc in(([(p[0]*2.2-6.6,p[1]*2.2-.9) for p in STAR5+[STAR5[0]]],C[4]),([(p[0]*2.6+6.6,p[1]*2.6-.8) for p in[(0,-.5),(.5,.05),(.45,.35),(.2,.45),(0,.25),(-.2,.45),(-.45,.35),(-.5,.05),(0,-.5)]],C[0])):tube(P,cc)
  for i in range(26):
    s=R.choice([-1,1]);cube(s*R.uniform(8.2,9.3),R.uniform(-6,7.5),.4,R.uniform(.5,1.1),R.uniform(.4,1),R.uniform(.5,1.6),mat((.03,.03,.06),.3),.03)
  sun=(.15,(.5,.6,1),(.4,-.3));world=(.03,.03,.1);wst=.6
elif NAME in('space','ginga'):
  bg=mat((0,0,0),1);n,l,b=nodes(bg);tc=n.new('ShaderNodeTexCoord');sec=NAME=='ginga'
  def neb(scale,cols,seed,dist):
    mp=n.new('ShaderNodeMapping');mp.inputs['Location'].default_value=(seed,seed*2,seed);t=n.new('ShaderNodeTexNoise');t.inputs['Scale'].default_value=scale;t.inputs['Detail'].default_value=12;t.inputs['Distortion'].default_value=dist;rp=n.new('ShaderNodeValToRGB');cr=rp.color_ramp;cr.elements[0].position=cols[0][0];cr.elements[0].color=(*cols[0][1],1);cr.elements[1].position=cols[-1][0];cr.elements[1].color=(*cols[-1][1],1)
    for p,c in cols[1:-1]:e=cr.elements.new(p);e.color=(*c,1)
    l.new(tc.outputs['Object'],mp.inputs[0]);l.new(mp.outputs[0],t.inputs[0]);l.new(t.outputs[0],rp.inputs[0]);return rp.outputs[0]
  k=(0,0,0);A=neb(.16 if not sec else .13,[(.42,k),(.55,(.12,.02,.4)),(.68,(.8,.1,.6)),(.8,(1,.6,.5))] if not sec else [(.3,(.05,0,.25)),(.42,(.0,.35,.8)),(.5,(.1,.8,.5)),(.56,(.95,.8,.15)),(.63,(1,.25,.2)),(.72,(.9,.1,.8))],3,.8 if not sec else 2.2);B=neb(.22,[(.45,k),(.6,(.0,.15,.5)),(.8,(.1,.7,.9))],11,.5);mx=n.new('ShaderNodeMixRGB');mx.blend_type='ADD';mx.inputs[0].default_value=1 if not sec else .4;l.new(A,mx.inputs[1]);l.new(B,mx.inputs[2]);l.new(mx.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=.6 if not sec else .42;ground(bg)
  st=[mat(c,.5,0,9) for c in((1,1,1),(.7,.85,1),(1,.85,.6))]
  for i in range(420):sph(R.uniform(-9.2,9.2),R.uniform(-6.2,7.9),.1,R.choice([.012,.018,.03]),st[i%3])
  def pl(x,y,r,cols,sc_=1.4,rg=None,stre=(1,3,1)):
    m=mat((1,1,1),.6);noisecol(m,sc_,cols,.15,6,stre,rot=.4);sph(x,y,.6,r,m)
    if rg:
      for q in range(5):o=tor(x,y,.6,r*(1.45+q*.14),.035*r,mat(rg,.5,0,.25),(.5,.95,0));o.scale=(1,1,.3)
  if not sec:
    pl(-6.6,4.4,1.35,[(.3,(.75,.3,.1)),(.5,(.95,.65,.35)),(.7,(.6,.2,.12))],1.6,(.95,.75,.5));pl(6.9,4.9,1.05,[(.35,(.02,.15,.5)),(.52,(.05,.4,.8)),(.6,(.1,.5,.15)),(.75,(.9,.9,.9))],1.6,None,(1,1,1));pl(6.6,-2.9,.75,[(.3,(.5,.12,.6)),(.7,(.95,.5,.85))]);pl(-7,-3.1,.95,[(.3,(.35,.35,.4)),(.7,(.75,.75,.78))],2.4,None,(1,1,1));pl(3.9,6.4,.35,[(.3,(.1,.5,.4)),(.7,(.4,.95,.7))])
  else:
    # 虹の輪と水晶
    import colorsys
    for q in range(14):tor(0,0,.2,4.9+q*.13,.045,mat(colorsys.hsv_to_rgb(q/14*.85,.85,1),.4,0,1.05)).scale=(1.28,1,.4)
    for i,(x,y) in enumerate(spots(26,1.35)):
      h_=R.random()
      for j in range(5):cyl(x+R.uniform(-.3,.3),y+R.uniform(-.3,.3),.4,R.uniform(.1,.24),R.uniform(.8,1.7),mat(colorsys.hsv_to_rgb((h_+j*.05)%1,.55,1),.05,0,.55),(R.uniform(-.9,.9),R.uniform(-.9,.9),0),6,.01)
    pl(-6.8,4.7,1.2,[(.3,(1,.2,.5)),(.5,(1,.8,.2)),(.7,(.2,.8,1))],1.6,(1,.9,.5));pl(6.9,4.6,1.2,[(.3,(.2,.4,1)),(.5,(.6,.2,1)),(.7,(.2,1,.8))],1.6,(.6,.9,1))
  sun=(3.6,(1,.95,.9),(.9,-.7));world=(.05,.05,.12);wst=.5
elif NAME=='lava':
  m=mat((.02,.015,.015),.85);n,l,b=nodes(m);tc=n.new('ShaderNodeTexCoord');ns=n.new('ShaderNodeTexNoise');ns.inputs['Scale'].default_value=.9;ns.inputs['Detail'].default_value=8;mx=n.new('ShaderNodeMixRGB');mx.inputs[0].default_value=.2;l.new(tc.outputs['Object'],ns.inputs[0]);l.new(tc.outputs['Object'],mx.inputs[1]);l.new(ns.outputs[1],mx.inputs[2]);v=n.new('ShaderNodeTexVoronoi');v.feature='DISTANCE_TO_EDGE';v.inputs['Scale'].default_value=.5;l.new(mx.outputs[0],v.inputs['Vector']);rp=n.new('ShaderNodeValToRGB');cr=rp.color_ramp;cr.elements[0].position=0;cr.elements[0].color=(1,.75,.2,1);cr.elements[1].position=.085;cr.elements[1].color=(0,0,0,1)
  for p,c in((.014,(1,.3,.03)),(.04,(.45,.035,.004))):e=cr.elements.new(p);e.color=(*c,1)
  l.new(v.outputs['Distance'],rp.inputs[0]);l.new(rp.outputs[0],b.inputs['Emission Color']);b.inputs['Emission Strength'].default_value=2.2;r2=n.new('ShaderNodeValToRGB');r2.color_ramp.elements[1].position=.22;bp=n.new('ShaderNodeBump');bp.inputs['Strength'].default_value=1;bp.inputs['Distance'].default_value=.5;ad=n.new('ShaderNodeMath');ad.operation='MULTIPLY_ADD';ad.inputs[1].default_value=.35;l.new(ns.outputs[0],ad.inputs[0]);l.new(v.outputs['Distance'],r2.inputs[0]);l.new(r2.outputs[0],ad.inputs[2]);l.new(ad.outputs[0],bp.inputs['Height']);l.new(bp.outputs[0],b.inputs['Normal']);ground(m)
  rk=mat((.035,.025,.028),.8);noisecol(rk,3,[(.3,(.015,.01,.012)),(.7,(.09,.06,.06))],.9)
  for x,y in spots(26,1.2):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3,radius=R.uniform(.35,.85),location=(x,y,.1));o=bpy.context.object;q=R.random()*9
    for w in o.data.vertices:w.co*=1+.5*N(w.co.x+q,w.co.y+w.co.z,1.3)
    add(o,rk,0)
  em=mat((1,.45,.08),.5,0,14)
  for i in range(120):x,y=R.uniform(-9,9),R.uniform(-6,7.5);sph(x,y,R.uniform(.5,2),R.uniform(.015,.045),em)
  sun=(.7,(.7,.75,1),(.7,-.5));world=(.12,.05,.05);wst=.5
elif NAME=='kinbyobu':
  for i in range(16):
    for j in range(13):
      f=R.uniform(.72,1.05);m=mat((.86*f,.56*f,.13*f),R.uniform(.28,.42),.95);noisecol(m,5,[(.3,(.7*f,.42*f,.08*f)),(.7,(.98*f,.72*f,.24*f))],.12,6);o=cube(-9+i*1.2,-6.2+j*1.2,R.uniform(0,.012),1.22,1.22,.05,m,.004);o.rotation_euler=(R.uniform(-.012,.012),R.uniform(-.012,.012),R.uniform(-.01,.01))
  cl=mat((.93,.66,.2),.35,.95);nv=mat((.012,.03,.12),.35);re=mat((.62,.02,.03),.4);gr=mat((.02,.16,.08),.6);wh=mat((.95,.93,.88),.5);bk=mat((.02,.02,.025),.5);br=mat((.1,.045,.02),.7)
  # 流水
  for s in(-1,1):
    for k in range(7):
      bm=bmesh.new();pv=None
      for i in range(120):
        t=i/119;y=-6.4+t*14.4;x=s*(6.6+1.5*math.sin(t*5+s)+k*.34-1);w=.1;v=(bm.verts.new((x-w,y,0)),bm.verts.new((x+w,y,0)))
        if pv:bm.faces.new((pv[0],v[0],v[1],pv[1]))
        pv=v
      me=bpy.data.meshes.new('r');bm.to_mesh(me);o=bpy.data.objects.new('r',me);sc.collection.objects.link(o);o.location.z=.06+.004*k;me.materials.append(nv if k%2==0 else mat((.05,.2,.5),.35))
  # 松
  for x,y,s in((-7.3,5.7,1.1),(-5.6,6.3,.8),(7.4,-3.6,1.1),(6,-4.6,.75),(-8,4.1,.7),(8.2,-2,.7)):
    for a in range(46):t=a*math.tau/46;o=cube(x+.55*s*math.cos(t),y+.55*s*math.sin(t),.2,1.0*s,.035,.03,gr,0,t)
    sph(x,y,.22,.16*s,cl)
  # 鶴（折り鶴ふう）
  for x,y,a,s in((6.4,4.9,.5,1.25),(-6.6,-2.8,-.6,1.0),(4.6,6.4,.2,.75)):
    for P,m,z in(([(0,.15),(1.7,.75),(.35,-.3)],wh,.28),([(0,.15),(-1.7,.75),(-.35,-.3)],wh,.28),([(-.22,0),(0,1.3),(.22,0),(0,-.4)],wh,.33),([(-.1,1.15),(0,1.62),(.1,1.15)],re,.36),([(-.3,-.2),(0,-1.1),(.3,-.2)],bk,.3)):flat(P,m,z,.04,x,y,a,s)
  for x,y in spots(20,1.3):flower(x,y,.12,R.uniform(.6,1),R.choice([re,wh,re]),cl)
  sun=(3.4,(1,.9,.75),(.6,-.45));world=(.9,.75,.5);wst=.8
elif NAME=='bar':
  # ジャズバー：つやのある暗い木、しんちゅう、ウイスキー、カクテル、レコード、鍵盤
  for i in range(9):
    m=mat((.12,.035,.015),.16);c=R.choice([(.13,.04,.017),(.10,.028,.012),(.16,.05,.02)]);noisecol(m,2.4,[(.3,tuple(v*.35 for v in c)),(.52,c),(.74,tuple(v*1.8 for v in c))],.12,9,(.3,8,1),dist=1.1);cube(0,-6+i*1.7,0,19,1.69,.2,m,.012)
  br=mat((.95,.6,.2),.16,1);bk=mat((.012,.012,.016),.18);iv=mat((.93,.88,.76),.25);gl=mat((.9,.95,1),.02,0,0,.92);le=mat((.10,.018,.02),.45)
  for y in(-5.5,7.05):cube(0,y,.14,19,.07,.06,br,.02)
  # 鍵盤（左下から右下まで）
  cube(0,-5.05,.12,19,1.5,.12,bk,.03)
  for i in range(44):cube(-9.25+i*.43,-4.98,.24,.405,1.28,.16,iv,.03)
  for i in range(44):
    if i%7 in(0,1,3,4,5):cube(-9.03+i*.43,-4.66,.36,.24,.76,.16,bk,.03)
  def tumbler(x,y,lq,r=.62):
    cyl(x,y,.13,r*1.75,.05,le,v=48);tor(x,y,.155,r*1.6,.02,br);cyl(x,y,.62,r,.95,gl,v=48,r2=r*1.12);cyl(x,y,.48,r*.92,.6,mat(lq,.05,0,.18),v=48,r2=r*.98)
    for q in range(3):a=q*2.1+x;cube(x+.24*math.cos(a),y+.24*math.sin(a),.82,.36,.36,.3,mat((.85,.92,1),.05,0,.08,.6),.05,a)
  tumbler(-7.1,4.9,(.85,.33,.04));tumbler(-7.4,-1.9,(.7,.22,.03),.5);tumbler(-3.75,3.15,(.85,.33,.04),.52)
  # カクテル（赤・青）
  for x,y,c in((7.0,4.7,(.9,.04,.12)),(5.4,5.9,(.02,.35,.9)),(7.6,-1.7,(.1,.75,.4)),(3.75,3.0,(.9,.04,.12))):
    cyl(x,y,.15,.62,.05,gl);cyl(x,y,.55,.05,.8,gl);cyl(x,y,1.25,.12,.75,gl,r2=1.0);cyl(x,y,1.3,.12,.6,mat(c,.05,0,.5),r2=.9);tor(x,y,1.62,1.0,.025,mat((1,1,1),.1,0,.3));sph(x+.3,y-.2,1.62,.15,mat((.75,.02,.03),.15));cyl(x+.15,y+.1,1.68,.02,1.5,br,(0,math.pi/2,.7),12)
  # レコード
  for x,y,c in((-5.0,6.0,(.75,.05,.08)),(6.6,1.6,(.95,.6,.1))):
    cyl(x,y,.14,1.35,.04,bk,v=96)
    for q in range(12):tor(x,y,.165,.55+q*.065,.008,mat((.12,.12,.14),.15))
    cyl(x,y,.17,.45,.02,mat(c,.4),v=48);cyl(x,y,.19,.05,.03,br)
  # トランプ・葉巻・ろうそく
  for i in range(4):cube(-7.0+i*.42,1.9+.06*i,.13+i*.012,.72,1.02,.012,mat((.95,.93,.88),.4) if i%2 else mat((.45,.02,.04),.4),.01,.45-i*.2)
  for x,y in((-8.6,6.4),(8.7,6.5),(-8.7,-3.3),(8.8,-3.4),(-3.9,6.6),(3.4,6.7)):
    cyl(x,y,.25,.3,.4,mat((.9,.25,.08),.2,0,1.2,.3));sph(x,y,.55,.08,mat((1,.6,.2),.5,0,25),(1,1,1.6));bpy.ops.object.light_add(type='POINT',location=(x*.97,y*.97,1.5));l=bpy.context.object.data;l.energy=120;l.color=(1,.5,.18);l.shadow_soft_size=.2
  sun=(.7,(1,.75,.5),(.6,-.4));world=(.35,.18,.12);wst=.6
elif NAME=='casino':
  g=mat((.01,.16,.07),.95);noisecol(g,60,[(.3,(.006,.11,.045)),(.7,(.015,.2,.085))],.15,3);ground(g);br=mat((.95,.6,.2),.2,1);wd=mat((.14,.035,.015),.2);noisecol(wd,3,[(.3,(.05,.012,.006)),(.7,(.25,.07,.03))],.1,8,(6,.4,1));wh=mat((.92,.9,.85),.4)
  for y in(-5.9,7.4):cube(0,y,.2,19,1.0,.5,wd,.15);cube(0,y+(.55 if y<0 else -.55),.3,19,.06,.1,br,.02)
  for q in(0,.18):tor(0,0,.02,4.95+q,.025,br).scale=(1.05,1.0,.3)
  # ルーレット
  X,Y=-6.75,4.35;cyl(X,Y,.18,1.95,.3,wd,v=96);tor(X,Y,.34,1.78,.07,br);n=37
  for i in range(n):
    a0,a1=i*math.tau/n,(i+1)*math.tau/n;flat([(.95*math.cos(a0),.95*math.sin(a0)),(1.62*math.cos(a0),1.62*math.sin(a0)),(1.62*math.cos(a1),1.62*math.sin(a1)),(.95*math.cos(a1),.95*math.sin(a1))],mat((.01,.4,.1),.3) if i==0 else mat((.6,.01,.02),.3) if i%2 else mat((.012,.012,.015),.3),.34,.05,X,Y)
  cyl(X,Y,.45,.9,.2,wd,v=64,r2=.35);tor(X,Y,.42,.93,.03,br);cyl(X,Y,.75,.09,.5,br);[cyl(X,Y,.8,.04,1.1,br,(0,math.pi/2,a),12) for a in(0,math.pi/2)];sph(X+1.2,Y+.5,.47,.09,wh)
  # チップの山
  C=[(.7,.02,.03),(.02,.08,.5),(.015,.015,.02),(.03,.4,.12),(.55,.12,.6)]
  def chips(x,y,k,c):
    for j in range(k):
      dx,dy=R.uniform(-.03,.03),R.uniform(-.03,.03);cyl(x+dx,y+dy,.06+j*.09,.42,.08,mat(c,.35),v=40)
    z=.105+(k-1)*.09
    for a in range(8):cube(x+dx+.36*math.cos(a*math.tau/8),y+dy+.36*math.sin(a*math.tau/8),z,.12,.09,.012,wh,.003,a*math.tau/8)
    tor(x+dx,y+dy,z,.24,.014,wh)
  for x,y in((6.0,5.2),(6.95,5.4),(7.9,5.0),(6.5,4.4),(7.45,4.3),(8.3,4.0),(-7.9,-2.6),(-7.0,-2.9),(-7.5,-1.8),(7.6,-3.9)):chips(x,y,R.randint(3,9),R.choice(C))
  for x,y in spots(16,1.1):
    if y<4 and abs(x)>4.6:chips(x,y,R.randint(1,2),R.choice(C))
  for x,y,k,c in((-3.6,3.3,7,0),(-4.4,3.0,4,1),(-3.95,2.45,2,2),(3.55,3.2,5,3),(4.35,3.3,8,0),(4.0,2.5,3,4)):chips(x,y,k,C[c])
  # さいころ・カード
  for x,y,a in((6.3,-1.9,.4),(7.2,-2.4,1.1)):
    cube(x,y,.42,.75,.75,.75,mat((.7,.01,.03),.08,0,0,.25),.1,a)
    for dx,dy in((-.2,-.2),(.2,.2),(0,0),(-.2,.2),(.2,-.2))[:5 if a<1 else 3]:c,s_=math.cos(a),math.sin(a);cyl(x+dx*c-dy*s_,y+dx*s_+dy*c,.8,.075,.012,wh)
  H=[(0,-.5),(.5,.05),(.45,.35),(.2,.45),(0,.25),(-.2,.45),(-.45,.35),(-.5,.05)];SP=[(0,.5),(.45,-.02),(.4,-.28),(.12,-.24),(.16,-.5),(-.16,-.5),(-.12,-.24),(-.4,-.28),(-.45,-.02)]
  for i in range(5):
    a=.5-i*.25;x,y=6.4+i*.5,1.3+.12*math.sin(i*.8);cube(x,y,.05+i*.014,1.0,1.42,.012,wh,.03,a);flat(H if i%2 else SP,mat((.75,.01,.03),.4) if i%2 else mat((.01,.01,.015),.4),.06+i*.014,.004,x,y,a,.55)
  bpy.ops.object.light_add(type='AREA',location=(0,.5,9));l=bpy.context.object.data;l.energy=900;l.size=5;l.color=(1,.85,.62)
  sun=(1.1,(1,.85,.65),(.6,-.45));world=(.3,.22,.15);wst=.5
elif NAME=='club':
  # クラブ：光るダンスフロアとターンテーブル
  import colorsys
  fl=mat((.01,.01,.015),.1);ground(fl)
  for i in range(16):
    for j in range(12):
      x,y=-9+i*1.2,-5.6+j*1.2;d=math.hypot(x,y-.5);h=max(.52,.93-d*.042);k=R.random();e=.05+.5*(k**2.6);cube(x,y,.02,1.1,1.1,.05,mat(colorsys.hsv_to_rgb(h,.88,1),.12,0,e),.03)
  bk=mat((.012,.012,.017),.25);gy=mat((.12,.12,.14),.25,.6);si=mat((.75,.76,.8),.2,1)
  for X,Y,c in((-6.6,4.9,(1,.05,.5)),(6.6,4.9,(0,.75,1))):
    cube(X,Y,.25,3.9,3.3,.4,bk,.12);cyl(X-.35,Y,.5,1.4,.1,gy,v=96);cyl(X-.35,Y,.57,1.32,.03,bk,v=96)
    for q in range(12):tor(X-.35,Y,.59,.55+q*.062,.007,gy)
    cyl(X-.35,Y,.6,.44,.02,mat(c,.4,0,1.4),v=48);cyl(X-.35,Y,.62,.04,.06,si);cyl(X+1.5,Y+1.15,.55,.24,.2,si);cyl(X+1.18,Y+.25,.72,.045,1.9,si,(math.pi/2,0,-.33),16);cube(X+.75,Y-.7,.72,.22,.34,.1,si,.03,-.33)
    cube(X+1.55,Y-.7,.48,.34,1.3,.04,gy,.02);cube(X+1.55,Y-.6,.54,.3,.16,.12,si,.03);tor(X-.35,Y,.5,1.47,.03,mat(c,.4,0,3))
  # スピーカー
  for X in(-7.5,7.5):
    cube(X,-3.6,.4,2.4,3.4,.7,bk,.12)
    for y,r in((-4.2,.92),(-2.75,.5)):tor(X,y,.78,r,.07,si);cyl(X,y,.74,r,.05,gy,v=64,r2=r*.6);sph(X,y,.74,r*.4,bk,(1,1,.4));tor(X,y,.8,r*1.1,.025,mat((1,.05,.5) if X<0 else (0,.75,1),.4,0,4))
  for i in range(26):
    x=-3.4+i*.272;h=.3+1.3*abs(math.sin(i*.9)*math.cos(i*.37))
    for q in range(int(h/.16)):cube(x,5.6+q*.17,.1,.2,.11,.06,mat(colorsys.hsv_to_rgb(.33-.33*min(1,q/8),.9,1),.4,0,1.8),.02)
  sun=(.35,(.7,.7,1),(.4,-.3));world=(.05,.04,.12);wst=.6
sc.world=bpy.data.worlds.new('W');sc.world.use_nodes=True;q=sc.world.node_tree.nodes['Background'];q.inputs[0].default_value=(*world,1);q.inputs[1].default_value=wst
bpy.ops.object.light_add(type='SUN',rotation=(sun[2][0],sun[2][1],0));l=bpy.context.object.data;l.energy=sun[0];l.color=sun[1];l.angle=.09
cam=bpy.data.cameras.new('c');co=bpy.data.objects.new('c',cam);sc.collection.objects.link(co);sc.camera=co;co.location=(0,.75,20);cam.type='ORTHO';cam.ortho_scale=18
sc.render.engine='CYCLES';sc.cycles.samples=SMP;sc.cycles.use_denoising=True;sc.cycles.max_bounces=5;sc.view_settings.view_transform='Standard';sc.render.resolution_x=W;sc.render.resolution_y=W*3//4;sc.render.filepath=OUT;sc.render.image_settings.file_format='PNG';bpy.ops.render.render(write_still=True)
