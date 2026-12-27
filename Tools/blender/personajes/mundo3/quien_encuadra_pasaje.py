"""
Quien encuadra el pasaje (QuienEncuadraPasaje.fbx) — Mundo 3 (idPersona: quien-encuadra-pasaje).
Referencia principal: «Girasol» (ig-girasol.png) y «Baile» (ig-baile.png):
gabardina corta abierta asimétrica de cuello alto, gran bufanda larga al viento hacia atrás y al
costado, flequillo despeinado en mechones angulosos y MARCO VISOR RECTANGULAR HUECO girado 48°
para conservar la ventana rectangular abierta tanto en 3/4 como en perfil a 82°. Estatura ~1,75 m.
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
    "z_cadera": 0.82,
    "z_columna": 1.01,
    "z_pecho": 1.21,
    "z_hombro": 1.36,
    "z_cuello": 1.44,
    "z_cabeza": 1.54,
    "z_coronilla": 1.76,
    "ancho_cadera": 0.122,
    "z_rodilla": 0.43,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.200,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.65))
    radios_cab = (0.110, 0.122, 0.130)
    arm, j = crear_armadura_mundo3("QuienEncuadraPasaje", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienEncuadraPasaje_Malla")

    # Pantalón recto y botines de calle.
    c.anadir_pierna_canonica(j, "D", 0.082, 0.068, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.082, 0.068, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.14)

    # Gabardina corta abierta asimétrica con hombros caídos suaves y cuello alzado.
    c.anadir_loft([
        {"centro": (0.01, 0.05, 0.64), "rx": 0.270, "ry": 0.210, "rot": (0.16, -0.22, 0.0), "pesos": [("Faldilla", 0.8), ("Cadera", 0.2)]},
        {"centro": (0.0, 0.01, 0.92), "rx": 0.200, "ry": 0.150, "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        {"centro": (0.0, -0.01, 1.20), "rx": 0.206, "ry": 0.148, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 1.35), "rx": 0.154, "ry": 0.130, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, 0.01, 1.44), "rx": 0.125, "ry": 0.118, "pesos": [("Pecho", 0.5), ("Cuello", 0.5)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=181)

    # Gran bufanda ondulante volando hacia atrás y al costado (+X/+Y) visible en 3/4 y perfil.
    c.anadir_tubo([
        (0.08, 0.06, 1.42), (0.20, 0.22, 1.34), (0.30, 0.38, 1.18), (0.36, 0.48, 0.98),
    ], [0.060, 0.058, 0.054, 0.046], [[("Pecho", 0.7), ("Columna", 0.3)]] * 4, segmentos=6, mat_idx=MAT_SECUNDARIA, aplastamiento=0.38)

    # Cuello + cabeza + flequillo despeinado en mechones angulosos + trazo anguloso.
    c.anadir_tubo(
        [(0.0, -0.01, 1.42), (0.0, -0.02, 1.54)],
        [0.050, 0.045], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, 0.025, 1.69), (0.110, 0.118, 0.095), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide((-0.05, -0.06, 1.75), (0.095, 0.115, 0.064), rot=(0.28, -0.35, 0.22), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide((0.06, 0.05, 1.73), (0.085, 0.105, 0.068), rot=(-0.32, 0.25, -0.20), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="anguloso", escala=1.02)

    # Brazos en manga larga y manos encuadrando.
    c.anadir_brazo_canonico(j, "D", 0.058, 0.046, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.046, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.68)

    # Objeto.D: Marco visor rectangular hueco orientado a -18° (hueco abierto >87 % en 3/4 Y perfil a 82°!).
    pd = j["dedos_d"]
    centro_v = pd + Vector((0.08, -0.08, 0.20))
    w_v, h_v = 0.24, 0.18
    ang_v = math.radians(-18.0)
    cv, sv = math.cos(ang_v), math.sin(ang_v)
    esquinas = [
        centro_v + Vector((-w_v * cv, -w_v * sv, -h_v)),
        centro_v + Vector(( w_v * cv,  w_v * sv, -h_v)),
        centro_v + Vector(( w_v * cv,  w_v * sv,  h_v)),
        centro_v + Vector((-w_v * cv, -w_v * sv,  h_v)),
    ]
    c.anadir_tubo([pd, centro_v + Vector((0.0, 0.0, -h_v))], [0.022, 0.022], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    for k in range(4):
        c.anadir_tubo([esquinas[k], esquinas[(k + 1) % 4]], [0.030, 0.030], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienEncuadraPasaje.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
