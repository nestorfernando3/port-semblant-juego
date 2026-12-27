"""Modelos arquitectónicos de El Pasaje (Mundo 3): galería larga y estrecha de vidrio y hierro,
lucernario de luz cenital, cúpula de la rotonda central, farol colgante y toldo del mirador.

Distinto del Mercado de Hierro en proporción, altura, planta y luz:
  - Pasillo estrecho y esbelto: pilastras en x = ±5.00 m (luz libre 9.40 m), cornisa en y = 7.20 m,
    bóveda acristalada de hierro subiendo hasta y = 12.40 m (relación alto:ancho = 1.25:1).
  - La estructura de hierro (pasaje_arco_galeria.fbx) proyecta sombras cenitales nítidas;
    los paños de vidrio (pasaje_lucernario_vidrio.fbx) van en un prefab aparte sin proyección de sombra
    para que el sol de mediodía cruce la celosía en bandas luminosas sobre el suelo reflejante.

Referencias de Néstor:
  - ig-city-lights.png (ritmo vertical de hierro, fachadas altas y cuadrícula de luz)
  - ig-luna-y-paraguas.png (cúpula con halo cenital y farol de globo suspendido)
  - ig-muerte-y-mano.png (forja abierta y ménsulas nervadas)

Exporta en Assets/PortSemblant/Modelos/Mundo3/:
  1. pasaje_arco_galeria.fbx      (tramo modular de 6 m: pilastras, friso, bóveda de hierro y correas)
  2. pasaje_lucernario_vidrio.fbx (paños curvos de vidrio cenital de 6 m, sin proyectar sombra)
  3. pasaje_rotonda_cupula.fbx    (cúpula octogonal de hierro de 18 m de diámetro con linterna cenital)
  4. pasaje_farol_colgante.fbx    (lámpara colgante de hierro forjado con globo de vidrio)
  5. pasaje_toldo_balcon.fbx      (barandilla de mirador + brazo plegable de hierro + toldo del mercado para relectura)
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
    exportar_modelo_partes,
    lamina_curva,
    limpiar_escena,
    liston_u,
    mano_de_dibujo,
    mano_modular,
    revolucion_u,
    u,
)


def construir_arco_galeria():
    """Tramo modular de 6.0 m de la galería estrecha: pilastras en x = ±5.20, bóveda hasta y = 12.40 m.

    Exporta 3 sub-mallas limpias (Pilastra_Oeste, Pilastra_Este, Boveda_Hierro) para que ninguna caja
    envolvente cruce jamás el aire central de la galería ni interfiera con los encuadres de cámara.
    """
    limpiar_escena()
    pilastra_oeste = []
    pilastra_este = []
    boveda = []

    x_pilar = 5.20
    y_cornisa = 7.20
    flecha = 5.20  # 7.20 + 5.20 = 12.40 m de altura total

    # 1. Dos pilastras altas de piedra y hierro en z = 0 (en ambos lados de la galería).
    for sx, lado, destino in ((-1.0, "Oeste", pilastra_oeste), (1.0, "Este", pilastra_este)):
        xp = sx * x_pilar
        # Pedestal moldurado de piedra hasta y = 1.10 m.
        destino.append(caja_u(f"Pedestal_{lado}", (xp, 0.55, 0.0), (0.58, 1.10, 0.58), material="piedra"))
        destino.append(caja_u(f"MolduraPed_{lado}", (xp, 1.14, 0.0), (0.64, 0.10, 0.64), material="piedra_clara"))
        # Fuste esbelto de hierro fundido con banda intermedia y capitel.
        destino.append(caja_u(f"Fuste_{lado}", (xp, 4.10, 0.0), (0.34, 5.84, 0.34), material="hierro", subdiv=(1, 3, 1)))
        destino.append(caja_u(f"AnilloMedio_{lado}", (xp, 4.10, 0.0), (0.44, 0.14, 0.44), material="hierro"))
        destino.append(caja_u(f"Capitel_{lado}", (xp, y_cornisa - 0.12, 0.0), (0.60, 0.24, 0.54), material="hierro"))
        # Ménsula interior de hierro hacia el arco.
        destino.append(liston_u(f"Mensula_{lado}", (xp - sx * 0.16, y_cornisa - 0.92, 0.0), (xp - sx * 0.72, y_cornisa - 0.06, 0.0), 0.07, 0.09, material="hierro"))
        # Viga longitudinal de cornisa de 6.0 m (z = -3.0 a +3.0) y barandilla de galería alta.
        destino.append(caja_u(f"CornisaLong_{lado}", (xp + sx * 0.10, y_cornisa + 0.06, 0.0), (0.52, 0.26, 6.00), material="piedra_clara"))
        destino.append(caja_u(f"VigaHierroLong_{lado}", (xp - sx * 0.04, y_cornisa - 0.14, 0.0), (0.18, 0.16, 6.00), material="hierro"))
        # Montante secundario intermedio en la fachada superior (entre y = 4.10 y y = 7.20).
        destino.append(caja_u(f"FajaEntresuelo_{lado}", (xp + sx * 0.24, 4.10, 0.0), (0.32, 0.18, 6.00), material="piedra"))

    # 2. Arco principal de celosía de bóveda de cañón acristalada (z = 0, de x = -5.20 a +5.20).
    n_seg = 16
    pts_ext = []
    pts_int = []
    for i in range(n_seg + 1):
        a = math.pi * (1.0 - i / n_seg)
        pts_ext.append((math.cos(a) * 5.20, y_cornisa + math.sin(a) * flecha))
        pts_int.append((math.cos(a) * 4.76, y_cornisa + math.sin(a) * (flecha - 0.44)))

    boveda.append(cinta_plana("BovedaCordonExt", pts_ext, ancho_prof=0.22, espesor_rad=0.08, plano="XY", desp_prof=0.0, material="hierro"))
    boveda.append(cinta_plana("BovedaCordonInt", pts_int, ancho_prof=0.18, espesor_rad=0.07, plano="XY", desp_prof=0.0, material="hierro"))

    # Celosía radial ligera entre ambos cordones + 3 aros calados en clave y riñones.
    for i in range(1, n_seg):
        pa, pb = pts_int[i], pts_ext[i]
        boveda.append(liston_u(f"RadialBov_{i}", (pa[0], pa[1], 0.0), (pb[0], pb[1], 0.0), 0.045, 0.075, material="hierro"))
    for idx_aro in (4, 8, 12):
        pe, pi = pts_ext[idx_aro], pts_int[idx_aro]
        cx, cy = (pe[0] + pi[0]) * 0.5, (pe[1] + pi[1]) * 0.5
        aro_pts = [(cx + math.cos(2.0 * math.pi * k / 8.0) * 0.17, cy + math.sin(2.0 * math.pi * k / 8.0) * 0.17) for k in range(8)]
        boveda.append(cinta_plana(f"AroBov_{idx_aro}", aro_pts, ancho_prof=0.08, espesor_rad=0.036, plano="XY", cerrar=True, material="hierro"))

    # 3. Correas longitudinales de hierro (z = -3.0 a +3.0) que proyectan sombras cenitales paralelas al suelo.
    for idx_c in (2, 4, 6, 8, 10, 12, 14):
        cx, cy = pts_ext[idx_c]
        boveda.append(caja_u(f"CorreaBov_{idx_c}", (cx, cy, 0.0), (0.11, 0.11, 6.00), material="hierro"))

    # Arco secundario fino en z = +3.00 para enmarcar los vidrios cada 3 m.
    pts_sub = [(math.cos(math.pi * (1.0 - i / 12.0)) * 5.08, y_cornisa + math.sin(math.pi * (1.0 - i / 12.0)) * (flecha - 0.10)) for i in range(13)]
    boveda.append(cinta_plana("CostillaMedia", pts_sub, ancho_prof=0.08, espesor_rad=0.06, plano="XY", desp_prof=2.96, material="hierro"))

    # Tirante horizontal fino de hierro tensando los arranques del arco (rasgo clásico de pasaje cubierto).
    boveda.append(liston_u("TiranteArco", (-4.82, y_cornisa + 0.14, 0.0), (4.82, y_cornisa + 0.14, 0.0), 0.038, 0.038, material="hierro"))
    boveda.append(liston_u("PendolonCentro", (0.0, y_cornisa + 0.14, 0.0), (0.0, y_cornisa + flecha - 0.44, 0.0), 0.034, 0.034, material="hierro"))

    mano_modular(
        pilastra_oeste + pilastra_este + boveda,
        amplitud=0.010,
        frecuencia=1.5,
        semilla=42,
        margen=0.18,
        limites_z=(-3.00, 3.00),
        planos_y=(0.0,),
        planos_z=(-3.00, 3.00),
    )
    return exportar_modelo_partes(
        [
            ("Pilastra_Oeste", pilastra_oeste),
            ("Pilastra_Este", pilastra_este),
            ("Boveda_Hierro", boveda),
        ],
        "Mundo3/pasaje_arco_galeria.fbx",
        max_tris=2400,
        angulo_arista=45.0,
    )


def construir_lucernario_vidrio():
    """Paños curvos de vidrio cenital de 6.0 m (se instancia sin castShadows para dejar pasar la luz cenital)."""
    limpiar_escena()
    piezas = []

    y_cornisa = 7.20
    flecha = 5.14
    radio_x = 5.12

    # Dos faldones curvos suaves de vidrio dejando una rendija luminosa de cumbrera cenital arriba.
    for lado, t0, t1 in (("Oeste", 0.04, 0.41), ("Este", 0.59, 0.96)):
        rejilla = []
        for iu in range(11):
            tu = t0 + (t1 - t0) * (iu / 10.0)
            a = math.pi * (1.0 - tu)
            x = math.cos(a) * radio_x
            y = y_cornisa + math.sin(a) * flecha
            fila = [u(x, y, -2.98), u(x, y, 0.0), u(x, y, 2.98)]
            rejilla.append(fila)
        piezas.append(lamina_curva(f"VidrioBoveda_{lado}", rejilla, material="vidrio", grosor=0.03))

    return exportar_modelo(piezas, "Mundo3/pasaje_lucernario_vidrio.fbx", max_tris=600, angulo_arista=48.0, apoyar_suelo=False)


def construir_rotonda_cupula():
    """Cúpula octogonal de hierro de 18 m de diámetro sobre la rotonda del estudio (luz cenital radial)."""
    limpiar_escena()
    piezas = []

    radio_ext = 9.00
    y_arranque = 7.40
    flecha = 7.60  # cumbrera en y = 15.00 m + linterna hasta 16.40 m
    radio_oculo = 2.20

    # 8 costillas meridianas curvas convergiendo en el óculo cenital.
    for k in range(8):
        ang = math.radians(k * 45.0 + 22.5)
        ca, sa = math.cos(ang), math.sin(ang)
        pts_m = []
        for i in range(9):
            t = i / 8.0
            r = radio_ext + (radio_oculo - radio_ext) * t
            y = y_arranque + math.sin(t * math.pi * 0.5) * flecha
            pts_m.append((ca * r, y, sa * r))
        for i in range(8):
            piezas.append(liston_u(f"CostillaRot_{k}_{i}", pts_m[i], pts_m[i + 1], 0.20, 0.26, material="hierro"))

    # 3 anillos horizontales octogonales (arranque, medio y óculo cenital).
    for nombre, t_a, gros in (("AnilloBase", 0.0, 0.30), ("AnilloMedio", 0.48, 0.18), ("AnilloOculo", 1.0, 0.24)):
        r = radio_ext + (radio_oculo - radio_ext) * t_a
        y = y_arranque + math.sin(t_a * math.pi * 0.5) * flecha
        for k in range(8):
            a0 = math.radians(k * 45.0 + 22.5)
            a1 = math.radians((k + 1) * 45.0 + 22.5)
            p0 = (math.cos(a0) * r, y, math.sin(a0) * r)
            p1 = (math.cos(a1) * r, y, math.sin(a1) * r)
            piezas.append(liston_u(f"{nombre}_{k}", p0, p1, gros, gros, material="hierro"))

    # Linterna cenital abierta arriba del óculo (y = 15.0..16.5 m).
    for k in range(8):
        a = math.radians(k * 45.0 + 22.5)
        ca, sa = math.cos(a), math.sin(a)
        piezas.append(liston_u(f"PosteLinterna_{k}", (ca * radio_oculo, y_arranque + flecha, sa * radio_oculo), (ca * radio_oculo, y_arranque + flecha + 1.15, sa * radio_oculo), 0.12, 0.12, material="hierro"))
        piezas.append(liston_u(f"TapaLinterna_{k}", (ca * radio_oculo, y_arranque + flecha + 1.15, sa * radio_oculo), (0.0, y_arranque + flecha + 1.75, 0.0), 0.10, 0.10, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.018, frecuencia=0.9, semilla=43, proteger_suelo=False)
    return exportar_modelo(piezas, "Mundo3/pasaje_rotonda_cupula.fbx", max_tris=2800, angulo_arista=45.0, apoyar_suelo=False)


def construir_farol_colgante():
    """Lámpara colgante de galería en hierro forjado con globo de vidrio (origen en el enganche superior y=0)."""
    limpiar_escena()
    piezas = []

    # Cadena / vástago vertical desde y = 0 hasta y = 2.15 m (apoyado en y=0, en escena se cuelga por su altura).
    piezas.append(revolucion_u("GloboFarol", [(0.05, 0.06), (0.20, 0.16), (0.28, 0.34), (0.24, 0.54), (0.12, 0.66)], (0.0, 0.0, 0.0), lados=10, material="vidrio"))
    piezas.append(cilindro_u("PuntaInferior", (0.0, 0.0, 0.0), 0.08, 0.02, 0.06, lados=8, material="laton"))
    piezas.append(revolucion_u("SombreroFarol", [(0.12, 0.64), (0.38, 0.72), (0.34, 0.80), (0.12, 0.92), (0.06, 1.02)], (0.0, 0.0, 0.0), lados=10, material="hierro"))
    piezas.append(cilindro_u("VastagoFarol", (0.0, 0.98, 0.0), 1.18, 0.026, 0.026, lados=6, material="hierro"))
    piezas.append(cilindro_u("RosetonTecho", (0.0, 2.10, 0.0), 0.08, 0.14, 0.09, lados=8, material="laton"))

    # Cuatro costillas forjadas abrazando el globo.
    for k in range(4):
        ang_deg = k * 90.0
        curva = [(0.06, 0.08), (0.28, 0.24), (0.33, 0.44), (0.22, 0.66), (0.34, 0.74)]
        piezas.append(cinta_plana(f"CostillaFarol_{k}", curva, ancho_prof=0.024, espesor_rad=0.024, plano="XY", material="hierro", rot_y_deg=ang_deg))

    mano_de_dibujo(piezas, amplitud=0.006, frecuencia=2.5, semilla=44)
    return exportar_modelo(piezas, "Mundo3/pasaje_farol_colgante.fbx", max_tris=1200, angulo_arista=45.0)


def construir_toldo_balcon():
    """Balcón de hierro forjado + brazo plegable + toldo de lona del mercado para la Relectura opcional."""
    limpiar_escena()
    piezas = []

    ancho = 4.20
    # Base de cornisa del mirador y barandilla de hierro forjado (y = 0..1.05 m).
    piezas.append(caja_u("BaseMirador", (0.0, 0.10, -0.35), (ancho + 0.50, 0.20, 1.05), material="piedra"))
    piezas.append(caja_u("PasamanosBalcon", (0.0, 1.06, 0.12), (ancho + 0.30, 0.07, 0.09), material="hierro"))
    piezas.append(caja_u("ZocaloReja", (0.0, 0.26, 0.12), (ancho + 0.26, 0.06, 0.07), material="hierro"))
    for i in range(9):
        bx = -ancho * 0.48 + i * (ancho * 0.96 / 8.0)
        piezas.append(liston_u(f"BarroteBalcon_{i}", (bx, 0.24, 0.12), (bx, 1.04, 0.12), 0.036, 0.036, material="hierro"))

    # Dos postes laterales altos que soportan el rodillo y brazos plegables del toldo (y = 0..3.35 m).
    for sx, lado in ((-1.0, "Izq"), (1.0, "Der")):
        xp = sx * (ancho * 0.5)
        piezas.append(caja_u(f"PosteToldo_{lado}", (xp, 1.68, -0.58), (0.12, 3.36, 0.12), material="hierro"))
        # Brazo plegable articulado de hierro (visible al desmontar).
        piezas.append(liston_u(f"BrazoToldoA_{lado}", (xp, 2.28, -0.52), (xp, 2.52, 0.36), 0.044, 0.044, material="hierro"))
        piezas.append(liston_u(f"BrazoToldoB_{lado}", (xp, 2.52, 0.36), (xp, 2.74, 1.18), 0.040, 0.040, material="laton"))
        piezas.append(liston_u(f"TiranteToldo_{lado}", (xp, 3.24, -0.52), (xp, 2.74, 1.18), 0.028, 0.028, material="hierro"))

    # Rodillo de madera trasero con cuerda y lona de toldo inclinada (termina en z <= 1.24 para despejar cenefa/formas).
    piezas.append(cilindro_u("RodilloToldo", (-ancho * 0.5 - 0.10, 3.28, -0.52), ancho + 0.20, 0.075, 0.075, lados=8, material="madera", rot_deg=(0.0, 90.0, 0.0)))
    rejilla = []
    for iu in range(9):
        tu = iu / 8.0
        x = -ancho * 0.49 + tu * (ancho * 0.98)
        fila = []
        for iv in range(5):
            tv = iv / 4.0
            z = -0.50 + tv * 1.70
            y = 3.28 - tv * 0.52 - math.sin(tv * math.pi) * 0.08
            pliegue = math.sin(tu * math.pi * 6.0) * 0.018 * tv
            fila.append(u(x, y + pliegue, z))
        rejilla.append(fila)
    piezas.append(lamina_curva("LonaToldoMercado", rejilla, material="tela_toldo", grosor=0.026))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=1.8, semilla=45)
    return exportar_modelo(piezas, "Mundo3/pasaje_toldo_balcon.fbx", max_tris=1800, angulo_arista=45.0)


def ejecutar():
    construir_arco_galeria()
    construir_lucernario_vidrio()
    construir_rotonda_cupula()
    construir_farol_colgante()
    construir_toldo_balcon()


if __name__ == "__main__":
    ejecutar()
