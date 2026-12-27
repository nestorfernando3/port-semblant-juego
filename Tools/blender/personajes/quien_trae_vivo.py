"""
Quien lo trae vivo (QuienTraeVivo.fbx).
Referencia principal: «Baile» (cuerpo compacto de manchas pesadas que se inclina entero)
y «Muerte y mano» (manos fuertes). Estatura ~1,58 m, chubasquero actual, botas de agua altas,
gorro ladeado y balde abierto con cola de pez asomando.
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
    "z_cadera": 0.68,
    "z_columna": 0.86,
    "z_pecho": 1.04,
    "z_hombro": 1.21,
    "z_cuello": 1.28,
    "z_cabeza": 1.37,
    "z_coronilla": 1.58,
    "ancho_cadera": 0.165,
    "z_rodilla": 0.40,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.275,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_d": True,
}


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("QuienTraeVivo", MEDIDAS)
    c = ConstructorMalla("QuienTraeVivo_Malla")

    # Piernas cortas y firmes con botas altas de agua acampanadas y planta direccional real.
    c.anadir_pierna_canonica(j, "D", 0.112, 0.096, 0.088, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.078, altura_bota=0.38, bota_acampanada=True)
    c.anadir_pierna_canonica(j, "I", 0.112, 0.096, 0.088, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.078, altura_bota=0.38, bota_acampanada=True)

    # Chubasquero impermeable holgado de faena: volumen ancho y redondo sin bloque cuadrado en el hombro,
    # con bajo sesgado y cuello alto de tormenta.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.60), "rx": 0.30, "ry": 0.23, "rot": (0.06, -0.10, 0.0), "pliegues": (4, 0.045, 0.3),
         "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.84), "rx": 0.32, "ry": 0.24, "pliegues": (4, 0.03, 0.7),
         "pesos": [("Cadera", 0.35), ("Columna", 0.65)]},
        {"centro": (0.0, -0.01, 1.06), "rx": 0.30, "ry": 0.22,
         "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.20), "rx": 0.26, "ry": 0.19,
         "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.19, "ry": 0.15,
         "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        # Cuello alto suave de impermeable redondeado hacia el cuello.
        {"centro": (0.0, 0.00, 1.35), "rx": 0.125, "ry": 0.115,
         "pesos": [("Pecho", 0.45), ("Cuello", 0.55)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.008, semilla=21)

    # Tira de peto/cremallera frontal asimétrica para romper el plano del chubasquero.
    c.anadir_tubo(
        [(0.03, -0.22, 0.64), (0.03, -0.23, 0.94), (0.02, -0.19, 1.24)],
        [0.024, 0.024, 0.022], [[("Cadera", 1)], [("Columna", 1)], [("Pecho", 1)]],
        segmentos=5, mat_idx=MAT_SECUNDARIA, aplastamiento=0.5,
    )

    # Cuello robusto + cabeza redonda + gorro de punto ladeado (sin joroba caricaturesca).
    c.anadir_tubo(
        [(0.0, -0.01, 1.26), (0.0, -0.02, 1.38)], [0.068, 0.062],
        [[("Cuello", 1.0)], [("Cuello", 0.4), ("Cabeza", 0.6)]], segmentos=8, mat_idx=MAT_CUERPO,
    )
    centro_cab = Vector((0.0, -0.03, 1.46))
    radios_cab = (0.110, 0.116, 0.112)
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="ancho", escala=1.08)

    # Gorro de faena ladeado (silueta inconfundible).
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.00, 0.01, 0.04)), "rx": 0.120, "ry": 0.126, "rot": (-0.10, -0.20, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.04, 0.03, 0.12)), "rx": 0.100, "ry": 0.108, "rot": (-0.16, -0.34, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.09, 0.06, 0.16)), "rx": 0.042, "ry": 0.046, "rot": (-0.22, -0.44, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=10, mat_idx=MAT_OSCURO)

    # Brazos fuertes con mangas holgadas y manos grandes de agarre.
    c.anadir_brazo_canonico(j, "D", 0.082, 0.064, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.34, curva_mano=0.72, puño_ancho=1.22)
    c.anadir_brazo_canonico(j, "I", 0.082, 0.064, 0.044, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.32, curva_mano=0.35, puño_ancho=1.22)

    # Objeto de oficio en Objeto.D: BALDE ALTO ABIERTO colgando del asa con aire limpio y COLA DE PEZ VIVO asomando.
    pesos_o = [("Objeto.D", 1.0)]
    p_asa = j["dedos_d"]
    b_top = p_asa + Vector((-0.02, -0.02, -0.22))
    b_bot = b_top + Vector((0.0, 0.0, -0.36))
    c.anadir_loft([
        {"centro": b_bot, "rx": 0.140, "ry": 0.140, "pesos": pesos_o},
        {"centro": b_top + Vector((0.0, 0.0, -0.03)), "rx": 0.198, "ry": 0.198, "pesos": pesos_o},
        {"centro": b_top + Vector((0.0, 0.0, 0.01)), "rx": 0.218, "ry": 0.218, "pesos": pesos_o},  # borde marcado
    ], segmentos=12, mat_idx=MAT_OBJETO, cerrar_arriba=False)
    # Interior del agua/fondo del balde.
    c.anadir_loft([
        {"centro": b_top + Vector((0.0, 0.0, -0.08)), "rx": 0.175, "ry": 0.175, "pesos": pesos_o},
        {"centro": b_top + Vector((0.0, 0.0, -0.05)), "rx": 0.180, "ry": 0.180, "pesos": pesos_o},
    ], segmentos=10, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False, cerrar_arriba=True)
    # Asa arqueada bien separada (hueco claro en frente y perfil).
    c.anadir_tubo([
        b_top + Vector((0.0, -0.20, -0.01)),
        b_top + Vector((0.0, -0.11, 0.15)),
        p_asa,
        b_top + Vector((0.0, 0.11, 0.15)),
        b_top + Vector((0.0, 0.20, -0.01)),
    ], [0.014, 0.014, 0.019, 0.014, 0.014], [pesos_o] * 5, segmentos=6, mat_idx=MAT_OSCURO)
    # Pez vivo asomando la cola curva por la boca del balde (hacia fuera y algo adelante).
    p_pez = b_top + Vector((-0.07, -0.06, -0.03))
    c.anadir_tubo([p_pez, p_pez + Vector((-0.08, -0.06, 0.15)), p_pez + Vector((-0.12, -0.09, 0.23))],
                  [0.052, 0.024, 0.013], [pesos_o] * 3, segmentos=6, mat_idx=MAT_PRENDA)
    c.anadir_tubo([p_pez + Vector((-0.11, -0.08, 0.20)), p_pez + Vector((-0.23, -0.12, 0.28))], [0.020, 0.011], [pesos_o] * 2, segmentos=5, mat_idx=MAT_PRENDA)
    c.anadir_tubo([p_pez + Vector((-0.11, -0.08, 0.20)), p_pez + Vector((-0.08, -0.07, 0.35))], [0.020, 0.011], [pesos_o] * 2, segmentos=5, mat_idx=MAT_PRENDA)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "QuienTraeVivo.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
