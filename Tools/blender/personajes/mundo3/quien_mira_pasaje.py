"""
Paseante del pasaje (QuienMiraPasaje.fbx) — Mundo 3: El Pasaje (idPersona: quien-mira-pasaje).
Referencia principal: «Luna y paraguas» (ig-luna-y-paraguas.png) y «Staring at the woods»
(ig-staring-at-the-woods.png): sombrero cloche blando de fieltro (sin visera del Mercado),
capa urbana corta asimétrica abierta para los brazos, catálogo abierto en V con mayor cuerpo
escultórico (visible en 3/4 y perfil) y bolso rígido redondeado con gran asa en la otra mano.
Estatura ~1,63 m.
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
    "z_cadera": 0.74,
    "z_columna": 0.92,
    "z_pecho": 1.11,
    "z_hombro": 1.25,
    "z_cuello": 1.33,
    "z_cabeza": 1.43,
    "z_coronilla": 1.65,
    "ancho_cadera": 0.142,
    "z_rodilla": 0.39,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.208,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.14,
    "con_objeto_d": True,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.54))
    radios_cab = (0.114, 0.124, 0.128)
    arm, j = crear_armadura_mundo3("QuienMiraPasaje", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienMiraPasaje_Malla")

    # Pantalón holgado y calzado urbano cómodo.
    c.anadir_pierna_canonica(j, "D", 0.096, 0.084, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.096, 0.084, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.12)

    # Capa urbana corta asimétrica abierta hacia el costado derecho con caída blanda.
    c.anadir_loft([
        {"centro": (0.06, 0.04, 0.74), "rx": 0.300, "ry": 0.220, "rot": (0.10, -0.32, 0.0), "pesos": [("Faldilla", 0.6), ("Cadera", 0.4)]},
        {"centro": (0.04, 0.02, 0.98), "rx": 0.258, "ry": 0.190, "rot": (0.05, -0.18, 0.0), "pesos": [("Columna", 0.6), ("Pecho", 0.4)]},
        {"centro": (0.01, -0.01, 1.20), "rx": 0.214, "ry": 0.156, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.00, -0.01, 1.33), "rx": 0.130, "ry": 0.112, "pesos": [("Pecho", 0.5), ("Cuello", 0.5)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=191)

    # Cuello + cabeza + sombrero cloche redondo de fieltro (sin visera) + trazo arco.
    c.anadir_tubo(
        [(0.0, -0.01, 1.30), (0.0, -0.02, 1.43)],
        [0.054, 0.048], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_loft([
        {"centro": (0.0, -0.02, 1.56), "rx": 0.144, "ry": 0.150, "rot": (-0.10, 0.08, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.0, -0.02, 1.63), "rx": 0.132, "ry": 0.138, "rot": (-0.10, 0.08, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.0, -0.01, 1.69), "rx": 0.076, "ry": 0.082, "rot": (-0.10, 0.08, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="arco", escala=1.00)

    # Brazos libres saliendo de la capa.
    c.anadir_brazo_canonico(j, "D", 0.058, 0.046, 0.035, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.26, curva_mano=0.45)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.046, 0.035, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.68)

    # Objeto.D: Catálogo/guía abierto en V con lomo firme en la palma (toca siempre la mano en ambas poses).
    pd = j["dedos_d"]
    c.anadir_tubo([pd + Vector((0.0, -0.02, -0.10)), pd, pd + Vector((0.0, -0.02, 0.20))], [0.024, 0.026, 0.024], [[("Objeto.D", 1.0)]] * 3, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": pd + Vector((-0.09, -0.04, -0.10)), "rx": 0.135, "ry": 0.028, "rot": (0.28, -0.25, 0.45), "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.09, -0.04,  0.20)), "rx": 0.135, "ry": 0.028, "rot": (0.28, -0.25, 0.45), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=4, mat_idx=MAT_OBJETO)
    c.anadir_loft([
        {"centro": pd + Vector((0.08, -0.05, -0.10)), "rx": 0.135, "ry": 0.028, "rot": (0.28, 0.25, -0.35), "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((0.08, -0.05,  0.20)), "rx": 0.135, "ry": 0.028, "rot": (0.28, 0.25, -0.35), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=4, mat_idx=MAT_OBJETO)

    # Objeto.I: Bolso rígido redondeado de gran tamaño con asa arqueada ancha.
    pi = j["dedos_i"]
    c.anadir_tubo([pi + Vector((-0.07, -0.05, -0.13)), pi, pi + Vector((0.07, 0.05, -0.13))], [0.018] * 3, [[("Objeto.I", 1.0)]] * 3, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(pi + Vector((0.0, 0.0, -0.28)), (0.148, 0.128, 0.168), rot=(0.0, 0.0, 0.50), pesos=[("Objeto.I", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienMiraPasaje.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
