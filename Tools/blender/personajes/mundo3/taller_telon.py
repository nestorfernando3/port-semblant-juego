"""
Quien pintó el telón (TallerTelon.fbx) — Mundo 3: El Pasaje (idPersona: taller-telon).
Referencia principal: «Baile» (ig-baile.png) e «Is it gone» (ig-is-it-gone.png):
pintor escenógrafo muy alto en pantalón ancho de taller y chaqueta corta abierta (cero pañuelo,
cero falda ni postal folclórica). Brocha escenográfica ancha en mano derecha y PALETA MACIZA
ESCOTADA DE PINTOR apoyada junto al antebrazo izquierdo (cero cruce con el aro de cuerda de M2-7).
Estatura ~1,98 m.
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
    "z_cadera": 0.94,
    "z_columna": 1.15,
    "z_pecho": 1.37,
    "z_hombro": 1.52,
    "z_cuello": 1.61,
    "z_cabeza": 1.73,
    "z_coronilla": 1.98,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.49,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.222,
    "largo_brazo": 0.35,
    "largo_antebrazo": 0.32,
    "largo_mano": 0.18,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.85))
    radios_cab = (0.114, 0.130, 0.140)
    arm, j = crear_armadura_mundo3("TallerTelon", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("TallerTelon_Malla")

    # Pantalones muy anchos de taller escenográfico (dos piernas limpias y largas).
    c.anadir_pierna_canonica(j, "D", 0.118, 0.112, 0.095, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.070, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.118, 0.112, 0.095, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.070, altura_bota=0.12)

    # Chaqueta corta abierta de taller con hombros caídos blandos.
    c.anadir_loft([
        {"centro": (0.0, 0.02, 0.86), "rx": 0.240, "ry": 0.190, "rot": (0.08, -0.10, 0.0), "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 1.16), "rx": 0.226, "ry": 0.170, "pesos": [("Columna", 0.5), ("Pecho", 0.5)]},
        {"centro": (0.0, -0.01, 1.40), "rx": 0.226, "ry": 0.164, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.53), "rx": 0.150, "ry": 0.125, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, -0.01, 1.61), "rx": 0.088, "ry": 0.082, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=121)

    # Cuello largo de pintor + frente despejada + melena corta echada atrás en la nuca + trazo largo.
    c.anadir_tubo(
        [(0.0, -0.01, 1.56), (0.0, -0.02, 1.73)],
        [0.056, 0.050], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, 0.068, 1.81), (0.098, 0.094, 0.092), rot=(-0.25, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="largo", escala=1.08)

    # Brazos largos en manga corta remangada y manos grandes de pintor.
    c.anadir_brazo_canonico(j, "D", 0.068, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.44, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.068, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.40, curva_mano=0.58)

    # Objeto.D: Brocha escenográfica ancha en diagonal.
    pd = j["dedos_d"]
    eje = (j["dir_d"] * 0.90 + Vector((0.0, -0.40, 0.10))).normalized()
    p0 = pd - eje * 0.18
    p1 = pd + eje * 0.44
    c.anadir_tubo([p0, pd, p1], [0.020, 0.021, 0.018], [[("Objeto.D", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": p1, "rx": 0.028, "ry": 0.024, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
        {"centro": p1 + eje * 0.08, "rx": 0.128, "ry": 0.032, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
        {"centro": p1 + eje * 0.24, "rx": 0.148, "ry": 0.024, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=8, mat_idx=MAT_OBJETO)

    # Objeto.I: PALETA MACIZA ESCOTADA DE PINTOR (forma en riñón sólida con pequeña muesca y dos botes/trapo,
    # recogida cerca del antebrazo para cero cruce con el aro de cuerda de M2-7!).
    pi = j["dedos_i"] + Vector((0.03, -0.05, 0.05))
    def forma_paleta(ang, rx, ry):
        # Contorno en riñón con muesca marcada en un costado.
        muesca = 0.56 if (-0.45 < math.sin(ang) < 0.35 and math.cos(ang) < -0.35) else 1.0
        return math.cos(ang) * rx * muesca, math.sin(ang) * ry * (1.0 + 0.14 * math.sin(ang * 2.0))

    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.026)), "rx": 0.24, "ry": 0.18, "rot": (0.72, 0.35, -0.45), "forma": forma_paleta, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0,  0.026)), "rx": 0.24, "ry": 0.18, "rot": (0.72, 0.35, -0.45), "forma": forma_paleta, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OBJETO)
    # Dos pinceles cortos sobresaliendo en abanico desde la paleta (inconfundible taller de pintura!).
    c.anadir_tubo([pi + Vector((0.02, -0.02, 0.02)), pi + Vector((0.18, -0.10, 0.20))], [0.015, 0.010], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo([pi + Vector((0.04, -0.02, 0.00)), pi + Vector((0.24, -0.08, 0.09))], [0.015, 0.010], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "TallerTelon.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
