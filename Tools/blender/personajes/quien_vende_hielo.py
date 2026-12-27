"""
Quien vende hielo (QuienVendeHielo.fbx).
Referencia: «Muerte y mano» (guantes gruesos grandes), «Is it gone» (cuello largo y cabeza ladeada)
y «Luna y paraguas» (silueta vertical definida por el objeto). Estatura ~1,90 m.
Chaleco acolchado de cámara fría, gorra con visera larga, tenazas gruesas mordiendo un bloque de hielo.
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
    "z_cadera": 0.94,
    "z_columna": 1.14,
    "z_pecho": 1.35,
    "z_hombro": 1.52,
    "z_cuello": 1.57,
    "z_cabeza": 1.69,
    "z_coronilla": 1.90,
    "ancho_cadera": 0.138,
    "z_rodilla": 0.50,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.265,
    "largo_brazo": 0.32,
    "largo_antebrazo": 0.29,
    "largo_mano": 0.17,
    "con_objeto_d": True,
}


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("QuienVendeHielo", MEDIDAS)
    c = ConstructorMalla("QuienVendeHielo_Malla")

    # Piernas largas en pantalón de lona y botas pesadas de cámara fría.
    c.anadir_pierna_canonica(j, "D", 0.102, 0.086, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.075, altura_bota=0.18)
    c.anadir_pierna_canonica(j, "I", 0.102, 0.086, 0.072, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.075, altura_bota=0.18)

    # Camisa/sudadera térmica asomando bajo el chaleco con caída orgánica y sesgada.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.85), "rx": 0.22, "ry": 0.17, "rot": (0.06, -0.14, 0.0), "pliegues": (4, 0.05, 0.2),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.06), "rx": 0.21, "ry": 0.16,
         "pesos": [("Cadera", 0.35), ("Columna", 0.65)]},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False)

    # Chaleco acolchado térmico: hombros amplios y costados orgánicos con ligera asimetría (sin bloque plano atrás).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.94), "rx": 0.23, "ry": 0.18, "rot": (0.04, -0.10, 0.0), "pliegues": (5, 0.04, 0.1),
         "pesos": [("Cadera", 0.70), ("Columna", 0.30)]},
        {"centro": (0.0, 0.00, 1.15), "rx": 0.26, "ry": 0.20, "pliegues": (4, 0.03, 0.6),
         "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.38), "rx": 0.285, "ry": 0.205, "rot": (0.0, -0.06, 0.0),
         "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.52), "rx": 0.255, "ry": 0.175, "rot": (0.0, -0.08, 0.0),
         "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        # Cuello acolchado redondeado hacia arriba.
        {"centro": (0.0, 0.00, 1.60), "rx": 0.125, "ry": 0.115,
         "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.007, semilla=41)

    # Cuello + cabeza angulosa + gorra con visera larga (pico claro en frente y perfil).
    c.anadir_tubo(
        [(0.0, -0.01, 1.56), (0.0, -0.03, 1.69)], [0.060, 0.054],
        [[("Cuello", 1.0)], [("Cuello", 0.4), ("Cabeza", 0.6)]], segmentos=8, mat_idx=MAT_CUERPO,
    )
    centro_cab = Vector((0.0, -0.04, 1.78))
    radios_cab = (0.098, 0.114, 0.120)
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="anguloso", escala=1.05)

    # Gorra de trabajo con visera pronunciada ligeramente girada 3/4.
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.01, 0.065)), (0.106, 0.124, 0.072), rot=(0.08, -0.06, -0.22), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": centro_cab + Vector((-0.02, -0.10, 0.045)), "rx": 0.090, "ry": 0.022, "rot": (0.20, -0.06, -0.26), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((-0.07, -0.23, 0.020)), "rx": 0.068, "ry": 0.012, "rot": (0.20, -0.06, -0.26), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=8, mat_idx=MAT_OSCURO)

    # Brazos con mangas térmicas (secundaria) y GUANTES GRUESOS GRANDES (MAT_OSCURO, Muerte y mano).
    c.anadir_brazo_canonico(j, "D", 0.072, 0.056, 0.046, MAT_SECUNDARIA, MAT_SECUNDARIA, MAT_OSCURO, manga_corta=False, escala_mano=1.42, curva_mano=0.76, puño_ancho=1.18)
    c.anadir_brazo_canonico(j, "I", 0.072, 0.056, 0.046, MAT_SECUNDARIA, MAT_SECUNDARIA, MAT_OSCURO, manga_corta=False, escala_mano=1.44, curva_mano=0.45, puño_ancho=1.18)

    # Objeto de oficio en Objeto.D: TENAZAS GRUESAS DE HIERRO mordiendo un BLOQUE ANGULAR DE HIELO,
    # con agarre limpio (sin puntita suelta) y orientado ligeramente en diagonal para leerse también de perfil.
    pesos_o = [("Objeto.D", 1.0)]
    piv = j["dedos_d"] + Vector((-0.04, -0.05, -0.08))
    # Arco limpio de agarre desde la mano al pivote.
    c.anadir_tubo([j["dedos_d"], piv], [0.020, 0.026], [pesos_o] * 2, segmentos=6, mat_idx=MAT_OSCURO)
    # Dos brazos gruesos curvos de las tenazas en plano girado 25 grados.
    ang_t = math.radians(24.0)
    ca, sa = math.cos(ang_t), math.sin(ang_t)
    def r_t(dx, dy, dz):
        return piv + Vector((dx * ca - dy * sa, dx * sa + dy * ca, dz))

    c.anadir_tubo(
        [piv, r_t(-0.22, 0.0, -0.11), r_t(-0.24, 0.0, -0.32), r_t(-0.13, 0.0, -0.38)],
        [0.025, 0.024, 0.022, 0.017], [pesos_o] * 4, segmentos=6, mat_idx=MAT_OSCURO,
    )
    c.anadir_tubo(
        [piv, r_t(0.22, 0.0, -0.11), r_t(0.24, 0.0, -0.32), r_t(0.13, 0.0, -0.38)],
        [0.025, 0.024, 0.022, 0.017], [pesos_o] * 4, segmentos=6, mat_idx=MAT_OSCURO,
    )
    # Bloque de hielo angular con facetas (MAT_OBJETO claro casi papel).
    bloque_c = r_t(0.0, 0.0, -0.32)
    rot_b = (0.06, 0.10, ang_t + 0.30)
    c.anadir_loft([
        {"centro": bloque_c + Vector((0.0, 0.0, -0.165)), "rx": 0.185, "ry": 0.155, "rot": rot_b, "pesos": pesos_o},
        {"centro": bloque_c + Vector((0.01, 0.0, 0.0)), "rx": 0.195, "ry": 0.165, "rot": rot_b, "pesos": pesos_o},
        {"centro": bloque_c + Vector((-0.01, 0.0, 0.165)), "rx": 0.175, "ry": 0.145, "rot": rot_b, "pesos": pesos_o},
    ], segmentos=4, mat_idx=MAT_OBJETO, cerrar_abajo=True, cerrar_arriba=True)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "QuienVendeHielo.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
