"""
Quienes habitan la casa (QuienesHabitan.fbx, idPersona: quienes-habitan).
Mundo 5 · Signo clave (Uso 1: quienes habitan la casa de la postal).
Dibujos: Staring at the woods (hombros acogedores) y Muerte y mano (mano que abre paso).
Estatura ~1,76 m: mujer adulta de sobrecamisa larga abierta de algodón sobre pantalón ancho de casa,
rodete bajo en la nuca y farol doméstico de asa alta en la mano izquierda.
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
    "z_cadera": 0.86,
    "z_columna": 1.05,
    "z_pecho": 1.24,
    "z_hombro": 1.40,
    "z_cuello": 1.46,
    "z_cabeza": 1.55,
    "z_coronilla": 1.76,
    "ancho_cadera": 0.148,
    "z_rodilla": 0.45,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.238,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.26,
    "largo_mano": 0.15,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.65))
    radios_cab = (0.096, 0.108, 0.116)
    arm, j = crear_armadura_m5("QuienesHabitan", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienesHabitan_Malla")

    # Pantalón ancho doméstico cómodo y calzado cerrado plano.
    c.anadir_pierna_canonica(j, "D", 0.108, 0.098, 0.082, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.108, 0.098, 0.082, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.10)

    # Sobrecamisa / bata larga de casa abierta con caída suave asimétrica hasta medio muslo.
    c.anadir_loft([
        {"centro": (0.0, 0.02, 0.56), "rx": 0.275, "ry": 0.215, "rot": (0.08, -0.10, 0.0), "pliegues": (6, 0.06, 0.4),
         "pesos": [("Faldilla", 0.72), ("Cadera", 0.28)]},
        {"centro": (0.0, 0.01, 0.84), "rx": 0.255, "ry": 0.200, "pesos": [("Cadera", 0.65), ("Columna", 0.35)]},
        {"centro": (0.0, 0.00, 1.12), "rx": 0.245, "ry": 0.185, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.38), "rx": 0.250, "ry": 0.175, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.48), "rx": 0.145, "ry": 0.125, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.007, semilla=501)

    # Cuello + cabeza + rodete bajo ancho en la nuca con mechón suelto lateral.
    anadir_cuello_estandar(c, 1.44, 1.56, 0.054, 0.050)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.02)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.03, 0.03)), (0.102, 0.112, 0.102), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.115, -0.045)), (0.088, 0.068, 0.064), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_tubo([centro_cab + Vector((-0.09, -0.02, 0.02)), centro_cab + Vector((-0.11, -0.04, -0.10))], [0.022, 0.012], [[("Cabeza", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO)

    # Brazos con mangas remangadas suaves y manos grandes orgánicas acogedoras.
    anadir_brazo_organico(c, j, "D", 0.072, 0.056, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.36, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.072, 0.056, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.76)

    # Objeto.I: FAROL CALADO DE JAULA ABIERTA (4 varillas de esquina dejando pasar el fondo entre base y caperuza puntiaguda:
    # jamás parece un balde sólido, se lee como farol nocturno a 15 m!).
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"]
    f_top = o + Vector((0.04, -0.02, -0.14))
    # Asa alta de arco abierto fino.
    c.anadir_tubo(
        [f_top + Vector((-0.07, 0.0, 0.02)), f_top + Vector((-0.05, 0.0, 0.11)), o + Vector((0.02, 0.0, 0.0)), f_top + Vector((0.05, 0.0, 0.11)), f_top + Vector((0.07, 0.0, 0.02))],
        [0.011, 0.011, 0.015, 0.011, 0.011], [po] * 5, segmentos=5, mat_idx=MAT_OSCURO,
    )
    # Caperuza cónica aguda arriba (silueta inconfundible de farol).
    c.anadir_loft([
        {"centro": f_top + Vector((0.0, 0.0, -0.03)), "rx": 0.145, "ry": 0.145, "pesos": po},
        {"centro": f_top + Vector((0.0, 0.0, 0.02)), "rx": 0.088, "ry": 0.088, "pesos": po},
        {"centro": f_top + Vector((0.0, 0.0, 0.08)), "rx": 0.024, "ry": 0.024, "pesos": po},
    ], segmentos=8, mat_idx=MAT_OSCURO)
    # Base inferior plana de apoyo.
    c.anadir_loft([
        {"centro": f_top + Vector((0.0, 0.0, -0.32)), "rx": 0.118, "ry": 0.118, "pesos": po},
        {"centro": f_top + Vector((0.0, 0.0, -0.27)), "rx": 0.106, "ry": 0.106, "pesos": po},
    ], segmentos=8, mat_idx=MAT_OSCURO)
    # Cuatro varillas de esquina finas dejando TODO el corazón del farol abierto al aire (espacio negativo!).
    for sx, sy in ((-0.092, -0.068), (0.092, -0.068), (-0.092, 0.068), (0.092, 0.068)):
        c.anadir_tubo(
            [f_top + Vector((sx * 0.85, sy * 0.85, -0.28)), f_top + Vector((sx, sy, -0.02))],
            [0.010, 0.010], [po] * 2, segmentos=4, mat_idx=MAT_OBJETO,
        )
    # Pequeña llama/vela central fina dentro de la jaula abierta.
    c.anadir_ovoide(f_top + Vector((0.0, 0.0, -0.18)), (0.020, 0.020, 0.052), pesos=po, seg_u=6, seg_v=5, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "QuienesHabitan")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
