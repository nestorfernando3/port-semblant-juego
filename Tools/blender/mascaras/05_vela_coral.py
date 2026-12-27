"""Máscara 5: La Vela y el Coral (nacida de ig-paisaje-cuerpo.png).

Escudo vertical cortado en tres tablillas diagonales escalonadas en profundidad,
coronado fuera de eje por una vela triangular partida en dos planos y acompañado
abajo a la izquierda por un brote plano de coral de tres ramas.
"""

import math
import os
import sys
import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun


def construir_franja_superior():
    """Tablilla diagonal superior derecha (más clara y adelantada)."""
    pts = [
        (-0.048, 0.146),
        (0.056, 0.142),
        (0.124, 0.058),
        (0.118, -0.018),
    ]
    return comun.extrudir_poligono_xz(pts, y_frente=-0.088, espesor=0.015, curvar_radio=0.26)


def construir_franja_media():
    """Tablilla diagonal central (dos ranuras oblicuas descansan sobre su costura superior)."""
    pts = [
        (-0.118, 0.132),
        (-0.048, 0.146),
        (0.118, -0.018),
        (0.104, -0.095),
        (-0.112, 0.068),
    ]
    return comun.extrudir_poligono_xz(pts, y_frente=-0.080, espesor=0.016, curvar_radio=0.26)


def construir_franja_inferior():
    """Tablilla diagonal inferior izquierda, más oscura y ahusada hacia el mentón."""
    pts = [
        (-0.112, 0.068),
        (0.104, -0.095),
        (0.064, -0.168),
        (0.012, -0.188),
        (-0.058, -0.146),
        (-0.102, -0.036),
    ]
    return comun.extrudir_poligono_xz(pts, y_frente=-0.072, espesor=0.016, curvar_radio=0.26)


def construir_ranura(cx, cz, ang_deg, largo=0.048, alto=0.015):
    """Ranura oblicua oscura encastrada sobre la costura diagonal entre tablillas."""
    a = math.radians(ang_deg)
    ca, sa = math.cos(a), math.sin(a)
    base = [(-largo * 0.5, 0.0), (-largo * 0.15, alto * 0.5), (largo * 0.5, 0.0), (largo * 0.15, -alto * 0.5)]
    pts = [(cx + x * ca - z * sa, cz + x * sa + z * ca) for (x, z) in base]
    return comun.extrudir_poligono_xz(pts, y_frente=-0.091, espesor=0.008, curvar_radio=0.26)


def construir_vela_parte(lado):
    """Vela latina afilada en dos planos inclinados (lado -1 oscuro, lado +1 claro) que forman arista viva."""
    bm = bmesh.new()
    # Cresta central en x = 0.062, punta en z = 0.345.
    base_z = 0.125
    punta = Vector((0.064, -0.082, 0.348))
    cresta_f = Vector((0.062, -0.096, base_z))
    cresta_a = Vector((0.062, -0.066, base_z))

    if lado < 0:
        borde = Vector((0.010, -0.078, base_z + 0.010))
        borde_a = Vector((0.012, -0.064, base_z + 0.010))
        punta_a = Vector((0.064, -0.072, 0.348))
        verts = [
            bm.verts.new(cresta_f), bm.verts.new(borde), bm.verts.new(punta),
            bm.verts.new(cresta_a), bm.verts.new(borde_a), bm.verts.new(punta_a),
        ]
    else:
        borde = Vector((0.112, -0.068, base_z - 0.018))
        borde_a = Vector((0.110, -0.056, base_z - 0.018))
        punta_a = Vector((0.064, -0.072, 0.348))
        verts = [
            bm.verts.new(borde), bm.verts.new(cresta_f), bm.verts.new(punta),
            bm.verts.new(borde_a), bm.verts.new(cresta_a), bm.verts.new(punta_a),
        ]

    f0, f1, f2, a0, a1, a2 = verts
    bm.faces.new((f0, f1, f2))
    bm.faces.new((a2, a1, a0))
    bm.faces.new((f0, a0, a1, f1))
    bm.faces.new((f1, a1, a2, f2))
    bm.faces.new((f2, a2, a0, f0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir_contrafuerte():
    """Pequeño bloque escalonado junto a la base derecha de la vela (de m05-vela-coral)."""
    pts = [(0.088, 0.068), (0.128, 0.062), (0.132, 0.138), (0.102, 0.148)]
    return comun.extrudir_poligono_xz(pts, y_frente=-0.076, espesor=0.014, curvar_radio=0.26)


def construir_brote_coral():
    """Brote plano de coral/manglar de tres puntas curvas saliendo del bisel inferior izquierdo."""
    bm = bmesh.new()

    ramas = [
        # Tronco principal y punta superior
        [(-0.085, -0.082, -0.108), (-0.128, -0.080, -0.098), (-0.168, -0.076, -0.065), (-0.194, -0.072, -0.012)],
        # Rama media corta hacia arriba
        [(-0.132, -0.080, -0.095), (-0.144, -0.078, -0.058), (-0.138, -0.075, -0.028)],
        # Rama inferior hacia afuera
        [(-0.134, -0.080, -0.098), (-0.164, -0.077, -0.106), (-0.186, -0.074, -0.088)],
    ]

    for rama in ramas:
        def sec(i, t):
            r = 0.0105 * (1.0 - 0.30 * t)
            return [(-r, -0.0065), (r, -0.0065), (r, 0.0065), (-r, 0.0065)]

        parcial = comun.cinta_recorrido(rama, sec, cerrado=False)
        for f in parcial.faces:
            bm.faces.new([bm.verts.new(v.co) for v in f.verts])
        parcial.free()

    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir():
    comun.limpiar_escena()
    objetos = [
        comun.crear_objeto("FranjaSuperior", construir_franja_superior()),
        comun.crear_objeto("FranjaMedia", construir_franja_media()),
        comun.crear_objeto("FranjaInferior", construir_franja_inferior()),
        comun.crear_objeto("RanuraIzq", construir_ranura(-0.036, 0.022, -16.0)),
        comun.crear_objeto("RanuraDer", construir_ranura(0.056, 0.042, -26.0)),
        comun.crear_objeto("VelaOscura", construir_vela_parte(-1)),
        comun.crear_objeto("VelaClara", construir_vela_parte(+1)),
        comun.crear_objeto("ContrafuerteVela", construir_contrafuerte()),
        comun.crear_objeto("BroteCoral", construir_brote_coral()),
    ]
    return comun.verificar_y_exportar("Mascara_05_VelaCoral", objetos)


if __name__ == "__main__":
    construir()
