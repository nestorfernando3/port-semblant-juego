"""
Transeúnte con mochila (TranseunteMochila.fbx).
Referencia principal: «Baile» (cuerpo joven menudo y vivo, zancada amplia, brazos expresivos)
y «Staring at the woods» (espalda reconocible por pelo y mochila). Persona de paso 2 (~1,50 m).
"""

import math
import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun import (
    ConstructorMalla, limpiar_escena, crear_armadura_canonica, vincular_armadura, exportar_fbx,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.72,
    "z_columna": 0.88,
    "z_pecho": 1.03,
    "z_hombro": 1.15,
    "z_cuello": 1.20,
    "z_cabeza": 1.29,
    "z_coronilla": 1.50,
    "ancho_cadera": 0.138,  # separación clara entre piernas para que no se fundan de frente
    "z_rodilla": 0.40,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.195,
    "largo_brazo": 0.25,
    "largo_antebrazo": 0.23,
    "largo_mano": 0.14,
}


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("TranseunteMochila", MEDIDAS)
    c = ConstructorMalla("TranseunteMochila_Malla")

    # Pantalones anchos recogidos en el tobillo con separación limpia entre muslos y zapatillas.
    c.anadir_pierna_canonica(j, "D", 0.094, 0.102, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.094, 0.102, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.10)

    # Camiseta interior + chaqueta corta abierta que vuela ligeramente atrás en diagonal viva.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.68), "rx": 0.185, "ry": 0.155, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 0.90), "rx": 0.165, "ry": 0.135, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.14), "rx": 0.180, "ry": 0.130, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=61)

    # Vuelo trasero vivo de chaqueta corta abierta.
    c.anadir_loft([
        {"centro": (0.0, 0.13, 0.72), "rx": 0.20, "ry": 0.060, "rot": (0.28, 0.0, 0.0), "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        {"centro": (0.0, 0.08, 0.96), "rx": 0.18, "ry": 0.055, "rot": (0.14, 0.0, 0.0), "pesos": [("Columna", 0.40), ("Pecho", 0.60)]},
    ], segmentos=10, mat_idx=MAT_PRENDA, cerrar_abajo=False)

    # MOCHILA cotidiana colocada limpiamente en la espalda media (no como joroba sobre el hombro) + correas.
    pesos_moc = [("Pecho", 0.72), ("Columna", 0.28)]
    c.anadir_loft([
        {"centro": (0.0, 0.21, 0.74), "rx": 0.150, "ry": 0.105, "rot": (0.10, 0.0, 0.0), "pesos": pesos_moc},
        {"centro": (0.0, 0.22, 0.92), "rx": 0.162, "ry": 0.125, "rot": (0.06, 0.0, 0.0), "pesos": pesos_moc},
        {"centro": (0.0, 0.19, 1.08), "rx": 0.132, "ry": 0.095, "rot": (0.02, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO, ruido=0.007, semilla=63)
    # Bolsillo trasero exterior de la mochila.
    c.anadir_ovoide((0.0, 0.33, 0.85), (0.115, 0.068, 0.098), pesos=pesos_moc, seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)
    # Correas sobre ambos hombros para que la mochila se lea como carga cotidiana también de frente.
    for sx in (-0.12, 0.12):
        c.anadir_tubo(
            [(sx, 0.14, 1.06), (sx * 1.10, 0.00, 1.18), (sx * 1.05, -0.14, 1.04), (sx * 1.15, -0.12, 0.84), (sx, 0.12, 0.78)],
            [0.016] * 5,
            [[("Pecho", 1)], [("Pecho", 1)], [("Pecho", 0.7), ("Columna", 0.3)], [("Columna", 1)], [("Columna", 0.6), ("Cadera", 0.4)]],
            segmentos=5, mat_idx=MAT_OSCURO, aplastamiento=0.45,
        )

    # Cuello + cabeza viva + mechones escultóricos despeinados atrás + trazo continuo de tinta.
    c.anadir_tubo(
        [(0.0, -0.01, 1.17), (0.0, -0.02, 1.29)], [0.046, 0.042],
        [[("Cuello", 1.0)], [("Cuello", 0.4), ("Cabeza", 0.6)]], segmentos=8, mat_idx=MAT_CUERPO,
    )
    centro_cab = Vector((0.0, -0.03, 1.37))
    radios_cab = (0.094, 0.104, 0.112)
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="arco", escala=0.98)

    # Pelo en una sola masa peinada hacia atrás, con coleta baja sobre la nuca (sin dos bultos altos que parezcan orejas).
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.035, 0.045)), (0.104, 0.102, 0.088), rot=(-0.30, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=7, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(centro_cab + Vector((0.035, 0.035, 0.095)), (0.066, 0.082, 0.036), rot=(-0.25, -0.20, -0.25), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(centro_cab + Vector((0.015, 0.135, -0.035)), (0.044, 0.056, 0.092), rot=(0.35, 0.0, 0.12), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)

    # Brazos ágiles y manos expresivas (Baile).
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.25)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.25)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "TranseunteMochila.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
