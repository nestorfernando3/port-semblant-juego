"""
Vecino del balcón (HabitanteVecino.fbx, idPersona: habitante-vecino).
Mundo 5 · Signo clave (acompañante en el balcón de la Casa de la Postal).
Dibujos: Is it gone (hombros caídos, mirada atenta hacia abajo) y Muerte y mano.
Estatura ~1,62 m: hombre mayor menudo en jersey grueso de punto de cuello redondo,
cabello corto abultado a los lados con coronilla despejada y taza grande de cerámica en la mano derecha.
"""

import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m5 import (
    ConstructorMalla, limpiar_escena, crear_armadura_m5, vincular_armadura,
    exportar_personaje_m5, anadir_cuello_estandar, anadir_cabeza_estandar,
    anadir_brazo_organico,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.76,
    "z_columna": 0.94,
    "z_pecho": 1.12,
    "z_hombro": 1.28,
    "z_cuello": 1.34,
    "z_cabeza": 1.42,
    "z_coronilla": 1.62,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.41,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.228,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.51))
    radios_cab = (0.098, 0.108, 0.112)
    arm, j = crear_armadura_m5("HabitanteVecino", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("HabitanteVecino_Malla")

    # Pantalón recto doméstico y zapatillas cerradas de casa.
    c.anadir_pierna_canonica(j, "D", 0.092, 0.078, 0.064, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.064, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.092, 0.078, 0.064, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.064, altura_bota=0.10)

    # Cárdigan grueso de punto de persona mayor con hombros muy caídos y espalda blanda (Is it gone).
    c.anadir_loft([
        {"centro": (0.0, -0.02, 0.66), "rx": 0.248, "ry": 0.208, "rot": (0.05, 0.06, 0.0), "pliegues": (6, 0.040, 0.2),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.03, 0.94), "rx": 0.262, "ry": 0.222, "pesos": [("Columna", 0.68), ("Pecho", 0.32)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.238, "ry": 0.198, "rot": (0.10, 0.0, 0.0), "pesos": [("Columna", 0.25), ("Pecho", 0.75)]},
        {"centro": (0.0, -0.01, 1.29), "rx": 0.195, "ry": 0.160, "rot": (0.14, 0.0, 0.0), "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.02, 1.37), "rx": 0.124, "ry": 0.116, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.008, semilla=503)

    # Cuello + cabeza de hombre mayor con coronilla despejada y dos mechones alborotados en las sienes (silueta muy tierna!).
    anadir_cuello_estandar(c, 1.33, 1.43, 0.056, 0.052)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.04)
    # Corona baja de pelo alrededor de nuca y orejas, dejando la parte superior lisa.
    c.anadir_ovoide(centro_cab + Vector((-0.095, 0.01, 0.00)), (0.042, 0.068, 0.056), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_SECUNDARIA, ruido=0.008, semilla=53)
    c.anadir_ovoide(centro_cab + Vector((0.095, 0.01, 0.00)), (0.042, 0.068, 0.056), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_SECUNDARIA, ruido=0.008, semilla=54)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.085, -0.01)), (0.095, 0.048, 0.062), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_SECUNDARIA, ruido=0.008, semilla=55)

    # Brazos en manga gruesa de punto con hombros caídos y manos cálidas orgánicas.
    anadir_brazo_organico(c, j, "D", 0.070, 0.056, 0.040, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.72)
    anadir_brazo_organico(c, j, "I", 0.070, 0.056, 0.040, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.30)

    # Objeto.D: TAZA GRANDE DE CERÁMICA (1.7x mayor) CON PLATILLO ANCHO Y GRAN ASA EN C ABIERTA (legible a 15 m!).
    po = [("Objeto.D", 1.0)]
    o = j["dedos_d"] + Vector((-0.05, -0.03, 0.05))
    # Platillo ancho debajo.
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.115)), "rx": 0.125, "ry": 0.125, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, -0.095)), "rx": 0.148, "ry": 0.148, "pesos": po},
    ], segmentos=12, mat_idx=MAT_OSCURO)
    # Vaso de la taza ancho y alto.
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.095)), "rx": 0.088, "ry": 0.088, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.095)), "rx": 0.104, "ry": 0.104, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.112)), "rx": 0.110, "ry": 0.110, "pesos": po},
    ], segmentos=10, mat_idx=MAT_OBJETO, cerrar_arriba=False)
    # Gran asa en C dejando hueco de aire claro.
    c.anadir_tubo(
        [o + Vector((-0.095, 0.0, 0.068)), o + Vector((-0.185, 0.0, 0.038)), o + Vector((-0.180, 0.0, -0.052)), o + Vector((-0.088, 0.0, -0.072))],
        [0.017] * 4, [po] * 4, segmentos=6, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "HabitanteVecino")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
