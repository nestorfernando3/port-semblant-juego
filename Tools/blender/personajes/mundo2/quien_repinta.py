"""
Quien repinta letreros (QuienRepinta.fbx) — Mundo 2: Almacenes del muelle (idPersona: quien-repinta).
Referencia principal: «Baile» (ig-baile.png, complexión ágil y movimiento diagonal abierto).
Gorro doblado de papel de pintor (cero visera ni balde del Mercado), overol con tirante suelto y
rodillo grueso de palo largo trabajado a dos manos. Estatura ~1,79 m.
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
    "z_columna": 1.05,
    "z_pecho": 1.24,
    "z_hombro": 1.39,
    "z_cuello": 1.47,
    "z_cabeza": 1.56,
    "z_coronilla": 1.80,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.45,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.190,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.29,
    "largo_mano": 0.15,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.67))
    radios_cab = (0.110, 0.122, 0.130)
    arm, j = crear_armadura_mundo2("QuienRepinta", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienRepinta_Malla")

    # Piernas del overol de pintor y calzado ligero manchado de oficio.
    c.anadir_pierna_canonica(j, "D", 0.090, 0.078, 0.064, MAT_PRENDA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.078, 0.064, MAT_PRENDA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.11)

    # Camisa interior de hombros caídos suaves.
    c.anadir_loft([
        {"centro": (0.0, -0.01, 1.04), "rx": 0.175, "ry": 0.136, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.188, "ry": 0.138, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.39), "rx": 0.132, "ry": 0.106, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.47), "rx": 0.080, "ry": 0.074, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, ruido=0.004, semilla=41)

    # Peto y cintura del overol con pliegues blandos.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.80), "rx": 0.204, "ry": 0.162, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.00), "rx": 0.188, "ry": 0.150, "pesos": [("Columna", 0.75), ("Cadera", 0.25)]},
        {"centro": (0.0, -0.02, 1.24), "rx": 0.145, "ry": 0.145, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, ruido=0.005, semilla=42)

    # Tirante izquierdo abrochado y tirante derecho suelto cayendo en bucle por la cadera (-X).
    c.anadir_tubo(
        [(0.09, -0.14, 1.22), (0.11, -0.10, 1.39), (0.10, 0.10, 1.37), (0.09, 0.14, 1.04)],
        [0.022] * 4, [[("Pecho", 1.0)]] * 4, segmentos=5, mat_idx=MAT_PRENDA,
    )
    c.anadir_tubo(
        [(-0.14, -0.14, 1.06), (-0.27, -0.10, 0.86), (-0.29, 0.02, 0.68), (-0.18, 0.10, 0.80)],
        [0.026] * 4, [[("Cadera", 1.0)]] * 4, segmentos=5, mat_idx=MAT_PRENDA,
    )

    # Cuello + cabeza + gorro de papel doblado ladeado + trazo anguloso.
    c.anadir_tubo(
        [(0.0, -0.01, 1.44), (0.0, -0.02, 1.56)],
        [0.056, 0.052], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, 0.03, 1.70), (0.108, 0.116, 0.088), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    # Gorro de papel doblado de pintor en dos pliegues limpios (barquito alto de oficio).
    c.anadir_loft([
        {"centro": (0.0, -0.02, 1.74), "rx": 0.126, "ry": 0.166, "rot": (-0.08, 0.14, 0.18), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.01, -0.02, 1.84), "rx": 0.086, "ry": 0.196, "rot": (-0.08, 0.14, 0.18), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.02, -0.02, 1.94), "rx": 0.016, "ry": 0.106, "rot": (-0.08, 0.14, 0.18), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=6, mat_idx=MAT_OBJETO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="anguloso", escala=1.04)

    # Brazos en manga corta de camisa y manos grandes.
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.033, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.033, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.74)

    # Objeto.I: Rodillo grueso de pintor en palo largo trabajado en diagonal a dos manos.
    pi = j["dedos_i"]
    eje = (j["dir_i"] * 0.92 + Vector((0.0, -0.35, 0.15))).normalized()
    p0 = pi - eje * 0.46
    p1 = pi + eje * 0.62
    c.anadir_tubo([p0, pi, p1], [0.020, 0.021, 0.018], [[("Objeto.I", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO)
    perp = eje.cross(Vector((0.0, -1.0, 0.0))).normalized()
    p_codo = p1 + perp * 0.08 + eje * 0.05
    c.anadir_tubo([p1, p_codo], [0.015, 0.015], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    r_eje = (perp * 0.78 + Vector((0.0, -0.62, 0.0))).normalized()
    c.anadir_tubo([p_codo - r_eje * 0.18, p_codo + r_eje * 0.20], [0.068, 0.068], [[("Objeto.I", 1.0)]] * 2, segmentos=9, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienRepinta.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
