"""Máscara 1: El Dirigible (nacida de ig-city-lights.png).

Casco horizontal abombado de papel maché que rodea el rostro de sien a sien,
con costura central en relieve, dos aletas traseras asimétricas y tres ventanucos
ovales desalineados como las luces de la torre portuaria.
"""

import math
import os
import sys
import bmesh
from mathutils import Euler, Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun


def punto_casco(u, v, grosor=0.0):
    """Superficie curva en herradura asimétrica: proa roma a la izquierda (-X), cola afilada a la derecha (+X)."""
    # u en [0, 1]: 0 envuelve la sien izquierda atrás, 0.38 pasa por la proa/frente, 1 llega a la punta derecha.
    ang = math.radians(-128.0 + u * 218.0)
    # Radio horizontal más estrecho al envolver la cabeza y alargado hacia la cola derecha.
    cola = max(0.0, (u - 0.42) / 0.58)
    rx = 0.145 + 0.145 * (cola ** 1.35)
    ry = 0.125 * (1.0 - 0.35 * (cola ** 1.6))

    # Perfil vertical: más ancho en la proa/frente y afinado hacia la cola derecha.
    semialto = (0.108 * (1.0 - 0.56 * (cola ** 1.45)) - grosor * 0.65)
    curva_v = math.cos(v * math.pi * 0.5)
    abomba = 0.044 * (curva_v ** 0.7) * (1.0 - 0.45 * (cola ** 1.5)) - grosor

    cx = math.sin(ang) * (rx + abomba)
    cy = -math.cos(ang) * (ry + abomba) + 0.045
    cz = math.sin(v * math.pi * 0.5) * semialto
    return Vector((cx, cy, cz))


