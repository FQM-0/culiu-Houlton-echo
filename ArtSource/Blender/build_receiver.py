"""Generate the original Meridian Echo Receiver source and Unity FBX.

Run from the project root with blender -b -t 2 -P ArtSource/Blender/build_receiver.py.
"""
from pathlib import Path
import math
import bpy

root = Path.cwd()
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

def finish(obj, name, bevel, material):
    obj.name = name
    if bevel:
        chamfer = obj.modifiers.new("Rounded edges", "BEVEL")
        chamfer.width = bevel
        chamfer.segments = 3
        normal = obj.modifiers.new("Weighted surface normals", "WEIGHTED_NORMAL")
        normal.keep_sharp = True
    obj.data.materials.append(material)

def box(name, position, dimensions, material, bevel=0.002):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=position)
    obj = bpy.context.object
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    finish(obj, name, bevel, material)
    return obj

def knob(name, position, radius, depth, material, horizontal=False):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=radius, depth=depth, location=position)
    obj = bpy.context.object
    if horizontal:
        obj.rotation_euler.x = math.pi / 2
    finish(obj, name, .0008, material)
    return obj

def material(name, rgb, metallic, roughness):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb, 1)
    mat.use_nodes = True
    surface = mat.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Base Color"].default_value = (*rgb, 1)
    surface.inputs["Metallic"].default_value = metallic
    surface.inputs["Roughness"].default_value = roughness
    return mat

shell = material("Hunter enamel", (.11, .18, .15), .32, .63)
rubber = material("Graphite rubber", (.029, .035, .032), .04, .81)
brass = material("Nickel brass", (.37, .26, .13), .71, .39)
glass = material("Jade phosphor", (.285, .69, .46), .04, .26)
ivory = material("Ivory Bakelite", (.77, .68, .48), .03, .65)
box("Shell", (0, 0, 0), (.33, .265, .133), shell, .015)
box("Rubber bumper front", (0, -.126, -.03), (.326, .029, .085), rubber, .011)
box("Rubber bumper rear", (0, .126, -.03), (.326, .029, .085), rubber, .011)
box("Bezel", (-.038, .019, .071), (.19, .145, .017), brass, .008)
box("Rubber display gasket", (-.038, .019, .081), (.172, .127, .011), rubber, .005)
box("Glass", (-.038, .019, .087), (.155, .109, .007), glass, .004)
for i, height in enumerate((.034, .062, .047)):
    box("Trace " + str(i), (-.082 + i * .043, .014, .091), (.013, height, .002), rubber, .001)
for i in range(5):
    box("Louver " + str(i), (.103, -.063 + i * .009, .067), (.064, .004, .002), rubber, .0005)
knob("Tuning knob", (.106, .051, .081), .029, .029, rubber)
knob("Tuning cap", (.106, .051, .098), .017, .006, brass)
for x in (-.142, .142):
    for y in (-.096, .096):
        knob("Fastener", (x, y, .067), .008, .004, brass)
        box("Fastener slot", (x, y, .0698), (.008, .001, .001), rubber, .0001)
for i in range(3):
    knob("Ivory indicator " + str(i), (-.105 + i * .031, -.089, .07), .008, .006, ivory)
knob("Antenna collar", (.118, .139, .017), .011, .023, brass, True)
knob("Antenna shaft", (.118, .182, .017), .004, .068, rubber, True)

bpy.context.scene.unit_settings.system = "METRIC"
bpy.ops.wm.save_as_mainfile(filepath=str(root / "ArtSource/Blender/EchoReceiver.blend"))
bpy.ops.export_scene.fbx(
    filepath=str(root / "Assets/Echo/Resources/Models/EchoReceiver.fbx"),
    axis_forward="-Z", axis_up="Y", apply_unit_scale=True, bake_anim=False,
    add_leaf_bones=False,
)
