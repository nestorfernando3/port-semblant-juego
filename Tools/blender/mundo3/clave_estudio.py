"""Modelos del signo clave del Mundo 3 (El Pasaje): la postal de la vendedora.

Prioridad 1 según lista-mundos-2-a-5.md y 26-mundo.md.
Referencias de Néstor (Referencias/dibujos/):
  - ig-girasol.png (siluetas expresivas a mano, volúmenes llenos)
  - ig-paisaje-cuerpo.png e ig-cuerpo-y-noche.png (horizonte curvo pintado del telón)
  - ig-muerte-y-mano.png (forja manual, gesto firme de estudio y encargo)
  - ig-luna-y-paraguas.png (pantalla difusora en cúpula y halo cenital)

Exporta en Assets/PortSemblant/Modelos/Mundo3/:
  1. pasaje_camara_estudio.fbx     (cámara de fuelle en trípode, manto lateral y paraguas difusor)
  2. pasaje_telon_estudio.fbx      (telón pintado en bastidor con poleas, paisaje y botes de pintura)
  3. pasaje_carga_vendedora.fbx    (carga real de oficio: cajas con herrajes, cesta, vasijas, telas y balanza)
  4. pasaje_expositor_postales.fbx (expositor giratorio de postales + mesa del encargo: 1 moneda vs. pilas)
  5. pasaje_postal_marco.fbx       (caballete-marco de hierro y madera para la postal ampliable)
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
    tubo_u,
    u,
)


def construir_camara_estudio():
    """Cámara de estudio de fuelle sobre trípode con manto caído de lado y paraguas difusor."""
    limpiar_escena()
    piezas = []

    # Cabezal triangular del trípode a y = 1.20 m.
    piezas.append(cilindro_u("PlataformaTripode", (0.0, 1.16, 0.0), 0.08, 0.25, 0.23, lados=8, material="madera_oscura"))
    piezas.append(cilindro_u("CollarMetal", (0.0, 1.12, 0.0), 0.06, 0.14, 0.16, lados=8, material="hierro"))

    # Tres patas abiertas con tirante intermedio y regatones de hierro.
    for i, ang_deg in enumerate((-90.0, 32.0, 148.0)):
        a = math.radians(ang_deg)
        ca, sa = math.cos(a), math.sin(a)
        p_top = (ca * 0.14, 1.16, sa * 0.14)
        p_pie = (ca * 0.56, 0.03, sa * 0.56)
        ta, tb = -sa * 0.045, ca * 0.045
        piezas.append(liston_u(f"PataA_{i}", (p_top[0] + ta, p_top[1], p_top[2] + tb), p_pie, 0.034, 0.030, material="madera"))
        piezas.append(liston_u(f"PataB_{i}", (p_top[0] - ta, p_top[1], p_top[2] - tb), p_pie, 0.034, 0.030, material="madera"))
        piezas.append(cilindro_u(f"Regaton_{i}", (p_pie[0], 0.0, p_pie[2]), 0.10, 0.020, 0.032, lados=6, material="hierro"))
        p_mid = (ca * 0.34, 0.54, sa * 0.34)
        piezas.append(liston_u(f"Tirante_{i}", (0.0, 0.50, 0.0), p_mid, 0.024, 0.024, material="hierro"))
    piezas.append(cilindro_u("NudoTripode", (0.0, 0.47, 0.0), 0.06, 0.078, 0.078, lados=8, material="laton"))

    # Riel corredera y perillas de enfoque de latón.
    piezas.append(caja_u("RielCamara", (0.0, 1.27, 0.10), (0.36, 0.06, 0.94), material="madera_oscura", subdiv=(1, 1, 2)))
    piezas.append(cilindro_u("PerillaDer", (0.22, 1.27, 0.38), 0.07, 0.060, 0.060, lados=8, material="laton", rot_deg=(0.0, 90.0, 0.0)))
    piezas.append(cilindro_u("PerillaIzq", (-0.28, 1.27, 0.38), 0.07, 0.055, 0.055, lados=8, material="laton", rot_deg=(0.0, 90.0, 0.0)))

    # Cuerpo trasero porta-placas de madera con esquineros de latón.
    piezas.append(caja_u("CajaTrasera", (0.0, 1.54, -0.22), (0.46, 0.48, 0.16), material="madera", subdiv=(1, 2, 1), bisel=0.015))
    piezas.append(caja_u("MarcoPlaca", (0.0, 1.54, -0.31), (0.38, 0.40, 0.04), material="madera_oscura"))

    # Fuelle plegado en 5 acordeones bien marcados hacia +Z.
    for k in range(5):
        t0 = k / 5.0
        z_c = -0.10 + k * 0.10
        w_ext = 0.43 - t0 * 0.12
        h_ext = 0.45 - t0 * 0.12
        piezas.append(caja_u(f"FuellePliegue_{k}", (0.0, 1.54, z_c), (w_ext, h_ext, 0.054), material="hierro", bisel=0.008))
        if k < 4:
            piezas.append(caja_u(f"FuelleValle_{k}", (0.0, 1.54, z_c + 0.050), (w_ext - 0.065, h_ext - 0.065, 0.046), material="madera_oscura"))

    # Tablero delantero y objetivo de latón escalonado (mira hacia +Z).
    piezas.append(caja_u("TableroFrontal", (0.0, 1.54, 0.40), (0.30, 0.32, 0.06), material="madera", bisel=0.01))
    piezas.append(cilindro_u("BridaLente", (0.0, 1.54, 0.42), 0.04, 0.115, 0.108, lados=10, material="hierro", rot_deg=(-90.0, 0.0, 0.0)))
    piezas.append(cilindro_u("BarrilLaton", (0.0, 1.54, 0.46), 0.18, 0.095, 0.088, lados=10, material="laton", rot_deg=(-90.0, 0.0, 0.0)))
    piezas.append(cilindro_u("ParasolLente", (0.0, 1.54, 0.62), 0.10, 0.090, 0.118, lados=10, material="hierro", rot_deg=(-90.0, 0.0, 0.0)))
    piezas.append(cilindro_u("CristalLente", (0.0, 1.54, 0.69), 0.02, 0.088, 0.088, lados=10, material="vidrio", rot_deg=(-90.0, 0.0, 0.0)))

    # Manto oscuro del fotógrafo echado sobre la esquina trasera-izquierda (deja leer la silueta del fuelle).
    rejilla_manto = []
    for iu in range(6):
        tu = iu / 5.0
        x_base = -0.25 + tu * 0.44
        fila = []
        for iv in range(6):
            tv = iv / 5.0
            if tv < 0.32:
                y = 1.80 - tv * 0.12
                z = -0.18 - tv * 0.48
            else:
                caida = (tv - 0.32) / 0.68
                y = 1.76 - caida * 0.66
                z = -0.34 - caida * 0.30 - math.sin(caida * math.pi) * 0.06
            pliegue = math.sin(tu * math.pi * 3.0 + tv * 1.3) * 0.028 * tv
            desp_x = -0.06 * tv
            fila.append(u(x_base * (1.0 + tv * 0.18) + desp_x, y, z + pliegue))
        rejilla_manto.append(fila)
    piezas.append(lamina_curva("MantoFotografo", rejilla_manto, material="hierro", grosor=0.020))

    # Paraguas difusor de estudio en brazo lateral (eco directo de ig-luna-y-paraguas.png).
    piezas.append(liston_u("BrazoParaguas", (-0.18, 1.28, 0.08), (-0.48, 2.02, 0.16), 0.024, 0.024, material="hierro"))
    perfil_paraguas = [(0.02, 0.18), (0.14, 0.15), (0.28, 0.08), (0.36, 0.0)]
    piezas.append(revolucion_u("ParaguasDifusor", perfil_paraguas, (-0.48, 1.98, 0.18), lados=8, material="loza", tapas=False, rot_deg=(-24.0, -18.0, 0.0)))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.2, semilla=31)
    return exportar_modelo(piezas, "Mundo3/pasaje_camara_estudio.fbx", max_tris=2200, angulo_arista=44.0)


def construir_telon_estudio():
    """Telón pintado en bastidor de taller con poleas, paisaje curvo en relieve y botes de pintura."""
    limpiar_escena()
    piezas = []

    ancho = 3.50
    alto = 3.30
    x_izq, x_der = -ancho * 0.5, ancho * 0.5

    for signo, lado in ((-1.0, "Izq"), (1.0, "Der")):
        xp = signo * (ancho * 0.5)
        piezas.append(caja_u(f"Zapata_{lado}", (xp, 0.06, -0.18), (0.18, 0.12, 1.16), material="madera_oscura"))
        piezas.append(caja_u(f"Poste_{lado}", (xp, alto * 0.5, 0.0), (0.12, alto, 0.12), material="madera", subdiv=(1, 3, 1)))
        piezas.append(liston_u(f"Puntal_{lado}", (xp, 0.10, -0.70), (xp, 2.15, -0.04), 0.07, 0.07, material="madera_oscura"))
        piezas.append(cilindro_u(f"Polea_{lado}", (xp + signo * 0.09, alto - 0.12, 0.0), 0.05, 0.095, 0.095, lados=8, material="hierro", rot_deg=(0.0, 90.0, 0.0)))

    piezas.append(caja_u("VigaSuperior", (0.0, alto - 0.05, 0.0), (ancho + 0.36, 0.13, 0.14), material="madera_oscura"))
    piezas.append(cilindro_u("RodilloTelon", (x_izq - 0.12, alto - 0.24, 0.08), ancho + 0.24, 0.075, 0.075, lados=8, material="madera", rot_deg=(0.0, 90.0, 0.0)))
    piezas.append(caja_u("BarraInferior", (0.0, 0.34, 0.08), (ancho - 0.14, 0.08, 0.08), material="madera_oscura"))

    piezas.append(tubo_u("CuerdaIzado", [(x_der + 0.12, alto - 0.12, 0.02), (x_der + 0.13, 1.95, -0.02), (x_der + 0.08, 0.88, -0.05)], 0.018, lados=6, material="cuerda"))

    # Lienzo pintado del telón (cara delantera en +Z).
    rejilla = []
    for iu in range(9):
        tu = iu / 8.0
        x = (x_izq + 0.10) + tu * (ancho - 0.20)
        fila = []
        for iv in range(7):
            tv = iv / 6.0
            y = 0.36 + tv * (alto - 0.62)
            onda = math.sin(tu * math.pi * 2.5) * 0.026 * (1.0 - tv * 0.65)
            panza = math.sin(tv * math.pi) * 0.022
            fila.append(u(x, y, 0.06 + onda + panza))
        rejilla.append(fila)
    piezas.append(lamina_curva("LienzoTelon", rejilla, material="lienzo", grosor=0.024))

    # Relieve pintado frontal (+Z): doble banda de horizonte curvo (eco de ig-paisaje-cuerpo.png)
    # y tronco + abanico de palmera escenográfica recortada al borde izquierdo.
    curva_mar = [(-1.54 + k * 0.385, 1.18 + math.sin(k * 0.65) * 0.18) for k in range(9)]
    piezas.append(cinta_plana("BandaMarTelon", curva_mar, ancho_prof=0.028, espesor_rad=0.16, plano="XY", desp_prof=0.112, material="tela"))
    curva_loma = [(-1.54 + k * 0.385, 1.62 + math.sin(k * 0.42 + 0.6) * 0.28) for k in range(9)]
    piezas.append(cinta_plana("BandaLomaTelon", curva_loma, ancho_prof=0.026, espesor_rad=0.14, plano="XY", desp_prof=0.110, material="piedra"))

    # Palmera pintada de decorado en el flanco izquierdo (se nota artificial, como telón de estudio).
    tronco = [(-1.26, 0.42), (-1.18, 1.05), (-1.12, 1.72), (-1.18, 2.34)]
    piezas.append(cinta_plana("TroncoTelon", tronco, ancho_prof=0.030, espesor_rad=0.085, plano="XY", desp_prof=0.118, material="madera_oscura"))
    for ang_deg in (-58.0, -28.0, 2.0, 32.0, 150.0, 185.0):
        a = math.radians(ang_deg)
        p0 = (-1.18, 2.34, 0.122)
        p1 = (-1.18 + math.cos(a) * 0.56, 2.34 + math.sin(a) * 0.44, 0.122)
        piezas.append(liston_u(f"HojaTelon_{int(ang_deg)}", p0, p1, 0.068, 0.022, material="acento_m3"))

    # Sol pintado en la esquina superior derecha del telón.
    piezas.append(cilindro_u("SolTelon", (1.05, 2.46, 0.112), 0.026, 0.24, 0.24, lados=10, material="laton", rot_deg=(-90.0, 0.0, 0.0)))

    # Taburete, botes de pintura acrílica y brochas planas al pie delantero derecho (+Z) para el taller.
    piezas.append(caja_u("TabureteTaller", (1.26, 0.22, 0.42), (0.60, 0.44, 0.40), material="madera", bisel=0.015))
    piezas.append(cilindro_u("BotePinturaA", (1.12, 0.44, 0.42), 0.26, 0.11, 0.11, lados=8, material="loza"))
    piezas.append(cilindro_u("BotePinturaB", (1.38, 0.44, 0.36), 0.22, 0.095, 0.095, lados=8, material="acento_m3"))
    piezas.append(liston_u("PincelPlanoA", (1.10, 0.66, 0.44), (0.98, 0.96, 0.48), 0.038, 0.016, material="madera_oscura"))
    piezas.append(liston_u("PincelPlanoB", (1.38, 0.62, 0.38), (1.48, 0.90, 0.34), 0.034, 0.014, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=1.6, semilla=32)
    return exportar_modelo(piezas, "Mundo3/pasaje_telon_estudio.fbx", max_tris=2200, angulo_arista=45.0)


def construir_carga_vendedora():
    """Carga real de trabajo dejada fuera de la postal: cajas con listones, cesta con telas/frascos y balanza."""
    limpiar_escena()
    piezas = []

    # Caja grande de transporte con listones frontales y herrajes de esquina.
    piezas.append(caja_u("CajaCargaBase", (-0.30, 0.34, 0.04), (0.86, 0.68, 0.64), material="madera", subdiv=(2, 2, 1), bisel=0.015))
    for y_l in (0.14, 0.34, 0.54):
        piezas.append(caja_u(f"ListonCaja_{int(y_l*100)}", (-0.30, y_l, 0.37), (0.88, 0.06, 0.03), material="madera_oscura"))
    for sx in (-1.0, 1.0):
        piezas.append(caja_u(f"HerrajeCaja_{int(sx)}", (-0.30 + sx * 0.42, 0.34, 0.36), (0.06, 0.66, 0.04), material="hierro"))

    # Caja mediana encima + rollos de lona de trabajo doblados con cuerda.
    piezas.append(caja_u("CajaCargaAlta", (-0.34, 0.88, 0.0), (0.58, 0.40, 0.48), material="madera", bisel=0.012, rot_deg=(0.0, 0.0, 10.0)))
    piezas.append(cilindro_u("RolloLonaA", (-0.54, 1.15, 0.02), 0.44, 0.085, 0.085, lados=8, material="tela", rot_deg=(0.0, 90.0, 10.0)))
    piezas.append(cilindro_u("RolloLonaB", (-0.52, 1.15, -0.14), 0.44, 0.080, 0.080, lados=8, material="acento_m3", rot_deg=(0.0, 90.0, 10.0)))

    # Cesta amplia de oficio a la derecha con costillas verticales y dos vasijas de obra con cuello.
    cx, cz = 0.48, 0.10
    piezas.append(cilindro_u("CestaOficio", (cx, 0.0, cz), 0.56, 0.31, 0.41, lados=10, anillos=2, material="madera"))
    piezas.append(cilindro_u("ZunchoCesta", (cx, 0.27, cz), 0.065, 0.37, 0.38, lados=10, material="madera_oscura"))
    piezas.append(cilindro_u("BordeCesta", (cx, 0.54, cz), 0.055, 0.425, 0.425, lados=10, material="cuerda"))
    for k in range(6):
        ang = math.radians(k * 60.0)
        ca, sa = math.cos(ang), math.sin(ang)
        piezas.append(liston_u(f"CostillaCesta_{k}", (cx + ca * 0.32, 0.04, cz + sa * 0.32), (cx + ca * 0.42, 0.54, cz + sa * 0.42), 0.028, 0.024, material="madera_oscura"))
    perfil_vasija = [(0.09, 0.0), (0.14, 0.10), (0.13, 0.20), (0.06, 0.28), (0.075, 0.34)]
    piezas.append(revolucion_u("VasijaOficioA", perfil_vasija, (cx - 0.11, 0.46, cz - 0.04), lados=8, material="loza"))
    piezas.append(revolucion_u("VasijaOficioB", [(r * 0.85, y * 0.85) for r, y in perfil_vasija], (cx + 0.13, 0.46, cz + 0.06), lados=8, material="acento_m3"))

    # Poste de hierro con balanza romana de plato colgante (detrás para encuadrar el conjunto).
    piezas.append(cilindro_u("BaseBalanza", (0.06, 0.0, -0.34), 0.08, 0.18, 0.14, lados=8, material="hierro"))
    piezas.append(liston_u("MastilBalanza", (0.06, 0.06, -0.34), (0.06, 1.46, -0.34), 0.046, 0.046, material="hierro"))
    piezas.append(liston_u("BrazoBalanza", (-0.28, 1.42, -0.34), (0.46, 1.46, -0.34), 0.036, 0.036, material="laton"))
    piezas.append(liston_u("CadenillaPlato", (0.40, 1.45, -0.34), (0.40, 1.04, -0.34), 0.016, 0.016, material="hierro"))
    piezas.append(cilindro_u("PlatoBalanza", (0.40, 0.99, -0.34), 0.05, 0.15, 0.22, lados=8, material="laton"))
    piezas.append(cilindro_u("Contrapeso", (-0.24, 1.26, -0.34), 0.15, 0.065, 0.055, lados=8, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.0, semilla=33)
    return exportar_modelo(piezas, "Mundo3/pasaje_carga_vendedora.fbx", max_tris=1800, angulo_arista=45.0)


def construir_expositor_postales():
    """Expositor giratorio de postales + pupitre del encargo: 1 moneda y recibo frente a pilas repetidas."""
    limpiar_escena()
    piezas = []

    ex = -0.48
    piezas.append(revolucion_u("PieExpositor", [(0.34, 0.0), (0.30, 0.07), (0.14, 0.16), (0.07, 0.42), (0.05, 1.74)], (ex, 0.0, 0.0), lados=8, material="hierro"))
    for h_anillo in (0.68, 1.04, 1.40):
        piezas.append(cilindro_u(f"AroExp_{int(h_anillo*100)}", (ex, h_anillo, 0.0), 0.03, 0.28, 0.28, lados=8, material="hierro"))
        for k in range(4):
            ang = math.radians(k * 90.0 + 45.0)
            cx = ex + math.cos(ang) * 0.25
            cz = math.sin(ang) * 0.25
            piezas.append(caja_u(f"PostalExp_{int(h_anillo*100)}_{k}", (cx, h_anillo + 0.14, cz), (0.20, 0.24, 0.03), material="papel_m3", rot_deg=(0.0, 0.0, k * 90.0 + 45.0)))
    piezas.append(cilindro_u("RemateExp", (ex, 1.74, 0.0), 0.14, 0.095, 0.03, lados=8, material="laton"))

    mx = 0.54
    piezas.append(caja_u("CuerpoMesa", (mx, 0.48, 0.0), (1.18, 0.96, 0.68), material="madera", subdiv=(2, 2, 1), bisel=0.015))
    piezas.append(caja_u("ZocaloMesa", (mx, 0.07, 0.0), (1.24, 0.14, 0.74), material="madera_oscura"))
    piezas.append(caja_u("TapaMesa", (mx, 0.98, 0.0), (1.28, 0.06, 0.76), material="piedra_clara", bisel=0.012))
    # Molduras y cajón en la cara delantera (+Z) del pupitre.
    piezas.append(caja_u("PanelFrenteIzq", (mx - 0.27, 0.46, 0.35), (0.46, 0.56, 0.03), material="madera_oscura"))
    piezas.append(caja_u("PanelFrenteDer", (mx + 0.27, 0.46, 0.35), (0.46, 0.56, 0.03), material="madera_oscura"))
    piezas.append(caja_u("TiradorCajon", (mx, 0.84, 0.36), (0.18, 0.04, 0.04), material="laton"))

    # Respuesta clara: recibo único de encargo con UNA SOLA moneda vs. seis pilas altas repetidas.
    piezas.append(caja_u("ReciboUnico", (mx - 0.34, 1.02, 0.08), (0.28, 0.022, 0.36), material="papel_m3", rot_deg=(0.0, 0.0, -7.0)))
    piezas.append(cilindro_u("MonedaUnica", (mx - 0.30, 1.032, 0.12), 0.030, 0.070, 0.070, lados=10, material="laton"))

    for fila in range(2):
        for col in range(3):
            px = mx + 0.04 + col * 0.21
            pz = -0.14 + fila * 0.26
            altura_pila = 0.22 + ((fila + col) % 2) * 0.08
            piezas.append(caja_u(f"PilaPostales_{fila}_{col}", (px, 1.01 + altura_pila * 0.5, pz), (0.17, altura_pila, 0.22), material="papel_m3", bisel=0.006))
            piezas.append(caja_u(f"FajaPila_{fila}_{col}", (px, 1.01 + altura_pila * 0.5, pz), (0.18, 0.055, 0.23), material="acento_m3"))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.0, semilla=34)
    return exportar_modelo(piezas, "Mundo3/pasaje_expositor_postales.fbx", max_tris=2200, angulo_arista=45.0)


def construir_postal_marco():
    """Caballete ancho de hierro y madera para la postal grande y el tríptico desmontado (despejado en y = 1.4..3.2)."""
    limpiar_escena()
    piezas = []

    for signo, lado in ((-1.0, "Izq"), (1.0, "Der")):
        piezas.append(liston_u(f"PataFrente_{lado}", (signo * 1.18, 0.0, 0.16), (signo * 0.84, 3.22, -0.08), 0.074, 0.074, material="madera_oscura"))
        piezas.append(cilindro_u(f"PieHierro_{lado}", (signo * 1.18, 0.0, 0.16), 0.14, 0.070, 0.052, lados=6, material="hierro"))
        # Cartela de hierro bajo la repisa ancha que sostiene las alas al desmontar.
        piezas.append(liston_u(f"CartelaRepisa_{lado}", (signo * 1.06, 0.98, 0.09), (signo * 1.66, 1.38, 0.06), 0.044, 0.044, material="hierro"))
    piezas.append(liston_u("PataTrasera", (0.0, 0.0, -0.96), (0.0, 3.12, -0.10), 0.070, 0.070, material="madera_oscura"))
    piezas.append(liston_u("CadenaAbertura", (0.0, 0.56, 0.06), (0.0, 0.56, -0.76), 0.024, 0.024, material="hierro"))

    piezas.append(caja_u("RepisaCaballete", (0.0, 1.40, 0.06), (3.62, 0.10, 0.28), material="madera", bisel=0.012))
    piezas.append(caja_u("TravesanoBajo", (0.0, 0.56, 0.08), (2.20, 0.075, 0.075), material="hierro"))
    piezas.append(caja_u("TravesanoAlto", (0.0, 3.16, -0.09), (2.06, 0.085, 0.085), material="hierro"))
    piezas.append(caja_u("PinzaLaton", (0.0, 3.16, -0.02), (0.18, 0.16, 0.09), material="laton"))

    arco_cresta = [(-0.76 + k * 0.19, 3.20 + math.sin(math.pi * k / 8.0) * 0.34) for k in range(9)]
    piezas.append(cinta_plana("CrestaCaballete", arco_cresta, ancho_prof=0.050, espesor_rad=0.040, plano="XY", desp_prof=-0.09, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=1.8, semilla=35)
    return exportar_modelo(piezas, "Mundo3/pasaje_postal_marco.fbx", max_tris=1500, angulo_arista=45.0)


def ejecutar():
    construir_camara_estudio()
    construir_telon_estudio()
    construir_carga_vendedora()
    construir_expositor_postales()
    construir_postal_marco()


if __name__ == "__main__":
    ejecutar()
