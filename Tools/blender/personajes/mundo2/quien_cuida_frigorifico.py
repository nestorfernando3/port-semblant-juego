"""
Quien cuida la cámara frigorífica (QuienCuidaFrigorifico.fbx) — Mundo 2 (idPersona: quien-cuida-frigorifico).
Referencia principal: «Is it gone» (ig-is-it-gone.png) y «Luna y paraguas» (ig-luna-y-paraguas.png).
Parka térmica acolchada CORTA con hombros en cúpula blanda, cuello despejado (cabeza levantada 4 cm
sobre la capucha para no hundirse en 3/4), gorro con orejeras y llave industrial a altura de pecho con
mordazas giradas 38° para leerse en 3/4 y en perfil a 82°. Estatura ~1,88 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
if DIR_M2 not in sys.path:
    sys.path.insert(0, DIR_M2)

from comun_m2 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo2, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M2,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.86,
    "z_columna": 1.08,
    "z_pecho": 1.29,
    "z_hombro": 1.44,
    "z_cuello": 1.55,
    "z_cabeza": 1.67,
    "z_coronilla": 1.90,
    "ancho_cadera": 0.160,
    "z_rodilla": 0.45,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.270,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.04, 1.78))
    radios_cab = (0.118, 0.128, 0.130)
    arm, j = crear_armadura_mundo2("QuienCuidaFrigorifico", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCuidaFrigorifico_Malla")

    # Pantalón térmico y botas gruesas de cámara fría.
    c.anadir_pierna_canonica(j, "D", 0.120, 0.104, 0.086, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.082, altura_bota=0.23)
    c.anadir_pierna_canonica(j, "I", 0.120, 0.104, 0.086, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.082, altura_bota=0.23)

    # Parka acolchada CORTA a medio muslo con hombros suavemente redondeados (cero esquina de caja).
    c.anadir_loft([
        {"centro": (0.0, 0.02, 0.72), "rx": 0.335, "ry": 0.265, "rot": (0.10, 0.14, 0.0), "pliegues": (6, 0.05, 0.2),
         "pesos": [("Faldilla", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, 0.01, 0.98), "rx": 0.340, "ry": 0.262, "pesos": [("Cadera", 0.5), ("Columna", 0.5)]},
        {"centro": (0.0, 0.00, 1.24), "rx": 0.320, "ry": 0.248, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.40), "rx": 0.255, "ry": 0.205, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, 0.00, 1.50), "rx": 0.180, "ry": 0.158, "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
        {"centro": (0.0, 0.00, 1.57), "rx": 0.112, "ry": 0.108, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=61)

    # Capucha abatida detrás de los hombros (baja lo justo para despejar cuello y cabeza).
    c.anadir_ovoide((0.0, 0.18, 1.50), (0.225, 0.155, 0.125), rot=(0.35, 0.0, 0.0), pesos=[("Pecho", 0.85), ("Cuello", 0.15)], seg_u=10, seg_v=7, mat_idx=MAT_SECUNDARIA, ruido=0.004, semilla=62)

    # Cuello visible + cabeza despejada + gorro térmico con orejeras + trazo de tinta.
    c.anadir_tubo(
        [(0.0, -0.01, 1.55), (0.0, -0.03, 1.68)],
        [0.068, 0.060], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=8, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, -0.03, 1.85), (0.130, 0.138, 0.090), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_tubo([(-0.12, -0.02, 1.80), (-0.15, -0.01, 1.64)], [0.044, 0.030], [[("Cabeza", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_tubo([(0.12, -0.02, 1.80), (0.15, -0.01, 1.64)], [0.044, 0.030], [[("Cabeza", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="arco", escala=1.08)

    # Mangas acolchadas y guantes térmicos oscuros.
    c.anadir_brazo_canonico(j, "D", 0.086, 0.072, 0.054, MAT_PRENDA, MAT_OSCURO, MAT_OSCURO, manga_corta=False, escala_mano=1.42, curva_mano=0.72, puño_ancho=1.22)
    c.anadir_brazo_canonico(j, "I", 0.086, 0.072, 0.054, MAT_PRENDA, MAT_OSCURO, MAT_OSCURO, manga_corta=False, escala_mano=1.40, curva_mano=0.70, puño_ancho=1.22)

    # Objeto.D: Llave industrial de válvulas con mordazas giradas 38° para leerse limpias en 3/4 y perfil a 82°.
    pd = j["dedos_d"]
    eje = Vector((-0.78, -0.58, -0.22)).normalized()
    p0 = pd - eje * 0.44
    p1 = pd + eje * 0.46
    c.anadir_tubo([p0, pd, p1], [0.030, 0.034, 0.038], [[("Objeto.D", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OBJETO)
    # Plano de mordazas inclinado para abrir la horquilla en cartel, 3/4 y perfil a 82°!
    perp = Vector((0.0, 0.52, 0.85)).normalized()
    c.anadir_tubo([p1, p1 + eje * 0.09 + perp * 0.15, p1 + eje * 0.27 + perp * 0.17], [0.038, 0.034, 0.028], [[("Objeto.D", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OBJETO)
    c.anadir_tubo([p1, p1 + eje * 0.09 - perp * 0.15, p1 + eje * 0.27 - perp * 0.17], [0.038, 0.034, 0.028], [[("Objeto.D", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienCuidaFrigorifico.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
