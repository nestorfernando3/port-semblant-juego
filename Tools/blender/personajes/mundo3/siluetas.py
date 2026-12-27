"""
Lámina de siluetas en negro de los 9 habitantes del Mundo 3 (El Pasaje), iteración 3.
Incorpora todas las correcciones de la auditoría ciega:
- CERO postal folclórica (M3-2 completamente rehecho: sin tocado/pañuelo, pantalones anchos y paleta perforada).
- Hombros caídos y cabezas generosas de Néstor; poses con peso, acciones a dos manos y cero poses T ni peones.
- Utensilios rotundos engrosados y girados 30-40° para leerse en 3/4, perfil a 82° y a quince metros.
"""

import math
import os
import sys
import bpy
from mathutils import Vector

DIR_M3 = os.path.dirname(os.path.abspath(__file__))
if DIR_M3 not in sys.path:
    sys.path.insert(0, DIR_M3)

from comun_m3 import (
    ConstructorMalla,
    limpiar_escena,
    crear_armadura_mundo3,
    vincular_armadura,
    aplicar_pose_armadura,
    CARPETA_FBX_M3,
    CARPETA_CAPTURAS,
)
from poses_m3 import CATALOGO_M3, pose_copiada_m3


def crear_material_negro():
    mat = bpy.data.materials.new("SiluetaNegra")
    mat.use_nodes = True
    nodos = mat.node_tree.nodes
    enlaces = mat.node_tree.links
    nodos.clear()
    emision = nodos.new("ShaderNodeEmission")
    emision.inputs["Color"].default_value = (0.02, 0.02, 0.024, 1.0)
    emision.inputs["Strength"].default_value = 1.0
    salida = nodos.new("ShaderNodeOutputMaterial")
    enlaces.new(emision.outputs["Emission"], salida.inputs["Surface"])
    return mat


