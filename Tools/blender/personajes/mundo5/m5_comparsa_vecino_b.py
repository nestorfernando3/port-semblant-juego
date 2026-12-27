"""
Vecino en la tarima (ComparsaVecinoB.fbx, idPersona: comparsa-vecino-b).
Mundo 5 · Desarrollo (vecino alto sobre la tarima leyendo el folleto a medio vestir).
Dibujos: City Lights (espalda alta monumental) e Is it gone (abrigo caído en diagonal).
Estatura ~1,94 m: hombre alto y corpulento con gabardina ligera puesta a medias (solo brazo derecho
metido, lado izquierdo cayendo en capa diagonal larga) y cabeza despejada con ApoyoMascara
(SIN máscara modelada).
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
    "z_cadera": 0.96,
    "z_columna": 1.16,
    "z_pecho": 1.38,
    "z_hombro": 1.56,
    "z_cuello": 1.63,
    "z_cabeza": 1.72,
    "z_coronilla": 1.94,
    "ancho_cadera": 0.148,
    "z_rodilla": 0.51,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.280,
    "largo_brazo": 0.33,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.16,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.82))
    radios_cab = (0.100, 0.112, 0.116)
    arm, j = crear_armadura_m5("ComparsaVecinoB", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("ComparsaVecinoB_Malla")

    # Pantalón recto largo y botas urbanas sólidas.
    c.anadir_pierna_canonica(j, "D", 0.104, 0.088, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.072, altura_bota=0.15)
    c.anadir_pierna_canonica(j, "I", 0.104, 0.088, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.072, altura_bota=0.15)

    # Camisa interior + sobretodo/gabardina a medio vestir en caída diagonal MUY pronunciada hacia +X (capa asimétrica).
    c.anadir_loft([
        {"centro": (0.0, 0.0, 0.92), "rx": 0.23, "ry": 0.18, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.0, 1.24), "rx": 0.26, "ry": 0.19, "pesos": [("Columna", 0.45), ("Pecho", 0.55)]},
        {"centro": (0.0, -0.01, 1.54), "rx": 0.28, "ry": 0.18, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.64), "rx": 0.15, "ry": 0.125, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False)

    # Sobretodo largo ladeado cubriendo el hombro izquierdo (+X) y bajando en faldón sesgado hasta la rodilla!
    c.anadir_loft([
        {"centro": (0.14, 0.06, 0.50), "rx": 0.30, "ry": 0.20, "rot": (0.12, -0.34, 0.0), "pliegues": (5, 0.07, 0.4),
         "pesos": [("Faldilla", 0.80), ("Cadera", 0.20)]},
        {"centro": (0.10, 0.04, 0.92), "rx": 0.32, "ry": 0.22, "rot": (0.08, -0.22, 0.0), "pesos": [("Cadera", 0.50), ("Columna", 0.50)]},
        {"centro": (0.06, 0.02, 1.34), "rx": 0.32, "ry": 0.22, "rot": (0.04, -0.14, 0.0), "pesos": [("Columna", 0.30), ("Pecho", 0.70)]},
        {"centro": (0.04, 0.00, 1.58), "rx": 0.29, "ry": 0.19, "rot": (0.0, -0.10, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.008, semilla=506)

    # Cuello + cabeza despejada de pelo corto plano (frente libre para ApoyoMascara, SIN máscara modelada!).
    anadir_cuello_estandar(c, 1.61, 1.73, 0.062, 0.056)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.04)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.03, 0.025)), (0.101, 0.110, 0.100), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)

    # Brazo derecho metido en la manga larga del sobretodo; brazo izquierdo en manga de camisa con manos orgánicas.
    anadir_brazo_organico(c, j, "D", 0.080, 0.064, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.28, puño_ancho=1.22)
    anadir_brazo_organico(c, j, "I", 0.070, 0.054, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.34, curva_mano=0.60)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "ComparsaVecinoB")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
