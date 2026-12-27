"""
Participante junto al perchero (ComparsaVecinoC.fbx, idPersona: comparsa-vecino-c).
Mundo 5 · Desarrollo (participante menuda junto al perchero de máscaras).
Dibujos: Baile (silueta azul y verde liviana que gira) y Girasol (tallo ligero).
Estatura ~1,49 m: joven muy menuda, camiseta corta ancha (boxy) sobre falda-pantalón acampanada
hasta la rodilla, dos cabos largos de banda atada a la cintura y cabeza limpia con coleta baja
pegada a la nuca y ApoyoMascara (SIN máscara modelada).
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
    "z_cadera": 0.72,
    "z_columna": 0.88,
    "z_pecho": 1.03,
    "z_hombro": 1.16,
    "z_cuello": 1.21,
    "z_cabeza": 1.29,
    "z_coronilla": 1.49,
    "ancho_cadera": 0.126,
    "z_rodilla": 0.39,
    "z_tobillo": 0.08,
    "ancho_hombro": 0.195,
    "largo_brazo": 0.24,
    "largo_antebrazo": 0.22,
    "largo_mano": 0.14,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.38))
    radios_cab = (0.090, 0.100, 0.106)
    arm, j = crear_armadura_m5("ComparsaVecinoC", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("ComparsaVecinoC_Malla")

    # Piernas muy finas y ágiles con zapatillas urbanas.
    c.anadir_pierna_canonica(j, "D", 0.068, 0.054, 0.044, MAT_CUERPO, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.056, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.068, 0.054, 0.044, MAT_CUERPO, MAT_OSCURO, largo_pie=0.18, ancho_pie=0.056, altura_bota=0.10)

    # Falda corta acampanada moderna en trapecio vivo (hasta la rodilla, silueta de Baile!).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.39), "rx": 0.33, "ry": 0.27, "rot": (0.08, 0.14, 0.0), "pliegues": (7, 0.08, 0.5),
         "pesos": [("Faldilla", 0.85), ("Cadera", 0.15)]},
        {"centro": (0.0, 0.01, 0.58), "rx": 0.26, "ry": 0.21, "pliegues": (6, 0.05, 0.2), "pesos": [("Faldilla", 0.45), ("Cadera", 0.55)]},
        {"centro": (0.0, 0.00, 0.76), "rx": 0.17, "ry": 0.14, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
    ], segmentos=14, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, ruido=0.006, semilla=507)

    # Dos cabos largos de banda atada a la cintura cayendo al costado izquierdo (+X) al vuelo.
    c.anadir_tubo(
        [(0.17, -0.02, 0.74), (0.28, -0.04, 0.58), (0.35, 0.02, 0.40)],
        [0.036, 0.044, 0.026], [[("Cadera", 0.6), ("Faldilla", 0.4)], [("Faldilla", 1.0)], [("Faldilla", 1.0)]],
        segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.32,
    )
    c.anadir_tubo(
        [(0.16, 0.04, 0.73), (0.25, 0.10, 0.56), (0.29, 0.16, 0.44)],
        [0.032, 0.038, 0.022], [[("Cadera", 0.6), ("Faldilla", 0.4)], [("Faldilla", 1.0)], [("Faldilla", 1.0)]],
        segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.32,
    )

    # Camiseta corta ancha (boxy) dejando la cintura marcada.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.78), "rx": 0.21, "ry": 0.16, "pesos": [("Cadera", 0.50), ("Columna", 0.50)]},
        {"centro": (0.0, 0.00, 0.98), "rx": 0.20, "ry": 0.15, "pesos": [("Columna", 0.55), ("Pecho", 0.45)]},
        {"centro": (0.0, -0.01, 1.16), "rx": 0.20, "ry": 0.145, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.23), "rx": 0.115, "ry": 0.105, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=5070)

    # Cuello + cabeza despejada delante para ApoyoMascara (SIN máscara modelada!) + coleta baja corta pegada a la nuca.
    anadir_cuello_estandar(c, 1.20, 1.29, 0.046, 0.042)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=0.96)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.03, 0.02)), (0.092, 0.100, 0.094), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.11, -0.06)), (0.046, 0.058, 0.056), rot=(-0.4, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_OSCURO)

    # Brazos finos de manga corta suaves y manos orgánicas vivas.
    anadir_brazo_organico(c, j, "D", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.26, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.26, curva_mano=0.28)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "ComparsaVecinoC")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
