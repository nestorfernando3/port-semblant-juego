"""Genera los 5 modelos modulares del Mercado de Hierro de Port-Semblant.

Arquitectura caribeña y francesa de hierro fundido de 1890 (sin copiar un edificio
concreto), con proporciones modulares exactas para encajar con ConstruirEscenas.cs:
  1. Mercado/mercado_columna_alta.fbx  (nave central, alto exacto 8.40 m)
  2. Mercado/mercado_columna_baja.fbx  (naves laterales, alto exacto 5.40 m)
  3. Mercado/mercado_arco.fbx          (arco central de celosía, luz exacta 10.00 m)
  4. Mercado/mercado_cubierta.fbx      (módulo de cubierta lateral, 7.80 x ~2.19 x 6.00 m)
  5. Mercado/mercado_viga.fbx          (viga modular de celosía Warren, 0.24 x 0.48 x 6.00 m)

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mercado.py
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

CARPETA_SCRIPT = os.path.dirname(os.path.abspath(__file__))
if CARPETA_SCRIPT not in sys.path:
    sys.path.insert(0, CARPETA_SCRIPT)

from comun import (  # noqa: E402
    caja,
    exportar_modelo,
    limpiar_escena,
    liston,
    mano_de_dibujo,
    mat,
    revolucion,
    u,
)


def _crear_malla(nombre, bm, material):
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def _suave(a, b, x):
    if b <= a:
        return 1.0 if x >= b else 0.0
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def mano_modular(
    objetos,
    amplitud=0.011,
    frecuencia=1.8,
    semilla=1,
    margen=0.14,
    limites_x=None,
    limites_y=None,
    limites_z=None,
    planos_x=(),
    planos_y=(),
    planos_z=(),
):
    """Aplica mano_de_dibujo suavizando a cero cerca de los planos de encaje modular.

    Todos los límites y planos se expresan en coordenadas de Unity (X, Y arriba, Z nave).
    En Blender corresponden a (bx = X, by = Z, bz = Y).
    """
    if not isinstance(objetos, (list, tuple)):
        objetos = [objetos]

    originales = [[v.co.copy() for v in obj.data.vertices] for obj in objetos]

    mano_de_dibujo(
        objetos,
        amplitud=amplitud,
        frecuencia=frecuencia,
        semilla=semilla,
        proteger_suelo=True,
        z_suelo=0.0,
    )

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


def cinta_plana(
    nombre,
    puntos_2d,
    ancho_prof,
    espesor_rad,
    plano="XY",
    desp_prof=0.0,
    cerrar=False,
    material="hierro",
    rot_y_deg=0.0,
):
    """Barre una barra de sección rectangular limpia a lo largo de una curva 2D en Unity.

    plano='XY': puntos (x, y), profundidad a lo largo de Unity Z (desp_prof).
    plano='ZY': puntos (z, y), profundidad a lo largo de Unity X (desp_prof).
    """
    n = len(puntos_2d)
    if n < 2:
        raise ValueError(f"cinta_plana {nombre} necesita al menos 2 puntos")

    tangentes = []
    for i in range(n):
        if cerrar:
            p0 = puntos_2d[(i - 1) % n]
            p1 = puntos_2d[(i + 1) % n]
        elif i == 0:
            p0, p1 = puntos_2d[0], puntos_2d[1]
        elif i == n - 1:
            p0, p1 = puntos_2d[-2], puntos_2d[-1]
        else:
            p0, p1 = puntos_2d[i - 1], puntos_2d[i + 1]
        da = p1[0] - p0[0]
        db = p1[1] - p0[1]
        largo = math.hypot(da, db)
        if largo < 1e-6:
            da, db, largo = 1.0, 0.0, 1.0
        tangentes.append((da / largo, db / largo))

    hp = ancho_prof * 0.5
    hr = espesor_rad * 0.5

    bm = bmesh.new()
    anillos = []
    for i, (a, b) in enumerate(puntos_2d):
        ta, tb = tangentes[i]
        na, nb = -tb, ta
        esquinas = (
            (a - na * hr, b - nb * hr, desp_prof - hp),
            (a + na * hr, b + nb * hr, desp_prof - hp),
            (a + na * hr, b + nb * hr, desp_prof + hp),
            (a - na * hr, b - nb * hr, desp_prof + hp),
        )
        anillo = []
        for ca, cb, cp in esquinas:
            if plano == "XY":
                anillo.append(bm.verts.new(u(ca, cb, cp)))
            else:
                anillo.append(bm.verts.new(u(cp, cb, ca)))
        anillos.append(anillo)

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
        m_rot = Matrix.Rotation(math.radians(rot_y_deg), 4, "Z")
        bmesh.ops.transform(bm, matrix=m_rot, verts=bm.verts)

    return _crear_malla(nombre, bm, material)


def perfil_extruido_z(nombre, perfil_xy, z0, z1, subdiv_z=1, material="hierro"):
    """Extruye un polígono 2D en Unity (x, y) a lo largo de Unity Z desde z0 hasta z1."""
    bm = bmesh.new()
    nz = max(1, int(subdiv_z))
    n = len(perfil_xy)
    secciones = []
    for j in range(nz + 1):
        z = z0 + (z1 - z0) * (j / nz)
        secciones.append([bm.verts.new(u(x, y, z)) for x, y in perfil_xy])

    for j in range(nz):
        for i in range(n):
            ni = (i + 1) % n
            bm.faces.new((secciones[j][i], secciones[j][ni], secciones[j + 1][ni], secciones[j + 1][i]))

    bm.faces.new(list(reversed(secciones[0])))
    bm.faces.new(secciones[-1])

    tapas = [f for f in bm.faces if len(f.verts) > 4]
    if tapas:
        bmesh.ops.triangulate(bm, faces=tapas)

    return _crear_malla(nombre, bm, material)


def liston_u(nombre, a_u, b_u, ancho, alto=None, material="hierro", subdiv_largo=1):
    """Atajo de liston aceptando puntos directamente en coordenadas de Unity."""
    return liston(nombre, u(*a_u), u(*b_u), ancho, alto=alto, material=material, subdiv_largo=subdiv_largo)


def caja_u(nombre, centro_u, tamano_u, material="hierro", subdiv=(1, 1, 1), bisel=0.0, rot_deg=(0.0, 0.0, 0.0)):
    """Atajo de caja con centro y tamaño en coordenadas de Unity (dx, dy_alto, dz_nave)."""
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


def _radio_octogono(ancho_entre_caras):
    """Radio circunscrito para un octógono regular con ancho exacto entre caras planas."""
    return (ancho_entre_caras * 0.5) / math.cos(math.pi / 8.0)


# ---------------------------------------------------------------------------
# 1 y 2. COLUMNAS DE HIERRO FUNDIDO (8.40 m y 5.40 m)
# ---------------------------------------------------------------------------


def construir_columna(ruta_relativa, altura_total, es_alta=True, semilla=11):
    limpiar_escena()
    piezas = []

    if es_alta:
        ancho_basa = 0.58
        h_basa = 0.76
        h_collar = 1.24
        ancho_fuste_inf = 0.27
        ancho_fuste_sup = 0.24
        alturas_anillos = (3.48, 5.82)
        h_cuello = altura_total - 0.52   # 7.88 m: campana esbelta arriba para despejar las ménsulas
        ancho_capitel = 0.66
        h_abaco_inf = altura_total - 0.14  # 8.26 m
        mensula_y0 = altura_total - 1.14   # 7.26 m
        mensula_y1 = h_abaco_inf           # 8.26 m
        mensula_alcance = 0.47
    else:
        ancho_basa = 0.56
        h_basa = 0.66
        h_collar = 1.08
        ancho_fuste_inf = 0.26
        ancho_fuste_sup = 0.23
        alturas_anillos = (2.82,)
        h_cuello = altura_total - 0.44   # 4.96 m
        ancho_capitel = 0.62
        h_abaco_inf = altura_total - 0.13  # 5.27 m
        mensula_y0 = altura_total - 0.94   # 4.46 m
        mensula_y1 = h_abaco_inf           # 5.27 m
        mensula_alcance = 0.43

    r_basa = _radio_octogono(ancho_basa)
    r_dado = _radio_octogono(ancho_basa * 0.82)
    r_basa_sup = _radio_octogono(ancho_basa * 0.68)

    # Basa octogonal de piedra con zócalo, chaflán, dado y remate biselado.
    perfil_basa = [
        (r_basa, 0.00),
        (r_basa, 0.14),
        (r_dado, 0.23),
        (r_dado * 0.96, h_basa - 0.12),
        (r_basa_sup, h_basa - 0.02),
        (r_basa_sup * 0.94, h_basa),
    ]
    piezas.append(
        revolucion(
            "BasaPiedra",
            perfil_basa,
            centro=u(0.0, 0.0, 0.0),
            lados=8,
            material="piedra",
            rot_deg=(0.0, 0.0, 22.5),
        )
    )

    # Brida atornillada + collarín + fuste octogonal con anillos moldeados + capitel acampanado.
    r_placa = _radio_octogono(ancho_basa * 0.64)
    r_finf = _radio_octogono(ancho_fuste_inf)
    r_fsup = _radio_octogono(ancho_fuste_sup)
    r_cap = _radio_octogono(ancho_capitel)

    def r_fuste(y):
        t = max(0.0, min(1.0, (y - h_collar) / (h_cuello - h_collar)))
        return r_finf + (r_fsup - r_finf) * t

    perfil_hierro = [
        (r_placa, h_basa - 0.02),
        (r_placa, h_basa + 0.07),
        (r_placa * 0.84, h_basa + 0.11),
        (r_finf * 1.38, h_basa + 0.22),
        (r_finf * 1.18, h_collar - 0.06),
        (r_finf * 1.24, h_collar - 0.02),
        (r_finf, h_collar + 0.04),
    ]

    y_actual = h_collar + 0.04
    for y_anillo in alturas_anillos:
        y_mid = (y_actual + (y_anillo - 0.09)) * 0.5
        perfil_hierro.append((r_fuste(y_mid), y_mid))
        ra = r_fuste(y_anillo)
        perfil_hierro.extend(
            [
                (ra, y_anillo - 0.09),
                (ra * 1.26, y_anillo - 0.04),
                (ra * 1.30, y_anillo),
                (ra * 1.26, y_anillo + 0.04),
                (ra, y_anillo + 0.09),
            ]
        )
        y_actual = y_anillo + 0.09

    y_mid_sup = (y_actual + (h_cuello - 0.08)) * 0.5
    perfil_hierro.append((r_fuste(y_mid_sup), y_mid_sup))

    # Astrágalo de cuello, campana limpia y ábaco escalonado exacto a altura_total.
    dy_camp = h_abaco_inf - h_cuello
    perfil_hierro.extend(
        [
            (r_fsup, h_cuello - 0.05),
            (r_fsup * 1.26, h_cuello),
            (r_fsup * 1.04, h_cuello + 0.05),
            (r_fsup * 1.22, h_cuello + dy_camp * 0.45),
            (r_cap * 0.68, h_cuello + dy_camp * 0.80),
            (r_cap * 0.90, h_abaco_inf - 0.02),
            (r_cap, h_abaco_inf + 0.02),
            (r_cap, altura_total),
        ]
    )

    piezas.append(
        revolucion(
            "FusteYCapitel",
            perfil_hierro,
            centro=u(0.0, 0.0, 0.0),
            lados=8,
            material="hierro",
            rot_deg=(0.0, 0.0, 22.5),
        )
    )

    # 4 pernos en la brida inferior (diagonales) y 4 cartelas nervadas en el collarín (en cruz).
    dist_perno = ancho_basa * 0.285
    for ang_deg in (45.0, 135.0, 225.0, 315.0):
        ang = math.radians(ang_deg)
        piezas.append(
            caja_u(
                f"PernoBase_{int(ang_deg)}",
                centro_u=(math.cos(ang) * dist_perno, h_basa + 0.095, math.sin(ang) * dist_perno),
                tamano_u=(0.045, 0.055, 0.045),
                material="hierro",
                rot_deg=(0.0, 0.0, ang_deg),
            )
        )

    for idx, ang_deg in enumerate((0.0, 90.0, 180.0, 270.0)):
        ang = math.radians(ang_deg)
        cx, cz = math.cos(ang), math.sin(ang)
        p_inf = (cx * (ancho_basa * 0.26), h_basa + 0.08, cz * (ancho_basa * 0.26))
        p_sup = (cx * (ancho_fuste_inf * 0.56), h_collar - 0.04, cz * (ancho_fuste_inf * 0.56))
        piezas.append(liston_u(f"NervioBase_{idx}", p_inf, p_sup, ancho=0.042, alto=0.055, material="hierro"))

    # Anillo collar donde nacen las 4 ménsulas forjadas.
    r_am = r_fuste(mensula_y0)
    piezas.append(
        revolucion(
            "CollarMensulas",
            [
                (r_am, mensula_y0 - 0.04),
                (r_am * 1.24, mensula_y0 - 0.015),
                (r_am * 1.24, mensula_y0 + 0.025),
                (r_am, mensula_y0 + 0.05),
            ],
            centro=u(0.0, 0.0, 0.0),
            lados=8,
            material="hierro",
            rot_deg=(0.0, 0.0, 22.5),
        )
    )

    # 4 ménsulas / volutas abiertas de hierro forjado en cruz (+X, -X, +Z, -Z).
    # Cada ménsula forma una escuadra calada: barra horizontal bajo el ábaco, arco cóncavo
    # suave desde el collarín hasta la punta y un aro/voluta calado inscrito limpiamente en la enjuta.
    x_fuste = ancho_fuste_sup * 0.48
    dx_m = mensula_alcance - x_fuste
    dy_m = (mensula_y1 - 0.02) - mensula_y0

    # Arco cóncavo inferior suave (8 puntos) terminando en un pequeño rizo hacia el extremo.
    curva_arco = []
    for k in range(8):
        t = k / 7.0
        px = x_fuste + dx_m * (t ** 0.90)
        py = mensula_y0 + dy_m * (1.0 - (1.0 - t) ** 1.45)
        curva_arco.append((px, py))

    # Barra superior horizontal bajo el ábaco que enlaza el capitel con la punta de la ménsula.
    barra_sup = [
        (ancho_capitel * 0.34, mensula_y1 - 0.01),
        (mensula_alcance + 0.01, mensula_y1 - 0.01),
    ]

    # Aro / voluta abierto inscrito tangencialmente entre fuste/campana, barra superior y arco inferior.
    vx_c = x_fuste + dx_m * 0.44
    vy_c = mensula_y0 + dy_m * 0.80
    rx_v = dx_m * 0.24
    ry_v = dy_m * 0.125
    curva_voluta = [
        (
            vx_c + math.cos(2.0 * math.pi * k / 10.0) * rx_v,
            vy_c + math.sin(2.0 * math.pi * k / 10.0) * ry_v,
        )
        for k in range(10)
    ]

    for ang_deg in (0.0, 90.0, 180.0, 270.0):
        piezas.append(
            cinta_plana(
                f"MensulaArco_{int(ang_deg)}",
                curva_arco,
                ancho_prof=0.046,
                espesor_rad=0.042,
                plano="XY",
                cerrar=False,
                material="hierro",
                rot_y_deg=ang_deg,
            )
        )
        piezas.append(
            cinta_plana(
                f"MensulaBarra_{int(ang_deg)}",
                barra_sup,
                ancho_prof=0.052,
                espesor_rad=0.042,
                plano="XY",
                cerrar=False,
                material="hierro",
                rot_y_deg=ang_deg,
            )
        )
        piezas.append(
            cinta_plana(
                f"MensulaVoluta_{int(ang_deg)}",
                curva_voluta,
                ancho_prof=0.036,
                espesor_rad=0.030,
                plano="XY",
                cerrar=True,
                material="hierro",
                rot_y_deg=ang_deg,
            )
        )

    mano_modular(
        piezas,
        amplitud=0.010,
        frecuencia=1.7,
        semilla=semilla,
        margen=0.14,
        limites_y=(0.0, altura_total),
        planos_y=(0.0, altura_total),
    )

    return exportar_modelo(
        piezas,
        ruta_relativa,
        max_tris=1500,
        angulo_arista=42.0,
        apoyar_suelo=True,
        centrar_xy=False,
    )


# ---------------------------------------------------------------------------
# 3. ARCO CENTRAL DE CELOSÍA (luz exacta 10.00 m, flecha 2.60 m + crestería 3.05 m)
# ---------------------------------------------------------------------------


def construir_arco(ruta_relativa="Mercado/mercado_arco.fbx"):
    limpiar_escena()
    piezas = []

    luz_media = 5.00
    flecha = 2.60
    espesor_z_total = 0.28
    espesor_cordon_z = 0.264
    espesor_cordon_r = 0.074

    n_seg = 18
    r_ext_x = 4.96
    r_ext_y = flecha - espesor_cordon_r * 0.5
    r_int_x = 4.52
    r_int_y = 2.21

    def pt_ext(t):
        a = math.pi * (1.0 - t)
        return (math.cos(a) * r_ext_x, max(0.06, math.sin(a) * r_ext_y))

    def pt_int(t):
        a = math.pi * (1.0 - t)
        return (math.cos(a) * r_int_x, max(0.06, math.sin(a) * r_int_y))

    pts_ext = [pt_ext(i / n_seg) for i in range(n_seg + 1)]
    pts_int = [pt_int(i / n_seg) for i in range(n_seg + 1)]

    # Cordones curvos superior e inferior (alas anchas).
    piezas.append(
        cinta_plana(
            "ArcoCordonSuperior",
            pts_ext,
            ancho_prof=espesor_cordon_z,
            espesor_rad=espesor_cordon_r,
            plano="XY",
            cerrar=False,
            material="hierro",
        )
    )
    piezas.append(
        cinta_plana(
            "ArcoCordonInferior",
            pts_int,
            ancho_prof=espesor_cordon_z * 0.92,
            espesor_rad=espesor_cordon_r * 0.92,
            plano="XY",
            cerrar=False,
            material="hierro",
        )
    )

    # Zapatas de arranque exactas en x = ±5.00, y = 0.00.
    for signo, lado in ((-1.0, "Izq"), (1.0, "Der")):
        piezas.append(
            caja_u(
                f"ZapataArranque_{lado}",
                centro_u=(signo * 4.74, 0.045, 0.0),
                tamano_u=(0.52, 0.09, espesor_z_total),
                material="hierro",
            )
        )
        piezas.append(
            caja_u(
                f"CartelaArranque_{lado}",
                centro_u=(signo * 4.74, 0.22, 0.0),
                tamano_u=(0.36, 0.28, 0.11),
                material="hierro",
            )
        )

    # Celosía ordenada en tramos limpios:
    # - Tramos de aros calados: 1 (enjuta izq), 5 (riñón izq), 8-9 (clave), 12 (riñón der), 16 (enjuta der).
    # - Tramos en diagonal Warren: 2, 3, 4, 6, 7 y sus simétricos 10, 11, 13, 14, 15.
    tramos_diagonales = (2, 3, 4, 6, 7, 10, 11, 13, 14, 15)
    for i in tramos_diagonales:
        t0 = i / n_seg
        t1 = (i + 1) / n_seg
        # Simetría izquierda / derecha alrededor de la clave.
        izq = i < 9
        par = (i % 2 == 0) if izq else (i % 2 == 1)
        pa, pb = (pt_int(t0), pt_ext(t1)) if par else (pt_ext(t0), pt_int(t1))
        piezas.append(
            liston_u(
                f"DiagonalArco_{i}",
                (pa[0], pa[1], 0.0),
                (pb[0], pb[1], 0.0),
                ancho=0.056,
                alto=0.095,
                material="hierro",
            )
        )

    # Montantes radiales que enmarcan limpiamente cada aro calado (sin cruces sobre los aros).
    nodos_radiales = (2, 5, 6, 8, 10, 12, 13, 16)
    for idx_r in nodos_radiales:
        tr = idx_r / n_seg
        pa, pb = pt_int(tr), pt_ext(tr)
        piezas.append(
            liston_u(
                f"RadialArco_{idx_r}",
                (pa[0], pa[1], 0.0),
                (pb[0], pb[1], 0.0),
                ancho=0.048,
                alto=0.092,
                material="hierro",
            )
        )

    def _aro_xy(nombre, cx, cy, radio, lados=10, ancho_z=0.095, grosor=0.042):
        pts = [
            (cx + math.cos(2.0 * math.pi * k / lados) * radio, cy + math.sin(2.0 * math.pi * k / lados) * radio)
            for k in range(lados)
        ]
        return cinta_plana(nombre, pts, ancho_prof=ancho_z, espesor_rad=grosor, plano="XY", cerrar=True, material="hierro")

    # 5 aros calados inscritos exactamente en sus vanos radiales (clave, 2 riñones, 2 enjutas).
    def _colocar_aro_vano(nombre, t_centro, lados=10):
        pe = pt_ext(t_centro)
        pi = pt_int(t_centro)
        cx, cy = (pe[0] + pi[0]) * 0.5, (pe[1] + pi[1]) * 0.5
        luz_rad = math.hypot(pe[0] - pi[0], pe[1] - pi[1])
        radio = max(0.13, luz_rad * 0.44)
        piezas.append(_aro_xy(nombre, cx, cy, radio, lados=lados, ancho_z=0.100, grosor=0.042))

    _colocar_aro_vano("AroClave", 0.50, lados=12)
    _colocar_aro_vano("AroRinonIzq", 5.5 / n_seg, lados=10)
    _colocar_aro_vano("AroRinonDer", 12.5 / n_seg, lados=10)
    _colocar_aro_vano("AroEnjutaIzq", 1.45 / n_seg, lados=10)
    _colocar_aro_vano("AroEnjutaDer", 16.55 / n_seg, lados=10)

    # Crestería francesa-caribeña de cumbrera (x = -1.85 a +1.85, remate central en y = 3.05 m).
    def y_ext_x(x):
        a = math.acos(max(-1.0, min(1.0, -x / r_ext_x)))
        return math.sin(a) * flecha

    pts_cresta = []
    for k in range(9):
        u_t = k / 8.0
        x = -1.80 + 3.60 * u_t
        extra = 0.04 + 0.22 * math.sin(math.pi * u_t) ** 0.75
        pts_cresta.append((x, y_ext_x(x) + extra))

    piezas.append(
        cinta_plana(
            "CresteriaRiel",
            pts_cresta,
            ancho_prof=0.058,
            espesor_rad=0.038,
            plano="XY",
            cerrar=False,
            material="hierro",
        )
    )

    # 7 barrotes / picas con envolvente ascendente hacia la lanza central de cumbrera (y = 3.05 m).
    xs_picas = (-1.50, -1.00, -0.50, 0.0, 0.50, 1.00, 1.50)
    for idx, xp in enumerate(xs_picas):
        y0 = y_ext_x(xp) - 0.03
        u_rel = 1.0 - abs(xp) / 1.80
        if abs(xp) < 1e-4:
            y_top = 3.05
            ancho_p = 0.056
        else:
            y_top = y_ext_x(xp) + 0.14 + 0.19 * (u_rel ** 1.2)
            ancho_p = 0.042
        piezas.append(
            liston_u(
                f"CresteriaPica_{idx}",
                (xp, y0, 0.0),
                (xp, y_top, 0.0),
                ancho=ancho_p,
                alto=0.050,
                material="hierro",
            )
        )

    # Dos pares de arquillos calados / hojas forjadas que abrazan la lanza central.
    for signo, lado in ((-1.0, "Izq"), (1.0, "Der")):
        voluta_centro = [
            (0.0, 2.74),
            (signo * 0.11, 2.86),
            (signo * 0.24, 2.94),
            (signo * 0.38, 2.90),
            (signo * 0.48, 2.79),
        ]
        piezas.append(
            cinta_plana(
                f"CresteriaVoluta_{lado}",
                voluta_centro,
                ancho_prof=0.044,
                espesor_rad=0.034,
                plano="XY",
                cerrar=False,
                material="hierro",
            )
        )
        arquillo_ext = [
            (signo * 0.50, y_ext_x(signo * 0.50) + 0.06),
            (signo * 0.66, y_ext_x(signo * 0.66) + 0.20),
            (signo * 0.84, y_ext_x(signo * 0.84) + 0.21),
            (signo * 1.00, y_ext_x(signo * 1.00) + 0.07),
        ]
        piezas.append(
            cinta_plana(
                f"CresteriaArquillo_{lado}",
                arquillo_ext,
                ancho_prof=0.040,
                espesor_rad=0.032,
                plano="XY",
                cerrar=False,
                material="hierro",
            )
        )

    # Rombo de remate forjado en la punta central (y = 3.05 m).
    rombo_pts = [(0.0, 2.91), (0.065, 2.98), (0.0, 3.05), (-0.065, 2.98)]
    piezas.append(
        perfil_extruido_z("CresteriaFloron", rombo_pts, z0=-0.028, z1=0.028, subdiv_z=1, material="hierro")
    )

    mano_modular(
        piezas,
        amplitud=0.012,
        frecuencia=1.5,
        semilla=23,
        margen=0.22,
        limites_x=(-luz_media, luz_media),
        limites_y=(0.0, 3.05),
        limites_z=(-espesor_z_total * 0.5, espesor_z_total * 0.5),
        planos_x=(-luz_media, luz_media),
        planos_y=(0.0, 3.05),
    )

    return exportar_modelo(
        piezas,
        ruta_relativa,
        max_tris=1500,
        angulo_arista=45.0,
        apoyar_suelo=True,
        centrar_xy=False,
    )


# ---------------------------------------------------------------------------
# 4. CUBIERTA LATERAL DE LISTONES DE MADERA, CERCHAS EN EXTREMOS Y LAMBREQUÍN
#    Ancho X: 7.80 m (-3.90 a +3.90), Largo Z: 6.00 m (-3.00 a +3.00)
#    Apoyo exacto sobre columna exterior (x = -3.20): cara inferior en y = 0.280
#    Abrazadera y jabalcón interior sobre columna central (x = +3.80)
# ---------------------------------------------------------------------------


def _lambrequin_feston(nombre, x_ext, grosor_x, z0, z1, y_sup, y_inf, n_festones=8, material="hierro"):
    """Guardamalleta / lambrequín recortado en festón caribeño-francés a lo largo de Unity Z."""
    # Arco festoneado profundo y bien marcado con puntas colgantes nítidas en cada unión.
    patron = (
        (0.00, 0.00),
        (0.09, 0.56),
        (0.24, 0.88),
        (0.50, 1.00),
        (0.76, 0.88),
        (0.91, 0.56),
    )
    h_recorte = (y_sup - y_inf) * 0.78
    dz_f = (z1 - z0) / n_festones

    pts_z = []
    pts_y_bot = []
    for k in range(n_festones):
        zb = z0 + k * dz_f
        for dt, fy in patron:
            pts_z.append(zb + dt * dz_f)
            pts_y_bot.append(y_inf + fy * h_recorte)
    pts_z.append(z1)
    pts_y_bot.append(y_inf)

    x0 = x_ext
    x1 = x_ext + grosor_x
    n = len(pts_z)

    bm = bmesh.new()
    v_ext_sup = [bm.verts.new(u(x0, y_sup, z)) for z in pts_z]
    v_ext_inf = [bm.verts.new(u(x0, y, z)) for z, y in zip(pts_z, pts_y_bot)]
    v_int_sup = [bm.verts.new(u(x1, y_sup, z)) for z in pts_z]
    v_int_inf = [bm.verts.new(u(x1, y, z)) for z, y in zip(pts_z, pts_y_bot)]

    for i in range(n - 1):
        bm.faces.new((v_ext_inf[i], v_ext_inf[i + 1], v_ext_sup[i + 1], v_ext_sup[i]))
        bm.faces.new((v_int_sup[i], v_int_sup[i + 1], v_int_inf[i + 1], v_int_inf[i]))
        bm.faces.new((v_ext_sup[i], v_ext_sup[i + 1], v_int_sup[i + 1], v_int_sup[i]))
        bm.faces.new((v_int_inf[i], v_int_inf[i + 1], v_ext_inf[i + 1], v_ext_inf[i]))

    bm.faces.new((v_ext_sup[0], v_int_sup[0], v_int_inf[0], v_ext_inf[0]))
    bm.faces.new((v_int_sup[-1], v_ext_sup[-1], v_ext_inf[-1], v_int_inf[-1]))

    return _crear_malla(nombre, bm, material)


def construir_cubierta(ruta_relativa="Mercado/mercado_cubierta.fbx"):
    limpiar_escena()
    piezas_organicas = []
    piezas_apoyo = []

    x_izq, x_der = -3.90, 3.90
    z_ini, z_fin = -3.00, 3.00
    x_col_ext = -3.20   # eje de columna exterior en mundo (x = -12.0 al montar en -8.80)
    x_col_int = 3.80    # eje de columna interior en mundo (x = -5.0 al montar en -8.80)
    y_apoyo_ext = 0.280  # cara inferior exacta del apoyo (5.12 + 0.28 = 5.40 m)

    y_alero = 0.36
    y_alto = 2.14

    def y_pend(x):
        t = (x - x_izq) / (x_der - x_izq)
        return y_alero + (y_alto - y_alero) * t

    angulo_pend = math.atan2(y_alto - y_alero, x_der - x_izq)
    cos_p = math.cos(angulo_pend)

    # 1. Dos pares de correas longitudinales de hierro (4 correas de exactos 6.00 m en Z).
    # CorreaAlero queda a ras del cabezal del lambrequín (y = 0.28..0.38); CorreaAlta cierra en x = +3.900.
    pos_correas = (
        ("CorreaAlero", -3.820, 0.076, 0.100, 0.330),
        ("CorreaMediaIzq", -1.30, 0.075, 0.100, y_pend(-1.30) - 0.055),
        ("CorreaMediaDer", 1.30, 0.075, 0.100, y_pend(1.30) - 0.055),
        ("CorreaAlta", 3.860, 0.080, 0.110, y_pend(3.860) - 0.060),
    )
    for nombre_c, xc, ancho_c, alto_c, yc in pos_correas:
        hw = ancho_c * 0.5
        hh = alto_c * 0.5
        perfil_c = [
            (xc - hw, yc - hh),
            (xc + hw, yc - hh),
            (xc + hw, yc + hh),
            (xc - hw, yc + hh),
        ]
        piezas_organicas.append(perfil_extruido_z(nombre_c, perfil_c, z_ini, z_fin, subdiv_z=2, material="hierro"))

    # 2. Dos cerchas transversales ligeras situadas en los extremos del módulo (z = ±2.86)
    # para caer directamente sobre los ejes de columnas (z = ±3.00).
    for idx_c, zc in enumerate((-2.86, 2.86)):
        # Zapata de apoyo exacta sobre la columna exterior (x = -3.20, cara inferior exacta en y = 0.280).
        h_zap_ext = 0.085
        piezas_apoyo.append(
            caja_u(
                f"ApoyoColumnaExt_{idx_c}",
                centro_u=(x_col_ext, y_apoyo_ext + h_zap_ext * 0.5, zc),
                tamano_u=(0.38, h_zap_ext, 0.11),
                material="hierro",
            )
        )

        # Cordón superior inclinado bajo las correas y lamas.
        p_sup_a = (x_izq + 0.06, y_pend(x_izq + 0.06) - 0.035, zc)
        p_sup_b = (x_col_int + 0.04, y_pend(x_col_int + 0.04) - 0.045, zc)
        piezas_organicas.append(liston_u(f"CerchaSup_{idx_c}", p_sup_a, p_sup_b, ancho=0.060, alto=0.068, material="hierro"))

        # Cordón inferior desde el voladizo exterior pasando exacto por la zapata en x = -3.20 hasta x = +3.76.
        n_tr = 6
        x_tr_ini = x_col_ext
        x_tr_fin = x_col_int - 0.04  # +3.76
        xs_tr = [x_tr_ini + (x_tr_fin - x_tr_ini) * (k / n_tr) for k in range(n_tr + 1)]

        def y_inf_cercha(x):
            if x <= x_tr_ini:
                return 0.320
            u_t = (x - x_tr_ini) / (x_tr_fin - x_tr_ini)
            y_sup_x = y_pend(x) - 0.040
            # En x = -3.20 el eje inferior está en 0.320 (borde inferior 0.294 sobre la zapata en 0.280).
            peralte_ini = y_sup_x - 0.320 if abs(u_t) < 1e-6 else (y_pend(x_tr_ini) - 0.040 - 0.320)
            peralte_fin = 0.200
            peralte_base = peralte_ini + (peralte_fin - peralte_ini) * u_t
            peralte = peralte_base + 0.12 * math.sin(math.pi * u_t)
            return y_sup_x - peralte

        # Incluye el vuelo del alero (-3.84) enlazando limpio con la zapata en -3.20.
        pts_inf = [(x_izq + 0.06, 0.312)] + [(x, y_inf_cercha(x)) for x in xs_tr]
        piezas_organicas.append(
            cinta_plana(
                f"CerchaInf_{idx_c}",
                pts_inf,
                ancho_prof=0.056,
                espesor_rad=0.052,
                plano="XY",
                desp_prof=zc,
                cerrar=False,
                material="hierro",
            )
        )

        # Montante vertical de descarga justo sobre el eje de la columna exterior (x = -3.20).
        piezas_organicas.append(
            liston_u(
                f"MontanteExt_{idx_c}",
                (x_col_ext, 0.325, zc),
                (x_col_ext, y_pend(x_col_ext) - 0.040, zc),
                ancho=0.050,
                alto=0.056,
                material="hierro",
            )
        )

        # 6 diagonales de celosía Warren entre columna exterior e interior.
        for k in range(n_tr):
            xa, xb = xs_tr[k], xs_tr[k + 1]
            if k % 2 == 0:
                pa = (xa, y_inf_cercha(xa), zc)
                pb = (xb, y_pend(xb) - 0.040, zc)
            else:
                pa = (xa, y_pend(xa) - 0.040, zc)
                pb = (xb, y_inf_cercha(xb), zc)
            piezas_organicas.append(liston_u(f"CerchaDiag_{idx_c}_{k}", pa, pb, ancho=0.042, alto=0.044, material="hierro"))

        # Abrazadera superior en el fuste de la columna interior (x = +3.80, bajo el collarín de ménsulas).
        piezas_apoyo.append(
            caja_u(
                f"ApoyoColumnaIntSup_{idx_c}",
                centro_u=(x_col_int - 0.02, 1.98, zc),
                tamano_u=(0.22, 0.25, 0.11),
                material="hierro",
            )
        )

        # Ménsula / jabalcón diagonal discreto bajo el borde alto interior abrazando la columna central.
        x_jab_izq = 2.94
        y_jab_sup = y_inf_cercha(x_jab_izq)
        y_jab_inf = 1.04
        piezas_organicas.append(
            liston_u(
                f"JabalconInt_{idx_c}",
                (x_jab_izq, y_jab_sup, zc),
                (x_col_int - 0.04, y_jab_inf, zc),
                ancho=0.054,
                alto=0.062,
                material="hierro",
            )
        )
        piezas_apoyo.append(
            caja_u(
                f"ZapataJabalconInt_{idx_c}",
                centro_u=(x_col_int - 0.02, y_jab_inf, zc),
                tamano_u=(0.22, 0.16, 0.11),
                material="hierro",
            )
        )

    # 3. Tres paños de cubierta de lamas inclinadas de MADERA clara con marco de hierro
    # y claros abiertos de 0.66 m entre paños para conservar las franjas de luz rasante.
    centros_pano = (-2.00, 0.00, 2.00)
    ancho_pano_z = 1.34
    n_lamas = 8
    largo_pend = math.hypot(x_der - x_izq - 0.08, y_alto - y_alero)
    paso_lama = largo_pend / n_lamas
    ancho_lama_x = paso_lama * 0.84
    grosor_lama = 0.036
    inclinacion_extra = math.radians(6.5)

    for p_idx, zp in enumerate(centros_pano):
        for s_idx, dz_r in enumerate((-ancho_pano_z * 0.5, ancho_pano_z * 0.5)):
            pa = (x_izq + 0.04, y_pend(x_izq + 0.04) + 0.015, zp + dz_r)
            pb = (x_der - 0.04, y_pend(x_der - 0.04) + 0.015, zp + dz_r)
            piezas_organicas.append(
                liston_u(
                    f"MarcoPano_{p_idx}_{s_idx}",
                    pa,
                    pb,
                    ancho=0.044,
                    alto=0.052,
                    material="hierro",
                    subdiv_largo=2,
                )
            )

        ang_lama = angulo_pend + inclinacion_extra
        dx_l = math.cos(ang_lama) * (ancho_lama_x * 0.5)
        dy_l = math.sin(ang_lama) * (ancho_lama_x * 0.5)
        nx_l = -math.sin(ang_lama) * (grosor_lama * 0.5)
        ny_l = math.cos(ang_lama) * (grosor_lama * 0.5)

        for k in range(n_lamas):
            s = (k + 0.5) * paso_lama
            cx = (x_izq + 0.04) + cos_p * s
            cy = y_pend(cx) + 0.030
            perfil_lama = [
                (cx - dx_l - nx_l, cy - dy_l - ny_l),
                (cx + dx_l - nx_l, cy + dy_l - ny_l),
                (cx + dx_l + nx_l, cy + dy_l + ny_l),
                (cx - dx_l + nx_l, cy - dy_l + ny_l),
            ]
            piezas_organicas.append(
                perfil_extruido_z(
                    f"Lama_{p_idx}_{k}",
                    perfil_lama,
                    z0=zp - ancho_pano_z * 0.48,
                    z1=zp + ancho_pano_z * 0.48,
                    subdiv_z=1,
                    material="madera",
                )
            )

    # 4. Guardamalleta / lambrequín recortado en festón reforzado colgando del alero bajo (x = -3.90, y = 0.00).
    piezas_organicas.append(
        _lambrequin_feston(
            "LambrequinFeston",
            x_ext=x_izq,
            grosor_x=0.048,
            z0=z_ini,
            z1=z_fin,
            y_sup=y_alero + 0.02,
            y_inf=0.00,
            n_festones=8,
            material="hierro",
        )
    )

    mano_modular(
        piezas_organicas,
        amplitud=0.010,
        frecuencia=1.6,
        semilla=37,
        margen=0.18,
        limites_x=(x_izq, x_der),
        limites_y=(0.0, 2.22),
        limites_z=(z_ini, z_fin),
        planos_x=(x_izq, x_col_ext, x_der),
        planos_y=(0.0,),
        planos_z=(z_ini, z_fin),
    )

    # Verifica que nada en la zona de apoyo exterior baje de y = 0.280 antes de exportar.
    piezas = piezas_organicas + piezas_apoyo
    y_min_apoyo = min(
        v.co.z
        for obj in piezas
        for v in obj.data.vertices
        if -3.40 <= v.co.x <= -3.00
    )
    print(f"[VERIF cubierta] apoyo x=-3.20 minY={y_min_apoyo:.4f} m (objetivo 0.2800 m)")

    return exportar_modelo(
        piezas,
        ruta_relativa,
        max_tris=1500,
        angulo_arista=45.0,
        apoyar_suelo=True,
        centrar_xy=False,
    )


# ---------------------------------------------------------------------------
# 5. VIGA MODULAR DE CELOSÍA WARREN (0.24 x 0.48 x 6.00 m)
# ---------------------------------------------------------------------------


def construir_viga(ruta_relativa="Mercado/mercado_viga.fbx"):
    limpiar_escena()
    piezas = []

    ancho_x = 0.24
    alto_y = 0.48
    largo_z = 6.00
    hx = ancho_x * 0.5
    hz = largo_z * 0.5

    hx_c = hx - 0.004
    ala_g = 0.046
    alma_hx = 0.032
    alma_h = 0.056

    # Cordón superior en T (ala superior de 0.232 m + nervio central).
    y_top = alto_y - 0.004
    perfil_sup = [
        (-hx_c, y_top),
        (hx_c, y_top),
        (hx_c, y_top - ala_g),
        (alma_hx, y_top - ala_g),
        (alma_hx, y_top - ala_g - alma_h),
        (-alma_hx, y_top - ala_g - alma_h),
        (-alma_hx, y_top - ala_g),
        (-hx_c, y_top - ala_g),
    ]
    piezas.append(perfil_extruido_z("CordonSuperiorT", perfil_sup, -hz + 0.04, hz - 0.04, subdiv_z=6, material="hierro"))

    # Cordón inferior en T invertida.
    y_bot = 0.004
    perfil_inf = [
        (-hx_c, y_bot),
        (hx_c, y_bot),
        (hx_c, y_bot + ala_g),
        (alma_hx, y_bot + ala_g),
        (alma_hx, y_bot + ala_g + alma_h),
        (-alma_hx, y_bot + ala_g + alma_h),
        (-alma_hx, y_bot + ala_g),
        (-hx_c, y_bot + ala_g),
    ]
    piezas.append(perfil_extruido_z("CordonInferiorT", perfil_inf, -hz + 0.04, hz - 0.04, subdiv_z=6, material="hierro"))

    # Placas de testa exactas en z = ±3.00 y placas cartela atornilladas.
    for signo, lado in ((-1.0, "Sur"), (1.0, "Norte")):
        piezas.append(
            caja_u(
                f"PlacaTesta_{lado}",
                centro_u=(0.0, alto_y * 0.5, signo * (hz - 0.02)),
                tamano_u=(ancho_x, alto_y, 0.04),
                material="hierro",
            )
        )
        piezas.append(
            caja_u(
                f"CartelaExtremo_{lado}",
                centro_u=(0.0, alto_y * 0.5, signo * (hz - 0.24)),
                tamano_u=(0.088, alto_y - 0.09, 0.40),
                material="hierro",
            )
        )
        for s_x in (-1.0, 1.0):
            piezas.append(
                caja_u(
                    f"PletinaCartela_{lado}_{int(s_x)}",
                    centro_u=(s_x * 0.054, alto_y * 0.5, signo * (hz - 0.22)),
                    tamano_u=(0.022, 0.24, 0.26),
                    material="hierro",
                )
            )

    # Celosía abierta en Warren a ambos lados del tramo central de medallones.
    y_nudo_inf = 0.085
    y_nudo_sup = alto_y - 0.085
    z_cartela = 2.56
    z_centro_lim = 0.64
    n_diag_lado = 6
    paso_z = (z_cartela - z_centro_lim) / n_diag_lado

    for signo, lado in ((-1.0, "Sur"), (1.0, "Norte")):
        for i in range(n_diag_lado):
            za = signo * (z_centro_lim + i * paso_z)
            zb = signo * (z_centro_lim + (i + 1) * paso_z)
            if i % 2 == 0:
                pa = (0.0, y_nudo_inf, za)
                pb = (0.0, y_nudo_sup, zb)
            else:
                pa = (0.0, y_nudo_sup, za)
                pb = (0.0, y_nudo_inf, zb)
            piezas.append(
                liston_u(
                    f"Warren_{lado}_{i}",
                    pa,
                    pb,
                    ancho=0.056,
                    alto=0.056,
                    material="hierro",
                )
            )

        for j, zm in enumerate((z_centro_lim, z_centro_lim + 3 * paso_z)):
            piezas.append(
                liston_u(
                    f"Montante_{lado}_{j}",
                    (0.0, y_nudo_inf, signo * zm),
                    (0.0, y_nudo_sup, signo * zm),
                    ancho=0.054,
                    alto=0.068,
                    material="hierro",
                )
            )
            # Pletinas de nudo / empalme sobre los montantes principales.
            for s_y, yc_p in ((-1, 0.068), (1, alto_y - 0.068)):
                piezas.append(
                    caja_u(
                        f"EmpalmeNudo_{lado}_{j}_{s_y}",
                        centro_u=(0.0, yc_p, signo * zm),
                        tamano_u=(0.098, 0.052, 0.14),
                        material="hierro",
                    )
                )

    # Montante fino central entre los dos medallones.
    piezas.append(
        liston_u(
            "MontanteCentral",
            (0.0, y_nudo_inf, 0.0),
            (0.0, y_nudo_sup, 0.0),
            ancho=0.048,
            alto=0.068,
            material="hierro",
        )
    )

    # Par de aros / medallones circulares forjados en el centro (16 lados para contorno limpio).
    radio_aro = 0.165
    y_aro = alto_y * 0.5
    for idx_a, z_aro in enumerate((-0.32, 0.32)):
        pts_aro = [
            (z_aro + math.cos(2.0 * math.pi * k / 16.0) * radio_aro, y_aro + math.sin(2.0 * math.pi * k / 16.0) * radio_aro)
            for k in range(16)
        ]
        piezas.append(
            cinta_plana(
                f"MedallonCentro_{idx_a}",
                pts_aro,
                ancho_prof=0.074,
                espesor_rad=0.044,
                plano="ZY",
                desp_prof=0.0,
                cerrar=True,
                material="hierro",
            )
        )
        # 4 abrazaderas forjadas en cruz que sujetan cada medallón a los cordones y montantes.
        for s_y, y_ab in ((-1, y_aro - radio_aro), (1, y_aro + radio_aro)):
            piezas.append(
                caja_u(
                    f"AbrazaderaV_{idx_a}_{s_y}",
                    centro_u=(0.0, y_ab, z_aro),
                    tamano_u=(0.092, 0.046, 0.072),
                    material="hierro",
                )
            )
        for s_z, z_ab in ((-1, z_aro - radio_aro), (1, z_aro + radio_aro)):
            piezas.append(
                caja_u(
                    f"AbrazaderaH_{idx_a}_{s_z}",
                    centro_u=(0.0, y_aro, z_ab),
                    tamano_u=(0.088, 0.068, 0.046),
                    material="hierro",
                )
            )

    mano_modular(
        piezas,
        amplitud=0.009,
        frecuencia=1.9,
        semilla=51,
        margen=0.16,
        limites_x=(-hx, hx),
        limites_y=(0.0, alto_y),
        limites_z=(-hz, hz),
        planos_z=(-hz, hz),
    )

    return exportar_modelo(
        piezas,
        ruta_relativa,
        max_tris=1500,
        angulo_arista=45.0,
        apoyar_suelo=True,
        centrar_xy=False,
    )


def generar():
    print("=== Generando Grupo 2: Mercado de Hierro ===")
    construir_columna("Mercado/mercado_columna_alta.fbx", altura_total=8.40, es_alta=True, semilla=11)
    construir_columna("Mercado/mercado_columna_baja.fbx", altura_total=5.40, es_alta=False, semilla=17)
    construir_arco("Mercado/mercado_arco.fbx")
    construir_cubierta("Mercado/mercado_cubierta.fbx")
    construir_viga("Mercado/mercado_viga.fbx")
    print("=== Grupo 2 completado ===")


main = generar


if __name__ == "__main__":
    generar()
