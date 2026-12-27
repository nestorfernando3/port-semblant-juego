"""
Operario junto a la mesa de origen (AmbMesaOrigen.fbx) — Mundo 2 (idPersona: amb-mesa-origen).
Referencia principal: «Muerte y mano» (ig-muerte-y-mano.png) y «Girasol» (ig-girasol.png):
adulta menuda con melena recta asimétrica, blusón de hombros caídos, jarra alta de muestras de
café con gran asa en C y calador cónico limpio de una sola punta (sin flecos sueltos). Estatura ~1,58 m.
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
    "z_cadera": 0.72,
    "z_columna": 0.90,
    "z_pecho": 1.08,
    "z_hombro": 1.21,
    "z_cuello": 1.28,
    "z_cabeza": 1.38,
    "z_coronilla": 1.60,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.39,
    "z_tobillo": 0.08,
    "ancho_hombro": 0.184,
    "largo_brazo": 0.25,
    "largo_antebrazo": 0.23,
    "largo_mano": 0.14,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.49))
    radios_cab = (0.108, 0.118, 0.124)
    arm, j = crear_armadura_mundo2("AmbMesaOrigen", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbMesaOrigen_Malla")

    # Pantalón recto y botas bajas ligeras.
    c.anadir_pierna_canonica(j, "D", 0.084, 0.070, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.058, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.084, 0.070, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.058, altura_bota=0.10)

    # Blusón de cata/clasificación con hombros suaves y bajo sesgado.
    c.anadir_loft([
        {"centro": (0.0, -0.01, 0.56), "rx": 0.230, "ry": 0.168, "rot": (0.06, -0.14, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.86), "rx": 0.184, "ry": 0.144, "pesos": [("Columna", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.0, -0.01, 1.10), "rx": 0.186, "ry": 0.138, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.21), "rx": 0.138, "ry": 0.110, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.082, "ry": 0.076, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=101)

    # Pañuelo/cuello bajo de camisa y bolsillo frontal de libreta.
    c.anadir_ovoide((0.0, -0.14, 0.82), (0.090, 0.036, 0.078), pesos=[("Cadera", 0.5), ("Columna", 0.5)], seg_u=7, seg_v=5, mat_idx=MAT_SECUNDARIA)

    # Cuello + cabeza + melena recta asimétrica corta a la mandíbula + trazo arco.
    c.anadir_tubo(
        [(0.0, -0.01, 1.26), (0.0, -0.02, 1.39)],
        [0.050, 0.045], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_loft([
        {"centro": (0.01, 0.01, 1.36), "rx": 0.165, "ry": 0.145, "rot": (0.04, 0.20, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.00, 0.00, 1.50), "rx": 0.142, "ry": 0.135, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.00, -0.01, 1.60), "rx": 0.105, "ry": 0.108, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OSCURO, cerrar_abajo=False)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="arco", escala=0.98)

    # Brazos en manga corta y manos limpias (curva recogida para evitar puntas sueltas en la mano del calador).
    c.anadir_brazo_canonico(j, "D", 0.054, 0.043, 0.031, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.24, curva_mano=0.78)
    c.anadir_brazo_canonico(j, "I", 0.054, 0.043, 0.031, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.28, curva_mano=0.68)

    # Objeto.D: Calador cónico de sacos pasando exactamente por la palma de la mano derecha.
    pd = j["dedos_d"]
    c.anadir_tubo(
        [pd + Vector((0.08, 0.05, 0.03)), pd, pd + Vector((-0.14, -0.14, -0.05)), pd + Vector((-0.38, -0.28, -0.13))],
        [0.030, 0.032, 0.032, 0.012], [[("Objeto.D", 1.0)]] * 4, segmentos=6, mat_idx=MAT_OBJETO,
    )

    # Objeto.I: Jarra cónica alta de muestras de café con cuello estrecho y gran asa en C.
    pi = j["dedos_i"] + Vector((0.08, -0.04, -0.02))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.14)), "rx": 0.105, "ry": 0.105, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.04)), "rx": 0.075, "ry": 0.075, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.14)), "rx": 0.095, "ry": 0.095, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=10, mat_idx=MAT_OBJETO, cerrar_arriba=False)
    c.anadir_tubo([
        pi + Vector((0.08, 0.0, 0.10)), pi + Vector((0.17, 0.0, 0.04)),
        pi + Vector((0.16, 0.0, -0.08)), pi + Vector((0.09, 0.0, -0.11)),
    ], [0.018] * 4, [[("Objeto.I", 1.0)]] * 4, segmentos=5, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "AmbMesaOrigen.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
