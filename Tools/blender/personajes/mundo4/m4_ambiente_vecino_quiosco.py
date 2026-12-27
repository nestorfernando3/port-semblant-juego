"""
Vecino del quiosco (AmbienteVecinoQuiosco.fbx, idPersona: ambiente-vecino-quiosco).
Mundo 4 · Ambiente (junto al Quiosco de Música de la Plaza Alta).
Dibujos: Baile (vaivén musical) y Luna y paraguas (sombrero urbano definiendo la cabeza).
Estatura ~1,82 m: melómano mayor de torso en V con chaqueta abierta de solapas anchas,
sombrero blando urbano de ala corta ladeado y estuche alargado de instrumento en la mano izquierda.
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
    "z_cadera": 0.88,
    "z_columna": 1.07,
    "z_pecho": 1.26,
    "z_hombro": 1.43,
    "z_cuello": 1.49,
    "z_cabeza": 1.59,
    "z_coronilla": 1.82,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.46,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.258,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.16,
    "con_objeto_i": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.69))
    radios_cab = (0.096, 0.110, 0.116)
    arm, j = crear_armadura_m4("AmbienteVecinoQuiosco", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbienteVecinoQuiosco_Malla")

    # Pantalón holgado recto y zapatos urbanos.
    c.anadir_pierna_canonica(j, "D", 0.098, 0.084, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.066, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.098, 0.084, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.066, altura_bota=0.11)

    # Chaqueta americana informal abierta con hombros suaves caídos y cintura despejada.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.72), "rx": 0.24, "ry": 0.18, "rot": (0.05, 0.10, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.00), "rx": 0.225, "ry": 0.175, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.252, "ry": 0.180, "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.42), "rx": 0.232, "ry": 0.160, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.51), "rx": 0.140, "ry": 0.120, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=417)

    # Cuello + cabeza + SOMBRERO URBANO DE ALA CORTA ONDULADA (silueta de copa con hendidura y ala en S).
    anadir_cuello_estandar(c, 1.47, 1.59, 0.054, 0.050)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.04)
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.01, -0.01, 0.062)), "rx": 0.178, "ry": 0.205, "rot": (0.14, -0.14, 0.0), "pliegues": (2, 0.06, 0.3), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.01, -0.01, 0.078)), "rx": 0.112, "ry": 0.126, "rot": (0.12, -0.12, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.02, 0.00, 0.155)), "rx": 0.095, "ry": 0.115, "rot": (0.12, -0.12, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.02, 0.00, 0.175)), "rx": 0.068, "ry": 0.096, "rot": (0.12, -0.12, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO)

    # Brazos con mangas sobrias suaves y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.070, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.070, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.76)

    # Objeto.I: ESTUCHE CURVO DE INSTRUMENTO DESPEGADO DE LA PIERNA (espacio negativo en ambos estados!).
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"]
    c_est = o + Vector((0.10, -0.02, -0.18))
    c.anadir_tubo([c_est + Vector((-0.02, -0.07, 0.08)), o, c_est + Vector((-0.02, 0.07, 0.08))], [0.014, 0.016, 0.014], [po] * 3, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo(
        [c_est + Vector((0.0, -0.32, 0.0)), c_est + Vector((0.0, -0.06, 0.0)), c_est + Vector((0.0, 0.26, 0.0))],
        [(0.095, 0.098), (0.072, 0.078), (0.048, 0.056)],
        [po] * 3, segmentos=10, mat_idx=MAT_OBJETO, referencia=Vector((1.0, 0.0, 0.0)),
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "AmbienteVecinoQuiosco")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
