"""Utilidades locales de Blender para los modelos del Mundo 3 (El Pasaje).

Reutiliza Tools/blender/comun.py sin modificarlo, añade ranuras de material
propias de El Pasaje (resueltas por ConstruirMundo3.Modelos.cs a Grisalla)
y utilidades geométricas en coordenadas de Unity (X derecha, Y arriba, Z frente).
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

CARPETA_M3 = os.path.dirname(os.path.abspath(__file__))
CARPETA_BLENDER = os.path.dirname(CARPETA_M3)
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

# Ranuras adicionales propias del Mundo 3 (en memoria, sin tocar comun.py).
MATERIALES_M3 = {
    "laton": (0.74, 0.60, 0.28, 1.0),
    "loza": (0.93, 0.91, 0.87, 1.0),
    "lienzo": (0.78, 0.74, 0.66, 1.0),
    "acento_m3": (0.56, 0.34, 0.36, 1.0),
    "papel_m3": (0.88, 0.85, 0.79, 1.0),
    "reflejo_oscuro": (0.42, 0.44, 0.48, 1.0),
    "reflejo_claro": (0.94, 0.94, 0.92, 1.0),
}
comun.PALETA_VISTA.update(MATERIALES_M3)


def crear_malla(nombre, bm, material):
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def caja_u(nombre, centro_u, tamano_u, material="madera", subdiv=(1, 1, 1), bisel=0.0, rot_deg=(0.0, 0.0, 0.0)):
    """Caja expresada en coordenadas de Unity: tamano_u = (dx, dy_alto, dz_frente)."""
    dx, dy_u, dz_u = tamano_u
    return caja(
        nombre,
        centro=u(*centro_u),
        tamano=(dx, dz_u, dy_u),
        material=material,
        subdiv=subdiv,
        bisel=bisel,
        rot_deg=rot_deg,
    )


def liston_u(nombre, a_u, b_u, ancho, alto=None, material="hierro", subdiv_largo=1):
    """Listón o barra rectangular entre dos puntos en coordenadas de Unity."""
    return liston(nombre, u(*a_u), u(*b_u), ancho, alto=alto, material=material, subdiv_largo=subdiv_largo)


def cilindro_u(nombre, base_u, alto, radio_inf, radio_sup=None, lados=10, anillos=1, material="madera", rot_deg=(0.0, 0.0, 0.0), tapas=True):
    """Cilindro o tronco de cono apoyado en base_u creciendo hacia +Y de Unity."""
    return cilindro(
        nombre,
        base=u(*base_u),
        alto=alto,
        radio_inf=radio_inf,
        radio_sup=radio_sup,
        lados=lados,
        anillos=anillos,
        material=material,
        rot_deg=rot_deg,
        tapas=tapas,
    )


def revolucion_u(nombre, perfil_ry, centro_u, lados=12, material="hierro", tapas=True, rot_deg=(0.0, 0.0, 0.0)):
    """Superficie de revolución alrededor de +Y de Unity a partir de pares (radio, y)."""
    return revolucion(nombre, perfil_ry, centro=u(*centro_u), lados=lados, material=material, tapas=tapas, rot_deg=rot_deg)


def tubo_u(nombre, puntos_u, radios, lados=8, material="hierro", cerrar=False, tapas=True, escala_ab=(1.0, 1.0)):
    """Tubo curvo a partir de puntos en coordenadas de Unity."""
    return tubo_curvo(nombre, [u(*p) for p in puntos_u], radios, lados=lados, material=material, cerrar=cerrar, tapas=tapas, escala_ab=escala_ab)


def cinta_plana(nombre, puntos_2d, ancho_prof, espesor_rad, plano="XY", desp_prof=0.0, cerrar=False, material="hierro", rot_y_deg=0.0):
    """Barre una barra de sección rectangular a lo largo de una curva 2D en Unity."""
    n = len(puntos_2d)
    if n < 2:
        raise ValueError(f"cinta_plana {nombre} necesita al menos 2 puntos")

    tangentes = []
    for i in range(n):
        if cerrar:
            p0, p1 = puntos_2d[(i - 1) % n], puntos_2d[(i + 1) % n]
        elif i == 0:
            p0, p1 = puntos_2d[0], puntos_2d[1]
        elif i == n - 1:
            p0, p1 = puntos_2d[-2], puntos_2d[-1]
        else:
            p0, p1 = puntos_2d[i - 1], puntos_2d[i + 1]
        da, db = p1[0] - p0[0], p1[1] - p0[1]
        largo = math.hypot(da, db)
        if largo < 1e-6:
            da, db, largo = 1.0, 0.0, 1.0
        tangentes.append((da / largo, db / largo))

    hp, hr = ancho_prof * 0.5, espesor_rad * 0.5
    bm = bmesh.new()
    anillos = []
    for (a, b), (ta, tb) in zip(puntos_2d, tangentes):
        na, nb = -tb, ta
        esquinas = (
            (a - na * hr, b - nb * hr, desp_prof - hp),
            (a + na * hr, b + nb * hr, desp_prof - hp),
            (a + na * hr, b + nb * hr, desp_prof + hp),
            (a - na * hr, b - nb * hr, desp_prof + hp),
        )
        if plano == "XY":
            anillos.append([bm.verts.new(u(ca, cb, cp)) for ca, cb, cp in esquinas])
        else:
            anillos.append([bm.verts.new(u(cp, cb, ca)) for ca, cb, cp in esquinas])

    tramos = n if cerrar else n - 1
    for i in range(tramos):
        ni = (i + 1) % n
        for k in range(4):
            nk = (k + 1) % 4
            bm.faces.new((anillos[i][k], anillos[i][nk], anillos[ni][nk], anillos[ni][k]))

    if not cerrar:
        bm.faces.new(list(reversed(anillos[0])))
        bm.faces.new(anillos[-1])

    if abs(rot_y_deg) > 1e-6:
        bmesh.ops.transform(bm, matrix=Matrix.Rotation(math.radians(rot_y_deg), 4, "Z"), verts=bm.verts)

    return crear_malla(nombre, bm, material)


def _suave(a, b, x):
    if b <= a:
        return 1.0 if x >= b else 0.0
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def mano_modular(objetos, amplitud=0.010, frecuencia=1.8, semilla=1, margen=0.14, limites_x=None, limites_y=None, limites_z=None, planos_x=(), planos_y=(), planos_z=()):
    """Aplica temblor de dibujo respetando planos de encaje modular en coordenadas Unity."""
    if not isinstance(objetos, (list, tuple)):
        objetos = [objetos]
    originales = [[v.co.copy() for v in obj.data.vertices] for obj in objetos]
    mano_de_dibujo(objetos, amplitud=amplitud, frecuencia=frecuencia, semilla=semilla, proteger_suelo=True, z_suelo=0.0)
    for obj, coords_orig in zip(objetos, originales):
        mesh = obj.data
        for v, orig in zip(mesh.vertices, coords_orig):
            ux, uy, uz = orig.x, orig.z, orig.y
            peso = 1.0
            for px in planos_x:
                peso = min(peso, _suave(0.0, margen, abs(ux - px)))
            for py in planos_y:
                peso = min(peso, _suave(0.0, margen, abs(uy - py)))
            for pz in planos_z:
                peso = min(peso, _suave(0.0, margen, abs(uz - pz)))
            nuevo = orig.lerp(v.co, peso)
            if limites_x is not None:
                nuevo.x = max(limites_x[0], min(limites_x[1], nuevo.x))
            if limites_y is not None:
                nuevo.z = max(limites_y[0], min(limites_y[1], nuevo.z))
            if limites_z is not None:
                nuevo.y = max(limites_z[0], min(limites_z[1], nuevo.y))
            v.co = nuevo
        mesh.update()


def exportar_modelo_partes(
    grupos,
    ruta_relativa,
    max_tris=2400,
    angulo_arista=46.0,
    apoyar_suelo=True,
):
    """Exporta varios sub-objetos limpios (uno por grupo) en un mismo FBX.

    Útil para arcos, pórticos o conjuntos en L donde una sola caja envolvente
    invadiría el espacio libre del pasillo o los rayos de cámara.
    """
    partes = []
    for nombre_parte, objetos in grupos:
        objs = [o for o in objetos if o is not None]
        if not objs:
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if len(objs) > 1:
            bpy.ops.object.join()
        obj = bpy.context.view_layer.objects.active
        obj.name = nombre_parte
        obj.data.name = nombre_parte
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        partes.append(obj)

    if not partes:
        raise ValueError(f"Sin geometría para exportar: {ruta_relativa}")

    min_z_global = min(
        (v.co.z for o in partes for v in o.data.vertices),
        default=0.0,
    )
    dz = -min_z_global if apoyar_suelo else 0.0

    total_tris = 0
    all_x, all_y, all_z = [], [], []
    mats = []
    for obj in partes:
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        caras_grandes = [f for f in bm.faces if len(f.verts) > 4]
        if caras_grandes:
            bmesh.ops.triangulate(bm, faces=caras_grandes)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if abs(dz) > 1e-6 and bm.verts:
            bmesh.ops.translate(bm, vec=Vector((0.0, 0.0, dz)), verts=bm.verts)
        bm.to_mesh(obj.data)
        bm.free()

        for poly in obj.data.polygons:
            poly.use_smooth = True

        if angulo_arista is not None and angulo_arista < 179.0:
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            mod = obj.modifiers.new(name="AristasTinta", type="EDGE_SPLIT")
            mod.use_edge_angle = True
            mod.split_angle = math.radians(angulo_arista)
            mod.use_edge_sharp = True
            bpy.ops.object.modifier_apply(modifier=mod.name)

        obj.data.update()
        total_tris += comun.contar_triangulos(obj.data)
        for v in obj.data.vertices:
            all_x.append(v.co.x)
            all_y.append(v.co.y)
            all_z.append(v.co.z)
        for m in obj.data.materials:
            if m is not None and m.name not in mats:
                mats.append(m.name)

    if total_tris == 0:
        raise RuntimeError(f"{ruta_relativa}: malla sin triángulos")
    if total_tris > max_tris:
        raise RuntimeError(f"{ruta_relativa}: {total_tris} triángulos supera el presupuesto de {max_tris}")

    dim_unity = (max(all_x) - min(all_x), max(all_z) - min(all_z), max(all_y) - min(all_y))
    ruta_abs = os.path.join(comun.CARPETA_MODELOS, ruta_relativa)
    os.makedirs(os.path.dirname(ruta_abs), exist_ok=True)

    bpy.ops.object.select_all(action="DESELECT")
    for obj in partes:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = partes[0]

    bpy.ops.export_scene.fbx(
        filepath=ruta_abs,
        use_selection=True,
        object_types={"MESH"},
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True,
        bake_space_transform=True,
        axis_forward="Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=False,
    )

    print(
        f"[FBX] {ruta_relativa} ({len(partes)} partes) | tris: {total_tris}/{max_tris} | "
        f"dim Unity (X,Y,Z): ({dim_unity[0]:.2f}, {dim_unity[1]:.2f}, {dim_unity[2]:.2f}) m | "
        f"minY: {min(all_z):.3f} | mats: {mats}"
    )
    return total_tris
