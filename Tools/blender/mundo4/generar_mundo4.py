"""Regenera todos los FBX del Mundo 4 (Ciudad Alta) y, opcionalmente, renderiza
láminas de revisión fuera del repositorio para inspeccionarlos visualmente.

Uso desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo4/generar_mundo4.py
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo4/generar_mundo4.py -- --render /tmp/renders_m4
"""

import math
import os
import sys

import bpy
from mathutils import Vector

CARPETA = os.path.dirname(os.path.abspath(__file__))
if CARPETA not in sys.path:
    sys.path.insert(0, CARPETA)

import clave_y_biblioteca  # noqa: E402
import umbral_y_terraza  # noqa: E402
import oficina_y_balcon  # noqa: E402
import ciudad_arquitectura  # noqa: E402
import ciudad_tendida  # noqa: E402

RAIZ_PROYECTO = os.path.abspath(os.path.join(CARPETA, "..", "..", ".."))
CARPETA_FBX = os.path.join(RAIZ_PROYECTO, "Assets", "PortSemblant", "Modelos", "Mundo4")


def renderizar_previas(carpeta_salida, filtro=None):
    """Importa cada FBX exportado y saca una lámina limpia (Cycles CPU) para revisión visual."""
    os.makedirs(carpeta_salida, exist_ok=True)
    piezas = [
        ("estela_nombre", (0.28, 1.0, 0.28)),
        ("biblioteca_hierro", (0.58, 0.90, 0.34)),
        ("atril_biblioteca", (0.48, 0.95, 0.34)),
        ("banco_terraza", (0.42, 1.0, 0.34)),
        ("poste_placa", (0.35, 1.0, 0.22)),
        ("escalinata_tramo", (0.72, -0.85, 0.42)),
        ("grua_puerto", (0.38, 1.0, 0.28)),
        ("caja_relectura", (0.55, 0.90, 0.38)),
        ("oficina_pabellon", (0.62, -0.85, 0.42)),
        ("escritorio_catalogo", (0.35, -1.0, 0.46)),
        ("prensa_catalogo", (0.42, -1.0, 0.38)),
        ("balcon_barandilla", (0.46, 1.0, 0.30)),
        ("fachada_ciudad_alta", (0.42, 1.0, 0.26)),
        ("quiosco_musica", (0.48, -0.95, 0.34)),
        ("zepelin_ciudad", (0.52, -0.92, 0.26)),
        ("ciudad_cuerpo_tendido", (-0.12, -1.0, 0.62)),
        ("mini_casa_ciudad", (0.55, 0.92, 0.40)),
        ("mini_mercado_muelle", (0.45, -0.95, 0.52)),
        ("mini_almacenes_puerto", (0.42, -0.95, 0.46)),
        ("mini_galeria_pasaje", (0.55, -0.90, 0.44)),
        ("mini_barrio_viejo", (0.45, -0.95, 0.44)),
    ]

    for nombre, dir_cam in piezas:
        if filtro and nombre not in filtro:
            continue
        ruta_fbx = os.path.join(CARPETA_FBX, nombre + ".fbx")
        if not os.path.exists(ruta_fbx):
            print(f"[AVISO] Falta FBX: {ruta_fbx}")
            continue

        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=ruta_fbx)

        mallas = [o for o in bpy.context.scene.objects if o.type == "MESH"]
        if not mallas:
            continue

        mins = Vector((1e9, 1e9, 1e9))
        maxs = Vector((-1e9, -1e9, -1e9))
        for o in mallas:
            for corner in o.bound_box:
                wc = o.matrix_world @ Vector(corner)
                mins.x = min(mins.x, wc.x)
                mins.y = min(mins.y, wc.y)
                mins.z = min(mins.z, wc.z)
                maxs.x = max(maxs.x, wc.x)
                maxs.y = max(maxs.y, wc.y)
                maxs.z = max(maxs.z, wc.z)

        centro = (mins + maxs) * 0.5
        tam = maxs - mins
        radio = max(tam.length * 0.5, 0.5)

        scene = bpy.context.scene
        scene.render.engine = "CYCLES"
        scene.cycles.device = "CPU"
        scene.cycles.samples = 12
        scene.cycles.use_denoising = False
        scene.render.resolution_x = 640
        scene.render.resolution_y = 420
        scene.render.image_settings.file_format = "PNG"

        world = bpy.data.worlds.new("MundoPrevio")
        scene.world = world
        world.use_nodes = True
        bg = world.node_tree.nodes.get("Background")
        if bg:
            bg.inputs[0].default_value = (0.86, 0.84, 0.80, 1.0)
            bg.inputs[1].default_value = 0.75

        luz_data = bpy.data.lights.new("SolAtardecer", type="SUN")
        luz_data.energy = 3.2
        luz_obj = bpy.data.objects.new("SolAtardecer", luz_data)
        scene.collection.objects.link(luz_obj)
        luz_obj.rotation_euler = (math.radians(66.0), math.radians(15.0), math.radians(-115.0))

        bpy.ops.mesh.primitive_plane_add(size=max(radio * 8.0, 12.0), location=(centro.x, centro.y, mins.z - 0.005))
        suelo = bpy.context.active_object
        mat_suelo = bpy.data.materials.new("SueloPapel")
        mat_suelo.use_nodes = True
        bsdf = mat_suelo.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (0.82, 0.80, 0.76, 1.0)
            bsdf.inputs["Roughness"].default_value = 0.95
        suelo.data.materials.append(mat_suelo)

        tonos = {
            "hierro": (0.14, 0.14, 0.16, 1.0),
            "piedra": (0.48, 0.47, 0.45, 1.0),
            "piedra_clara": (0.72, 0.70, 0.67, 1.0),
            "madera": (0.62, 0.56, 0.48, 1.0),
            "madera_oscura": (0.30, 0.26, 0.22, 1.0),
            "vidrio": (0.84, 0.87, 0.90, 1.0),
            "cuerda": (0.55, 0.52, 0.46, 1.0),
            "tela": (0.62, 0.54, 0.46, 1.0),
            "tela_toldo": (0.52, 0.48, 0.44, 1.0),
        }
        for m_item in bpy.data.materials:
            if m_item == mat_suelo:
                continue
            clave = m_item.name.split(".")[0].lower()
            m_item.use_nodes = True
            bs = m_item.node_tree.nodes.get("Principled BSDF")
            if bs:
                bs.inputs["Base Color"].default_value = tonos.get(clave, (0.55, 0.55, 0.55, 1.0))
                bs.inputs["Roughness"].default_value = 0.88

        cam_data = bpy.data.cameras.new("CamaraPrevia")
        cam_data.lens = 38.0
        cam_data.clip_end = max(1000.0, radio * 20.0)
        cam_obj = bpy.data.objects.new("CamaraPrevia", cam_data)
        scene.collection.objects.link(cam_obj)
        scene.camera = cam_obj

        dvec = Vector(dir_cam).normalized()
        cam_obj.location = centro + dvec * (radio * 2.55)
        direccion = centro - cam_obj.location
        cam_obj.rotation_euler = direccion.to_track_quat("-Z", "Y").to_euler()

        ruta_png = os.path.join(carpeta_salida, f"m4_{nombre}.png")
        scene.render.filepath = ruta_png
        bpy.ops.render.render(write_still=True)
        print(f"[PREVIA] {ruta_png}")


