"""
Habitante de inventario (HabitanteInventario.fbx) — Mundo 2 (idPersona: habitante-inventario).
Referencia principal: «Is it gone» (ig-is-it-gone.png, cuello largo atento, hombros blandos caídos
y guardapolvo acampanado continuo sin ensanchamiento brusco en caderas).
Portapapeles girado 35° y lápiz grueso de carpintero para lectura nítida a 15 m. Estatura ~1,68 m.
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
    "z_cadera": 0.76,
    "z_columna": 0.94,
    "z_pecho": 1.13,
    "z_hombro": 1.28,
    "z_cuello": 1.36,
    "z_cabeza": 1.48,
    "z_coronilla": 1.70,
    "ancho_cadera": 0.118,
    "z_rodilla": 0.41,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.184,
    "largo_brazo": 0.28,
    "largo_antebrazo": 0.26,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.59))
    radios_cab = (0.112, 0.126, 0.136)
    arm, j = crear_armadura_mundo2("HabitanteInventario", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("HabitanteInventario_Malla")

    # Piernas finas y calzado ligero de almacén.
    c.anadir_pierna_canonica(j, "D", 0.078, 0.064, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.078, 0.064, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)

    # Guardapolvo acampanado continuo (curva suave desde los hombros caídos hasta el bajo sesgado, sin saltos bruscos).
    def forma_bata(ang, rx, ry):
        onda = 1.0 + math.sin(ang * 4.0 + 0.5) * 0.05 + math.cos(ang * 3.0) * 0.04
        return math.cos(ang) * rx * onda, math.sin(ang) * ry * onda

    c.anadir_loft([
        {"centro": (0.0, 0.03, 0.48), "rx": 0.268, "ry": 0.196, "rot": (0.10, -0.14, 0.0), "forma": forma_bata,
         "pesos": [("Faldilla", 0.75), ("Cadera", 0.25)]},
        {"centro": (0.0, 0.01, 0.76), "rx": 0.232, "ry": 0.170, "pesos": [("Cadera", 0.65), ("Columna", 0.35)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.198, "ry": 0.148, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.16), "rx": 0.186, "ry": 0.138, "pesos": [("Pecho", 0.75), ("Columna", 0.25)]},
        {"centro": (0.0, -0.02, 1.28), "rx": 0.142, "ry": 0.114, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.02, 1.36), "rx": 0.084, "ry": 0.078, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=71)

    # Solapa limpia del guardapolvo y bolsillos planos discretos integrados en la caída.
    c.anadir_tubo(
        [(-0.07, -0.12, 1.18), (-0.09, -0.12, 1.31), (-0.04, -0.09, 1.36)],
        [0.020, 0.024, 0.014], [[("Pecho", 1.0)]] * 3, segmentos=5, mat_idx=MAT_SECUNDARIA,
    )
    c.anadir_tubo(
        [(0.07, -0.12, 1.18), (0.09, -0.12, 1.31), (0.04, -0.09, 1.36)],
        [0.020, 0.024, 0.014], [[("Pecho", 1.0)]] * 3, segmentos=5, mat_idx=MAT_SECUNDARIA,
    )
    c.anadir_ovoide((-0.18, -0.08, 0.72), (0.042, 0.078, 0.095), pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], seg_u=7, seg_v=5, mat_idx=MAT_SECUNDARIA)
    c.anadir_ovoide((0.18, -0.07, 0.70), (0.042, 0.076, 0.092), pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], seg_u=7, seg_v=5, mat_idx=MAT_SECUNDARIA)

    # Cuello largo de inspección + cabeza estilizada + flequillo recogido + trazo largo.
    c.anadir_tubo(
        [(0.0, -0.02, 1.32), (0.0, -0.03, 1.48)],
        [0.052, 0.046], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    def def_cab(lx, ly, lz, th, ph):
        f = 0.88 if lz < -0.02 else 1.03
        return lx * f, ly, lz
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO, deformar=def_cab)
    c.anadir_ovoide((0.0, 0.045, 1.62), (0.112, 0.114, 0.104), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide((-0.02, -0.07, 1.69), (0.110, 0.095, 0.062), rot=(0.25, -0.18, 0.0), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="largo", escala=1.02)

    # Brazos en manga larga de guardapolvo y manos expresivas.
    c.anadir_brazo_canonico(j, "D", 0.054, 0.043, 0.031, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.36, curva_mano=0.45)
    c.anadir_brazo_canonico(j, "I", 0.054, 0.043, 0.031, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.65)

    # Objeto.I: Portapapeles grande con pinza metálica girado 35° apoyado directamente en la palma.
    pi = j["dedos_i"] + Vector((0.02, -0.02, 0.14))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.18)), "rx": 0.21, "ry": 0.028, "rot": (0.14, 0.10, 0.58), "pesos": [("Objeto.I", 1.0)]},
        {"centro": j["dedos_i"] + Vector((0.01, -0.01, 0.0)), "rx": 0.21, "ry": 0.028, "rot": (0.14, 0.10, 0.58), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.24)), "rx": 0.21, "ry": 0.028, "rot": (0.14, 0.10, 0.58), "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=4, mat_idx=MAT_OBJETO)
    c.anadir_ovoide(pi + Vector((0.0, 0.0, 0.27)), (0.066, 0.044, 0.044), pesos=[("Objeto.I", 1.0)], seg_u=6, seg_v=4, mat_idx=MAT_OSCURO)

    # Objeto.D: Lápiz de carpintero grueso y rotundo (+20 % grosor para leerse claro a 15 m).
    pd = j["dedos_d"]
    c.anadir_tubo(
        [pd + Vector((0.09, 0.06, 0.08)), pd + Vector((-0.26, -0.25, 0.02))],
        [0.028, 0.014], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "HabitanteInventario.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
