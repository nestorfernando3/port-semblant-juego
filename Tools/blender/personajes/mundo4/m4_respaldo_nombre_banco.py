"""
Respaldo del banco (RespaldoNombreBanco.fbx, idPersona: respaldo-nombre-banco).
Mundo 4 · Umbral (respaldo del nombre popular El Mirador).
Dibujos: Paisaje cuerpo (caída en capa fluida) y Staring at the woods (silueta de espalda).
Estatura ~1,88 m: mujer alta y esbelta con capa corta asimétrica de lluvia sobre jersey y
pantalón acampanado, dos moños bajos simétricos/asimétricos en la nuca y termo grande con correa.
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
    "z_cadera": 0.94,
    "z_columna": 1.13,
    "z_pecho": 1.32,
    "z_hombro": 1.49,
    "z_cuello": 1.56,
    "z_cabeza": 1.66,
    "z_coronilla": 1.88,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.49,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.232,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.15,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.76))
    radios_cab = (0.094, 0.108, 0.118)
    arm, j = crear_armadura_m4("RespaldoNombreBanco", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoNombreBanco_Malla")

    # Pantalón ancho fluido de caída orgánica suave (sin campana rígida setentera).
    c.anadir_pierna_canonica(j, "D", 0.098, 0.095, 0.104, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.062, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.098, 0.095, 0.104, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.062, altura_bota=0.10)

    # Jersey interior ajustado + CAPA CORTA ASIMÉTRICA DE LLUVIA / PONCHO URBANO hasta la cintura alta
    # (triángulo invertido sobre cintura estrecha: inconfundible a 15 m!).
    c.anadir_loft([
        {"centro": (0.0, 0.0, 0.90), "rx": 0.19, "ry": 0.15, "pesos": [("Cadera", 0.80), ("Columna", 0.20)]},
        {"centro": (0.0, 0.0, 1.12), "rx": 0.18, "ry": 0.14, "pesos": [("Columna", 0.70), ("Pecho", 0.30)]},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False)

    c.anadir_loft([
        {"centro": (0.02, 0.02, 1.06), "rx": 0.37, "ry": 0.27, "rot": (0.08, -0.24, 0.0), "pliegues": (6, 0.07, 0.5),
         "pesos": [("Pecho", 0.55), ("Columna", 0.45)]},
        {"centro": (0.01, 0.01, 1.26), "rx": 0.33, "ry": 0.24, "rot": (0.04, -0.14, 0.0), "pliegues": (5, 0.05, 0.2),
         "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.00, 0.00, 1.44), "rx": 0.25, "ry": 0.18, "pesos": [("Pecho", 0.95), ("Cuello", 0.05)]},
        {"centro": (0.00, -0.01, 1.56), "rx": 0.12, "ry": 0.11, "pesos": [("Pecho", 0.50), ("Cuello", 0.50)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.007, semilla=410)

    # Cuello + cabeza + DOS MOÑOS BAJOS LATERALES (silueta bicorne suave en la nuca, única en todo el juego).
    anadir_cuello_estandar(c, 1.54, 1.66, 0.050, 0.046)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.0)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.02, 0.03)), (0.098, 0.110, 0.104), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(centro_cab + Vector((-0.105, 0.06, -0.04)), (0.064, 0.068, 0.066), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(centro_cab + Vector((0.105, 0.06, -0.02)), (0.068, 0.072, 0.068), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OSCURO)

    # Brazos saliendo limpios bajo la capa con manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.058, 0.048, 0.034, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.70)
    anadir_brazo_organico(c, j, "I", 0.058, 0.048, 0.034, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.26)

    # Objeto.D: GRAN TERMO-JARRA CON ASA EN D MUY ABIERTA Y TAPA (hueco limpio visible a 15 m!).
    po = [("Objeto.D", 1.0)]
    o = j["dedos_d"] + Vector((-0.04, -0.03, 0.05))
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.18)), "rx": 0.074, "ry": 0.074, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.12)), "rx": 0.074, "ry": 0.074, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.19)), "rx": 0.054, "ry": 0.054, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.27)), "rx": 0.062, "ry": 0.062, "pesos": po},
    ], segmentos=10, mat_idx=MAT_OBJETO)
    # Gran asa abierta en D creando una ventana de aire clara a 15 m.
    c.anadir_tubo(
        [o + Vector((-0.065, 0.0, 0.10)), o + Vector((-0.165, 0.0, 0.07)), o + Vector((-0.165, 0.0, -0.11)), o + Vector((-0.065, 0.0, -0.13))],
        [0.015] * 4, [po] * 4, segmentos=6, mat_idx=MAT_OSCURO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoNombreBanco")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
