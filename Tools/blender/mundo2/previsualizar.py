"""Renderiza hojas de contacto (vista 3/4 con sombreado + silueta negra) de los 10 modelos
del Mundo 2 en Blender Workbench, para revisarlos visualmente sin abrir Unity.

Uso:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo2/previsualizar.py -- <carpeta_salida>
"""

import math
import os
import sys

import bpy
from mathutils import Vector

CARPETA_M2 = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.abspath(os.path.join(CARPETA_M2, "..", "..", ".."))
CARPETA_FBX = os.path.join(RAIZ, "Assets", "PortSemblant", "Modelos", "Mundo2")

MODELOS = [
    ("almacen_saco_cafe.fbx", (0.28, 1.0, 0.30)),
    ("almacen_bascula.fbx", (0.26, 1.0, 0.28)),
    ("almacen_huella_pintura.fbx", (0.12, 0.65, 1.05)),
    ("almacen_zapatos_pintura.fbx", (0.38, 1.0, 0.42)),
    ("almacen_cajas_sello.fbx", (0.38, 1.0, 0.34)),
    ("almacen_camara_frigorifica.fbx", (0.32, 1.0, 0.24)),
    ("almacen_portico_nave.fbx", (0.32, 1.0, 0.24)),
    ("almacen_muelle_carga.fbx", (0.48, 1.0, 0.30)),
    ("almacen_grua_puerto.fbx", (0.22, 1.0, 0.18)),
    ("almacen_monticulo_sal.fbx", (0.38, 1.0, 0.38)),
    ("almacen_derrame_melaza.fbx", (0.22, 0.85, 0.85)),
    ("almacen_rastro_sal.fbx", (0.22, 0.85, 0.85)),
    ("almacen_rastro_tierra.fbx", (0.22, 0.85, 0.85)),
    ("almacen_rastro_cafe.fbx", (0.10, 0.55, 1.15)),
    ("almacen_rastro_escarcha.fbx", (0.22, 0.85, 0.85)),
    ("almacen_porton_carril.fbx", (0.26, 1.0, 0.22)),
    ("almacen_ventana_alta.fbx", (0.42, 1.0, 0.28)),
    ("almacen_estiba_sacos.fbx", (0.42, 1.0, 0.36)),
    ("almacen_pasaje_silueta.fbx", (0.38, -1.0, 0.22)),
]


def _limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def _limites_escena():
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    for obj in bpy.context.scene.objects:
        if obj.type != "MESH":
            continue
        for c in obj.bound_box:
            w = obj.matrix_world @ Vector(c)
            mins.x = min(mins.x, w.x)
            mins.y = min(mins.y, w.y)
            mins.z = min(mins.z, w.z)
            maxs.x = max(maxs.x, w.x)
            maxs.y = max(maxs.y, w.y)
            maxs.z = max(maxs.z, w.z)
    return mins, maxs


def _renderizar(ruta_fbx, dir_cam, ruta_out, silueta=False):
    _limpiar()
    bpy.ops.import_scene.fbx(filepath=ruta_fbx)

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = 560
    scene.render.resolution_y = 420
    scene.render.image_settings.file_format = "PNG"
    scene.display.shading.light = "FLAT" if silueta else "STUDIO"
    scene.display.shading.color_type = "SINGLE" if silueta else "MATERIAL"
    if silueta:
        scene.display.shading.single_color = (0.04, 0.04, 0.05)
        scene.display.shading.show_cavity = False
        scene.display.shading.show_shadows = False
    else:
        scene.display.shading.show_cavity = True
        scene.display.shading.show_object_outline = True
        scene.display.shading.object_outline_color = (0.06, 0.06, 0.07)
        scene.display.shading.show_shadows = True

    world = bpy.data.worlds.new("Papel")
    scene.world = world
    world.color = (0.95, 0.94, 0.91)

    mins, maxs = _limites_escena()
    centro = (mins + maxs) * 0.5
    tam = maxs - mins
    radio = max(tam.length * 0.5, 0.25)

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 45.0
    cam_obj = bpy.data.objects.new("Cam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    d = Vector(dir_cam).normalized()
    dist = radio * 2.95
    cam_obj.location = centro + d * dist
    cam_obj.rotation_euler = (centro - cam_obj.location).to_track_quat("-Z", "Y").to_euler()
    cam_data.clip_start = max(0.02, dist * 0.01)
    cam_data.clip_end = max(100.0, dist * 8.0)

    scene.render.filepath = ruta_out
    bpy.ops.render.render(write_still=True)


def main():
    argv = sys.argv
    out_dir = argv[argv.index("--") + 1] if "--" in argv else "/tmp/mundo2_preview"
    os.makedirs(out_dir, exist_ok=True)

    for nombre, dcam in MODELOS:
        ruta = os.path.join(CARPETA_FBX, nombre)
        base = os.path.splitext(nombre)[0]
        _renderizar(ruta, dcam, os.path.join(out_dir, f"{base}_vista.png"), silueta=False)
        _renderizar(ruta, dcam, os.path.join(out_dir, f"{base}_silueta.png"), silueta=True)
    print(f"[Preview] Renders guardados en {out_dir}")


if __name__ == "__main__":
    main()
