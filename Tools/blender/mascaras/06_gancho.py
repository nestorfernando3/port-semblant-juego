"""Máscara 6: El Gancho de Rama (nacida de ig-staring-at-the-woods.png y ig-muerte-y-mano.png).

Cinta hueca facetada que dibuja un óvalo vacío alrededor del rostro y asciende
en un gancho arqueado por el viento hacia la derecha, con un panel interior bajo
calado con dos rendijas horizontales y un pequeño arco de puerta.
"""

import math
import os
import sys
import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun


def construir_cinta_ovalo():
    """Marco ovalado hueco de cartón laminado con profundidad real y caras facetadas."""
    n = 14
    rx = 0.095
    rz = 0.175
    cz = 0.015
    y_f = -0.088
    prof = 0.068
    grosor = 0.013

    ext = [(math.cos(2.0 * math.pi * i / n) * rx, cz + math.sin(2.0 * math.pi * i / n) * rz) for i in range(n)]
    inn = [(math.cos(2.0 * math.pi * i / n) * (rx - grosor), cz + math.sin(2.0 * math.pi * i / n) * (rz - grosor)) for i in range(n)]
    return comun.placa_con_hueco(ext, inn, y_frente=y_f, espesor=prof, curvar_radio=0.0)


def construir_gancho_cresta():
    """Cinta alta que prolonga el pilar izquierdo y se dobla en gancho hacia la derecha."""
    puntos = [
        (-0.088, -0.054, 0.075),
        (-0.095, -0.054, 0.185),
        (-0.098, -0.054, 0.275),
        (-0.080, -0.054, 0.342),
        (-0.025, -0.054, 0.372),
        (0.035, -0.054, 0.362),
        (0.062, -0.054, 0.320),
        (0.082, -0.054, 0.295),
        (0.112, -0.054, 0.296),
    ]

    def seccion(i, t):
        # Cinta ancha en profundidad (Y) y firme en espesor para que el gancho destaque desde el frente.
        prof = 0.032 * (1.0 - 0.30 * (t ** 1.6))
        esp = 0.0105 * (1.0 - 0.30 * t)
        return [(-esp, -prof), (esp, -prof), (esp, prof), (-esp, prof)]

    return comun.cinta_recorrido(puntos, seccion, cerrado=False)


def construir_panel_puerta():
    """Panel interior recortado en media luna arriba, con dos rendijas pasantes y el arco de puerta abajo."""
    bm = bmesh.new()
    # Rejilla limpia de 7 columnas x 5 filas para calar dos rendijas y el hueco del arco de puerta.
    xs = [-0.082, -0.058, -0.020, 0.000, 0.020, 0.058, 0.082]
    # Borde superior cóncavo (deja abierto el óvalo superior).
    z_top = [0.032, 0.018, 0.008, 0.005, 0.008, 0.018, 0.032]
    # Borde inferior siguiendo la curva baja del óvalo.
    z_bot = [-0.125, -0.148, -0.158, -0.160, -0.158, -0.148, -0.125]

    y_f = -0.058
    y_a = -0.046

    def z_en(ic, ir):
        if ir == 0:
            return z_bot[ic]
        if ir == 1:
            # Altura del dintel/arco de la puerta.
            return -0.072 if ic == 3 else -0.084
        if ir == 2:
            return -0.032
        if ir == 3:
            return -0.014
        return z_top[ic]

    frente = [[bm.verts.new((xs[ic], y_f, z_en(ic, ir))) for ic in range(7)] for ir in range(5)]
    atras = [[bm.verts.new((xs[ic], y_a, z_en(ic, ir))) for ic in range(7)] for ir in range(5)]

    # Huecos pasantes: dos rendijas en fila 2 (col 1 y col 4) y el arco de puerta en fila 0 (col 2 y col 3).
    huecos = {(1, 2), (4, 2), (2, 0), (3, 0)}

    for ir in range(4):
        for ic in range(6):
            if (ic, ir) in huecos:
                # Cierra las paredes internas donde haya material adyacente.
                if ir > 0 and (ic, ir - 1) not in huecos:
                    bm.faces.new((frente[ir][ic], atras[ir][ic], atras[ir][ic + 1], frente[ir][ic + 1]))
                if ir < 3 and (ic, ir + 1) not in huecos:
                    bm.faces.new((frente[ir + 1][ic + 1], atras[ir + 1][ic + 1], atras[ir + 1][ic], frente[ir + 1][ic]))
                if ic > 0 and (ic - 1, ir) not in huecos:
                    bm.faces.new((frente[ir + 1][ic], atras[ir + 1][ic], atras[ir][ic], frente[ir][ic]))
                if ic < 5 and (ic + 1, ir) not in huecos:
                    bm.faces.new((frente[ir][ic + 1], atras[ir][ic + 1], atras[ir + 1][ic + 1], frente[ir + 1][ic + 1]))
                continue
            bm.faces.new((frente[ir][ic], frente[ir][ic + 1], frente[ir + 1][ic + 1], frente[ir + 1][ic]))
            bm.faces.new((atras[ir + 1][ic], atras[ir + 1][ic + 1], atras[ir][ic + 1], atras[ir][ic]))

    # Perímetro exterior del panel.
    for ic in range(6):
        if (ic, 0) not in huecos:
            bm.faces.new((frente[0][ic], frente[0][ic + 1], atras[0][ic + 1], atras[0][ic]))
        bm.faces.new((frente[4][ic + 1], frente[4][ic], atras[4][ic], atras[4][ic + 1]))
    for ir in range(4):
        bm.faces.new((frente[ir + 1][0], frente[ir][0], atras[ir][0], atras[ir + 1][0]))
        bm.faces.new((frente[ir][6], frente[ir + 1][6], atras[ir + 1][6], atras[ir][6]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir_marco_puerta():
    """Jamba en arco que remarca la pequeña puerta en el fondo del óvalo (de ig-muerte-y-mano.png)."""
    puntos = [
        (-0.024, -0.062, -0.156),
        (-0.024, -0.062, -0.095),
        (-0.015, -0.062, -0.075),
        (0.000, -0.062, -0.068),
        (0.015, -0.062, -0.075),
        (0.024, -0.062, -0.095),
        (0.024, -0.062, -0.156),
    ]
    sec = [(-0.0055, -0.012), (0.0055, -0.012), (0.0055, 0.012), (-0.0055, 0.012)]
    return comun.cinta_recorrido(puntos, sec, cerrado=False)


def construir():
    comun.limpiar_escena()
    objetos = [
        comun.crear_objeto("CintaOvalo", construir_cinta_ovalo()),
        comun.crear_objeto("GanchoCresta", construir_gancho_cresta()),
        comun.crear_objeto("PanelPuerta", construir_panel_puerta()),
        comun.crear_objeto("MarcoPuerta", construir_marco_puerta()),
    ]
    return comun.verificar_y_exportar("Mascara_06_Gancho", objetos)


if __name__ == "__main__":
    construir()
