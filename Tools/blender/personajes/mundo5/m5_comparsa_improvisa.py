"""
Tamborero agachado (ComparsaImprovisa.fbx, idPersona: comparsa-improvisa).
Mundo 5 · Desarrollo (folleto del carnaval, protagonista de improvisación).
Dibujos: Baile (cuerpo en resorte doblado) y Muerte y mano (dos palmas grandes libres).
Estatura ~1,58 m: complexión compacta y elástica, chaleco de trabajo abierto sobre camiseta
con correa de tambor suelta colgando en V por la cadera, cabeza despejada con ApoyoMascara
(SIN máscara modelada) y dos manos grandes expresivas sin folleto.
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
    "z_cadera": 0.74,
    "z_columna": 0.92,
    "z_pecho": 1.10,
    "z_hombro": 1.26,
    "z_cuello": 1.32,
    "z_cabeza": 1.40,
    "z_coronilla": 1.58,
    "ancho_cadera": 0.148,
    "z_rodilla": 0.41,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.236,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.16,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.48))
    radios_cab = (0.096, 0.106, 0.108)
    arm, j = crear_armadura_m5("ComparsaImprovisa", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("ComparsaImprovisa_Malla")

    # Pantalón holgado de trabajo con puño ceñido y zapatillas ligeras.
    c.anadir_pierna_canonica(j, "D", 0.106, 0.098, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.064, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.106, 0.098, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.064, altura_bota=0.10)

    # Camiseta ajustada + chaleco corto abierto de solapas abiertas volando a los lados.
    c.anadir_loft([
        {"centro": (0.0, 0.0, 0.72), "rx": 0.20, "ry": 0.16, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.0, 1.00), "rx": 0.21, "ry": 0.165, "pesos": [("Columna", 0.60), ("Pecho", 0.40)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.24, "ry": 0.17, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.33), "rx": 0.135, "ry": 0.115, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False)

    # Dos faldones asimétricos muy largos y abiertos del chaleco volando en el giro (silueta totalmente distinta de #4!).
    c.anadir_loft([
        {"centro": (-0.28, -0.04, 0.56), "rx": 0.13, "ry": 0.14, "rot": (0.12, 0.34, 0.0), "pesos": [("Faldilla", 0.80), ("Cadera", 0.20)]},
        {"centro": (-0.18, -0.04, 0.92), "rx": 0.13, "ry": 0.15, "rot": (0.06, 0.18, 0.0), "pesos": [("Columna", 0.55), ("Pecho", 0.45)]},
        {"centro": (-0.12, -0.02, 1.26), "rx": 0.11, "ry": 0.14, "pesos": [("Pecho", 1.0)]},
    ], segmentos=8, mat_idx=MAT_PRENDA, cerrar_abajo=False)
    c.anadir_loft([
        {"centro": (0.20, -0.08, 0.68), "rx": 0.11, "ry": 0.13, "rot": (0.08, -0.24, 0.0), "pesos": [("Faldilla", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.14, -0.04, 1.00), "rx": 0.12, "ry": 0.14, "rot": (0.04, -0.10, 0.0), "pesos": [("Columna", 0.50), ("Pecho", 0.50)]},
        {"centro": (0.12, -0.02, 1.26), "rx": 0.11, "ry": 0.14, "pesos": [("Pecho", 1.0)]},
    ], segmentos=8, mat_idx=MAT_PRENDA, cerrar_abajo=False)

    # Correa larga de tambor colgando en gran bucle suelto hacia fuera al costado derecho (-X) en espacio negativo.
    c.anadir_tubo(
        [(0.18, -0.10, 1.28), (0.06, -0.20, 0.96), (-0.24, -0.18, 0.60), (-0.38, -0.02, 0.48), (-0.28, 0.16, 0.78), (0.14, 0.16, 1.26)],
        [0.032] * 6,
        [[("Pecho", 1)], [("Columna", 1)], [("Faldilla", 0.7), ("Cadera", 0.3)], [("Faldilla", 1)], [("Columna", 1)], [("Pecho", 1)]],
        segmentos=6, mat_idx=MAT_OBJETO, aplastamiento=0.38,
    )

    # Cuello + cabeza despejada de pelo recogido muy pegado atrás (frente 100% libre para ApoyoMascara, SIN máscara modelada!).
    anadir_cuello_estandar(c, 1.30, 1.40, 0.054, 0.048)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.0)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.035, 0.015)), (0.097, 0.106, 0.098), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)

    # Brazos descubiertos de manga corta con hombros suaves y DOS MANOS GRANDES orgánicas.
    anadir_brazo_organico(c, j, "D", 0.068, 0.054, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.45, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.068, 0.054, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.45, curva_mano=0.32)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "ComparsaImprovisa")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
