"""
Quien estiba cajas (QuienEstibaCajas.fbx) — Mundo 2: Almacenes del muelle (idPersona: quien-estiba-cajas).
Referencia principal: «Cuerpo y noche» (ig-cuerpo-y-noche.png) y «Muerte y mano» (ig-muerte-y-mano.png).
Mujer robusta de hombros blandos y botas altas de muelle haciendo palanca a dos manos con una pata de
cabra gruesa (+25 % respecto al bloqueo para lectura rotunda a 15 m). Estatura ~1,70 m.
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
    "z_cadera": 0.76,
    "z_columna": 0.96,
    "z_pecho": 1.16,
    "z_hombro": 1.29,
    "z_cuello": 1.38,
    "z_cabeza": 1.48,
    "z_coronilla": 1.71,
    "ancho_cadera": 0.162,
    "z_rodilla": 0.41,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.232,
    "largo_brazo": 0.28,
    "largo_antebrazo": 0.26,
    "largo_mano": 0.16,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.59))
    radios_cab = (0.118, 0.126, 0.130)
    arm, j = crear_armadura_mundo2("QuienEstibaCajas", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienEstibaCajas_Malla")

    # Pantalón robusto y botas acampanadas de goma hasta media pantorrilla.
    c.anadir_pierna_canonica(j, "D", 0.116, 0.098, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.074, altura_bota=0.23, bota_acampanada=True)
    c.anadir_pierna_canonica(j, "I", 0.116, 0.098, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.074, altura_bota=0.23, bota_acampanada=True)

    # Chaleco utilitario abierto sobre camisa de carga con hombros muy redondeados (cero bloque recto).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.69), "rx": 0.268, "ry": 0.208, "rot": (0.05, -0.08, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.94), "rx": 0.246, "ry": 0.188, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.15), "rx": 0.244, "ry": 0.184, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.182, "ry": 0.144, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.37), "rx": 0.102, "ry": 0.094, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=51)

    # Bolsillos de herramientas en el chaleco y cuello suave de camisa.
    c.anadir_ovoide((-0.18, -0.15, 0.86), (0.068, 0.048, 0.086), pesos=[("Cadera", 0.6), ("Columna", 0.4)], seg_u=7, seg_v=5, mat_idx=MAT_SECUNDARIA)
    c.anadir_ovoide((0.18, -0.15, 0.86), (0.068, 0.048, 0.086), pesos=[("Cadera", 0.6), ("Columna", 0.4)], seg_u=7, seg_v=5, mat_idx=MAT_SECUNDARIA)

    # Cuello firme + cabeza generosa + corte asimétrico limpio + trazo ancho.
    c.anadir_tubo(
        [(0.0, -0.01, 1.35), (0.0, -0.02, 1.49)],
        [0.066, 0.058], [[("Pecho", 0.35), ("Cuello", 0.65)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=8, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, 0.025, 1.62), (0.120, 0.122, 0.106), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": (-0.02, -0.03, 1.67), "rx": 0.114, "ry": 0.128, "rot": (-0.15, -0.28, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (-0.07, -0.05, 1.75), "rx": 0.082, "ry": 0.108, "rot": (-0.15, -0.35, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=9, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="ancho", escala=1.08)

    # Brazos fuertes en manga corta + manos firmes.
    c.anadir_brazo_canonico(j, "D", 0.078, 0.062, 0.043, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.078, 0.062, 0.043, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.72)

    # Objeto.I: Pata de cabra forjada engrosada (+25 %) para lectura impecable a 15 m y en perfil.
    pi = j["dedos_i"]
    eje = (j["dir_i"] * 0.88 + Vector((0.0, -0.45, -0.08))).normalized()
    p_atras = pi - eje * 0.45
    p_cuello = pi + eje * 0.64
    p_curva = p_cuello + eje * 0.13 + Vector((0.0, 0.0, 0.22))
    p_una = p_curva - eje * 0.22 + Vector((0.0, 0.0, 0.11))
    c.anadir_tubo(
        [p_atras, pi, p_cuello, p_curva, p_una],
        [0.032, 0.036, 0.036, 0.034, 0.022],
        [[("Objeto.I", 1.0)]] * 5, segmentos=6, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienEstibaCajas.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
