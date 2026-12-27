"""Utilidades de Blender para los modelos propios del Mundo 5 (Barrio Viejo).

Convención de ejes idéntica a Tools/blender/comun.py:
  Al exportar con axis_forward='Z', axis_up='Y' y bake_space_transform=True,
  un punto (bx, by, bz) de Blender llega a Unity como (bx, bz, by), con escala 1
  y rotación 0. La función u(x, y, z) convierte coordenadas Unity (Y arriba, Z frente)
  a coordenadas Blender (Z arriba, Y frente).
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Vector

RAIZ_PROYECTO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
CARPETA_SALIDA = os.path.join(RAIZ_PROYECTO, "Assets", "PortSemblant", "Modelos", "Mundo5")

# Ranuras funcionales propias de Barrio Viejo; ConstruirMundo5 las asigna a materiales PortSemblant/Grisalla.
PALETA_VISTA_M5 = {
    "estuco_fachada": (0.64, 0.60, 0.54, 1.0),
    "estuco_noche": (0.44, 0.44, 0.46, 1.0),
    "piedra_calle": (0.38, 0.38, 0.39, 1.0),
    "piedra_clara": (0.68, 0.66, 0.62, 1.0),
    "teja": (0.28, 0.24, 0.22, 1.0),
    "ladrillo_fresco": (0.58, 0.44, 0.38, 1.0),
    "madera": (0.62, 0.52, 0.40, 1.0),
    "madera_oscura": (0.30, 0.24, 0.19, 1.0),
    "hierro": (0.14, 0.14, 0.16, 1.0),
    "tela": (0.72, 0.70, 0.66, 1.0),
    "tela_fiesta": (0.66, 0.56, 0.54, 1.0),
    "cuerda": (0.52, 0.46, 0.38, 1.0),
    "luz_fiesta": (0.98, 0.94, 0.78, 1.0),
    "follaje": (0.34, 0.38, 0.34, 1.0),
    "ceramica": (0.80, 0.76, 0.70, 1.0),
}


def u(x, y, z):
    """Convierte un punto (x, y, z) de Unity (Y arriba, Z frente) a Blender (Z arriba, Y frente)."""
    return Vector((x, z, y))


def limpiar_escena():
    """Deja la escena vacía y purga mallas y materiales huérfanos."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for m in list(bpy.data.meshes):
        bpy.data.meshes.remove(m)
    for mat_item in list(bpy.data.materials):
        bpy.data.materials.remove(mat_item)


def mat(nombre):
    """Obtiene o crea la ranura de material por función para Barrio Viejo."""
    if nombre not in PALETA_VISTA_M5:
        raise ValueError(f"Material funcional de Mundo 5 no registrado: {nombre}")
    existente = bpy.data.materials.get(nombre)
    if existente is not None:
        return existente
    m = bpy.data.materials.new(name=nombre)
    m.diffuse_color = PALETA_VISTA_M5[nombre]
    return m


def _crear_objeto(nombre, bm, material):
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def _aplicar_transform_bm(bm, centro, rot_deg=(0.0, 0.0, 0.0)):
    if any(abs(a) > 1e-6 for a in rot_deg):
        m_rot = Euler([math.radians(a) for a in rot_deg], "XYZ").to_matrix().to_4x4()
        bmesh.ops.transform(bm, matrix=m_rot, verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(centro), verts=bm.verts)


