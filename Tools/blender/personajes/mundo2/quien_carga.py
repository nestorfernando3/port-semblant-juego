"""
Quien lo carga en el puerto (QuienCarga.fbx) — Mundo 2: Almacenes del muelle (idPersona: quien-carga).
Referencia principal: «Cuerpo y noche» (ig-cuerpo-y-noche.png, masa monumental de espalda arqueada y
hombros curvos caídos sin ángulos de caja). Estatura ~1,96 m.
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
    "z_cadera": 0.88,
    "z_columna": 1.10,
    "z_pecho": 1.36,
    "z_hombro": 1.52,
    "z_cuello": 1.64,
    "z_cabeza": 1.74,
    "z_coronilla": 1.98,
    "ancho_cadera": 0.175,
    "z_rodilla": 0.46,
    "z_tobillo": 0.11,
    "ancho_hombro": 0.295,
    "largo_brazo": 0.34,
    "largo_antebrazo": 0.31,
    "largo_mano": 0.18,
    "con_objeto_d": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.86))
    radios_cab = (0.128, 0.136, 0.138)
    arm, j = crear_armadura_mundo2("QuienCarga", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCarga_Malla")

    # Pantalón grueso de lona y botas pesadas de muelle.
    c.anadir_pierna_canonica(j, "D", 0.132, 0.112, 0.092, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.24, ancho_pie=0.088, altura_bota=0.19)
    c.anadir_pierna_canonica(j, "I", 0.132, 0.112, 0.092, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.24, ancho_pie=0.088, altura_bota=0.19)

    # Torso macizo en cúpula blanda (hombros muy redondeados al modo de Cuerpo y noche, cero esquina de 90°).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.78), "rx": 0.275, "ry": 0.220, "rot": (0.04, 0.06, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.06), "rx": 0.295, "ry": 0.238, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.32), "rx": 0.325, "ry": 0.248, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.48), "rx": 0.270, "ry": 0.215, "rot": (0.0, -0.08, 0.0), "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.58), "rx": 0.190, "ry": 0.165, "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
        {"centro": (0.0, -0.01, 1.66), "rx": 0.118, "ry": 0.115, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=31)

    # Cinturón ancho lumbar de carga.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.84), "rx": 0.285, "ry": 0.230, "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.295, "ry": 0.236, "pesos": [("Cadera", 0.4), ("Columna", 0.6)]},
    ], segmentos=12, mat_idx=MAT_OSCURO)

    # Hombrera acolchada de estiba y rollo grueso de eslinga sobre el hombro izquierdo (+X).
    c.anadir_ovoide((0.23, 0.02, 1.62), (0.165, 0.225, 0.145), rot=(0.12, -0.28, 0.0), pesos=[("Pecho", 0.85), ("Hombro.I", 0.15)], seg_u=10, seg_v=7, mat_idx=MAT_OBJETO, ruido=0.005, semilla=32)
    c.anadir_tubo([
        (0.25, -0.18, 1.53), (0.28, -0.12, 1.72), (0.25, 0.14, 1.70), (0.23, 0.22, 1.44),
        (0.17, 0.20, 1.20), (0.18, -0.16, 1.28), (0.25, -0.18, 1.53),
    ], [0.038] * 7, [[("Pecho", 1.0)]] * 7, segmentos=6, mat_idx=MAT_OSCURO)

    # Cuello recio + cabeza redondeada + trazo ancho de tinta.
    c.anadir_tubo(
        [(0.0, -0.01, 1.63), (0.0, -0.02, 1.75)],
        [0.082, 0.076], [[("Pecho", 0.35), ("Cuello", 0.65)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=8, mat_idx=MAT_CUERPO,
    )
    def def_cab(lx, ly, lz, th, ph):
        f = 1.05 if lz < 0 else 0.96
        return lx * f, ly, lz
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO, deformar=def_cab)
    # Pelo rapado muy corto pegado al cráneo.
    c.anadir_ovoide((0.0, 0.015, 1.91), (0.124, 0.128, 0.092), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="ancho", escala=1.16)

    # Brazos musculosos en manga corta de camisa de carga + manos colosales.
    c.anadir_brazo_canonico(j, "D", 0.092, 0.076, 0.052, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.50, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.092, 0.076, 0.052, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.44, curva_mano=0.65)

    # Objeto.D: Gancho forjado de estibador en J con empuñadura transversal de madera (rotado 35° para 3/4 y perfil).
    pd = j["dedos_d"]
    c.anadir_tubo([pd + Vector((-0.10, -0.06, 0.02)), pd + Vector((0.10, 0.06, 0.02))], [0.028, 0.028], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OBJETO)
    c.anadir_tubo([
        pd, pd + Vector((-0.03, -0.08, -0.20)), pd + Vector((-0.08, -0.16, -0.38)),
        pd + Vector((-0.20, -0.22, -0.40)), pd + Vector((-0.28, -0.20, -0.28)), pd + Vector((-0.24, -0.16, -0.17)),
    ], [0.026, 0.026, 0.028, 0.026, 0.022, 0.012], [[("Objeto.D", 1.0)]] * 6, segmentos=6, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "QuienCarga.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
