"""Turns a raw AI-generated statue OBJ (blotchy texture, shattered UVs) into a Quest-ready bronze statue.
Needs Blender's Python module:  pip install bpy
Usage:  put the converted model next to this script as orig.obj, then
        python3 bronze_statue.py -- <output_folder>
It lightly smooths the mesh, re-unwraps it, bakes a dark-bronze colour map (cavity + ambient occlusion)
and a hammered-surface normal map (2048 px), and writes Einstein.obj / Einstein_bronze.png / Einstein_normal.png
(rename the PNGs to <Name>_basecolor.png / <Name>_normal.png for Buzz > Statues). Takes ~7 minutes on CPU.
Also renders preview images (p2_*.png) so you can check the result."""
import bpy, sys, math, mathutils
out = sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.obj_import(filepath='orig.obj', forward_axis='NEGATIVE_Z', up_axis='Y')
ob = bpy.context.selected_objects[0]; bpy.context.view_layer.objects.active = ob
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode='OBJECT')
m = ob.modifiers.new('s','SMOOTH'); m.factor = 0.3; m.iterations = 2
bpy.ops.object.modifier_apply(modifier='s'); bpy.ops.object.shade_smooth()
# fresh, clean UV layout (the generator's atlas is hundreds of tiny islands)
while ob.data.uv_layers: ob.data.uv_layers.remove(ob.data.uv_layers[0])
ob.data.uv_layers.new(name='UVMap')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(70), island_margin=0.004)
bpy.ops.object.mode_set(mode='OBJECT')

mat = bpy.data.materials.new('Bronze'); mat.use_nodes = True
nt = mat.node_tree; nt.nodes.clear(); N = nt.nodes.new; L = nt.links.new
def ao(dist, samples=24):
    n = N('ShaderNodeAmbientOcclusion'); n.inputs['Distance'].default_value = dist; n.samples = samples; return n
ao_small, ao_big = ao(0.025), ao(0.22)
geo = N('ShaderNodeNewGeometry')
ramp = N('ShaderNodeValToRGB'); ramp.color_ramp.interpolation='EASE'
ramp.color_ramp.elements[0].position = 0.40; ramp.color_ramp.elements[0].color = (0.030,0.022,0.012,1)   # dark crevices (greenish-brown)
ramp.color_ramp.elements[1].position = 0.55; ramp.color_ramp.elements[1].color = (0.13,0.072,0.030,1)    # bronze
e = ramp.color_ramp.elements.new(0.75); e.color = (0.42,0.27,0.11,1)                                    # worn highlights
L(geo.outputs['Pointiness'], ramp.inputs['Fac'])
nz = N('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=55; nz.inputs['Detail'].default_value=8; nz.inputs['Roughness'].default_value=0.65
def mul(a, b, f=1.0):
    x = N('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs[0].default_value=f
    L(a, x.inputs[6]); L(b, x.inputs[7]); return x.outputs[2]
c = mul(ramp.outputs['Color'], ao_small.outputs['Color'])
c = mul(c, ao_big.outputs['Color'])
c = mul(c, nz.outputs['Color'], 0.30)
bump = N('ShaderNodeBump'); bump.inputs['Strength'].default_value = 0.9; bump.inputs['Distance'].default_value = 0.01
nz2 = N('ShaderNodeTexNoise'); nz2.inputs['Scale'].default_value=140; nz2.inputs['Detail'].default_value=10; nz2.inputs['Roughness'].default_value=0.7
nz3 = N('ShaderNodeTexNoise'); nz3.inputs['Scale'].default_value=28; nz3.inputs['Detail'].default_value=4
hf = N('ShaderNodeMath'); hf.operation='MULTIPLY_ADD'; L(nz2.outputs['Fac'], hf.inputs[0]); hf.inputs[1].default_value=0.5; L(nz3.outputs['Fac'], hf.inputs[2])
L(hf.outputs[0], bump.inputs['Height'])
bsdf = N('ShaderNodeBsdfPrincipled'); L(c, bsdf.inputs['Base Color']); L(bump.outputs[0], bsdf.inputs['Normal'])
o = N('ShaderNodeOutputMaterial'); L(bsdf.outputs[0], o.inputs['Surface'])
ob.data.materials.clear(); ob.data.materials.append(mat)
S = 2048
col = bpy.data.images.new('col', S, S); nrm = bpy.data.images.new('nrm', S, S, is_data=True)
tn = N('ShaderNodeTexImage'); nt.nodes.active = tn
sc = bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=12
bk = sc.render.bake; bk.use_pass_direct=False; bk.use_pass_indirect=False; bk.use_pass_color=True; bk.margin=16
tn.image = col; bpy.ops.object.bake(type='DIFFUSE')
tn.image = nrm; bk.normal_space='TANGENT'; bpy.ops.object.bake(type='NORMAL')
col.filepath_raw = out+'/Einstein_bronze.png'; col.file_format='PNG'; col.save()
nrm.filepath_raw = out+'/Einstein_normal.png'; nrm.file_format='PNG'; nrm.save()
bpy.ops.wm.obj_export(filepath=out+'/Einstein.obj', export_selected_objects=True, export_materials=False,
    export_normals=True, export_uv=True, forward_axis='NEGATIVE_Z', up_axis='Y')

# preview with baked maps
mat2 = bpy.data.materials.new('P'); mat2.use_nodes=True; t = mat2.node_tree
b2 = t.nodes['Principled BSDF']; tc = t.nodes.new('ShaderNodeTexImage'); tc.image = col
tnn = t.nodes.new('ShaderNodeTexImage'); tnn.image = nrm; nm = t.nodes.new('ShaderNodeNormalMap')
t.links.new(tc.outputs[0], b2.inputs['Base Color']); t.links.new(tnn.outputs[0], nm.inputs['Color']); t.links.new(nm.outputs[0], b2.inputs['Normal'])
b2.inputs['Metallic'].default_value=0.65; b2.inputs['Roughness'].default_value=0.4
ob.data.materials.clear(); ob.data.materials.append(mat2)
w = bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=w.node_tree.nodes['Background']
sky = w.node_tree.nodes.new('ShaderNodeTexSky'); w.node_tree.links.new(sky.outputs[0], bg.inputs[0]); bg.inputs[1].default_value=1.0
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun','SUN')); sun.data.energy=3; sun.rotation_euler=(math.radians(50),0,math.radians(35)); sc.collection.objects.link(sun)
bb=[mathutils.Vector(x) for x in ob.bound_box]; c0=sum(bb,mathutils.Vector())/8
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.lens=60
sc.render.resolution_x=460; sc.render.resolution_y=380; sc.cycles.samples=24
for name, ang in (('f',0),('q',40)):
    a=math.radians(ang); cam.location=c0+mathutils.Vector((1.9*math.sin(a),-1.9*math.cos(a),0.25))
    cam.rotation_euler=(c0-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=f'{out}/p2_{name}.png'; bpy.ops.render.render(write_still=True)
