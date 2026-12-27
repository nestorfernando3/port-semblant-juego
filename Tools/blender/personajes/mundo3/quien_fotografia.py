"""
Quien fotografía (QuienFotografia.fbx) — Mundo 3: El Pasaje (idPersona: quien-fotografia).
Referencia principal: «Luna y paraguas» (ig-luna-y-paraguas.png) y «Muerte y mano» (ig-muerte-y-mano.png):
cabeza y cuello despejados, paño negro de enfoque echado atrás sobre el hombro izquierdo,
GRAN LUPA DE ENFOQUE HUECA girada 48° con aro grueso bien visible al frente (3/4, perfil y 15 m!)
y pera disparadora gruesa con bucle de cable colgando en el lado contrario, lejos del cuello.
Estatura ~1,72 m.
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
    "z_cadera": 0.78,
    "z_columna": 0.97,
    "z_pecho": 1.17,
    "z_hombro": 1.32,
    "z_cuello": 1.40,
    "z_cabeza": 1.52,
    "z_coronilla": 1.74,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.42,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.204,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.04, 1.63))
    radios_cab = (0.112, 0.124, 0.130)
    arm, j = crear_armadura_mundo3("QuienFotografia", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienFotografia_Malla")

    # Pantalón recto y botines de estudio.
    c.anadir_pierna_canonica(j, "D", 0.090, 0.076, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.064, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.076, 0.058, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.064, altura_bota=0.12)

    # Chaleco de fotógrafo sobre camisa de manga larga con hombros caídos.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.72), "rx": 0.210, "ry": 0.160, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.98), "rx": 0.198, "ry": 0.150, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.22), "rx": 0.212, "ry": 0.156, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.148, "ry": 0.120, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, -0.01, 1.41), "rx": 0.086, "ry": 0.080, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=131)

    # Paño negro de enfoque echado sobre el hombro izquierdo (+X) volando limpio atrás (+Y).
    c.anadir_loft([
        {"centro": (0.18, 0.42, 0.84), "rx": 0.20, "ry": 0.07, "rot": (0.58, -0.18, 0.10), "pliegues": (4, 0.12, 0.5), "pesos": [("Pecho", 0.6), ("Columna", 0.4)]},
        {"centro": (0.16, 0.26, 1.12), "rx": 0.18, "ry": 0.09, "rot": (0.38, -0.14, 0.08), "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.13, 0.08, 1.35), "rx": 0.14, "ry": 0.13, "rot": (0.10, -0.10, 0.0), "pesos": [("Pecho", 0.9), ("Hombro.I", 0.1)]},
    ], segmentos=10, mat_idx=MAT_OSCURO, cerrar_abajo=False)

    # Cuello despejado + cabeza + pelo corto suave + trazo arco.
    c.anadir_tubo(
        [(0.0, -0.01, 1.37), (0.0, -0.03, 1.52)],
        [0.054, 0.048], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, 0.028, 1.67), (0.112, 0.120, 0.096), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="arco", escala=1.03)

    # Brazos en manga larga y manos precisas de enfoque.
    c.anadir_brazo_canonico(j, "D", 0.062, 0.048, 0.035, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.062, 0.048, 0.035, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.62)

    # Objeto.D: Pera disparadora GRANDE y redonda + bucle ancho de cable colgando (separado del cuerpo!).
    pd = j["dedos_d"]
    c.anadir_ovoide(pd + Vector((-0.07, -0.06, 0.04)), (0.072, 0.072, 0.096), pesos=[("Objeto.D", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OBJETO)
    c.anadir_tubo([
        pd + Vector((-0.07, -0.06, -0.04)),
        pd + Vector((-0.18, -0.10, -0.28)),
        pd + Vector((-0.04, -0.08, -0.46)),
        pd + Vector((0.08, -0.05, -0.28)),
    ], [0.022, 0.020, 0.020, 0.017], [[("Objeto.D", 1.0)]] * 4, segmentos=5, mat_idx=MAT_OSCURO)

    # Objeto.I: GRAN LUPA DE ENFOQUE HUECA orientada a -20° (con grav_i=0.88 queda vertical y abierta
    # >85 % en 3/4, perfil a 82° Y a 15 m, completamente separada del cuello!).
    pi = j["dedos_i"]
    centro_l = pi + Vector((0.12, -0.10, 0.16))
    c.anadir_tubo([pi, centro_l + Vector((-0.06, 0.04, -0.11))], [0.022, 0.022], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    pts_l = []
    ang_l = math.radians(-20.0)
    cl, sl = math.cos(ang_l), math.sin(ang_l)
    for k in range(17):
        ang = (2.0 * math.pi * k) / 16
        ca, sa = math.cos(ang), math.sin(ang)
        pts_l.append(centro_l + Vector((ca * 0.145 * cl, ca * 0.145 * sl, sa * 0.145)))
    c.anadir_tubo(
        pts_l, [0.032] * len(pts_l), [[("Objeto.I", 1.0)]] * len(pts_l),
        segmentos=6, mat_idx=MAT_OBJETO, cerrar_inicio=False, cerrar_fin=False,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienFotografia.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
