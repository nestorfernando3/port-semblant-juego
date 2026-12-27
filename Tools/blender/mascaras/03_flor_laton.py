"""Máscara 3: Flor de Latón (rehecha a partir de ig-girasol.png).

La propia flor es la máscara, sin rostro ni disco solar dentro:
pétalos planos asimétricos cortados a mano alrededor de un cáliz oscuro hueco
cruzado por tres bandas dobladas que dejan rendijas botánicas para mirar,
sobre el cuello acampanado del tallo.
"""

import math
import os
import sys
import bmesh
from mathutils import Euler, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun


def construir_petalo(largo, ancho_base, ancho_punta, angulo_deg, inclinacion_y_deg, radio_inicio, y_offset):
    """Pétalo grueso, romo y facetado, sin simetría rígida de adorno."""
    pts = [
        (-ancho_base * 0.5, 0.0),
        (-ancho_punta * 0.54, largo * 0.62),
        (-ancho_punta * 0.34, largo * 0.94),
        (0.0, largo),
        (ancho_punta * 0.38, largo * 0.92),
        (ancho_punta * 0.52, largo * 0.58),
        (ancho_base * 0.5, 0.0),
    ]
    bm = comun.extrudir_poligono_xz(pts, y_frente=-0.006, espesor=0.012)
    # Quiebre ligero hacia delante en el medio del pétalo para que parezca latón o cartón doblado.
    for v in bm.verts:
        if v.co.z > largo * 0.5:
            v.co.y -= (v.co.z - largo * 0.5) * 0.14

    rot_inclin = Euler((math.radians(inclinacion_y_deg), 0.0, 0.0), 'XYZ').to_matrix().to_4x4()
    rot_plano = Euler((0.0, math.radians(angulo_deg), 0.0), 'XYZ').to_matrix().to_4x4()
    bmesh.ops.rotate(bm, verts=bm.verts, matrix=rot_inclin)
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((0.0, 0.0, radio_inicio)))
    bmesh.ops.rotate(bm, verts=bm.verts, matrix=rot_plano)
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((0.0, y_offset, 0.025)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir_hueco_caliz():
    """Cuenco cónico profundo y oscuro tras las bandas cruzadas, donde descansa la máscara."""
    bm = bmesh.new()
    n = 10
    anillos = [
        (0.105, -0.058),
        (0.095, -0.008),
        (0.056, 0.042),
    ]
    ext = []
    inn = []
    for r, y in anillos:
        fe = []
        fi = []
        for i in range(n):
            a = 2.0 * math.pi * i / n
            fe.append(bm.verts.new((math.cos(a) * r, y, 0.025 + math.sin(a) * r)))
            fi.append(bm.verts.new((math.cos(a) * (r - 0.010), y - 0.004, 0.025 + math.sin(a) * (r - 0.010))))
        ext.append(fe)
        inn.append(fi)

    for k in range(len(anillos) - 1):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((ext[k][i], ext[k][j], ext[k + 1][j], ext[k + 1][i]))
            bm.faces.new((inn[k + 1][i], inn[k + 1][j], inn[k][j], inn[k][i]))

    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((ext[0][i], inn[0][i], inn[0][j], ext[0][j]))
    bm.faces.new(list(reversed(ext[-1])))
    bm.faces.new(inn[-1])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir_banda_central(angulo_deg, desplazamiento_local, curva_y, ancho):
    """Una de las tres fajas anchas dobladas que se cruzan sobre el centro hueco sin formar una cara."""
    pts = []
    for i in range(6):
        t = i / 5.0
        s = -0.092 + t * 0.184
        arco = math.sin(t * math.pi)
        x = s
        y = -0.056 - curva_y * arco
        z = desplazamiento_local
        pts.append(Vector((x, y, z)))

    sec = [(-ancho * 0.5, -0.0055), (ancho * 0.5, -0.0055), (ancho * 0.5, 0.0055), (-ancho * 0.5, 0.0055)]
    bm = comun.cinta_recorrido(pts, sec, cerrado=False)
    rot = Euler((0.0, math.radians(angulo_deg), 0.0), 'XYZ').to_matrix().to_4x4()
    bmesh.ops.rotate(bm, verts=bm.verts, matrix=rot)
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((0.0, 0.0, 0.025)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir_tallo_base():
    """Base acampanada del cáliz y cuello corto del tallo (de ig-girasol.png)."""
    bm = bmesh.new()
    n = 8
    secciones = [
        (0.088, 0.072, -0.068, -0.020),
        (0.062, 0.052, -0.125, -0.015),
        (0.044, 0.040, -0.175, -0.010),
        (0.048, 0.044, -0.235, -0.008),
    ]
    anillos = []
    for rx, ry, z, cy in secciones:
        anillo = []
        for i in range(n):
            a = 2.0 * math.pi * i / n + math.pi / n
            anillo.append(bm.verts.new((math.cos(a) * rx, cy + math.sin(a) * ry, z)))
        anillos.append(anillo)

    for k in range(len(anillos) - 1):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((anillos[k][i], anillos[k][j], anillos[k + 1][j], anillos[k + 1][i]))
    bm.faces.new(anillos[0])
    bm.faces.new(list(reversed(anillos[-1])))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir():
    comun.limpiar_escena()
    objetos = []

    # Ocho pétalos claramente desiguales: largos y anchos arriba y a la derecha, cortos abajo.
    especs = [
        # (nombre, largo, ancho_base, ancho_punta, angulo_deg, incl_deg, radio_inicio, y_off)
        ("Petalo_1", 0.165, 0.058, 0.095, -14.0, -14.0, 0.088, -0.040),
        ("Petalo_2", 0.168, 0.056, 0.092, 24.0, -18.0, 0.088, -0.048),
        ("Petalo_3", 0.155, 0.054, 0.088, 62.0, -12.0, 0.088, -0.036),
        ("Petalo_4", 0.132, 0.050, 0.080, 98.0, -16.0, 0.086, -0.044),
        ("Petalo_5", 0.105, 0.046, 0.072, 138.0, -24.0, 0.082, -0.058),
        ("Petalo_6", 0.082, 0.044, 0.066, -172.0, -26.0, 0.078, -0.062),
        ("Petalo_7", 0.092, 0.046, 0.068, -126.0, -20.0, 0.082, -0.052),
        ("Petalo_8", 0.145, 0.054, 0.086, -54.0, -15.0, 0.088, -0.042),
        ("Petalo_9", 0.130, 0.050, 0.078, -88.0, -12.0, 0.086, -0.038),
    ]
    for nombre, largo, ab, ap, ang, inc, r0, yo in especs:
        objetos.append(comun.crear_objeto(nombre, construir_petalo(largo, ab, ap, ang, inc, r0, yo)))

    objetos.append(comun.crear_objeto("HuecoCaliz", construir_hueco_caliz()))

    # Tres bandas gruesas entrelazadas sobre el hueco central (sin cara, solo rendijas oscuras).
    objetos.append(comun.crear_objeto("BandaCentro_1", construir_banda_central(-42.0, 0.022, 0.068, 0.052)))
    objetos.append(comun.crear_objeto("BandaCentro_2", construir_banda_central(32.0, 0.012, 0.055, 0.050)))
    objetos.append(comun.crear_objeto("BandaCentro_3", construir_banda_central(88.0, -0.036, 0.062, 0.046)))

    objetos.append(comun.crear_objeto("TalloBase", construir_tallo_base()))

    return comun.verificar_y_exportar("Mascara_03_FlorLaton", objetos)


if __name__ == "__main__":
    construir()
