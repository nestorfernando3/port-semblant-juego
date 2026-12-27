"""Modelos Blender de arquitectura urbana y cielo del Mundo 4 (Ciudad Alta).

Referencias:
  - Diseño: escalinata entre fachadas, balcones, toldos,
    quiosco de música en la plaza y zepelines con barquilla, aletas y cabos.
  - Referencias/dibujos/ig-city-lights.png (siluetas de ciudad alta y zepelines).

Exporta en Assets/PortSemblant/Modelos/Mundo4/:
  - fachada_ciudad_alta.fbx  (Casa en terrazas de dos plantas con balcones, postigos y toldo)
  - quiosco_musica.fbx       (Quiosco octogonal de hierro y piedra para la plaza alta)
  - zepelin_ciudad.fbx       (Zepelín con casco nervado, barquilla, aletas cruciformes y cabos)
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


def _caja_u(nombre, centro_u, tamano_u, material="piedra", subdiv=(1, 1, 1), bisel=0.0, rot_deg=(0.0, 0.0, 0.0)):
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


def _liston_u(nombre, a_u, b_u, ancho, alto=None, material="hierro", subdiv_largo=1):
    return liston(nombre, u(*a_u), u(*b_u), ancho, alto=alto, material=material, subdiv_largo=subdiv_largo)


def generar_fachada_ciudad_alta():
    """Casa urbana de dos plantas (7.4 x 8.4 x 3.8 m, frente en +Z) con zócalo,
    toldo inclinado, ventanas con postigos, balcón de hierro forjado y cubierta inclinada.
    """
    limpiar_escena()
    piezas = []

    ancho = 7.40
    fondo = 3.60
    alto_muro = 6.95

    # Basamento de piedra y cuerpo principal encalado.
    piezas.append(_caja_u("ZocaloCasa", (0.0, 0.55, 0.0), (ancho + 0.14, 1.10, fondo + 0.14), material="piedra", bisel=0.02))
    piezas.append(_caja_u("CuerpoCasa", (0.0, 1.10 + (alto_muro - 1.10) * 0.5, 0.0), (ancho, alto_muro - 1.10, fondo), material="piedra_clara"))

    # Pilastras esquineras y línea de imposta entre primera y segunda planta.
    for s_x in (-1.0, 1.0):
        piezas.append(_caja_u(f"Pilastra_{int(s_x)}", (s_x * (ancho * 0.5 - 0.14), alto_muro * 0.5, fondo * 0.5 + 0.03), (0.32, alto_muro, 0.10), material="piedra"))
    piezas.append(_caja_u("ImpostaMedia", (0.0, 3.62, fondo * 0.5 + 0.07), (ancho + 0.24, 0.22, 0.22), material="piedra", bisel=0.015))
    piezas.append(_caja_u("CornisaCasa", (0.0, alto_muro + 0.14, fondo * 0.5 + 0.12), (ancho + 0.42, 0.28, 0.34), material="piedra", bisel=0.02))

    # Planta baja: portal en madera oscura a la izquierda y gran ventana comercial a la derecha bajo toldo.
    zf = fondo * 0.5
    piezas.append(_caja_u("MarcoPuerta", (-1.85, 1.48, zf + 0.04), (1.62, 2.76, 0.12), material="piedra"))
    piezas.append(_caja_u("HojaPuerta", (-1.85, 1.35, zf + 0.08), (1.30, 2.46, 0.08), material="madera_oscura"))
    piezas.append(_caja_u("MontantePuerta", (-1.85, 2.68, zf + 0.085), (1.30, 0.34, 0.07), material="vidrio"))

    piezas.append(_caja_u("MarcoVentanaBaja", (1.45, 1.92, zf + 0.04), (2.30, 1.68, 0.12), material="piedra"))
    piezas.append(_caja_u("VidrioVentanaBaja", (1.45, 1.92, zf + 0.085), (1.96, 1.38, 0.07), material="vidrio"))
    piezas.append(_caja_u("ParteluzBajaV", (1.45, 1.92, zf + 0.115), (0.07, 1.40, 0.05), material="hierro"))
    piezas.append(_caja_u("AlfeizarBaja", (1.45, 1.04, zf + 0.12), (2.46, 0.14, 0.28), material="piedra"))

    # Toldo de tela proyectado sobre la planta baja con dos tirantes de hierro forjado.
    rejilla_toldo = []
    for iu in range(5):
        tu = iu / 4.0
        tx = -0.35 + tu * 3.65
        fila = []
        for iv in range(4):
            tv = iv / 3.0
            tz = zf + 0.06 + tv * 1.42
            ty = 3.24 - tv * 0.56 - math.sin(tv * math.pi) * 0.07
            fila.append(u(tx, ty, tz))
        rejilla_toldo.append(fila)
    piezas.append(lamina_curva("ToldoPlantaBaja", rejilla_toldo, material="tela_toldo", grosor=0.045))
    piezas.append(_caja_u("CenefaToldo", (1.48, 2.56, zf + 1.47), (3.65, 0.26, 0.04), material="tela_toldo"))
    for tx_s in (-0.30, 3.25):
        piezas.append(_liston_u(f"BrazoToldo_{int(tx_s * 10)}", (tx_s, 2.70, zf + 0.04), (tx_s, 2.68, zf + 1.46), 0.045, 0.045, material="hierro"))
        piezas.append(_liston_u(f"TornapuntaToldo_{int(tx_s * 10)}", (tx_s, 2.15, zf + 0.04), (tx_s, 2.68, zf + 0.92), 0.04, 0.04, material="hierro"))

    # Segunda planta: dos ventanales altos con postigos entreabiertos y un balcón corrido de hierro.
    for idx_v, vx in enumerate((-1.80, 1.80)):
        piezas.append(_caja_u(f"MarcoVentAlta_{idx_v}", (vx, 5.18, zf + 0.04), (1.52, 2.40, 0.12), material="piedra"))
        piezas.append(_caja_u(f"VidrioVentAlta_{idx_v}", (vx, 5.18, zf + 0.085), (1.20, 2.14, 0.07), material="vidrio"))
        piezas.append(_caja_u(f"ParteluzVent_{idx_v}", (vx, 5.18, zf + 0.115), (0.065, 2.14, 0.05), material="hierro"))
        piezas.append(_caja_u(f"TravesanoVent_{idx_v}", (vx, 5.42, zf + 0.115), (1.20, 0.065, 0.05), material="hierro"))
        piezas.append(_caja_u(f"PostigoIzq_{idx_v}", (vx - 0.90, 5.18, zf + 0.12), (0.48, 2.14, 0.06), material="madera_oscura", rot_deg=(0.0, 0.0, -18.0)))
        piezas.append(_caja_u(f"PostigoDer_{idx_v}", (vx + 0.90, 5.18, zf + 0.12), (0.48, 2.14, 0.06), material="madera_oscura", rot_deg=(0.0, 0.0, 18.0)))

    # Balcón corrido superior: losa de piedra, cuatro ménsulas forjadas y barandilla de barrotes.
    zb_ext = zf + 1.05
    piezas.append(_caja_u("LosaBalcon", (0.0, 3.84, zf + 0.54), (5.80, 0.16, 1.08), material="piedra", bisel=0.015))
    for mx in (-2.55, -0.85, 0.85, 2.55):
        pts_m = [u(mx, 3.24, zf + 0.02), u(mx, 3.48, zf + 0.42), u(mx, 3.76, zf + 0.94)]
        piezas.append(tubo_curvo(f"MensulaBalcon_{int(mx * 10)}", pts_m, 0.042, lados=5, material="hierro"))

    piezas.append(_liston_u("PasamanosBalconF", (-2.84, 4.86, zb_ext), (2.84, 4.86, zb_ext), 0.065, 0.055, material="hierro"))
    piezas.append(_liston_u("BarraInfBalconF", (-2.84, 4.02, zb_ext), (2.84, 4.02, zb_ext), 0.045, 0.045, material="hierro"))
    piezas.append(_liston_u("PasamanosBalconIzq", (-2.84, 4.86, zf), (-2.84, 4.86, zb_ext), 0.06, 0.055, material="hierro"))
    piezas.append(_liston_u("PasamanosBalconDer", (2.84, 4.86, zf), (2.84, 4.86, zb_ext), 0.06, 0.055, material="hierro"))
    for k in range(13):
        bx = -2.76 + k * (5.52 / 12.0)
        piezas.append(_liston_u(f"BarroteF_{k}", (bx, 3.92, zb_ext), (bx, 4.86, zb_ext), 0.032, 0.032, material="hierro"))
    for s_x in (-1.0, 1.0):
        for k in range(2):
            bz = zf + 0.34 + k * 0.38
            piezas.append(_liston_u(f"BarroteLat_{int(s_x)}_{k}", (s_x * 2.84, 3.92, bz), (s_x * 2.84, 4.86, bz), 0.032, 0.032, material="hierro"))

    # Cubierta a dos aguas con alero pronunciado y antepecho.
    perfil_techo = [
        (-fondo * 0.5 - 0.30, 0.0),
        (fondo * 0.5 + 0.36, 0.0),
        (0.0, 1.38),
    ]
    piezas.append(
        prisma_perfil(
            "TejadoCasa",
            perfil_techo,
            largo=ancho + 0.48,
            eje="X",
            centro=u(0.0, alto_muro + 0.10, 0.0),
            material="madera_oscura",
        )
    )

    mano_de_dibujo(piezas, amplitud=0.014, frecuencia=1.2, semilla=54, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/fachada_ciudad_alta.fbx", max_tris=2800, angulo_arista=45.0, apoyar_suelo=True)


def generar_quiosco_musica():
    """Quiosco de música octogonal de piedra y hierro forjado para la Plaza Alta.

    Diámetro 6.0 m, altura 6.55 m: basamento de piedra con peldaños al sur (-Z),
    ocho columnas esbeltas con barandilla calada y arcos en siete lados,
    y cúpula acampanada octogonal con pináculo.
    """
    limpiar_escena()
    piezas = []

    lados = 8
    r_base = 3.10
    r_col = 2.75
    h_base = 0.92
    h_col_top = 4.05

    # Basamento octogonal de piedra tallada con moldura de coronación.
    piezas.append(
        revolucion(
            "PodioQuiosco",
            [(r_base + 0.16, 0.0), (r_base + 0.16, 0.22), (r_base, 0.26), (r_base, h_base - 0.12), (r_base + 0.12, h_base)],
            centro=u(0.0, 0.0, 0.0),
            lados=lados,
            material="piedra",
            rot_deg=(0.0, 0.0, 22.5),
        )
    )
    piezas.append(
        revolucion(
            "SueloQuiosco",
            [(r_base - 0.06, h_base), (r_base - 0.06, h_base + 0.06)],
            centro=u(0.0, 0.0, 0.0),
            lados=lados,
            material="piedra_clara",
            rot_deg=(0.0, 0.0, 22.5),
        )
    )

    # Tres peldaños de acceso en la cara frontal (-Z, hacia el corazón de la plaza).
    for i in range(3):
        py = 0.16 + i * 0.30
        pz = -r_base - 0.72 + i * 0.36
        piezas.append(_caja_u(f"PeldanoQuiosco_{i}", (0.0, py, pz), (2.05, 0.32, 0.42), material="piedra_clara", bisel=0.015))

    # Ocho columnas de hierro fundido en los vértices del octógono.
    verts_col = []
    for i in range(lados):
        a = 2.0 * math.pi * (i + 0.5) / lados
        cx = math.cos(a) * r_col
        cz = math.sin(a) * r_col
        verts_col.append((cx, cz))
        piezas.append(
            revolucion(
                f"ColQuiosco_{i}",
                [
                    (0.14, h_base),
                    (0.12, h_base + 0.24),
                    (0.072, h_base + 0.36),
                    (0.064, h_col_top - 0.24),
                    (0.12, h_col_top - 0.06),
                    (0.13, h_col_top + 0.08),
                ],
                centro=u(cx, 0.0, cz),
                lados=8,
                material="hierro",
            )
        )

    # Barandilla en 7 lados (deja abierta la cara de acceso hacia -Z: lado entre vértices 5 y 6)
    # y arcos calados de hierro en los 8 lados.
    for i in range(lados):
        x0, z0 = verts_col[i]
        x1, z1 = verts_col[(i + 1) % lados]
        xm, zm = (x0 + x1) * 0.5, (z0 + z1) * 0.5
        es_entrada = zm < -2.2 and abs(xm) < 0.5

        # Friso superior y arco calado bajo la cornisa.
        piezas.append(_liston_u(f"VigaQuiosco_{i}", (x0, h_col_top + 0.08, z0), (x1, h_col_top + 0.08, z1), 0.11, 0.18, material="hierro"))
        pts_arco = []
        for k in range(7):
            t = k / 6.0
            xa = x0 + (x1 - x0) * t
            za = z0 + (z1 - z0) * t
            ya = h_col_top - 0.52 + math.sin(math.pi * t) * 0.48
            pts_arco.append(u(xa, ya, za))
        piezas.append(tubo_curvo(f"ArcoQuiosco_{i}", pts_arco, 0.036, lados=5, material="hierro"))

        if not es_entrada:
            piezas.append(_liston_u(f"BarandaSup_{i}", (x0, h_base + 0.92, z0), (x1, h_base + 0.92, z1), 0.055, 0.055, material="hierro"))
            piezas.append(_liston_u(f"BarandaInf_{i}", (x0, h_base + 0.16, z0), (x1, h_base + 0.16, z1), 0.045, 0.045, material="hierro"))
            for k in range(3):
                t = (k + 1) / 4.0
                bx = x0 + (x1 - x0) * t
                bz = z0 + (z1 - z0) * t
                piezas.append(_liston_u(f"BalaustreQ_{i}_{k}", (bx, h_base + 0.16, bz), (bx, h_base + 0.92, bz), 0.030, 0.030, material="hierro"))

    # Cubierta octogonal acampanada con tambor y pináculo de hierro.
    piezas.append(
        revolucion(
            "CupulaQuiosco",
            [
                (r_col + 0.52, h_col_top + 0.12),
                (r_col + 0.52, h_col_top + 0.24),
                (r_col + 0.15, h_col_top + 0.58),
                (r_col * 0.62, h_col_top + 1.20),
                (r_col * 0.26, h_col_top + 1.75),
                (0.36, h_col_top + 1.98),
                (0.28, h_col_top + 2.18),
                (0.05, h_col_top + 2.55),
            ],
            centro=u(0.0, 0.0, 0.0),
            lados=lados,
            material="hierro",
            rot_deg=(0.0, 0.0, 22.5),
        )
    )

    mano_de_dibujo(piezas, amplitud=0.011, frecuencia=1.5, semilla=55, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/quiosco_musica.fbx", max_tris=3200, angulo_arista=45.0, apoyar_suelo=True)


def generar_zepelin_ciudad():
    """Zepelín rígido en el cielo de atardecer: casco nervado (26 m de largo),
    barquilla suspendida con ventanales, cuatro aletas cruciformes de cola y cabos.
    """
    limpiar_escena()
    piezas = []

    largo = 26.0
    radio_max = 3.25
    y_eje = 6.10

    # 1. Casco fusiforme nervado a lo largo del eje X (12 lados x 13 anillos).
    n_anillos = 13
    lados = 12
    bm = bmesh.new()
    anillos = []
    for j in range(1, n_anillos):
        t = j / n_anillos  # 0 = popa (-X), 1 = proa (+X)
        x = (t - 0.5) * largo
        # Perfil clásico de dirigible: proa algo más llena (+X), popa afilada (-X).
        perfil = math.sin(math.pi * (t ** 0.86)) ** 0.78
        r = max(0.22, radio_max * perfil)
        fila = []
        for i in range(lados):
            a = 2.0 * math.pi * i / lados
            fila.append(bm.verts.new(u(x, y_eje + math.sin(a) * r, math.cos(a) * r)))
        anillos.append(fila)

    p_popa = bm.verts.new(u(-largo * 0.5, y_eje, 0.0))
    p_proa = bm.verts.new(u(largo * 0.5, y_eje, 0.0))
    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((p_popa, anillos[0][ni], anillos[0][i]))
        bm.faces.new((p_proa, anillos[-1][i], anillos[-1][ni]))
    for j in range(len(anillos) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((anillos[j][i], anillos[j][ni], anillos[j + 1][ni], anillos[j + 1][i]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh_casco = bpy.data.meshes.new("CascoZepelin")
    bm.to_mesh(mesh_casco)
    bm.free()
    obj_casco = bpy.data.objects.new("CascoZepelin", mesh_casco)
    bpy.context.collection.objects.link(obj_casco)
    obj_casco.data.materials.append(mat("piedra"))
    piezas.append(obj_casco)

    # Cono metálico de proa y dos anillos de refuerzo del casco.
    piezas.append(cilindro("ConoProa", u(largo * 0.5 - 0.95, y_eje, 0.0), 1.15, 0.88, 0.06, lados=10, material="hierro", rot_deg=(0.0, 90.0, 0.0)))
    for x_banda in (-5.0, 4.2):
        t_b = (x_banda / largo) + 0.5
        r_b = radio_max * (math.sin(math.pi * (t_b ** 0.86)) ** 0.78) + 0.06
        aro = [u(x_banda, y_eje + math.sin(2.0 * math.pi * k / 12.0) * r_b, math.cos(2.0 * math.pi * k / 12.0) * r_b) for k in range(12)]
        piezas.append(tubo_curvo(f"Cuaderna_{int(x_banda)}", aro, 0.08, lados=5, material="hierro", cerrar=True))

    # 2. Cuatro aletas cruciformes en popa (-X): dorsal, ventral, babor y estribor.
    # Perfil trapezoidal de aleta en plano (X, radio).
    aleta_vert = [(-11.8, 0.35), (-7.2, 0.65), (-8.6, 4.35), (-11.6, 3.85)]
    piezas.append(prisma_perfil("AletaDorsal", [(ax, y_eje + ay) for ax, ay in aleta_vert], largo=0.16, eje="Y", centro=(0.0, 0.0, 0.0), material="hierro"))
    piezas.append(prisma_perfil("AletaVentral", [(ax, y_eje - ay) for ax, ay in aleta_vert], largo=0.16, eje="Y", centro=(0.0, 0.0, 0.0), material="hierro"))

    # Aletas horizontales en plano (X, Z) con pequeño espesor en Y.
    for signo, nombre_a in ((-1.0, "AletaBabor"), (1.0, "AletaEstribor")):
        pts_h = [(-11.8, signo * 0.35), (-7.2, signo * 0.65), (-8.6, signo * 4.35), (-11.6, signo * 3.85)]
        piezas.append(prisma_perfil(nombre_a, pts_h, largo=0.16, eje="Z", centro=(0.0, 0.0, y_eje), material="hierro"))
        # Tirante diagonal entre aleta horizontal y aleta dorsal.
        piezas.append(_liston_u(f"RiostraAleta_{nombre_a}", (-10.0, y_eje + 2.90, 0.0), (-10.0, y_eje, signo * 2.90), 0.06, 0.06, material="cuerda"))

    # 3. Barquilla suspendida bajo el vientre con cabina acristalada y cola de motor.
    y_barq = 1.65
    piezas.append(_caja_u("CuerpoBarquilla", (1.2, y_barq, 0.0), (5.80, 1.32, 1.56), material="madera_oscura", bisel=0.10))
    piezas.append(_caja_u("CabinaVentanas", (1.8, y_barq + 0.16, 0.0), (4.20, 0.66, 1.62), material="vidrio"))
    piezas.append(_caja_u("QuillaBarquilla", (1.2, y_barq - 0.72, 0.0), (4.90, 0.24, 1.12), material="hierro"))
    piezas.append(_caja_u("BarquillaPopaMotor", (-4.8, y_barq + 0.45, 0.0), (2.40, 0.85, 0.92), material="hierro", bisel=0.06))
    # Hélice trasera en la barquilla de motor.
    piezas.append(_caja_u("HeliceA", (-6.15, y_barq + 0.45, 0.0), (0.10, 1.55, 0.16), material="madera"))
    piezas.append(_caja_u("HeliceB", (-6.15, y_barq + 0.45, 0.0), (0.10, 0.16, 1.55), material="madera"))

    # 4. Cabos de suspensión tensados entre el casco y ambas barquillas + dos cabos de amarre en proa.
    anclajes_cabos = [
        ((3.6, y_barq + 0.62, 0.68), (5.2, y_eje - 2.35, 1.65)),
        ((3.6, y_barq + 0.62, -0.68), (5.2, y_eje - 2.35, -1.65)),
        ((1.2, y_barq + 0.62, 0.68), (1.2, y_eje - 2.85, 1.75)),
        ((1.2, y_barq + 0.62, -0.68), (1.2, y_eje - 2.85, -1.75)),
        ((-1.2, y_barq + 0.62, 0.68), (-2.2, y_eje - 2.75, 1.65)),
        ((-1.2, y_barq + 0.62, -0.68), (-2.2, y_eje - 2.75, -1.65)),
        ((-4.2, y_barq + 0.85, 0.42), (-4.0, y_eje - 2.55, 1.40)),
        ((-4.2, y_barq + 0.85, -0.42), (-4.0, y_eje - 2.55, -1.40)),
        ((-5.4, y_barq + 0.85, 0.42), (-6.2, y_eje - 2.15, 1.15)),
        ((-5.4, y_barq + 0.85, -0.42), (-6.2, y_eje - 2.15, -1.15)),
    ]
    for idx_c, (pa, pb) in enumerate(anclajes_cabos):
        piezas.append(_liston_u(f"CaboSusp_{idx_c}", pa, pb, 0.065, 0.065, material="cuerda"))

    # Dos cabos de amarre colgando con catenaria suave desde el casco de proa y la barquilla.
    cabo_proa = [
        u(10.8, y_eje - 0.65, 0.0),
        u(10.2, y_eje - 2.65, 0.16),
        u(9.3, y_eje - 4.65, 0.22),
        u(8.6, 0.25, 0.12),
    ]
    piezas.append(tubo_curvo("CaboAmarreProa", cabo_proa, 0.065, lados=5, material="cuerda"))
    cabo_popa = [
        u(-1.4, y_barq - 0.62, 0.0),
        u(-2.6, y_barq - 1.18, -0.14),
        u(-3.6, 0.18, -0.20),
    ]
    piezas.append(tubo_curvo("CaboAmarrePopa", cabo_popa, 0.055, lados=5, material="cuerda"))

    mano_de_dibujo(piezas, amplitud=0.025, frecuencia=0.5, semilla=56, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/zepelin_ciudad.fbx", max_tris=2400, angulo_arista=48.0, apoyar_suelo=True)


def generar():
    return {
        "fachada_ciudad_alta": generar_fachada_ciudad_alta(),
        "quiosco_musica": generar_quiosco_musica(),
        "zepelin_ciudad": generar_zepelin_ciudad(),
    }


if __name__ == "__main__":
    generar()
