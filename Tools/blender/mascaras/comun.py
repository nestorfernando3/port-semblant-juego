"""Utilidades compartidas para generar y exportar las seis máscaras en FBX.

Convención de coordenadas en Blender (antes de exportar a Unity con axis_forward='-Z', axis_up='Y'):
- Origen (0, 0, 0): punto interior donde la máscara se apoya en el rostro/frente de la cabeza.
- -Y: frente de la máscara (mira hacia fuera; en Unity queda en +Z).
- +Z: arriba (en Unity queda en +Y).
- +X: derecha vista desde el frente (en Unity queda en -X, también derecha vista desde +Z).
"""

import math
import os
import bpy
import bmesh
from mathutils import Matrix, Vector

LIMITE_TRIANGULOS = 1500
ALTURA_MINIMA = 0.30
ALTURA_MAXIMA = 0.60

RAIZ_PROYECTO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CARPETA_SALIDA = os.path.join(RAIZ_PROYECTO, "Assets", "PortSemblant", "Mascaras")


def limpiar_escena():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def contar_triangulos(bm):
    return sum(max(0, len(f.verts) - 2) for f in bm.faces)


def crear_objeto(nombre, bm, origen=None, suave=False):
    """Convierte un bmesh en objeto de escena con su propio origen en el centroide.

    Cada parte lleva su propio origen para que PasadaDeTinta trace costura de tinta entre piezas
    y Grisalla varie ligeramente la mancha por objeto, manteniendo el origen global de la máscara en (0, 0, 0).
    """
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)

    if origen is None:
        if len(bm.verts) > 0:
            origen = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
        else:
            origen = Vector()
    else:
        origen = Vector(origen)

    for v in bm.verts:
        v.co -= origen

    malla = bpy.data.meshes.new(nombre)
    bm.to_mesh(malla)
    bm.free()

    for poly in malla.polygons:
        poly.use_smooth = suave
    malla.update()

    obj = bpy.data.objects.new(nombre, malla)
    obj.location = origen
    bpy.context.collection.objects.link(obj)
    return obj


