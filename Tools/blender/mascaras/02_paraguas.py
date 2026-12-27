"""Máscara 2: El Paraguas Volcado (nacida de ig-luna-y-paraguas.png).

Cúpula facetada de medio paraguas como visera superior, hendidura irregular
en línea de agua y placa semicircular inferior con la luna reflejada, abierta y a un lado.
"""

import math
import os
import sys
import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun


def construir_cupula():
    """Cúpula facetada de 7 gajos con alero quebrado inclinado hacia delante."""
    bm = bmesh.new()
    gajos = 7
    espesor = 0.011
    # Abanico frontal y lateral: de -108° a +108° alrededor de la cabeza.
    ang_min = math.radians(-108.0)
    ang_max = math.radians(108.0)

    # Tres anillos de altura: vértice superior (pequeño polígono plano), hombro medio y alero quebrado.
    capas = [
        (0.032, 0.026, 0.228, 0.0),
        (0.145, 0.118, 0.172, 0.0),
        (0.225, 0.168, 0.068, 0.014),
    ]

    ext = []
    inn = []
    for ic, (rx, ry, z, onda) in enumerate(capas):
        fe = []
        fi = []
        for i in range(gajos + 1):
            t = i / gajos
            a = ang_min + t * (ang_max - ang_min)
            # Alero en picos suaves como varillas de paraguas.
            dz = onda if (i % 2 == 1 and onda > 0.0) else -onda * 0.65
            x = math.sin(a) * rx
            y = -math.cos(a) * ry + 0.012
            fe.append(bm.verts.new((x, y, z + dz)))
            fi.append(bm.verts.new((x * 0.94, y + espesor * 0.55, z + dz - espesor)))
        ext.append(fe)
        inn.append(fi)

    for ic in range(len(capas) - 1):
        for i in range(gajos):
            bm.faces.new((ext[ic][i], ext[ic][i + 1], ext[ic + 1][i + 1], ext[ic + 1][i]))
            bm.faces.new((inn[ic + 1][i], inn[ic + 1][i + 1], inn[ic][i + 1], inn[ic][i]))

    # Corona superior cerrada.
    bm.faces.new(ext[0])
    bm.faces.new(list(reversed(inn[0])))

    # Canto del alero y los dos cortes traseros.
    for i in range(gajos):
        bm.faces.new((ext[-1][i], ext[-1][i + 1], inn[-1][i + 1], inn[-1][i]))
    for ic in range(len(capas) - 1):
        bm.faces.new((ext[ic][0], ext[ic + 1][0], inn[ic + 1][0], inn[ic][0]))
        bm.faces.new((ext[ic + 1][gajos], ext[ic][gajos], inn[ic][gajos], inn[ic + 1][gajos]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def linea_agua_z(t, base_z):
    """Borde rasgado irregular que recuerda la orilla del charco en ig-luna-y-paraguas.png."""
    quiebres = [0.002, -0.006, 0.005, -0.004, 0.007, -0.005, 0.004, -0.006, 0.003, -0.002, 0.004]
    idx = min(len(quiebres) - 1, int(round(t * (len(quiebres) - 1))))
    return base_z + quiebres[idx]


def construir_borde_superior():
    """Faja en sombra bajo el alero, recortada por abajo con la línea de agua rasgada."""
    n = 10
    pts = []
    for i in range(n + 1):
        t = i / n
        x = -0.155 + t * 0.310
        pts.append((x, 0.072))
    for i in range(n, -1, -1):
        t = i / n
        x = -0.155 + t * 0.310
        pts.append((x, linea_agua_z(t, 0.015)))
    return comun.extrudir_poligono_xz(pts, y_frente=-0.095, espesor=0.012, curvar_radio=0.175)


def construir_placa_charco():
    """Placa semicircular invertida que cuelga bajo la rendija de agua."""
    n = 10
    pts = []
    # Borde superior rasgado (debajo de la rendija de visión).
    for i in range(n + 1):
        t = i / n
        x = -0.152 + t * 0.304
        pts.append((x, linea_agua_z(t, -0.013)))
    # Semicírculo inferior suave hasta la barbilla (-0.195 m).
    for i in range(1, 10):
        a = math.radians(i * 18.0)
        x = math.cos(a) * 0.152
        z = -0.013 - math.sin(a) * 0.182
        pts.append((x, z))
    return comun.extrudir_poligono_xz(pts, y_frente=-0.095, espesor=0.012, curvar_radio=0.175)


def construir_aro_lunar():
    """Luna menguante en relieve, abierta y desplazada hacia una mejilla (el halo reflejado).

    Nunca un aro cerrado y centrado: sobre la placa inferior se leería como una boca exagerada.
    """
    n = 12
    cx, cz, r = 0.094, -0.064, 0.042
    # Se abre hacia fuera y hacia abajo: con la cabeza ladeada nunca se lee como una sonrisa.
    a0, a1 = math.radians(5.0), math.radians(245.0)
    pts = []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        pts.append((cx + math.cos(a) * r, cz + math.sin(a) * r))
    for i in range(n - 1, 0, -1):
        t = i / n
        a = a0 + (a1 - a0) * t
        ri = r - 0.024 * math.sin(math.pi * t)
        pts.append((cx + math.cos(a) * ri, cz + math.sin(a) * ri))
    return comun.extrudir_poligono_xz(pts, y_frente=-0.112, espesor=0.020, curvar_radio=0.175)


def construir_correas():
    """Dos tiras interiores oscuras en las sienes que unen ambas mitades detrás de la rendija."""
    bm = bmesh.new()
    for signo in (-1.0, 1.0):
        pts = [(signo * 0.140, 0.065), (signo * 0.122, 0.065), (signo * 0.122, -0.045), (signo * 0.140, -0.045)]
        parcial = comun.extrudir_poligono_xz(pts, y_frente=-0.081, espesor=0.008, curvar_radio=0.175)
        for f in parcial.faces:
            vs = [bm.verts.new(v.co) for v in f.verts]
            bm.faces.new(vs)
        parcial.free()
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir():
    comun.limpiar_escena()
    objetos = [
        comun.crear_objeto("CupulaParaguas", construir_cupula()),
        comun.crear_objeto("BordeCupula", construir_borde_superior()),
        comun.crear_objeto("PlacaCharco", construir_placa_charco()),
        comun.crear_objeto("AroLunar", construir_aro_lunar()),
        comun.crear_objeto("CorreasLaterales", construir_correas()),
    ]
    return comun.verificar_y_exportar("Mascara_02_Paraguas", objetos)


if __name__ == "__main__":
    construir()
