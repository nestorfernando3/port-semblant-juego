"""
Quien seca el pescado (QuienSeca.fbx).
Referencia principal: «Is it gone» (abrigo-campana de hombros caídos, cuello largo, cabeza ladeada)
y «Muerte y mano» (manos grandes expresivas). Estatura ~2,00 m.
"""

import math
import os
import sys
from mathutils import Vector, Euler

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun import (
    ConstructorMalla, limpiar_escena, crear_armadura_canonica, vincular_armadura, exportar_fbx,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.96,
    "z_columna": 1.15,
    "z_pecho": 1.36,
    "z_hombro": 1.54,
    "z_cuello": 1.60,
    "z_cabeza": 1.80,
    "z_coronilla": 2.02,
    "ancho_cadera": 0.125,
    "z_rodilla": 0.50,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.225,
    "largo_brazo": 0.34,
    "largo_antebrazo": 0.31,
    "largo_mano": 0.17,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def anadir_pez_seco(c, origen, largo=0.40, ancho=0.098, giro_z=0.0):
    """Pescado abierto colgado de la cola por un cordel: legible a 15 m."""
    o = Vector(origen)
    m = Euler((0.04, 0.0, giro_z), "XYZ").to_matrix()
    pesos = [("Objeto.D", 1.0)]
    p_cuerda = o + m @ Vector((0.0, 0.0, -0.055))
    p_nudo = p_cuerda + m @ Vector((0.0, 0.0, -0.048))
    c.anadir_tubo([o, p_cuerda], [0.007, 0.007], [pesos] * 2, segmentos=5, mat_idx=MAT_TINTA)
    # Cola en V recortada.
    c.anadir_tubo([p_nudo, p_cuerda + m @ Vector((-ancho * 0.78, 0.0, 0.015))], [0.016, 0.009], [pesos] * 2, segmentos=5, mat_idx=MAT_OBJETO)
    c.anadir_tubo([p_nudo, p_cuerda + m @ Vector((ancho * 0.78, 0.0, 0.015))], [0.016, 0.009], [pesos] * 2, segmentos=5, mat_idx=MAT_OBJETO)
    # Cuerpo abierto y plano del pescado salado.
    anillos = [
        {"centro": p_nudo, "rx": ancho * 0.24, "ry": 0.018, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.30)), "rx": ancho * 0.86, "ry": 0.026, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.62)), "rx": ancho * 1.00, "ry": 0.028, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.88)), "rx": ancho * 0.56, "ry": 0.022, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
        {"centro": p_nudo + m @ Vector((0, 0, -largo)), "rx": ancho * 0.14, "ry": 0.014, "rot": (0.04, 0.0, giro_z), "pesos": pesos},
    ]
    c.anadir_loft(anillos, segmentos=8, mat_idx=MAT_OBJETO)


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("QuienSeca", MEDIDAS)
    c = ConstructorMalla("QuienSeca_Malla")

    # Piernas largas con pantalones de trabajo y botas bajas direccionales.
    c.anadir_pierna_canonica(j, "D", 0.088, 0.072, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.062, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.088, 0.072, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.062, altura_bota=0.14)

    # Camisa interior larga visible por la abertura delantera (guiño sobrio a Is it gone).
    c.anadir_loft([
        {"centro": (0.0, -0.02, 0.90), "rx": 0.16, "ry": 0.12, "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.03, 1.24), "rx": 0.16, "ry": 0.12, "pesos": [("Columna", 0.5), ("Pecho", 0.5)]},
        {"centro": (0.0, -0.04, 1.56), "rx": 0.15, "ry": 0.11, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
    ], segmentos=10, mat_idx=MAT_SECUNDARIA)

    # Gabán largo de trabajo en campana con hombros caídos asimétricos y bajo SESGADO (nunca recto horizontal).
    def forma_gaban(ang, rx, ry):
        onda = 1.0 + math.sin(ang * 4.0 + 0.6) * 0.07 + math.cos(ang * 3.0 - 0.3) * 0.05
        # Ligera apertura frontal suave para que se lea la camisa interior.
        x = math.cos(ang) * rx * onda
        y = math.sin(ang) * ry * onda
        return x, y

    c.anadir_loft([
        {"centro": (0.01, 0.03, 0.44), "rx": 0.29, "ry": 0.22, "rot": (0.08, -0.16, 0.0), "forma": forma_gaban,
         "pesos": [("Faldilla", 0.75), ("Cadera", 0.25)]},
        {"centro": (0.01, 0.02, 0.72), "rx": 0.25, "ry": 0.19, "rot": (0.05, -0.10, 0.0), "forma": forma_gaban,
         "pesos": [("Faldilla", 0.45), ("Cadera", 0.55)]},
        {"centro": (0.00, 0.00, 0.98), "rx": 0.21, "ry": 0.16, "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        {"centro": (0.00, -0.01, 1.22), "rx": 0.21, "ry": 0.15, "pesos": [("Columna", 0.45), ("Pecho", 0.55)]},
        {"centro": (0.01, -0.01, 1.46), "rx": 0.24, "ry": 0.15, "rot": (0.0, 0.09, 0.0), "pesos": [("Pecho", 1.0)]},
        {"centro": (0.01, -0.01, 1.59), "rx": 0.15, "ry": 0.12, "rot": (0.0, 0.07, 0.0), "pesos": [("Pecho", 0.80), ("Cuello", 0.20)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=11)

    # Solapas caídas asimétricas en el cuello del gabán.
    c.anadir_tubo(
        [(0.09, -0.13, 1.44), (0.12, -0.14, 1.57), (0.06, -0.10, 1.62)],
        [0.030, 0.036, 0.018], [[("Pecho", 1.0)]] * 3, segmentos=6, mat_idx=MAT_PRENDA,
    )
    c.anadir_tubo(
        [(-0.08, -0.13, 1.40), (-0.11, -0.14, 1.54), (-0.05, -0.10, 1.60)],
        [0.030, 0.036, 0.018], [[("Pecho", 1.0)]] * 3, segmentos=6, mat_idx=MAT_PRENDA,
    )

    # Cuello largo de grulla (Is it gone) + cabeza ovalada asimétrica + un solo trazo de tinta ceja-nariz.
    c.anadir_tubo(
        [(0.0, -0.01, 1.57), (0.0, -0.02, 1.70), (0.0, -0.03, 1.81)],
        [0.054, 0.045, 0.043],
        [[("Pecho", 0.35), ("Cuello", 0.65)], [("Cuello", 1.0)], [("Cuello", 0.35), ("Cabeza", 0.65)]],
        segmentos=8, mat_idx=MAT_CUERPO,
    )
    centro_cab = Vector((0.0, -0.03, 1.90))
    radios_cab = (0.096, 0.114, 0.134)
    def def_cab(lx, ly, lz, th, ph):
        # Rostro ligeramente más fino en el mentón y cráneo algo ovoide como Is it gone.
        factor = 0.88 if lz < 0 else 1.04
        return lx * factor, ly * (0.94 if lz < -0.04 else 1.0), lz
    c.anadir_ovoide(centro_cab, radios_cab, rot=(0.04, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=9, mat_idx=MAT_CUERPO, deformar=def_cab)
    # Cabello corto moderno ladeado (sin moño de época).
    c.anadir_ovoide(centro_cab + Vector((0.01, 0.03, 0.04)), (0.098, 0.112, 0.098), rot=(-0.22, -0.08, 0.0), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, rot_cabeza=(0.04, 0.0, 0.0), estilo="largo", escala=1.05)

    # Brazos largos con mangas remangadas y MANOS GRANDES expresivas (Muerte y mano).
    c.anadir_brazo_canonico(j, "D", 0.064, 0.048, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.42, curva_mano=0.62, puño_ancho=1.18)
    c.anadir_brazo_canonico(j, "I", 0.064, 0.048, 0.034, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.40, curva_mano=0.28, puño_ancho=1.18)

    # Objeto de oficio en Objeto.D: vara corta de secado proyectada hacia delante-costado (visible en 3/4 y perfil)
    # agarrada en la palma, con dos pescados abiertos colgando en espacio negativo.
    p_agarre = j["dedos_d"]
    p_punta = p_agarre + Vector((-0.48, -0.26, -0.04))
    p_tras = p_agarre + Vector((0.10, 0.05, 0.01))
    c.anadir_tubo([p_tras, p_punta], [0.014, 0.012], [[("Objeto.D", 1.0)]] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    anadir_pez_seco(c, p_agarre.lerp(p_punta, 0.45), largo=0.38, ancho=0.095, giro_z=0.35)
    anadir_pez_seco(c, p_agarre.lerp(p_punta, 0.90), largo=0.44, ancho=0.105, giro_z=-0.25)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "QuienSeca.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
