"""Turns a raw AI-generated statue OBJ into a Quest-ready dark-bronze statue (needs Blender's Python module: pip install bpy).
Steps:  1) python3 make_bronze_textures.py Name_basecolor.png .   -> bronze_basecolor.png + bronze_normal.png (recolours the generator's blotchy texture, keeps its detail)
        2) put the converted model next to this script as orig.obj and run:  python3 bronze_statue.py -- <output_folder>
It merges duplicate vertices (so shading is smooth across UV seams), writes Einstein.obj with normals, and renders preview images.
Rename the PNGs to <Name>_basecolor.png / <Name>_normal.png for the Buzz > Statues menu.
Note: an earlier attempt that smoothed the mesh and baked a brand-new texture erased the face. Keep the generator's own UVs and texture detail."""
import bpy, sys, math, mathutils
out = sys.argv[sys.argv.index('--')+1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.obj_import(filepath='orig.obj', forward_axis='NEGATIVE_Z', up_axis='Y')
ob = bpy.context.selected_objects[0]; bpy.context.view_layer.objects.active = ob; ob.name='Einstein'
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.mesh.normals_make_consistent(inside=False)
bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.shade_smooth()
print('verts', len(ob.data.vertices), 'uv', len(ob.data.uv_layers))
col = bpy.data.images.load('bronze_basecolor.png'); nrm = bpy.data.images.load('bronze_normal.png'); nrm.colorspace_settings.name='Non-Color'
mat = bpy.data.materials.new('P'); mat.use_nodes=True; t=mat.node_tree; b=t.nodes['Principled BSDF']
tc=t.nodes.new('ShaderNodeTexImage'); tc.image=col; tn=t.nodes.new('ShaderNodeTexImage'); tn.image=nrm; nm=t.nodes.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value=0.8
t.links.new(tc.outputs[0], b.inputs['Base Color']); t.links.new(tn.outputs[0], nm.inputs['Color']); t.links.new(nm.outputs[0], b.inputs['Normal'])
b.inputs['Metallic'].default_value=0.45; b.inputs['Roughness'].default_value=0.5
ob.data.materials.clear(); ob.data.materials.append(mat)
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=24
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; bg=w.node_tree.nodes['Background']; bg.inputs[0].default_value=(0.55,0.65,0.8,1); bg.inputs[1].default_value=1.1
sun=bpy.data.objects.new('sun',bpy.data.lights.new('sun','SUN')); sun.data.energy=3; sun.rotation_euler=(math.radians(50),0,math.radians(35)); sc.collection.objects.link(sun)
bb=[mathutils.Vector(c) for c in ob.bound_box]; c0=sum(bb,mathutils.Vector())/8
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.lens=60
sc.render.resolution_x=960; sc.render.resolution_y=720
for name,off in (('q',(0.75,-1.5,0.3)),('f',(0,-1.8,0.25))):
    cam.location=c0+mathutils.Vector(off); cam.rotation_euler=(c0-cam.location).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=f'{out}/v3_{name}.png'; bpy.ops.render.render(write_still=True)
bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
bpy.ops.wm.obj_export(filepath=out+'/Einstein.obj', export_selected_objects=True, export_materials=False, export_normals=True, export_uv=True, forward_axis='NEGATIVE_Z', up_axis='Y')
