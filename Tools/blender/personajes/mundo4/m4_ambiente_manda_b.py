"""
Habitante B junto al cartel estatua (AmbienteMandaB.fbx, idPersona: ambiente-manda-b).
Mundo 4 · Ambiente (junto al cartel de la estatua y el mural «la que manda»).
Dibujos: Staring at the woods (figura altísima espigada que se inclina) y Baile (brazo a la nuca).
Estatura ~1,98 m: hombre extremadamente alto y larguirucho de piernas infinitas, cazadora corta
a la cintura, cuello muy largo, copete alto hacia delante y bufanda larguísima colgando casi a la rodilla.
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
    "z_cadera": 1.06,
    "z_columna": 1.24,
    "z_pecho": 1.42,
    "z_hombro": 1.58,
    "z_cuello": 1.65,
    "z_cabeza": 1.79,
    "z_coronilla": 1.98,
    "ancho_cadera": 0.115,
    "z_rodilla": 0.56,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.210,
    "largo_brazo": 0.36,
    "largo_antebrazo": 0.34,
    "largo_mano": 0.17,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.88))
    radios_cab = (0.086, 0.102, 0.114)
    arm, j = crear_armadura_m4("AmbienteMandaB", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbienteMandaB_Malla")

    # Piernas larguísimas y muy finas (más de la mitad de la altura total!).
    c.anadir_pierna_canonica(j, "D", 0.072, 0.058, 0.048, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.058, altura_bota=0.13)
    c.anadir_pierna_canonica(j, "I", 0.072, 0.058, 0.048, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.058, altura_bota=0.13)

    # Cazadora corta cortada muy arriba en la cintura alta (acentúa lo larguirucho!).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 1.06), "rx": 0.175, "ry": 0.135, "pesos": [("Cadera", 0.80), ("Columna", 0.20)]},
        {"centro": (0.0, 0.00, 1.28), "rx": 0.195, "ry": 0.145, "pesos": [("Columna", 0.55), ("Pecho", 0.45)]},
        {"centro": (0.0, -0.01, 1.54), "rx": 0.215, "ry": 0.145, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.64), "rx": 0.125, "ry": 0.110, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=415)

    # Bufanda larguísima cayendo libre y despegada de la cadera al aire en espacio negativo.
    c.anadir_tubo(
        [
            (-0.08, -0.14, 1.60), (0.0, 0.10, 1.63), (0.10, -0.14, 1.58),
            (0.16, -0.17, 1.30), (0.24, -0.16, 0.98), (0.30, -0.12, 0.66),
        ],
        [0.040, 0.046, 0.044, 0.050, 0.056, 0.048],
        [
            [("Pecho", 0.7), ("Cuello", 0.3)], [("Pecho", 0.7), ("Cuello", 0.3)], [("Pecho", 0.9), ("Cuello", 0.1)],
            [("Columna", 0.6), ("Pecho", 0.4)], [("Cadera", 0.5), ("Faldilla", 0.5)], [("Faldilla", 1.0)],
        ],
        segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.35,
    )

    # Cuello muy largo + cabeza pequeña con copete alto proyectado hacia delante.
    anadir_cuello_estandar(c, 1.62, 1.80, 0.046, 0.040)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.0)
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, 0.02, 0.06)), "rx": 0.086, "ry": 0.105, "rot": (0.15, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, -0.05, 0.135)), "rx": 0.072, "ry": 0.108, "rot": (0.30, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, -0.12, 0.155)), "rx": 0.036, "ry": 0.048, "rot": (0.40, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=10, mat_idx=MAT_OSCURO)

    # Brazos larguísimos finos con hombros suaves y manos grandes orgánicas.
    anadir_brazo_organico(c, j, "D", 0.052, 0.042, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.38, curva_mano=0.32)
    anadir_brazo_organico(c, j, "I", 0.052, 0.042, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.36, curva_mano=0.35)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "AmbienteMandaB")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
