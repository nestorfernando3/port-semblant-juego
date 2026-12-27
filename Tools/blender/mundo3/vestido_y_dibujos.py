"""Modelos de vestido de escaparates, reflejos de transeúntes, mobiliario de terrazas
y remate de la Biblioteca de Hierro para la segunda pasada del Mundo 3 (El Pasaje).

Referencias de Néstor (Referencias/dibujos/):
  - ig-luna-y-paraguas.png (siluetas reflejadas con sombrilla y paños de luz)
  - ig-city-lights.png (ritmo vertical de vitrinas, fachadas y arquitectura de hierro)
  - ig-girasol.png (hojas amplias y gestos orgánicos en el mobiliario)

Exporta en Assets/PortSemblant/Modelos/Mundo3/:
  1. pasaje_escaparate_modas.fbx     (maniquí de costura, tres sombreros en pies, sombrereras y telas)
  2. pasaje_escaparate_relojes.fbx   (reloj de péndulo, relojes de sobremesa y panel de postales repetidas)
  3. pasaje_reflejo_transeunte.fbx   (siluetas pintadas de transeúntes y sombrilla sobre el cristal)
  4. pasaje_banco_maceta.fbx         (banco de forja de galería y macetero clásico con hojas tropicales)
  5. pasaje_biblioteca_remate.fbx    (Biblioteca de Hierro de Ciudad Alta: pórtico, frontón, tambor y cúpula nervada)
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun_m3 import (  # noqa: E402
    caja_u,
    cilindro_u,
    cinta_plana,
    exportar_modelo,
    lamina_curva,
    limpiar_escena,
    liston_u,
    mano_de_dibujo,
    revolucion_u,
    u,
)


def construir_escaparate_modas():
    """Interior de escaparate de modas y sombrerería: maniquí, sombreros en peanas, sombrereras y rollos."""
    limpiar_escena()
    piezas = []

    # 1. Maniquí de sastre a la izquierda (x = -0.82): pie trípode torneado, mástil y busto tallado.
    mx = -0.82
    piezas.append(cilindro_u("PieManiqui", (mx, 0.0, 0.02), 0.10, 0.24, 0.09, lados=8, material="madera_oscura"))
    for k in range(3):
        ang = math.radians(k * 120.0 + 30.0)
        piezas.append(liston_u(f"PataManiqui_{k}", (mx, 0.14, 0.02), (mx + math.cos(ang) * 0.28, 0.02, 0.02 + math.sin(ang) * 0.28), 0.036, 0.036, material="madera_oscura"))
    piezas.append(cilindro_u("MastilManiqui", (mx, 0.08, 0.02), 0.72, 0.028, 0.026, lados=8, material="laton"))
    perfil_busto = [
        (0.08, 0.76),
        (0.24, 0.84),
        (0.21, 1.00),
        (0.15, 1.18),
        (0.23, 1.38),
        (0.25, 1.50),
        (0.14, 1.60),
        (0.065, 1.66),
        (0.075, 1.78),
        (0.04, 1.84),
    ]
    piezas.append(revolucion_u("BustoManiqui", perfil_busto, (mx, 0.0, 0.02), lados=12, material="lienzo"))
    piezas.append(cilindro_u("RemateCuello", (mx, 1.82, 0.02), 0.10, 0.065, 0.035, lados=8, material="madera_oscura"))
    # Banda diagonal cruzada sobre el busto.
    piezas.append(liston_u("BandaBusto", (mx - 0.18, 1.54, 0.19), (mx + 0.17, 0.94, 0.19), 0.085, 0.025, material="acento_m3"))

    # 2. Sombrereras cilíndricas apiladas al extremo izquierdo (x = -1.48).
    piezas.append(cilindro_u("SombrereraInf", (-1.46, 0.0, -0.02), 0.34, 0.24, 0.24, lados=12, material="papel_m3"))
    piezas.append(cilindro_u("TapaSombInf", (-1.46, 0.31, -0.02), 0.06, 0.255, 0.255, lados=12, material="acento_m3"))
    piezas.append(cilindro_u("SombrereraSup", (-1.42, 0.37, 0.02), 0.28, 0.19, 0.19, lados=12, material="tela", rot_deg=(0.0, 0.0, 12.0)))
    piezas.append(cilindro_u("TapaSombSup", (-1.42, 0.62, 0.02), 0.05, 0.205, 0.205, lados=12, material="madera_oscura"))

    # 3. Tarima central con dos rollos de tela y tres sombreros de ala ancha en pies de latón.
    piezas.append(caja_u("TarimaModas", (0.58, 0.12, -0.02), (1.96, 0.24, 0.54), material="madera", bisel=0.012))
    piezas.append(cilindro_u("RolloTelaA", (-0.12, 0.24, 0.02), 0.72, 0.10, 0.10, lados=10, material="tela", rot_deg=(0.0, 6.0, 0.0)))
    piezas.append(cilindro_u("RolloTelaB", (0.12, 0.24, -0.04), 0.58, 0.095, 0.095, lados=10, material="acento_m3", rot_deg=(0.0, -8.0, 0.0)))

    sombreros = [
        (0.56, 1.34, 0.04, 0.30, 0.14, 14.0, "papel_m3"),
        (1.06, 0.96, 0.08, 0.27, 0.12, -16.0, "tela"),
        (1.44, 1.54, -0.06, 0.32, 0.16, 10.0, "lienzo"),
    ]
    for idx, (sx, sy, sz, ala, copa, tilt, mat_s) in enumerate(sombreros):
        piezas.append(cilindro_u(f"BasePieSomb_{idx}", (sx, 0.24, sz), 0.04, 0.11, 0.08, lados=8, material="laton"))
        piezas.append(cilindro_u(f"VarillaSomb_{idx}", (sx, 0.26, sz), sy - 0.28, 0.018, 0.016, lados=6, material="hierro"))
        perfil_somb = [
            (ala, 0.00),
            (ala * 0.96, 0.026),
            (ala * 0.56, 0.040),
            (ala * 0.52, copa),
            (ala * 0.36, copa + 0.03),
            (0.01, copa + 0.035),
        ]
        piezas.append(revolucion_u(f"Sombrero_{idx}", perfil_somb, (sx, sy, sz), lados=12, material=mat_s, rot_deg=(tilt, 0.0, 0.0)))
        piezas.append(cilindro_u(f"CintaSomb_{idx}", (sx, sy + 0.032, sz), 0.045, ala * 0.55, ala * 0.54, lados=12, material="madera_oscura", rot_deg=(tilt, 0.0, 0.0)))

    mano_de_dibujo(piezas, amplitud=0.007, frecuencia=2.2, semilla=51)
    return exportar_modelo(piezas, "Mundo3/pasaje_escaparate_modas.fbx", max_tris=1800, angulo_arista=45.0)


def construir_escaparate_relojes():
    """Interior de escaparate de relojería y postales: reloj de péndulo, relojes de mesa y panel de postales."""
    limpiar_escena()
    piezas = []

    # 1. Reloj alto de péndulo a la izquierda (x = -1.10, alto 2.18 m).
    rx = -1.10
    piezas.append(caja_u("BaseRelojPie", (rx, 0.16, -0.06), (0.64, 0.32, 0.42), material="madera_oscura", bisel=0.012))
    piezas.append(caja_u("CajaPendulo", (rx, 0.96, -0.08), (0.50, 1.32, 0.34), material="madera", bisel=0.012))
    piezas.append(caja_u("VentanaPendulo", (rx, 0.96, 0.10), (0.32, 0.92, 0.03), material="vidrio"))
    piezas.append(liston_u("VarillaPendulo", (rx, 1.40, 0.12), (rx + 0.06, 0.68, 0.12), 0.022, 0.022, material="laton"))
    piezas.append(cilindro_u("LentejaPendulo", (rx + 0.06, 0.66, 0.12), 0.036, 0.11, 0.11, lados=10, material="laton", rot_deg=(-90.0, 0.0, 0.0)))
    # Cabeza del reloj con esfera clara y agujas nítidas.
    piezas.append(caja_u("CabezaReloj", (rx, 1.84, -0.06), (0.62, 0.56, 0.38), material="madera_oscura", bisel=0.015))
    piezas.append(caja_u("CornisaReloj", (rx, 2.16, -0.04), (0.72, 0.10, 0.44), material="madera_oscura"))
    piezas.append(cilindro_u("BiselReloj", (rx, 1.84, 0.13), 0.045, 0.24, 0.24, lados=12, material="laton", rot_deg=(-90.0, 0.0, 0.0)))
    piezas.append(cilindro_u("EsferaReloj", (rx, 1.84, 0.165), 0.025, 0.20, 0.20, lados=12, material="loza", rot_deg=(-90.0, 0.0, 0.0)))
    piezas.append(liston_u("AgujaHora", (rx, 1.84, 0.195), (rx - 0.10, 1.92, 0.195), 0.022, 0.014, material="hierro"))
    piezas.append(liston_u("AgujaMin", (rx, 1.84, 0.195), (rx + 0.13, 1.98, 0.195), 0.018, 0.014, material="hierro"))

    # 2. Dos peanas escalonadas en el centro con relojes de sobremesa (x = -0.22, +0.26).
    piezas.append(caja_u("PeanaRelojA", (-0.22, 0.24, 0.02), (0.48, 0.48, 0.42), material="piedra_clara", bisel=0.010))
    piezas.append(caja_u("RelojMesaA", (-0.22, 0.68, 0.02), (0.36, 0.40, 0.22), material="madera_oscura", bisel=0.012))
    piezas.append(cilindro_u("EsferaMesaA", (-0.22, 0.70, 0.14), 0.028, 0.13, 0.13, lados=10, material="loza", rot_deg=(-90.0, 0.0, 0.0)))
    piezas.append(liston_u("AgujaMesaA", (-0.22, 0.70, 0.172), (-0.14, 0.78, 0.172), 0.016, 0.012, material="hierro"))

    piezas.append(caja_u("PeanaRelojB", (0.28, 0.16, 0.06), (0.44, 0.32, 0.38), material="piedra", bisel=0.010))
    piezas.append(cilindro_u("CupulaRelojB", (0.28, 0.32, 0.06), 0.34, 0.15, 0.14, lados=10, material="laton"))
    piezas.append(cilindro_u("EsferaMesaB", (0.28, 0.50, 0.21), 0.024, 0.10, 0.10, lados=10, material="loza", rot_deg=(-90.0, 0.0, 0.0)))

    # 3. Tablero inclinado de postales repetidas y marcos a la derecha (x = +1.12).
    px = 1.12
    piezas.append(caja_u("AtrilPostales", (px, 0.78, -0.06), (1.16, 1.50, 0.06), material="madera"))
    piezas.append(caja_u("MarcoAtrilSup", (px, 1.54, -0.04), (1.22, 0.07, 0.09), material="madera_oscura"))
    piezas.append(caja_u("MarcoAtrilInf", (px, 0.04, -0.04), (1.22, 0.08, 0.14), material="madera_oscura"))
    piezas.append(liston_u("PataAtrilPostA", (px - 0.44, 0.0, -0.26), (px - 0.44, 1.32, -0.09), 0.05, 0.05, material="madera_oscura"))
    piezas.append(liston_u("PataAtrilPostB", (px + 0.44, 0.0, -0.26), (px + 0.44, 1.32, -0.09), 0.05, 0.05, material="madera_oscura"))
    for fila in range(3):
        for col in range(3):
            cx = px - 0.36 + col * 0.36
            cy = 0.34 + fila * 0.42
            piezas.append(caja_u(f"PostalVit_{fila}_{col}", (cx, cy, 0.00), (0.28, 0.30, 0.024), material="papel_m3"))
            piezas.append(caja_u(f"BandaPostVit_{fila}_{col}", (cx, cy - 0.08, 0.018), (0.22, 0.06, 0.014), material="acento_m3"))
            piezas.append(caja_u(f"SilPostVit_{fila}_{col}", (cx, cy + 0.04, 0.018), (0.10, 0.12, 0.012), material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.007, frecuencia=2.1, semilla=52)
    return exportar_modelo(piezas, "Mundo3/pasaje_escaparate_relojes.fbx", max_tris=1800, angulo_arista=45.0)


def construir_reflejo_transeunte():
    """Reflejos pintados de transeúntes sobre el cristal del escaparate (sin sombra, siluetas curvas y fluidas).

    Siluetas perfiladas de abrigo acampanado, hombros, cuello y sombrilla abierta (eco de ig-luna-y-paraguas.png)
    más un segundo paseante de perfil con sombrero y cartera, acompañados de destellos diagonales del vidrio.
    """
    limpiar_escena()
    piezas = []

    def silueta_cuerpo(nombre, perfil_xyw, z_base=0.0):
        # Construye una silueta orgánica continua (falda, abrigo, cintura, hombros y cuello) en lamina_curva.
        rejilla = []
        for cx, cy, half_w in perfil_xyw:
            rejilla.append([u(cx - half_w, cy, z_base), u(cx, cy, z_base + 0.005), u(cx + half_w, cy, z_base)])
        return lamina_curva(nombre, rejilla, material="reflejo_oscuro", grosor=0.014)

    # 1. Paseante izquierda (x ~ -0.68): falda/abrigo acampanado, cintura entallada, hombros redondeados y sombrilla.
    perfil_a = [
        (-0.84, 0.02, 0.28),
        (-0.78, 0.36, 0.25),
        (-0.72, 0.74, 0.17),
        (-0.68, 1.02, 0.14),
        (-0.64, 1.24, 0.22),
        (-0.62, 1.38, 0.16),
        (-0.60, 1.47, 0.055),
    ]
    piezas.append(silueta_cuerpo("ReflejoCuerpoA", perfil_a, z_base=0.0))
    piezas.append(cilindro_u("ReflejoCabezaA", (-0.58, 1.58, 0.004), 0.016, 0.115, 0.115, lados=10, material="reflejo_oscuro", rot_deg=(-90.0, 0.0, 0.0)))
    # Sombrero ladeado con ala curva y copa suave.
    ala_a = [(-0.84, 1.63), (-0.58, 1.70), (-0.34, 1.61)]
    piezas.append(cinta_plana("ReflejoSombreroA", ala_a, ancho_prof=0.018, espesor_rad=0.055, plano="XY", desp_prof=0.006, material="reflejo_oscuro"))
    # Brazo arqueado sosteniendo la sombrilla abierta en cúpula rellena (eco directo de ig-luna-y-paraguas.png).
    brazo_a = [(-0.46, 1.26), (-0.34, 1.20), (-0.28, 1.34)]
    piezas.append(cinta_plana("ReflejoBrazoA", brazo_a, ancho_prof=0.016, espesor_rad=0.070, plano="XY", desp_prof=0.004, material="reflejo_oscuro"))
    piezas.append(liston_u("ReflejoMangoSombrilla", (-0.30, 1.28, 0.006), (-0.12, 2.02, 0.006), 0.020, 0.014, material="reflejo_oscuro"))
    rejilla_somb = []
    for k in range(7):
        t = k / 6.0
        sx = -0.60 + t * 0.96
        y_top = 1.78 + math.sin(t * math.pi) * 0.28
        y_bot = 1.72 + math.sin(t * math.pi) * 0.05
        rejilla_somb.append([u(sx, y_bot, 0.004), u(sx, (y_bot + y_top) * 0.5, 0.008), u(sx, y_top, 0.004)])
    piezas.append(lamina_curva("ReflejoCupulaSombrilla", rejilla_somb, material="reflejo_oscuro", grosor=0.014))

    # 2. Segundo transeúnte a la derecha (x ~ +0.82): abrigo en paso, sombrero y maletín en mano.
    perfil_b = [
        (0.70, 0.04, 0.20),
        (0.75, 0.42, 0.21),
        (0.79, 0.84, 0.18),
        (0.81, 1.18, 0.21),
        (0.82, 1.32, 0.15),
        (0.82, 1.40, 0.05),
    ]
    piezas.append(silueta_cuerpo("ReflejoCuerpoB", perfil_b, z_base=0.0))
    piezas.append(cilindro_u("ReflejoCabezaB", (0.83, 1.50, 0.004), 0.016, 0.105, 0.105, lados=10, material="reflejo_oscuro", rot_deg=(-90.0, 0.0, 0.0)))
    ala_b = [(0.66, 1.57), (0.83, 1.61), (1.02, 1.56)]
    piezas.append(cinta_plana("ReflejoSombreroB", ala_b, ancho_prof=0.018, espesor_rad=0.048, plano="XY", desp_prof=0.006, material="reflejo_oscuro"))
    piezas.append(caja_u("ReflejoMaletinB", (0.54, 0.62, 0.004), (0.24, 0.20, 0.016), material="reflejo_oscuro", rot_deg=(0.0, 0.0, 12.0)))
    piezas.append(liston_u("ReflejoBrazoB", (0.64, 1.12, 0.004), (0.56, 0.72, 0.004), 0.065, 0.014, material="reflejo_oscuro"))

    # 3. Dos bandas oblicuas suaves de reflejo del lucernario sobre el cristal.
    piezas.append(liston_u("BrilloVidrioRefA", (-1.42, 1.92, 0.010), (-0.92, 1.24, 0.010), 0.070, 0.010, material="reflejo_claro"))
    piezas.append(liston_u("BrilloVidrioRefB", (1.10, 1.88, 0.010), (1.46, 1.38, 0.010), 0.052, 0.010, material="reflejo_claro"))

    mano_de_dibujo(piezas, amplitud=0.006, frecuencia=2.2, semilla=53)
    return exportar_modelo(piezas, "Mundo3/pasaje_reflejo_transeunte.fbx", max_tris=700, angulo_arista=48.0)


def construir_banco_maceta():
    """Banco de forja de galería junto a una maceta clásica acanalada con hojas tropicales amplias."""
    limpiar_escena()
    piezas = []

    # 1. Banco de galería (x = -1.35..+0.45, z = 0): tres pies forjados + listones de madera.
    bx = -0.45
    for sx in (-0.82, 0.0, 0.82):
        px = bx + sx
        # Perfil lateral en S del soporte de hierro fundido.
        piezas.append(liston_u(f"PataDelBanco_{int(sx*10)}", (px, 0.0, 0.24), (px, 0.44, 0.22), 0.050, 0.046, material="hierro"))
        piezas.append(liston_u(f"PataTrasBanco_{int(sx*10)}", (px, 0.0, -0.24), (px, 0.90, -0.30), 0.050, 0.046, material="hierro"))
        piezas.append(liston_u(f"TravBanco_{int(sx*10)}", (px, 0.42, -0.24), (px, 0.44, 0.24), 0.044, 0.046, material="hierro"))
        if abs(sx) > 0.1:
            piezas.append(liston_u(f"Apoyabrazos_{int(sx*10)}", (px, 0.66, -0.24), (px, 0.64, 0.24), 0.042, 0.044, material="hierro"))
            piezas.append(liston_u(f"SoportBrazo_{int(sx*10)}", (px, 0.44, 0.22), (px, 0.64, 0.22), 0.036, 0.036, material="hierro"))

    # Listones de asiento y respaldo en madera cálida.
    for k in range(3):
        piezas.append(caja_u(f"TablaAsiento_{k}", (bx, 0.465, -0.15 + k * 0.16), (1.84, 0.042, 0.115), material="madera", bisel=0.008))
    for k in range(2):
        piezas.append(caja_u(f"TablaRespaldo_{k}", (bx, 0.66 + k * 0.17, -0.25 - k * 0.03), (1.84, 0.115, 0.040), material="madera", bisel=0.008, rot_deg=(-10.0, 0.0, 0.0)))

    # 2. Urna clásica de piedra con palma de abanico a la derecha (x = +1.18).
    ux = 1.18
    piezas.append(caja_u("PlintoMaceta", (ux, 0.12, 0.0), (0.64, 0.24, 0.64), material="piedra", bisel=0.012))
    perfil_urna = [
        (0.24, 0.24),
        (0.16, 0.34),
        (0.28, 0.56),
        (0.32, 0.78),
        (0.37, 0.86),
        (0.34, 0.90),
        (0.26, 0.82),
    ]
    piezas.append(revolucion_u("UrnaMaceta", perfil_urna, (ux, 0.0, 0.0), lados=10, material="piedra_clara"))

    # Siete hojas tropicales arqueadas (pinceladas orgánicas en volumen) brotando de la urna.
    for k in range(7):
        ang = math.radians(k * (360.0 / 7.0) + 18.0)
        ca, sa = math.cos(ang), math.sin(ang)
        largo = 0.72 + (k % 2) * 0.16
        alto_p = 0.66 + (k % 3) * 0.12
        rejilla = []
        for iu in range(5):
            tu = iu / 4.0
            rad_r = 0.06 + tu * largo
            y_h = 0.84 + math.sin(tu * math.pi * 0.72) * alto_p - tu * tu * 0.18
            ancho_h = math.sin(tu * math.pi) * 0.14 + 0.02
            fila = []
            for side in (-1.0, 0.0, 1.0):
                px = ux + ca * rad_r - sa * side * ancho_h
                pz = sa * rad_r + ca * side * ancho_h
                py = y_h - abs(side) * 0.025
                fila.append(u(px, py, pz))
            rejilla.append(fila)
        piezas.append(lamina_curva(f"HojaMaceta_{k}", rejilla, material="acento_m3", grosor=0.020))

    mano_de_dibujo(piezas, amplitud=0.009, frecuencia=2.0, semilla=54)
    return exportar_modelo(piezas, "Mundo3/pasaje_banco_maceta.fbx", max_tris=1500, angulo_arista=45.0)


def construir_biblioteca_remate():
    """Biblioteca de Hierro de Ciudad Alta para la vista final: podio, 5 arcos, frontón, tambor y cúpula nervada."""
    limpiar_escena()
    piezas = []

    # 1. Podio escalonado y cuerpo principal con 5 vanos altos (ancho 18 m, alto cuerpo 8.8 m).
    piezas.append(caja_u("PodioBiblioteca", (0.0, 0.80, 0.0), (24.0, 1.60, 8.6), material="piedra"))
    piezas.append(caja_u("CuerpoCentralBib", (0.0, 5.20, 0.40), (16.4, 7.20, 6.2), material="piedra_clara"))
    piezas.append(caja_u("AlaOesteBib", (-10.4, 4.30, 0.90), (4.8, 5.40, 5.2), material="piedra"))
    piezas.append(caja_u("AlaEsteBib", (10.4, 4.30, 0.90), (4.8, 5.40, 5.2), material="piedra"))
    for sx, lado in ((-1.0, "Oeste"), (1.0, "Este")):
        piezas.append(caja_u(f"CornisaAla_{lado}", (sx * 10.4, 7.12, 0.80), (5.2, 0.34, 5.6), material="hierro"))
        piezas.append(caja_u(f"VentAla_{lado}", (sx * 10.4, 4.45, -1.72), (2.2, 3.8, 0.18), material="vidrio"))
        piezas.append(caja_u(f"MarcoAlaI_{lado}", (sx * 10.4 - 1.25, 4.45, -1.78), (0.28, 4.2, 0.24), material="hierro"))
        piezas.append(caja_u(f"MarcoAlaD_{lado}", (sx * 10.4 + 1.25, 4.45, -1.78), (0.28, 4.2, 0.24), material="hierro"))
    piezas.append(caja_u("EntablamentoBib", (0.0, 9.05, 0.10), (17.6, 0.65, 6.8), material="piedra"))
    piezas.append(caja_u("CornisaBib", (0.0, 9.52, 0.0), (18.2, 0.34, 7.2), material="hierro"))

    # 2. Seis pilastras frontales de hierro + cinco ventanales altos acristalados en la fachada sur (-Z).
    for i in range(6):
        xp = -7.0 + i * 2.80
        piezas.append(caja_u(f"PilastraBib_{i}", (xp, 5.20, -2.85), (0.44, 7.20, 0.56), material="hierro"))
    for i in range(5):
        xv = -5.6 + i * 2.80
        piezas.append(caja_u(f"VentanaBib_{i}", (xv, 5.20, -2.74), (1.76, 5.60, 0.16), material="vidrio"))
        piezas.append(caja_u(f"ParteluzBib_{i}", (xv, 5.20, -2.84), (0.12, 5.60, 0.14), material="hierro"))
        arco_v = [(xv - 0.88 + k * 0.44, 7.60 + math.sin(math.pi * k / 4.0) * 0.62) for k in range(5)]
        piezas.append(cinta_plana(f"ArcoVentBib_{i}", arco_v, ancho_prof=0.22, espesor_rad=0.14, plano="XY", desp_prof=-2.85, material="hierro"))

    # 3. Frontón triangular clásico adelantado en la fachada sur (-Z = -3.42), completamente despejado del tambor.
    piezas.append(liston_u("FrontonIzq", (-6.0, 9.68, -3.42), (0.0, 12.10, -3.42), 0.36, 0.44, material="hierro"))
    piezas.append(liston_u("FrontonDer", (6.0, 9.68, -3.42), (0.0, 12.10, -3.42), 0.36, 0.44, material="hierro"))
    piezas.append(caja_u("BaseFronton", (0.0, 9.68, -3.42), (12.2, 0.28, 0.38), material="hierro"))
    rejilla_timp = [
        [u(-5.4, 9.75, -3.32), u(0.0, 9.75, -3.32), u(5.4, 9.75, -3.32)],
        [u(-2.7, 10.80, -3.32), u(0.0, 10.80, -3.32), u(2.7, 10.80, -3.32)],
        [u(-0.15, 11.90, -3.32), u(0.0, 11.90, -3.32), u(0.15, 11.90, -3.32)],
    ]
    piezas.append(lamina_curva("TimpanoBib", rejilla_timp, material="piedra_clara", grosor=0.28))
    piezas.append(cilindro_u("OculoFronton", (0.0, 10.65, -3.48), 0.24, 0.62, 0.62, lados=10, material="vidrio", rot_deg=(-90.0, 0.0, 0.0)))

    # 4. Tambor octogonal con ventanas + cúpula nervada de hierro y linterna (y = 9.6..17.6 m, atrasado en z = +0.75).
    piezas.append(cilindro_u("TamborCupula", (0.0, 9.60, 0.75), 2.30, 4.30, 4.20, lados=8, material="piedra_clara"))
    piezas.append(cilindro_u("AnilloTambor", (0.0, 11.85, 0.75), 0.30, 4.48, 4.48, lados=8, material="hierro"))
    perfil_cupula = [
        (4.22, 12.00),
        (4.05, 12.85),
        (3.45, 13.85),
        (2.35, 14.75),
        (1.10, 15.30),
        (0.88, 15.40),
    ]
    piezas.append(revolucion_u("CasqueteCupula", perfil_cupula, (0.0, 0.0, 0.75), lados=8, material="vidrio"))
    for k in range(8):
        ang = math.radians(k * 45.0)
        ca, sa = math.cos(ang), math.sin(ang)
        pts_n = [(ca * r, y, 0.75 + sa * r) for r, y in perfil_cupula]
        for j in range(len(pts_n) - 1):
            piezas.append(liston_u(f"NervioBib_{k}_{j}", pts_n[j], pts_n[j + 1], 0.22, 0.24, material="hierro"))
    # Linterna y aguja de remate.
    piezas.append(cilindro_u("LinternaBib", (0.0, 15.35, 0.75), 1.25, 0.88, 0.78, lados=8, material="hierro"))
    piezas.append(cilindro_u("AgujaBib", (0.0, 16.55, 0.75), 1.45, 0.45, 0.06, lados=8, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.025, frecuencia=0.6, semilla=55)
    return exportar_modelo(piezas, "Mundo3/pasaje_biblioteca_remate.fbx", max_tris=2200, angulo_arista=45.0)


def ejecutar():
    construir_escaparate_modas()
    construir_escaparate_relojes()
    construir_reflejo_transeunte()
    construir_banco_maceta()
    construir_biblioteca_remate()


if __name__ == "__main__":
    ejecutar()
