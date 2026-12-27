"""Genera tres modelos propios de vida nocturna de Barrio Viejo (Mundo 5).

Exporta en Assets/PortSemblant/Modelos/Mundo5/:
  - tendedero_ropa.fbx  (<= 1400 tris): ropa tendida entre fachadas sobre la calle curva nocturna.
  - tarima_carnaval.fbx (<= 1500 tris): tarima de madera con escalones, postes, banderines y música parada.
  - puesto_postales.fbx (<= 1500 tris): rincón de trabajo de la vendedora con arco, tejadillo, estantes y mesa.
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


def construir_tendedero_ropa():
    """Ropa tendida en dos cuerdas en catenaria (7,4 m de luz) para cruzar sobre las calles curvas."""
    limpiar_escena()
    piezas = []

    span = 7.40
    # Dos cuerdas ligeramente desfasadas en profundidad y altura (minY >= 0; se eleva en escena a y ~ 4,0 m).
    cuerdas = [
        (0.0, 1.55, 0.62, "a"),
        (0.42, 1.42, 0.54, "b"),
    ]
    for zc, y_top, caida, tag in cuerdas:
        pts = []
        for i in range(11):
            t = i / 10.0
            x = -span * 0.5 + span * t
            s = 2.0 * t - 1.0
            y = y_top - caida * (1.0 - s * s)
            pts.append((x, y, zc + math.sin(t * math.pi) * 0.06))
        piezas.append(tubo_u(f"cuerda_ropa_{tag}", pts, 0.018, lados=5, material="cuerda"))

    # Prendas variadas colgadas a pulso: sábanas, camisas, manteles y pañuelos con ondeo suave.
    prendas = [
        # (x, z, y_top, caida, ancho, largo, material, fase)
        (-2.55, 0.03, 1.55, 0.62, 0.92, 0.96, "estuco_fachada", 0.3),
        (-1.25, 0.05, 1.55, 0.62, 0.72, 0.78, "tela_fiesta", 1.1),
        (0.18, 0.06, 1.55, 0.62, 1.08, 1.02, "tela", 2.0),
        (1.62, 0.04, 1.55, 0.62, 0.68, 0.74, "tela_fiesta", 2.9),
        (-1.85, 0.45, 1.42, 0.54, 0.76, 0.84, "tela", 0.8),
        (0.95, 0.46, 1.42, 0.54, 0.86, 0.90, "estuco_fachada", 1.7),
        (2.45, 0.43, 1.42, 0.54, 0.62, 0.68, "tela_fiesta", 2.5),
    ]
    for idx, (px, pz, y_top, caida, ancho, largo, mat_nombre, fase) in enumerate(prendas):
        t_c = (px + span * 0.5) / span
        s = 2.0 * t_c - 1.0
        y_cuerda = y_top - caida * (1.0 - s * s)

        rej = []
        for j in range(5):
            v = j / 4.0
            y = y_cuerda - 0.02 - v * largo
            viento = math.sin(v * 2.6 + fase) * 0.14 * v
            ensanche = 1.0 + 0.10 * v
            fila = []
            for i in range(4):
                u = i / 3.0 - 0.5
                x = px + u * ancho * ensanche
                z = pz + viento + math.sin(u * 6.0 + fase) * 0.04 * (0.3 + v)
                fila.append((x, y, z))
            rej.append(fila)
        piezas.append(lamina_u(f"prenda_{idx}", rej, material=mat_nombre, grosor=0.020))
        # Dos pinzas pequeñas de madera sujetando cada prenda a la cuerda.
        for sx in (-ancho * 0.34, ancho * 0.34):
            piezas.append(caja_u(f"pinza_{idx}_{sx:.2f}", px + sx, y_cuerda + 0.02, pz, 0.04, 0.10, 0.04, "madera"))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.0, semilla=71, proteger_suelo=False)
    return exportar_m5(piezas, "tendedero_ropa.fbx", max_tris=1400, angulo_arista=52.0, apoyar_suelo=True)


def construir_tarima_carnaval():
    """Tarima nocturna del carnaval con postes, travesaño, banderines, banco y música parada."""
    limpiar_escena()
    piezas = []

    # Plataforma de tablones de 6,8 m de ancho x 2,9 m de fondo, altura 0,40 m, frente en z = +0,35.
    piezas.append(caja_u("tarima_base", 0.0, 0.18, -1.05, 6.80, 0.36, 2.80, "madera_oscura", subdiv=(2, 1, 1)))
    piezas.append(caja_u("tarima_deck", 0.0, 0.39, -1.05, 6.96, 0.08, 2.94, "madera", subdiv=(3, 1, 1)))
    # Dos escalones delanteros en el centro y costados para subir a la tarima.
    piezas.append(caja_u("escalon_1", 0.0, 0.11, 0.56, 3.20, 0.22, 0.42, "madera"))
    piezas.append(caja_u("escalon_2", 0.0, 0.24, 0.42, 3.20, 0.12, 0.24, "madera_oscura"))

    # Muro de fondo cálido de la plazuela del carnaval con zócalo, pilastras y ventana alta encendida.
    piezas.append(caja_u("fondo_carnaval", 0.0, 2.65, -2.35, 7.20, 4.70, 0.34, "estuco_fachada", subdiv=(2, 2, 1)))
    piezas.append(caja_u("zocalo_carnaval", 0.0, 0.65, -2.26, 7.30, 0.60, 0.42, "piedra_calle"))
    piezas.append(caja_u("cornisa_carnaval", 0.0, 5.02, -2.18, 7.50, 0.22, 0.58, "piedra_clara"))

    # Cuatro postes de madera del templete + viga superior con escuadras: el tablero del folleto cuelga de aquí.
    for sx, tag in ((-3.20, "i"), (3.20, "d")):
        piezas.append(caja_u(f"poste_del_{tag}", sx, 2.38, 0.18, 0.18, 4.00, 0.18, "madera_oscura"))
        piezas.append(caja_u(f"poste_tras_{tag}", sx, 2.52, -2.12, 0.18, 4.28, 0.18, "madera_oscura"))
        piezas.append(liston_u(f"viga_lat_{tag}", (sx, 4.26, 0.24), (sx, 4.46, -2.16), 0.14, 0.16, "madera"))
        piezas.append(liston_u(f"arriostra_{tag}", (sx, 3.55, 0.18), (sx * 0.78, 4.26, 0.18), 0.09, 0.09, "madera"))
        # Farol cálido colgado del poste delantero.
        piezas.append(liston_u(f"brazo_luz_{tag}", (sx, 3.72, 0.18), (sx * 0.90, 3.84, 0.68), 0.04, 0.04, "hierro"))
        piezas.append(esfera_u(f"farol_tarima_{tag}", sx * 0.90, 3.66, 0.68, 0.15, 0.19, 0.15, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.04, semilla=80))

    # Viga frontal alta (y = 4,32 m) con banderines de fiesta colgados (música parada y plaza lista para bailar).
    piezas.append(liston_u("viga_frontal_tarima", (-3.32, 4.30, 0.18), (3.32, 4.30, 0.18), 0.14, 0.16, "madera"))
    pts_band = []
    for i in range(9):
        t = i / 8.0
        bx = -3.10 + 6.20 * t
        s = 2.0 * t - 1.0
        by = 4.26 - 0.34 * (1.0 - s * s)
        pts_band.append((bx, by, 0.26))
    piezas.append(tubo_u("cuerda_banderines", pts_band, 0.018, lados=4, material="cuerda"))
    for k in range(7):
        t = (k + 0.5) / 7.0
        bx = -2.90 + 5.80 * t
        s = 2.0 * t - 1.0
        by = 4.25 - 0.34 * (1.0 - s * s)
        perfil_b = [(-0.26, 0.0), (0.26, 0.0), (0.02, -0.40)]
        piezas.append(prisma_u(f"banderin_tarima_{k}", perfil_b, 0.022, bx, by, 0.28, "tela_fiesta" if k % 2 == 0 else "tela"))

    # Dos montantes verticales interiores (x = ±1,25) que sostienen físicamente el marco del folleto (nada flota).
    for sx, tag in ((-1.15, "i"), (1.15, "d")):
        piezas.append(liston_u(f"soporte_marco_{tag}", (sx, 0.42, -1.68), (sx, 4.32, -1.68), 0.10, 0.10, "madera_oscura"))
        piezas.append(liston_u(f"brazo_marco_{tag}", (sx, 2.38, -2.18), (sx, 2.38, -1.52), 0.08, 0.08, "madera"))

    # Música parada sobre la tarima: banco con tela/capa a medio poner y segundo tambor tumbado.
    piezas.append(caja_u("banco_asiento", 2.05, 0.84, -1.25, 1.32, 0.08, 0.46, "madera"))
    piezas.append(caja_u("banco_pata_i", 1.52, 0.62, -1.25, 0.09, 0.42, 0.40, "madera_oscura"))
    piezas.append(caja_u("banco_pata_d", 2.58, 0.62, -1.25, 0.09, 0.42, 0.40, "madera_oscura"))
    # Capa / fajín de comparsa apoyado a medio vestir sobre el banco.
    rej_capa = [
        [(1.72, 0.90, -1.36), (2.15, 0.91, -1.34), (2.52, 0.89, -1.38)],
        [(1.76, 0.89, -1.04), (2.18, 0.90, -1.02), (2.56, 0.88, -1.05)],
        [(1.82, 0.56, -0.96), (2.22, 0.52, -0.94), (2.60, 0.58, -0.98)],
    ]
    piezas.append(lamina_u("capa_comparsa", rej_capa, material="tela_fiesta", grosor=0.025))
    # Tambor de mano y corneta de madera reposando sobre el costado izquierdo de la tarima.
    piezas.append(cilindro_u("tambor_reposo", -2.28, 0.43, -1.28, 0.54, 0.18, 0.22, lados=10, material="madera"))
    piezas.append(cilindro_u("parche_reposo", -2.28, 0.96, -1.28, 0.03, 0.225, 0.225, lados=10, material="tela"))
    piezas.append(cilindro_u("corneta_reposo", 2.15, 0.95, -1.18, 0.58, 0.035, 0.12, lados=8, material="ceramica", rot_b=(0.0, 82.0, 24.0)))

    mano_de_dibujo(piezas, amplitud=0.014, frecuencia=1.7, semilla=72, proteger_suelo=True)
    return exportar_m5(piezas, "tarima_carnaval.fbx", max_tris=1500, angulo_arista=48.0, apoyar_suelo=True)


def construir_puesto_postales():
    """Rincón arquitectónico de trabajo para la relectura de la postal del Pasaje (sin muros vacíos)."""
    limpiar_escena()
    piezas = []

    # Fachada de nicho con arco rebajado, zócalo de piedra, ventana alta cálida y tejadillo inclinado.
    piezas.append(caja_u("muro_fondo_puesto", 0.0, 2.55, -1.15, 6.20, 5.10, 0.36, "estuco_fachada", subdiv=(2, 2, 1)))
    piezas.append(caja_u("zocalo_puesto", 0.0, 0.38, -1.08, 6.32, 0.76, 0.44, "piedra_calle"))
    # Dos pilares laterales que enmarcan la hornacina de trabajo y sostienen el tejadillo.
    for sx, tag in ((-2.85, "i"), (2.85, "d")):
        piezas.append(caja_u(f"pilastra_puesto_{tag}", sx, 1.82, -0.58, 0.54, 3.64, 1.30, "piedra_clara"))
        piezas.append(caja_u(f"poste_tejadillo_{tag}", sx, 1.84, 0.42, 0.14, 3.68, 0.14, "madera_oscura"))
        piezas.append(liston_u(f"jabalcon_{tag}", (sx, 3.08, 0.42), (sx, 3.62, -0.42), 0.09, 0.09, "madera"))

    # Tejadillo de teja inclinada que cobija el puesto y da primer término/profundidad.
    piezas.append(caja_u("tejadillo_puesto", 0.0, 3.92, -0.22, 6.50, 0.22, 1.92, "teja", rot_u=(15.0, 0.0, 0.0)))
    piezas.append(caja_u("cornisa_sup_puesto", 0.0, 5.12, -1.04, 6.44, 0.22, 0.56, "piedra_clara"))

    # Ventana nocturna cálida alta a la izquierda + farol colgante cálido a la derecha.
    piezas.append(caja_u("vent_taller_luz", -1.65, 4.46, -0.96, 1.04, 0.86, 0.06, "luz_fiesta"))
    piezas.append(caja_u("vent_taller_marco", -1.65, 4.00, -0.92, 1.22, 0.11, 0.16, "madera_oscura"))
    piezas.append(liston_u("brazo_farol_puesto", (2.56, 3.32, 0.42), (2.06, 3.38, 0.72), 0.04, 0.04, "hierro"))
    piezas.append(esfera_u("farol_puesto", 2.06, 3.18, 0.72, 0.15, 0.19, 0.15, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.04, semilla=82))

    # Estantería de madera empotrada en el fondo con pilas de carpetas, láminas y botes de tinta.
    piezas.append(caja_u("estante_fondo_1", 1.15, 1.48, -0.84, 2.25, 0.07, 0.38, "madera"))
    piezas.append(caja_u("estante_fondo_2", 1.15, 2.08, -0.84, 2.25, 0.07, 0.38, "madera"))
    piezas.append(caja_u("estante_lat_i", 0.06, 1.78, -0.84, 0.08, 0.74, 0.38, "madera_oscura"))
    piezas.append(caja_u("estante_lat_d", 2.24, 1.78, -0.84, 0.08, 0.74, 0.38, "madera_oscura"))
    # Carpetas y pilas de láminas de postales ordenadas en las baldas.
    for k, (lx, ly, mat_l, ang) in enumerate((
        (0.45, 1.66, "tela_fiesta", 8.0),
        (0.82, 1.64, "tela", -4.0),
        (1.38, 1.62, "estuco_fachada", 0.0),
        (1.88, 1.68, "tela_fiesta", -10.0),
        (0.62, 2.24, "estuco_fachada", 5.0),
        (1.48, 2.22, "tela", -6.0),
    )):
        piezas.append(caja_u(f"carpeta_{k}", lx, ly, -0.82, 0.30, 0.28, 0.24, mat_l, rot_u=(0.0, 0.0, ang)))

    # Mesa de trabajo de la vendedora delante a la derecha (z = +0,62; hueco libre detrás en z = -0,25 para ella!).
    mx, mz = 1.48, 0.62
    piezas.append(caja_u("mesa_trab_tapa", mx, 0.88, mz, 1.68, 0.09, 0.82, "madera"))
    for dx, dz, tag in ((-0.74, -0.32, "1"), (0.74, -0.32, "2"), (-0.74, 0.32, "3"), (0.74, 0.32, "4")):
        piezas.append(caja_u(f"mesa_trab_pata_{tag}", mx + dx, 0.43, mz + dz, 0.09, 0.86, 0.09, "madera_oscura"))
    piezas.append(caja_u("mesa_trab_balda", mx, 0.24, mz, 1.52, 0.06, 0.66, "madera_oscura"))
    # Pila de postales, bandeja de trabajo, frasco de tinta y lámpara pequeña sobre la mesa.
    piezas.append(caja_u("pila_postales_mesa", mx - 0.36, 0.98, mz + 0.04, 0.46, 0.11, 0.34, "estuco_fachada", rot_u=(0.0, 12.0, 0.0)))
    piezas.append(caja_u("carpeta_abierta", mx + 0.24, 0.95, mz - 0.02, 0.54, 0.05, 0.40, "tela", rot_u=(0.0, -8.0, 0.0)))
    piezas.append(revolucion_u("tintero_mesa", [(0.06, 0.0), (0.07, 0.07), (0.04, 0.13)], mx + 0.62, 0.92, mz - 0.18, lados=8, material="ceramica"))
    piezas.append(esfera_u("lamparita_mesa", mx - 0.64, 1.12, mz - 0.18, 0.11, 0.13, 0.11, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.03, semilla=85))

    # Caja de transporte de madera a la izquierda bajo el caballete (da volumen y calor de oficio).
    piezas.append(caja_u("cajon_laminas", -2.28, 0.30, -0.32, 0.74, 0.60, 0.56, "madera_oscura", rot_u=(0.0, 14.0, 0.0)))

    # Dos escuadras de hierro forjado bajo el tejadillo para colgar el letrero (nada flota).
    for sx, tag in ((-0.88, "i"), (0.88, "d")):
        piezas.append(liston_u(f"cadena_cartel_{tag}", (sx, 3.68, 0.18), (sx, 2.68, 0.18), 0.035, 0.035, "hierro"))

    mano_de_dibujo(piezas, amplitud=0.013, frecuencia=1.8, semilla=73, proteger_suelo=True)
    return exportar_m5(piezas, "puesto_postales.fbx", max_tris=1500, angulo_arista=48.0, apoyar_suelo=True)


if __name__ == "__main__":
    construir_tendedero_ropa()
    construir_tarima_carnaval()
    construir_puesto_postales()
