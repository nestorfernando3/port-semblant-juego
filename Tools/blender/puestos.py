"""Genera los 4 puestos del Mercado de Hierro para Port-Semblant.

Uso:
    /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/puestos.py

Exporta en Assets/PortSemblant/Modelos/Puestos/:
    - puesto_secadero.fbx  (Seca el pescado)
    - puesto_estanque.fbx  (Lo trae vivo)
    - puesto_fogon.fbx     (Lo fríe)
    - puesto_hielo.fbx     (Solo vende hielo)
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun
from comun import (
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

MAX_TRIS = 4000

# Plano del letrero impreso (z=1.75, y=2.15..2.95) y rehecho (z=1.72, y=1.85..3.05):
# el toldo y festón terminan en z <= 1.66 m para no rozar jamás ningún letrero.
LETRERO_PLANO_MIN = (-1.80, 1.95, 1.67)
LETRERO_PLANO_MAX = (1.80, 3.10, 1.95)

# Volumen frontal interior despejado bajo el festón (ningún objeto del puesto asoma al hueco del letrero).
LETRERO_HUECO_MIN = (-1.80, 2.00, 1.48)
LETRERO_HUECO_MAX = (1.80, 2.72, 1.95)

# Espacio libre del vendedor detrás del mostrador (coordenadas Unity).
VENDEDOR_MIN = (0.30, 0.00, -1.10)
VENDEDOR_MAX = (1.50, 2.35, 0.10)


# ---------------------------------------------------------------------------
# Utilidades geométricas en coordenadas de Unity (X derecha, Y arriba, Z pasillo)
# ---------------------------------------------------------------------------


def rotar_u(p, rx_deg=0.0, ry_deg=0.0, rz_deg=0.0):
    """Rota un punto 3D (x, y, z) en coordenadas de Unity (orden Z -> X -> Y)."""
    x, y, z = p
    if abs(rz_deg) > 1e-6:
        a = math.radians(rz_deg)
        ca, sa = math.cos(a), math.sin(a)
        x, y = x * ca - y * sa, x * sa + y * ca
    if abs(rx_deg) > 1e-6:
        a = math.radians(rx_deg)
        ca, sa = math.cos(a), math.sin(a)
        y, z = y * ca - z * sa, y * sa + z * ca
    if abs(ry_deg) > 1e-6:
        a = math.radians(ry_deg)
        ca, sa = math.cos(a), math.sin(a)
        x, z = x * ca + z * sa, -x * sa + z * ca
    return (x, y, z)


def punto_u(local_p, origen_u, rot_u=(0.0, 0.0, 0.0)):
    rx, ry, rz = rot_u
    p = rotar_u(local_p, rx, ry, rz)
    return u(origen_u[0] + p[0], origen_u[1] + p[1], origen_u[2] + p[2])


def crear_bm_objeto(nombre, bm, material):
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def _segmento_toca_caja(p0, p1, bmin, bmax):
    """Prueba slab AABB para segmento p0->p1 en coordenadas Unity."""
    tmin, tmax = 0.0, 1.0
    for i in range(3):
        d = p1[i] - p0[i]
        if abs(d) < 1e-8:
            if p0[i] < bmin[i] or p0[i] > bmax[i]:
                return False
        else:
            t1 = (bmin[i] - p0[i]) / d
            t2 = (bmax[i] - p0[i]) / d
            if t1 > t2:
                t1, t2 = t2, t1
            tmin = max(tmin, t1)
            tmax = min(tmax, t2)
            if tmin > tmax:
                return False
    return True


def _triangulo_toca_caja(a, b, c, bmin, bmax):
    for i in range(3):
        if max(a[i], b[i], c[i]) < bmin[i] or min(a[i], b[i], c[i]) > bmax[i]:
            return False
    for p in (a, b, c):
        if all(bmin[i] <= p[i] <= bmax[i] for i in range(3)):
            return True
    if (
        _segmento_toca_caja(a, b, bmin, bmax)
        or _segmento_toca_caja(b, c, bmin, bmax)
        or _segmento_toca_caja(c, a, bmin, bmax)
    ):
        return True
    for wa, wb in ((0.33, 0.33), (0.5, 0.25), (0.25, 0.5), (0.25, 0.25)):
        wc = 1.0 - wa - wb
        p = tuple(a[i] * wa + b[i] * wb + c[i] * wc for i in range(3))
        if all(bmin[i] <= p[i] <= bmax[i] for i in range(3)):
            return True
    return False


def verificar_puesto(nombre_puesto, objetos):
    """Comprueba huecos obligatorios (letrero, vendedor), apoyo en el suelo y materiales."""
    min_uy = 1e9
    max_uz_alto = -1e9
    zonas = (
        ("plano del letrero", LETRERO_PLANO_MIN, LETRERO_PLANO_MAX),
        ("hueco inferior del letrero", LETRERO_HUECO_MIN, LETRERO_HUECO_MAX),
        ("espacio del vendedor", VENDEDOR_MIN, VENDEDOR_MAX),
    )
    for obj in objetos:
        if obj is None:
            continue
        mesh = obj.data
        for m in mesh.materials:
            if m is None or m.name not in comun.PALETA_VISTA:
                raise RuntimeError(f"{nombre_puesto}: material no permitido en {obj.name}: {m}")
        verts_u = [(v.co.x, v.co.z, v.co.y) for v in mesh.vertices]
        for vu in verts_u:
            if vu[1] < min_uy:
                min_uy = vu[1]
            if vu[1] > 2.0 and abs(vu[0]) <= 1.85:
                max_uz_alto = max(max_uz_alto, vu[2])
            for z_nom, bmin, bmax in zonas:
                if all(bmin[i] <= vu[i] <= bmax[i] for i in range(3)):
                    raise RuntimeError(
                        f"{nombre_puesto}: vértice de '{obj.name}' invade {z_nom} en Unity {vu}"
                    )
        for poly in mesh.polygons:
            vids = list(poly.vertices)
            for k in range(1, len(vids) - 1):
                a, b, c = verts_u[vids[0]], verts_u[vids[k]], verts_u[vids[k + 1]]
                for z_nom, bmin, bmax in zonas:
                    if _triangulo_toca_caja(a, b, c, bmin, bmax):
                        raise RuntimeError(
                            f"{nombre_puesto}: triángulo de '{obj.name}' atraviesa {z_nom}: {a}, {b}, {c}"
                        )
    if abs(min_uy) > 0.03:
        raise RuntimeError(f"{nombre_puesto}: minY={min_uy:.4f} lejos del suelo y=0")
    if max_uz_alto > 1.665:
        raise RuntimeError(
            f"{nombre_puesto}: borde frontal alto alcanza z={max_uz_alto:.3f} > 1.66 m (riesgo de roce con letrero)"
        )


# ---------------------------------------------------------------------------
# Primitivas arquitectónicas diferenciadas por comerciante (hierro 1890 + puerto)
# ---------------------------------------------------------------------------


def poste_puesto(prefijo, x, z, alto, radio=0.044, collar_y=1.02, remate="capitel", despl_top=(0.0, 0.0), material="hierro"):
    """Poste con personalidad propia según el puesto (capitel, bola, anilla náutica o zapata robusta)."""
    piezas = []
    dx_t, dz_t = despl_top
    # Basa moldurada apoyada en y = 0.
    perfil_basa = [
        (radio * 1.92, 0.00),
        (radio * 1.62, 0.08),
        (radio * 1.08, 0.21),
    ]
    piezas.append(revolucion(f"{prefijo}_basa", perfil_basa, u(x, 0.0, z), lados=6, material="hierro"))

    # Fuste (recto o ligeramente inclinado a mano).
    if abs(dx_t) > 1e-4 or abs(dz_t) > 1e-4:
        pts_f = [
            u(x, 0.19, z),
            u(x + dx_t * 0.5, 0.19 + (alto - 0.21) * 0.5, z + dz_t * 0.5),
            u(x + dx_t, alto - 0.02, z + dz_t),
        ]
        piezas.append(
            tubo_curvo(
                f"{prefijo}_fuste",
                pts_f,
                [radio * 1.04, radio * 0.95, radio * 0.86],
                lados=6,
                material=material,
            )
        )
    else:
        piezas.append(
            cilindro(
                f"{prefijo}_fuste",
                u(x, 0.19, z),
                alto - 0.21,
                radio * 1.04,
                radio * 0.86,
                lados=6,
                anillos=1,
                material=material,
            )
        )

    # Collarín a altura del mostrador.
    cx = x + dx_t * (collar_y / max(alto, 0.1))
    cz = z + dz_t * (collar_y / max(alto, 0.1))
    perfil_c = [(radio * 0.96, -0.025), (radio * 1.42, 0.00), (radio * 0.96, 0.025)]
    piezas.append(revolucion(f"{prefijo}_col", perfil_c, u(cx, collar_y, cz), lados=6, material="hierro"))

    # Remate superior diferenciado (siempre bajo la viga / sin perforar la lona).
    tx, tz = x + dx_t, z + dz_t
    if remate == "bola":
        perfil_cap = [(radio * 0.88, -0.05), (radio * 1.55, -0.01), (radio * 1.25, 0.02), (radio * 0.85, 0.03)]
    elif remate == "nautico":
        perfil_cap = [(radio * 0.90, -0.06), (radio * 1.38, -0.02), (radio * 1.62, 0.01), (radio * 1.00, 0.025)]
    elif remate == "industrial":
        perfil_cap = [(radio * 1.05, -0.06), (radio * 1.65, -0.02), (radio * 1.65, 0.02), (radio * 1.05, 0.025)]
    else:
        perfil_cap = [(radio * 0.88, -0.05), (radio * 1.45, -0.01), (radio * 1.52, 0.015), (radio * 0.90, 0.025)]
    piezas.append(revolucion(f"{prefijo}_cap", perfil_cap, u(tx, alto - 0.02, tz), lados=6, material="hierro"))
    return piezas


def voluta_escuadra_hierro(prefijo, x_poste, z_poste, dir_x, y_tope, estilo="s", lados=4):
    """Ménsula / escuadra de hierro forjado 1890 con diseño propio por puesto."""
    piezas = []
    if estilo == "s":
        # Arco clásico y doble voluta en S caribeño-francesa (Secadero).
        pts_arco = [
            u(x_poste + dir_x * (0.04 + 0.44 * (i / 4.0) ** 1.15), (y_tope - 0.46) + 0.44 * (1.0 - (1.0 - i / 4.0) ** 1.8), z_poste)
            for i in range(5)
        ]
        piezas.append(tubo_curvo(f"{prefijo}_arco", pts_arco, 0.017, lados=lados, material="hierro"))
        pts_vol = []
        for i in range(7):
            t = i / 6.0
            a = -0.3 + t * 1.65 * math.pi
            r = 0.092 * (1.0 - 0.45 * t)
            cx = x_poste + dir_x * (0.16 + 0.14 * t)
            cy = y_tope - 0.17 - 0.09 * math.sin(t * math.pi)
            pts_vol.append(u(cx + dir_x * math.cos(a) * r, cy + math.sin(a) * r, z_poste))
        piezas.append(tubo_curvo(f"{prefijo}_vol", pts_vol, 0.013, lados=lados, material="hierro"))
    elif estilo == "ola":
        # Ménsula amplia en arco con rizo en ola para el Estanque.
        pts_arco = [
            u(x_poste + dir_x * (0.04 + 0.54 * (i / 4.0)), (y_tope - 0.48) + 0.46 * math.sin((i / 4.0) * math.pi * 0.5), z_poste)
            for i in range(5)
        ]
        piezas.append(tubo_curvo(f"{prefijo}_arco", pts_arco, 0.018, lados=lados, material="hierro"))
        pts_vol = []
        for i in range(7):
            t = i / 6.0
            a = 0.15 + t * 1.9 * math.pi
            r = 0.115 * (1.0 - 0.55 * t)
            pts_vol.append(u(x_poste + dir_x * (0.22 + math.cos(a) * r), y_tope - 0.16 + math.sin(a) * r, z_poste))
        piezas.append(tubo_curvo(f"{prefijo}_vol", pts_vol, 0.014, lados=lados, material="hierro"))
    elif estilo == "forja":
        # Cartela industrial en celosía con tirante recto y anillo forjado (Fogón).
        piezas.append(
            liston(
                f"{prefijo}_diag",
                u(x_poste + dir_x * 0.03, y_tope - 0.42, z_poste),
                u(x_poste + dir_x * 0.44, y_tope - 0.03, z_poste),
                0.026,
                0.026,
                material="hierro",
            )
        )
        piezas.append(
            liston(
                f"{prefijo}_punt",
                u(x_poste + dir_x * 0.03, y_tope - 0.22, z_poste),
                u(x_poste + dir_x * 0.24, y_tope - 0.03, z_poste),
                0.018,
                0.018,
                material="hierro",
            )
        )
        pts_aro = [
            u(x_poste + dir_x * (0.14 + math.cos(2.0 * math.pi * i / 6.0) * 0.065), y_tope - 0.14 + math.sin(2.0 * math.pi * i / 6.0) * 0.065, z_poste)
            for i in range(6)
        ]
        piezas.append(tubo_curvo(f"{prefijo}_aro", pts_aro, 0.014, lados=lados, material="hierro", cerrar=True))
    else:
        # Consola corta y recogida de café francés con doble bucle (Hielo).
        pts_arco = [
            u(x_poste + dir_x * (0.04 + 0.36 * (i / 4.0)), (y_tope - 0.38) + 0.36 * (1.0 - (1.0 - i / 4.0) ** 2.0), z_poste)
            for i in range(5)
        ]
        piezas.append(tubo_curvo(f"{prefijo}_arco", pts_arco, 0.019, lados=lados, material="hierro"))
        pts_vol = []
        for i in range(7):
            t = i / 6.0
            a = math.pi * 0.6 + t * 1.65 * math.pi
            r = 0.088 * (1.0 - 0.45 * t)
            pts_vol.append(u(x_poste + dir_x * (0.15 + math.cos(a) * r), y_tope - 0.14 + math.sin(a) * r, z_poste))
        piezas.append(tubo_curvo(f"{prefijo}_vol", pts_vol, 0.014, lados=lados, material="hierro"))
    return piezas


def soportes_letrero_hierro(prefijo, y_gancho=2.56, z_gancho=1.60, desp_x_top=(0.0, 0.0)):
    """Dos soportes laterales de hierro con escudete y gancho en x = ±1.87, despejando el hueco del letrero."""
    piezas = []
    for lado, dxt in ((-1.0, desp_x_top[0]), (1.0, desp_x_top[1])):
        tag = "izq" if lado < 0 else "der"
        x_p = lado * 2.18 + dxt
        pts_brazo = [
            u(x_p, y_gancho + 0.14, 1.12),
            u(lado * 2.04, y_gancho + 0.16, 1.34),
            u(lado * 1.88, y_gancho + 0.05, z_gancho),
            u(lado * 1.86, y_gancho - 0.04, z_gancho + 0.02),
            u(lado * 1.87, y_gancho - 0.07, z_gancho - 0.02),
        ]
        piezas.append(tubo_curvo(f"{prefijo}_sop_{tag}", pts_brazo, 0.015, lados=4, material="hierro"))
        piezas.append(
            liston(
                f"{prefijo}_tir_{tag}",
                u(x_p, y_gancho - 0.15, 1.12),
                u(lado * 1.94, y_gancho + 0.08, 1.48),
                0.017,
                0.017,
                material="hierro",
            )
        )
        perfil_esc = [(0.0, -0.052), (0.040, 0.0), (0.0, 0.052), (-0.040, 0.0)]
        piezas.append(
            prisma_perfil(
                f"{prefijo}_esc_{tag}",
                perfil_esc,
                0.022,
                eje="X",
                centro=u(lado * 1.87, y_gancho + 0.02, z_gancho),
                material="hierro",
            )
        )
    return piezas


def estructura_postes_y_vigas(
    prefijo,
    y_frente=2.87,
    y_fondo=3.35,
    estilo_voluta="s",
    remate="capitel",
    inclinar_postes_x=0.0,
    radio_poste=0.044,
    material_poste="hierro",
):
    """Cuatro postes, vigas de cabecera y volutas 1890 adaptados al carácter de cada puesto."""
    piezas = []
    # Postes delanteros en x = ±2.20, z = 1.10 (altura ~2.85-2.90 m, acorde a ConstruirEscenas.cs).
    piezas.extend(
        poste_puesto(
            f"{prefijo}_pf_izq",
            -2.20,
            1.10,
            y_frente - 0.01,
            radio=radio_poste,
            remate=remate,
            despl_top=(-inclinar_postes_x, 0.0),
            material=material_poste,
        )
    )
    piezas.extend(
        poste_puesto(
            f"{prefijo}_pf_der",
            2.20,
            1.10,
            y_frente - 0.01,
            radio=radio_poste,
            remate=remate,
            despl_top=(inclinar_postes_x, 0.0),
            material=material_poste,
        )
    )
    # Postes traseros en x = ±2.15, z = -0.75 (espacio del vendedor completamente libre).
    piezas.extend(
        poste_puesto(
            f"{prefijo}_pt_izq",
            -2.15,
            -0.75,
            y_fondo - 0.01,
            radio=radio_poste * 0.90,
            remate=remate,
            despl_top=(-inclinar_postes_x * 0.6, 0.0),
            material=material_poste,
        )
    )
    piezas.extend(
        poste_puesto(
            f"{prefijo}_pt_der",
            2.15,
            -0.75,
            y_fondo - 0.01,
            radio=radio_poste * 0.90,
            remate=remate,
            despl_top=(inclinar_postes_x * 0.6, 0.0),
            material=material_poste,
        )
    )

    # Vigas longitudinales delantera (z=1.10) y trasera (z=-0.75).
    piezas.append(
        liston(
            f"{prefijo}_viga_frente",
            u(-2.34 - inclinar_postes_x, y_frente, 1.10),
            u(2.34 + inclinar_postes_x, y_frente, 1.10),
            0.052,
            0.062,
            material="hierro",
            subdiv_largo=2,
        )
    )
    piezas.append(
        liston(
            f"{prefijo}_viga_fondo",
            u(-2.34 - inclinar_postes_x * 0.6, y_fondo, -0.75),
            u(2.34 + inclinar_postes_x * 0.6, y_fondo, -0.75),
            0.050,
            0.060,
            material="hierro",
            subdiv_largo=2,
        )
    )

    # Volutas delanteras en los dos postes frontales.
    piezas.extend(
        voluta_escuadra_hierro(f"{prefijo}_vol_izq", -2.20 - inclinar_postes_x, 1.10, +1.0, y_frente, estilo=estilo_voluta)
    )
    piezas.extend(
        voluta_escuadra_hierro(f"{prefijo}_vol_der", 2.20 + inclinar_postes_x, 1.10, -1.0, y_frente, estilo=estilo_voluta)
    )

    # Escuadras laterales de hierro entre postes delantero y trasero.
    for lado, tag in ((-1.0, "izq"), (1.0, "der")):
        x_lat_f = lado * (2.18 + inclinar_postes_x)
        x_lat_b = lado * (2.15 + inclinar_postes_x * 0.6)
        piezas.append(
            liston(
                f"{prefijo}_lat_sup_{tag}",
                u(x_lat_b, y_fondo, -0.75),
                u(x_lat_f, y_frente, 1.10),
                0.044,
                0.054,
                material="hierro",
                subdiv_largo=2,
            )
        )
        piezas.append(
            liston(
                f"{prefijo}_lat_rio_{tag}",
                u(x_lat_f, y_frente - 0.38, 1.10),
                u(0.5 * (x_lat_f + x_lat_b), y_frente + 0.08, 0.65),
                0.025,
                0.025,
                material="hierro",
            )
        )

    # Soportes del letrero en x = ±1.87, y ≈ 2.58, z ≈ 1.60.
    piezas.extend(
        soportes_letrero_hierro(
            prefijo,
            y_gancho=y_frente - 0.30,
            z_gancho=1.60,
            desp_x_top=(-inclinar_postes_x, inclinar_postes_x),
        )
    )
    return piezas


def construir_toldo(
    prefijo,
    y_fondo=3.40,
    y_frente=2.90,
    arqueo=0.06,
    pandeo=0.026,
    estilo_feston="ondas",
    feston_centro=0.105,
    feston_alas=0.18,
    ondas_feston=7,
    faldones_laterales=False,
    semilla=1,
):
    """Toldo orgánico de tela_toldo (~4.8 x 2.32 m, ~13-14°) terminado en z <= 1.65 m (detrás del letrero)."""
    piezas = []
    x_min, x_max = -2.40, 2.40
    z_min, z_max = -0.70, 1.61  # Garantiza borde frontal + festón en z <= 1.65 < 1.66 m.
    nu, nv = 11, 5

    def altura_lona(x, z):
        tz = (z - z_min) / (z_max - z_min)
        y_base = y_fondo + (y_frente - y_fondo) * tz
        xn = x / x_max
        arco = arqueo * (1.0 - xn * xn)
        costilla_fase = abs(math.sin((x - x_min) / (x_max - x_min) * 4.0 * math.pi))
        sag = -pandeo * costilla_fase * (0.35 + 0.65 * math.sin(tz * math.pi))
        pulso = 0.009 * math.sin(x * 2.1 + z * 1.7 + semilla)
        return y_base + arco + sag + pulso

    rejilla = []
    for i in range(nu):
        tx = i / (nu - 1)
        x = x_min + (x_max - x_min) * tx
        fila = []
        for j in range(nv):
            tz = j / (nv - 1)
            z = z_min + (z_max - z_min) * tz
            fila.append(u(x, altura_lona(x, z), z))
        rejilla.append(fila)

    piezas.append(lamina_curva(f"{prefijo}_lona", rejilla, material="tela_toldo", grosor=0.030))

    # Festón frontal con personalidad distinta por puesto, siempre con y_bot >= 2.76 (en |x| <= 1.85) y z <= 1.64.
    xs_fest = [
        -2.40, -2.20, -2.02, -1.86,
        -1.56, -1.25, -0.94, -0.62, -0.31, 0.0, 0.31, 0.62, 0.94, 1.25, 1.56,
        1.86, 2.02, 2.20, 2.40,
    ]
    rej_fest = []
    for idx_x, x in enumerate(xs_fest):
        tx = (x - x_min) / (x_max - x_min)
        y_top = altura_lona(x, z_max)
        ax = abs(x)
        if ax <= 1.87:
            caida_base = feston_centro
        elif ax >= 2.05:
            caida_base = feston_alas
        else:
            s = (ax - 1.87) / (2.05 - 1.87)
            caida_base = feston_centro + (feston_alas - feston_centro) * (s * s * (3.0 - 2.0 * s))

        if estilo_feston == "ondas":
            # Semicírculos caribeños clásicos (Secadero).
            forma = 0.35 + 0.65 * abs(math.sin(tx * ondas_feston * math.pi))
        elif estilo_feston == "tenso":
            # Faldón náutico corto casi recto con caída suave en esquinas (Estanque).
            forma = 0.52 + 0.28 * (1.0 - math.sin(tx * math.pi))
        elif estilo_feston == "puntas":
            # Banderines triangulares en diente de sierra de puesto callejero (Fogón).
            forma = 0.38 + 0.62 * (1.0 if idx_x % 2 == 1 else 0.15)
        else:
            # Tres amplios arcos drapeados / guirnalda envolvente (Hielo).
            forma = 0.42 + 0.58 * abs(math.sin(tx * 3.0 * math.pi))

        caida = caida_base * forma
        y_bot = y_top - caida
        if ax <= 1.87:
            y_bot = max(y_bot, 2.755)
        z_bot = z_max + 0.012 * math.sin(tx * 3.0 * math.pi + semilla)
        rej_fest.append([u(x, y_top, z_max), u(x, y_bot, z_bot)])
    piezas.append(lamina_curva(f"{prefijo}_feston", rej_fest, material="tela_toldo", grosor=0.020))

    # Faldones laterales cortos de sombra (específicos para el puesto de hielo).
    if faldones_laterales:
        for lado, tag in ((-1.0, "izq"), (1.0, "der")):
            x_lat = lado * x_max
            rej_lat = []
            for j in range(7):
                tz = j / 6.0
                z = z_min + (z_max - z_min) * tz
                y_sup = altura_lona(x_lat, z)
                onda_lat = abs(math.sin(tz * 3.0 * math.pi))
                caida_lat = 0.48 + 0.16 * onda_lat + 0.08 * math.sin(tz * math.pi)
                y_inf = y_sup - caida_lat
                x_inf = x_lat + lado * (0.045 + 0.02 * math.sin(tz * 3.0 * math.pi + semilla))
                rej_lat.append([u(x_lat, y_sup, z), u(x_inf, y_inf, z)])
            piezas.append(lamina_curva(f"{prefijo}_faldon_{tag}", rej_lat, material="tela_toldo", grosor=0.020))

    # Costillas interiores de hierro bajo la lona.
    for idx, xc in enumerate((-2.32, -1.20, 0.0, 1.20, 2.32)):
        p_a = u(xc, altura_lona(xc, z_min) - 0.032, z_min + 0.02)
        p_b = u(xc, altura_lona(xc, z_max) - 0.032, z_max - 0.03)
        piezas.append(liston(f"{prefijo}_costilla_{idx}", p_a, p_b, 0.030, 0.036, material="hierro"))

    return piezas, altura_lona


def mostrador_carpinteria(
    prefijo,
    x_izq=-2.20,
    x_der=2.20,
    z_fondo=0.20,
    z_frente=1.20,
    alto=1.00,
    abrir_patas=0.045,
    estilo_frente="horizontal",
    nicho_desague=False,
    herrajes_pesados=False,
):
    """Mostrador de carpintería de puerto con 4 acabados frontales distintos (uno por comerciante)."""
    piezas = []
    ancho = x_der - x_izq
    xc = 0.5 * (x_izq + x_der)
    zc = 0.5 * (z_fondo + z_frente)
    fondo = z_frente - z_fondo
    y_tapa = alto - 0.065

    # Patas ligeramente abiertas hacia afuera abajo (retranqueadas respecto a los postes de hierro en ±2.20).
    pos_patas_x = [x_izq + 0.14, x_der - 0.14]
    if ancho > 2.6:
        pos_patas_x.insert(1, xc)
    for idx, px in enumerate(pos_patas_x):
        dir_x = -1.0 if px < xc - 0.1 else (1.0 if px > xc + 0.1 else 0.0)
        for z_idx, (pz, dir_z) in enumerate(((z_fondo + 0.07, -1.0), (z_frente - 0.07, 1.0))):
            piezas.append(
                liston(
                    f"{prefijo}_pata_{idx}_{z_idx}",
                    u(px + dir_x * abrir_patas, 0.0, pz + dir_z * abrir_patas * 0.7),
                    u(px, y_tapa, pz),
                    0.092,
                    0.092,
                    material="madera_oscura",
                    subdiv_largo=1,
                )
            )

    # Travesaños inferiores y repisa interior (y = 0.22).
    x_trav_f_izq = (x_izq + 1.28) if nicho_desague else (x_izq + 0.14)
    piezas.append(
        liston(
            f"{prefijo}_trav_inf_f",
            u(x_trav_f_izq, 0.20, z_frente - 0.08),
            u(x_der - 0.14, 0.20, z_frente - 0.08),
            0.064,
            0.072,
            material="madera_oscura",
        )
    )
    piezas.append(
        liston(
            f"{prefijo}_trav_inf_b",
            u(x_izq + 0.14, 0.20, z_fondo + 0.08),
            u(x_der - 0.14, 0.20, z_fondo + 0.08),
            0.064,
            0.072,
            material="madera_oscura",
        )
    )
    if not nicho_desague:
        piezas.append(
            caja(
                f"{prefijo}_repisa",
                u(xc, 0.23, zc),
                (ancho - 0.24, fondo - 0.22, 0.045),
                material="madera_oscura",
            )
        )
    else:
        x_ini_rep = x_izq + 1.35
        piezas.append(
            caja(
                f"{prefijo}_repisa_der",
                u(0.5 * (x_ini_rep + x_der - 0.10), 0.23, zc),
                ((x_der - 0.10) - x_ini_rep, fondo - 0.22, 0.045),
                material="madera_oscura",
            )
        )

    # Frente diferenciado según el oficio del puesto.
    if estilo_frente == "vertical":
        # Tablero interior oscuro para que no se cuelen rendijas de luz en silueta.
        piezas.append(caja(f"{prefijo}_fondo_v", u(xc, 0.56, z_frente - 0.072), (ancho - 0.24, 0.022, y_tapa - 0.24), material="madera_oscura"))
        # Tablas verticales de carpintería de bote (Estanque).
        n_v = 8
        w_v = (ancho - 0.22) / n_v
        for k in range(n_v):
            vx = (x_izq + 0.11) + (k + 0.5) * w_v
            piezas.append(
                caja(
                    f"{prefijo}_tab_v_{k}",
                    u(vx, 0.56, z_frente - 0.045),
                    (w_v - 0.016, 0.042, y_tapa - 0.22),
                    material="madera",
                )
            )
        # Listón horizontal medio oscuro.
        piezas.append(caja(f"{prefijo}_cinta_med", u(xc, 0.55, z_frente - 0.018), (ancho - 0.12, 0.036, 0.055), material="madera_oscura"))
    elif estilo_frente == "abierto":
        # Faldón superior de 2 tablas con estante inferior a la vista (tramo derecho del Fogón).
        for k, yk in enumerate((0.64, 0.83)):
            piezas.append(
                caja(
                    f"{prefijo}_tab_a_{k}",
                    u(xc, yk, z_frente - 0.045),
                    (ancho - 0.14, 0.042, 0.165),
                    material="madera",
                )
            )
    elif estilo_frente == "arcon":
        # Arcón con 3 tablas gruesas, pilastras verticales y nicho abierto a la izquierda para desagüe (Hielo).
        y_bot_f = 0.14
        h_tab = (y_tapa - y_bot_f - 0.04) / 3.0
        for k in range(3):
            yk = y_bot_f + (k + 0.5) * h_tab + k * 0.012
            if nicho_desague and k == 0:
                piezas.append(
                    caja(
                        f"{prefijo}_tab_f_{k}_der",
                        u(0.5 * (-0.95 + x_der - 0.06), yk, z_frente - 0.045),
                        ((x_der - 0.06) - (-0.95), 0.044, h_tab - 0.012),
                        material="madera",
                    )
                )
            else:
                piezas.append(
                    caja(
                        f"{prefijo}_tab_f_{k}",
                        u(xc, yk, z_frente - 0.045),
                        (ancho - 0.14, 0.044, h_tab - 0.012),
                        material="madera",
                    )
                )
        # Molduras verticales de arcón frigorífico.
        for idx_m, mx in enumerate((-1.02, 0.56, 1.54)):
            piezas.append(caja(f"{prefijo}_pil_{idx_m}", u(mx, 0.56, z_frente - 0.016), (0.062, 0.036, 0.68), material="madera_oscura"))
    else:
        # 3 tablones horizontales clásicos con cruces en X en los vanos (Secadero).
        y_bot_f = 0.14
        h_tab = (y_tapa - y_bot_f - 0.04) / 3.0
        for k in range(3):
            yk = y_bot_f + (k + 0.5) * h_tab + k * 0.012
            piezas.append(
                caja(
                    f"{prefijo}_tab_f_{k}",
                    u(xc, yk, z_frente - 0.045),
                    (ancho - 0.14, 0.042, h_tab - 0.012),
                    material="madera",
                    subdiv=(2, 1, 1),
                )
            )
        # Aspas diagonales de carpintería portuaria.
        for bx in (x_izq + 0.65, x_der - 0.65):
            sgn = 1.0 if bx < xc else -1.0
            piezas.append(
                liston(
                    f"{prefijo}_x1_{bx:.1f}",
                    u(bx - 0.42 * sgn, 0.24, z_frente - 0.022),
                    u(bx + 0.42 * sgn, y_tapa - 0.06, z_frente - 0.022),
                    0.044,
                    0.030,
                    material="madera_oscura",
                )
            )
            piezas.append(
                liston(
                    f"{prefijo}_x2_{bx:.1f}",
                    u(bx + 0.42 * sgn, 0.24, z_frente - 0.022),
                    u(bx - 0.42 * sgn, y_tapa - 0.06, z_frente - 0.022),
                    0.044,
                    0.030,
                    material="madera_oscura",
                )
            )

    # Paneles laterales (2 tablones).
    for side_x, tag in ((x_izq + 0.045, "izq"), (x_der - 0.045, "der")):
        for k in range(2):
            yk = 0.34 + k * 0.36
            piezas.append(caja(f"{prefijo}_lat_{tag}_{k}", u(side_x, yk, zc), (0.042, fondo - 0.18, 0.32), material="madera"))

    # Listón superior frontal.
    piezas.append(caja(f"{prefijo}_list_sup", u(xc, y_tapa - 0.03, z_frente - 0.02), (ancho - 0.06, 0.04, 0.065), material="madera_oscura"))

    # Tablero superior de 2 tablones gruesos con ligero vuelo.
    piezas.append(caja(f"{prefijo}_tapa_f", u(xc, alto - 0.032, zc + 0.26), (ancho + 0.06, fondo * 0.50, 0.064), material="madera", subdiv=(2, 1, 1)))
    piezas.append(caja(f"{prefijo}_tapa_b", u(xc, alto - 0.032, zc - 0.25), (ancho + 0.06, fondo * 0.49, 0.064), material="madera", subdiv=(2, 1, 1)))

    # Escuadras y flejes de hierro en las esquinas frontales.
    alturas_fleje = (0.28, 0.62, 0.88) if herrajes_pesados else (0.26, 0.86)
    for lado, tag in ((x_izq + 0.01, "izq"), (x_der - 0.01, "der")):
        sgn = 1.0 if lado < xc else -1.0
        for idx, fy in enumerate(alturas_fleje):
            piezas.append(caja(f"{prefijo}_fleje_f_{tag}_{idx}", u(lado + sgn * 0.09, fy, z_frente - 0.015), (0.18, 0.025, 0.040 if herrajes_pesados else 0.030), material="hierro"))
            piezas.append(caja(f"{prefijo}_fleje_l_{tag}_{idx}", u(lado, fy, z_frente - 0.10), (0.025, 0.18, 0.040 if herrajes_pesados else 0.030), material="hierro"))
    return piezas


# ---------------------------------------------------------------------------
# Piezas escultóricas artesanales (pescados, baldes, hielo escarpado, sierra)
# ---------------------------------------------------------------------------


def pescado_esculpido(
    nombre,
    origen_u,
    largo=0.50,
    alto_cuerpo=0.145,
    grosor=0.056,
    rot_u=(0.0, 0.0, 0.0),
    curva_y=0.0,
    curva_z=0.0,
    material="pescado",
):
    """Pescado esculpido con perfil fusiforme, lomo arqueable, aleta dorsal y cola ahorquillada."""
    bm = bmesh.new()
    estaciones = [
        (0.02, 0.024, 0.018, 0.000),
        (0.18, 0.088, 0.052, 0.007),
        (0.40, 0.100, 0.052, 0.006),
        (0.60, 0.068, 0.034, 0.002),
        (0.76, 0.028, 0.017, 0.000),
    ]
    escala_y = alto_cuerpo / 0.20
    escala_z = grosor / 0.108
    lados = 6

    def pos_espina(t):
        lx = (t - 0.48) * largo
        ly = curva_y * math.sin(t * math.pi) * largo
        lz = curva_z * math.sin(t * math.pi) * largo
        return lx, ly, lz

    anillos = []
    for t, ry_raw, rz_raw, desp_y in estaciones:
        sx, sy, sz = pos_espina(t)
        ry = ry_raw * escala_y
        rz = rz_raw * escala_z
        anillo = []
        for k in range(lados):
            a = 2.0 * math.pi * k / lados
            vy = math.sin(a) * ry + desp_y * escala_y
            vz = math.cos(a) * rz * (0.88 if math.sin(a) > 0 else 1.05)
            anillo.append(bm.verts.new(punto_u((sx, sy + vy, sz + vz), origen_u, rot_u)))
        anillos.append(anillo)

    p_hocico = bm.verts.new(punto_u((pos_espina(-0.025)[0], pos_espina(0.0)[1], pos_espina(0.0)[2]), origen_u, rot_u))
    for k in range(lados):
        nk = (k + 1) % lados
        bm.faces.new((p_hocico, anillos[0][nk], anillos[0][k]))

    for j in range(len(anillos) - 1):
        for k in range(lados):
            nk = (k + 1) % lados
            bm.faces.new((anillos[j][k], anillos[j][nk], anillos[j + 1][nk], anillos[j + 1][k]))

    tx0, ty0, tz0 = pos_espina(0.76)
    p_ped = bm.verts.new(punto_u((tx0 + largo * 0.02, ty0, tz0), origen_u, rot_u))
    for k in range(lados):
        nk = (k + 1) % lados
        bm.faces.new((p_ped, anillos[-1][k], anillos[-1][nk]))

    # Cola ahorquillada pronunciada.
    cola_2d = [
        (tx0 - 0.015 * largo, ty0 + 0.024 * escala_y),
        (tx0 + 0.26 * largo, ty0 + 0.125 * escala_y),
        (tx0 + 0.22 * largo, ty0 + 0.058 * escala_y),
        (tx0 + 0.11 * largo, ty0 + 0.000),
        (tx0 + 0.22 * largo, ty0 - 0.058 * escala_y),
        (tx0 + 0.26 * largo, ty0 - 0.120 * escala_y),
        (tx0 - 0.015 * largo, ty0 - 0.024 * escala_y),
    ]
    ht = max(0.008, grosor * 0.16)
    cola_a = [bm.verts.new(punto_u((px, py, tz0 - ht), origen_u, rot_u)) for px, py in cola_2d]
    cola_b = [bm.verts.new(punto_u((px, py, tz0 + ht), origen_u, rot_u)) for px, py in cola_2d]
    nc = len(cola_2d)
    for k in range(nc):
        nk = (k + 1) % nc
        bm.faces.new((cola_a[k], cola_a[nk], cola_b[nk], cola_b[k]))
    f_ca = bm.faces.new(list(reversed(cola_a)))
    f_cb = bm.faces.new(cola_b)
    bmesh.ops.triangulate(bm, faces=[f_ca, f_cb])

    # Aleta dorsal.
    dx0, dy0, dz0 = pos_espina(0.28)
    dx1, dy1, dz1 = pos_espina(0.56)
    h_dor = 0.105 * escala_y
    aleta_2d = [
        (dx0, dy0 + h_dor * 0.78),
        (dx0 + 0.07 * largo, dy0 + h_dor * 1.62),
        (dx1 + 0.03 * largo, dy1 + h_dor * 1.20),
        (dx1, dy1 + h_dor * 0.62),
    ]
    hd = max(0.006, grosor * 0.13)
    da = [bm.verts.new(punto_u((px, py, 0.5 * (dz0 + dz1) - hd), origen_u, rot_u)) for px, py in aleta_2d]
    db = [bm.verts.new(punto_u((px, py, 0.5 * (dz0 + dz1) + hd), origen_u, rot_u)) for px, py in aleta_2d]
    for k in range(4):
        nk = (k + 1) % 4
        bm.faces.new((da[k], da[nk], db[nk], db[k]))
    bm.faces.new(list(reversed(da)))
    bm.faces.new(db)

    return crear_bm_objeto(nombre, bm, material)


def balde_con_aros(prefijo, base_u, radio_inf=0.14, radio_sup=0.185, alto=0.38, asa_inclinacion=32.0, con_agua=True):
    """Balde de duelas de madera oscura con dos zunchos de hierro, asa arqueada y agua opcional."""
    piezas = []
    bx, by, bz = base_u
    perfil = [
        (radio_inf * 0.92, 0.00),
        (radio_inf, 0.02),
        (radio_sup, alto),
        (radio_sup * 0.87, alto),
        (radio_inf * 0.84, 0.04),
    ]
    piezas.append(revolucion(f"{prefijo}_cuerpo", perfil, u(bx, by, bz), lados=8, material="madera_oscura"))
    for idx, frac in enumerate((0.26, 0.78)):
        r_aro = radio_inf + (radio_sup - radio_inf) * frac + 0.009
        y_aro = by + alto * frac
        pts_aro = [
            u(bx + math.cos(2.0 * math.pi * k / 8) * r_aro, y_aro, bz + math.sin(2.0 * math.pi * k / 8) * r_aro)
            for k in range(8)
        ]
        piezas.append(tubo_curvo(f"{prefijo}_aro_{idx}", pts_aro, 0.011, lados=4, material="hierro", cerrar=True))
    ang_rad = math.radians(asa_inclinacion)
    pts_asa = []
    for k in range(6):
        a = math.pi * k / 5.0
        lx = -math.cos(a) * (radio_sup + 0.015)
        h_asa = math.sin(a) * (radio_sup * 1.15)
        ly = alto - 0.02 + h_asa * math.cos(ang_rad)
        lz = h_asa * math.sin(ang_rad)
        pts_asa.append(u(bx + lx, by + ly, bz + lz))
    piezas.append(tubo_curvo(f"{prefijo}_asa", pts_asa, 0.009, lados=4, material="hierro"))

    if con_agua:
        r_ag = radio_inf + (radio_sup - radio_inf) * 0.82 - 0.018
        piezas.append(cilindro(f"{prefijo}_agua", u(bx, by + alto * 0.80, bz), 0.022, r_ag, r_ag, lados=8, material="agua"))
    return piezas


def bloque_hielo_escarpado(nombre, centro_u, tamano_u, rot_u=(0.0, 0.0, 0.0), sesgo_top=(0.35, -0.15), semilla=1):
    """Bloque de hielo escarpado en cuña/prisma cristalino partido a cincel (nunca una caja plana)."""
    bm = bmesh.new()
    sx, sy, sz = tamano_u
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    tx_s, tz_s = sesgo_top

    # Base hexagonal asimétrica con caras biseladas en ángulo agudo.
    esquinas_xz = [
        (-hx * 1.02, -hz * 0.58),
        (-hx * 0.34, -hz * 1.00),
        (hx * 0.78, -hz * 0.86),
        (hx * 1.04, hz * 0.22),
        (hx * 0.36, hz * 1.02),
        (-hx * 0.86, hz * 0.76),
    ]

    inf = []
    sup = []
    for i, (px, pz) in enumerate(esquinas_xz):
        f = 1.0 + 0.09 * math.sin(i * 2.3 + semilla * 1.7)
        # Plano de clivaje escarpado: un lado alto en pico/cuña y el opuesto cortado en bisel.
        escala_sup = 0.68 + 0.14 * math.sin(i * 1.9 + semilla)
        dy_corte = hy * (tx_s * (px / max(hx, 1e-4)) + tz_s * (pz / max(hz, 1e-4)) + 0.18 * math.cos(i * 2.1 + semilla))
        desp_x = hx * 0.16 * tx_s
        inf.append(bm.verts.new(punto_u((px * f, -hy, pz * f), centro_u, rot_u)))
        sup.append(bm.verts.new(punto_u((px * escala_sup + desp_x, hy + dy_corte, pz * escala_sup), centro_u, rot_u)))

    n = len(esquinas_xz)
    for i in range(n):
        ni = (i + 1) % n
        bm.faces.new((inf[i], inf[ni], sup[ni], sup[i]))

    f_inf = bm.faces.new(list(reversed(inf)))
    bmesh.ops.triangulate(bm, faces=[f_inf])

    # Cresta cristalina desplazada (cara superior quebrada en dos planos inclinados).
    v_cresta = bm.verts.new(
        punto_u(
            (hx * 0.34 * (1.0 if tx_s >= 0 else -1.0), hy * (1.36 + 0.15 * abs(tx_s)), hz * 0.12 * math.sin(semilla)),
            centro_u,
            rot_u,
        )
    )
    for i in range(n):
        ni = (i + 1) % n
        bm.faces.new((sup[i], sup[ni], v_cresta))

    return crear_bm_objeto(nombre, bm, "hielo")


def sierra_de_hielo(prefijo, origen_u, rot_u=(0.0, 0.0, 0.0), largo_hoja=1.02):
    """Sierra dentada de hielo 1890: lomo ahusado convexo + 5 dientes triangulares afilados al cielo (+X) + mango en T."""
    piezas = []
    g = 0.011

    def agregar_prisma_u(nombre_p, pts_2d, material_p="hierro"):
        bm = bmesh.new()
        ca = [bm.verts.new(punto_u((px, py, -g), origen_u, rot_u)) for px, py in pts_2d]
        cb = [bm.verts.new(punto_u((px, py, g), origen_u, rot_u)) for px, py in pts_2d]
        n = len(pts_2d)
        for i in range(n):
            ni = (i + 1) % n
            bm.faces.new((ca[i], ca[ni], cb[ni], cb[i]))
        bm.faces.new(list(reversed(ca)))
        bm.faces.new(cb)
        return crear_bm_objeto(nombre_p, bm, material_p)

    # 1. Hoja base convexa ahusada (lomo en -X, base de dientes en +X).
    piezas.append(
        agregar_prisma_u(
            f"{prefijo}_hoja",
            [(-0.024, 0.0), (0.020, 0.0), (0.048, largo_hoja), (-0.064, largo_hoja)],
            "hierro",
        )
    )
    # 2. Cinco dientes triangulares independientes y muy legibles en +X (cielo abierto).
    for k in range(5):
        t_sup = 0.92 - k * 0.165
        t_inf = t_sup - 0.135
        t_punta = t_sup - 0.072
        x_base_sup = 0.020 + 0.028 * t_sup
        x_base_inf = 0.020 + 0.028 * t_inf
        x_punta = 0.5 * (x_base_sup + x_base_inf) + 0.088
        piezas.append(
            agregar_prisma_u(
                f"{prefijo}_diente_{k}",
                [
                    (x_base_inf - 0.008, largo_hoja * t_inf),
                    (x_punta, largo_hoja * t_punta),
                    (x_base_sup - 0.008, largo_hoja * t_sup),
                ],
                "hierro",
            )
        )

    # 3. Cuello metálico y mango en T de madera oscura arriba.
    piezas.append(
        liston(
            f"{prefijo}_cuello",
            punto_u((-0.01, largo_hoja - 0.02, 0.0), origen_u, rot_u),
            punto_u((-0.01, largo_hoja + 0.15, 0.0), origen_u, rot_u),
            0.030,
            0.024,
            material="hierro",
        )
    )
    piezas.append(
        liston(
            f"{prefijo}_mango_T",
            punto_u((-0.18, largo_hoja + 0.15, 0.0), origen_u, rot_u),
            punto_u((0.16, largo_hoja + 0.15, 0.0), origen_u, rot_u),
            0.042,
            0.036,
            material="madera_oscura",
        )
    )
    return piezas


# ---------------------------------------------------------------------------
# PUESTO 1: SECADERO («Seca el pescado»)
# ---------------------------------------------------------------------------


def construir_secadero():
    limpiar_escena()
    piezas = []

    # 1. Carpintería de tablones horizontales con aspas en X, postes ligeramente abiertos y toldo clásico con ondas.
    piezas.extend(mostrador_carpinteria("sec_most", abrir_patas=0.055, estilo_frente="horizontal"))
    piezas.extend(
        estructura_postes_y_vigas(
            "sec_est",
            y_frente=2.87,
            y_fondo=3.36,
            estilo_voluta="s",
            remate="bola",
            inclinar_postes_x=0.035,
        )
    )
    toldo_p, _ = construir_toldo(
        "sec_toldo",
        y_fondo=3.40,
        y_frente=2.90,
        arqueo=0.05,
        pandeo=0.030,
        estilo_feston="ondas",
        feston_centro=0.115,
        feston_alas=0.19,
        ondas_feston=7,
        semilla=1,
    )
    piezas.extend(toldo_p)

    # 2. Gran bastidor de secado (lado izquierdo-centro: x in [-1.95, +0.55], y in [1.0, 2.30], z ≈ 0.85).
    bastidor = []
    pts_pi = [u(-1.90, 0.98, 0.84), u(-1.93, 1.42, 0.86), u(-1.91, 1.90, 0.85), u(-1.94, 2.30, 0.84)]
    bastidor.append(tubo_curvo("sec_bast_pi", pts_pi, [0.044, 0.040, 0.036, 0.031], lados=6, material="madera_oscura"))
    pts_pd = [u(0.50, 0.98, 0.86), u(0.53, 1.38, 0.84), u(0.51, 1.82, 0.86), u(0.54, 2.20, 0.85)]
    bastidor.append(tubo_curvo("sec_bast_pd", pts_pd, [0.042, 0.038, 0.035, 0.030], lados=6, material="madera_oscura"))
    bastidor.append(liston("sec_puntal_izq", u(-1.82, 0.98, 0.54), u(-1.86, 1.94, 0.56), 0.048, 0.048, material="madera_oscura"))
    bastidor.append(liston("sec_puntal_der", u(0.42, 0.98, 0.56), u(0.45, 1.86, 0.58), 0.048, 0.048, material="madera_oscura"))
    bastidor.append(liston("sec_rio_izq", u(-1.91, 1.72, 0.85), u(-1.85, 1.78, 0.56), 0.036, 0.036, material="madera"))
    bastidor.append(liston("sec_rio_der", u(0.52, 1.66, 0.85), u(0.44, 1.72, 0.57), 0.036, 0.036, material="madera"))

    pts_tr1 = [u(-2.06, 2.22, 0.84), u(-1.30, 2.18, 0.86), u(-0.45, 2.13, 0.85), u(0.64, 2.11, 0.86)]
    bastidor.append(tubo_curvo("sec_trav_sup", pts_tr1, 0.030, lados=6, material="madera"))
    pts_tr2 = [u(-1.95, 1.88, 0.56), u(-1.10, 1.84, 0.58), u(-0.20, 1.82, 0.56), u(0.56, 1.80, 0.58)]
    bastidor.append(tubo_curvo("sec_trav_inf", pts_tr2, 0.027, lados=6, material="madera"))

    for idx, (ax, ay, az) in enumerate(
        ((-1.92, 2.20, 0.84), (0.52, 2.11, 0.85), (-1.85, 1.87, 0.56), (0.44, 1.81, 0.57))
    ):
        pts_am = [u(ax + math.cos(k * 1.1) * 0.048, ay + (k - 2.5) * 0.012, az + math.sin(k * 1.1) * 0.048) for k in range(6)]
        bastidor.append(tubo_curvo(f"sec_amarre_{idx}", pts_am, 0.011, lados=4, material="cuerda"))
    piezas.extend(bastidor)

    # 3. Siete pescados secos esculpidos colgados a alturas y ángulos distintos.
    peces_specs = [
        (-1.62, 2.20, 0.85, 0.14, 0.54, 0.152, -8.0, 12.0, 0.04),
        (-1.02, 2.17, 0.86, 0.22, 0.62, 0.168, 6.0, -16.0, -0.05),
        (-0.38, 2.14, 0.85, 0.12, 0.48, 0.142, -10.0, 22.0, 0.05),
        (0.22, 2.12, 0.86, 0.19, 0.56, 0.156, 9.0, -10.0, -0.04),
        (-1.34, 1.85, 0.57, 0.12, 0.50, 0.146, 7.0, 18.0, 0.05),
        (-0.70, 1.83, 0.57, 0.16, 0.52, 0.150, -6.0, -20.0, -0.04),
        (-0.06, 1.81, 0.57, 0.11, 0.46, 0.136, 11.0, 14.0, 0.04),
    ]
    for idx, (px, y_bar, pz, c_len, largo, alto_c, vaiven, giro_y, curv) in enumerate(peces_specs):
        y_cola = y_bar - c_len
        pts_cuerda = [
            u(px, y_bar + 0.015, pz),
            u(px + math.sin(math.radians(vaiven)) * c_len * 0.45, y_bar - c_len * 0.5, pz + 0.008),
            u(px + math.sin(math.radians(vaiven)) * c_len, y_cola, pz),
        ]
        piezas.append(tubo_curvo(f"sec_cuerda_{idx}", pts_cuerda, 0.008, lados=4, material="cuerda"))
        xc_p = px + math.sin(math.radians(vaiven)) * (c_len + largo * 0.48)
        yc_p = y_cola - math.cos(math.radians(vaiven)) * (largo * 0.48)
        piezas.append(
            pescado_esculpido(
                f"sec_pescado_{idx}",
                (xc_p, yc_p, pz),
                largo=largo,
                alto_cuerpo=alto_c,
                grosor=0.048,
                rot_u=(0.0, giro_y, 90.0 + vaiven),
                curva_y=curv,
                material="pescado",
            )
        )

    # 4. Caja de sal gruesa con pala a la derecha del mostrador.
    sx, sy, sz = 1.48, 1.00, 0.72
    piezas.append(caja("sec_sal_fondo", u(sx, sy + 0.025, sz), (0.76, 0.58, 0.04), material="madera_oscura"))
    for k, (ox, oz, w, d) in enumerate(((0.0, 0.27, 0.76, 0.04), (0.0, -0.27, 0.76, 0.04), (-0.36, 0.0, 0.04, 0.52), (0.36, 0.0, 0.04, 0.52))):
        piezas.append(caja(f"sec_sal_pared_{k}", u(sx + ox, sy + 0.145, sz + oz), (w, d, 0.22), material="madera"))
    piezas.append(
        esfera_organica("sec_sal_monticulo", u(sx - 0.02, sy + 0.23, sz), (0.33, 0.23, 0.14), seg_u=7, seg_v=4, material="piedra_clara", ruido=0.14, semilla=7)
    )
    piezas.append(liston("sec_pala_mango", u(sx + 0.04, sy + 0.28, sz + 0.02), u(sx + 0.28, sy + 0.50, sz + 0.10), 0.026, 0.022, material="madera_oscura"))
    piezas.append(caja("sec_pala_cazo", u(sx + 0.01, sy + 0.26, sz + 0.01), (0.12, 0.09, 0.05), material="madera", rot_deg=(12.0, -32.0, 18.0)))

    # 5. Red de pesca recogida con boyas y madeja de cuerda colgada del poste izquierdo.
    piezas.append(liston("sec_gancho_red", u(-2.22, 2.04, 1.10), u(-2.38, 2.08, 1.18), 0.024, 0.024, material="hierro"))
    rej_red = []
    for i in range(6):
        ti = i / 5.0
        fila = []
        for j in range(5):
            tj = j / 4.0
            huso = 0.05 + 0.24 * math.sin(tj * math.pi * 0.85) + 0.05 * tj
            ang = (ti - 0.5) * 1.5
            rx = -2.32 - math.sin(ang) * huso * 0.65 - 0.06 * math.sin(tj * math.pi)
            rz = 1.15 + math.cos(ang) * huso * 0.52 + 0.03 * math.sin(ti * 4.0 * math.pi) * tj
            ry = 2.04 - 0.94 * tj + 0.04 * math.sin(ti * 3.0 * math.pi) * tj
            fila.append(u(rx, ry, rz))
        rej_red.append(fila)
    piezas.append(lamina_curva("sec_red_colgada", rej_red, material="red", grosor=0.018))
    for idx, (bx_r, by_r, bz_r) in enumerate(((-2.42, 1.72, 1.24), (-2.46, 1.44, 1.22), (-2.40, 1.18, 1.18))):
        piezas.append(
            esfera_organica(f"sec_boya_{idx}", u(bx_r, by_r, bz_r), (0.038, 0.036, 0.048), seg_u=6, seg_v=4, material="madera_oscura", ruido=0.08, semilla=idx + 12)
        )
    pts_rollo = [u(-2.28 + math.cos(2.0 * math.pi * k / 10) * 0.045, 1.62 + math.sin(2.0 * math.pi * k / 10) * 0.16, 1.00 + math.cos(2.0 * math.pi * k / 10) * 0.13) for k in range(10)]
    piezas.append(tubo_curvo("sec_cuerda_rollo", pts_rollo, 0.018, lados=4, material="cuerda", cerrar=True))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=1.9, semilla=11, proteger_suelo=True, inclinar_xy=(0.008, -0.004))

    verificar_puesto("puesto_secadero", piezas)
    return exportar_modelo(piezas, "Puestos/puesto_secadero.fbx", max_tris=MAX_TRIS, angulo_arista=46.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# PUESTO 2: ESTANQUE («Lo trae vivo»)
# ---------------------------------------------------------------------------


def construir_estanque():
    limpiar_escena()
    piezas = []

    # 1. Mostrador de tablas verticales de carpintería de bote, postes náuticos y toldo arqueado tenso.
    piezas.extend(mostrador_carpinteria("est_most", abrir_patas=0.032, estilo_frente="vertical", herrajes_pesados=True))
    piezas.extend(
        estructura_postes_y_vigas(
            "est_est",
            y_frente=2.84,
            y_fondo=3.32,
            estilo_voluta="ola",
            remate="nautico",
            inclinar_postes_x=-0.025,  # Ligero estrechamiento hacia arriba (silueta propia).
        )
    )
    toldo_p, _ = construir_toldo(
        "est_toldo",
        y_fondo=3.35,
        y_frente=2.84,
        arqueo=0.16,  # Bóveda de paraguas (ig-luna-y-paraguas) con bordes más bajos.
        pandeo=0.018,
        estilo_feston="tenso",
        feston_centro=0.085,
        feston_alas=0.16,
        ondas_feston=6,
        semilla=2,
    )
    piezas.extend(toldo_p)

    # 2. Tina/estanque elevado de duelas de madera oscura y zunchos de hierro.
    txc, tzc = -0.80, 0.70
    y0_t, y1_t = 0.99, 1.56
    largo_rect = 1.38
    radio_base = 0.39
    radio_boca = 0.44

    def contorno_estadio(s_frac, radio, n_per_arc=7):
        pts = []
        half_l = largo_rect * 0.5 * s_frac
        for k in range(n_per_arc):
            a = -0.5 * math.pi + math.pi * k / (n_per_arc - 1)
            pts.append((txc + half_l + math.cos(a) * radio, tzc + math.sin(a) * radio))
        for k in range(n_per_arc):
            a = 0.5 * math.pi + math.pi * k / (n_per_arc - 1)
            pts.append((txc - half_l + math.cos(a) * radio, tzc + math.sin(a) * radio))
        return pts

    c_inf_ext = contorno_estadio(0.96, radio_base)
    c_sup_ext = contorno_estadio(1.00, radio_boca)
    c_sup_int = contorno_estadio(0.96, radio_boca - 0.065)
    c_inf_int = contorno_estadio(0.92, radio_base - 0.065)
    n_c = len(c_inf_ext)

    bm_tina = bmesh.new()
    v_ie = [bm_tina.verts.new(u(px, y0_t, pz)) for px, pz in c_inf_ext]
    v_se = [bm_tina.verts.new(u(px, y1_t, pz)) for px, pz in c_sup_ext]
    v_si = [bm_tina.verts.new(u(px, y1_t, pz)) for px, pz in c_sup_int]
    v_ii = [bm_tina.verts.new(u(px, y0_t + 0.08, pz)) for px, pz in c_inf_int]

    for i in range(n_c):
        ni = (i + 1) % n_c
        bm_tina.faces.new((v_ie[i], v_ie[ni], v_se[ni], v_se[i]))
        bm_tina.faces.new((v_se[i], v_se[ni], v_si[ni], v_si[i]))
        bm_tina.faces.new((v_si[i], v_si[ni], v_ii[ni], v_ii[i]))
    f_fe = bm_tina.faces.new(list(reversed(v_ie)))
    f_fi = bm_tina.faces.new(v_ii)
    bmesh.ops.triangulate(bm_tina, faces=[f_fe, f_fi])
    piezas.append(crear_bm_objeto("est_tina_duelas", bm_tina, "madera_oscura"))

    for idx, frac in enumerate((0.25, 0.78)):
        y_z = y0_t + (y1_t - y0_t) * frac
        r_z = radio_base + (radio_boca - radio_base) * frac + 0.015
        s_z = 0.96 + 0.04 * frac
        pts_z = [u(px, y_z, pz) for px, pz in contorno_estadio(s_z, r_z)]
        piezas.append(tubo_curvo(f"est_zuncho_{idx}", pts_z, 0.016, lados=4, material="hierro", cerrar=True, escala_ab=(0.7, 1.5)))
        piezas.append(caja(f"est_hebilla_{idx}", u(txc + 0.05, y_z, tzc + r_z + 0.012), (0.09, 0.032, 0.055), material="hierro"))

    # 3. Superficie de agua ondulada dentro de la tina.
    rej_agua = []
    nu_a, nv_a = 9, 5
    for i in range(nu_a):
        ti = i / (nu_a - 1)
        x = txc - 1.00 + 2.00 * ti
        dist_ext = max(0.0, abs(x - txc) - largo_rect * 0.46)
        r_local = math.sqrt(max(0.02, (radio_boca - 0.075) ** 2 - dist_ext * dist_ext))
        fila = []
        for j in range(nv_a):
            tj = j / (nv_a - 1)
            z = tzc - r_local + 2.0 * r_local * tj
            d1 = math.hypot(x - (-0.84), z - 0.72)
            d2 = math.hypot(x - (-1.46), z - 0.65)
            ola = 0.024 * math.cos(d1 * 12.0) * math.exp(-d1 * 1.3) + 0.018 * math.cos(d2 * 13.0) * math.exp(-d2 * 1.5)
            fila.append(u(x, 1.49 + ola, z))
        rej_agua.append(fila)
    piezas.append(lamina_curva("est_agua_ondulada", rej_agua, material="agua", grosor=0.024))

    # 4. Tres peces vivos ~35 % más grandes y erguidos saltando bien despegados del borde en silueta negra.
    peces_vivos = [
        # Pez héroe saltando alto en gran arco sobre el centro de la tina (aire limpio bajo el vientre).
        ("est_pez_salto_1", (-0.78, 2.06, 0.72), 0.76, 0.215, 0.084, (0.0, -10.0, -28.0), 0.29),
        # Segundo pez surgiendo erguido en diagonal a la izquierda (despejado del aro del salabre).
        ("est_pez_salto_2", (-1.38, 1.90, 0.66), 0.62, 0.180, 0.072, (0.0, 18.0, 38.0), 0.26),
        # Tercer pez saltando en arco opuesto a la derecha de la tina.
        ("est_pez_salto_3", (-0.10, 1.88, 0.78), 0.60, 0.175, 0.068, (0.0, 162.0, -30.0), 0.25),
    ]
    for nom, pos, largo, alto_c, gros, rot_p, curv in peces_vivos:
        piezas.append(
            pescado_esculpido(
                nom,
                pos,
                largo=largo,
                alto_cuerpo=alto_c,
                grosor=gros,
                rot_u=rot_p,
                curva_y=curv,
                material="pescado",
            )
        )

    # Tres crestas de salpicadura en arco acompañando los saltos.
    for idx, (ox, oz, yaw) in enumerate(((-0.96, 0.74, 15.0), (-1.42, 0.66, -24.0), (-0.22, 0.76, 165.0))):
        pts_salp = [
            punto_u((-0.16, 0.0, 0.0), (ox, 1.50, oz), (0.0, yaw, 0.0)),
            punto_u((-0.05, 0.12, 0.02), (ox, 1.50, oz), (0.0, yaw, 0.0)),
            punto_u((0.06, 0.14, 0.01), (ox, 1.50, oz), (0.0, yaw, 0.0)),
            punto_u((0.16, 0.02, -0.02), (ox, 1.50, oz), (0.0, yaw, 0.0)),
        ]
        piezas.append(tubo_curvo(f"est_salpicadura_{idx}", pts_salp, [0.020, 0.036, 0.028, 0.012], lados=5, material="agua"))

    # 5. Salabardo / jamo de mango largo más alto y rotundo en silueta (aro grande separado de los peces).
    aro_cx, aro_cy, aro_cz = -2.04, 2.44, 1.06
    aro_rx, aro_ry = 0.27, 0.22
    aro_rot = (44.0, -14.0, -18.0)
    a_union = math.radians(-115.0)
    p_union_rel = rotar_u((math.cos(a_union) * aro_rx, math.sin(a_union) * aro_ry, 0.0), *aro_rot)
    p_union = (aro_cx + p_union_rel[0], aro_cy + p_union_rel[1], aro_cz + p_union_rel[2])

    pts_mango = [
        u(-2.50, 0.00, 0.90),
        u(-2.40, 0.78, 0.96),
        u(-2.28, 1.54, 1.01),
        u(p_union[0], p_union[1], p_union[2]),
    ]
    piezas.append(tubo_curvo("est_jamo_mango", pts_mango, [0.027, 0.025, 0.023, 0.021], lados=6, material="madera"))
    p_casq_inf = (
        p_union[0] + (-2.28 - p_union[0]) * 0.24,
        p_union[1] + (1.54 - p_union[1]) * 0.24,
        p_union[2] + (1.01 - p_union[2]) * 0.24,
    )
    piezas.append(tubo_curvo("est_jamo_casq", [u(*p_casq_inf), u(*p_union)], 0.028, lados=6, material="hierro"))

    pts_aro = []
    n_aro = 10
    for k in range(n_aro):
        a = 2.0 * math.pi * k / n_aro
        p_rot = rotar_u((math.cos(a) * aro_rx, math.sin(a) * aro_ry, 0.0), *aro_rot)
        pts_aro.append(u(aro_cx + p_rot[0], aro_cy + p_rot[1], aro_cz + p_rot[2]))
    piezas.append(tubo_curvo("est_jamo_aro", pts_aro, 0.019, lados=4, material="hierro", cerrar=True))

    # Bolsa cónica honda de red colgando desde el aro (con aire limpio respecto al pez izquierdo).
    bm_bolsa = bmesh.new()
    anillos_bolsa = []
    for j in range(4):
        tj = j / 3.0
        escala_r = 1.0 - 0.72 * (tj ** 1.25)
        caida_y = -0.34 * (tj ** 1.15)
        desp_x = 0.04 * tj
        anillo = []
        for k in range(n_aro):
            a = 2.0 * math.pi * k / n_aro
            p_rot = rotar_u((math.cos(a) * aro_rx * escala_r, math.sin(a) * aro_ry * escala_r, 0.0), *aro_rot)
            anillo.append(bm_bolsa.verts.new(u(aro_cx + p_rot[0] + desp_x, aro_cy + p_rot[1] + caida_y, aro_cz + p_rot[2] - 0.04 * tj)))
        anillos_bolsa.append(anillo)
    p_fondo_red = bm_bolsa.verts.new(u(aro_cx + 0.06, aro_cy - 0.44, aro_cz - 0.05))
    for j in range(len(anillos_bolsa) - 1):
        for k in range(n_aro):
            nk = (k + 1) % n_aro
            bm_bolsa.faces.new((anillos_bolsa[j][k], anillos_bolsa[j][nk], anillos_bolsa[j + 1][nk], anillos_bolsa[j + 1][k]))
    for k in range(n_aro):
        nk = (k + 1) % n_aro
        bm_bolsa.faces.new((anillos_bolsa[-1][k], anillos_bolsa[-1][nk], p_fondo_red))
    bmesh.ops.solidify(bm_bolsa, geom=list(bm_bolsa.faces), thickness=0.015)
    piezas.append(crear_bm_objeto("est_jamo_bolsa", bm_bolsa, "red"))

    # 6. Balde de madera con aros de hierro al pie derecho + caja de listones con tapa entreabierta.
    piezas.extend(balde_con_aros("est_balde", (1.68, 0.0, 1.36), radio_inf=0.15, radio_sup=0.20, alto=0.42, asa_inclinacion=38.0, con_agua=True))
    cx_r, cz_r = 1.26, 0.72
    piezas.append(caja("est_caja_base", u(cx_r, 1.025, cz_r), (0.72, 0.52, 0.045), material="madera_oscura"))
    for idx, (ox, oz, w, d) in enumerate(((0.0, 0.24, 0.72, 0.036), (0.0, -0.24, 0.72, 0.036), (-0.34, 0.0, 0.036, 0.46), (0.34, 0.0, 0.036, 0.46))):
        piezas.append(caja(f"est_caja_b1_{idx}", u(cx_r + ox, 1.09, cz_r + oz), (w, d, 0.095), material="madera"))
        piezas.append(caja(f"est_caja_b2_{idx}", u(cx_r + ox, 1.21, cz_r + oz), (w, d, 0.095), material="madera"))
    piezas.append(caja("est_caja_tapa", u(cx_r + 0.14, 1.30, cz_r - 0.04), (0.68, 0.48, 0.032), material="madera_oscura", rot_deg=(0.0, -14.0, 10.0)))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.0, semilla=23, proteger_suelo=True, inclinar_xy=(-0.007, -0.004))

    verificar_puesto("puesto_estanque", piezas)
    return exportar_modelo(piezas, "Puestos/puesto_estanque.fbx", max_tris=MAX_TRIS, angulo_arista=46.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# PUESTO 3: FOGÓN («Lo fríe»)
# ---------------------------------------------------------------------------


def construir_fogon():
    limpiar_escena()
    piezas = []

    # 1. Mitad derecha con estante abierto a la vista + mitad izquierda de mampostería/ladrillo.
    piezas.extend(mostrador_carpinteria("fog_most_der", x_izq=-0.08, x_der=2.20, abrir_patas=0.035, estilo_frente="abierto"))
    piezas.append(caja("fog_ala_izq_tapa", u(-1.98, 0.96, 0.70), (0.48, 0.98, 0.07), material="madera"))
    piezas.append(liston("fog_ala_pata_f", u(-2.15, 0.0, 1.12), u(-2.12, 0.94, 1.10), 0.085, 0.085, material="madera_oscura"))
    piezas.append(liston("fog_ala_pata_b", u(-2.15, 0.0, 0.26), u(-2.12, 0.94, 0.28), 0.085, 0.085, material="madera_oscura"))
    piezas.append(caja("fog_ala_repisa", u(-1.96, 0.28, 0.70), (0.42, 0.84, 0.045), material="madera_oscura"))

    # Base de mampostería / ladrillo del fogón (x in [-1.75, -0.05], y in [0, 1.12], z in [0.22, 1.20]).
    piezas.append(caja("fog_piedra_zocalo", u(-0.90, 0.08, 0.71), (1.72, 1.00, 0.16), material="piedra"))
    piezas.append(caja("fog_piedra_izq", u(-1.46, 0.56, 0.71), (0.58, 0.96, 0.82), material="piedra"))
    piezas.append(caja("fog_piedra_der", u(-0.34, 0.56, 0.71), (0.58, 0.96, 0.82), material="piedra"))
    piezas.append(caja("fog_piedra_fondo", u(-0.90, 0.52, 0.36), (0.62, 0.26, 0.74), material="piedra"))
    piezas.append(caja("fog_piedra_dintel", u(-0.90, 0.88, 0.71), (0.62, 0.98, 0.22), material="piedra"))
    piezas.append(caja("fog_losa_sup", u(-0.90, 1.06, 0.71), (1.76, 1.04, 0.12), material="piedra_clara"))
    for idx, (lx, ly) in enumerate(((-1.74, 0.32), (-1.74, 0.64), (-0.06, 0.46), (-0.06, 0.78))):
        piezas.append(caja(f"fog_sillar_{idx}", u(lx, ly, 0.98), (0.08, 0.26, 0.16), material="piedra_clara"))
    for idx, (ax, ay, arot) in enumerate(((-1.12, 0.80, -22.0), (-0.90, 0.85, 0.0), (-0.68, 0.80, 22.0))):
        piezas.append(caja(f"fog_dovela_{idx}", u(ax, ay, 1.19), (0.21, 0.07, 0.11), material="piedra_clara", rot_deg=(0.0, arot, 0.0)))
    for idx, (ox, oy, rot_z) in enumerate(((-0.98, 0.22, 6.0), (-0.82, 0.22, -8.0), (-0.90, 0.32, 3.0))):
        piezas.append(cilindro(f"fog_lena_{idx}", u(ox, oy, 0.52), 0.56, 0.058, 0.050, lados=6, material="madera_oscura", rot_deg=(-90.0, 0.0, rot_z)))

    # 2. Postes robustos con celosía industrial y toldo más bajo con festón en puntas callejeras (sin chapa negra).
    piezas.extend(
        estructura_postes_y_vigas(
            "fog_est",
            y_frente=2.88,
            y_fondo=3.37,
            estilo_voluta="forja",
            remate="industrial",
            radio_poste=0.048,
        )
    )
    toldo_p, altura_lona = construir_toldo(
        "fog_toldo",
        y_fondo=3.41,
        y_frente=2.91,
        arqueo=0.025,
        pandeo=0.022,
        estilo_feston="puntas",
        feston_centro=0.105,
        feston_alas=0.17,
        ondas_feston=8,
        semilla=3,
    )
    piezas.extend(toldo_p)

    # 3. Caldero / paila ancha de hierro fundido sobre el fogón + asas + espumadera diagonal.
    cx, cy, cz = -0.92, 1.11, 0.72
    perfil_paila = [
        (0.28, 0.00), (0.42, 0.04), (0.51, 0.15), (0.54, 0.27),
        (0.57, 0.31), (0.53, 0.33), (0.49, 0.27), (0.41, 0.10), (0.25, 0.05),
    ]
    piezas.append(revolucion("fog_caldero", perfil_paila, u(cx, cy, cz), lados=10, material="hierro"))
    for lado, tag in ((-1.0, "izq"), (1.0, "der")):
        pts_asa = [
            u(cx + lado * 0.52, cy + 0.25, cz - 0.10),
            u(cx + lado * 0.65, cy + 0.31, cz - 0.06),
            u(cx + lado * 0.65, cy + 0.31, cz + 0.06),
            u(cx + lado * 0.52, cy + 0.25, cz + 0.10),
        ]
        piezas.append(tubo_curvo(f"fog_asa_{tag}", pts_asa, 0.019, lados=4, material="hierro"))

    pts_cuch = [u(cx + 0.08, cy + 0.18, cz + 0.04), u(cx + 0.36, cy + 0.44, cz + 0.12), u(cx + 0.66, cy + 0.70, cz + 0.18), u(cx + 0.70, cy + 0.75, cz + 0.15)]
    piezas.append(tubo_curvo("fog_espumadera_mango", pts_cuch, [0.014, 0.015, 0.016, 0.012], lados=4, material="hierro"))
    piezas.append(cilindro("fog_espumadera_cazo", u(cx + 0.02, cy + 0.16, cz + 0.03), 0.028, 0.105, 0.115, lados=8, material="hierro", rot_deg=(24.0, -34.0, 0.0)))

    # 4. Campana cónica + chimenea acodada/torcida con collarín cónico ajustado (sin chapa cuadrada negra).
    hx, hy, hz = -0.96, 1.88, 0.66
    perfil_camp = [(0.56, 0.00), (0.52, 0.05), (0.42, 0.17), (0.26, 0.36), (0.14, 0.50)]
    piezas.append(revolucion("fog_campana", perfil_camp, u(hx, hy, hz), lados=10, material="hierro"))
    piezas.append(liston("fog_susp_f", u(hx + 0.36, hy + 0.14, hz + 0.24), u(hx + 0.36, 2.88, 1.10), 0.018, 0.018, material="hierro"))
    piezas.append(liston("fog_susp_b", u(hx - 0.34, hy + 0.14, hz - 0.22), u(hx - 0.34, 3.35, -0.72), 0.018, 0.018, material="hierro"))

    # Tubo de chimenea acodado saliendo sobre el toldo hasta y ≈ 3.60 m.
    y_paso = altura_lona(-1.25, 0.45)
    pts_chim = [
        u(-0.96, 2.34, 0.66),
        u(-1.04, 2.54, 0.59),
        u(-1.20, 2.74, 0.50),
        u(-1.26, 2.98, 0.45),
        u(-1.25, y_paso + 0.10, 0.45),
        u(-1.28, 3.44, 0.46),
        u(-1.25, 3.60, 0.45),
    ]
    rads_chim = [0.142, 0.132, 0.126, 0.124, 0.122, 0.125, 0.136]
    piezas.append(tubo_curvo("fog_chimenea_tubo", pts_chim, rads_chim, lados=8, material="hierro"))

    # Collarín cónico/octogonal ajustado abrazando el tubo justo en su salida por la tela del toldo.
    piezas.append(
        revolucion(
            "fog_collar_toldo",
            [(0.23, -0.025), (0.21, 0.015), (0.16, 0.085), (0.135, 0.145)],
            u(-1.25, y_paso + 0.005, 0.45),
            lados=8,
            material="hierro",
            rot_deg=(-12.0, 0.0, 0.0),
        )
    )
    for idx, (kx, ky, kz) in enumerate(((-1.12, 2.64, 0.54), (-1.26, 3.38, 0.45))):
        piezas.append(cilindro(f"fog_anillo_chim_{idx}", u(kx, ky, kz), 0.045, 0.146, 0.146, lados=8, material="hierro"))
    # Sombrerete cónico inclinado sobre la boca de la chimenea (y ≈ 3.70..3.81 m).
    piezas.append(cilindro("fog_sombrerete", u(-1.24, 3.70, 0.45), 0.12, 0.22, 0.03, lados=8, material="hierro", rot_deg=(5.0, -7.0, 0.0)))
    for k in range(3):
        a = 2.0 * math.pi * k / 3.0
        piezas.append(
            liston(
                f"fog_pata_somb_{k}",
                u(-1.25 + math.cos(a) * 0.12, 3.58, 0.45 + math.sin(a) * 0.12),
                u(-1.24 + math.cos(a) * 0.15, 3.73, 0.45 + math.sin(a) * 0.15),
                0.015,
                0.015,
                material="hierro",
            )
        )

    # 5. Penacho / volutilla de humo orgánica, compacta y fluida (culmina en y ≈ 4.30 m, sin aspecto de rosario).
    # Voluta principal continua y sinuosa que se ensancha y enrosca suavemente.
    pts_penacho = [
        u(-1.24, 3.64, 0.45),
        u(-1.17, 3.80, 0.43),
        u(-1.22, 3.96, 0.46),
        u(-1.02, 4.10, 0.44),
        u(-0.76, 4.16, 0.46),
        u(-0.54, 4.12, 0.43),
    ]
    piezas.append(
        tubo_curvo(
            "fog_humo_voluta",
            pts_penacho,
            [0.058, 0.125, 0.165, 0.185, 0.135, 0.042],
            lados=7,
            material="humo",
            escala_ab=(1.20, 0.85),
        )
    )
    # Tres masas anchas y bajas entrelazadas formando una nube orgánica continua (trazo curvo de ig-girasol e ig-muerte-y-mano).
    masas_humo = [
        ((-1.19, 3.96, 0.45), (0.24, 0.15, 0.18), 31),
        ((-0.95, 4.14, 0.44), (0.31, 0.17, 0.21), 37),
        ((-0.68, 4.15, 0.46), (0.23, 0.14, 0.17), 41),
    ]
    for idx, (pos, rads, sem) in enumerate(masas_humo):
        piezas.append(
            esfera_organica(
                f"fog_humo_masa_{idx}",
                u(*pos),
                (rads[0], rads[2], rads[1]),
                seg_u=8,
                seg_v=5,
                material="humo",
                ruido=0.16,
                semilla=sem,
            )
        )

    # 6. Bandeja de madera oscura con 2 pescados fritos + jarra de aceite sobre la tabla derecha.
    bx, by, bz = 0.88, 1.00, 0.72
    piezas.append(caja("fog_bandeja", u(bx, by + 0.025, bz), (0.86, 0.56, 0.045), material="madera_oscura"))
    for idx, (ox, oz, w, d) in enumerate(((0.0, 0.26, 0.86, 0.04), (0.0, -0.26, 0.86, 0.04), (-0.41, 0.0, 0.04, 0.50), (0.41, 0.0, 0.04, 0.50))):
        piezas.append(caja(f"fog_bandeja_b_{idx}", u(bx + ox, by + 0.055, bz + oz), (w, d, 0.045), material="madera_oscura"))
    piezas.append(pescado_esculpido("fog_pescado_frito_1", (bx - 0.04, by + 0.075, bz + 0.10), largo=0.52, alto_cuerpo=0.155, grosor=0.068, rot_u=(90.0, 8.0, 0.0), curva_y=0.05, material="pescado"))
    piezas.append(pescado_esculpido("fog_pescado_frito_2", (bx + 0.06, by + 0.075, bz - 0.11), largo=0.48, alto_cuerpo=0.145, grosor=0.064, rot_u=(90.0, 174.0, 0.0), curva_y=-0.04, material="pescado"))
    perfil_jarra = [(0.08, 0.00), (0.115, 0.08), (0.105, 0.17), (0.052, 0.24), (0.064, 0.29), (0.046, 0.29)]
    piezas.append(revolucion("fog_jarra_aceite", perfil_jarra, u(1.68, 1.00, 0.62), lados=8, material="piedra_clara"))

    mano_de_dibujo(piezas, amplitud=0.009, frecuencia=1.9, semilla=35, proteger_suelo=True, inclinar_xy=(0.005, 0.003))

    verificar_puesto("puesto_fogon", piezas)
    return exportar_modelo(piezas, "Puestos/puesto_fogon.fbx", max_tris=MAX_TRIS, angulo_arista=46.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# PUESTO 4: HIELO («Solo vende hielo»)
# ---------------------------------------------------------------------------


def construir_hielo():
    limpiar_escena()
    piezas = []

    # 1. Mostrador-arcón con pilastras, herrajes pesados y nicho de desagüe izquierdo.
    piezas.extend(mostrador_carpinteria("hie_most", abrir_patas=0.026, estilo_frente="arcon", nicho_desague=True, herrajes_pesados=True))
    piezas.append(caja("hie_bandeja_base", u(-0.78, 1.015, 0.71), (2.42, 0.96, 0.035), material="madera_oscura"))
    for idx, (ox, oz, w, d) in enumerate(((0.0, 0.46, 2.42, 0.048), (0.0, -0.46, 2.42, 0.048), (-1.19, 0.0, 0.048, 0.90), (1.19, 0.0, 0.048, 0.90))):
        piezas.append(caja(f"hie_bandeja_b_{idx}", u(-0.78 + ox, 1.06, 0.71 + oz), (w, d, 0.095), material="madera_oscura"))

    # Caño de desagüe, gota y balde debajo del nicho.
    pts_cano = [u(-1.42, 0.96, 0.88), u(-1.42, 0.82, 0.98), u(-1.42, 0.72, 1.04)]
    piezas.append(tubo_curvo("hie_cano_desague", pts_cano, 0.022, lados=6, material="hierro"))
    piezas.append(esfera_organica("hie_gota", u(-1.42, 0.56, 1.04), (0.020, 0.020, 0.042), seg_u=6, seg_v=4, material="agua", ruido=0.05, semilla=9))
    piezas.extend(balde_con_aros("hie_balde_desague", (-1.42, 0.0, 1.02), radio_inf=0.145, radio_sup=0.195, alto=0.39, asa_inclinacion=28.0, con_agua=True))

    for idx, ax in enumerate((-0.45, 1.05)):
        pts_arg = [u(ax + math.cos(2.0 * math.pi * k / 8) * 0.065, 0.64 + math.sin(2.0 * math.pi * k / 8) * 0.065, 1.21) for k in range(8)]
        piezas.append(tubo_curvo(f"hie_argolla_{idx}", pts_arg, 0.011, lados=4, material="hierro", cerrar=True))

    # 2. Postes robustos y toldo más bajo y envolvente con faldones laterales profundos y festón en guirnalda.
    piezas.extend(
        estructura_postes_y_vigas(
            "hie_est",
            y_frente=2.86,
            y_fondo=3.36,
            estilo_voluta="hielo",
            remate="capitel",
            radio_poste=0.048,
        )
    )
    toldo_p, _ = construir_toldo(
        "hie_toldo",
        y_fondo=3.41,
        y_frente=2.88,
        arqueo=0.08,
        pandeo=0.022,
        estilo_feston="arcos",
        feston_centro=0.105,
        feston_alas=0.22,
        ondas_feston=3,
        faldones_laterales=True,
        semilla=4,
    )
    piezas.extend(toldo_p)

    # 3. Pila escarpada de bloques de hielo tallados en cuñas/prismas inclinados con huecos escalonados nítidos.
    bloques_specs = [
        # Base escarpada con huecos y caras inclinadas en cuña (x in [-1.92, +0.28]).
        ((-1.58, 1.26, 0.72), (0.64, 0.44, 0.56), (4.0, 14.0, 12.0), (0.52, -0.18), 51),
        ((-0.82, 1.28, 0.68), (0.66, 0.48, 0.60), (-4.0, -10.0, -8.0), (-0.42, 0.22), 53),
        ((-0.10, 1.22, 0.74), (0.58, 0.38, 0.54), (6.0, 22.0, -14.0), (0.58, -0.12), 59),
        # Nivel medio: dos prismas altos en diagonal abriendo un valle agudo entre ambos.
        ((-1.32, 1.66, 0.68), (0.54, 0.50, 0.48), (-6.0, -16.0, 22.0), (-0.65, 0.16), 61),
        ((-0.50, 1.60, 0.74), (0.50, 0.44, 0.46), (7.0, 24.0, -24.0), (0.68, -0.20), 67),
        # Bloque partido / pico inclinado coronando la silueta escarpada (llega a ~2.12 m).
        ((-0.94, 1.92, 0.70), (0.44, 0.42, 0.40), (-8.0, 28.0, -20.0), (0.78, 0.15), 71),
        # Dos esquirlas / cuñas afiladas a los pies.
        ((0.26, 1.13, 0.88), (0.28, 0.22, 0.24), (10.0, -28.0, 22.0), (-0.62, 0.10), 73),
        ((-1.88, 1.13, 0.92), (0.25, 0.20, 0.22), (-8.0, 34.0, -18.0), (0.55, -0.12), 79),
    ]
    for idx, (pos, tam, rot_b, sesgo, sem) in enumerate(bloques_specs):
        piezas.append(bloque_hielo_escarpado(f"hie_bloque_{idx}", pos, tam, rot_u=rot_b, sesgo_top=sesgo, semilla=sem))

    # 4. Sierra dentada de hielo 1890 apoyada en diagonal contra la pila de hielo (dientes mirando al cielo libre).
    piezas.extend(sierra_de_hielo("hie_sierra", (0.42, 1.04, 0.82), rot_u=(-4.0, 12.0, 26.0), largo_hoja=1.02))

    # 5. Tenazas grandes de hielo en tijera (~35 % más grandes) colgadas FUERA del poste izquierdo para lectura inmediata en silueta.
    tx, ty, tz = -2.44, 1.72, 1.12
    # Brazo/gancho forjado saliendo hacia afuera del poste delantero izquierdo (-2.20, 2.24, 1.10).
    piezas.append(
        tubo_curvo(
            "hie_gancho_tenazas",
            [u(-2.20, 2.24, 1.10), u(-2.34, 2.24, 1.11), u(-2.45, 2.22, 1.12), u(-2.47, 2.29, 1.12)],
            0.018,
            lados=4,
            material="hierro",
        )
    )
    for lado, tag in ((-1.0, "izq"), (1.0, "der")):
        z_off = 0.016 * lado
        pts_brazo = [
            u(tx - lado * 0.12, ty + 0.45, tz + z_off),
            u(tx - lado * 0.05, ty + 0.22, tz + z_off),
            u(tx, ty + 0.02, tz + z_off),
            u(tx + lado * 0.20, ty - 0.20, tz + z_off),
            u(tx + lado * 0.27, ty - 0.39, tz + z_off),
            u(tx + lado * 0.16, ty - 0.56, tz + z_off),
            u(tx + lado * 0.05, ty - 0.60, tz + z_off),
        ]
        rads_b = [0.020, 0.022, 0.025, 0.026, 0.024, 0.019, 0.011]
        piezas.append(tubo_curvo(f"hie_tenaza_brazo_{tag}", pts_brazo, rads_b, lados=4, material="hierro"))
        cx_a = tx - lado * 0.14
        cy_a = ty + 0.52
        pts_an = [u(cx_a + math.cos(2.0 * math.pi * k / 8) * 0.095, cy_a + math.sin(2.0 * math.pi * k / 8) * 0.082, tz + z_off) for k in range(8)]
        piezas.append(tubo_curvo(f"hie_tenaza_aro_{tag}", pts_an, 0.017, lados=4, material="hierro", cerrar=True))
    piezas.append(
        cilindro("hie_tenaza_pivote", u(tx, ty + 0.02, tz - 0.036), 0.072, 0.034, 0.034, lados=8, material="hierro", rot_deg=(90.0, 0.0, 0.0))
    )

    # 6. Saco de arpillera doblado sobre la esquina derecha del mostrador (tela).
    rej_saco = []
    for i in range(6):
        ti = i / 5.0
        x = 1.08 + 0.98 * ti
        fila = []
        for j in range(6):
            tj = j / 5.0
            if tj <= 0.70:
                s = tj / 0.70
                z = 0.38 + 0.87 * s
                y = 1.045 + 0.11 * math.sin(ti * math.pi) * math.sin(s * math.pi) + 0.032 * math.sin(ti * 3.0 * math.pi + s * 2.0)
            else:
                s = (tj - 0.70) / 0.30
                z = 1.255 + 0.025 * math.sin(s * math.pi)
                caida_esq = (0.14 + 0.22 * ti) * s
                y = 1.045 - caida_esq + 0.02 * math.sin(ti * 4.0 * math.pi)
            fila.append(u(x, y, z))
        rej_saco.append(fila)
    piezas.append(lamina_curva("hie_saco_arpillera", rej_saco, material="tela", grosor=0.042))
    piezas.append(
        esfera_organica("hie_saco_doblez", u(1.62, 1.14, 0.66), (0.38, 0.24, 0.085), seg_u=8, seg_v=5, material="tela", ruido=0.14, semilla=83)
    )

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=1.8, semilla=47, proteger_suelo=True, inclinar_xy=(-0.006, 0.004))

    verificar_puesto("puesto_hielo", piezas)
    return exportar_modelo(piezas, "Puestos/puesto_hielo.fbx", max_tris=MAX_TRIS, angulo_arista=46.0, apoyar_suelo=True)


def main():
    resultados = {}
    resultados["puesto_secadero"] = construir_secadero()
    resultados["puesto_estanque"] = construir_estanque()
    resultados["puesto_fogon"] = construir_fogon()
    resultados["puesto_hielo"] = construir_hielo()
    print("[Puestos] Exportación completa:", resultados)


if __name__ == "__main__":
    main()
