"""Utilidades compartidas para los nueve habitantes del Mundo 2 (Almacenes del muelle).

Reutiliza sin modificar `Tools/blender/personajes/comun.py`, añade el hueso `ApoyoMascara`
como hijo directo de `Cabeza` (orientado hacia delante en +Z de Unity y +Y arriba) y ofrece
la aplicación exacta de poses compatibles con `EsqueletoPersonaje.cs`.
"""

import math
import os
import sys
import bpy
from mathutils import Matrix, Vector, Quaternion

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
DIR_PERSONAJES = os.path.abspath(os.path.join(DIR_M2, ".."))
RAIZ_PROYECTO = os.path.abspath(os.path.join(DIR_M2, "..", "..", "..", ".."))
CARPETA_FBX_M2 = os.path.join(RAIZ_PROYECTO, "Assets", "PortSemblant", "Personajes", "Mundo2")
CARPETA_CAPTURAS = os.path.join(RAIZ_PROYECTO, "Capturas")

if DIR_PERSONAJES not in sys.path:
    sys.path.insert(0, DIR_PERSONAJES)

from comun import (  # noqa: E402
    ConstructorMalla,
    limpiar_escena,
    crear_armadura_canonica,
    vincular_armadura,
    exportar_fbx as _exportar_fbx_base,
    contar_triangulos,
    RANURAS_MATERIAL,
    MAT_PRENDA,
    MAT_SECUNDARIA,
    MAT_CUERPO,
    MAT_OSCURO,
    MAT_TINTA,
    MAT_OBJETO,
)

# Reflexión exacta entre espacio raíz de Unity (+X der, +Y arriba, +Z frente)
# y espacio raíz de Blender (-X der, -Y frente, +Z arriba).
_MAT_U2B = Matrix((
    (-1.0,  0.0,  0.0),
    ( 0.0,  0.0, -1.0),
    ( 0.0,  1.0,  0.0),
))


def euler_unity_a_matriz_blender(euler_grados):
    """Convierte Quaternion.Euler(ex, ey, ez) de Unity (orden Z, X, Y) a matriz 3x3 en Blender."""
    ex, ey, ez = (math.radians(a) for a in euler_grados)
    cx, sx = math.cos(ex), math.sin(ex)
    cy, sy = math.cos(ey), math.sin(ey)
    cz, sz = math.cos(ez), math.sin(ez)

    rx = Matrix(((1.0, 0.0, 0.0), (0.0, cx, -sx), (0.0, sx, cx)))
    ry = Matrix(((cy, 0.0, sy), (0.0, 1.0, 0.0), (-sy, 0.0, cy)))
    rz = Matrix(((cz, -sz, 0.0), (sz, cz, 0.0), (0.0, 0.0, 1.0)))

    r_unity = ry @ rx @ rz
    return _MAT_U2B @ r_unity @ _MAT_U2B.transposed()


def crear_armadura_mundo2(nombre, medidas, centro_cabeza, radios_cabeza):
    """
    Crea la armadura canónica y añade `ApoyoMascara` como hijo directo de `Cabeza`,
    situado en la frente, delante de la cara y orientado con eje local +Z hacia delante
    y +Y hacia arriba al importar en Unity (idéntico al contrato de ConstruirMascaras.Poner).
    """
    arm_obj, j = crear_armadura_canonica(nombre, medidas)

    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    eb_cab = arm_obj.data.edit_bones["Cabeza"]
    c = Vector(centro_cabeza)
    # Frente de la cara en Blender (-Y), ligeramente por encima del centro craneal (+Z).
    pos_apoyo = Vector((c.x, c.y - radios_cabeza[1] - 0.016, c.z + radios_cabeza[2] * 0.22))
    eb_apoyo = arm_obj.data.edit_bones.new("ApoyoMascara")
    eb_apoyo.head = pos_apoyo
    eb_apoyo.tail = pos_apoyo + Vector((0.0, 0.0, 0.085))
    eb_apoyo.roll = 0.0
    eb_apoyo.parent = eb_cab
    eb_apoyo.use_connect = False
    eb_apoyo.use_deform = False
    bpy.ops.object.mode_set(mode="OBJECT")

    return arm_obj, j


def exportar_personaje_m2(arm_obj, obj_malla, nombre_archivo, limite_triangulos=5000):
    ruta = os.path.join(CARPETA_FBX_M2, f"{nombre_archivo}.fbx")
    return exportar_fbx(arm_obj, obj_malla, ruta, limite_triangulos=limite_triangulos)


