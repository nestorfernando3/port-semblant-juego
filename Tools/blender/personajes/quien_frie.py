"""
Quien lo fríe (QuienFrie.fbx).
Referencia principal: «Staring at the woods» (gran melena escultórica asimétrica cayendo sobre
hombros anchos, reconocible de espaldas y de frente) y «Baile». Estatura ~1,76 m.
Camisa actual de trabajo de manga corta (sin pañuelo ni delantal folclórico) y espumadera ancha.
"""

import math
import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun import (
    ConstructorMalla, limpiar_escena, crear_armadura_canonica, vincular_armadura, exportar_fbx,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.84,
    "z_columna": 1.04,
    "z_pecho": 1.24,
    "z_hombro": 1.40,
    "z_cuello": 1.46,
    "z_cabeza": 1.54,
    "z_coronilla": 1.77,
    "ancho_cadera": 0.148,
    "z_rodilla": 0.45,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.275,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_pelo": True,
}


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("QuienFrie", MEDIDAS)
    c = ConstructorMalla("QuienFrie_Malla")

    # Piernas sólidas en pantalón recto de faena y calzado de trabajo cerrado.
    c.anadir_pierna_canonica(j, "D", 0.110, 0.092, 0.075, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.072, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.110, 0.092, 0.075, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.072, altura_bota=0.12)

    # Camisa de trabajo holgada sin ceñir, hombros fuertes y bajo SESGADO irregular (nunca caja recta).
    c.anadir_loft([
        {"centro": (0.01, 0.01, 0.72), "rx": 0.275, "ry": 0.205, "rot": (0.06, 0.12, 0.0), "pliegues": (5, 0.055, 0.4),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.00, 0.00, 0.98), "rx": 0.250, "ry": 0.185,
         "pesos": [("Cadera", 0.30), ("Columna", 0.70)]},
        {"centro": (0.00, -0.01, 1.24), "rx": 0.285, "ry": 0.195,
         "pesos": [("Columna", 0.30), ("Pecho", 0.70)]},
        {"centro": (0.00, -0.01, 1.39), "rx": 0.275, "ry": 0.175,
         "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.00, -0.01, 1.47), "rx": 0.16, "ry": 0.12,
         "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.007, semilla=31)

    # Cuello + cabeza + rostro de una sola línea de tinta.
    c.anadir_tubo(
        [(0.0, -0.01, 1.42), (0.0, -0.02, 1.54)], [0.064, 0.058],
        [[("Pecho", 0.3), ("Cuello", 0.7)], [("Cuello", 0.4), ("Cabeza", 0.6)]],
        segmentos=8, mat_idx=MAT_CUERPO,
    )
    centro_cab = Vector((0.0, -0.04, 1.63))
    radios_cab = (0.104, 0.114, 0.122)
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=9, mat_idx=MAT_CUERPO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="arco", escala=1.04)

    # GRAN MELENA ESCULTÓRICA ASIMÉTRICA al estilo de «Staring at the woods»:
    # más volumen a la izquierda (+X), borde inferior orgánico irregular cayendo sobre la espalda y hombros.
    c.anadir_loft([
        {"centro": (0.03, 0.08, 1.24), "rx": 0.33, "ry": 0.16, "rot": (0.06, 0.16, 0.0), "pliegues": (7, 0.13, 0.8),
         "pesos": [("Pelo", 0.85), ("Pecho", 0.15)]},
        {"centro": (0.02, 0.07, 1.40), "rx": 0.27, "ry": 0.17, "rot": (0.04, 0.12, 0.0), "pliegues": (6, 0.09, 0.3),
         "pesos": [("Pelo", 0.55), ("Cabeza", 0.45)]},
        {"centro": (0.01, 0.04, 1.58), "rx": 0.20, "ry": 0.17, "rot": (0.02, 0.08, 0.0), "pliegues": (5, 0.06, 1.4),
         "pesos": [("Cabeza", 0.85), ("Pelo", 0.15)]},
        {"centro": (0.00, 0.00, 1.72), "rx": 0.135, "ry": 0.135, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.00, -0.01, 1.78), "rx": 0.055, "ry": 0.055, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=14, mat_idx=MAT_OSCURO, cerrar_abajo=False, ruido=0.011, semilla=33)

    # Brazos de manga corta holgada y manos grandes expresivas (izquierda libre para apartar el vapor).
    c.anadir_brazo_canonico(j, "D", 0.090, 0.066, 0.042, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.70, puño_ancho=1.12)
    c.anadir_brazo_canonico(j, "I", 0.090, 0.066, 0.042, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.34, curva_mano=0.22, puño_ancho=1.12)

    # Objeto de oficio en Objeto.D: ESPUMADERA ANCHA DE MANGO LARGO (pala orientada en 3/4, legible de frente, perfil y a 15 m).
    pesos_o = [("Objeto.D", 1.0)]
    p_mano = j["dedos_d"]
    eje = Vector((-0.58, -0.76, -0.28)).normalized()
    m0 = p_mano - eje * 0.14
    m1 = p_mano + eje * 0.56
    c.anadir_tubo([m0, m1], [0.019, 0.017], [pesos_o] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    # Pala ancha de espumadera con borde cóncavo inclinado 3/4.
    p_pala = m1 + eje * 0.14
    c.anadir_ovoide(p_pala, (0.165, 0.036, 0.155), rot=(0.45, -0.22, 0.52), pesos=pesos_o, seg_u=12, seg_v=6, mat_idx=MAT_OBJETO)
    # Aro exterior fino de tinta para que destaque la cabeza redonda.
    c.anadir_ovoide(p_pala, (0.170, 0.020, 0.160), rot=(0.45, -0.22, 0.52), pesos=pesos_o, seg_u=12, seg_v=4, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "QuienFrie.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