def _bloqueo_la_vendedora():
    """1. La vendedora de la postal (1,78 m): chaqueta utilitaria actual, pantalones amplios, moño alto
    (cero pañuelo ni folclore). Romana GRUESA y rotunda alzada a la derecha mientras decide y pesa."""
    m = {
        "z_cadera": 0.84, "z_columna": 1.04, "z_pecho": 1.24, "z_hombro": 1.38,
        "z_cuello": 1.46, "z_cabeza": 1.56, "z_coronilla": 1.79,
        "ancho_cadera": 0.145, "z_rodilla": 0.44, "z_tobillo": 0.09,
        "ancho_hombro": 0.220, "largo_brazo": 0.30, "largo_antebrazo": 0.28, "largo_mano": 0.16,
        "con_objeto_d": True, "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.67)
    rcab = (0.114, 0.126, 0.132)
    arm, j = crear_armadura_mundo3("Bloq_LaVendedora", m, cab, rcab)
    c = ConstructorMalla("Bloq_LaVendedora_Malla")

    c.anadir_pierna_canonica(j, "D", 0.106, 0.098, 0.088, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.106, 0.098, 0.088, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.11)
    # Chaqueta moderna de oficio con hombros redondeados orgánicos y cinturón.
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.72), "rx": 0.24, "ry": 0.18, "rot": (0.05, 0.06, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.00), "rx": 0.20, "ry": 0.16, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.25), "rx": 0.22, "ry": 0.165, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.38), "rx": 0.16, "ry": 0.13, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.46), "rx": 0.088, "ry": 0.082, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=14, cerrar_abajo=False)
    c.anadir_ovoide((0.23, 0.03, 0.76), (0.070, 0.120, 0.115), rot=(0.08, 0.10, 0.0), pesos=[("Cadera", 1.0)], seg_u=8, seg_v=6)
    c.anadir_tubo([(0.0, -0.01, 1.40), (0.0, -0.02, 1.56)], [0.054, 0.050], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_ovoide((0.0, 0.04, 1.82), (0.090, 0.092, 0.082), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6)
    c.anadir_brazo_canonico(j, "D", 0.066, 0.052, 0.036, manga_corta=True, escala_mano=1.40, curva_mano=0.55)
    c.anadir_brazo_canonico(j, "I", 0.066, 0.052, 0.036, manga_corta=True, escala_mano=1.36, curva_mano=0.60)
    # Objeto.D: ROMANA DE LATÓN 2X MÁS GRUESA con platillo hondo colgante y gran contrapeso (legible a 15 m y en perfil!).
    pd = j["dedos_d"]
    p_piv = pd + Vector((0.0, 0.0, -0.10))
    c.anadir_tubo([pd, p_piv], [0.018, 0.018], [[("Objeto.D", 1.0)]] * 2, segmentos=5)
    c.anadir_tubo([p_piv + Vector((-0.30, -0.14, 0.02)), p_piv + Vector((0.22, 0.10, -0.02))], [0.026, 0.024], [[("Objeto.D", 1.0)]] * 2, segmentos=6)
    # Platillo hondo con doble tirante a un lado
    p_plat = p_piv + Vector((-0.25, -0.12, 0.01))
    c.anadir_tubo([p_plat, p_plat + Vector((-0.07, 0.0, -0.22))], [0.014, 0.014], [[("Objeto.D", 1.0)]] * 2, segmentos=5)
    c.anadir_tubo([p_plat, p_plat + Vector((0.07, 0.0, -0.22))], [0.014, 0.014], [[("Objeto.D", 1.0)]] * 2, segmentos=5)
    c.anadir_loft([
        {"centro": p_plat + Vector((0.0, 0.0, -0.26)), "rx": 0.08, "ry": 0.08, "pesos": [("Objeto.D", 1.0)]},
        {"centro": p_plat + Vector((0.0, 0.0, -0.20)), "rx": 0.135, "ry": 0.135, "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=10, cerrar_arriba=False)
    # Contrapeso grande y rotundo al otro extremo
    p_pesa = p_piv + Vector((0.17, 0.08, -0.01))
    c.anadir_tubo([p_pesa, p_pesa + Vector((0.0, 0.0, -0.14))], [0.014, 0.014], [[("Objeto.D", 1.0)]] * 2, segmentos=5)
    c.anadir_ovoide(p_pesa + Vector((0.0, 0.0, -0.20)), (0.068, 0.068, 0.078), pesos=[("Objeto.D", 1.0)], seg_u=8, seg_v=6)
    # Objeto.I: Libro de cuentas grueso y rectangular pegado a la mano izquierda.
    pi = j["dedos_i"] + Vector((0.01, -0.02, 0.04))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.12)), "rx": 0.13, "ry": 0.036, "rot": (0.12, 0.08, 0.30), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.14)), "rx": 0.13, "ry": 0.036, "rot": (0.12, 0.08, 0.30), "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=4)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_taller_telon():
    """2. Quien pintó el telón (1,98 m): CERO POSTAL FOLCLÓRICA!
    Pintor escenógrafo muy alto en PANTALÓN ANCHO DE TALLER + CHAQUETA CORTA ABIERTA (dos piernas claras,
    cero falda/delantal!), frente despejada con pelo echado atrás (cero pañuelo/cofia!), barrido diagonal
    a altura de pecho con brocha escenográfica y GRAN PALETA HUECA CON AGUJERO DE PULGAR."""
    m = {
        "z_cadera": 0.94, "z_columna": 1.15, "z_pecho": 1.37, "z_hombro": 1.52,
        "z_cuello": 1.61, "z_cabeza": 1.73, "z_coronilla": 1.98,
        "ancho_cadera": 0.138, "z_rodilla": 0.49, "z_tobillo": 0.10,
        "ancho_hombro": 0.230, "largo_brazo": 0.35, "largo_antebrazo": 0.32, "largo_mano": 0.18,
        "con_objeto_d": True, "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.85)
    rcab = (0.114, 0.130, 0.140)
    arm, j = crear_armadura_mundo3("Bloq_TallerTelon", m, cab, rcab)
    c = ConstructorMalla("Bloq_TallerTelon_Malla")

    # Pantalones de pintor MUY ANCHOS y sueltos: dos piernas largas y limpias (cero falda!).
    c.anadir_pierna_canonica(j, "D", 0.118, 0.112, 0.095, largo_pie=0.22, ancho_pie=0.070, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.118, 0.112, 0.095, largo_pie=0.22, ancho_pie=0.070, altura_bota=0.12)
    # Chaqueta de trabajo abierta y corta a la cadera con hombros caídos de Is it gone.
    c.anadir_loft([
        {"centro": (0.0, 0.02, 0.86), "rx": 0.24, "ry": 0.19, "rot": (0.08, -0.10, 0.0), "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 1.16), "rx": 0.23, "ry": 0.17, "pesos": [("Columna", 0.5), ("Pecho", 0.5)]},
        {"centro": (0.0, -0.01, 1.40), "rx": 0.23, "ry": 0.165, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.53), "rx": 0.15, "ry": 0.125, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, -0.01, 1.61), "rx": 0.088, "ry": 0.082, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=14, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.54), (0.0, -0.02, 1.73)], [0.054, 0.048], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # Cabeza despejada de pintor veterano con leve melena corta en la nuca (cero bultos a los lados que parezcan pañuelo!).
    c.anadir_ovoide((0.0, 0.07, 1.80), (0.095, 0.090, 0.088), rot=(-0.25, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6)
    c.anadir_brazo_canonico(j, "D", 0.070, 0.056, 0.038, manga_corta=True, escala_mano=1.44, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.070, 0.056, 0.038, manga_corta=True, escala_mano=1.40, curva_mano=0.58)
    # Objeto.D: Brocha escenográfica ancha en diagonal.
    pd = j["dedos_d"]
    eje = (j["dir_d"] * 0.90 + Vector((0.0, -0.40, 0.10))).normalized()
    p0 = pd - eje * 0.18
    p1 = pd + eje * 0.44
    c.anadir_tubo([p0, p1], [0.020, 0.018], [[("Objeto.D", 1.0)]] * 2, segmentos=6)
    c.anadir_loft([
        {"centro": p1, "rx": 0.026, "ry": 0.022, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
        {"centro": p1 + eje * 0.08, "rx": 0.125, "ry": 0.030, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
        {"centro": p1 + eje * 0.24, "rx": 0.145, "ry": 0.022, "rot": (0.0, 0.60, 0.30), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=8)
    # Objeto.I: GRAN PALETA EN ANILLO / HERRADURA HUECA (agujero central real visible en silueta negra!).
    pi = j["dedos_i"] + Vector((0.04, -0.04, 0.08))
    pts_pal = []
    n_p = 14
    for k in range(n_p + 1):
        ang = (2.0 * math.pi * k) / n_p
        # Contorno en riñón con hueco interior amplio (se lee como paleta de pintor sin parecer batea!).
        rx = 0.17 + 0.04 * math.sin(ang)
        rz = 0.21
        pts_pal.append(pi + Vector((math.cos(ang) * rx * 0.82, math.cos(ang) * rx * 0.56, math.sin(ang) * rz)))
    c.anadir_tubo(pts_pal, [0.056] * len(pts_pal), [[("Objeto.I", 1.0)]] * len(pts_pal), segmentos=6, aplastamiento=0.45, cerrar_inicio=False, cerrar_fin=False)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_fotografia():
    """3. Quien fotografía (1,72 m): cuello y cabeza COMPLETAMENTE DESPEJADOS, paño oscuro de enfoque
    cayendo largo atrás-arriba en capa asimétrica (sin tapar piernas), gran lupa/lente de enfoque
    en mano izquierda cerca del ojo y pera disparadora gruesa con cable colgando en mano derecha."""
    m = {
        "z_cadera": 0.78, "z_columna": 0.97, "z_pecho": 1.17, "z_hombro": 1.32,
        "z_cuello": 1.40, "z_cabeza": 1.52, "z_coronilla": 1.74,
        "ancho_cadera": 0.132, "z_rodilla": 0.42, "z_tobillo": 0.09,
        "ancho_hombro": 0.210, "largo_brazo": 0.29, "largo_antebrazo": 0.27, "largo_mano": 0.15,
        "con_objeto_d": True, "con_objeto_i": True,
    }
    cab = (0.0, -0.04, 1.63)
    rcab = (0.112, 0.124, 0.130)
    arm, j = crear_armadura_mundo3("Bloq_QuienFotografia", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienFotografia_Malla")

    c.anadir_pierna_canonica(j, "D", 0.090, 0.076, 0.058, largo_pie=0.20, ancho_pie=0.064, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.076, 0.058, largo_pie=0.20, ancho_pie=0.064, altura_bota=0.12)
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.72), "rx": 0.21, "ry": 0.16, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.98), "rx": 0.20, "ry": 0.15, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.22, "ry": 0.16, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.37), "rx": 0.15, "ry": 0.12, "pesos": [("Pecho", 0.65), ("Cuello", 0.35)]},
    ], segmentos=12, cerrar_abajo=False)
    # Paño negro de enfoque echado sobre el hombro izquierdo (+X) volando limpio hacia atrás (+Y), lejos de los muslos!
    c.anadir_loft([
        {"centro": (0.18, 0.42, 0.84), "rx": 0.20, "ry": 0.07, "rot": (0.58, -0.18, 0.10), "pliegues": (4, 0.12, 0.5), "pesos": [("Pecho", 0.6), ("Columna", 0.4)]},
        {"centro": (0.16, 0.26, 1.12), "rx": 0.18, "ry": 0.09, "rot": (0.38, -0.14, 0.08), "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.13, 0.08, 1.36), "rx": 0.14, "ry": 0.13, "rot": (0.10, -0.10, 0.0), "pesos": [("Pecho", 0.9), ("Hombro.I", 0.1)]},
    ], segmentos=10, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.36), (0.0, -0.03, 1.52)], [0.052, 0.048], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_brazo_canonico(j, "D", 0.064, 0.050, 0.036, manga_corta=False, escala_mano=1.34, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.064, 0.050, 0.036, manga_corta=False, escala_mano=1.34, curva_mano=0.62)
    # Objeto.D: Pera disparadora GRANDE con lazo grueso de cable colgando en silueta limpia!
    pd = j["dedos_d"]
    c.anadir_ovoide(pd + Vector((-0.05, -0.04, 0.05)), (0.062, 0.062, 0.086), pesos=[("Objeto.D", 1.0)], seg_u=8, seg_v=6)
    c.anadir_tubo([
        pd + Vector((-0.05, -0.04, -0.03)),
        pd + Vector((-0.14, -0.08, -0.26)),
        pd + Vector((-0.02, -0.06, -0.44)),
        pd + Vector((0.08, -0.04, -0.28)),
    ], [0.018, 0.017, 0.017, 0.015], [[("Objeto.D", 1.0)]] * 4, segmentos=5)
    # Objeto.I: GRAN LUPA / VISOR CIRCULAR HUECO DE ENFOQUE (aro hueco con mango, rotado 35° para leerse en perfil!).
    pi = j["dedos_i"]
    centro_l = pi + Vector((0.04, -0.04, 0.18))
    c.anadir_tubo([pi, centro_l + Vector((0.0, 0.0, -0.12))], [0.018, 0.018], [[("Objeto.I", 1.0)]] * 2, segmentos=5)
    pts_l = []
    for k in range(15):
        ang = (2.0 * math.pi * k) / 14
        pts_l.append(centro_l + Vector((math.cos(ang) * 0.11, math.cos(ang) * 0.08, math.sin(ang) * 0.13)))
    c.anadir_tubo(pts_l, [0.026] * len(pts_l), [[("Objeto.I", 1.0)]] * len(pts_l), segmentos=6, cerrar_inicio=False, cerrar_fin=False)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_limpia_cristal():
    """4. Quien limpia el cristal (1,84 m): coleta larga volando clara en AMBOS estados, barrido diagonal
    a altura de hombro (cero brazo al cielo!) con rasqueta ancha y frasco pulverizador en la mano libre."""
    m = {
        "z_cadera": 0.90, "z_columna": 1.10, "z_pecho": 1.30, "z_hombro": 1.44,
        "z_cuello": 1.53, "z_cabeza": 1.63, "z_coronilla": 1.85,
        "ancho_cadera": 0.122, "z_rodilla": 0.47, "z_tobillo": 0.09,
        "ancho_hombro": 0.195, "largo_brazo": 0.32, "largo_antebrazo": 0.30, "largo_mano": 0.15,
        "con_objeto_d": True, "con_objeto_i": True, "con_pelo": True,
    }
    cab = (0.0, -0.03, 1.74)
    rcab = (0.108, 0.120, 0.128)
    arm, j = crear_armadura_mundo3("Bloq_QuienLimpiaCristal", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienLimpiaCristal_Malla")

    c.anadir_pierna_canonica(j, "D", 0.086, 0.070, 0.054, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.086, 0.070, 0.054, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.86), "rx": 0.195, "ry": 0.150, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.08), "rx": 0.145, "ry": 0.118, "pesos": [("Columna", 0.8), ("Cadera", 0.2)]},
        {"centro": (0.0, -0.01, 1.30), "rx": 0.190, "ry": 0.140, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.44), "rx": 0.140, "ry": 0.110, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.52), "rx": 0.080, "ry": 0.074, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12)
    c.anadir_tubo([(0.0, -0.01, 1.46), (0.0, -0.02, 1.63)], [0.048, 0.044], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # Coleta larga y ancha arqueada claramente al costado izquierdo (+X) lejos del cuerpo (visible en frente y oficio!).
    c.anadir_tubo([
        (0.04, 0.07, 1.79), (0.20, 0.16, 1.82), (0.34, 0.18, 1.64), (0.36, 0.15, 1.40), (0.31, 0.12, 1.22),
    ], [0.048, 0.058, 0.048, 0.034, 0.015], [[("Pelo", 1.0)]] * 5, segmentos=7)
    c.anadir_brazo_canonico(j, "D", 0.058, 0.044, 0.032, manga_corta=True, escala_mano=1.28, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.044, 0.032, manga_corta=True, escala_mano=1.28, curva_mano=0.65)
    # Objeto.D: Rasqueta limpiacristales en T ancha y rotunda en barrido diagonal a altura de hombro.
    pd = j["dedos_d"]
    eje = (j["dir_d"] * 0.90 + Vector((0.0, -0.38, 0.12))).normalized()
    p0 = pd - eje * 0.14
    p1 = pd + eje * 0.36
    c.anadir_tubo([p0, p1], [0.022, 0.018], [[("Objeto.D", 1.0)]] * 2, segmentos=6)
    perp = eje.cross(Vector((0.0, -1.0, 0.0))).normalized()
    c.anadir_tubo([p1 - perp * 0.27, p1 + perp * 0.27], [0.028, 0.028], [[("Objeto.D", 1.0)]] * 2, segmentos=6, aplastamiento=0.38)
    # Objeto.I: Frasco pulverizador grande con gatillo y boquilla en espacio negativo!
    pi = j["dedos_i"] + Vector((0.04, -0.02, -0.04))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.14)), "rx": 0.068, "ry": 0.068, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.04)), "rx": 0.054, "ry": 0.054, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.12)), "rx": 0.024, "ry": 0.024, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=8)
    c.anadir_tubo([pi + Vector((0.0, 0.0, 0.13)), pi + Vector((0.11, -0.06, 0.14))], [0.022, 0.015], [[("Objeto.I", 1.0)]] * 2, segmentos=5)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_lava_tazas():
    """5. Quien lava las tazas (1,56 m): inclinada 3/4 sobre su trabajo (cero pose '¡tachán!' ni objeto picudo!),
    grandes guantes de goma, bandeja sosteniendo UNA gran cafetera/tazón de loza con asa limpia + paño."""
    m = {
        "z_cadera": 0.70, "z_columna": 0.87, "z_pecho": 1.05, "z_hombro": 1.18,
        "z_cuello": 1.25, "z_cabeza": 1.35, "z_coronilla": 1.57,
        "ancho_cadera": 0.145, "z_rodilla": 0.38, "z_tobillo": 0.08,
        "ancho_hombro": 0.210, "largo_brazo": 0.25, "largo_antebrazo": 0.23, "largo_mano": 0.15,
        "con_objeto_d": True, "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.46)
    rcab = (0.112, 0.122, 0.126)
    arm, j = crear_armadura_mundo3("Bloq_QuienLavaTazas", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienLavaTazas_Malla")

    c.anadir_pierna_canonica(j, "D", 0.098, 0.084, 0.068, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.098, 0.084, 0.068, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.10)
    c.anadir_loft([
        {"centro": (0.0, -0.01, 0.48), "rx": 0.24, "ry": 0.18, "rot": (0.05, 0.06, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.80), "rx": 0.23, "ry": 0.18, "pesos": [("Cadera", 0.5), ("Columna", 0.5)]},
        {"centro": (0.0, -0.01, 1.08), "rx": 0.22, "ry": 0.17, "pesos": [("Pecho", 0.75), ("Columna", 0.25)]},
        {"centro": (0.0, -0.01, 1.21), "rx": 0.16, "ry": 0.13, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.21), (0.0, -0.02, 1.35)], [0.054, 0.050], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_ovoide((0.0, -0.06, 1.56), (0.120, 0.098, 0.064), rot=(0.25, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6)
    c.anadir_ovoide((0.0, 0.05, 1.50), (0.125, 0.105, 0.098), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6)
    c.anadir_brazo_canonico(j, "D", 0.068, 0.056, 0.048, manga_corta=True, escala_mano=1.46, curva_mano=0.58, puño_ancho=1.34)
    c.anadir_brazo_canonico(j, "I", 0.068, 0.056, 0.048, manga_corta=True, escala_mano=1.46, curva_mano=0.62, puño_ancho=1.34)
    # Objeto.I: UNA SOLA GRAN TAZA DE CAFÉ CON GRAN ASA EN C sobre platillo ancho (una sola forma pura y legible!).
    pi = j["dedos_i"] + Vector((0.06, -0.04, 0.03))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, 0.0)), "rx": 0.155, "ry": 0.155, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.025)), "rx": 0.175, "ry": 0.175, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=12)
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, 0.025)), "rx": 0.088, "ry": 0.088, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.19)), "rx": 0.125, "ry": 0.125, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=12, cerrar_arriba=False)
    # Gran asa limpia en C saliendo hacia fuera (+X) en espacio negativo.
    c.anadir_tubo([
        pi + Vector((0.11, 0.0, 0.16)), pi + Vector((0.20, 0.0, 0.13)),
        pi + Vector((0.19, 0.0, 0.05)), pi + Vector((0.10, 0.0, 0.04)),
    ], [0.022] * 4, [[("Objeto.I", 1.0)]] * 4, segmentos=6)
    # Objeto.D: Paño de secar colgando blando de la mano enguantada.
    pd = j["dedos_d"]
    c.anadir_loft([
        {"centro": pd, "rx": 0.038, "ry": 0.032, "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.03, -0.02, -0.18)), "rx": 0.085, "ry": 0.042, "rot": (0.12, -0.15, 0.0), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=8, cerrar_abajo=False)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_puso_nombre():
    """6. Quien puso el nombre (1,92 m): rotulista en contrapposto real con copete engominado y americana,
    midiendo A DOS MANOS con una GRAN ESCUADRA TRIANGULAR HUECA DE ROTULISTA (inconfundible en 3/4, perfil y 15 m!)."""
    m = {
        "z_cadera": 0.92, "z_columna": 1.13, "z_pecho": 1.35, "z_hombro": 1.50,
        "z_cuello": 1.59, "z_cabeza": 1.70, "z_coronilla": 1.93,
        "ancho_cadera": 0.122, "z_rodilla": 0.49, "z_tobillo": 0.10,
        "ancho_hombro": 0.235, "largo_brazo": 0.33, "largo_antebrazo": 0.30, "largo_mano": 0.16,
        "con_objeto_d": True, "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.81)
    rcab = (0.106, 0.124, 0.138)
    arm, j = crear_armadura_mundo3("Bloq_QuienPusoNombre", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienPusoNombre_Malla")

    c.anadir_pierna_canonica(j, "D", 0.078, 0.064, 0.050, largo_pie=0.23, ancho_pie=0.058, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.078, 0.064, 0.050, largo_pie=0.23, ancho_pie=0.058, altura_bota=0.10)
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.74), "rx": 0.22, "ry": 0.16, "rot": (0.05, 0.0, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.06), "rx": 0.165, "ry": 0.125, "pesos": [("Columna", 0.8), ("Cadera", 0.2)]},
        {"centro": (0.0, -0.01, 1.34), "rx": 0.225, "ry": 0.145, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.48), "rx": 0.175, "ry": 0.125, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.58), "rx": 0.090, "ry": 0.082, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.50), (0.0, -0.02, 1.70)], [0.050, 0.046], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # Copete engominado alto y elegante.
    c.anadir_loft([
        {"centro": (0.0, -0.02, 1.90), "rx": 0.105, "ry": 0.130, "rot": (-0.25, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.0, -0.08, 2.00), "rx": 0.082, "ry": 0.118, "rot": (-0.35, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.0, -0.11, 2.05), "rx": 0.040, "ry": 0.062, "rot": (-0.40, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=10)
    c.anadir_brazo_canonico(j, "D", 0.060, 0.046, 0.032, manga_corta=False, escala_mano=1.34, curva_mano=0.35)
    c.anadir_brazo_canonico(j, "I", 0.060, 0.046, 0.032, manga_corta=False, escala_mano=1.32, curva_mano=0.65)
    # Objeto.D: Pincel de rotulista grueso y claro.
    pd = j["dedos_d"]
    c.anadir_tubo([pd + Vector((0.08, 0.06, 0.04)), pd + Vector((-0.26, -0.22, 0.08))], [0.020, 0.010], [[("Objeto.D", 1.0)]] * 2, segmentos=5)
    # Objeto.I: GRAN ESCUADRA TRIANGULAR HUECA DE DIBUJO (3 barras gruesas formando un triángulo rectángulo hueco!).
    pi = j["dedos_i"]
    v0 = pi + Vector((0.0, 0.0, -0.04))
    v1 = pi + Vector((0.36, 0.16, -0.04))
    v2 = pi + Vector((0.02, 0.02, 0.42))
    c.anadir_tubo([v0, v1], [0.032, 0.032], [[("Objeto.I", 1.0)]] * 2, segmentos=5, aplastamiento=0.45)
    c.anadir_tubo([v1, v2], [0.032, 0.032], [[("Objeto.I", 1.0)]] * 2, segmentos=5, aplastamiento=0.45)
    c.anadir_tubo([v2, v0], [0.032, 0.032], [[("Objeto.I", 1.0)]] * 2, segmentos=5, aplastamiento=0.45)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_cose_toldo():
    """7. Quien cose el toldo (1,64 m): postura en paso adelantado OPUESTA a M2-2, rodete bajo ladeado,
    lona doblada ALTA sobre el antebrazo derecho (no maleta en el suelo!) y GRANDES TIJERAS DE SASTRE
    ABIERTAS EN X en la mano izquierda (silueta 100 % inconfundible a 15 m!)."""
    m = {
        "z_cadera": 0.74, "z_columna": 0.92, "z_pecho": 1.11, "z_hombro": 1.25,
        "z_cuello": 1.33, "z_cabeza": 1.43, "z_coronilla": 1.65,
        "ancho_cadera": 0.165, "z_rodilla": 0.39, "z_tobillo": 0.09,
        "ancho_hombro": 0.252, "largo_brazo": 0.27, "largo_antebrazo": 0.25, "largo_mano": 0.16,
        "con_objeto_d": True, "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.54)
    rcab = (0.116, 0.124, 0.128)
    arm, j = crear_armadura_mundo3("Bloq_QuienCoseToldo", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienCoseToldo_Malla")

    c.anadir_pierna_canonica(j, "D", 0.118, 0.098, 0.074, largo_pie=0.19, ancho_pie=0.072, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.118, 0.098, 0.074, largo_pie=0.19, ancho_pie=0.072, altura_bota=0.11)
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.66), "rx": 0.28, "ry": 0.22, "rot": (0.05, 0.08, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.92), "rx": 0.265, "ry": 0.21, "pesos": [("Columna", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.0, -0.01, 1.16), "rx": 0.265, "ry": 0.20, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.29), "rx": 0.200, "ry": 0.155, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.29), (0.0, -0.02, 1.43)], [0.064, 0.058], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_ovoide((0.12, 0.08, 1.48), (0.088, 0.092, 0.082), pesos=[("Cabeza", 1.0)], seg_u=9, seg_v=6)
    c.anadir_brazo_canonico(j, "D", 0.082, 0.064, 0.044, manga_corta=True, escala_mano=1.38, curva_mano=0.65)
    c.anadir_brazo_canonico(j, "I", 0.082, 0.064, 0.044, manga_corta=True, escala_mano=1.42, curva_mano=0.45)
    # Objeto.D: Paño de lona doblado compacto colgando a altura de cadera (nunca maleta tocando suelo!).
    pd = j["dedos_d"]
    c.anadir_loft([
        {"centro": pd + Vector((0.0, 0.0, 0.04)), "rx": 0.10, "ry": 0.09, "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.02, -0.02, -0.18)), "rx": 0.15, "ry": 0.08, "pliegues": (4, 0.14, 0.4), "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.03, -0.02, -0.34)), "rx": 0.17, "ry": 0.07, "rot": (0.06, -0.16, 0.0), "pliegues": (5, 0.16, 0.9), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=10, cerrar_abajo=False)
    # Objeto.I: GRANDES TIJERAS DE LONERO / SASTRE ABIERTAS EN X con dos aros de dedo y hojas abiertas!
    pi = j["dedos_i"]
    eje = (j["dir_i"] * 0.85 + Vector((0.0, -0.45, 0.25))).normalized()
    piv = pi + eje * 0.12
    perp = Vector((0.0, 0.0, 1.0))
    # Dos hojas largas abiertas en V nítida (X de tijeras inconfundible a 15 m!).
    c.anadir_tubo([pi - perp * 0.05, piv, piv + eje * 0.30 + perp * 0.12], [0.024, 0.024, 0.010], [[("Objeto.I", 1.0)]] * 3, segmentos=5)
    c.anadir_tubo([pi + perp * 0.05, piv, piv + eje * 0.30 - perp * 0.12], [0.024, 0.024, 0.010], [[("Objeto.I", 1.0)]] * 3, segmentos=5)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_encuadra_pasaje():
    """8. Quien encuadra a la figura (1,75 m): pelo despeinado asimétrico (cero cabeza lisa de pictograma!),
    gabardina corta con cuello alto y gran bufanda al viento atrás, mirando A DOS MANOS por su marco visor
    hueco girado 38° para leerse en 3/4 y perfil."""
    m = {
        "z_cadera": 0.82, "z_columna": 1.01, "z_pecho": 1.21, "z_hombro": 1.36,
        "z_cuello": 1.44, "z_cabeza": 1.54, "z_coronilla": 1.76,
        "ancho_cadera": 0.122, "z_rodilla": 0.43, "z_tobillo": 0.09,
        "ancho_hombro": 0.205, "largo_brazo": 0.30, "largo_antebrazo": 0.28, "largo_mano": 0.15,
        "con_objeto_d": True, "con_faldilla": True,
    }
    cab = (0.0, -0.03, 1.65)
    rcab = (0.110, 0.122, 0.130)
    arm, j = crear_armadura_mundo3("Bloq_QuienEncuadraPasaje", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienEncuadraPasaje_Malla")

    c.anadir_pierna_canonica(j, "D", 0.082, 0.068, 0.052, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.082, 0.068, 0.052, largo_pie=0.20, ancho_pie=0.060, altura_bota=0.14)
    # Gabardina corta abierta asimétrica (bajo muy sesgado, cuello subido).
    c.anadir_loft([
        {"centro": (0.01, 0.05, 0.64), "rx": 0.27, "ry": 0.21, "rot": (0.16, -0.22, 0.0), "pesos": [("Faldilla", 0.8), ("Cadera", 0.2)]},
        {"centro": (0.0, 0.01, 0.92), "rx": 0.20, "ry": 0.15, "pesos": [("Cadera", 0.55), ("Columna", 0.45)]},
        {"centro": (0.0, -0.01, 1.22), "rx": 0.21, "ry": 0.15, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.01, 1.44), "rx": 0.15, "ry": 0.14, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=12, cerrar_abajo=False)
    # Gran bufanda larga ondulante volando hacia atrás y al costado (+X/+Y) para leerse en 3/4 y perfil!
    c.anadir_tubo([
        (0.08, 0.06, 1.42), (0.20, 0.22, 1.34), (0.30, 0.38, 1.18), (0.36, 0.48, 0.98),
    ], [0.060, 0.058, 0.054, 0.046], [[("Pecho", 0.7), ("Columna", 0.3)]] * 4, segmentos=6, aplastamiento=0.38)
    c.anadir_tubo([(0.0, -0.01, 1.44), (0.0, -0.02, 1.54)], [0.048, 0.044], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # Flequillo despeinado asimétrico en mechones angulosos (adiós cabeza lisa de pictograma!).
    c.anadir_ovoide((-0.05, -0.06, 1.75), (0.095, 0.115, 0.064), rot=(0.28, -0.35, 0.22), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=6)
    c.anadir_ovoide((0.06, 0.05, 1.73), (0.085, 0.105, 0.068), rot=(-0.32, 0.25, -0.20), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=6)
    c.anadir_brazo_canonico(j, "D", 0.060, 0.046, 0.034, manga_corta=False, escala_mano=1.30, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.060, 0.046, 0.034, manga_corta=False, escala_mano=1.28, curva_mano=0.68)
    # Objeto.D: MARCO VISOR RECTANGULAR HUECO GRUESO girado 38° (se lee ventana hueca en 3/4, perfil y 15 m!).
    pd = j["dedos_d"]
    centro_v = pd + Vector((0.08, -0.06, 0.20))
    w_v, h_v = 0.23, 0.17
    ang_v = math.radians(38.0)
    cv, sv = math.cos(ang_v), math.sin(ang_v)
    esquinas = [
        centro_v + Vector((-w_v * cv, -w_v * sv, -h_v)),
        centro_v + Vector(( w_v * cv,  w_v * sv, -h_v)),
        centro_v + Vector(( w_v * cv,  w_v * sv,  h_v)),
        centro_v + Vector((-w_v * cv, -w_v * sv,  h_v)),
    ]
    c.anadir_tubo([pd, centro_v + Vector((0.0, 0.0, -h_v))], [0.022, 0.022], [[("Objeto.D", 1.0)]] * 2, segmentos=5)
    for k in range(4):
        c.anadir_tubo([esquinas[k], esquinas[(k + 1) % 4]], [0.028, 0.028], [[("Objeto.D", 1.0)]] * 2, segmentos=6)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_mira_pasaje():
    """9. Paseante del pasaje (1,63 m): CERO PEÓN RÍGIDO NI VISERA!
    Mujer mayor con moño suave en la nuca (cabeza despejada, cero visera), capa corta ABIERTA en el costado
    derecho dejando salir el brazo leyendo un CATÁLOGO ABIERTO EN V y bolso redondo rotundo en la otra mano."""
    m = {
        "z_cadera": 0.74, "z_columna": 0.92, "z_pecho": 1.11, "z_hombro": 1.25,
        "z_cuello": 1.33, "z_cabeza": 1.43, "z_coronilla": 1.65,
        "ancho_cadera": 0.142, "z_rodilla": 0.39, "z_tobillo": 0.09,
        "ancho_hombro": 0.215, "largo_brazo": 0.27, "largo_antebrazo": 0.25, "largo_mano": 0.14,
        "con_objeto_d": True, "con_objeto_i": True, "con_faldilla": True,
    }
    cab = (0.0, -0.03, 1.54)
    rcab = (0.114, 0.124, 0.128)
    arm, j = crear_armadura_mundo3("Bloq_QuienMiraPasaje", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienMiraPasaje_Malla")

    c.anadir_pierna_canonica(j, "D", 0.096, 0.084, 0.068, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.12)
    c.anadir_pierna_canonica(j, "I", 0.096, 0.084, 0.068, largo_pie=0.19, ancho_pie=0.066, altura_bota=0.12)
    # Capa urbana ASIMÉTRICA abierta hacia la derecha (más larga atrás-izquierda, deja ambos brazos libres y activos!).
    c.anadir_loft([
        {"centro": (0.06, 0.04, 0.74), "rx": 0.30, "ry": 0.22, "rot": (0.10, -0.32, 0.0), "pesos": [("Faldilla", 0.6), ("Cadera", 0.4)]},
        {"centro": (0.04, 0.02, 0.98), "rx": 0.26, "ry": 0.19, "rot": (0.05, -0.18, 0.0), "pesos": [("Columna", 0.6), ("Pecho", 0.4)]},
        {"centro": (0.01, -0.01, 1.21), "rx": 0.22, "ry": 0.16, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.00, -0.01, 1.33), "rx": 0.14, "ry": 0.12, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=14, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.31), (0.0, -0.02, 1.43)], [0.052, 0.048], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # Sombrero cloche redondo suave de fieltro (sin visera ni pico!) + melena suave recogida atrás.
    c.anadir_loft([
        {"centro": (0.0, -0.02, 1.56), "rx": 0.142, "ry": 0.148, "rot": (-0.10, 0.08, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.0, -0.02, 1.63), "rx": 0.130, "ry": 0.136, "rot": (-0.10, 0.08, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.0, -0.01, 1.69), "rx": 0.075, "ry": 0.080, "rot": (-0.10, 0.08, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12)
    c.anadir_brazo_canonico(j, "D", 0.060, 0.048, 0.036, manga_corta=False, escala_mano=1.26, curva_mano=0.45)
    c.anadir_brazo_canonico(j, "I", 0.060, 0.048, 0.036, manga_corta=False, escala_mano=1.24, curva_mano=0.68)
    # Objeto.D: CATÁLOGO / PERIÓDICO ABIERTO EN GRAN V (dos páginas abiertas formando alas en V inconfundibles!).
    pd = j["dedos_d"]
    c.anadir_loft([
        {"centro": pd + Vector((-0.09, -0.05, -0.10)), "rx": 0.12, "ry": 0.018, "rot": (0.22, -0.25, 0.45), "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((-0.09, -0.05, 0.16)), "rx": 0.12, "ry": 0.018, "rot": (0.22, -0.25, 0.45), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=4)
    c.anadir_loft([
        {"centro": pd + Vector((0.08, -0.06, -0.10)), "rx": 0.12, "ry": 0.018, "rot": (0.22, 0.25, -0.35), "pesos": [("Objeto.D", 1.0)]},
        {"centro": pd + Vector((0.08, -0.06, 0.16)), "rx": 0.12, "ry": 0.018, "rot": (0.22, 0.25, -0.35), "pesos": [("Objeto.D", 1.0)]},
    ], segmentos=4)
    # Objeto.I: BOLSO RIGIDO REDONDEADO DE GRAN TAMAÑO con asa arqueada ancha (rotado 30° para perfil!).
    pi = j["dedos_i"]
    c.anadir_tubo([pi + Vector((-0.07, -0.05, -0.13)), pi, pi + Vector((0.07, 0.05, -0.13))], [0.018] * 3, [[("Objeto.I", 1.0)]] * 3, segmentos=5)
    c.anadir_ovoide(pi + Vector((0.0, 0.0, -0.28)), (0.145, 0.125, 0.165), rot=(0.0, 0.0, 0.50), pesos=[("Objeto.I", 1.0)], seg_u=10, seg_v=7)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


CONSTRUCTORES_BLOQUEO = [
    _bloqueo_la_vendedora,
    _bloqueo_taller_telon,
    _bloqueo_quien_fotografia,
    _bloqueo_quien_limpia_cristal,
    _bloqueo_quien_lava_tazas,
    _bloqueo_quien_puso_nombre,
    _bloqueo_quien_cose_toldo,
    _bloqueo_quien_encuadra_pasaje,
    _bloqueo_quien_mira_pasaje,
]


def cargar_o_construir(idx, usar_finales):
    if not usar_finales:
        return CONSTRUCTORES_BLOQUEO[idx]()
    nombre_fbx = CATALOGO_M3[idx]["archivo"]
    ruta = os.path.join(CARPETA_FBX_M3, f"{nombre_fbx}.fbx")
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=ruta)
    nuevos = [o for o in bpy.data.objects if o not in antes]
    arm = next(o for o in nuevos if o.type == "ARMATURE")
    malla = next(o for o in nuevos if o.type == "MESH")
    return arm, malla


def colocar_copia(arm, malla, mat_negro, loc, rot_z_deg, escala=1.0):
    malla.data.materials.clear()
    malla.data.materials.append(mat_negro)
    arm.location = loc
    arm.rotation_euler = (0.0, 0.0, math.radians(rot_z_deg))
    arm.scale = (escala, escala, escala)


def renderizar_siluetas(ruta_salida, usar_finales=False):
    limpiar_escena()
    escena = bpy.context.scene
    escena.render.engine = "CYCLES"
    escena.cycles.device = "CPU"
    escena.cycles.samples = 8
    escena.cycles.use_denoising = False
    escena.render.resolution_x = 2800
    escena.render.resolution_y = 1600
    escena.render.resolution_percentage = 100
    escena.render.image_settings.file_format = "PNG"
    escena.view_settings.view_transform = "Standard"

    mundo = bpy.data.worlds.new("Papel")
    escena.world = mundo
    mundo.use_nodes = True
    nw = mundo.node_tree.nodes
    ew = mundo.node_tree.links
    nw.clear()
    bg = nw.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (0.94, 0.92, 0.87, 1.0)
    bg.inputs["Strength"].default_value = 1.0
    out_w = nw.new("ShaderNodeOutputWorld")
    ew.new(bg.outputs["Background"], out_w.inputs["Surface"])

    mat_negro = crear_material_negro()
    pose_coop = pose_copiada_m3()

    paso_x = 2.25
    x0 = -paso_x * 4.0
    angulos_propia = [26.0, 24.0, 28.0, 24.0, 32.0, 24.0, -24.0, 30.0, 26.0]

    for idx, ficha in enumerate(CATALOGO_M3):
        arm, malla = cargar_o_construir(idx, usar_finales)
        aplicar_pose_armadura(arm, pose_coop, grav_d=ficha["grav_d"] * 0.3, grav_i=ficha["grav_i"] * 0.3)
        colocar_copia(arm, malla, mat_negro, (x0 + idx * paso_x, 0.0, 3.35), 14.0, 0.95)

    for idx, ficha in enumerate(CATALOGO_M3):
        arm, malla = cargar_o_construir(idx, usar_finales)
        aplicar_pose_armadura(arm, ficha["pose_propia"], grav_d=ficha["grav_d"], grav_i=ficha["grav_i"])
        colocar_copia(arm, malla, mat_negro, (x0 + idx * paso_x, 0.0, 0.55), angulos_propia[idx], 1.0)

    for idx, ficha in enumerate(CATALOGO_M3):
        arm, malla = cargar_o_construir(idx, usar_finales)
        aplicar_pose_armadura(arm, ficha["pose_propia"], grav_d=ficha["grav_d"], grav_i=ficha["grav_i"])
        colocar_copia(arm, malla, mat_negro, (-9.4 + idx * 1.25, 0.0, -1.65), 82.0, 0.50)

    for idx, ficha in enumerate(CATALOGO_M3):
        arm, malla = cargar_o_construir(idx, usar_finales)
        aplicar_pose_armadura(arm, ficha["pose_propia"], grav_d=ficha["grav_d"], grav_i=ficha["grav_i"])
        colocar_copia(arm, malla, mat_negro, (2.6 + idx * 0.85, 0.0, -1.45), angulos_propia[idx], 0.28)

    cam_data = bpy.data.cameras.new("Camara")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 21.8
    cam_obj = bpy.data.objects.new("Camara", cam_data)
    escena.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -12.0, 1.92)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    escena.camera = cam_obj

    os.makedirs(os.path.dirname(os.path.abspath(ruta_salida)), exist_ok=True)
    escena.render.filepath = os.path.abspath(ruta_salida)
    bpy.ops.render.render(write_still=True)
    print(f"[Port-Semblant] Siluetas Mundo 3 guardadas en {ruta_salida}")


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    usar_finales = "--finales" in argv
    ruta = os.path.join(CARPETA_CAPTURAS, "personajes-mundo3-siluetas.png")
    if "--salida" in argv:
        ruta = argv[argv.index("--salida") + 1]
    renderizar_siluetas(ruta, usar_finales=usar_finales)
