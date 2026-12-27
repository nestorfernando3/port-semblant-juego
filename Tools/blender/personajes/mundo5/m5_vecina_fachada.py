"""
Vecina de la fachada (VecinaFachada.fbx, idPersona: vecina-fachada).
Mundo 5 · Umbral (fachada copiada de una postal).
Dibujos: Staring at the woods (perfil y espalda definidos por melena y abrigo) y Paisaje cuerpo.
Estatura ~1,84 m: mujer alta y esbelta de abrigo amplio acampanado con chal cruzado sobre los hombros,
melena ondulada barrida a un lado sobre el hombro derecho y atillo anudado de tela con dos puntas claras.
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
    "z_cadera": 0.90,
    "z_columna": 1.09,
    "z_pecho": 1.29,
    "z_hombro": 1.47,
    "z_cuello": 1.54,
    "z_cabeza": 1.63,
    "z_coronilla": 1.84,
    "ancho_cadera": 0.128,
    "z_rodilla": 0.48,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.228,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.15,
    "con_objeto_i": True,
    "con_pelo": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.73))
    radios_cab = (0.094, 0.106, 0.116)
    arm, j = crear_armadura_m5("VecinaFachada", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("VecinaFachada_Malla")

    # Piernas largas y estrechas con botines urbanos.
    c.anadir_pierna_canonica(j, "D", 0.080, 0.066, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.058, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.080, 0.066, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.058, altura_bota=0.14)

    # Abrigo acampanado amplio con vuelo sesgado marcado (totalmente distinto de la bata recta de #1!).
    c.anadir_loft([
        {"centro": (0.02, 0.02, 0.44), "rx": 0.345, "ry": 0.255, "rot": (0.06, 0.14, 0.0), "pliegues": (6, 0.06, 0.5),
         "pesos": [("Faldilla", 0.80), ("Cadera", 0.20)]},
        {"centro": (0.01, 0.01, 0.78), "rx": 0.265, "ry": 0.200, "pesos": [("Faldilla", 0.35), ("Cadera", 0.65)]},
        {"centro": (0.0, 0.00, 1.12), "rx": 0.215, "ry": 0.165, "pesos": [("Columna", 0.55), ("Pecho", 0.45)]},
        {"centro": (0.0, -0.01, 1.44), "rx": 0.228, "ry": 0.155, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.56), "rx": 0.148, "ry": 0.130, "pesos": [("Pecho", 0.45), ("Cuello", 0.55)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=508)

    # Chal envuelto asimétrico con punta cayendo por el pecho-hombro derecho (-X) en diagonal.
    c.anadir_loft([
        {"centro": (-0.16, -0.18, 1.00), "rx": 0.095, "ry": 0.028, "rot": (0.14, 0.28, -0.10), "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (-0.12, -0.16, 1.28), "rx": 0.165, "ry": 0.058, "rot": (0.08, 0.18, 0.0), "pesos": [("Pecho", 1.0)]},
        {"centro": (0.0, 0.04, 1.48), "rx": 0.240, "ry": 0.165, "rot": (0.0, 0.10, 0.0), "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
    ], segmentos=10, mat_idx=MAT_SECUNDARIA, cerrar_abajo=True, cerrar_arriba=True)

    # Cuello + cabeza + MELENA MEDIA BARRIDA A UN SOLO LADO (-X) sobre el hombro derecho.
    anadir_cuello_estandar(c, 1.52, 1.63, 0.050, 0.046)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.02)
    c.anadir_loft([
        {"centro": centro_cab + Vector((-0.11, 0.04, -0.22)), "rx": 0.085, "ry": 0.085, "rot": (0.06, 0.26, 0.0), "pliegues": (5, 0.10, 0.3),
         "pesos": [("Pelo", 0.85), ("Pecho", 0.15)]},
        {"centro": centro_cab + Vector((-0.07, 0.04, -0.06)), "rx": 0.125, "ry": 0.120, "rot": (0.02, 0.18, 0.0), "pliegues": (5, 0.07, 0.8),
         "pesos": [("Cabeza", 0.55), ("Pelo", 0.45)]},
        {"centro": centro_cab + Vector((-0.02, 0.02, 0.07)), "rx": 0.118, "ry": 0.124, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.01, 0.135)), "rx": 0.072, "ry": 0.080, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OSCURO, cerrar_abajo=False, ruido=0.008, semilla=58)

    # Brazos en manga sobria suave y manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.062, 0.048, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.062, 0.048, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.74)

    # Objeto.I: ATILLO ANUDADO DE TELA CON DOS OREJAS / PUNTAS CLARAS EN V (colgado más alto y despegado, cero bulto informe!).
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"] + Vector((0.08, -0.02, -0.04))
    # Dos orejas/puntas nítidas del nudo sobresaliendo arriba en V a los lados de la mano.
    c.anadir_tubo([o + Vector((-0.01, 0.0, 0.0)), o + Vector((-0.09, -0.02, 0.10)), o + Vector((-0.14, -0.03, 0.14))],
                  [0.022, 0.034, 0.014], [po] * 3, segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.45)
    c.anadir_tubo([o + Vector((0.01, 0.0, 0.0)), o + Vector((0.10, 0.02, 0.11)), o + Vector((0.16, 0.03, 0.15))],
                  [0.022, 0.034, 0.014], [po] * 3, segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.45)
    # Cuello del nudo + bulto redondo recogido arriba (cerca de la mano, no cayendo hasta la rodilla!).
    c.anadir_loft([
        {"centro": o + Vector((0.01, 0.0, 0.00)), "rx": 0.036, "ry": 0.038, "pesos": po},
        {"centro": o + Vector((0.02, 0.0, -0.08)), "rx": 0.095, "ry": 0.090, "pliegues": (5, 0.07, 0.3), "pesos": po},
        {"centro": o + Vector((0.02, 0.0, -0.19)), "rx": 0.145, "ry": 0.130, "pliegues": (5, 0.08, 0.8), "pesos": po},
        {"centro": o + Vector((0.02, 0.0, -0.26)), "rx": 0.085, "ry": 0.078, "pesos": po},
    ], segmentos=10, mat_idx=MAT_OBJETO, ruido=0.007, semilla=580)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "VecinaFachada")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
