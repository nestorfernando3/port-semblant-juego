"""
Respaldo de Port-Semblant (RespaldoPortSemblant.fbx, idPersona: respaldo-port-semblant).
Mundo 4 · Signo clave (respaldo del nombre oficial Port-Semblant).
Dibujos: City Lights (verticalidad urbana neta) e Is it gone (tira frontal y sobriedad).
Estatura ~1,84 m: hombre mayor delgado y anguloso, abrigo recto tres cuartos de oficina técnica,
boina plana ladeada, bufanda corta colgando al frente y tubo largo de planos.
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
    "z_columna": 1.09,
    "z_pecho": 1.28,
    "z_hombro": 1.46,
    "z_cuello": 1.52,
    "z_cabeza": 1.62,
    "z_coronilla": 1.84,
    "ancho_cadera": 0.120,
    "z_rodilla": 0.47,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.232,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.28,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.71))
    radios_cab = (0.092, 0.112, 0.118)
    arm, j = crear_armadura_m4("RespaldoPortSemblant", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoPortSemblant_Malla")

    # Piernas delgadas en pantalón estrecho y zapatos alargados.
    c.anadir_pierna_canonica(j, "D", 0.082, 0.068, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.058, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.082, 0.068, 0.054, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.058, altura_bota=0.11)

    # Abrigo largo hasta media pantorrilla con vuelo asimétrico marcado (separado por completo de #9).
    c.anadir_loft([
        {"centro": (0.02, 0.02, 0.44), "rx": 0.275, "ry": 0.195, "rot": (0.06, -0.14, 0.0), "pliegues": (5, 0.05, 0.2),
         "pesos": [("Faldilla", 0.78), ("Cadera", 0.22)]},
        {"centro": (0.01, 0.01, 0.74), "rx": 0.245, "ry": 0.175, "pesos": [("Faldilla", 0.35), ("Cadera", 0.65)]},
        {"centro": (0.0, 0.00, 1.04), "rx": 0.215, "ry": 0.160, "pesos": [("Cadera", 0.40), ("Columna", 0.60)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.225, "ry": 0.162, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.44), "rx": 0.232, "ry": 0.150, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.53), "rx": 0.142, "ry": 0.120, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=403)

    # Bufanda larga con cola saliendo al aire hacia el costado izquierdo (+X) en espacio negativo.
    c.anadir_tubo(
        [(0.22, -0.08, 0.84), (0.16, -0.14, 1.14), (0.08, -0.15, 1.46), (-0.06, 0.09, 1.52), (-0.09, -0.14, 1.46)],
        [0.052, 0.048, 0.044, 0.046, 0.038],
        [[("Faldilla", 0.7), ("Cadera", 0.3)], [("Columna", 0.7), ("Cadera", 0.3)], [("Pecho", 1.0)], [("Pecho", 0.7), ("Cuello", 0.3)], [("Pecho", 1.0)]],
        segmentos=6, mat_idx=MAT_SECUNDARIA, aplastamiento=0.40,
    )

    # Cuello + cabeza angulosa + BOINA AMPLIA MUY LADEADA (perfil inclinado grande inconfundible).
    anadir_cuello_estandar(c, 1.50, 1.62, 0.052, 0.048)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.02)

    c.anadir_loft([
        {"centro": centro_cab + Vector((0.00, 0.00, 0.065)), "rx": 0.102, "ry": 0.114, "rot": (0.06, 0.28, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.072, 0.01, 0.108)), "rx": 0.195, "ry": 0.180, "rot": (0.08, 0.34, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.084, 0.01, 0.132)), "rx": 0.145, "ry": 0.135, "rot": (0.08, 0.34, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.065, 0.01, 0.148)), "rx": 0.028, "ry": 0.028, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OSCURO)

    # Brazos en manga sobria con hombros suaves y manos largas orgánicas.
    anadir_brazo_organico(c, j, "D", 0.062, 0.050, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.28, curva_mano=0.72)
    anadir_brazo_organico(c, j, "I", 0.062, 0.050, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.30, curva_mano=0.28)

    # Objeto.D: TUBO / ROLLO LARGO DE PLANOS DE ARQUITECTURA pasando directo por la palma.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    eje = Vector((-0.42, -0.52, 0.74)).normalized()
    p0 = o - eje * 0.26
    p1 = o + eje * 0.42
    c.anadir_tubo([p0, o, p1], [0.042, 0.043, 0.044], [po] * 3, segmentos=9, mat_idx=MAT_OBJETO)
    # Tapa oscura en ambos extremos y cinta central.
    c.anadir_tubo([p0 - eje * 0.03, p0 + eje * 0.03], [0.046, 0.046], [po] * 2, segmentos=9, mat_idx=MAT_OSCURO)
    c.anadir_tubo([p1 - eje * 0.03, p1 + eje * 0.03], [0.048, 0.048], [po] * 2, segmentos=9, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoPortSemblant")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
