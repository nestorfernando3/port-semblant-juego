"""
Vecina que la reconoce (VecinaYaViviaAqui.fbx, idPersona: vecina-ya-vivia-aqui).
Mundo 5 · Ambiente (junto a la puerta cálida y el tablero «La que ya vivía aquí»).
Dibujos: Is it gone (chaquetón envolvente de hombros caídos) y Muerte y mano (saludo sereno).
Estatura ~1,66 m: mujer mayor cálida de chaquetón de punto grueso con cuello chal doblado,
cabello corto rizado redondeado y aro grande con llaves domésticas en la mano izquierda.
"""

import os
import sys
import math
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
    "z_cadera": 0.78,
    "z_columna": 0.96,
    "z_pecho": 1.15,
    "z_hombro": 1.31,
    "z_cuello": 1.37,
    "z_cabeza": 1.46,
    "z_coronilla": 1.66,
    "ancho_cadera": 0.152,
    "z_rodilla": 0.42,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.245,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.15,
    "con_objeto_i": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.55))
    radios_cab = (0.098, 0.108, 0.112)
    arm, j = crear_armadura_m5("VecinaYaViviaAqui", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("VecinaYaViviaAqui_Malla")

    # Pantalón recto holgado de casa y zapatos bajos cómodos.
    c.anadir_pierna_canonica(j, "D", 0.102, 0.088, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.102, 0.088, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.10)

    # Poncho / capa corta envolvente de punto grueso con hombros muy caídos y bajo en punta suave (nunca caja cuadrada!).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.66), "rx": 0.320, "ry": 0.245, "rot": (0.08, -0.12, 0.0), "pliegues": (6, 0.065, 0.3),
         "pesos": [("Cadera", 0.88), ("Columna", 0.12)]},
        {"centro": (0.0, 0.00, 0.94), "rx": 0.285, "ry": 0.225, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.245, "ry": 0.195, "pesos": [("Columna", 0.25), ("Pecho", 0.75)]},
        {"centro": (0.0, -0.01, 1.31), "rx": 0.195, "ry": 0.160, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.39), "rx": 0.138, "ry": 0.130, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.008, semilla=510)

    # Gran cuello chal acolchado alrededor de los hombros (silueta abrazadora de umbral).
    c.anadir_tubo(
        [(-0.14, -0.17, 1.04), (-0.17, -0.12, 1.28), (0.0, 0.12, 1.39), (0.17, -0.12, 1.28), (0.14, -0.17, 1.04)],
        [0.040, 0.056, 0.064, 0.056, 0.040], [[("Pecho", 1.0)]] * 5, segmentos=7, mat_idx=MAT_SECUNDARIA,
    )

    # Cuello + cabeza + cabello corto rizado redondeado suave (sin sombrero).
    anadir_cuello_estandar(c, 1.36, 1.46, 0.054, 0.050)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.02)
    def def_rizos(lx, ly, lz, th, ph):
        k = 1.0 + 0.08 * math.sin(th * 8.0) * math.sin(ph * 4.0)
        return lx * k, ly * k, lz * k
    c.anadir_ovoide(
        centro_cab + Vector((0.0, 0.035, 0.035)), (0.132, 0.135, 0.122),
        rot=(-0.10, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=8,
        mat_idx=MAT_OSCURO, deformar=def_rizos, ruido=0.008, semilla=511,
    )

    # Brazos con mangas gruesas suaves de punto y manos cálidas orgánicas.
    anadir_brazo_organico(c, j, "D", 0.074, 0.060, 0.042, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.074, 0.060, 0.042, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.72)

    # Objeto.I: GRAN ARO DE HIERRO (1.6x) CON TRES LLAVES EN ABANICO MUY NÍTIDAS (recorte impecable a 15 m!).
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"] + Vector((0.04, -0.02, -0.02))
    c_aro = o + Vector((0.02, -0.01, -0.10))
    pts_aro = []
    for i in range(13):
        ang = 2.0 * math.pi * i / 12.0
        pts_aro.append(c_aro + Vector((math.cos(ang) * 0.105, math.cos(ang) * 0.022, math.sin(ang) * 0.105)))
    c.anadir_tubo(pts_aro, [0.016] * len(pts_aro), [po] * len(pts_aro), segmentos=5, mat_idx=MAT_OSCURO, cerrar_inicio=False, cerrar_fin=False)
    # Tres llaves gruesas muy abiertas en abanico colgando del aro.
    for dx, dy, largo in ((-0.105, -0.01, 0.24), (0.0, -0.01, 0.28), (0.105, 0.01, 0.22)):
        p_top = c_aro + Vector((dx * 0.55, dy * 0.5, -0.095))
        p_bot = p_top + Vector((dx, dy, -largo))
        c.anadir_tubo([p_top, p_bot], [0.016, 0.015], [po] * 2, segmentos=5, mat_idx=MAT_OBJETO)
        # Paletón/diente grande de llave antigua abajo.
        c.anadir_tubo([p_bot + Vector((0.0, 0.0, 0.055)), p_bot + Vector((0.072, 0.0, 0.055)), p_bot + Vector((0.072, 0.0, 0.008))],
                      [0.016, 0.016, 0.015], [po] * 3, segmentos=4, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "VecinaYaViviaAqui")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
