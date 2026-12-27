"""
Transeúnte con paraguas (TranseunteParaguas.fbx).
Referencia principal: «Luna y paraguas» (la silueta oscura vertical y el paraguas son dos cosas claras).
Paraguas abombado de 8 gajos con festón, puntas de varilla, varillas interiores, mástil largo y contera,
claramente por encima de la cabeza con aire entre ambas. Estatura del cuerpo ~1,84 m.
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
    "z_cadera": 0.88,
    "z_columna": 1.08,
    "z_pecho": 1.28,
    "z_hombro": 1.48,
    "z_cuello": 1.54,
    "z_cabeza": 1.63,
    "z_coronilla": 1.84,
    "ancho_cadera": 0.118,
    "z_rodilla": 0.46,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.215,
    "largo_brazo": 0.30,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.14,
    "con_objeto_d": True,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def anadir_paraguas_abombado(c, origen_mano):
    """
    Construye un paraguas inequívoco sobre Objeto.D:
    empuñadura en J bajo la mano, mástil largo visible hasta la copa, corredera y varillas interiores,
    copa abombada de 8 gajos (doble cara con borde festoneado y puntas de varilla) y contera arriba.
    """
    pesos = [("Objeto.D", 1.0)]
    o = Vector(origen_mano)

    # Mástil largo y claramente visible desde debajo de la mano hasta la contera superior.
    p_bajo = o + Vector((0.0, 0.0, -0.17))
    z_borde = 0.74       # borde inferior de los gajos: deja ~26 cm de aire libre sobre la coronilla
    z_cima = 1.04        # copa abombada (0,30 m de flecha vertical, nunca un disco plano)
    z_contera = 1.19     # punta superior (contera) bien recortada sobre la copa
    z_corredera = 0.71   # anilla corredera interior de donde salen las varillas

    # Empuñadura curva en J girada a 45 grados en planta (legible tanto de frente como de perfil) y mástil firme (MAT_OSCURO).
    c.anadir_tubo(
        [p_bajo + Vector((0.072, 0.068, 0.045)), p_bajo + Vector((0.038, 0.036, -0.055)), p_bajo, o, o + Vector((0.0, 0.0, z_cima)), o + Vector((0.0, 0.0, z_contera))],
        [0.016, 0.017, 0.017, 0.018, 0.016, 0.009],
        [pesos] * 6, segmentos=6, mat_idx=MAT_OSCURO,
    )
    # Corredera de las varillas en el mástil.
    c.anadir_ovoide(o + Vector((0.0, 0.0, z_corredera)), (0.028, 0.028, 0.022), pesos=pesos, seg_u=8, seg_v=5, mat_idx=MAT_OSCURO)

    # Copa abombada de 8 gajos con festón en el borde (3 segmentos por gajo = 24 segmentos).
    n_gajos = 8
    seg = n_gajos * 3
    radio_max = 0.54
    anillos_ext = []
    anillos_int = []

    # Perfil curvo abombado: desde la cima (u=0) hasta el borde festoneado (u=1).
    perfiles = [
        (0.06, 0.995),
        (0.24, 0.945),
        (0.50, 0.805),
        (0.78, 0.500),
        (1.00, 0.000),
    ]
    bm = c.bm
    def _punto_copa(ang, frac_r, frac_h, grosor=0.0):
        # Distancia angular a la varilla más cercana (0 en varilla, 1 en mitad del gajo).
        paso_g = 2.0 * math.pi / n_gajos
        pos_g = (ang % paso_g) / paso_g
        centro_g = math.sin(pos_g * math.pi)  # 0 en las 8 varillas, 1 en el centro de cada gajo
        # Cada gajo se hunde ligeramente hacia dentro entre varillas y hace arco hacia arriba en el borde.
        r = radio_max * frac_r * (1.0 - 0.055 * centro_g * (frac_r ** 1.4)) - grosor
        feston_z = 0.058 * centro_g * (frac_r ** 2.2)
        z = z_borde + (z_cima - z_borde) * frac_h + feston_z - grosor * 0.7
        return o + Vector((math.cos(ang) * r, math.sin(ang) * r, z))

    for frac_r, frac_h in perfiles:
        ring_e = []
        ring_i = []
        for s in range(seg):
            ang = 2.0 * math.pi * s / seg
            ve = bm.verts.new(_punto_copa(ang, frac_r, frac_h, 0.0))
            c._asignar_pesos(ve, pesos)
            ring_e.append(ve)

            vi = bm.verts.new(_punto_copa(ang, frac_r, frac_h, 0.012))
            c._asignar_pesos(vi, pesos)
            ring_i.append(vi)
        anillos_ext.append(ring_e)
        anillos_int.append(ring_i)

    # Polo superior exterior e interior.
    v_top_e = bm.verts.new(o + Vector((0.0, 0.0, z_cima + 0.005)))
    v_top_i = bm.verts.new(o + Vector((0.0, 0.0, z_cima - 0.012)))
    c._asignar_pesos(v_top_e, pesos)
    c._asignar_pesos(v_top_i, pesos)

    # Caras exteriores (hacia arriba/fuera) e interiores (visibles desde abajo al mirar bajo el paraguas).
    for s in range(seg):
        sn = (s + 1) % seg
        f1 = bm.faces.new((v_top_e, anillos_ext[0][s], anillos_ext[0][sn]))
        f1.material_index = MAT_OBJETO
        f1.smooth = True
        f2 = bm.faces.new((v_top_i, anillos_int[0][sn], anillos_int[0][s]))
        f2.material_index = MAT_OSCURO
        f2.smooth = True

    for r in range(len(perfiles) - 1):
        ae, be = anillos_ext[r], anillos_ext[r + 1]
        ai, bi = anillos_int[r], anillos_int[r + 1]
        for s in range(seg):
            sn = (s + 1) % seg
            fe = bm.faces.new((ae[s], be[s], be[sn], ae[sn]))
            fe.material_index = MAT_OBJETO
            fe.smooth = True
            fi = bm.faces.new((ai[s], ai[sn], bi[sn], bi[s]))
            fi.material_index = MAT_OSCURO
            fi.smooth = True

    # Cierra el labio inferior entre copa exterior e interior para un borde limpio.
    ult_e, ult_i = anillos_ext[-1], anillos_int[-1]
    for s in range(seg):
        sn = (s + 1) % seg
        fb = bm.faces.new((ult_e[s], ult_i[s], ult_i[sn], ult_e[sn]))
        fb.material_index = MAT_OSCURO
        fb.smooth = False

    # 8 varillas interiores desde la corredera hasta la copa + 8 puntas de varilla sobresaliendo del borde.
    p_corr = o + Vector((0.0, 0.0, z_corredera))
    for k in range(n_gajos):
        ang = 2.0 * math.pi * k / n_gajos
        p_medio = _punto_copa(ang, 0.62, 0.68, 0.015)
        p_esquina = _punto_copa(ang, 1.00, 0.00, 0.006)
        p_punta = p_esquina + Vector((math.cos(ang) * 0.036, math.sin(ang) * 0.036, -0.028))
        # Puntal radial interior visible bajo la copa.
        c.anadir_tubo([p_corr, p_medio], [0.0065, 0.0055], [pesos] * 2, segmentos=4, mat_idx=MAT_OSCURO)
        # Punta de varilla saliente en cada vértice de gajo (silueta inconfundible de paraguas).
        c.anadir_tubo([p_medio, p_esquina, p_punta], [0.006, 0.0065, 0.0045], [pesos] * 3, segmentos=4, mat_idx=MAT_OSCURO)


def construir():
    limpiar_escena()
    arm, j = crear_armadura_canonica("TranseunteParaguas", MEDIDAS)
    c = ConstructorMalla("TranseunteParaguas_Malla")

    # Piernas esbeltas con pantalones estrechos y botines direccionales.
    c.anadir_pierna_canonica(j, "D", 0.072, 0.058, 0.046, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.056, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.072, 0.058, 0.046, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.056, altura_bota=0.14)

    # Abrigo largo ahusado hacia abajo (columna orgánica de Luna y paraguas) con bajo sesgado al paso.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.44), "rx": 0.19, "ry": 0.18, "rot": (0.14, 0.08, 0.0), "pliegues": (4, 0.045, 0.4),
         "pesos": [("Faldilla", 0.75), ("Cadera", 0.25)]},
        {"centro": (0.0, 0.01, 0.72), "rx": 0.20, "ry": 0.17, "rot": (0.06, 0.04, 0.0),
         "pesos": [("Faldilla", 0.35), ("Cadera", 0.65)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.20, "ry": 0.16,
         "pesos": [("Cadera", 0.50), ("Columna", 0.50)]},
        {"centro": (0.0, -0.01, 1.26), "rx": 0.22, "ry": 0.16,
         "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.02, 1.49), "rx": 0.22, "ry": 0.14,
         "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.02, 1.58), "rx": 0.13, "ry": 0.12,
         "pesos": [("Pecho", 0.50), ("Cuello", 0.50)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=51)

    # Cuello + cabeza suavemente inclinada + pelo recogido sobrio + trazo continuo de tinta.
    c.anadir_tubo(
        [(0.0, -0.02, 1.53), (0.0, -0.03, 1.64)], [0.050, 0.046],
        [[("Cuello", 1.0)], [("Cuello", 0.4), ("Cabeza", 0.6)]], segmentos=8, mat_idx=MAT_CUERPO,
    )
    centro_cab = Vector((0.0, -0.04, 1.73))
    radios_cab = (0.094, 0.106, 0.118)
    c.anadir_ovoide(centro_cab, radios_cab, pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=8, mat_idx=MAT_CUERPO)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.03, 0.03)), (0.098, 0.110, 0.104), rot=(-0.15, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    c.anadir_rostro_trazo(centro_cab, radios_cab, estilo="arco", escala=1.0)

    # Brazos con mangas sobrias y manos expresivas.
    c.anadir_brazo_canonico(j, "D", 0.060, 0.048, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.15, curva_mano=0.75)
    c.anadir_brazo_canonico(j, "I", 0.060, 0.048, 0.036, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.14, curva_mano=0.72)

    # Paraguas abombado de 8 gajos con mástil largo, varillas y puntas salientes.
    anadir_paraguas_abombado(c, j["dedos_d"])

    # Objeto.I: BOLSA DE TELA con asas separadas y giro de 35 grados para que se lea de frente y perfil.
    pesos_i = [("Objeto.I", 1.0)]
    p_mi = j["dedos_i"]
    ca, sa = math.cos(0.60), math.sin(0.60)
    asa_a = Vector((-0.08 * sa, -0.08 * ca, -0.17))
    asa_b = Vector((0.08 * sa, 0.08 * ca, -0.17))
    c.anadir_tubo([p_mi, p_mi + asa_a], [0.011, 0.011], [pesos_i] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_tubo([p_mi, p_mi + asa_b], [0.011, 0.011], [pesos_i] * 2, segmentos=5, mat_idx=MAT_OSCURO)
    c.anadir_loft([
        {"centro": p_mi + Vector((0.0, 0.0, -0.17)), "rx": 0.070, "ry": 0.140, "rot": (0.0, 0.0, 0.60), "pesos": pesos_i},
        {"centro": p_mi + Vector((0.0, 0.0, -0.41)), "rx": 0.092, "ry": 0.170, "rot": (0.0, 0.0, 0.60), "pesos": pesos_i},
    ], segmentos=10, mat_idx=MAT_SECUNDARIA, ruido=0.007, semilla=55)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    ruta = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Assets", "PortSemblant", "Personajes", "TranseunteParaguas.fbx"))
    exportar_fbx(arm, malla, ruta)


if __name__ == "__main__":
    construir()
