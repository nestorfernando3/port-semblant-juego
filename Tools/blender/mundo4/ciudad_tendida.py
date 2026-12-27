"""Modelos Blender de la ciudad tendida vista desde el Balcón (Mundo 4: Ciudad Alta).

Referencias artísticas:
  - Referencias/dibujos/ig-cuerpo-y-noche.png y ig-paisaje-cuerpo.png.
  - Encargo 26b-4: desde el balcón se ve todo el juego sobre la ciudad tendida:
    el muelle, la nave del Mercado, los Almacenes, la galería del Pasaje, Ciudad Alta
    y Barrio Viejo, colinas con cientos de casas (instanciadas en GPU con pocas mallas)
    y sus calles.

Exporta en Assets/PortSemblant/Modelos/Mundo4/:
  - ciudad_cuerpo_tendido.fbx (Península orgánica como cuerpo tendido + trazado de calles)
  - mini_casa_ciudad.fbx      (Casa miniatura de ~68 tris para instanciar cientos de veces)
  - mini_mercado_muelle.fbx   (Mundo 1: muelle alargado, barcos y nave abovedada del Mercado)
  - mini_almacenes_puerto.fbx (Mundo 2: almacenes portuarios, muelle de carga y grúas)
  - mini_galeria_pasaje.fbx   (Mundo 3: galería acristalada del Pasaje y arcada en pendiente)
  - mini_barrio_viejo.fbx     (Mundo 5: núcleo escalonado de Barrio Viejo y torre de faroles)
"""

import math
import os
import sys

import bmesh
import bpy

RAIZ_BLENDER = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
if RAIZ_BLENDER not in sys.path:
    sys.path.insert(0, RAIZ_BLENDER)

from comun import (  # noqa: E402
    caja,
    cilindro,
    exportar_modelo,
    limpiar_escena,
    liston,
    mat,
    prisma_perfil,
    revolucion,
    tubo_curvo,
    u,
)


def _caja_u(nombre, centro_u, tamano_u, material="piedra", rot_deg=(0.0, 0.0, 0.0)):
    dx, dy_u, dz_u = tamano_u
    return caja(nombre, centro=u(*centro_u), tamano=(dx, dz_u, dy_u), material=material, rot_deg=rot_deg)


def _liston_u(nombre, a_u, b_u, ancho, alto=None, material="hierro"):
    return liston(nombre, u(*a_u), u(*b_u), ancho, alto=alto, material=material)


def _gauss(x, y, cx, cy, rx, ry):
    dx = (x - cx) / rx
    dy = (y - cy) / ry
    return math.exp(-(dx * dx + dy * dy))


def _dist_seg(px, pz, ax, az, bx, bz):
    vx, vz = bx - ax, bz - az
    l2 = vx * vx + vz * vz
    if l2 < 1e-6:
        return math.hypot(px - ax, pz - az), 0.0
    t = max(0.0, min(1.0, ((px - ax) * vx + (pz - az) * vz) / l2))
    qx, qz = ax + vx * t, az + vz * t
    return math.hypot(px - qx, pz - qz), t


def altura_cuerpo_tendido(x, z):
    """Altura topográfica continua C1 del cuerpo tendido (coordenadas locales del terreno)."""
    h = 0.0
    # 1. Piernas largas entrando al mar al oeste-suroeste.
    h += 13.5 * _gauss(x, z, -84.0, -16.0, 30.0, 15.0)
    h += 21.5 * _gauss(x, z, -52.0, -7.0, 29.0, 18.0)

    # 2. Cadera amplia (Almacenes, Mundo 2).
    h += 27.5 * _gauss(x, z, -22.0, 5.0, 25.0, 21.0)

    # 3. Cintura cóncava y bahía del Mercado de Hierro (Mundo 1).
    h += 16.0 * _gauss(x, z, 8.0, 14.0, 20.0, 15.0)
    h -= 6.0 * _gauss(x, z, 4.0, -8.0, 18.0, 14.0)

    # 4. Pecho y hombro dominante (Galería del Pasaje Mundo 3 + Ciudad Alta Mundo 4).
    h += 36.5 * _gauss(x, z, 38.0, 22.0, 30.0, 23.0)
    h += 15.5 * _gauss(x, z, 54.0, 14.0, 18.0, 16.0)

    # 5. Cuello y cabeza-promontorio al noreste (Barrio Viejo, Mundo 5).
    h += 12.0 * _gauss(x, z, 72.0, 32.0, 14.0, 12.0)
    h += 25.0 * _gauss(x, z, 90.0, 40.0, 18.0, 15.0)

    # 6. Brazo tendido alargándose hacia la ensenada (repite el brazo de la figura).
    tramos_brazo = [
        ((32.0, 15.0), (20.0, -14.0), 15.5, 11.0),
        ((20.0, -14.0), (2.0, -40.0), 12.2, 8.8),
        ((2.0, -40.0), (-22.0, -56.0), 9.4, 6.8),
        ((-22.0, -56.0), (-40.0, -64.0), 6.8, 4.6),
    ]
    h_brazo = 0.0
    for (ax, az), (bx, bz), h_max, radio in tramos_brazo:
        d, t = _dist_seg(x, z, ax, az, bx, bz)
        h_seg = h_max * math.exp(-((d / radio) ** 2.1)) * (1.0 - 0.12 * t)
        if h_seg > h_brazo:
            h_brazo = h_seg
    h = max(h, h_brazo)

    ond = (math.sin(x * 0.052 + z * 0.040) * 0.55 + math.cos(x * 0.030 - z * 0.062) * 0.45) * 1.0
    if h > 2.2:
        h += ond * min(1.0, (h - 2.2) / 9.0)

    if h <= 0.4:
        return 0.0
    return max(0.0, h - 0.4)


