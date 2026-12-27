"""
Trabajador de la grúa B (TrabajadorGruaB.fbx, idPersona: trabajador-grua-b).
Mundo 4 · Desarrollo (respaldo del nombre propio La Garúa).
Dibujos: Baile (inclinación elástica, piernas abiertas) y Cuerpo y noche (tensión de carga).
Estatura ~1,54 m: joven enganchador ágil y compacto, sudadera de trabajo con capucha abultada
caída en la nuca, pantalón cargo con rodilleras y aro grande de cable de acero con gancho.
"""

import os
import sys
import math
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
    "z_cadera": 0.72,
    "z_columna": 0.90,
    "z_pecho": 1.07,
    "z_hombro": 1.21,
    "z_cuello": 1.26,
    "z_cabeza": 1.34,
    "z_coronilla": 1.54,
    "ancho_cadera": 0.145,
    "z_rodilla": 0.40,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.228,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.43))
    radios_cab = (0.096, 0.106, 0.110)
    arm, j = crear_armadura_m4("TrabajadorGruaB", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("TrabajadorGruaB_Malla")

    # Pantalón cargo con UN único bolsillo lateral abultado asimétrico en el muslo izquierdo (+X).
    c.anadir_pierna_canonica(j, "D", 0.104, 0.092, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.104, 0.092, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.14)
    c.anadir_ovoide((0.245, -0.01, 0.56), (0.056, 0.090, 0.105), pesos=[("Muslo.I", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_SECUNDARIA)

    # Sudadera corta de trabajo holgada con gran capucha abultada caída en la nuca (sin tapar cabeza).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.68), "rx": 0.23, "ry": 0.18, "rot": (0.05, -0.10, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.92), "rx": 0.24, "ry": 0.19, "pesos": [("Columna", 0.70), ("Pecho", 0.30)]},
        {"centro": (0.0, -0.01, 1.16), "rx": 0.24, "ry": 0.18, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.27), "rx": 0.15, "ry": 0.13, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.007, semilla=407)

    # Capucha caída y doblada detrás del cuello (perfil de espalda muy reconocible).
    c.anadir_ovoide((0.0, 0.16, 1.23), (0.175, 0.120, 0.105), rot=(0.35, 0.0, 0.0), pesos=[("Pecho", 0.75), ("Cuello", 0.25)], seg_u=10, seg_v=7, mat_idx=MAT_PRENDA, ruido=0.008, semilla=47)

    # Cuello + cabeza con corte muy corto y cresta breve centrada.
    anadir_cuello_estandar(c, 1.24, 1.34, 0.054, 0.048)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=0.98)
    c.anadir_tubo(
        [centro_cab + Vector((0.0, -0.06, 0.105)), centro_cab + Vector((0.0, 0.00, 0.132)), centro_cab + Vector((0.0, 0.08, 0.100))],
        [0.024, 0.036, 0.028], [[("Cabeza", 1.0)]] * 3, segmentos=6, mat_idx=MAT_OSCURO,
    )

    # Brazos ágiles con hombros suaves y manos orgánicas de maniobra.
    anadir_brazo_organico(c, j, "D", 0.068, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.76)
    anadir_brazo_organico(c, j, "I", 0.068, 0.054, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.36, curva_mano=0.22)

    # Objeto.D: LAZO / ROLLO ANULAR DE CABLE DE ACERO CON GANCHO agarrado directo por la palma
    # (compacto en altura para que el garfio jamás atraviese el suelo al agacharse).
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    centro_aro = o + Vector((-0.01, -0.01, -0.145))
    pts_aro = []
    n_seg = 16
    for i in range(n_seg + 1):
        ang = (2.0 * math.pi * i) / n_seg
        lx = math.cos(ang) * 0.145
        lz = math.sin(ang) * 0.155
        pts_aro.append(centro_aro + Vector((lx * 0.86, lx * 0.50, lz)))
    c.anadir_tubo(pts_aro, [0.024] * len(pts_aro), [po] * len(pts_aro), segmentos=6, mat_idx=MAT_OBJETO, cerrar_inicio=False, cerrar_fin=False)
    # Gancho forjado colgando en la base del aro (siempre sobre z = 0 en ambas poses).
    p_g = centro_aro + Vector((0.0, 0.0, -0.155))
    c.anadir_tubo(
        [p_g, p_g + Vector((0.0, 0.0, -0.065)), p_g + Vector((-0.055, -0.035, -0.105)), p_g + Vector((-0.090, -0.045, -0.045))],
        [0.020, 0.022, 0.020, 0.013], [po] * 4, segmentos=5, mat_idx=MAT_OSCURO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "TrabajadorGruaB")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
