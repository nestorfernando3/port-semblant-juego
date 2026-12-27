"""Genera, exporta y verifica los nueve FBX del Mundo 2 (Almacenes del muelle).

Tras exportar cada FBX a Assets/PortSemblant/Personajes/Mundo2/, lo reimporta en una escena
limpia para comprobar:
- presupuesto de triángulos <= 5000,
- al menos 19 huesos deformantes + hueso Cabeza con hijo ApoyoMascara por delante del rostro,
- las 6 ranuras exactas de material de Port-Semblant,
- pies apoyados junto a Z = 0.
"""

import os
import sys
import bpy
from mathutils import Vector

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
if DIR_M2 not in sys.path:
    sys.path.insert(0, DIR_M2)

from comun_m2 import (
    CARPETA_FBX_M2,
    RANURAS_MATERIAL,
    limpiar_escena,
    contar_triangulos,
)
NOMBRES_MATERIALES = [r[0] for r in RANURAS_MATERIAL]
import quien_cultiva
import quien_carga
import quien_repinta
import quien_estiba_cajas
import quien_cuida_frigorifico
import habitante_inventario
import amb_canal
import amb_muelle_este
import amb_mesa_origen

MODULOS = [
    ("QuienCultiva", quien_cultiva),
    ("QuienCarga", quien_carga),
    ("QuienRepinta", quien_repinta),
    ("QuienEstibaCajas", quien_estiba_cajas),
    ("QuienCuidaFrigorifico", quien_cuida_frigorifico),
    ("HabitanteInventario", habitante_inventario),
    ("AmbCanal", amb_canal),
    ("AmbMuelleEste", amb_muelle_este),
    ("AmbMesaOrigen", amb_mesa_origen),
]


def verificar_fbx(nombre):
    ruta = os.path.join(CARPETA_FBX_M2, f"{nombre}.fbx")
    if not os.path.isfile(ruta):
        raise RuntimeError(f"Falta el FBX exportado: {ruta}")

    limpiar_escena()
    bpy.ops.import_scene.fbx(filepath=ruta)
    arm = next((o for o in bpy.data.objects if o.type == "ARMATURE"), None)
    malla = next((o for o in bpy.data.objects if o.type == "MESH"), None)
    if arm is None or malla is None:
        raise RuntimeError(f"{nombre}.fbx no contiene pareja Armature + Mesh")

    tris = contar_triangulos(malla)
    if tris > 5000:
        raise RuntimeError(f"{nombre}.fbx supera 5000 triángulos: {tris}")

    huesos = {b.name: b for b in arm.data.bones}
    deformantes = [b for b in arm.data.bones if b.use_deform]
    if len(deformantes) < 19:
        raise RuntimeError(f"{nombre}.fbx tiene pocos huesos deformantes: {len(deformantes)}")
    if "Cabeza" not in huesos or "ApoyoMascara" not in huesos:
        raise RuntimeError(f"{nombre}.fbx carece de Cabeza o ApoyoMascara")
    apoyo = huesos["ApoyoMascara"]
    if apoyo.parent is None or apoyo.parent.name != "Cabeza":
        raise RuntimeError(f"{nombre}.fbx: ApoyoMascara no es hijo directo de Cabeza")
    # El frente del rostro en Blender es -Y; ApoyoMascara debe ir por delante del centro de Cabeza.
    cab_w = arm.matrix_world @ huesos["Cabeza"].head_local
    apoyo_w = arm.matrix_world @ apoyo.head_local
    if apoyo_w.y >= cab_w.y - 0.04:
        raise RuntimeError(f"{nombre}.fbx: ApoyoMascara no está delante del rostro (y={apoyo_w.y:.3f} vs cab={cab_w.y:.3f})")

    mats = [m.name.split(".")[0] for m in malla.data.materials]
    if mats != NOMBRES_MATERIALES:
        raise RuntimeError(f"{nombre}.fbx ranuras de material incorrectas: {mats}")

    zs = [(malla.matrix_world @ v.co).z for v in malla.data.vertices]
    z_min, z_max = min(zs), max(zs)
    if abs(z_min) > 0.06:
        raise RuntimeError(f"{nombre}.fbx pies fuera de suelo: z_min={z_min:.3f}")

    return {
        "nombre": nombre,
        "tris": tris,
        "huesos": len(huesos),
        "deformantes": len(deformantes),
        "z_min": z_min,
        "z_max": z_max,
        "apoyo_adelanto": cab_w.y - apoyo_w.y,
    }


def main():
    resumen = []
    for nombre, mod in MODULOS:
        mod.construir()
        info = verificar_fbx(nombre)
        resumen.append(info)

    print("\n=== VERIFICACIÓN FBX MUNDO 2 ===")
    for r in resumen:
        print(
            f"  OK {r['nombre']:<22} tris={r['tris']:4d}  huesos={r['huesos']:2d} "
            f"(def={r['deformantes']:2d})  altura={r['z_max']:.2f}m  z_min={r['z_min']:+.3f}  "
            f"mascara_adelanto={r['apoyo_adelanto']:.3f}m"
        )
    print(f"[Port-Semblant] Los {len(resumen)} personajes del Mundo 2 superaron la verificación.\n")


if __name__ == "__main__":
    main()
