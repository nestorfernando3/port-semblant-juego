"""
Quien lava las tazas (QuienLavaTazas.fbx) — Mundo 3: El Pasaje (idPersona: quien-lava-tazas).
Referencia principal: «Muerte y mano» (ig-muerte-y-mano.png) y «Baile» (ig-baile.png):
mujer compacta y recia con delantal de oficio sobre pantalón ancho, grandes guantes de goma,
una sola gran taza de loza con asa en C sobre platillo y paño de secar colgando en la mano contraria.
Estatura ~1,56 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M3 = os.path.dirname(os.path.abspath(__file__))
if DIR_M3 not in sys.path:
    sys.path.insert(0, DIR_M3)

from comun_m3 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo3, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M3,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.70,
    "z_columna": 0.87,
    "z_pecho": 1.05,
    "z_hombro": 1.18,
    "z_cuello": 1.25,
    "z_cabeza": 1.35,
    "z_coronilla": 1.57,
    "ancho_cadera": 0.145,
    "z_rodilla": 0.38,
    "z_tobillo": 0.08,
    "ancho_hombro": 0.206,
    "largo_brazo": 0.25,
    "largo_antebrazo": 0.23,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.46))
    radios_cab = (0.112, 0.122, 0.126)
    arm, j = crear_armadura_mundo3("QuienLavaTazas", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienLavaTazas_Malla")

    # Pantalón amplio de cafetería y calzado antideslizante.
    c.anadir_pierna_canonica(j, "D", 0.098, 0.084, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.098, 0.084, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.10)

    # Blusa y delantal impermeable de lavado con hombros redondeados.
    c.anadir_loft([
        {"centro": (0.0, -0.01, 0.48), "rx": 0.238, "ry": 0.178, "rot": (0.05, 0.06, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.78), "rx": 0.228, "ry": 0.176, "pesos": [("Cadera", 0.5), ("Columna", 0.5)]},
        {"centro": (0.0, -0.01, 1.04), "rx": 0.214, "ry": 0.166, "pesos": [("Pecho", 0.75), ("Columna", 0.25)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.154, "ry": 0.126, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.26), "rx": 0.086, "ry": 0.080, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=151)

    # Cinta del delantal alrededor de la cintura.
    c.anadir_tubo(
        [(-0.22, -0.06, 0.78), (0.0, -0.18, 0.77), (0.22, -0.06, 0.78), (0.0, 0.18, 0.78), (-0.22, -0.06, 0.78)],
        [0.018] * 5, [[("Cadera", 0.5), ("Columna", 0.5)]] * 5, segmentos=5, mat_idx=MAT_OSCURO,
    )

    # Cuello + cabeza + media melena ondulada con flequillo + trazo arco.
    c.anadir_tubo(
        [(0.0, -0.01, 1.22), (0.0, -0.02, 1.35)],
        [0.054, 0.050], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, -0.06, 1.56), (0.120, 0.098, 0.064), rot=(0.25, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide((0.0, 0.05, 1.50), (0.125, 0.105, 0.098), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="arco", escala=1.02)

    # Mangas cortas y guantes grandes de lavado de loza (MAT_SECUNDARIA para resaltar las manos grandes).
    c.anadir_brazo_canonico(j, "D", 0.066, 0.054, 0.046, MAT_PRENDA, MAT_SECUNDARIA, MAT_SECUNDARIA, manga_corta=True, escala_mano=1.46, curva_mano=0.58, puño_ancho=1.34)
    c.anadir_brazo_canonico(j, "I", 0.066, 0.054, 0.046, MAT_PRENDA, MAT_SECUNDARIA, MAT_SECUNDARIA, manga_corta=True, escala_mano=1.46, curva_mano=0.62, puño_ancho=1.34)

    # Objeto.I: Una gran taza de loza con gran asa en C sobre platillo ancho.
    pi = j["dedos_i"] + Vector((0.06, -0.04, 0.03))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, 0.0)), "rx": 0.155, "ry": 0.155, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.025)), "rx": 0.175, "ry": 0.175, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO)
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, 0.025)), "rx": 0.088, "ry": 0.088, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.19)), "rx": 0.125, "ry": 0.125, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO, cerrar_arriba=False)
    c.anadir_tubo([
        pi + Vector((0.11, 0.0, 0.16)), pi + Vector((0.20, 0.0, 0.13)),
        pi + Vector((0.19, 0.0, 0.05)), pi + Vector((0.10, 0.0, 0.04)),
    ], [0.022] * 4, [[("Objeto.I", 1.0)]] * 4, segmentos=6, mat_idx=MAT_OBJETO)

    # Objeto.D: Paño de secar cayendo blando desde la mano enguantada.
    pd = j["dedos_d"]
    c.anadir_loft([
        {"centro": pd, "rx": 0.040, "ry": 0.034, "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.03, -0.02, -0.19)), "rx": 0.092, "ry": 0.044, "rot": (0.12, -0.15, 0.0), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=8, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienLavaTazas.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
