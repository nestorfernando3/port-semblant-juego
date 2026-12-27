"""Genera los modelos de luces de fiesta y piezas de signos del Mundo 5 (Barrio Viejo).

Referencias de Néstor:
  - ig-city-lights.png e ig-luna-y-paraguas.png: puntos de luz nocturnos, halos y cúpulas de farolillos.
  - ig-girasol.png e ig-paisaje-cuerpo.png: macetero orgánico y ramas nocturnas.

Exporta en Assets/PortSemblant/Modelos/Mundo5/:
  - guirnalda_fiesta.fbx (<= 1500 tris): tendido catenario de bombillas, farolillos y banderines.
  - farol_noche.fbx      (<= 1200 tris): farola nocturna de hierro con cuello curvo y linterna.
  - caballete_postal.fbx (<= 1200 tris): caballete de madera con soporte para postal o plano.
  - tambor_carnaval.fbx  (<= 1400 tris): tambor artesanal de madera con cuerdas y cajón de percusión.
  - perchero_mascaras.fbx(<= 1200 tris): perchero de madera y hierro para máscaras inventadas y cintas.
  - macetero_noche.fbx   (<= 1000 tris): macetero de cerámica con follaje nocturno.
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun_m5 import (
    caja_u,
    cilindro_u,
    esfera_u,
    exportar_m5,
    lamina_u,
    limpiar_escena,
    liston_u,
    mano_de_dibujo,
    prisma_u,
    revolucion_u,
    tubo_u,
)


def construir_guirnalda_fiesta():
    """Guirnalda de luces de fiesta de 8,4 m que se cuelga en alto (y_base = 0 en el modelo; se eleva en escena)."""
    limpiar_escena()
    piezas = []

    span = 8.40
    caida = 0.85
    y_techo = 1.45  # Centro cuelga a y ≈ 0,60; extremos en y = 1,45 (minY >= 0).

    # Cable principal en catenaria.
    n_pts = 13
    pts_cable = []
    for i in range(n_pts):
        t = i / (n_pts - 1)
        x = -span * 0.5 + span * t
        s = 2.0 * t - 1.0  # -1..+1
        y = y_techo - caida * (1.0 - s * s)
        z = math.sin(t * math.pi) * 0.08
        pts_cable.append((x, y, z))
    piezas.append(tubo_u("cable_guirnalda", pts_cable, 0.022, lados=5, material="cuerda"))

    # 9 luces de fiesta alternando bombillas redondas y farolillos de papel plegado + banderines.
    n_luces = 9
    for k in range(n_luces):
        t = (k + 0.5) / n_luces
        x = -span * 0.5 + span * t
        s = 2.0 * t - 1.0
        yc = y_techo - caida * (1.0 - s * s)
        zc = math.sin(t * math.pi) * 0.08

        # Cordel corto y casquillo.
        largo_c = 0.24 if k % 2 == 0 else 0.34
        piezas.append(tubo_u(f"cordel_{k}", [(x, yc, zc), (x, yc - largo_c, zc)], 0.012, lados=4, material="cuerda"))
        piezas.append(cilindro_u(f"casquillo_{k}", x, yc - largo_c - 0.05, zc, 0.06, 0.045, 0.035, lados=6, material="hierro"))

        if k % 2 == 1:
            # Farolillo nocturno ahusado (guiño a ig-luna-y-paraguas.png).
            piezas.append(
                esfera_u(f"farolillo_{k}", x, yc - largo_c - 0.21, zc, 0.16, 0.19, 0.16, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.06, semilla=60 + k)
            )
            piezas.append(cilindro_u(f"fleco_{k}", x, yc - largo_c - 0.44, zc, 0.09, 0.04, 0.015, lados=5, material="tela_fiesta"))
        else:
            # Bombilla cálida de verbena.
            piezas.append(
                esfera_u(f"bombilla_{k}", x, yc - largo_c - 0.14, zc, 0.11, 0.13, 0.11, seg_u=7, seg_v=5, material="luz_fiesta", ruido=0.04, semilla=70 + k)
            )

        # Banderín triangular entre cada par de luces.
        if k < n_luces - 1:
            tb = (k + 1.0) / n_luces
            xb = -span * 0.5 + span * tb
            sb = 2.0 * tb - 1.0
            yb = y_techo - caida * (1.0 - sb * sb)
            zb = math.sin(tb * math.pi) * 0.08
            perfil_b = [(-0.22, 0.0), (0.22, 0.0), (0.02, -0.34)]
            piezas.append(prisma_u(f"banderin_{k}", perfil_b, 0.02, xb, yb - 0.02, zb, "tela_fiesta" if k % 2 == 0 else "tela"))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.1, semilla=57, proteger_suelo=False)
    return exportar_m5(piezas, "guirnalda_fiesta.fbx", max_tris=1500, angulo_arista=50.0, apoyar_suelo=True)


def construir_farol_noche():
    """Farola nocturna de hierro forjado con basa de piedra y cuello encorvado (3,85 m)."""
    limpiar_escena()
    piezas = []

    piezas.append(revolucion_u("basa_farol", [(0.34, 0.0), (0.30, 0.18), (0.20, 0.42), (0.14, 0.58)], 0.0, 0.0, 0.0, lados=8, material="piedra_calle"))
    piezas.append(cilindro_u("fuste_farol", 0.0, 0.54, 0.0, 2.75, 0.095, 0.055, lados=8, anillos=2, material="hierro"))
    # Anillo decorativo medio.
    piezas.append(revolucion_u("anillo_farol", [(0.075, -0.05), (0.13, 0.0), (0.075, 0.05)], 0.0, 1.95, 0.0, lados=8, material="hierro"))

    # Cuello curvado en cayado hacia +Z.
    pts_cuello = [
        (0.0, 3.24, 0.0),
        (0.0, 3.64, 0.14),
        (0.0, 3.84, 0.46),
        (0.0, 3.74, 0.78),
        (0.0, 3.52, 0.86),
    ]
    piezas.append(tubo_u("cuello_farol", pts_cuello, [0.052, 0.045, 0.040, 0.036, 0.032], lados=6, material="hierro"))
    # Ménsula en voluta bajo el brazo.
    pts_vol = [(0.0, 2.90, 0.06), (0.0, 3.22, 0.34), (0.0, 3.52, 0.48), (0.0, 3.44, 0.30)]
    piezas.append(tubo_u("voluta_farol", pts_vol, 0.024, lados=5, material="hierro"))

    # Linterna hexagonal luminosa.
    piezas.append(cilindro_u("capucha_farol", 0.0, 3.38, 0.86, 0.20, 0.28, 0.05, lados=6, material="hierro"))
    piezas.append(cilindro_u("cristal_farol", 0.0, 2.98, 0.86, 0.40, 0.17, 0.24, lados=6, material="luz_fiesta"))
    piezas.append(cilindro_u("fondo_farol", 0.0, 2.86, 0.86, 0.12, 0.04, 0.16, lados=6, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.012, frecuencia=1.8, semilla=58, proteger_suelo=True, inclinar_xz=(0.010, 0.0))
    return exportar_m5(piezas, "farol_noche.fbx", max_tris=1200, angulo_arista=48.0, apoyar_suelo=True)


def construir_caballete_postal():
    """Caballete de madera de taller/calle con repisa y marco inclinado para postales (2,15 m alto)."""
    limpiar_escena()
    piezas = []

    # Dos patas delanteras inclinadas hacia atrás y una tercera pata trasera de apoyo.
    piezas.append(liston_u("pata_del_i", (-0.54, 0.0, 0.24), (-0.18, 2.02, -0.06), 0.072, 0.072, "madera_oscura"))
    piezas.append(liston_u("pata_del_d", (0.54, 0.0, 0.24), (0.18, 2.02, -0.06), 0.072, 0.072, "madera_oscura"))
    piezas.append(liston_u("pata_trasera", (0.0, 0.0, -0.78), (0.0, 1.94, -0.09), 0.072, 0.072, "madera_oscura"))
    piezas.append(liston_u("trav_bajo", (-0.42, 0.52, 0.16), (0.42, 0.52, 0.16), 0.06, 0.06, "madera"))
    piezas.append(liston_u("trav_tras", (0.0, 0.60, 0.14), (0.0, 0.60, -0.54), 0.055, 0.055, "madera"))

    # Repisa de apoyo y tablero de respaldo (inclinados ~8° hacia arriba mirando a +Z).
    piezas.append(caja_u("repisa_caballete", 0.0, 1.02, 0.22, 1.38, 0.08, 0.24, "madera", rot_u=(-8.0, 0.0, 0.0)))
    piezas.append(caja_u("tablero_caballete", 0.0, 1.54, 0.10, 1.24, 0.96, 0.07, "madera", rot_u=(-8.0, 0.0, 0.0)))
    # Remate superior sujetando la lámina.
    piezas.append(caja_u("pinza_sup", 0.0, 2.04, 0.04, 0.42, 0.10, 0.12, "madera_oscura", rot_u=(-8.0, 0.0, 0.0)))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.2, semilla=59, proteger_suelo=True)
    return exportar_m5(piezas, "caballete_postal.fbx", max_tris=1200, angulo_arista=48.0, apoyar_suelo=True)


def construir_tambor_carnaval():
    """Par de tambores artesanales de madera con tensores de cuerda y cajón de percusión."""
    limpiar_escena()
    piezas = []

    # Tambor principal troncocónico (altura 0,94 m) con parche claro y tensores de soga.
    perfil_t = [(0.16, 0.0), (0.20, 0.24), (0.28, 0.64), (0.26, 0.90), (0.24, 0.94)]
    piezas.append(revolucion_u("tambor_cuerpo", perfil_t, -0.22, 0.0, 0.08, lados=12, material="madera"))
    piezas.append(cilindro_u("tambor_parche", -0.22, 0.92, 0.08, 0.04, 0.255, 0.255, lados=12, material="tela"))
    piezas.append(revolucion_u("aro_sup", [(0.265, 0.85), (0.29, 0.89), (0.265, 0.93)], -0.22, 0.0, 0.08, lados=12, material="madera_oscura", tapas=False))
    piezas.append(revolucion_u("aro_med", [(0.25, 0.46), (0.275, 0.50), (0.25, 0.54)], -0.22, 0.0, 0.08, lados=12, material="cuerda", tapas=False))

    # 8 cuerdas tensadas en zigzag alrededor del tambor.
    for k in range(8):
        a0 = 2.0 * math.pi * k / 8.0
        a1 = 2.0 * math.pi * (k + 0.5) / 8.0
        p0 = (-0.22 + math.cos(a0) * 0.275, 0.89, 0.08 + math.sin(a0) * 0.275)
        p1 = (-0.22 + math.cos(a1) * 0.265, 0.50, 0.08 + math.sin(a1) * 0.265)
        piezas.append(tubo_u(f"cuerda_t_{k}", [p0, p1], 0.014, lados=4, material="cuerda"))

    # Cajón de madera al lado y tambor pequeño ligeramente inclinado.
    piezas.append(caja_u("cajon_percusion", 0.36, 0.28, -0.06, 0.56, 0.56, 0.46, "madera_oscura", rot_u=(0.0, -18.0, 0.0)))
    piezas.append(caja_u("tapa_cajon", 0.36, 0.57, -0.06, 0.60, 0.05, 0.50, "madera", rot_u=(0.0, -18.0, 0.0)))
    # Dos baquetas cruzadas sobre el cajón.
    piezas.append(liston_u("baqueta_1", (0.16, 0.62, -0.22), (0.54, 0.62, 0.14), 0.025, 0.025, "madera"))
    piezas.append(liston_u("baqueta_2", (0.52, 0.64, -0.20), (0.20, 0.62, 0.16), 0.025, 0.025, "madera"))

    # Tambor compañero más bajo delante a la derecha.
    piezas.append(cilindro_u("tambor_chico", 0.32, 0.0, 0.38, 0.44, 0.14, 0.18, lados=10, material="madera"))
    piezas.append(cilindro_u("tambor_chico_parche", 0.32, 0.43, 0.38, 0.03, 0.185, 0.185, lados=10, material="tela"))

    mano_de_dibujo(piezas, amplitud=0.009, frecuencia=2.4, semilla=61, proteger_suelo=True)
    return exportar_m5(piezas, "tambor_carnaval.fbx", max_tris=1400, angulo_arista=48.0, apoyar_suelo=True)


def construir_perchero_mascaras():
    """Perchero artesanal de taller con brazos de hierro curvos y cintas para colgar máscaras del carnaval."""
    limpiar_escena()
    piezas = []

    # Base pesada de madera en cruz y mástil principal (1,95 m).
    piezas.append(caja_u("base_a", 0.0, 0.06, 0.0, 1.05, 0.12, 0.20, "madera_oscura"))
    piezas.append(caja_u("base_b", 0.0, 0.06, 0.0, 0.20, 0.12, 1.05, "madera_oscura"))
    piezas.append(cilindro_u("mastil", 0.0, 0.10, 0.0, 1.88, 0.07, 0.048, lados=8, material="madera"))
    piezas.append(esfera_u("remate_perchero", 0.0, 2.02, 0.0, 0.09, 0.10, 0.09, seg_u=8, seg_v=5, material="madera_oscura", ruido=0.04, semilla=62))

    # Travesaño horizontal y tres brazos curvos de hierro para sostener máscaras y cintas.
    piezas.append(liston_u("barra_perchero", (-0.68, 1.62, 0.0), (0.68, 1.62, 0.0), 0.06, 0.06, "madera"))
    for sx, h_b, tag in ((-0.54, 1.62, "i"), (0.0, 1.82, "c"), (0.54, 1.62, "d")):
        pts = [(sx, h_b, 0.0), (sx, h_b + 0.06, 0.22), (sx, h_b + 0.14, 0.34)]
        piezas.append(tubo_u(f"gancho_{tag}", pts, 0.022, lados=5, material="hierro"))

    # Cintas de tela ondeando suavemente colgadas de la barra.
    for k, cx in enumerate((-0.34, 0.28)):
        rej = []
        for j in range(5):
            t = j / 4.0
            y = 1.60 - t * 0.95
            z = 0.06 + math.sin(t * 2.4 + k) * 0.09
            rej.append([(cx - 0.07, y, z), (cx + 0.07, y, z)])
        piezas.append(lamina_u(f"cinta_{k}", rej, material="tela_fiesta" if k == 0 else "tela", grosor=0.018))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.0, semilla=63, proteger_suelo=True)
    return exportar_m5(piezas, "perchero_mascaras.fbx", max_tris=1200, angulo_arista=48.0, apoyar_suelo=True)


def construir_macetero_noche():
    """Macetero de barro torneado con hojas anchas y tallo curvo (eco de ig-girasol.png e ig-paisaje-cuerpo.png)."""
    limpiar_escena()
    piezas = []

    perfil_m = [(0.22, 0.0), (0.28, 0.22), (0.36, 0.56), (0.39, 0.66), (0.34, 0.68)]
    piezas.append(revolucion_u("tiesto", perfil_m, 0.0, 0.0, 0.0, lados=10, material="ceramica"))
    piezas.append(cilindro_u("tierra", 0.0, 0.58, 0.0, 0.08, 0.32, 0.32, lados=10, material="madera_oscura"))

    # Cinco hojas arqueadas abiertas en abanico con curva suave de 7 segmentos.
    for k in range(5):
        ang = math.radians(k * 72.0 + 18.0)
        ca, sa = math.cos(ang), math.sin(ang)
        alto_h = 0.62 + (k % 2) * 0.16
        rej = []
        for j in range(7):
            t = j / 6.0
            r = 0.06 + t * 0.54
            y = 0.65 + math.sin(t * math.pi * 0.82) * alto_h
            w = 0.035 + math.sin(t * math.pi) * 0.15
            rej.append([
                (r * ca - w * sa, y, r * sa + w * ca),
                (r * ca, y + 0.03 * math.sin(t * math.pi), r * sa),
                (r * ca + w * sa, y, r * sa - w * ca),
            ])
        piezas.append(lamina_u(f"hoja_{k}", rej, material="follaje", grosor=0.020))

    # Tallo alto central con brote luminoso nocturno.
    pts_tallo = [(0.0, 0.64, 0.0), (0.04, 1.05, 0.03), (-0.03, 1.44, -0.02), (0.02, 1.64, 0.04)]
    piezas.append(tubo_u("tallo_central", pts_tallo, [0.032, 0.026, 0.022, 0.018], lados=5, material="follaje"))
    piezas.append(esfera_u("brote_noche", 0.02, 1.72, 0.04, 0.13, 0.15, 0.13, seg_u=8, seg_v=5, material="tela_fiesta", ruido=0.10, semilla=65))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.2, semilla=64, proteger_suelo=True)
    return exportar_m5(piezas, "macetero_noche.fbx", max_tris=1000, angulo_arista=52.0, apoyar_suelo=True)


if __name__ == "__main__":
    construir_guirnalda_fiesta()
    construir_farol_noche()
    construir_caballete_postal()
    construir_tambor_carnaval()
    construir_perchero_mascaras()
    construir_macetero_noche()
