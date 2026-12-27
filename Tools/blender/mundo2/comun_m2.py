"""Utilidades compartidas de Blender para los modelos del Mundo 2 (Almacenes del muelle).

Extiende en memoria la paleta de vista de Tools/blender/comun.py sin modificar
archivos comunes y aporta atajos directos en coordenadas de Unity (X, Y arriba, Z frente).
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

CARPETA_MUNDO2 = os.path.dirname(os.path.abspath(__file__))
CARPETA_BLENDER = os.path.dirname(CARPETA_MUNDO2)
if CARPETA_BLENDER not in sys.path:
    sys.path.insert(0, CARPETA_BLENDER)

import comun  # noqa: E402
from comun import (  # noqa: E402
    caja,
    cilindro,
    esfera_organica,
    exportar_modelo,
    lamina_curva,
    limpiar_escena,
    liston,
    mano_de_dibujo,
    mat,
    prisma_perfil,
    revolucion,
    tubo_curvo,
    u,
)

# Ranuras específicas del Mundo 2 (resueltas en ConstruirMundo2.Modelos.cs a PortSemblant/Grisalla).
PALETA_MUNDO2 = {
    "saco": (0.64, 0.56, 0.44, 1.0),
    "saco_acento": (0.56, 0.48, 0.36, 1.0),
    "marca_mano": (0.24, 0.14, 0.12, 1.0),
    "cafe": (0.22, 0.15, 0.10, 1.0),
    "sal": (0.93, 0.93, 0.91, 1.0),
    "melaza": (0.14, 0.10, 0.08, 1.0),
    "tierra_roja": (0.42, 0.22, 0.16, 1.0),
    "pintura": (0.30, 0.32, 0.38, 1.0),
    "cuero": (0.26, 0.20, 0.16, 1.0),
    "laton": (0.68, 0.60, 0.38, 1.0),
}


def registrar_materiales_m2():
    """Registra en memoria las ranuras funcionales del Mundo 2 dentro de comun.PALETA_VISTA."""
    comun.PALETA_VISTA.update(PALETA_MUNDO2)


def malla_bm(nombre, bm, material):
    """Convierte un bmesh en objeto en escena con normales recalculadas y material asignado."""
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def caja_u(nombre, cx, cy, cz, sx, sy, sz, material="madera", subdiv=(1, 1, 1), bisel=0.0, rot_deg=(0.0, 0.0, 0.0)):
    """Caja usando centro y dimensiones en coordenadas de Unity (X, Y arriba, Z frente)."""
    return caja(
        nombre,
        centro=u(cx, cy, cz),
        tamano=(sx, sz, sy),
        material=material,
        subdiv=(subdiv[0], subdiv[2], subdiv[1]),
        bisel=bisel,
        rot_deg=rot_deg,
    )


def liston_u(nombre, a_u, b_u, ancho, alto=None, material="hierro", subdiv_largo=1):
    """Listón o tirante recto entre dos puntos en coordenadas de Unity."""
    return liston(nombre, u(*a_u), u(*b_u), ancho, alto=alto, material=material, subdiv_largo=subdiv_largo)


def mano_cohesiva(objetos, amplitud=0.012, frecuencia=1.5, semilla=1, proteger_suelo=True, inclinar_xy=(0.0, 0.0), z_suelo=0.0):
    """Aplica el pulso manual de dibujo con la misma semilla a todas las piezas para no abrir juntas."""
    for obj in objetos:
        mano_de_dibujo(
            [obj],
            amplitud=amplitud,
            frecuencia=frecuencia,
            semilla=semilla,
            proteger_suelo=proteger_suelo,
            inclinar_xy=inclinar_xy,
            z_suelo=z_suelo,
        )


def rotar_y_unity(obj, pivote_u, ang_deg):
    """Rota una malla alrededor de un pivote en torno al eje vertical (+Y Unity / +Z Blender)."""
    piv = u(*pivote_u)
    m = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(ang_deg), 4, "Z") @ Matrix.Translation(-piv)
    for v in obj.data.vertices:
        v.co = m @ v.co
    obj.data.update()


def rotar_x_unity(obj, pivote_u, ang_deg):
    """Inclina una malla alrededor de un pivote en torno al eje X de Unity."""
    piv = u(*pivote_u)
    m = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(ang_deg), 4, "X") @ Matrix.Translation(-piv)
    for v in obj.data.vertices:
        v.co = m @ v.co
    obj.data.update()


def rotar_z_unity(obj, pivote_u, ang_deg):
    """Inclina una malla alrededor de un pivote en torno al eje Z de Unity (+Y Blender)."""
    piv = u(*pivote_u)
    m = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(ang_deg), 4, "Y") @ Matrix.Translation(-piv)
    for v in obj.data.vertices:
        v.co = m @ v.co
    obj.data.update()


registrar_materiales_m2()

__all__ = [
    "caja",
    "caja_u",
    "cilindro",
    "esfera_organica",
    "exportar_modelo",
    "lamina_curva",
    "limpiar_escena",
    "liston",
    "liston_u",
    "malla_bm",
    "mano_cohesiva",
    "mano_de_dibujo",
    "mat",
    "prisma_perfil",
    "registrar_materiales_m2",
    "revolucion",
    "rotar_x_unity",
    "rotar_y_unity",
    "rotar_z_unity",
    "tubo_curvo",
    "u",
]