def aplicar_pose_armadura(arm_obj, pose, grav_d=0.0, grav_i=0.0):
    """
    Aplica una PoseArticulada (diccionario con las mismas claves y ángulos en espacio raíz
    que GestosMundo2.cs / EsqueletoPersonaje.cs) sobre una armadura de Blender.
    """
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")

    for pb in arm_obj.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = Quaternion((1.0, 0.0, 0.0, 0.0))
        pb.location = Vector((0.0, 0.0, 0.0))
        pb.scale = Vector((1.0, 1.0, 1.0))

    desp = pose.get("DesplazamientoCadera")
    if desp is not None and "Cadera" in arm_obj.pose.bones:
        pb_cad = arm_obj.pose.bones["Cadera"]
        d_blender = _MAT_U2B @ Vector(desp)
        rest_3 = pb_cad.bone.matrix_local.to_3x3()
        pb_cad.location = rest_3.inverted() @ d_blender

    mapa = [
        ("Cadera", "Cadera"),
        ("Columna", "Columna"),
        ("Pecho", "Pecho"),
        ("Cuello", "Cuello"),
        ("Cabeza", "Cabeza"),
        ("Hombro.D", "HombroD"),
        ("Brazo.D", "BrazoD"),
        ("Antebrazo.D", "AntebrazoD"),
        ("Mano.D", "ManoD"),
        ("Hombro.I", "HombroI"),
        ("Brazo.I", "BrazoI"),
        ("Antebrazo.I", "AntebrazoI"),
        ("Mano.I", "ManoI"),
        ("Muslo.D", "MusloD"),
        ("Pierna.D", "PiernaD"),
        ("Pie.D", "PieD"),
        ("Muslo.I", "MusloI"),
        ("Pierna.I", "PiernaI"),
        ("Pie.I", "PieI"),
        ("Pelo", "Pelo"),
        ("Faldilla", "Faldilla"),
        ("Objeto.D", "ObjetoD"),
        ("Objeto.I", "ObjetoI"),
    ]

    for nombre_hueso, clave in mapa:
        euler = pose.get(clave)
        if euler is None or nombre_hueso not in arm_obj.pose.bones:
            continue
        pb = arm_obj.pose.bones[nombre_hueso]
        r_b = euler_unity_a_matriz_blender(euler)
        rest_3 = pb.bone.matrix_local.to_3x3()
        local_delta = rest_3.inverted() @ r_b @ rest_3
        pb.rotation_quaternion = local_delta.to_quaternion()

    bpy.context.view_layer.update()

    # Gravedad en objetos colgantes, idéntica a EsqueletoPersonaje.AplicarObjeto.
    for nombre_hueso, clave, fuerza in (
        ("Objeto.D", "ObjetoD", grav_d),
        ("Objeto.I", "ObjetoI", grav_i),
    ):
        if fuerza <= 0.001 or nombre_hueso not in arm_obj.pose.bones:
            continue
        pb = arm_obj.pose.bones[nombre_hueso]
        euler = pose.get(clave, (0.0, 0.0, 0.0))
        r_b = euler_unity_a_matriz_blender(euler)
        rest_3 = pb.bone.matrix_local.to_3x3()
        objetivo_arm = (r_b @ rest_3).to_quaternion()
        actual_arm = pb.matrix.to_3x3().to_quaternion()
        mezclada_arm = actual_arm.slerp(objetivo_arm, min(1.0, max(0.0, fuerza)))
        # Convertimos de espacio armadura al delta local respecto al padre actual.
        if pb.parent is not None:
            padre_actual = pb.parent.matrix.to_3x3()
            padre_rest = pb.parent.bone.matrix_local.to_3x3()
            rel_rest = padre_rest.inverted() @ rest_3
            nueva_local = rel_rest.inverted() @ padre_actual.inverted() @ mezclada_arm.to_matrix()
            pb.rotation_quaternion = nueva_local.to_quaternion()
        else:
            pb.rotation_quaternion = (rest_3.inverted() @ mezclada_arm.to_matrix()).to_quaternion()

    bpy.context.view_layer.update()
    bpy.ops.object.mode_set(mode="OBJECT")


def apoyar_en_suelo(arm_obj, obj_malla, margen=0.005):
    """Eleva malla y armadura juntas para garantizar que ningún vértice baje de Z = 0."""
    z_min = min((obj_malla.matrix_world @ v.co).z for v in obj_malla.data.vertices)
    if z_min >= margen:
        return
    dz = margen - z_min
    for v in obj_malla.data.vertices:
        v.co.z += dz
    obj_malla.data.update()

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")
    for eb in arm_obj.data.edit_bones:
        eb.head.z += dz
        eb.tail.z += dz
    bpy.ops.object.mode_set(mode="OBJECT")


def exportar_fbx(arm_obj, obj_malla, ruta_fbx, limite_triangulos=5000):
    apoyar_en_suelo(arm_obj, obj_malla, margen=0.006)
    return _exportar_fbx_base(arm_obj, obj_malla, ruta_fbx, limite_triangulos=limite_triangulos)