def caja_u(nombre, cx, cy, cz, sx, sy, sz, material="estuco_fachada", subdiv=(1, 1, 1), bisel=0.0, rot_u=(0.0, 0.0, 0.0)):
    """Caja definida directamente en coordenadas Unity (centro y tamaño X,Y,Z; rot_u en grados Unity X,Y,Z)."""
    # En Blender: (bx, by, bz) = (ux, uz, uy).
    bm = bmesh.new()
    dx, dy, dz = sx, sz, sy
    nx, ny, nz = max(1, int(subdiv[0])), max(1, int(subdiv[2])), max(1, int(subdiv[1]))
    verts = {}

    def v(ix, iy, iz):
        k = (ix, iy, iz)
        if k not in verts:
            verts[k] = bm.verts.new((
                -dx * 0.5 + dx * (ix / nx),
                -dy * 0.5 + dy * (iy / ny),
                -dz * 0.5 + dz * (iz / nz),
            ))
        return verts[k]

    for ix in range(nx):
        for iy in range(ny):
            bm.faces.new((v(ix, iy, nz), v(ix + 1, iy, nz), v(ix + 1, iy + 1, nz), v(ix, iy + 1, nz)))
            bm.faces.new((v(ix, iy, 0), v(ix, iy + 1, 0), v(ix + 1, iy + 1, 0), v(ix + 1, iy, 0)))
    for ix in range(nx):
        for iz in range(nz):
            bm.faces.new((v(ix, 0, iz), v(ix + 1, 0, iz), v(ix + 1, 0, iz + 1), v(ix, 0, iz + 1)))
            bm.faces.new((v(ix, ny, iz), v(ix, ny, iz + 1), v(ix + 1, ny, iz + 1), v(ix + 1, ny, iz)))
    for iy in range(ny):
        for iz in range(nz):
            bm.faces.new((v(0, iy, iz), v(0, iy, iz + 1), v(0, iy + 1, iz + 1), v(0, iy + 1, iz)))
            bm.faces.new((v(nx, iy, iz), v(nx, iy + 1, iz), v(nx, iy + 1, iz + 1), v(nx, iy, iz + 1)))

    if bisel > 0.0:
        bmesh.ops.bevel(
            bm,
            geom=list(bm.edges),
            offset=min(bisel, min(dx, dy, dz) * 0.25),
            segments=1,
            affect="EDGES",
            clamp_overlap=True,
        )

    rx, ry, rz = rot_u
    # u(x,y,z) = (x,z,y) invierte la orientación de mano izquierda (Unity) a mano derecha (Blender).
    rot_b = (-rx, -rz, -ry)
    _aplicar_transform_bm(bm, u(cx, cy, cz), rot_b)
    return _crear_objeto(nombre, bm, material)


def cilindro_u(nombre, x, y_base, z, alto, radio_inf, radio_sup=None, lados=10, anillos=1, material="madera", rot_b=(0.0, 0.0, 0.0), tapas=True):
    """Cilindro o tronco de cono apoyado en y_base (Unity) creciendo hacia +Y (Unity) / +Z (Blender)."""
    if radio_sup is None:
        radio_sup = radio_inf
    bm = bmesh.new()
    filas = []
    for j in range(anillos + 1):
        t = j / anillos
        r = radio_inf + (radio_sup - radio_inf) * t
        z_local = alto * t
        anillo = [
            bm.verts.new((math.cos(2.0 * math.pi * i / lados) * r, math.sin(2.0 * math.pi * i / lados) * r, z_local))
            for i in range(lados)
        ]
        filas.append(anillo)

    for j in range(anillos):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((filas[j][i], filas[j][ni], filas[j + 1][ni], filas[j + 1][i]))

    if tapas:
        if radio_inf > 1e-5:
            c0 = bm.verts.new((0.0, 0.0, 0.0))
            for i in range(lados):
                ni = (i + 1) % lados
                bm.faces.new((c0, filas[0][ni], filas[0][i]))
        if radio_sup > 1e-5:
            c1 = bm.verts.new((0.0, 0.0, alto))
            for i in range(lados):
                ni = (i + 1) % lados
                bm.faces.new((c1, filas[-1][i], filas[-1][ni]))

    _aplicar_transform_bm(bm, u(x, y_base, z), rot_b)
    return _crear_objeto(nombre, bm, material)


