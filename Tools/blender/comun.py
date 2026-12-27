"""Utilidades compartidas de Blender para generar los modelos de Port-Semblant.

Convención de ejes:
  Al exportar con axis_forward='Z', axis_up='Y' y bake_space_transform=True,
  un punto (bx, by, bz) de Blender llega a Unity como (bx, bz, by), con escala 1
  y rotación 0. La función u(x, y, z) convierte directamente coordenadas de Unity
  (como las de ConstruirEscenas.cs) a coordenadas de Blender.
"""

import math
import os
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

RAIZ_PROYECTO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CARPETA_MODELOS = os.path.join(RAIZ_PROYECTO, "Assets", "PortSemblant", "Modelos")

# Colores solo para vista previa en Blender; Unity asigna PortSemblant/Grisalla por nombre de ranura.
PALETA_VISTA = {
    "madera": (0.68, 0.56, 0.42, 1.0),
    "madera_oscura": (0.32, 0.24, 0.18, 1.0),
    "hierro": (0.14, 0.15, 0.17, 1.0),
    "tela": (0.62, 0.58, 0.52, 1.0),
    "tela_toldo": (0.52, 0.52, 0.54, 1.0),
    "piedra": (0.52, 0.52, 0.50, 1.0),
    "piedra_clara": (0.72, 0.70, 0.66, 1.0),
    "pescado": (0.48, 0.52, 0.56, 1.0),
    "hielo": (0.88, 0.92, 0.95, 1.0),
    "agua": (0.78, 0.85, 0.90, 1.0),
    "red": (0.40, 0.38, 0.34, 1.0),
    "humo": (0.92, 0.92, 0.92, 1.0),
    "cuerda": (0.56, 0.50, 0.40, 1.0),
    "vidrio": (0.82, 0.84, 0.86, 1.0),
    "ojo": (0.96, 0.96, 0.95, 1.0),
    "pupila": (0.08, 0.08, 0.09, 1.0),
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
    """Obtiene o crea la ranura de material por función."""
    if nombre not in PALETA_VISTA:
        raise ValueError(f"Material funcional no registrado: {nombre}")
    existente = bpy.data.materials.get(nombre)
    if existente is not None:
        return existente
    m = bpy.data.materials.new(name=nombre)
    m.diffuse_color = PALETA_VISTA[nombre]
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


def caja(nombre, centro, tamano, material="madera", subdiv=(1, 1, 1), bisel=0.0, rot_deg=(0.0, 0.0, 0.0)):
    """Caja en coordenadas de Blender (tamano = (dx, dy, dz)) con subdivisiones opcionales y bisel."""
    bm = bmesh.new()
    dx, dy, dz = tamano
    nx, ny, nz = max(1, int(subdiv[0])), max(1, int(subdiv[1])), max(1, int(subdiv[2]))

    # Rejilla de superficie cerrada con subdivisiones limpias en los 3 ejes.
    verts = {}

    def v(ix, iy, iz):
        k = (ix, iy, iz)
        if k not in verts:
            x = -dx * 0.5 + dx * (ix / nx)
            y = -dy * 0.5 + dy * (iy / ny)
            z = -dz * 0.5 + dz * (iz / nz)
            verts[k] = bm.verts.new((x, y, z))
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

    _aplicar_transform_bm(bm, centro, rot_deg)
    return _crear_objeto(nombre, bm, material)


def cilindro(
    nombre,
    base,
    alto,
    radio_inf,
    radio_sup=None,
    lados=10,
    anillos=1,
    material="madera",
    rot_deg=(0.0, 0.0, 0.0),
    tapas=True,
):
    """Cilindro o tronco de cono apoyado en base (coordenadas Blender, crece hacia +Z)."""
    if radio_sup is None:
        radio_sup = radio_inf
    bm = bmesh.new()
    filas = []
    for j in range(anillos + 1):
        t = j / anillos
        r = radio_inf + (radio_sup - radio_inf) * t
        z = alto * t
        anillo = []
        for i in range(lados):
            a = 2.0 * math.pi * i / lados
            anillo.append(bm.verts.new((math.cos(a) * r, math.sin(a) * r, z)))
        filas.append(anillo)

    for j in range(anillos):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((filas[j][i], filas[j][ni], filas[j + 1][ni], filas[j + 1][i]))

    if tapas:
        if radio_inf > 1e-5:
            c_inf = bm.verts.new((0.0, 0.0, 0.0))
            for i in range(lados):
                ni = (i + 1) % lados
                bm.faces.new((c_inf, filas[0][ni], filas[0][i]))
        if radio_sup > 1e-5:
            c_sup = bm.verts.new((0.0, 0.0, alto))
            for i in range(lados):
                ni = (i + 1) % lados
                bm.faces.new((c_sup, filas[-1][i], filas[-1][ni]))

    _aplicar_transform_bm(bm, base, rot_deg)
    return _crear_objeto(nombre, bm, material)


def revolucion(nombre, perfil_rz, centro, lados=12, material="hierro", tapas=True, rot_deg=(0.0, 0.0, 0.0)):
    """Superficie de revolución alrededor de +Z a partir de pares (radio, z)."""
    bm = bmesh.new()
    filas = []
    for r, z in perfil_rz:
        anillo = []
        r_ef = max(r, 1e-4)
        for i in range(lados):
            a = 2.0 * math.pi * i / lados
            anillo.append(bm.verts.new((math.cos(a) * r_ef, math.sin(a) * r_ef, z)))
        filas.append(anillo)

    for j in range(len(filas) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((filas[j][i], filas[j][ni], filas[j + 1][ni], filas[j + 1][i]))

    if tapas:
        c0 = bm.verts.new((0.0, 0.0, perfil_rz[0][1]))
        c1 = bm.verts.new((0.0, 0.0, perfil_rz[-1][1]))
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((c0, filas[0][ni], filas[0][i]))
            bm.faces.new((c1, filas[-1][i], filas[-1][ni]))

    _aplicar_transform_bm(bm, centro, rot_deg)
    return _crear_objeto(nombre, bm, material)


def tubo_curvo(nombre, puntos, radios, lados=8, material="hierro", cerrar=False, tapas=True, escala_ab=(1.0, 1.0)):
    """Barre una sección elíptica a lo largo de una polilínea 3D sin torsión (transporte paralelo)."""
    pts = [Vector(p) for p in puntos]
    n = len(pts)
    if n < 2:
        raise ValueError("tubo_curvo necesita al menos 2 puntos")
    if isinstance(radios, (int, float)):
        rads = [float(radios)] * n
    else:
        rads = [float(r) for r in radios]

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
        if t.length < 1e-6:
            t = Vector((0.0, 0.0, 1.0))
        tangentes.append(t.normalized())

    ref = Vector((0.0, 0.0, 1.0)) if abs(tangentes[0].z) < 0.9 else Vector((1.0, 0.0, 0.0))
    normal = (ref - tangentes[0] * ref.dot(tangentes[0])).normalized()
    binormal = tangentes[0].cross(normal).normalized()

    bm = bmesh.new()
    filas = []
    sa, sb = escala_ab
    for i in range(n):
        if i > 0:
            rot_q = tangentes[i - 1].rotation_difference(tangentes[i])
            normal = (rot_q @ normal).normalized()
            normal = (normal - tangentes[i] * normal.dot(tangentes[i])).normalized()
            binormal = tangentes[i].cross(normal).normalized()
        anillo = []
        r = max(rads[i], 1e-4)
        for k in range(lados):
            a = 2.0 * math.pi * k / lados
            desp = normal * (math.cos(a) * r * sa) + binormal * (math.sin(a) * r * sb)
            anillo.append(bm.verts.new(pts[i] + desp))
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


def lamina_curva(nombre, rejilla, material="tela", grosor=0.03):
    """Construye una lámina sólida de doble cara a partir de una rejilla 2D de puntos 3D."""
    nu = len(rejilla)
    nv = len(rejilla[0])
    pts = [[Vector(p) for p in fila] for fila in rejilla]

    # Calcula normales aproximadas por vértice de la rejilla.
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

    # Cierra los cuatro bordes.
    for i in range(nu - 1):
        bm.faces.new((inf[i][0], inf[i + 1][0], sup[i + 1][0], sup[i][0]))
        bm.faces.new((sup[i][nv - 1], sup[i + 1][nv - 1], inf[i + 1][nv - 1], inf[i][nv - 1]))
    for j in range(nv - 1):
        bm.faces.new((sup[0][j], sup[0][j + 1], inf[0][j + 1], inf[0][j]))
        bm.faces.new((inf[nu - 1][j], inf[nu - 1][j + 1], sup[nu - 1][j + 1], sup[nu - 1][j]))

    return _crear_objeto(nombre, bm, material)


def prisma_perfil(nombre, perfil_2d, largo, eje="Y", centro=(0.0, 0.0, 0.0), material="madera", rot_deg=(0.0, 0.0, 0.0)):
    """Extruye un polígono 2D (lista de pares (a, b)) una longitud dada a lo largo de X, Y o Z."""
    bm = bmesh.new()
    mitad = largo * 0.5

    def pt(a, b, s):
        if eje == "Y":
            return Vector((a, s, b))
        if eje == "X":
            return Vector((s, a, b))
        return Vector((a, b, s))

    cara_a = [bm.verts.new(pt(a, b, -mitad)) for a, b in perfil_2d]
    cara_b = [bm.verts.new(pt(a, b, mitad)) for a, b in perfil_2d]
    n = len(perfil_2d)
    for i in range(n):
        ni = (i + 1) % n
        bm.faces.new((cara_a[i], cara_a[ni], cara_b[ni], cara_b[i]))
    bm.faces.new(list(reversed(cara_a)))
    bm.faces.new(cara_b)

    # Triangula tapas con más de 4 lados para evitar polígonos cóncavos problemáticos.
    tapas_grandes = [f for f in bm.faces if len(f.verts) > 4]
    if tapas_grandes:
        bmesh.ops.triangulate(bm, faces=tapas_grandes)

    _aplicar_transform_bm(bm, centro, rot_deg)
    return _crear_objeto(nombre, bm, material)


def esfera_organica(nombre, centro, radios, seg_u=12, seg_v=8, material="humo", ruido=0.12, semilla=1):
    """Volumen redondeado irregular, útil para humo pintado, bloques tallados o bultos."""
    bm = bmesh.new()
    rx, ry, rz = radios
    anillos = []
    for j in range(1, seg_v):
        phi = math.pi * j / seg_v
        sp = math.sin(phi)
        cp = math.cos(phi)
        fila = []
        for i in range(seg_u):
            th = 2.0 * math.pi * i / seg_u
            nx = sp * math.cos(th)
            ny = sp * math.sin(th)
            nz = cp
            d = 1.0 + ruido * (
                0.55 * math.sin(nx * 3.1 + ny * 2.4 + semilla * 1.7)
                + 0.45 * math.cos(ny * 2.7 - nz * 3.3 + semilla * 2.9)
            )
            fila.append(bm.verts.new((nx * rx * d, ny * ry * d, nz * rz * d)))
        anillos.append(fila)

    p_sup = bm.verts.new((0.0, 0.0, rz * (1.0 + ruido * 0.25 * math.sin(semilla * 2.1))))
    p_inf = bm.verts.new((0.0, 0.0, -rz * (1.0 + ruido * 0.25 * math.cos(semilla * 1.9))))

    for i in range(seg_u):
        ni = (i + 1) % seg_u
        bm.faces.new((p_sup, anillos[0][i], anillos[0][ni]))
        bm.faces.new((p_inf, anillos[-1][ni], anillos[-1][i]))
    for j in range(len(anillos) - 1):
        for i in range(seg_u):
            ni = (i + 1) % seg_u
            bm.faces.new((anillos[j][i], anillos[j + 1][i], anillos[j + 1][ni], anillos[j][ni]))

    _aplicar_transform_bm(bm, centro)
    return _crear_objeto(nombre, bm, material)


def liston(nombre, a, b, ancho, alto=None, material="hierro", subdiv_largo=1):
    """Viga o listón de sección rectangular entre los puntos 3D a y b (en coordenadas Blender)."""
    if alto is None:
        alto = ancho
    pa, pb = Vector(a), Vector(b)
    eje = pb - pa
    largo = eje.length
    if largo < 1e-5:
        raise ValueError(f"liston {nombre}: longitud casi nula")
    d = eje / largo
    ref = Vector((0.0, 0.0, 1.0)) if abs(d.z) < 0.95 else Vector((1.0, 0.0, 0.0))
    lado = ref.cross(d).normalized()
    arriba = d.cross(lado).normalized()

    bm = bmesh.new()
    n = max(1, int(subdiv_largo))
    anillos = []
    hw, hh = ancho * 0.5, alto * 0.5
    esquinas = ((-hw, -hh), (hw, -hh), (hw, hh), (-hw, hh))
    for j in range(n + 1):
        p = pa.lerp(pb, j / n)
        anillo = [bm.verts.new(p + lado * sx + arriba * sy) for sx, sy in esquinas]
        anillos.append(anillo)

    for j in range(n):
        for i in range(4):
            ni = (i + 1) % 4
            bm.faces.new((anillos[j][i], anillos[j][ni], anillos[j + 1][ni], anillos[j + 1][i]))
    bm.faces.new(list(reversed(anillos[0])))
    bm.faces.new(anillos[-1])
    return _crear_objeto(nombre, bm, material)


def mano_de_dibujo(objetos, amplitud=0.014, frecuencia=2.1, semilla=1, proteger_suelo=True, inclinar_xy=(0.0, 0.0), z_suelo=0.0):
    """Aplica un temblor suave e inclinación ligera de mano dibujada sin destruir el apoyo."""
    if not isinstance(objetos, (list, tuple)):
        objetos = [objetos]
    ix, iy = inclinar_xy
    for idx, obj in enumerate(objetos):
        mesh = obj.data
        s = semilla + idx * 0.73
        base_z = z_suelo if z_suelo is not None else min((v.co.z for v in mesh.vertices), default=0.0)
        for v in mesh.vertices:
            x, y, z = v.co.x, v.co.y, v.co.z
            alto = max(0.0, z - base_z)
            peso = min(1.0, alto / 0.12) if proteger_suelo else 1.0
            dx = (
                math.sin(y * frecuencia + z * frecuencia * 0.7 + s * 1.9) * 0.65
                + math.cos(z * frecuencia * 1.3 - x * frecuencia * 0.5 + s * 3.1) * 0.35
            ) * amplitud * peso
            dy = (
                math.cos(x * frecuencia + z * frecuencia * 0.8 + s * 2.3) * 0.65
                + math.sin(z * frecuencia * 1.1 + y * frecuencia * 0.6 + s * 4.1) * 0.35
            ) * amplitud * peso
            dz = (
                math.sin(x * frecuencia * 0.9 - y * frecuencia * 0.8 + s * 2.7)
            ) * amplitud * 0.55 * peso
            v.co.x = x + dx + alto * ix
            v.co.y = y + dy + alto * iy
            v.co.z = z + dz
        mesh.update()


def contar_triangulos(mesh):
    return sum(max(0, len(p.vertices) - 2) for p in mesh.polygons)


def exportar_modelo(
    objetos,
    ruta_relativa,
    max_tris=1500,
    angulo_arista=46.0,
    apoyar_suelo=True,
    centrar_xy=False,
):
    """Une las piezas en una sola malla limpia, valida presupuesto y exporta FBX para Unity."""
    if not isinstance(objetos, (list, tuple)):
        objetos = [objetos]
    objetos = [o for o in objetos if o is not None]
    if not objetos:
        raise ValueError(f"Sin geometría para exportar: {ruta_relativa}")

    bpy.ops.object.select_all(action="DESELECT")
    for o in objetos:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objetos[0]
    if len(objetos) > 1:
        bpy.ops.object.join()

    obj = bpy.context.view_layer.objects.active
    nombre = os.path.splitext(os.path.basename(ruta_relativa))[0]
    obj.name = nombre
    obj.data.name = nombre
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Limpieza geométrica, triangulación de caras > 4 lados y apoyo en el suelo.
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    caras_grandes = [f for f in bm.faces if len(f.verts) > 4]
    if caras_grandes:
        bmesh.ops.triangulate(bm, faces=caras_grandes)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    if bm.verts:
        xs = [v.co.x for v in bm.verts]
        ys = [v.co.y for v in bm.verts]
        zs = [v.co.z for v in bm.verts]
        dx = -0.5 * (min(xs) + max(xs)) if centrar_xy else 0.0
        dy = -0.5 * (min(ys) + max(ys)) if centrar_xy else 0.0
        dz = -min(zs) if apoyar_suelo else 0.0
        if abs(dx) > 1e-6 or abs(dy) > 1e-6 or abs(dz) > 1e-6:
            bmesh.ops.translate(bm, vec=Vector((dx, dy, dz)), verts=bm.verts)

    bm.to_mesh(obj.data)
    bm.free()

    # Suavizado orgánico con corte nítido en aristas estructurales para la pasada de tinta.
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
        raise RuntimeError(f"{ruta_relativa}: malla sin triángulos")
    if tris > max_tris:
        raise RuntimeError(f"{ruta_relativa}: {tris} triángulos supera el presupuesto de {max_tris}")

    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    dim_unity = (max(xs) - min(xs), max(zs) - min(zs), max(ys) - min(ys))

    ruta_abs = os.path.join(CARPETA_MODELOS, ruta_relativa)
    os.makedirs(os.path.dirname(ruta_abs), exist_ok=True)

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
        f"[FBX] {ruta_relativa} | tris: {tris}/{max_tris} | "
        f"dim Unity (X,Y,Z): ({dim_unity[0]:.2f}, {dim_unity[1]:.2f}, {dim_unity[2]:.2f}) m | "
        f"minY: {min(zs):.3f} | mats: {mats}"
    )
    return tris
