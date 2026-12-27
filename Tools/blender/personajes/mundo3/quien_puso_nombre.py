"""
Quien puso el nombre (QuienPusoNombre.fbx) — Mundo 3: El Pasaje (idPersona: quien-puso-nombre).
Referencia principal: «Is it gone» (ig-is-it-gone.png) y «City lights» (ig-city-lights.png):
rotulista alto y elegante en contrapposto con copete engominado, americana de hombros suaves,
pincel separado hacia fuera (sin atravesar visualmente la clavícula) y gran escuadra triangular
hueca engrosada para lectura impecable en 3/4, perfil y 15 m. Estatura ~1,92 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M3 = os.path.dirname(os.path.abspath(__file__))
if DIR_M3 not in sys.path:
    sys.path.insert(0, DIR_M3)

from comun_m3 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo3, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M3,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.92,
    "z_columna": 1.13,
    "z_pecho": 1.35,
    "z_hombro": 1.50,
    "z_cuello": 1.59,
    "z_cabeza": 1.70,
    "z_coronilla": 1.93,
    "ancho_cadera": 0.122,
    "z_rodilla": 0.49,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.222,
    "largo_brazo": 0.33,
    "largo_antebrazo": 0.30,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_objeto_i": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.81))
    radios_cab = (0.106, 0.124, 0.138)
    arm, j = crear_armadura_mundo3("QuienPusoNombre", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienPusoNombre_Malla")

    # Pantalón recto entallado y zapatos alargados de pasaje.
    c.anadir_pierna_canonica(j, "D", 0.078, 0.064, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.23, ancho_pie=0.058, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.078, 0.064, 0.050, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.23, ancho_pie=0.058, altura_bota=0.10)

    # Americana de rotulista con cintura limpia y caída suave en hombros.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.74), "rx": 0.220, "ry": 0.160, "rot": (0.05, 0.0, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.06), "rx": 0.165, "ry": 0.125, "pesos": [("Columna", 0.8), ("Cadera", 0.2)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.222, "ry": 0.145, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.48), "rx": 0.172, "ry": 0.122, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.58), "rx": 0.088, "ry": 0.080, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.004, semilla=161)

    # Solapas largas de americana.
    c.anadir_tubo([(-0.06, -0.14, 1.18), (-0.09, -0.14, 1.44), (-0.04, -0.10, 1.54)], [0.022, 0.026, 0.014], [[("Pecho", 1.0)]] * 3, segmentos=5, mat_idx=MAT_SECUNDARIA)
    c.anadir_tubo([(0.06, -0.14, 1.18), (0.09, -0.14, 1.44), (0.04, -0.10, 1.54)], [0.022, 0.026, 0.014], [[("Pecho", 1.0)]] * 3, segmentos=5, mat_idx=MAT_SECUNDARIA)

    # Cuello largo + cabeza afilada + copete alto engominado + trazo largo.
    c.anadir_tubo(
        [(0.0, -0.01, 1.52), (0.0, -0.02, 1.70)],
        [0.052, 0.046], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    def def_cab(lx, ly, lz, th, ph):
        f = 0.86 if lz < -0.02 else 1.02
        return lx * f, ly, lz
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO, deformar=def_cab)
    c.anadir_loft([
        {"centro": (0.0, -0.02, 1.90), "rx": 0.105, "ry": 0.130, "rot": (-0.25, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.0, -0.08, 2.00), "rx": 0.082, "ry": 0.118, "rot": (-0.35, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.0, -0.11, 2.05), "rx": 0.040, "ry": 0.062, "rot": (-0.40, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=10, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="largo", escala=1.06)

    # Brazos en manga larga y manos precisas de rotulista.
    c.anadir_brazo_canonico(j, "D", 0.058, 0.045, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.35)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.045, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.65)

    # Objeto.D: Pincel de rotulista proyectado hacia fuera (sin atravesar el pecho ni la clavícula!).
    pd = j["dedos_d"]
    c.anadir_tubo(
        [pd + Vector((0.04, 0.02, 0.02)), pd + Vector((-0.26, -0.22, 0.06))],
        [0.022, 0.012], [[("Objeto.D", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OSCURO,
    )

    # Objeto.I: Gran escuadra triangular hueca engrosada (r = 0.036) para máxima legibilidad a 15 m.
    pi = j["dedos_i"]
    v0 = pi + Vector((0.0, 0.0, -0.04))
    v1 = pi + Vector((0.36, 0.18, -0.04))
    v2 = pi + Vector((0.02, 0.02, 0.44))
    c.anadir_tubo([v0, v1], [0.036, 0.036], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO, aplastamiento=0.48)
    c.anadir_tubo([v1, v2], [0.036, 0.036], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO, aplastamiento=0.48)
    c.anadir_tubo([v2, v0], [0.036, 0.036], [[("Objeto.I", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO, aplastamiento=0.48)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M3, "QuienPusoNombre.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
