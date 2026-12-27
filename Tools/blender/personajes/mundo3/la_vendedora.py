"""
La vendedora (LaVendedora.fbx) — Mundo 3: El Pasaje (idPersona: la-vendedora).
Referencia principal: «Muerte y mano» (ig-muerte-y-mano.png) y «Staring at the woods»
(ig-staring-at-the-woods.png): mujer actual con chaqueta utilitaria de hombros blandos,
pantalones amplios, riñonera lateral y moño alto limpio (cero pañuelo, delantal ni postal folclórica).
Sostiene su romana gruesa de dos platillos adelantada para no superponerse al moño en el perfil a 82°
y un libro de cuentas en la mano izquierda. Estatura ~1,78 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M3 = os.path.dirname(os.path.abspath(__file__))
if DIR_M3 not in sys.path:
    sys.path.insert(0, DIR_M3)

from comun_m3 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo3, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M3,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.84,
    "z_columna": 1.04,
    "z_pecho": 1.24,
    "z_hombro": 1.38,
    "z_cuello": 1.46,
    "z_cabeza": 1.56,
    "z_coronilla": 1.79,
    "ancho_cadera": 0.145,
    "z_rodilla": 0.44,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.210,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.67))
    radios_cab = (0.114, 0.126, 0.132)
    arm, j = crear_armadura_mundo3("LaVendedora", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("LaVendedora_Malla")

    # Pantalones amplios contemporáneos y zapatos cómodos de mercado cubierto.
    c.anadir_pierna_canonica(j, "D", 0.106, 0.098, 0.088, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.106, 0.098, 0.088, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.11)

    # Chaqueta utilitaria estructurada pero de hombros caídos orgánicos.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.72), "rx": 0.240, "ry": 0.180, "rot": (0.05, 0.06, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.00), "rx": 0.198, "ry": 0.158, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.216, "ry": 0.162, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.37), "rx": 0.156, "ry": 0.128, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.46), "rx": 0.088, "ry": 0.082, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=111)

    # Solapas cortas limpias y riñonera de cambio en el costado izquierdo (+X).
    c.anadir_tubo([(-0.08, -0.14, 1.22), (-0.10, -0.14, 1.36), (-0.05, -0.10, 1.42)], [0.022, 0.026, 0.016], [[("Pecho", 1.0)]] * 3, segmentos=5, mat_idx=MAT_SECUNDARIA)
    c.anadir_tubo([(0.08, -0.14, 1.22), (0.10, -0.14, 1.36), (0.05, -0.10, 1.42)], [0.022, 0.026, 0.016], [[("Pecho", 1.0)]] * 3, segmentos=5, mat_idx=MAT_SECUNDARIA)
    c.anadir_ovoide((0.23, 0.03, 0.76), (0.070, 0.120, 0.115), rot=(0.08, 0.10, 0.0), pesos=[("Cadera", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OSCURO)

    # Cuello + cabeza digna + moño alto recogido + trazo único de tinta anguloso.
    c.anadir_tubo(
        [(0.0, -0.01, 1.42), (0.0, -0.02, 1.56)],
        [0.054, 0.050], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    def def_cab(lx, ly, lz, th, ph):
        f = 0.89 if lz < -0.02 else 1.02
        return lx * f, ly, lz
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO, deformar=def_cab)
    c.anadir_ovoide((0.0, 0.025, 1.71), (0.112, 0.120, 0.098), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide((0.0, 0.04, 1.83), (0.090, 0.092, 0.082), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="anguloso", escala=1.05)

    # Brazos con manga corta remangada y manos grandes expresivas.
    c.anadir_brazo_canonico(j, "D", 0.064, 0.050, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.40, curva_mano=0.55)
    c.anadir_brazo_canonico(j, "I", 0.064, 0.050, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.36, curva_mano=0.60)

    # Objeto.D: Romana gruesa de latón con platillo hondo y contrapeso (adelantada para leerse limpia en perfil a 82°).
    pd = j["dedos_d"]
    p_piv = pd + Vector((0.0, -0.04, -0.10))
    c.anadir_tubo([pd, p_piv], [0.018, 0.018], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo([p_piv + Vector((-0.30, -0.16, 0.02)), p_piv + Vector((0.22, 0.12, -0.02))], [0.026, 0.024], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OBJETO)
    p_plat = p_piv + Vector((-0.25, -0.13, 0.01))
    c.anadir_tubo([p_plat, p_plat + Vector((-0.07, 0.0, -0.22))], [0.014, 0.014], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo([p_plat, p_plat + Vector((0.07, 0.0, -0.22))], [0.014, 0.014], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": p_plat + Vector((0.0, 0.0, -0.26)), "rx": 0.08, "ry": 0.08, "pesos": [("Objeto.D", 1.0)]},
        {"centro": p_plat + Vector((0.0, 0.0, -0.20)), "rx": 0.135, "ry": 0.135, "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=10, mat_idx=MAT_OBJETO, cerrar_arriba=False)
    p_pesa = p_piv + Vector((0.17, 0.09, -0.01))
    c.anadir_tubo([p_pesa, p_pesa + Vector((0.0, 0.0, -0.14))], [0.014, 0.014], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(p_pesa + Vector((0.0, 0.0, -0.20)), (0.068, 0.068, 0.078), pesos=[("Objeto.D", 1.0)], seg_u=8, seg_v=6, mat_idx=MAT_OBJETO)

    # Objeto.I: Libro de cuentas grueso.
    pi = j["dedos_i"] + Vector((0.01, -0.02, 0.04))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.12)), "rx": 0.13, "ry": 0.038, "rot": (0.12, 0.08, 0.30), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.14)), "rx": 0.13, "ry": 0.038, "rot": (0.12, 0.08, 0.30), "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=4, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "LaVendedora.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
