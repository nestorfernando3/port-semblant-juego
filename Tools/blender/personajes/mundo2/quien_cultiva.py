"""
Quien lo cultivó (QuienCultiva.fbx) — Mundo 2: Almacenes del muelle (idPersona: quien-cultiva).
Referencia principal: «Paisaje y cuerpo» (ig-paisaje-cuerpo.png, hombros blandos y contorno fluido)
y «Muerte y mano» (ig-muerte-y-mano.png, manos grandes de labor). Estatura ~1,62 m.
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
    "z_hombro": 1.22,
    "z_cuello": 1.30,
    "z_cabeza": 1.40,
    "z_coronilla": 1.63,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.39,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.180,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.15,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.51))
    radios_cab = (0.112, 0.124, 0.132)
    arm, j = crear_armadura_mundo2("QuienCultiva", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCultiva_Malla")

    # Pantalón de faena remangado y botas bajas de tierra.
    c.anadir_pierna_canonica(j, "D", 0.090, 0.074, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.074, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.14)

    # Blusa amplia de trabajo con hombros caídos orgánicos y bajo sesgado.
    def forma_blusa(ang, rx, ry):
        onda = 1.0 + math.sin(ang * 5.0 + 0.4) * 0.05 + math.cos(ang * 3.0) * 0.04
        return math.cos(ang) * rx * onda, math.sin(ang) * ry * onda

    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.59), "rx": 0.232, "ry": 0.172, "rot": (0.06, 0.10, 0.0), "forma": forma_blusa,
         "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 0.86), "rx": 0.188, "ry": 0.148, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.10), "rx": 0.194, "ry": 0.146, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.22), "rx": 0.150, "ry": 0.120, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.30), "rx": 0.086, "ry": 0.080, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=21)

    # Cuello de camisa abierto y faja cruzada de sujeción de la cesta.
    c.anadir_tubo(
        [(-0.08, -0.10, 1.27), (0.0, -0.13, 1.21), (0.08, -0.10, 1.27)],
        [0.020, 0.024, 0.020], [[("Pecho", 0.8), ("Cuello", 0.2)]] * 3, segmentos=5, mat_idx=MAT_SECUNDARIA,
    )
    c.anadir_tubo(
        [(0.16, -0.12, 0.90), (0.0, -0.16, 0.86), (-0.18, -0.11, 0.83), (-0.23, 0.05, 0.81), (0.0, 0.15, 0.86), (0.16, -0.12, 0.90)],
        [0.022] * 6, [[("Cadera", 0.7), ("Columna", 0.3)]] * 6, segmentos=5, mat_idx=MAT_OSCURO,
    )

    # Cesta profunda de recolección atada al costado derecho (-X) con borde trenzado.
    c.anadir_loft([
        {"centro": (-0.25, 0.10, 0.56), "rx": 0.104, "ry": 0.114, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.28, 0.09, 0.68), "rx": 0.136, "ry": 0.142, "rot": (0.14, -0.22, 0.0), "pliegues": (6, 0.04, 0.3), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.29, 0.08, 0.80), "rx": 0.156, "ry": 0.160, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.30, 0.08, 0.85), "rx": 0.172, "ry": 0.176, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO, cerrar_arriba=False, ruido=0.004, semilla=22)

    # Cuello + cabeza escultórica + cabello corto natural + trazo único de tinta ceja-nariz.
    c.anadir_tubo(
        [(0.0, -0.01, 1.28), (0.0, -0.02, 1.41)],
        [0.054, 0.048], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    def def_cab(lx, ly, lz, th, ph):
        f = 0.90 if lz < -0.02 else 1.03
        return lx * f, ly, lz
    c.anadir_ovoide(centro_cab, radios_cab, rot=(0.03, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO, deformar=def_cab)
    c.anadir_ovoide((0.0, 0.042, 1.552), (0.118, 0.122, 0.106), rot=(-0.20, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO, ruido=0.005, semilla=23)
    c.anadir_rostro_trazo(centro_cab, radios_cab, rot_cabeza=(0.03, 0.0, 0.0), estilo="arco", escala=1.02)

    # Brazos con mangas remangadas y manos grandes expresivas de labranza.
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.45, curva_mano=0.30)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.60)

    # Objeto.I: Zaranda honda de café (aro de madera y malla honda) venteada en aire limpio.
    pi = j["dedos_i"] + Vector((0.08, -0.06, -0.14))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.08)), "rx": 0.18, "ry": 0.22, "rot": (0.55, 0.38, 0.25), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.02)), "rx": 0.23, "ry": 0.26, "rot": (0.55, 0.38, 0.25), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.05)), "rx": 0.245, "ry": 0.275, "rot": (0.55, 0.38, 0.25), "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OBJETO, ruido=0.004, semilla=24)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienCultiva.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
