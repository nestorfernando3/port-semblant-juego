"""Máscara 4: Arco y Mano (rehecha a partir de ig-cuerpo-y-noche.png).

Visera curva con perfil de colina costera y dos rendijas horizontales limpias,
un puente de brazo facetado que se arquea sobre toda la cabeza y desciende
a un costado para rematar en una mano abierta plana de cinco dedos separados.
"""

import math
import os
import sys
import bmesh
from mathutils import Euler, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun


def curvar_visera(x, y, z, radio=0.145):
    ang = x / radio
    r = radio - y
    return Vector((math.sin(ang) * r, radio - math.cos(ang) * r, z))


def construir_visera_costa():
    """Visera curva con silueta superior de colina y dos rendijas pasantes limpias (sin booleanos)."""
    bm = bmesh.new()
    # Rejilla de 7 columnas (las columnas 1 y 4 en la fila central quedan abiertas como rendijas).
    xs = [-0.110, -0.072, -0.022, 0.005, 0.032, 0.080, 0.118]
    # Perfil de colina costera en el borde superior (más alto a la derecha, suave a la izquierda).
    z_sup = [0.048, 0.044, 0.052, 0.068, 0.084, 0.092, 0.082]
    z_inf = [-0.078, -0.084, -0.088, -0.090, -0.088, -0.082, -0.072]

    y_f = -0.088
    espesor = 0.013
    y_a = y_f + espesor

    # 4 filas verticales: borde inferior, base de rendijas, techo de rendijas, borde superior ondulado.
    def z_en(ic, ir):
        if ir == 0:
            return z_inf[ic]
        if ir == 1:
            return -0.012
        if ir == 2:
            return 0.011
        return z_sup[ic]

    frente = [[bm.verts.new(curvar_visera(xs[ic], y_f, z_en(ic, ir))) for ic in range(7)] for ir in range(4)]
    atras = [[bm.verts.new(curvar_visera(xs[ic], y_a, z_en(ic, ir))) for ic in range(7)] for ir in range(4)]

    huecos = {(1, 1), (4, 1)}  # (ic, ir) de las dos rendijas horizontales pasantes

    for ir in range(3):
        for ic in range(6):
            if (ic, ir) in huecos:
                # Paredes interiores de la rendija pasante.
                bm.faces.new((frente[ir][ic], atras[ir][ic], atras[ir][ic + 1], frente[ir][ic + 1]))
                bm.faces.new((frente[ir + 1][ic + 1], atras[ir + 1][ic + 1], atras[ir + 1][ic], frente[ir + 1][ic]))
                bm.faces.new((frente[ir + 1][ic], atras[ir + 1][ic], atras[ir][ic], frente[ir][ic]))
                bm.faces.new((frente[ir][ic + 1], atras[ir][ic + 1], atras[ir + 1][ic + 1], frente[ir + 1][ic + 1]))
                continue
            bm.faces.new((frente[ir][ic], frente[ir][ic + 1], frente[ir + 1][ic + 1], frente[ir + 1][ic]))
            bm.faces.new((atras[ir + 1][ic], atras[ir + 1][ic + 1], atras[ir][ic + 1], atras[ir][ic]))

    # Cierra perímetro exterior.
    for ic in range(6):
        bm.faces.new((frente[0][ic], frente[0][ic + 1], atras[0][ic + 1], atras[0][ic]))
        bm.faces.new((frente[3][ic + 1], frente[3][ic], atras[3][ic], atras[3][ic + 1]))
    for ir in range(3):
        bm.faces.new((frente[ir + 1][0], frente[ir][0], atras[ir][0], atras[ir + 1][0]))
        bm.faces.new((frente[ir][6], frente[ir + 1][6], atras[ir + 1][6], atras[ir][6]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir_marco_ranuras():
    """Sombra interior fina tras la visera para dar profundidad al hueco de las rendijas."""
    pts = [(-0.082, -0.024), (0.088, -0.024), (0.088, 0.024), (-0.082, 0.024)]
    return comun.extrudir_poligono_xz(pts, y_frente=-0.068, espesor=0.005, curvar_radio=0.145)


def construir_puente_brazo():
    """Brazo facetado que nace en la sien derecha, cruza como puente sobre la cabeza y baja a la izquierda."""
    # Puntos desde la sien derecha (+X), arco alto sobre la coronilla (+Z), codo a la izquierda (-X) y bajada vertical.
    puntos = [
        (0.112, -0.022, 0.048),
        (0.125, -0.015, 0.145),
        (0.116, -0.016, 0.245),
        (0.068, -0.024, 0.318),
        (-0.010, -0.036, 0.342),
        (-0.098, -0.046, 0.312),
        (-0.156, -0.056, 0.215),
        (-0.168, -0.064, 0.145),
        (-0.168, -0.072, 0.040),
        (-0.168, -0.078, -0.065),
    ]

    def seccion(i, t):
        # Más ancho y firme en el antebrazo, ligeramente afinado sobre la curva del puente.
        ancho = 0.022 + 0.006 * (t ** 1.4)
        grosor = 0.013
        return [
            (-ancho, -grosor),
            (ancho, -grosor),
            (ancho * 0.85, grosor),
            (-ancho * 0.85, grosor),
        ]

    return comun.cinta_recorrido(puntos, seccion, cerrado=False)


def construir_mano_abierta():
    """Mano plana escultórica con palma ancha y cinco dedos claramente separados, colgando junto a la mejilla."""
    # Perfil continuo en sentido antihorario en XZ centrado en x = -0.168, muñeca en z = -0.060.
    cx = -0.168
    pts_locales = [
        # Muñeca izquierda hacia borde exterior del meñique (empalma limpia con el antebrazo)
        (-0.026, -0.055),
        (-0.048, -0.106),
        # Dedo meñique
        (-0.074, -0.174),
        (-0.056, -0.180),
        (-0.036, -0.128),
        # Dedo anular
        (-0.046, -0.204),
        (-0.027, -0.208),
        (-0.017, -0.132),
        # Dedo medio (el más largo, marca el límite inferior en z = -0.218)
        (-0.012, -0.218),
        (0.007, -0.218),
        (0.008, -0.132),
        # Dedo índice
        (0.020, -0.204),
        (0.038, -0.198),
        (0.025, -0.126),
        # Hueco del pulgar y pulgar abierto hacia la derecha (hacia la visera)
        (0.036, -0.118),
        (0.060, -0.148),
        (0.074, -0.134),
        (0.046, -0.090),
        # Regreso a la muñeca derecha
        (0.026, -0.055),
    ]
    pts = [(cx + x, z) for (x, z) in pts_locales]
    bm = comun.extrudir_poligono_xz(pts, y_frente=-0.090, espesor=0.014)
    # Leve giro hacia fuera para que la palma mire al espectador en vista tres cuartos.
    pivote = Vector((cx, -0.083, -0.120))
    bmesh.ops.translate(bm, verts=bm.verts, vec=-pivote)
    bmesh.ops.rotate(bm, verts=bm.verts, matrix=Euler((0.0, 0.0, math.radians(-10.0)), 'XYZ').to_matrix().to_4x4())
    bmesh.ops.translate(bm, verts=bm.verts, vec=pivote)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir():
    comun.limpiar_escena()
    objetos = [
        comun.crear_objeto("ViseraCosta", construir_visera_costa()),
        comun.crear_objeto("MarcoRanuras", construir_marco_ranuras()),
        comun.crear_objeto("PuenteBrazo", construir_puente_brazo()),
        comun.crear_objeto("ManoAbierta", construir_mano_abierta()),
    ]
    return comun.verificar_y_exportar("Mascara_04_ArcoMano", objetos)


if __name__ == "__main__":
    construir()
