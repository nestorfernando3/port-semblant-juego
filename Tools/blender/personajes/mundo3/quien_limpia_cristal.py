"""
Quien limpia el cristal (QuienLimpiaCristal.fbx) — Mundo 3: El Pasaje (idPersona: quien-limpia-cristal).
Referencia principal: «Baile» (ig-baile.png) y «Paisaje y cuerpo» (ig-paisaje-cuerpo.png):
silueta esbelta de zancada abierta, coleta larga arqueada claramente hacia el costado opuesto (+X)
para verse en 3/4 y perfil, rasqueta limpiacristales con cabezal en T girado 45° para recortar la T
tanto en frente/3/4 como en perfil y a 15 m, y pulverizador con boquilla en la mano izquierda.
Estatura ~1,84 m.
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
    "z_cadera": 0.90,
    "z_columna": 1.10,
    "z_pecho": 1.30,
    "z_hombro": 1.44,
    "z_cuello": 1.53,
    "z_cabeza": 1.63,
    "z_coronilla": 1.85,
    "ancho_cadera": 0.122,
    "z_rodilla": 0.47,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.190,
    "largo_brazo": 0.32,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
    "con_pelo": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.74))
    radios_cab = (0.108, 0.120, 0.128)
    arm, j = crear_armadura_mundo3("QuienLimpiaCristal", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienLimpiaCristal_Malla")

    # Pantalón ligero de faena y calzado flexible.
    c.anadir_pierna_canonica(j, "D", 0.086, 0.070, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.086, 0.070, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)

    # Blusa entallada con hombros blandos y paño de cintura.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.86), "rx": 0.195, "ry": 0.150, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.08), "rx": 0.145, "ry": 0.118, "pesos": [("Columna", 0.8), ("Cadera", 0.2)]},
        {"centro": (0.0, -0.01, 1.30), "rx": 0.188, "ry": 0.138, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.43), "rx": 0.138, "ry": 0.108, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.52), "rx": 0.080, "ry": 0.074, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, ruido=0.004, semilla=141)

    # Cuello fino + cabeza + coleta larga y arqueada saliendo limpia hacia el costado izquierdo (+X)!
    c.anadir_tubo(
        [(0.0, -0.01, 1.48), (0.0, -0.02, 1.63)],
        [0.050, 0.045], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, 0.02, 1.78), (0.108, 0.116, 0.092), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_tubo([
        (0.05, 0.06, 1.79), (0.24, 0.12, 1.82), (0.40, 0.12, 1.64), (0.42, 0.08, 1.38), (0.36, 0.05, 1.18),
    ], [0.048, 0.060, 0.050, 0.036, 0.016], [[("Pelo", 1.0)]] * 5, segmentos=7, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="anguloso", escala=1.00)

    # Brazos ágiles en manga corta y manos firmes.
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.28, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.28, curva_mano=0.65)

    # Objeto.D: Rasqueta limpiacristales en T con cabezal transversal rotado 45° (legible en 3/4, perfil Y 15 m!).
    pd = j["dedos_d"]
    eje = (j["dir_d"] * 0.90 + Vector((0.0, -0.38, 0.12))).normalized()
    p0 = pd - eje * 0.14
    p1 = pd + eje * 0.36
    c.anadir_tubo([p0, p1], [0.022, 0.020], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    # Vector perpendicular mixto (45° entre el plano vertical y el horizontal) para abrir la T desde cualquier ángulo!
    perp_a = eje.cross(Vector((0.0, -1.0, 0.0))).normalized()
    perp_b = eje.cross(perp_a).normalized()
    barra = (perp_a * 0.72 + perp_b * 0.70).normalized()
    c.anadir_tubo(
        [p1 - barra * 0.30, p1 + barra * 0.30], [0.034, 0.034],
        [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.45,
    )

    # Objeto.I: Frasco pulverizador con gatillo y boquilla sobresaliendo limpio.
    pi = j["dedos_i"] + Vector((0.04, -0.02, -0.04))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.14)), "rx": 0.070, "ry": 0.070, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.04)), "rx": 0.056, "ry": 0.056, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.12)), "rx": 0.026, "ry": 0.026, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=8, mat_idx=MAT_OBJETO)
    c.anadir_tubo([pi + Vector((0.0, 0.0, 0.13)), pi + Vector((0.12, -0.06, 0.14))], [0.022, 0.016], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienLimpiaCristal.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
