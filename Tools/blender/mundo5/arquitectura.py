"""Genera los módulos arquitectónicos de las calles curvas y miradores del Mundo 5 (Barrio Viejo).

Exporta en Assets/PortSemblant/Modelos/Mundo5/:
  - fachada_copiada.fbx      (<= 1500 tris): fachada teatral copiada de la postal, con puntales traseros.
  - fachada_esquina_curva.fbx(<= 1500 tris): casa de esquina en chaflán para calles curvas nocturnas.
  - arco_callejon.fbx        (<= 1500 tris): arco de piedra con clave y ménsulas de hierro sobre la curva.
  - puerta_mirador_mar.fbx   (<= 1500 tris): pórtico y balaustrada del mirador final hacia el mar y el muelle.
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
    limpiar_escena,
    liston_u,
    mano_de_dibujo,
    prisma_u,
)


def construir_fachada_copiada():
    """Fachada copiada de la postal: plano delantero completo, apuntalado por detrás como decorado reciente."""
    limpiar_escena()
    piezas = []

    # Frente en z = 0.0 (mira a +Z), ancho 5,4 m, alto 5,7 m; detrás (z = -0.2..-2.1) los puntales de madera.
    piezas.append(caja_u("muro_fachada", 0.0, 2.65, 0.0, 5.40, 5.30, 0.32, "estuco_fachada", subdiv=(2, 2, 1)))
    piezas.append(caja_u("zocalo_fachada", 0.0, 0.36, 0.04, 5.48, 0.72, 0.38, "piedra_calle"))
    piezas.append(caja_u("cornisa_fachada", 0.0, 5.32, 0.14, 5.66, 0.22, 0.52, "piedra_clara"))

    # Remate curvo / hastial postal en lo alto.
    perfil_remate = [
        (-2.65, 5.42),
        (-1.45, 5.95),
        (0.0, 6.24),
        (1.45, 5.95),
        (2.65, 5.42),
    ]
    piezas.append(prisma_u("remate_postal", perfil_remate, 0.32, 0.0, 0.0, 0.0, "estuco_fachada"))

    # Puerta pintada en relieve y dos ventanas altas con postigos (idéntica silueta postal repetida).
    piezas.append(caja_u("puerta_jamba_i", -0.66, 1.24, 0.18, 0.16, 2.48, 0.14, "piedra_clara"))
    piezas.append(caja_u("puerta_jamba_d", 0.66, 1.24, 0.18, 0.16, 2.48, 0.14, "piedra_clara"))
    piezas.append(caja_u("puerta_dintel", 0.0, 2.42, 0.18, 1.48, 0.18, 0.16, "piedra_clara"))
    piezas.append(caja_u("puerta_hoja", 0.0, 1.18, 0.17, 1.16, 2.34, 0.08, "madera_oscura"))

    for sx, tag in ((-1.42, "i"), (1.42, "d")):
        piezas.append(caja_u(f"vent_luz_{tag}", sx, 3.85, 0.15, 0.92, 1.42, 0.06, "luz_fiesta"))
        piezas.append(caja_u(f"vent_cruz_v_{tag}", sx, 3.85, 0.19, 0.05, 1.40, 0.04, "madera_oscura"))
        piezas.append(caja_u(f"vent_cruz_h_{tag}", sx, 3.98, 0.19, 0.92, 0.05, 0.04, "madera_oscura"))
        piezas.append(caja_u(f"vent_alf_{tag}", sx, 3.08, 0.22, 1.14, 0.12, 0.20, "piedra_clara"))
        piezas.append(caja_u(f"post_i_{tag}", sx - 0.64, 3.85, 0.20, 0.36, 1.40, 0.06, "madera_oscura"))
        piezas.append(caja_u(f"post_d_{tag}", sx + 0.64, 3.85, 0.20, 0.36, 1.40, 0.06, "madera_oscura"))

    # Balconcillo de hierro forjado.
    piezas.append(caja_u("balcon_repisa", 0.0, 2.98, 0.44, 3.60, 0.12, 0.72, "piedra_clara"))
    piezas.append(liston_u("baranda_top", (-1.74, 3.74, 0.76), (1.74, 3.74, 0.76), 0.045, 0.045, "hierro"))
    for k in range(7):
        kx = -1.62 + k * (3.24 / 6.0)
        piezas.append(liston_u(f"barrote_{k}", (kx, 3.02, 0.76), (kx, 3.74, 0.76), 0.028, 0.028, "hierro"))

    # PUNTALES TRASEROS DE ESCENOGRAFÍA (delatan que es una fachada copiada de una postal!).
    for sx, tag in ((-1.95, "i"), (0.0, "c"), (1.95, "d")):
        piezas.append(liston_u(f"puntal_diag_{tag}", (sx, 4.45, -0.18), (sx, 0.02, -2.28), 0.13, 0.13, "madera"))
        piezas.append(liston_u(f"puntal_pie_{tag}", (sx, 0.07, -0.18), (sx, 0.07, -2.36), 0.12, 0.13, "madera_oscura"))
        # Contrapeso de ladrillo/piedra apoyado sobre el pie trasero del puntal (tramoya teatral inconfundible).
        piezas.append(caja_u(f"lastre_{tag}", sx, 0.24, -1.96, 0.42, 0.24, 0.48, "ladrillo_fresco"))
    piezas.append(liston_u("arriostra_trasera", (-2.15, 2.38, -1.18), (2.15, 2.38, -1.18), 0.10, 0.10, "madera_oscura"))
    piezas.append(liston_u("arriostra_cruz_a", (-1.95, 1.15, -1.68), (0.0, 3.25, -0.74), 0.08, 0.08, "madera"))
    piezas.append(liston_u("arriostra_cruz_b", (1.95, 1.15, -1.68), (0.0, 3.25, -0.74), 0.08, 0.08, "madera"))

    mano_de_dibujo(piezas, amplitud=0.015, frecuencia=1.6, semilla=53, proteger_suelo=True, inclinar_xz=(-0.007, 0.004))
    return exportar_m5(piezas, "fachada_copiada.fbx", max_tris=1500, angulo_arista=48.0, apoyar_suelo=True)


def construir_fachada_esquina_curva():
    """Edificio de esquina quebrada en tres paños para doblar con suavidad las calles curvas."""
    limpiar_escena()
    piezas = []

    # Tres paños formando un ángulo curvo cóncavo/convexo de 150° (ancho total ~6,6 m, alto ~6,4 m).
    piezas.append(caja_u("cuerpo_centro", 0.0, 2.95, 0.0, 3.20, 5.90, 2.80, "estuco_noche", subdiv=(2, 2, 1)))
    piezas.append(caja_u("ala_izq", -2.35, 2.65, 0.58, 2.40, 5.30, 2.40, "estuco_fachada", rot_u=(0.0, 24.0, 0.0)))
    piezas.append(caja_u("ala_der", 2.35, 3.15, 0.58, 2.40, 6.30, 2.40, "estuco_noche", rot_u=(0.0, -24.0, 0.0)))

    # Zócalos de piedra y aleros de teja a distinta altura (ritmo irregular de barrio viejo).
    piezas.append(caja_u("zocalo_cen", 0.0, 0.36, 0.10, 3.30, 0.72, 2.94, "piedra_calle"))
    piezas.append(caja_u("tejado_cen", 0.0, 6.08, 0.0, 3.55, 0.52, 3.25, "teja", rot_u=(10.0, 0.0, 0.0)))
    piezas.append(caja_u("tejado_izq", -2.35, 5.48, 0.58, 2.75, 0.48, 2.75, "teja", rot_u=(12.0, 24.0, 0.0)))
    piezas.append(caja_u("tejado_der", 2.35, 6.46, 0.58, 2.75, 0.52, 2.75, "teja", rot_u=(10.0, -24.0, 0.0)))

    # Mirador volado (bay window) en la planta alta del centro con luz nocturna.
    piezas.append(caja_u("mirador_base", 0.0, 3.25, 1.62, 1.72, 0.20, 0.68, "piedra_clara"))
    piezas.append(caja_u("mirador_cuerpo", 0.0, 4.18, 1.56, 1.56, 1.68, 0.56, "madera_oscura"))
    piezas.append(caja_u("mirador_luz", 0.0, 4.20, 1.85, 1.18, 1.24, 0.06, "luz_fiesta"))
    piezas.append(caja_u("mirador_tejadillo", 0.0, 5.14, 1.64, 1.78, 0.22, 0.78, "teja", rot_u=(16.0, 0.0, 0.0)))

    # Ventanas cálidas montadas sobre el plano frontal real de cada ala en ángulo (±24°).
    # En Unity rot_y = +24°: normal frontal del ala izquierda = (+sin 24°, 0, +cos 24°); derecha (-24°): (-sin 24°, 0, +cos 24°).
    s24, c24 = math.sin(math.radians(24.0)), math.cos(math.radians(24.0))
    # Ala izquierda centro (-2.35, *, 0.58), fondo 2.40: cara frontal a +1.23 en normal (+s24, 0, +c24).
    wlx, wlz = -2.35 + s24 * 1.23, 0.58 + c24 * 1.23
    piezas.append(caja_u("vent_ala_luz", wlx, 3.72, wlz, 0.92, 1.32, 0.08, "luz_fiesta", rot_u=(0.0, 24.0, 0.0)))
    piezas.append(caja_u("vent_ala_marco", wlx + s24 * 0.05, 3.02, wlz + c24 * 0.05, 1.12, 0.12, 0.18, "piedra_clara", rot_u=(0.0, 24.0, 0.0)))
    # Ala derecha centro (+2.35, *, 0.58), fondo 2.40: cara frontal a +1.23 en normal (-s24, 0, +c24).
    wrx, wrz = 2.35 - s24 * 1.23, 0.58 + c24 * 1.23
    piezas.append(caja_u("vent_der_luz", wrx, 4.32, wrz, 0.94, 1.34, 0.08, "luz_fiesta", rot_u=(0.0, -24.0, 0.0)))
    piezas.append(caja_u("vent_der_marco", wrx - s24 * 0.05, 3.60, wrz + c24 * 0.05, 1.14, 0.12, 0.18, "piedra_clara", rot_u=(0.0, -24.0, 0.0)))
    piezas.append(caja_u("puerta_cen", 0.0, 1.15, 1.42, 1.18, 2.26, 0.10, "madera_oscura"))
    piezas.append(liston_u("brazo_farol", (1.28, 3.45, 1.42), (1.72, 3.72, 2.02), 0.045, 0.045, "hierro"))
    piezas.append(esfera_u("globo_esquina", 1.72, 3.52, 2.02, 0.16, 0.20, 0.16, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.04, semilla=15))

    mano_de_dibujo(piezas, amplitud=0.020, frecuencia=1.3, semilla=54, proteger_suelo=True, inclinar_xz=(0.006, 0.005))
    return exportar_m5(piezas, "fachada_esquina_curva.fbx", max_tris=1500, angulo_arista=48.0, apoyar_suelo=True)


def construir_arco_callejon():
    """Arco de callejuela nocturna con paso amplio (4,6 m libre x 4,1 m alto libre)."""
    limpiar_escena()
    piezas = []

    # Dos machones de piedra sólida en x = ±2.80 (paso interior despejado de x in [-2.30, +2.30]).
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        piezas.append(caja_u(f"machon_{tag}", sgn * 2.85, 2.65, 0.0, 1.10, 5.30, 1.15, "estuco_noche"))
        piezas.append(caja_u(f"basa_{tag}", sgn * 2.85, 0.34, 0.0, 1.24, 0.68, 1.28, "piedra_calle"))
        piezas.append(caja_u(f"imposta_{tag}", sgn * 2.85, 3.32, 0.0, 1.26, 0.22, 1.30, "piedra_clara"))

    # Arco rebajado en 9 dovelas sobre el vano (altura libre en clave > 4,25 m).
    n_dov = 9
    for i in range(n_dov):
        tm = math.pi * ((i + 0.5) / n_dov)
        ax = math.cos(tm) * 2.48
        ay = 3.45 + math.sin(tm) * 1.18
        # Tangente a la elipse (x = 2.48 cos t, y = 3.45 + 1.18 sin t): (-2.48 sin t, +1.18 cos t).
        tx = -2.48 * math.sin(tm)
        ty = 1.18 * math.cos(tm)
        ang_z = math.degrees(math.atan2(ty, tx))
        es_clave = i == n_dov // 2
        piezas.append(
            caja_u(
                f"dovela_arco_{i}",
                ax,
                ay,
                0.0,
                0.78,
                0.56 if es_clave else 0.44,
                1.18 if es_clave else 1.06,
                "piedra_clara" if es_clave else "piedra_calle",
                rot_u=(0.0, 0.0, ang_z),
            )
        )

    # Enjutas y pasarela superior de ladrillo/estuco con cornisa.
    piezas.append(caja_u("enjuta_i", -2.15, 4.95, 0.0, 2.35, 1.15, 1.02, "estuco_noche"))
    piezas.append(caja_u("enjuta_d", 2.15, 4.95, 0.0, 2.35, 1.15, 1.02, "estuco_noche"))
    piezas.append(caja_u("puente_sup", 0.0, 5.28, 0.0, 6.80, 0.72, 1.08, "estuco_fachada"))
    piezas.append(caja_u("cornisa_arco", 0.0, 5.72, 0.0, 7.10, 0.22, 1.32, "teja"))

    # Dos faroles colgantes interiores en hierro a y = 3,35 m junto a las impostas.
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        piezas.append(liston_u(f"sop_farol_{tag}", (sgn * 2.28, 3.30, 0.56), (sgn * 1.92, 3.48, 0.76), 0.04, 0.04, "hierro"))
        piezas.append(esfera_u(f"luz_arco_{tag}", sgn * 1.92, 3.28, 0.76, 0.15, 0.19, 0.15, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.04, semilla=20))

    mano_de_dibujo(piezas, amplitud=0.016, frecuencia=1.5, semilla=55, proteger_suelo=True)
    return exportar_m5(piezas, "arco_callejon.fbx", max_tris=1500, angulo_arista=48.0, apoyar_suelo=True)


def construir_puerta_mirador_mar():
    """Pórtico costero con pilastras, balaustrada y crestería de hierro para la salida hacia el mar y el muelle."""
    limpiar_escena()
    piezas = []

    # Dos pilastras monumentales en x = ±3.45 (vano libre de 6,1 m para las hojas de SalidaDeMundo).
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        px = sgn * 3.55
        piezas.append(caja_u(f"pilar_cuerpo_{tag}", px, 2.35, 0.0, 0.88, 4.70, 0.88, "piedra_calle"))
        piezas.append(caja_u(f"pilar_basa_{tag}", px, 0.32, 0.0, 1.08, 0.64, 1.08, "piedra_clara"))
        piezas.append(caja_u(f"pilar_capitel_{tag}", px, 4.78, 0.0, 1.10, 0.28, 1.10, "piedra_clara"))
        # Farol de remate en lo alto de cada pilar.
        piezas.append(cilindro_u(f"farol_pie_{tag}", px, 4.92, 0.0, 0.24, 0.18, 0.12, lados=8, material="hierro"))
        piezas.append(esfera_u(f"farol_mar_{tag}", px, 5.36, 0.0, 0.26, 0.30, 0.26, seg_u=8, seg_v=6, material="luz_fiesta", ruido=0.04, semilla=30))
        piezas.append(cilindro_u(f"farol_tapa_{tag}", px, 5.62, 0.0, 0.22, 0.28, 0.03, lados=8, material="hierro"))

        # Balaustrada baja lateral hacia los extremos (x de ±4.0 a ±7.4).
        piezas.append(caja_u(f"murete_inf_{tag}", sgn * 5.70, 0.24, 0.0, 3.40, 0.48, 0.48, "piedra_calle"))
        piezas.append(caja_u(f"pasamano_{tag}", sgn * 5.70, 1.16, 0.0, 3.52, 0.16, 0.54, "piedra_clara"))
        for k in range(5):
            bx = sgn * (4.35 + k * 0.66)
            piezas.append(cilindro_u(f"balaustre_{tag}_{k}", bx, 0.46, 0.0, 0.64, 0.11, 0.09, lados=6, material="piedra_clara"))

    # Arco ligero de hierro forjado coronando el paso (a y = 5,15 m, dejando sitio al dintel y medallón).
    n_seg = 10
    for i in range(n_seg):
        t0 = i / n_seg
        t1 = (i + 1) / n_seg
        x0, x1 = -3.45 + 6.90 * t0, -3.45 + 6.90 * t1
        y0 = 4.82 + math.sin(t0 * math.pi) * 0.92
        y1 = 4.82 + math.sin(t1 * math.pi) * 0.92
        piezas.append(liston_u(f"arco_sup_{i}", (x0, y0, 0.0), (x1, y1, 0.0), 0.09, 0.09, "hierro"))
        y0b = 4.56 + math.sin(t0 * math.pi) * 0.62
        y1b = 4.56 + math.sin(t1 * math.pi) * 0.62
        piezas.append(liston_u(f"arco_inf_{i}", (x0, y0b, 0.0), (x1, y1b, 0.0), 0.06, 0.06, "hierro"))
        if i % 2 == 0 and i > 0:
            piezas.append(liston_u(f"arco_v_{i}", (x0, y0b, 0.0), (x0, y0, 0.0), 0.05, 0.05, "hierro"))

    mano_de_dibujo(piezas, amplitud=0.014, frecuencia=1.5, semilla=56, proteger_suelo=True)
    return exportar_m5(piezas, "puerta_mirador_mar.fbx", max_tris=1500, angulo_arista=48.0, apoyar_suelo=True)


if __name__ == "__main__":
    construir_fachada_copiada()
    construir_fachada_esquina_curva()
    construir_arco_callejon()
    construir_puerta_mirador_mar()