def extrudir_poligono_xz(puntos_xz, y_frente, espesor, curvar_radio=0.0, rotacion=None, traslacion=None):
    """Crea una placa sólida en el plano XZ (frente en y_frente, espesor hacia +Y)."""
    bm = bmesh.new()
    n = len(puntos_xz)
    frente = [bm.verts.new((x, y_frente, z)) for (x, z) in puntos_xz]
    atras = [bm.verts.new((x, y_frente + espesor, z)) for (x, z) in puntos_xz]

    bm.faces.new(frente)
    bm.faces.new(list(reversed(atras)))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((frente[i], frente[j], atras[j], atras[i]))

    if curvar_radio > 0.0:
        for v in bm.verts:
            ang = v.co.x / curvar_radio
            r = curvar_radio - v.co.y
            v.co.x = math.sin(ang) * r
            v.co.y = curvar_radio - math.cos(ang) * r

    if rotacion is not None:
        bmesh.ops.rotate(bm, verts=bm.verts, matrix=rotacion)
    if traslacion is not None:
        bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(traslacion))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def cinta_recorrido(puntos, perfiles, cerrado=False):
    """Barre una sección poligonal a lo largo de una lista de puntos 3D.

    perfiles: lista de listas de tuplas (ancho_u, grosor_v) o función (i, t) que devuelve una lista de (u, v).
    """
    bm = bmesh.new()
    m = len(puntos)
    pts = [Vector(p) for p in puntos]
    anillos = []

    for i, p in enumerate(pts):
        t = i / max(1, m - 1)
        if cerrado:
            tang = (pts[(i + 1) % m] - pts[(i - 1) % m]).normalized()
        elif i == 0:
            tang = (pts[1] - pts[0]).normalized()
        elif i == m - 1:
            tang = (pts[-1] - pts[-2]).normalized()
        else:
            tang = (pts[i + 1] - pts[i - 1]).normalized()

        ref = Vector((0.0, 1.0, 0.0))
        if abs(tang.dot(ref)) > 0.92:
            ref = Vector((1.0, 0.0, 0.0))
        eje_u = tang.cross(ref).normalized()
        eje_v = eje_u.cross(tang).normalized()

        sec = perfiles(i, t) if callable(perfiles) else perfiles
        anillo = [bm.verts.new(p + eje_u * u + eje_v * v) for (u, v) in sec]
        anillos.append(anillo)

    lados = len(anillos[0])
    total = m if cerrado else m - 1
    for i in range(total):
        a = anillos[i]
        b = anillos[(i + 1) % m]
        for k in range(lados):
            k2 = (k + 1) % lados
            bm.faces.new((a[k], a[k2], b[k2], b[k]))

    if not cerrado:
        bm.faces.new(list(reversed(anillos[0])))
        bm.faces.new(anillos[-1])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def placa_con_hueco(exterior_xz, hueco_xz, y_frente, espesor, curvar_radio=0.0):
    """Construye una placa gruesa con un hueco pasante limpio (sin booleanos frágiles)."""
    assert len(exterior_xz) == len(hueco_xz), "Exterior y hueco deben tener igual cantidad de vértices"
    bm = bmesh.new()
    n = len(exterior_xz)

    ext_f = [bm.verts.new((x, y_frente, z)) for (x, z) in exterior_xz]
    ext_a = [bm.verts.new((x, y_frente + espesor, z)) for (x, z) in exterior_xz]
    int_f = [bm.verts.new((x, y_frente, z)) for (x, z) in hueco_xz]
    int_a = [bm.verts.new((x, y_frente + espesor, z)) for (x, z) in hueco_xz]

    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((ext_f[i], ext_f[j], int_f[j], int_f[i]))
        bm.faces.new((int_a[i], int_a[j], ext_a[j], ext_a[i]))
        bm.faces.new((ext_f[i], ext_a[i], ext_a[j], ext_f[j]))
        bm.faces.new((int_f[j], int_a[j], int_a[i], int_f[i]))

    if curvar_radio > 0.0:
        for v in bm.verts:
            ang = v.co.x / curvar_radio
            r = curvar_radio - v.co.y
            v.co.x = math.sin(ang) * r
            v.co.y = curvar_radio - math.cos(ang) * r

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def medidas_objetos(objetos):
    mins = Vector((1e9, 1e9, 1e9))
    maxs = Vector((-1e9, -1e9, -1e9))
    tris = 0
    for obj in objetos:
        tris += sum(len(p.vertices) - 2 for p in obj.data.polygons)
        for v in obj.data.vertices:
            w = obj.matrix_world @ v.co
            mins.x = min(mins.x, w.x)
            mins.y = min(mins.y, w.y)
            mins.z = min(mins.z, w.z)
            maxs.x = max(maxs.x, w.x)
            maxs.y = max(maxs.y, w.y)
            maxs.z = max(maxs.z, w.z)
    return tris, mins, maxs


def verificar_y_exportar(nombre_fbx, objetos):
    """Comprueba partes, triángulos y altura real antes de escribir el FBX en Assets/PortSemblant/Mascaras/."""
    assert len(objetos) >= 2, f"{nombre_fbx}: necesita partes separadas (tiene {len(objetos)})"
    bpy.context.view_layer.update()
    tris, mins, maxs = medidas_objetos(objetos)
    tam = maxs - mins

    assert tris <= LIMITE_TRIANGULOS, f"{nombre_fbx}: {tris} triángulos supera el límite de {LIMITE_TRIANGULOS}"
    assert ALTURA_MINIMA <= tam.z <= ALTURA_MAXIMA, (
        f"{nombre_fbx}: altura {tam.z:.3f} m fuera del rango [{ALTURA_MINIMA}, {ALTURA_MAXIMA}]"
    )

    os.makedirs(CARPETA_SALIDA, exist_ok=True)
    ruta = os.path.join(CARPETA_SALIDA, f"{nombre_fbx}.fbx")

    bpy.ops.object.select_all(action='DESELECT')
    for obj in objetos:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]

    bpy.ops.export_scene.fbx(
        filepath=ruta,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        use_space_transform=True,
        bake_space_transform=True,
        axis_forward='-Z',
        axis_up='Y',
        object_types={'MESH'},
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        bake_anim=False,
    )

    print(
        f"[OK] {nombre_fbx}.fbx | partes={len(objetos)} | tris={tris} | "
        f"ancho={tam.x:.3f}m alto={tam.z:.3f}m fondo={tam.y:.3f}m | "
        f"z=[{mins.z:+.3f}, {maxs.z:+.3f}]"
    )
    return ruta, tris, tam
