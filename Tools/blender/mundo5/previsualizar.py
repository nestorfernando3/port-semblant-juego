"""Renderiza vistas previas PNG de los 12 modelos FBX del Mundo 5 con Blender Workbench
para inspeccionar siluetas, proporciones y caras antes de colocarlos en escena.

Uso:
    /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo5/previsualizar.py -- <carpeta_salida>
"""

import math
import os
import sys

import bpy
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR_ACTUAL)
from comun_m5 import CARPETA_SALIDA, PALETA_VISTA_M5


def preparar_motor(ancho=640, alto=480):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"
    scene.display.shading.show_object_outline = True
    scene.display.shading.object_outline_color = (0.05, 0.05, 0.07)
    scene.world = bpy.data.worlds.new("MundoPreview")
    scene.world.color = (0.86, 0.85, 0.82)
    scene.render.resolution_x = ancho
    scene.render.resolution_y = alto
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"


def aplicar_colores_materiales():
    for m in bpy.data.materials:
        clave = m.name.split(".")[0].lower()
        if clave in PALETA_VISTA_M5:
            m.diffuse_color = PALETA_VISTA_M5[clave]


def limites_escena(objetos):
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    for obj in objetos:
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


def apuntar_camara(cam, pos, objetivo):
    cam.location = pos
    direction = objetivo - pos
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def renderizar_fbx(nombre_fbx, dir_destino, vistas):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    preparar_motor()

    ruta_fbx = os.path.join(CARPETA_SALIDA, nombre_fbx)
    bpy.ops.import_scene.fbx(filepath=ruta_fbx)
    aplicar_colores_materiales()

    mallas = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    mins, maxs = limites_escena(mallas)
    centro = (mins + maxs) * 0.5
    ext = (maxs - mins) * 0.5
    radio = max(ext.length, 0.5)

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 42.0
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.collection.objects.link(cam)
    bpy.context.scene.camera = cam

    base = os.path.splitext(nombre_fbx)[0]
    for sufijo, dir_v in vistas:
        d = Vector(dir_v).normalized()
        dist = radio * 2.55
        apuntar_camara(cam, centro + d * dist, centro)
        ruta_png = os.path.join(dir_destino, f"{base}_{sufijo}.png")
        bpy.context.scene.render.filepath = ruta_png
        bpy.ops.render.render(write_still=True)
        print(f"[PREVIEW] {ruta_png}")


def main():
    argv = sys.argv
    dir_destino = argv[argv.index("--") + 1] if "--" in argv else os.path.join(DIR_ACTUAL, "previews")
    os.makedirs(dir_destino, exist_ok=True)

    # Al reimportar el FBX (axis_forward='Z'), el frente (+Z Unity) apunta a +Y en Blender.
    frente_y_trasera = [
        ("frente", (-0.52, 1.0, 0.34)),
        ("trasera", (0.65, -1.0, 0.38)),
    ]
    solo_frente = [("frente", (-0.52, 1.0, 0.34))]

    modelos = [
        ("casa_postal_exterior.fbx", frente_y_trasera),
        ("casa_postal_interior.fbx", frente_y_trasera),
        ("fachada_copiada.fbx", frente_y_trasera),
        ("fachada_esquina_curva.fbx", solo_frente),
        ("arco_callejon.fbx", solo_frente),
        ("puerta_mirador_mar.fbx", solo_frente),
        ("guirnalda_fiesta.fbx", solo_frente),
        ("farol_noche.fbx", solo_frente),
        ("caballete_postal.fbx", solo_frente),
        ("tambor_carnaval.fbx", solo_frente),
        ("perchero_mascaras.fbx", solo_frente),
        ("macetero_noche.fbx", solo_frente),
        ("tendedero_ropa.fbx", solo_frente),
        ("tarima_carnaval.fbx", frente_y_trasera),
        ("puesto_postales.fbx", frente_y_trasera),
    ]
    for nombre, vistas in modelos:
        renderizar_fbx(nombre, dir_destino, vistas)


if __name__ == "__main__":
    main()
