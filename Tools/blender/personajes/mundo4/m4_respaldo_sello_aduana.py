"""
Respaldo de aduana (RespaldoSelloAduana.fbx, idPersona: respaldo-sello-aduana).
Mundo 4 · Relectura (respaldo del sello Produit de France).
Dibujos: Is it gone (abrigo pesado de hombros vencidos) y City Lights (rigor de uniforme).
Estatura ~1,90 m: inspector mayor alto de barriga ovalada prominente (silueta única),
gabardina corta abombada al frente, gorra rígida de plato de aduana y sello grande con perilla.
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
    "z_cadera": 0.90,
    "z_columna": 1.12,
    "z_pecho": 1.34,
    "z_hombro": 1.50,
    "z_cuello": 1.57,
    "z_cabeza": 1.66,
    "z_coronilla": 1.90,
    "ancho_cadera": 0.165,
    "z_rodilla": 0.48,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.265,
    "largo_brazo": 0.31,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.02, 1.76))
    radios_cab = (0.108, 0.118, 0.114)
    arm, j = crear_armadura_m4("RespaldoSelloAduana", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoSelloAduana_Malla")

    # Piernas relativamente finas sosteniendo un torso ovalado pesado (contraste expresivo de proporción).
    c.anadir_pierna_canonica(j, "D", 0.098, 0.082, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.072, altura_bota=0.13)
    c.anadir_pierna_canonica(j, "I", 0.098, 0.082, 0.066, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.072, altura_bota=0.13)

    # Gabardina corta abombada con hombros suavemente vencidos (Is it gone) sobre barriga ovalada pronunciada.
    c.anadir_loft([
        {"centro": (0.0, -0.04, 0.68), "rx": 0.30, "ry": 0.28, "rot": (0.05, 0.08, 0.0), "pliegues": (4, 0.04, 0.3),
         "pesos": [("Faldilla", 0.55), ("Cadera", 0.45)]},
        {"centro": (0.0, -0.09, 0.98), "rx": 0.35, "ry": 0.33, "pesos": [("Cadera", 0.45), ("Columna", 0.55)]},
        {"centro": (0.0, -0.06, 1.24), "rx": 0.31, "ry": 0.27, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.46), "rx": 0.235, "ry": 0.18, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.58), "rx": 0.145, "ry": 0.125, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=412)

    # Cuello corto + cabeza ancha + GORRA RÍGIDA DE PLATO DE ADUANA (disco superior ancho y plano + visera corta).
    anadir_cuello_estandar(c, 1.55, 1.66, 0.070, 0.064)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.08)

    # Banda cilíndrica + plato ancho circular plano arriba + visera corta rígida.
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, 0.0, 0.055)), "rx": 0.112, "ry": 0.122, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.0, 0.095)), "rx": 0.115, "ry": 0.125, "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, -0.01, 0.145)), "rx": 0.168, "ry": 0.175, "rot": (-0.08, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, -0.01, 0.162)), "rx": 0.158, "ry": 0.165, "rot": (-0.08, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, -0.11, 0.052)), "rx": 0.095, "ry": 0.018, "rot": (0.28, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, -0.19, 0.028)), "rx": 0.072, "ry": 0.012, "rot": (0.28, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=8, mat_idx=MAT_TINTA)

    # Brazos sólidos con hombros suaves vencidos y manos grandes orgánicas.
    anadir_brazo_organico(c, j, "D", 0.074, 0.060, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.76)
    anadir_brazo_organico(c, j, "I", 0.074, 0.060, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.45)

    # Objeto.D: GRAN SELLO DE ADUANA EN CAMPANA / RELOJ DE ARENA (1.6x mayor: gran perilla + cuello fino + base gruesa).
    po = [("Objeto.D", 1.0)]
    o = j["dedos_d"] + Vector((-0.03, -0.04, -0.03))
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.22)), "rx": 0.185, "ry": 0.105, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, -0.14)), "rx": 0.185, "ry": 0.105, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, -0.06)), "rx": 0.056, "ry": 0.056, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.05)), "rx": 0.032, "ry": 0.032, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.14)), "rx": 0.088, "ry": 0.088, "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.21)), "rx": 0.038, "ry": 0.038, "pesos": po},
    ], segmentos=10, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoSelloAduana")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