def revolucion_u(nombre, perfil_ry, x, y_base, z, lados=10, material="ceramica", tapas=True):
    """Superficie de revolución alrededor del eje vertical Y (Unity) a partir de pares (radio, y)."""
    bm = bmesh.new()
    filas = []
    for r, y_loc in perfil_ry:
        r_ef = max(r, 1e-4)
        anillo = [
            bm.verts.new((math.cos(2.0 * math.pi * i / lados) * r_ef, math.sin(2.0 * math.pi * i / lados) * r_ef, y_loc))
            for i in range(lados)
        ]
        filas.append(anillo)

    for j in range(len(filas) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((filas[j][i], filas[j][ni], filas[j + 1][ni], filas[j + 1][i]))

    if tapas:
        c0 = bm.verts.new((0.0, 0.0, perfil_ry[0][1]))
        c1 = bm.verts.new((0.0, 0.0, perfil_ry[-1][1]))
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((c0, filas[0][ni], filas[0][i]))
            bm.faces.new((c1, filas[-1][i], filas[-1][ni]))

    _aplicar_transform_bm(bm, u(x, y_base, z))
    return _crear_objeto(nombre, bm, material)


def liston_u(nombre, pa_u, pb_u, ancho, alto=None, material="madera_oscura", subdiv_largo=1):
    """Viga o puntal rectangular entre dos puntos dados en coordenadas Unity."""
    if alto is None:
        alto = ancho
    pa, pb = u(*pa_u), u(*pb_u)
    eje = pb - pa
    largo = eje.length
    if largo < 1e-5:
        raise ValueError(f"liston_u {nombre}: longitud casi nula")
    d = eje / largo
    ref = Vector((0.0, 0.0, 1.0)) if abs(d.z) < 0.95 else Vector((1.0, 0.0, 0.0))
    lado = ref.cross(d).normalized()
    arriba = d.cross(lado).normalized()

    bm = bmesh.new()
    n = max(1, int(subdiv_largo))
    hw, hh = ancho * 0.5, alto * 0.5
    esquinas = ((-hw, -hh), (hw, -hh), (hw, hh), (-hw, hh))
    anillos = [
        [bm.verts.new(pa.lerp(pb, j / n) + lado * sx + arriba * sy) for sx, sy in esquinas]
        for j in range(n + 1)
    ]

    for j in range(n):
        for i in range(4):
            ni = (i + 1) % 4
            bm.faces.new((anillos[j][i], anillos[j][ni], anillos[j + 1][ni], anillos[j + 1][i]))
    bm.faces.new(list(reversed(anillos[0])))
    bm.faces.new(anillos[-1])
    return _crear_objeto(nombre, bm, material)


def tubo_u(nombre, puntos_u, radios, lados=6, material="hierro", cerrar=False, tapas=True):
    """Tubo orgánico a lo largo de una lista de puntos en coordenadas Unity."""
    pts = [u(*p) for p in puntos_u]
    n = len(pts)
    rads = [float(radios)] * n if isinstance(radios, (int, float)) else [float(r) for r in radios]

    tangentes = []
    for i in range(n):
        if cerrar:
            t = pts[(i + 1) % n] - pts[(i - 1) % n]
        elif i == 0:
            t = pts[1] - pts[0]
        elif i == n - 1:
            t = pts[-1] - pts[-2]
        else:
            t = pts[i + 1] - pts[i - 1]
        tangentes.append(t.normalized() if t.length > 1e-6 else Vector((0.0, 0.0, 1.0)))

    ref = Vector((0.0, 0.0, 1.0)) if abs(tangentes[0].z) < 0.9 else Vector((1.0, 0.0, 0.0))
    normal = (ref - tangentes[0] * ref.dot(tangentes[0])).normalized()
    binormal = tangentes[0].cross(normal).normalized()

    bm = bmesh.new()
    filas = []
    for i in range(n):
        if i > 0:
            rot_q = tangentes[i - 1].rotation_difference(tangentes[i])
            normal = (rot_q @ normal).normalized()
            normal = (normal - tangentes[i] * normal.dot(tangentes[i])).normalized()
            binormal = tangentes[i].cross(normal).normalized()
        r = max(rads[i], 1e-4)
        anillo = [
            bm.verts.new(pts[i] + normal * (math.cos(2.0 * math.pi * k / lados) * r) + binormal * (math.sin(2.0 * math.pi * k / lados) * r))
            for k in range(lados)
        ]
        filas.append(anillo)

    tramos = n if cerrar else n - 1
    for i in range(tramos):
        ni = (i + 1) % n
        for k in range(lados):
            nk = (k + 1) % lados
            bm.faces.new((filas[i][k], filas[i][nk], filas[ni][nk], filas[ni][k]))

    if tapas and not cerrar:
        c0 = bm.verts.new(pts[0])
        c1 = bm.verts.new(pts[-1])
        for k in range(lados):
            nk = (k + 1) % lados
            bm.faces.new((c0, filas[0][nk], filas[0][k]))
            bm.faces.new((c1, filas[-1][k], filas[-1][nk]))

    return _crear_objeto(nombre, bm, material)


def lamina_u(nombre, rejilla_u, material="tela", grosor=0.025):
    """Lámina sólida de doble cara a partir de una rejilla 2D de puntos Unity."""
    pts = [[u(*p) for p in fila] for fila in rejilla_u]
    nu, nv = len(pts), len(pts[0])
    normales = [[Vector((0.0, 0.0, 1.0)) for _ in range(nv)] for _ in range(nu)]
    for i in range(nu):
        for j in range(nv):
            du = pts[min(i + 1, nu - 1)][j] - pts[max(i - 1, 0)][j]
            dv = pts[i][min(j + 1, nv - 1)] - pts[i][max(j - 1, 0)]
            n = du.cross(dv)
            normales[i][j] = n.normalized() if n.length > 1e-6 else Vector((0.0, 0.0, 1.0))

    bm = bmesh.new()
    sup = [[bm.verts.new(pts[i][j] + normales[i][j] * (grosor * 0.5)) for j in range(nv)] for i in range(nu)]
    inf = [[bm.verts.new(pts[i][j] - normales[i][j] * (grosor * 0.5)) for j in range(nv)] for i in range(nu)]

    for i in range(nu - 1):
        for j in range(nv - 1):
            bm.faces.new((sup[i][j], sup[i + 1][j], sup[i + 1][j + 1], sup[i][j + 1]))
            bm.faces.new((inf[i][j], inf[i][j + 1], inf[i + 1][j + 1], inf[i + 1][j]))
    for i in range(nu - 1):
        bm.faces.new((inf[i][0], inf[i + 1][0], sup[i + 1][0], sup[i][0]))
        bm.faces.new((sup[i][nv - 1], sup[i + 1][nv - 1], inf[i + 1][nv - 1], inf[i][nv - 1]))
    for j in range(nv - 1):
        bm.faces.new((sup[0][j], sup[0][j + 1], inf[0][j + 1], inf[0][j]))
        bm.faces.new((inf[nu - 1][j], inf[nu - 1][j + 1], sup[nu - 1][j + 1], sup[nu - 1][j]))

    return _crear_objeto(nombre, bm, material)


def prisma_u(nombre, perfil_xy, fondo_z, cx, cy, cz, material="estuco_fachada"):
    """Extruye un polígono 2D (x, y en Unity) un grosor fondo_z a lo largo de Z (Unity)."""
    bm = bmesh.new()
    hz = fondo_z * 0.5
    cara_a = [bm.verts.new(u(px, py, -hz)) for px, py in perfil_xy]
    cara_b = [bm.verts.new(u(px, py, +hz)) for px, py in perfil_xy]
    n = len(perfil_xy)
    for i in range(n):
        ni = (i + 1) % n
        bm.faces.new((cara_a[i], cara_a[ni], cara_b[ni], cara_b[i]))
    bm.faces.new(list(reversed(cara_a)))
    bm.faces.new(cara_b)

    tapas = [f for f in bm.faces if len(f.verts) > 4]
    if tapas:
        bmesh.ops.triangulate(bm, faces=tapas)

    _aplicar_transform_bm(bm, u(cx, cy, cz))
    return _crear_objeto(nombre, bm, material)


def esfera_u(nombre, cx, cy, cz, rx, ry, rz, seg_u=10, seg_v=7, material="luz_fiesta", ruido=0.08, semilla=1):
    """Volumen redondeado ligeramente irregular en coordenadas Unity."""
    bm = bmesh.new()
    anillos = []
    for j in range(1, seg_v):
        phi = math.pi * j / seg_v
        sp, cp = math.sin(phi), math.cos(phi)
        fila = []
        for i in range(seg_u):
            th = 2.0 * math.pi * i / seg_u
            nx, ny, nz = sp * math.cos(th), cp, sp * math.sin(th)
            d = 1.0 + ruido * (
                0.55 * math.sin(nx * 3.1 + nz * 2.4 + semilla * 1.7)
                + 0.45 * math.cos(ny * 2.7 - nx * 3.3 + semilla * 2.9)
            )
            fila.append(bm.verts.new(u(nx * rx * d, ny * ry * d, nz * rz * d)))
        anillos.append(fila)

    p_sup = bm.verts.new(u(0.0, ry * (1.0 + ruido * 0.2), 0.0))
    p_inf = bm.verts.new(u(0.0, -ry * (1.0 + ruido * 0.2), 0.0))
    for i in range(seg_u):
        ni = (i + 1) % seg_u
        bm.faces.new((p_sup, anillos[0][i], anillos[0][ni]))
        bm.faces.new((p_inf, anillos[-1][ni], anillos[-1][i]))
    for j in range(len(anillos) - 1):
        for i in range(seg_u):
            ni = (i + 1) % seg_u
            bm.faces.new((anillos[j][i], anillos[j + 1][i], anillos[j + 1][ni], anillos[j][ni]))

    _aplicar_transform_bm(bm, u(cx, cy, cz))
    return _crear_objeto(nombre, bm, material)


def mano_de_dibujo(objetos, amplitud=0.016, frecuencia=1.9, semilla=1, proteger_suelo=True, inclinar_xz=(0.0, 0.0)):
    """Aplica temblor pictórico y ligero desplome a mano, conservando firme el apoyo en y=0."""
    if not isinstance(objetos, (list, tuple)):
        objetos = [objetos]
    ix, iz = inclinar_xz
    for idx, obj in enumerate(objetos):
        if obj is None:
            continue
        mesh = obj.data
        s = semilla + idx * 0.81
        for v in mesh.vertices:
            bx, by, bz = v.co.x, v.co.y, v.co.z  # bz es Y en Unity
            alto = max(0.0, bz)
            peso = min(1.0, alto / 0.14) if proteger_suelo else 1.0
            dx = (
                math.sin(by * frecuencia + bz * frecuencia * 0.7 + s * 1.9) * 0.65
                + math.cos(bz * frecuencia * 1.3 - bx * frecuencia * 0.5 + s * 3.1) * 0.35
            ) * amplitud * peso
            dy = (
                math.cos(bx * frecuencia + bz * frecuencia * 0.8 + s * 2.3) * 0.65
                + math.sin(bz * frecuencia * 1.1 + by * frecuencia * 0.6 + s * 4.1) * 0.35
            ) * amplitud * peso
            dz = math.sin(bx * frecuencia * 0.9 - by * frecuencia * 0.8 + s * 2.7) * amplitud * 0.5 * peso
            v.co.x = bx + dx + alto * ix
            v.co.y = by + dy + alto * iz
            v.co.z = bz + dz
        mesh.update()


def contar_triangulos(mesh):
    return sum(max(0, len(p.vertices) - 2) for p in mesh.polygons)


def exportar_m5(objetos, nombre_archivo, max_tris=1500, angulo_arista=46.0, apoyar_suelo=True):
    """Une piezas en una malla limpia con normales y presupuesto verificado, y exporta FBX a Modelos/Mundo5/."""
    objetos = [o for o in (objetos if isinstance(objetos, (list, tuple)) else [objetos]) if o is not None]
    if not objetos:
        raise ValueError(f"Sin geometría para exportar: {nombre_archivo}")

    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    if len(objetos) > 1:
        bpy.ops.object.join()

    obj = bpy.context.view_layer.objects.active
    nombre = os.path.splitext(nombre_archivo)[0]
    obj.name = nombre
    obj.data.name = nombre
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    caras_grandes = [f for f in bm.faces if len(f.verts) > 4]
    if caras_grandes:
        bmesh.ops.triangulate(bm, faces=caras_grandes)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    if bm.verts and apoyar_suelo:
        min_z = min(v.co.z for v in bm.verts)
        if abs(min_z) > 1e-6:
            bmesh.ops.translate(bm, vec=Vector((0.0, 0.0, -min_z)), verts=bm.verts)

    bm.to_mesh(obj.data)
    bm.free()

    for poly in obj.data.polygons:
        poly.use_smooth = True

    if angulo_arista is not None and angulo_arista < 179.0:
        mod = obj.modifiers.new(name="AristasTinta", type="EDGE_SPLIT")
        mod.use_edge_angle = True
        mod.split_angle = math.radians(angulo_arista)
        mod.use_edge_sharp = True
        bpy.ops.object.modifier_apply(modifier=mod.name)

    obj.data.update()
    tris = contar_triangulos(obj.data)
    if tris == 0:
        raise RuntimeError(f"{nombre_archivo}: malla sin triángulos")
    if tris > max_tris:
        raise RuntimeError(f"{nombre_archivo}: {tris} triángulos supera el límite de {max_tris}")

    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    dim_unity = (max(xs) - min(xs), max(zs) - min(zs), max(ys) - min(ys))

    os.makedirs(CARPETA_SALIDA, exist_ok=True)
    ruta_abs = os.path.join(CARPETA_SALIDA, nombre_archivo)

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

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

    mats = [m.name for m in obj.data.materials if m is not None]
    print(
        f"[FBX M5] {nombre_archivo} | tris: {tris}/{max_tris} | "
        f"dim Unity (X,Y,Z): ({dim_unity[0]:.2f}, {dim_unity[1]:.2f}, {dim_unity[2]:.2f}) m | "
        f"minY: {min(zs):.3f} | mats: {mats}"
    )
    return tris
