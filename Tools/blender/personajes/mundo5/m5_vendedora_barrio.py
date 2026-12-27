"""
Vendedora de postales (VendedoraBarrio.fbx, idPersona: vendedora-barrio).
Mundo 5 · Relectura opcional (la postal del Pasaje releída en su taller nocturno).
Cuidado explícito del encargo: la pose impresa es un encargo ajeno; su gesto propio la muestra
trabajando y decidiendo. Sin caricatura, sin pañuelo/delantal/falda folclórica ni pértiga.
Dibujos: Muerte y mano (manos decididas) y Paisaje cuerpo (porte erguido y firme).
Estatura ~1,70 m: camisa actual de taller con mangas dobladas, chaleco corto estructurado de trabajo,
pantalón amplio de lona, cabello natural recogido en corona trenzada alta y bastidor/marco de madera
hueco en la mano derecha (con el que ella misma decide qué entra en el cuadro).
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
    "z_cadera": 0.84,
    "z_columna": 1.02,
    "z_pecho": 1.21,
    "z_hombro": 1.37,
    "z_cuello": 1.44,
    "z_cabeza": 1.52,
    "z_coronilla": 1.70,
    "ancho_cadera": 0.140,
    "z_rodilla": 0.44,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.238,
    "largo_brazo": 0.28,
    "largo_antebrazo": 0.26,
    "largo_mano": 0.16,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.61))
    radios_cab = (0.095, 0.108, 0.114)
    arm, j = crear_armadura_m5("VendedoraBarrio", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("VendedoraBarrio_Malla")

    # Pantalón recto ancho de taller de lona y botas bajas urbanas firmes (cero cliché folclórico).
    c.anadir_pierna_canonica(j, "D", 0.104, 0.094, 0.074, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.104, 0.094, 0.074, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.14)

    # Camisa de taller de cuello abierto + chaleco estructurado corto de hombros netos y corte diagonal en el bajo.
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.78), "rx": 0.220, "ry": 0.170, "rot": (0.04, 0.08, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.02), "rx": 0.212, "ry": 0.165, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.246, "ry": 0.172, "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.38), "rx": 0.240, "ry": 0.160, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.46), "rx": 0.135, "ry": 0.115, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=509)

    # Cuello de camisa abierto con solapas firmes.
    c.anadir_tubo([(-0.08, -0.14, 1.34), (-0.11, -0.10, 1.44), (0.0, 0.09, 1.48), (0.11, -0.10, 1.44), (0.08, -0.14, 1.34)],
                  [0.022, 0.026, 0.028, 0.026, 0.022], [[("Pecho", 1.0)]] * 5, segmentos=5, mat_idx=MAT_SECUNDARIA)

    # Cuello erguido + cabeza firme + recogido natural en corona alta limpia (sin pañuelo ni adorno de postal!).
    anadir_cuello_estandar(c, 1.42, 1.53, 0.052, 0.048)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.04)
    # Recogido natural trenzado redondeado hacia atrás-arriba (suave y orgánico, jamás parece gorra kepi!).
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.025, 0.03)), (0.100, 0.110, 0.102), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(
        centro_cab + Vector((0.0, 0.085, 0.095)), (0.094, 0.096, 0.086),
        rot=(-0.38, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7,
        mat_idx=MAT_OSCURO, ruido=0.007, semilla=59,
    )

    # Brazos con mangas de camisa dobladas suaves y MANOS FIRMES orgánicas (Muerte y mano).
    anadir_brazo_organico(c, j, "D", 0.070, 0.054, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.68, puño_ancho=1.18)
    anadir_brazo_organico(c, j, "I", 0.070, 0.054, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.30, puño_ancho=1.18)

    # Objeto.D: GRAN BASTIDOR / MARCO HUECO DE MADERA EN PLANO FRONTAL XZ (sujeto en la esquina por la palma derecha).
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    # Marco vacío de 0.38 x 0.32 m estrictamente en el plano frontal XZ (cero giro de canto!).
    p00 = o + Vector((0.01, 0.0, -0.01))
    p10 = p00 + Vector((-0.38, 0.0, 0.0))
    p11 = p10 + Vector((0.0, 0.0, 0.32))
    p01 = p00 + Vector((0.0, 0.0, 0.32))
    for a, b in ((p00, p10), (p10, p11), (p11, p01), (p01, p00)):
        c.anadir_tubo([a, b], [(0.024, 0.016), (0.024, 0.016)], [po] * 2, segmentos=5, mat_idx=MAT_OBJETO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "VendedoraBarrio")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