def _cinta_calle(nombre, puntos_xz, ancho=2.4, altura_extra=0.35, material="piedra_clara"):
    """Ribbon continuo de calle pavimentada ceñida a la topografía del cuerpo tendido."""
    bm = bmesh.new()
    filas = []
    n = len(puntos_xz)
    for i, (px, pz) in enumerate(puntos_xz):
        if i == 0:
            dx, dz = puntos_xz[1][0] - px, puntos_xz[1][1] - pz
        elif i == n - 1:
            dx, dz = px - puntos_xz[-2][0], pz - puntos_xz[-2][1]
        else:
            dx, dz = puntos_xz[i + 1][0] - puntos_xz[i - 1][0], puntos_xz[i + 1][1] - puntos_xz[i - 1][1]
        l = max(1e-5, math.hypot(dx, dz))
        nx, nz = -dz / l, dx / l
        lx, lz = px + nx * (ancho * 0.5), pz + nz * (ancho * 0.5)
        rx, rz = px - nx * (ancho * 0.5), pz - nz * (ancho * 0.5)
        yl = altura_cuerpo_tendido(lx, lz) + altura_extra
        yr = altura_cuerpo_tendido(rx, rz) + altura_extra
        filas.append((bm.verts.new(u(lx, yl, lz)), bm.verts.new(u(rx, yr, rz))))
    for i in range(n - 1):
        bm.faces.new((filas[i][0], filas[i][1], filas[i + 1][1], filas[i + 1][0]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(nombre)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def generar_ciudad_cuerpo_tendido():
    """Terreno orgánico del cuerpo tendido + red de calles en curvas de nivel + mini cúpula de Ciudad Alta."""
    limpiar_escena()
    piezas = []

    nx, nz = 46, 30
    x_min, x_max = -124.0, 118.0
    z_min, z_max = -76.0, 72.0

    bm = bmesh.new()
    rejilla = []
    for iz in range(nz + 1):
        z = z_min + (z_max - z_min) * (iz / nz)
        fila = []
        for ix in range(nx + 1):
            x = x_min + (x_max - x_min) * (ix / nx)
            y = altura_cuerpo_tendido(x, z)
            env_x = min(1.0, ix / 2.0, (nx - ix) / 2.0)
            env_z = min(1.0, iz / 2.0, (nz - iz) / 2.0)
            y *= min(env_x, env_z)
            fila.append(bm.verts.new(u(x, y, z)))
        rejilla.append(fila)

    for iz in range(nz):
        for ix in range(nx):
            bm.faces.new((rejilla[iz][ix], rejilla[iz][ix + 1], rejilla[iz + 1][ix + 1], rejilla[iz + 1][ix]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("CuerpoTendidoTerreno")
    bm.to_mesh(mesh)
    bm.free()
    obj_terreno = bpy.data.objects.new("CuerpoTendidoTerreno", mesh)
    bpy.context.collection.objects.link(obj_terreno)
    obj_terreno.data.materials.append(mat("piedra"))
    piezas.append(obj_terreno)

    # Calles maestras ceñidas a las colinas (visible lectura de trama urbana desde el balcón).
    calle_costera = [(-66, -15), (-46, -11), (-26, -6), (-6, -2), (10, 4), (24, 10), (40, 14), (58, 22), (76, 31), (92, 38)]
    calle_alta = [(-38, 4), (-18, 12), (4, 17), (24, 24), (44, 29), (66, 34), (84, 42)]
    calle_brazo = [(26, 8), (22, -6), (16, -20), (4, -36), (-12, -49), (-28, -58)]
    calle_serpentina = [(14, 6), (22, 16), (34, 22), (46, 26), (56, 20)]

    piezas.append(_cinta_calle("CalleCostera", calle_costera, ancho=2.8, altura_extra=0.45, material="piedra_clara"))
    piezas.append(_cinta_calle("CalleAlta", calle_alta, ancho=2.5, altura_extra=0.45, material="piedra_clara"))
    piezas.append(_cinta_calle("CalleBrazo", calle_brazo, ancho=2.2, altura_extra=0.45, material="piedra_clara"))
    piezas.append(_cinta_calle("CalleSerpentina", calle_serpentina, ancho=2.1, altura_extra=0.48, material="piedra_clara"))

    # Cúpula miniatura de la Biblioteca de Hierro coronando Ciudad Alta en el hombro (x=38, z=22).
    y_bib = altura_cuerpo_tendido(38.0, 22.0)
    piezas.append(_caja_u("MiniBaseBiblioteca", (38.0, y_bib + 1.8, 22.0), (8.4, 4.4, 7.6), material="piedra_clara", rot_deg=(0.0, 0.0, -14.0)))
    piezas.append(
        revolucion(
            "MiniCupulaBiblioteca",
            [(3.4, y_bib + 3.8), (3.4, y_bib + 5.6), (3.0, y_bib + 7.6), (1.0, y_bib + 9.0), (0.2, y_bib + 10.6)],
            centro=u(38.0, 0.0, 22.0),
            lados=8,
            material="hierro",
        )
    )

    return exportar_modelo(
        piezas,
        "Mundo4/ciudad_cuerpo_tendido.fbx",
        max_tris=4000,
        angulo_arista=64.0,
        apoyar_suelo=True,
        centrar_xy=False,
    )


def generar_mini_casa_ciudad():
    """Casa miniatura de ~68 tris pensada para instanciarse cientos de veces en GPU."""
    limpiar_escena()
    piezas = []

    # Cuerpo compacto con cubierta a dos aguas y pequeño tejado volado.
    piezas.append(_caja_u("MuroMiniCasa", (0.0, 1.35, 0.0), (3.2, 2.7, 2.6), material="piedra_clara"))
    perfil_techo = [(-1.82, 0.0), (1.82, 0.0), (0.0, 1.35)]
    piezas.append(prisma_perfil("TechoMiniCasa", perfil_techo, largo=2.95, eje="Y", centro=u(0.0, 2.68, 0.0), material="hierro"))
    # Chimenea/buhardilla mínima que rompe la silueta en masa.
    piezas.append(_caja_u("BuhardillaMini", (0.75, 3.25, 0.45), (0.55, 0.95, 0.55), material="piedra"))

    return exportar_modelo(piezas, "Mundo4/mini_casa_ciudad.fbx", max_tris=120, angulo_arista=45.0, apoyar_suelo=True, centrar_xy=True)


def generar_mini_mercado_muelle():
    """Hito miniatura del Mundo 1: nave abovedada del Mercado de Hierro + embarcadero y barcas."""
    limpiar_escena()
    piezas = []

    # Nave del Mercado de Hierro (techo abovedado + 5 arcos + dos naves laterales).
    piezas.append(_caja_u("MercadoBase", (0.0, 1.8, 0.0), (15.5, 3.6, 8.6), material="piedra_clara"))
    piezas.append(_caja_u("MercadoAlaIzq", (0.0, 2.6, -5.2), (15.0, 2.4, 2.4), material="hierro", rot_deg=(12.0, 0.0, 0.0)))
    piezas.append(_caja_u("MercadoAlaDer", (0.0, 2.6, 5.2), (15.0, 2.4, 2.4), material="hierro", rot_deg=(-12.0, 0.0, 0.0)))
    perfil_boveda = [(-4.4, 0.0), (-4.0, 2.2), (-2.2, 3.5), (0.0, 4.0), (2.2, 3.5), (4.0, 2.2), (4.4, 0.0)]
    piezas.append(prisma_perfil("BovedaMercado", perfil_boveda, largo=15.8, eje="X", centro=u(0.0, 3.5, 0.0), material="hierro"))
    for ix in range(5):
        ax = -7.4 + ix * 3.7
        pts = [u(ax, 3.5 + math.sin(math.pi * (k / 6.0)) * 4.25, -4.55 + 9.1 * (k / 6.0)) for k in range(7)]
        piezas.append(tubo_curvo(f"ArcoMiniM_{ix}", pts, 0.24, lados=5, material="hierro"))

    # Embarcadero largo de madera proyectándose sobre la bahía (-X/-Z) con pilotes y dos barcos.
    piezas.append(_caja_u("MuelleTablero", (-14.5, 1.1, -8.5), (18.5, 0.85, 3.2), material="madera_oscura", rot_deg=(0.0, 0.0, 28.0)))
    for k in range(5):
        px = -8.0 - k * 3.4
        pz = -5.0 - k * 1.8
        piezas.append(_caja_u(f"PiloteM_{k}", (px, 0.55, pz), (0.45, 1.1, 3.3), material="hierro", rot_deg=(0.0, 0.0, 28.0)))
    # Dos cascos de barcos portuarios fondeados junto al muelle.
    for idx_b, (bx, bz, rot_b) in enumerate(((-15.5, -14.5, 18.0), (-22.0, -5.0, -24.0))):
        piezas.append(_caja_u(f"BarcoCasco_{idx_b}", (bx, 0.65, bz), (5.8, 1.3, 2.1), material="madera_oscura", rot_deg=(0.0, 0.0, rot_b)))
        piezas.append(_caja_u(f"BarcoCabina_{idx_b}", (bx, 1.65, bz), (2.2, 1.0, 1.4), material="piedra_clara", rot_deg=(0.0, 0.0, rot_b)))
        piezas.append(_liston_u(f"BarcoMastil_{idx_b}", (bx, 1.2, bz), (bx, 5.2, bz), 0.16, 0.16, material="hierro"))

    return exportar_modelo(piezas, "Mundo4/mini_mercado_muelle.fbx", max_tris=1800, angulo_arista=48.0, apoyar_suelo=True)


def generar_mini_almacenes_puerto():
    """Hito miniatura del Mundo 2: hilera de almacenes portuarios de cubierta a dos aguas y dos grúas."""
    limpiar_escena()
    piezas = []

    perfil_nave = [(-3.6, 0.0), (3.6, 0.0), (3.6, 3.6), (0.0, 5.8), (-3.6, 3.6)]
    for i, (ax, az, rot_a) in enumerate(((-11.0, -1.5, 10.0), (-2.0, 0.8, 14.0), (7.0, 2.2, 16.0), (15.5, 3.0, 12.0))):
        piezas.append(prisma_perfil(f"MiniAlmacen_{i}", perfil_nave, largo=6.4, eje="X", centro=u(ax, 0.0, az), material="piedra_clara" if i % 2 == 0 else "piedra", rot_deg=(0.0, 0.0, rot_a)))
        rad = math.radians(rot_a)
        vx = ax + math.sin(rad) * 3.85
        vz = az - math.cos(rad) * 3.85
        piezas.append(_caja_u(f"MiniVisera_{i}", (vx, 3.1, vz), (6.0, 0.35, 1.4), material="hierro", rot_deg=(0.0, 0.0, rot_a)))

    # Dos grúas portuarias en silueta de hierro recortadas frente a los almacenes.
    for i, (gx, gz) in enumerate(((-6.2, -5.4), (10.8, -3.6))):
        piezas.append(_caja_u(f"MiniBaseGrua_{i}", (gx, 1.1, gz), (2.2, 2.2, 2.2), material="piedra"))
        piezas.append(_liston_u(f"MiniTorreGrua_{i}", (gx, 2.0, gz), (gx, 6.2, gz), 0.55, 0.55, material="hierro"))
        piezas.append(_liston_u(f"MiniPlumaGrua_{i}", (gx, 3.2, gz), (gx - 3.8, 8.6, gz - 2.6), 0.36, 0.36, material="hierro"))
        piezas.append(_liston_u(f"MiniCableGrua_{i}", (gx - 3.8, 8.6, gz - 2.6), (gx - 3.8, 3.8, gz - 2.6), 0.12, 0.12, material="cuerda"))

    return exportar_modelo(piezas, "Mundo4/mini_almacenes_puerto.fbx", max_tris=1800, angulo_arista=48.0, apoyar_suelo=True)


def generar_mini_galeria_pasaje():
    """Hito miniatura del Mundo 3: Galería acristalada del Pasaje subiendo en terraza."""
    limpiar_escena()
    piezas = []

    # Dos cuerpos paralelos unidos por una larga bóveda acristalada de cañón (Galería del Pasaje).
    piezas.append(_caja_u("PasajeAlaNorte", (0.0, 2.6, 3.6), (20.5, 5.2, 2.4), material="piedra_clara"))
    piezas.append(_caja_u("PasajeAlaSur", (0.0, 2.6, -3.6), (20.5, 5.2, 2.4), material="piedra_clara"))
    perfil_vidrio = [(-2.6, 0.0), (-2.3, 1.7), (-1.2, 2.7), (0.0, 3.1), (1.2, 2.7), (2.3, 1.7), (2.6, 0.0)]
    piezas.append(prisma_perfil("PasajeBovedaVidrio", perfil_vidrio, largo=20.0, eje="X", centro=u(0.0, 4.9, 0.0), material="vidrio"))

    # Costillas de hierro rítmicas sobre la bóveda acristalada y frontones en ambos extremos del pasaje.
    for i in range(7):
        rx = -9.6 + i * 3.2
        pts = [u(rx, 5.05 + math.sin(math.pi * (k / 6.0)) * 3.35, -2.75 + 5.5 * (k / 6.0)) for k in range(7)]
        piezas.append(tubo_curvo(f"CostillaPasaje_{i}", pts, 0.22, lados=5, material="hierro"))

    # Pórticos laterales con arcadas.
    for s_x in (-10.2, 10.2):
        piezas.append(_caja_u(f"FrontonPasaje_{int(s_x)}", (s_x, 4.0, 0.0), (0.85, 8.0, 9.8), material="hierro"))

    return exportar_modelo(piezas, "Mundo4/mini_galeria_pasaje.fbx", max_tris=1800, angulo_arista=48.0, apoyar_suelo=True)


def generar_mini_barrio_viejo():
    """Hito miniatura del Mundo 5: conjunto escalonado de Barrio Viejo con campanario/torre de faroles."""
    limpiar_escena()
    piezas = []

    # Torre-linterna alta del Barrio Viejo rodeada de casas apiñadas a distintas cotas y arcos.
    piezas.append(_caja_u("TorreBarrioBase", (0.0, 5.6, 0.0), (4.4, 11.2, 4.4), material="piedra"))
    piezas.append(
        revolucion(
            "TorreBarrioRemate",
            [(2.4, 11.2), (2.2, 13.0), (2.6, 13.4), (1.4, 15.2), (0.2, 16.8)],
            centro=u(0.0, 0.0, 0.0),
            lados=8,
            material="hierro",
        )
    )
    perfil_techo = [(-2.6, 0.0), (2.6, 0.0), (2.6, 3.8), (0.0, 5.6), (-2.6, 3.8)]
    bloques = [
        (-6.2, 0.0, -3.2, 1.0, -14.0, "piedra_clara"),
        (-4.8, 1.2, 4.2, 0.92, 12.0, "piedra"),
        (5.8, 0.4, -2.6, 1.05, 18.0, "piedra_clara"),
        (6.4, 1.4, 3.8, 0.95, -22.0, "piedra"),
        (0.4, 0.6, -6.2, 0.90, 6.0, "piedra_clara"),
        (-10.5, -0.4, 1.2, 0.88, -8.0, "piedra"),
        (11.0, -0.2, 0.8, 0.92, 14.0, "piedra_clara"),
    ]
    for i, (bx, by, bz, esc, rot_b, mat_b) in enumerate(bloques):
        p_esc = [(px * esc, py * esc) for px, py in perfil_techo]
        piezas.append(prisma_perfil(f"CasaBarrio_{i}", p_esc, largo=4.6 * esc, eje="Y", centro=u(bx, max(0.0, by), bz), material=mat_b, rot_deg=(0.0, 0.0, rot_b)))

    # Arco callejero uniendo las casas bajas del Barrio Viejo.
    pts_arco = [u(-5.4 + 10.8 * (k / 6.0), 3.4 + math.sin(math.pi * (k / 6.0)) * 2.2, -3.0) for k in range(7)]
    piezas.append(tubo_curvo("ArcoBarrioViejo", pts_arco, 0.35, lados=5, material="piedra"))

    return exportar_modelo(piezas, "Mundo4/mini_barrio_viejo.fbx", max_tris=1800, angulo_arista=48.0, apoyar_suelo=True)


def generar():
    return {
        "ciudad_cuerpo_tendido": generar_ciudad_cuerpo_tendido(),
        "mini_casa_ciudad": generar_mini_casa_ciudad(),
        "mini_mercado_muelle": generar_mini_mercado_muelle(),
        "mini_almacenes_puerto": generar_mini_almacenes_puerto(),
        "mini_galeria_pasaje": generar_mini_galeria_pasaje(),
        "mini_barrio_viejo": generar_mini_barrio_viejo(),
    }


if __name__ == "__main__":
    generar()
