"""
Quien usa el banco (QuienUsaBanco.fbx, idPersona: quien-usa-banco).
Mundo 4 · Umbral (la placa pequeña y el banco El Mirador).
Dibujos: Is it gone (espalda suave inclinada) y Luna y paraguas (objeto vertical que define la silueta).
Estatura ~1,48 m: persona mayor menuda y ligeramente encorvada, chaqueta holgada de punto largo,
cabello corto abultado en corona despeinada y bastón curvo de madera.
"""

import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m4 import (
    ConstructorMalla, limpiar_escena, crear_armadura_m4, vincular_armadura,
    exportar_personaje_m4, anadir_cuello_estandar, anadir_cabeza_estandar,
    anadir_brazo_organico,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.68,
    "z_columna": 0.85,
    "z_pecho": 1.02,
    "z_hombro": 1.17,
    "z_cuello": 1.22,
    "z_cabeza": 1.30,
    "z_coronilla": 1.48,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.38,
    "z_tobillo": 0.08,
    "ancho_hombro": 0.205,
    "largo_brazo": 0.25,
    "largo_antebrazo": 0.23,
    "largo_mano": 0.14,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    # Cabeza ligeramente adelantada y hombros encorvados de persona mayor (visible incluso en reposo).
    centro_cab = Vector((0.0, -0.07, 1.37))
    radios_cab = (0.094, 0.104, 0.106)
    arm, j = crear_armadura_m4("QuienUsaBanco", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienUsaBanco_Malla")

    # Pantalón suelto cómodo y zapatos bajos de paseo.
    c.anadir_pierna_canonica(j, "D", 0.094, 0.080, 0.062, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.062, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.094, 0.080, 0.062, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.062, altura_bota=0.10)

    # Rebeca / chaqueta larga de punto holgada con espalda suavemente encorvada y hombros muy caídos.
    c.anadir_loft([
        {"centro": (0.0, 0.03, 0.46), "rx": 0.255, "ry": 0.215, "rot": (0.10, -0.10, 0.0), "pliegues": (5, 0.05, 0.4),
         "pesos": [("Faldilla", 0.72), ("Cadera", 0.28)]},
        {"centro": (0.0, 0.02, 0.72), "rx": 0.240, "ry": 0.205, "pesos": [("Cadera", 0.65), ("Columna", 0.35)]},
        {"centro": (0.0, 0.04, 0.98), "rx": 0.232, "ry": 0.210, "rot": (0.12, 0.0, 0.0), "pesos": [("Columna", 0.45), ("Pecho", 0.55)]},
        {"centro": (0.0, 0.01, 1.15), "rx": 0.200, "ry": 0.185, "rot": (0.18, 0.0, 0.0), "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.03, 1.24), "rx": 0.125, "ry": 0.120, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.008, semilla=408)

    # Cuello levemente adelantado + cabeza + cabello corto abultado en aureola de persona mayor.
    anadir_cuello_estandar(c, 1.21, 1.30, 0.050, 0.046, y_base=-0.03, y_top=-0.06)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=0.98)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.03, 0.04)), (0.114, 0.118, 0.104), rot=(-0.10, 0.06, 0.0), pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=7, mat_idx=MAT_SECUNDARIA, ruido=0.010, semilla=48)

    # Brazos con mangas de punto amplias, hombros caídos y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.066, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.72)
    anadir_brazo_organico(c, j, "I", 0.066, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.30)

    # Objeto.D: BASTÓN GRUESO DE MADERA CON CAYADO EN J anclado en la palma (punta siempre >= 0 en todas las poses).
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    pts_b = [
        o + Vector((0.088, 0.01, -0.055)),
        o + Vector((0.082, 0.01, 0.022)),
        o + Vector((0.036, 0.00, 0.052)),
        o + Vector((-0.006, 0.00, 0.022)),
        o + Vector((-0.016, -0.01, -0.06)),
        o + Vector((-0.026, -0.03, -0.28)),
        o + Vector((-0.034, -0.04, -0.50)),
    ]
    c.anadir_tubo(pts_b, [0.023, 0.026, 0.028, 0.028, 0.026, 0.024, 0.021], [po] * len(pts_b), segmentos=7, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienUsaBanco")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