def construir_mitad_casco(signo_z):
    """Construye la mitad superior (+1) o inferior (-1) del casco con espesor real."""
    bm = bmesh.new()
    nu = 14
    nv = 4
    espesor = 0.014

    ext = []
    inn = []
    for iu in range(nu + 1):
        u = iu / nu
        fila_e = []
        fila_i = []
        for iv in range(nv + 1):
            v = signo_z * (iv / nv)
            fila_e.append(bm.verts.new(punto_casco(u, v, 0.0)))
            fila_i.append(bm.verts.new(punto_casco(u, v, espesor)))
        ext.append(fila_e)
        inn.append(fila_i)

    for iu in range(nu):
        for iv in range(nv):
            bm.faces.new((ext[iu][iv], ext[iu + 1][iv], ext[iu + 1][iv + 1], ext[iu][iv + 1]))
            bm.faces.new((inn[iu][iv + 1], inn[iu + 1][iv + 1], inn[iu + 1][iv], inn[iu][iv]))

    # Cierra bordes superior/inferior (ecuador y borde libre) y los extremos de proa y cola.
    for iu in range(nu):
        bm.faces.new((ext[iu][0], inn[iu][0], inn[iu + 1][0], ext[iu + 1][0]))
        bm.faces.new((ext[iu + 1][nv], inn[iu + 1][nv], inn[iu][nv], ext[iu][nv]))
    for iv in range(nv):
        bm.faces.new((ext[0][iv], ext[0][iv + 1], inn[0][iv + 1], inn[0][iv]))
        bm.faces.new((ext[nu][iv + 1], ext[nu][iv], inn[nu][iv], inn[nu][iv + 1]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bm


def construir_costura():
    """Cresta horizontal doblada a mano a lo largo del ecuador del dirigible."""
    puntos = []
    for iu in range(15):
        u = iu / 14.0
        p = punto_casco(u, 0.0, -0.008)
        puntos.append(p)
    sec = [(-0.007, -0.006), (0.007, -0.006), (0.004, 0.009), (-0.004, 0.009)]
    return comun.cinta_recorrido(puntos, sec, cerrado=False)


def construir_aleta(puntos_xz, y_centro, angulo_y_deg):
    bm = comun.extrudir_poligono_xz(
        puntos_xz,
        y_frente=y_centro - 0.006,
        espesor=0.012,
        rotacion=Euler((0.0, 0.0, math.radians(angulo_y_deg)), 'XYZ').to_matrix().to_4x4(),
    )
    return bm


def construir_ventana(u_pos, z_desv, rx=0.017, rz=0.025):
    """Aro ovalado en relieve y fondo hundido oscuro para cada ventanuco desalineado."""
    centro = punto_casco(u_pos, z_desv, -0.002)
    p_izq = punto_casco(max(0.0, u_pos - 0.02), z_desv, 0.0)
    p_der = punto_casco(min(1.0, u_pos + 0.02), z_desv, 0.0)
    tang = (p_der - p_izq).normalized()
    arriba = Vector((0.0, 0.0, 1.0))
    normal = tang.cross(arriba).normalized()
    # Normal hacia el exterior frontal para que los tres ventanucos sobresalgan en la cara visible.
    radial = Vector((centro.x, centro.y - 0.045, 0.0)).normalized()
    if normal.dot(radial) < 0.0:
        normal = -normal
    eje_u = arriba.cross(normal).normalized()
    eje_v = normal.cross(eje_u).normalized()

    n = 10
    ext_2d = []
    int_2d = []
    for i in range(n):
        a = 2.0 * math.pi * i / n
        ext_2d.append((math.cos(a) * (rx + 0.006), math.sin(a) * (rz + 0.006)))
        int_2d.append((math.cos(a) * rx, math.sin(a) * rz))

    bm_aro = bmesh.new()
    ef = [bm_aro.verts.new(centro + eje_u * x + eje_v * z + normal * 0.015) for (x, z) in ext_2d]
    ea = [bm_aro.verts.new(centro + eje_u * x + eje_v * z - normal * 0.006) for (x, z) in ext_2d]
    if_ = [bm_aro.verts.new(centro + eje_u * x + eje_v * z + normal * 0.015) for (x, z) in int_2d]
    ia = [bm_aro.verts.new(centro + eje_u * x + eje_v * z - normal * 0.006) for (x, z) in int_2d]
    for i in range(n):
        j = (i + 1) % n
        bm_aro.faces.new((ef[i], ef[j], if_[j], if_[i]))
        bm_aro.faces.new((ia[i], ia[j], ea[j], ea[i]))
        bm_aro.faces.new((ef[i], ea[i], ea[j], ef[j]))
        bm_aro.faces.new((if_[j], ia[j], ia[i], if_[i]))

    bm_fondo = bmesh.new()
    ff = [bm_fondo.verts.new(centro + eje_u * x * 0.96 + eje_v * z * 0.96 + normal * 0.007) for (x, z) in int_2d]
    fa = [bm_fondo.verts.new(centro + eje_u * x * 0.96 + eje_v * z * 0.96 - normal * 0.004) for (x, z) in int_2d]
    bm_fondo.faces.new(ff)
    bm_fondo.faces.new(list(reversed(fa)))
    for i in range(n):
        j = (i + 1) % n
        bm_fondo.faces.new((ff[i], ff[j], fa[j], fa[i]))

    return bm_aro, bm_fondo


def construir():
    comun.limpiar_escena()
    objetos = []

    objetos.append(comun.crear_objeto("CascoSuperior", construir_mitad_casco(+1.0)))
    objetos.append(comun.crear_objeto("CascoInferior", construir_mitad_casco(-1.0)))
    objetos.append(comun.crear_objeto("CosturaCresta", construir_costura()))

    # Aleta superior más alta y retrasada; aleta inferior más recogida. Altura total ~0.34 m.
    aleta_sup = [(0.115, 0.048), (0.215, 0.175), (0.270, 0.170), (0.238, 0.036)]
    aleta_inf = [(0.135, -0.052), (0.228, -0.042), (0.252, -0.155), (0.195, -0.165)]
    objetos.append(comun.crear_objeto("AletaSuperior", construir_aleta(aleta_sup, 0.035, -14.0)))
    objetos.append(comun.crear_objeto("AletaInferior", construir_aleta(aleta_inf, 0.042, -16.0)))

    # Tres ventanucos ovales desalineados repartidos a lo largo de la panza frontal.
    ventanas = [(0.42, 0.22, 0.016, 0.025), (0.57, -0.02, 0.018, 0.028), (0.72, -0.22, 0.016, 0.024)]
    for idx, (u_pos, z_desv, rx, rz) in enumerate(ventanas, start=1):
        bm_aro, bm_fondo = construir_ventana(u_pos, z_desv, rx, rz)
        objetos.append(comun.crear_objeto(f"Ventana_{idx}", bm_aro))
        objetos.append(comun.crear_objeto(f"FondoVentana_{idx}", bm_fondo))

    return comun.verificar_y_exportar("Mascara_01_Dirigible", objetos)


if __name__ == "__main__":
    construir()
