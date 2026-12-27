"""Renderiza hojas de contacto (3/4 + silueta negra) de los FBX de Mundo 3 para revisión visual.

Uso:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo3/previsualizar.py -- <salida_dir> [filtro]
"""

import math
import os
import sys

import bpy
from mathutils import Vector

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CARPETA_FBX = os.path.join(RAIZ, "Assets", "PortSemblant", "Modelos", "Mundo3")


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def limites_objetos(objs):
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    for obj in objs:
        if obj.type != "MESH":
            continue
        for corner in obj.bound_box:
            w = obj.matrix_world @ Vector(corner)
            mins.x = min(mins.x, w.x)
            mins.y = min(mins.y, w.y)
            mins.z = min(mins.z, w.z)
            maxs.x = max(maxs.x, w.x)
            maxs.y = max(maxs.y, w.y)
            maxs.z = max(maxs.z, w.z)
    return mins, maxs


def renderizar_fbx(ruta_fbx, ruta_png, vista=(0.55, -1.0, 0.38), silueta=False):
    limpiar()
    bpy.ops.import_scene.fbx(filepath=ruta_fbx)
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes:
        return

    mins, maxs = limites_objetos(meshes)
    centro = (mins + maxs) * 0.5
    tam = maxs - mins
    radio = max(0.25, tam.length * 0.5)

    # Suelo sutil si no es silueta.
    if not silueta:
        bpy.ops.mesh.primitive_plane_add(size=max(12.0, radio * 8.0), location=(centro.x, centro.y, mins.z - 0.002))
        suelo = bpy.context.active_object
        ms = bpy.data.materials.new("SueloPrev")
        ms.diffuse_color = (0.90, 0.89, 0.86, 1.0)
        suelo.data.materials.append(ms)
    else:
        negro = bpy.data.materials.new("Silueta")
        negro.use_nodes = True
        bsdf = negro.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (0.02, 0.02, 0.02, 1.0)
            bsdf.inputs["Roughness"].default_value = 1.0
        negro.diffuse_color = (0.02, 0.02, 0.02, 1.0)
        for o in meshes:
            o.data.materials.clear()
            o.data.materials.append(negro)

    cam_data = bpy.data.cameras.new("CamPrev")
    cam_data.lens = 45.0
    cam_obj = bpy.data.objects.new("CamPrev", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    bpy.context.scene.camera = cam_obj

    dir_v = Vector(vista).normalized()
    dist = radio * 2.55
    cam_obj.location = centro + dir_v * dist
    direccion = centro - cam_obj.location
    cam_obj.rotation_euler = direccion.to_track_quat("-Z", "Y").to_euler()

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = 640
    scene.render.resolution_y = 480
    scene.render.image_settings.file_format = "PNG"
    scene.display.shading.light = "FLAT" if silueta else "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = not silueta
    scene.display.shading.show_shadows = not silueta
    scene.display.shading.shadow_intensity = 0.55

    world = bpy.data.worlds.new("MundoPrev")
    scene.world = world
    world.color = (0.96, 0.96, 0.94) if silueta else (0.85, 0.84, 0.81)

    scene.render.filepath = ruta_png
    bpy.ops.render.render(write_still=True)


def main():
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    if not args:
        raise SystemExit("Uso: previsualizar.py -- <carpeta_salida> [filtro]")
    salida_dir = args[0]
    filtro = args[1] if len(args) > 1 else ""
    os.makedirs(salida_dir, exist_ok=True)

    fbxs = sorted(f for f in os.listdir(CARPETA_FBX) if f.endswith(".fbx") and (not filtro or filtro in f))
    for nombre in fbxs:
        base = os.path.splitext(nombre)[0]
        ruta = os.path.join(CARPETA_FBX, nombre)
        renderizar_fbx(ruta, os.path.join(salida_dir, f"{base}_vista.png"), vista=(0.52, 1.0, 0.34), silueta=False)
        renderizar_fbx(ruta, os.path.join(salida_dir, f"{base}_silueta.png"), vista=(0.24, 1.0, 0.14), silueta=True)
        print(f"[Prev] {base}")


if __name__ == "__main__":
    main()
