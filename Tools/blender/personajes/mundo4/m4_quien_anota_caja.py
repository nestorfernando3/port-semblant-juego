"""
Quien anota la caja (QuienAnotaCaja.fbx, idPersona: quien-anota-caja).
Mundo 4 · Relectura (el sello de la caja Produit de France / Caña y Sal).
Dibujos: Baile (cintura viva, movimiento rápido) y Muerte y mano (manos que anotan).
Estatura ~1,62 m: mujer joven espigada, chaleco de bolsillos abiertos de apuntadora de muelle,
corte bob muy asimétrico en cuña, libreta gruesa abierta en izquierda y regla-lápiz largo en derecha.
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
    "z_cadera": 0.78,
    "z_columna": 0.96,
    "z_pecho": 1.14,
    "z_hombro": 1.29,
    "z_cuello": 1.34,
    "z_cabeza": 1.42,
    "z_coronilla": 1.62,
    "ancho_cadera": 0.130,
    "z_rodilla": 0.42,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.205,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.51))
    radios_cab = (0.092, 0.104, 0.108)
    arm, j = crear_armadura_m4("QuienAnotaCaja", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienAnotaCaja_Malla")

    # Pantalón tobillero recto con botas cortas de cordones.
    c.anadir_pierna_canonica(j, "D", 0.088, 0.074, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.088, 0.074, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.14)

    # Chaleco corto multi-bolsillos de apuntadora sobre camisa remangada.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.74), "rx": 0.22, "ry": 0.17, "rot": (0.04, 0.08, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.98), "rx": 0.20, "ry": 0.16, "pesos": [("Columna", 0.68), ("Pecho", 0.32)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.215, "ry": 0.16, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.13, "ry": 0.11, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=411)
    # Un solo bolsillo lateral asimétrico en el chaleco (sin simetría mecánica en la cintura).
    c.anadir_ovoide((-0.16, -0.13, 0.86), (0.068, 0.048, 0.084), pesos=[("Cadera", 0.6), ("Columna", 0.4)], seg_u=8, seg_v=5, mat_idx=MAT_SECUNDARIA)

    # Cuello + cabeza + CORTE BOB MUY ASIMÉTRICO EN CUÑA (largo en lado derecho -X hasta la clavícula, rapado en +X).
    anadir_cuello_estandar(c, 1.32, 1.43, 0.048, 0.044)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=0.98)
    c.anadir_loft([
        {"centro": centro_cab + Vector((-0.075, -0.01, -0.12)), "rx": 0.085, "ry": 0.095, "rot": (0.0, 0.36, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.040, 0.02, 0.01)), "rx": 0.125, "ry": 0.122, "rot": (-0.08, 0.24, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.00, 0.02, 0.08)), "rx": 0.112, "ry": 0.118, "rot": (-0.12, 0.14, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.01, 0.01, 0.125)), "rx": 0.065, "ry": 0.072, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OSCURO, cerrar_abajo=False)

    # Brazos con mangas arremangadas suaves y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.060, 0.048, 0.034, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.30, curva_mano=0.68)
    anadir_brazo_organico(c, j, "I", 0.060, 0.048, 0.034, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.28, curva_mano=0.58)

    # Objeto.D: ESCUADRA EN L GRUESA DE INSPECCIÓN DE CAJAS (silueta angular clara a 15 m, nunca palito delgado!).
    po_d = [("Objeto.D", 1.0)]
    od = j["dedos_d"]
    p_codo_l = od + Vector((-0.04, -0.05, 0.02))
    c.anadir_tubo([p_codo_l, p_codo_l + Vector((-0.34, -0.06, 0.16))], [(0.026, 0.012), (0.024, 0.012)], [po_d] * 2, segmentos=5, mat_idx=MAT_OBJETO)
    c.anadir_tubo([p_codo_l, p_codo_l + Vector((0.06, -0.04, 0.24))], [(0.026, 0.012), (0.022, 0.012)], [po_d] * 2, segmentos=5, mat_idx=MAT_OBJETO)

    # Objeto.I: GRAN CUADERNO DE REGISTRO ABIERTO (2x mayor y orientado plano hacia cámara!).
    po_i = [("Objeto.I", 1.0)]
    oi = j["dedos_i"] + Vector((0.05, -0.05, 0.04))
    for signo, ang in ((-1.0, 0.26), (1.0, -0.26)):
        c.anadir_loft([
            {"centro": oi + Vector((signo * 0.01, 0.0, -0.14)), "rx": 0.018, "ry": 0.030, "rot": (0.10, ang, 0.0), "pesos": po_i},
            {"centro": oi + Vector((signo * 0.01, 0.0, 0.16)), "rx": 0.018, "ry": 0.030, "rot": (0.10, ang, 0.0), "pesos": po_i},
        ], segmentos=4, mat_idx=MAT_OSCURO)
        c.anadir_loft([
            {"centro": oi + Vector((signo * 0.11, -0.02, -0.15)), "rx": 0.115, "ry": 0.018, "rot": (0.10, ang, 0.0), "pesos": po_i},
            {"centro": oi + Vector((signo * 0.11, -0.02, 0.17)), "rx": 0.115, "ry": 0.018, "rot": (0.10, ang, 0.0), "pesos": po_i},
        ], segmentos=4, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienAnotaCaja")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