def ejecutar():
    resumen = {}
    for titulo, modulo in (
        ("Signo clave y Biblioteca de Hierro", clave_y_biblioteca),
        ("Umbral, Escalinata, Grúa y Relectura", umbral_y_terraza),
        ("Oficina vacía de Le Catalogue, Prensa y Balcón", oficina_y_balcon),
        ("Arquitectura urbana, Quiosco y Zepelín", ciudad_arquitectura),
        ("Ciudad como cuerpo tendido y sus cinco mundos", ciudad_tendida),
    ):
        print(f"\n=== Mundo 4 · {titulo} ===")
        resumen.update(modulo.generar())

    print(f"\n[Mundo 4] {len(resumen)} modelos FBX exportados en Assets/PortSemblant/Modelos/Mundo4/:")
    for k, v in resumen.items():
        print(f"  - {k}: {v} tris")

    if "--" in sys.argv:
        extras = sys.argv[sys.argv.index("--") + 1 :]
        if "--render" in extras:
            idx = extras.index("--render")
            carpeta_out = extras[idx + 1] if idx + 1 < len(extras) else "/tmp/renders_m4"
            filtro = None
            if "--solo" in extras:
                idx_s = extras.index("--solo")
                filtro = set(extras[idx_s + 1].split(",")) if idx_s + 1 < len(extras) else None
            renderizar_previas(carpeta_out, filtro=filtro)


if __name__ == "__main__":
    ejecutar()
