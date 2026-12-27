"""
Cargador junto al voladizo (AmbMuelleEste.fbx) — Mundo 2 (idPersona: amb-muelle-este).
Referencia principal: «Baile» (ig-baile.png, tensión diagonal viva con contrapeso corporal).
Hombros redondeados suaves (sin bloque recto en cartel), coleta alta atrás y gran polea de carga
con gancho forjado adelantada hacia el frente para recortarse también en el perfil a 82°. Estatura ~1,74 m.
"""

import math
import os
import sys
from mathutils import Vector

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
if DIR_M2 not in sys.path:
    sys.path.insert(0, DIR_M2)

from comun_m2 import (
    ConstructorMalla, limpiar_escena, crear_armadura_mundo2, vincular_armadura, exportar_fbx,
    CARPETA_FBX_M2,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.80,
    "z_columna": 0.99,
    "z_pecho": 1.19,
    "z_hombro": 1.33,
    "z_cuello": 1.42,
    "z_cabeza": 1.52,
    "z_coronilla": 1.75,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.43,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.228,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.15,
    "con_objeto_d": True,
    "con_pelo": True,
}


def construir():
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.64))
    radios_cab = (0.114, 0.124, 0.132)
    arm, j = crear_armadura_mundo2("AmbMuelleEste", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("AmbMuelleEste_Malla")

    # Pantalón ancho de faena y botas de muelle.
    c.anadir_pierna_canonica(j, "D", 0.100, 0.088, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.15)
    c.anadir_pierna_canonica(j, "I", 0.100, 0.088, 0.068, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.15)

    # Camisola de trabajo con hombros suavemente redondeados (cero caja horizontal).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.75), "rx": 0.208, "ry": 0.168, "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 0.99), "rx": 0.222, "ry": 0.174, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.20), "rx": 0.236, "ry": 0.178, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.33), "rx": 0.172, "ry": 0.135, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.42), "rx": 0.092, "ry": 0.084, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=91)

    # Cinturón de carga cruzado en diagonal.
    c.anadir_tubo(
        [(-0.18, -0.15, 0.82), (0.0, -0.17, 1.06), (0.14, -0.13, 1.32), (0.12, 0.12, 1.30), (-0.16, 0.15, 0.82)],
        [0.022] * 5,
        [[("Cadera", 1.0)], [("Columna", 1.0)], [("Pecho", 1.0)], [("Pecho", 1.0)], [("Cadera", 1.0)]],
        segmentos=5, mat_idx=MAT_OSCURO,
    )

    # Cuello + cabeza + coleta limpia atrás + trazo anguloso.
    c.anadir_tubo(
        [(0.0, -0.01, 1.39), (0.0, -0.02, 1.52)],
        [0.058, 0.052], [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=7, mat_idx=MAT_CUERPO,
    )
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide((0.0, 0.02, 1.68), (0.114, 0.120, 0.095), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_tubo(
        [(0.0, 0.08, 1.66), (0.03, 0.20, 1.63), (0.05, 0.29, 1.52), (0.06, 0.31, 1.40)],
        [0.044, 0.054, 0.042, 0.020], [[("Pelo", 1.0)]] * 4, segmentos=7, mat_idx=MAT_OSCURO,
    )
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="anguloso", escala=1.04)

    # Brazos en manga corta y manos recias.
    c.anadir_brazo_canonico(j, "D", 0.072, 0.056, 0.039, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.34, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.072, 0.056, 0.039, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.55)

    # Objeto.D: Gran polea de carga ovalada con argolla superior y gancho forjado abajo.
    pd = j["dedos_d"]
    p_anilla = pd + Vector((-0.02, -0.04, -0.10))
    c.anadir_tubo([pd, p_anilla], [0.020, 0.022], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    c.anadir_ovoide(p_anilla + Vector((0.0, 0.0, -0.17)), (0.145, 0.100, 0.175), rot=(0.0, 0.0, 0.55), pesos=[("Objeto.D", 1.0)], seg_u=12, seg_v=8, mat_idx=MAT_OBJETO)
    p_gan = p_anilla + Vector((0.0, 0.0, -0.34))
    c.anadir_tubo([
        p_gan, p_gan + Vector((0.0, 0.0, -0.10)), p_gan + Vector((-0.10, -0.07, -0.19)),
        p_gan + Vector((-0.15, -0.09, -0.10)), p_gan + Vector((-0.11, -0.07, -0.03)),
    ], [0.024, 0.024, 0.026, 0.022, 0.014], [[("Objeto.D", 1.0)]] * 5, segmentos=6, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.join(CARPETA_FBX_M2, "AmbMuelleEste.fbx")
    return exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
