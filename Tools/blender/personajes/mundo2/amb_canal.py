"""
Estibador mirando el canal (AmbCanal.fbx) — Mundo 2 (idPersona: amb-canal).
Referencia principal: «Staring at the woods» (ig-staring-at-the-woods.png) y «Paisaje y cuerpo»
(ig-paisaje-cuerpo.png): figura alta de hombros blandos y capucha puntiaguda caída atrás.
El gran aro hueco de cuerda va girado 48° e inclinado para conservar el hueco interior tanto en 3/4
como en el perfil a 82°. Estatura ~1,91 m.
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
    "z_cadera": 0.94,
    "z_columna": 1.14,
    "z_pecho": 1.35,
    "z_hombro": 1.49,
    "z_cuello": 1.59,
    "z_cabeza": 1.70,
    "z_coronilla": 1.92,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.49,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.205,
    "largo_brazo": 0.33,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.16,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.81))
    radios_cab = (0.114, 0.126, 0.136)
    arm, j = crear_armadura_mundo2("AmbCanal", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbCanal_Malla")

    # Pantalón impermeable alto y botas de canal.
    c.anadir_pierna_canonica(j, "D", 0.086, 0.072, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.068, altura_bota=0.17)
    c.anadir_pierna_canonica(j, "I", 0.086, 0.072, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.068, altura_bota=0.17)

    # Chubasquero corto de muelle con hombros en curva suave descendente (cero caja a 90°).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.85), "rx": 0.232, "ry": 0.172, "rot": (0.06, -0.10, 0.0), "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 1.12), "rx": 0.208, "ry": 0.156, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.208, "ry": 0.152, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.48), "rx": 0.148, "ry": 0.122, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.59), "rx": 0.088, "ry": 0.082, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=81)

    # Capucha puntiaguda larga descansando atrás sobre la espalda (+Y).
    c.anadir_loft([
        {"centro": (0.0, 0.10, 1.50), "rx": 0.17, "ry": 0.11, "rot": (0.55, 0.0, 0.0), "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, 0.32, 1.32), "rx": 0.10, "ry": 0.062, "rot": (0.55, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
        {"centro": (0.0, 0.43, 1.20), "rx": 0.032, "ry": 0.026, "rot": (0.55, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=8, mat_idx=MAT_SECUNDARIA, ruido=0.004, semilla=82)

    # Cuello + cabeza estilizada + pelo corto pegado atrás + trazo largo.
    c.anadir_tubo(
        [(0.0, -0.01, 1.56), (0.0, -0.02, 1.70)],
        [0.056, 0.050], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, 0.03, 1.85), (0.110, 0.118, 0.095), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="largo", escala=1.04)

    # Brazos en manga impermeable y manos fuertes de amarre.
    c.anadir_brazo_canonico(j, "D", 0.062, 0.050, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.65)
    c.anadir_brazo_canonico(j, "I", 0.062, 0.050, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.72)

    # Objeto.I: Gran aro hueco de cabo orientado a -22° para abrir el hueco un 88 % tanto en 3/4 como en perfil a 82°!
    pi = j["dedos_i"]
    centro_aro = pi + Vector((0.06, -0.06, -0.27))
    pts_aro = []
    n_aro = 18
    ang_plano = math.radians(-22.0)
    cp, sp = math.cos(ang_plano), math.sin(ang_plano)
    for k in range(n_aro + 1):
        ang = (2.0 * math.pi * k) / n_aro
        ca, sa = math.cos(ang), math.sin(ang)
        pts_aro.append(centro_aro + Vector((ca * 0.25 * cp, ca * 0.25 * sp, sa * 0.26)))
    c.anadir_tubo(
        pts_aro, [0.044] * len(pts_aro), [[("Objeto.I", 1.0)]] * len(pts_aro),
        segmentos=6, mat_idx=MAT_OBJETO, cerrar_inicio=False, cerrar_fin=False,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "AmbCanal.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
