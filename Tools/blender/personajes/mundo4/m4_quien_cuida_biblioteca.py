"""
Quien cuida la biblioteca (QuienCuidaBiblioteca.fbx, idPersona: quien-cuida-biblioteca).
Mundo 4 · Signo clave (Uso 1: biblioteca).
Dibujos: Is it gone (cuello largo, hombros caídos, cabeza ladeada) y Paisaje cuerpo (verticalidad).
Estatura ~1,96 m: mujer mayor muy alta y esbelta, chaqueta larga de archivo con cuello chal,
moño escultórico alto atravesado por dos lápices y gran libro de registro abierto en V.
"""

import math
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
    "z_cadera": 0.96,
    "z_columna": 1.15,
    "z_pecho": 1.35,
    "z_hombro": 1.52,
    "z_cuello": 1.59,
    "z_cabeza": 1.75,
    "z_coronilla": 1.96,
    "ancho_cadera": 0.122,
    "z_rodilla": 0.50,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.215,
    "largo_brazo": 0.33,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.84))
    radios_cab = (0.092, 0.110, 0.124)
    arm, j = crear_armadura_m4("QuienCuidaBiblioteca", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienCuidaBiblioteca_Malla")

    # Piernas largas en pantalón recto ancho y zapatos planos de archivo.
    c.anadir_pierna_canonica(j, "D", 0.088, 0.076, 0.062, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.088, 0.076, 0.062, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.11)

    # Chaqueta larga de archivo recta y asimétrica (sin campana como QuienSeca: columna vertical con bolsillos grandes).
    c.anadir_loft([
        {"centro": (0.01, 0.02, 0.52), "rx": 0.22, "ry": 0.17, "rot": (0.05, 0.12, 0.0), "pliegues": (4, 0.04, 0.3),
         "pesos": [("Faldilla", 0.72), ("Cadera", 0.28)]},
        {"centro": (0.00, 0.01, 0.80), "rx": 0.21, "ry": 0.16, "rot": (0.03, 0.06, 0.0),
         "pesos": [("Faldilla", 0.35), ("Cadera", 0.65)]},
        {"centro": (0.00, 0.00, 1.04), "rx": 0.19, "ry": 0.15,
         "pesos": [("Cadera", 0.45), ("Columna", 0.55)]},
        {"centro": (0.00, -0.01, 1.28), "rx": 0.20, "ry": 0.15,
         "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.00, -0.01, 1.48), "rx": 0.22, "ry": 0.14, "rot": (0.0, -0.08, 0.0),
         "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.00, -0.01, 1.59), "rx": 0.13, "ry": 0.11,
         "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=401)

    # Cuello chal redondeado y un único bolsillo abultado asimétrico en la cadera izquierda (+X).
    c.anadir_tubo(
        [(-0.11, -0.11, 1.32), (-0.13, -0.09, 1.52), (0.0, 0.08, 1.60), (0.13, -0.09, 1.52), (0.11, -0.11, 1.32)],
        [0.028, 0.040, 0.046, 0.040, 0.028],
        [[("Pecho", 1.0)]] * 5, segmentos=6, mat_idx=MAT_SECUNDARIA,
    )
    c.anadir_ovoide((0.205, -0.03, 0.84), (0.062, 0.092, 0.105), pesos=[("Cadera", 0.6), ("Faldilla", 0.4)], seg_u=8, seg_v=6, mat_idx=MAT_SECUNDARIA)

    # Cuello largo (Is it gone) + cabeza fina + gran moño asimétrico ladeado atravesado por UN lápiz largo inclinado.
    anadir_cuello_estandar(c, 1.56, 1.76, 0.050, 0.042)
    def def_cab(lx, ly, lz, th, ph):
        f = 0.86 if lz < 0 else 1.04
        return lx * f, ly, lz
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.02, deformar=def_cab)

    # Cabello recogido y gran moño alto asimétrico (inconfundible a 15 m, sin antenas simétricas).
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.03, 0.03)), (0.098, 0.112, 0.102), rot=(-0.15, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    p_mono = centro_cab + Vector((0.035, 0.055, 0.162))
    c.anadir_ovoide(p_mono, (0.088, 0.088, 0.098), rot=(0.20, -0.18, 0.0), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    # Un solo lápiz grueso en diagonal limpia atravesando el moño.
    c.anadir_tubo([p_mono + Vector((-0.16, -0.02, -0.07)), p_mono + Vector((0.18, 0.03, 0.10))], [0.012, 0.009], [[("Cabeza", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO)

    # Gafas grandes de pasta sobre la frente (sin ojos blancos).
    for sx in (-0.040, 0.040):
        c.anadir_ovoide(centro_cab + Vector((sx, -0.106, 0.052)), (0.030, 0.010, 0.024), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_TINTA)

    # Brazos largos con hombros suaves caídos y manos grandes orgánicas de archivista (Muerte y mano).
    anadir_brazo_organico(c, j, "D", 0.058, 0.046, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.45, puño_ancho=1.18)
    anadir_brazo_organico(c, j, "I", 0.058, 0.046, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.36, curva_mano=0.28, puño_ancho=1.18)

    # Objeto.D: GRAN LIBRO DE REGISTRO ABIERTO EN V clara (dos alas amplias legibles a 15 m).
    po = [("Objeto.D", 1.0)]
    o = j["dedos_d"] + Vector((-0.05, -0.06, 0.05))
    c.anadir_tubo([o + Vector((0.0, -0.16, -0.02)), o + Vector((0.0, 0.16, 0.02))], [0.026, 0.026], [po] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    for signo, ang_y in ((-1.0, 0.50), (1.0, -0.50)):
        c.anadir_loft([
            {"centro": o + Vector((signo * 0.02, 0.0, 0.01)), "rx": 0.022, "ry": 0.170, "rot": (0.14, ang_y, 0.0), "pesos": po},
            {"centro": o + Vector((signo * 0.16, 0.0, 0.08)), "rx": 0.022, "ry": 0.172, "rot": (0.14, ang_y, 0.0), "pesos": po},
            {"centro": o + Vector((signo * 0.28, 0.0, 0.14)), "rx": 0.020, "ry": 0.168, "rot": (0.14, ang_y, 0.0), "pesos": po},
        ], segmentos=6, mat_idx=MAT_OBJETO)
        c.anadir_loft([
            {"centro": o + Vector((signo * 0.03, 0.0, 0.036)), "rx": 0.012, "ry": 0.148, "rot": (0.14, ang_y * 0.90, 0.0), "pesos": po},
            {"centro": o + Vector((signo * 0.24, 0.0, 0.146)), "rx": 0.010, "ry": 0.148, "rot": (0.14, ang_y * 0.90, 0.0), "pesos": po},
        ], segmentos=6, mat_idx=MAT_CUERPO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienCuidaBiblioteca")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
