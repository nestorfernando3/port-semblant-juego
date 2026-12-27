"""
Lámina de siluetas en negro de los 9 habitantes del Mundo 2 (Almacenes del muelle), iteración 3.
Incorpora todas las correcciones de la auditoría ciega:
- Hombros blandos y caídos + cabezas generosas al estilo de los dibujos de Néstor (sin torsos en caja).
- Lateralidad variada y acciones reales a dos manos (sin estatuas al cielo ni saludos).
- Cero colisión con el Mercado ni con el Mundo 3; todos los utensilios engrosados y girados 30-40°.
"""

import math
import os
import sys
import bpy
from mathutils import Vector

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
if DIR_M2 not in sys.path:
    sys.path.insert(0, DIR_M2)

from comun_m2 import (
    ConstructorMalla,
    limpiar_escena,
    crear_armadura_mundo2,
    vincular_armadura,
    aplicar_pose_armadura,
    CARPETA_FBX_M2,
    CARPETA_CAPTURAS,
)
from poses_m2 import CATALOGO_M2, pose_copiada_m2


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


def _bloqueo_quien_cultiva():
    """1. Quien lo cultivó (1,62 m): cabeza generosa con pelo corto despejado (sin trenza/pañuelo),
    hombros caídos, cesta honda de cosecha atrás-costado y zaranda de café venteada a dos manos."""
    m = {
        "z_cadera": 0.72, "z_columna": 0.90, "z_pecho": 1.08, "z_hombro": 1.22,
        "z_cuello": 1.30, "z_cabeza": 1.40, "z_coronilla": 1.63,
        "ancho_cadera": 0.125, "z_rodilla": 0.39, "z_tobillo": 0.09,
        "ancho_hombro": 0.185, "largo_brazo": 0.27, "largo_antebrazo": 0.25, "largo_mano": 0.15,
        "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.51)
    rcab = (0.112, 0.124, 0.132)
    arm, j = crear_armadura_mundo2("Bloq_QuienCultiva", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienCultiva_Malla")

    c.anadir_pierna_canonica(j, "D", 0.090, 0.074, 0.058, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.074, 0.058, largo_pie=0.19, ancho_pie=0.062, altura_bota=0.14)
    # Blusa orgánica de hombros caídos (campana blanda, nunca rectángulo).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.60), "rx": 0.23, "ry": 0.17, "rot": (0.06, 0.10, 0.0), "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 0.88), "rx": 0.19, "ry": 0.15, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.12), "rx": 0.20, "ry": 0.15, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.16, "ry": 0.13, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.31), "rx": 0.09, "ry": 0.08, "pesos": [("Pecho", 0.4), ("Cuello", 0.6)]},
    ], segmentos=12, cerrar_abajo=False)
    # Cesta profunda de recolección atada a la cadera derecha (-X) y algo atrás (+Y) para leerse también en perfil.
    c.anadir_loft([
        {"centro": (-0.25, 0.10, 0.56), "rx": 0.105, "ry": 0.115, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.29, 0.08, 0.80), "rx": 0.155, "ry": 0.160, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
        {"centro": (-0.30, 0.08, 0.85), "rx": 0.170, "ry": 0.174, "rot": (0.14, -0.22, 0.0), "pesos": [("Cadera", 1.0)]},
    ], segmentos=12, cerrar_arriba=False)
    c.anadir_tubo([(0.0, -0.01, 1.28), (0.0, -0.02, 1.41)], [0.052, 0.048], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # Cabello corto natural con volumen suave atrás (sin trenza ni lazo ambiguo).
    c.anadir_ovoide((0.0, 0.04, 1.55), (0.118, 0.122, 0.108), rot=(-0.18, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7)
    c.anadir_brazo_canonico(j, "D", 0.058, 0.044, 0.032, manga_corta=True, escala_mano=1.45, curva_mano=0.30)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.044, 0.032, manga_corta=True, escala_mano=1.38, curva_mano=0.60)
    # Zaranda honda de café (con borde alto y asa) sostenida colgante-inclinada en Objeto.I (sin atravesar cintura en cartel!).
    pi = j["dedos_i"] + Vector((0.08, -0.06, -0.14))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.08)), "rx": 0.18, "ry": 0.22, "rot": (0.55, 0.38, 0.25), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.04)), "rx": 0.24, "ry": 0.27, "rot": (0.55, 0.38, 0.25), "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=14)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_carga():
    """2. Quien lo carga en el puerto (1,96 m): gigante arqueado de hombros curvos (ig-cuerpo-y-noche),
    hombrera monumental con cabo sobre el hombro izquierdo y gancho en J en zancada de tracción."""
    m = {
        "z_cadera": 0.88, "z_columna": 1.10, "z_pecho": 1.36, "z_hombro": 1.54,
        "z_cuello": 1.64, "z_cabeza": 1.73, "z_coronilla": 1.98,
        "ancho_cadera": 0.175, "z_rodilla": 0.46, "z_tobillo": 0.11,
        "ancho_hombro": 0.320, "largo_brazo": 0.34, "largo_antebrazo": 0.31, "largo_mano": 0.18,
        "con_objeto_d": True,
    }
    cab = (0.0, -0.03, 1.85)
    rcab = (0.128, 0.136, 0.138)
    arm, j = crear_armadura_mundo2("Bloq_QuienCarga", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienCarga_Malla")

    c.anadir_pierna_canonica(j, "D", 0.132, 0.112, 0.092, largo_pie=0.24, ancho_pie=0.088, altura_bota=0.18)
    c.anadir_pierna_canonica(j, "I", 0.132, 0.112, 0.092, largo_pie=0.24, ancho_pie=0.088, altura_bota=0.18)
    # Tórax en arco redondeado orgánico (hombros en cúpula suave, adiós bloque recto!).
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.80), "rx": 0.28, "ry": 0.22, "rot": (0.04, 0.06, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.08), "rx": 0.30, "ry": 0.24, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.38), "rx": 0.35, "ry": 0.26, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.56), "rx": 0.27, "ry": 0.21, "rot": (0.0, -0.10, 0.0), "pesos": [("Pecho", 0.9), ("Cuello", 0.1)]},
        {"centro": (0.0, -0.01, 1.66), "rx": 0.15, "ry": 0.14, "pesos": [("Pecho", 0.4), ("Cuello", 0.6)]},
    ], segmentos=14, cerrar_abajo=False)
    c.anadir_ovoide((0.24, 0.02, 1.64), (0.17, 0.23, 0.15), rot=(0.12, -0.28, 0.0), pesos=[("Pecho", 0.85), ("Hombro.I", 0.15)], seg_u=10, seg_v=7)
    c.anadir_tubo([
        (0.26, -0.18, 1.54), (0.29, -0.12, 1.74), (0.26, 0.14, 1.72), (0.24, 0.22, 1.46),
        (0.18, 0.20, 1.22), (0.19, -0.16, 1.30), (0.26, -0.18, 1.54),
    ], [0.040] * 7, [[("Pecho", 1.0)]] * 7, segmentos=6)
    c.anadir_tubo([(0.0, -0.01, 1.63), (0.0, -0.02, 1.74)], [0.082, 0.078], [[("Cuello", 1.0)]] * 2, segmentos=8)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_brazo_canonico(j, "D", 0.098, 0.080, 0.054, manga_corta=True, escala_mano=1.50, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.098, 0.080, 0.054, manga_corta=True, escala_mano=1.44, curva_mano=0.65)
    # Gancho grueso de estiba en J rotado 35° para recortarse también en perfil!
    pd = j["dedos_d"]
    c.anadir_tubo([pd + Vector((-0.10, -0.06, 0.02)), pd + Vector((0.10, 0.06, 0.02))], [0.028, 0.028], [[("Objeto.D", 1.0)]] * 2, segmentos=6)
    c.anadir_tubo([
        pd, pd + Vector((-0.03, -0.08, -0.20)), pd + Vector((-0.08, -0.16, -0.38)),
        pd + Vector((-0.20, -0.22, -0.40)), pd + Vector((-0.28, -0.20, -0.28)), pd + Vector((-0.24, -0.16, -0.17)),
    ], [0.026, 0.026, 0.028, 0.026, 0.022, 0.011], [[("Objeto.D", 1.0)]] * 6, segmentos=6)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_repinta():
    """3. Quien repinta letreros (1,79 m): gorro de papel doblado de pintor (CERO visera, CERO balde!),
    tirante suelto de overol, rodillo grueso en diagonal trabajado a DOS MANOS hacia la derecha."""
    m = {
        "z_cadera": 0.86, "z_columna": 1.05, "z_pecho": 1.24, "z_hombro": 1.39,
        "z_cuello": 1.47, "z_cabeza": 1.56, "z_coronilla": 1.80,
        "ancho_cadera": 0.125, "z_rodilla": 0.45, "z_tobillo": 0.09,
        "ancho_hombro": 0.195, "largo_brazo": 0.31, "largo_antebrazo": 0.29, "largo_mano": 0.15,
        "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.67)
    rcab = (0.110, 0.122, 0.130)
    arm, j = crear_armadura_mundo2("Bloq_QuienRepinta", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienRepinta_Malla")

    c.anadir_pierna_canonica(j, "D", 0.090, 0.078, 0.064, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.090, 0.078, 0.064, largo_pie=0.20, ancho_pie=0.066, altura_bota=0.11)
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.80), "rx": 0.20, "ry": 0.16, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.06), "rx": 0.18, "ry": 0.14, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.195, "ry": 0.14, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.40), "rx": 0.135, "ry": 0.11, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.47), "rx": 0.080, "ry": 0.075, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12)
    # Tirante suelto del overol cayendo en bucle en la cadera derecha (-X) + trapo colgando del bolsillo.
    c.anadir_tubo([(-0.14, -0.14, 1.06), (-0.27, -0.10, 0.86), (-0.29, 0.02, 0.68), (-0.18, 0.10, 0.80)], [0.026] * 4, [[("Cadera", 1.0)]] * 4, segmentos=5)
    c.anadir_tubo([(0.0, -0.01, 1.44), (0.0, -0.02, 1.56)], [0.056, 0.052], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # GORRO DE PAPEL DOBLADO DE PINTOR (barquito triangular de papel ladeado: cero visera, 100 % oficio pintor!).
    c.anadir_loft([
        {"centro": (0.0, -0.02, 1.75), "rx": 0.125, "ry": 0.165, "rot": (-0.08, 0.14, 0.18), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.01, -0.02, 1.84), "rx": 0.085, "ry": 0.195, "rot": (-0.08, 0.14, 0.18), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.02, -0.02, 1.94), "rx": 0.016, "ry": 0.105, "rot": (-0.08, 0.14, 0.18), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=6)
    c.anadir_brazo_canonico(j, "D", 0.058, 0.046, 0.034, manga_corta=True, escala_mano=1.30, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.058, 0.046, 0.034, manga_corta=True, escala_mano=1.30, curva_mano=0.74)
    # Objeto.I: Rodillo de pintor grueso de palo largo trabajado en diagonal a DOS MANOS hacia la derecha!
    pi = j["dedos_i"]
    eje = (j["dir_i"] * 0.92 + Vector((0.0, -0.35, 0.15))).normalized()
    p0 = pi - eje * 0.46  # palo largo que cruza hacia la mano derecha!
    p1 = pi + eje * 0.62
    c.anadir_tubo([p0, p1], [0.020, 0.018], [[("Objeto.I", 1.0)]] * 2, segmentos=6)
    perp = eje.cross(Vector((0.0, -1.0, 0.0))).normalized()
    p_codo = p1 + perp * 0.08 + eje * 0.05
    c.anadir_tubo([p1, p_codo], [0.015, 0.015], [[("Objeto.I", 1.0)]] * 2, segmentos=5)
    r_eje = (perp * 0.78 + Vector((0.0, -0.62, 0.0))).normalized()
    c.anadir_tubo([p_codo - r_eje * 0.18, p_codo + r_eje * 0.20], [0.068, 0.068], [[("Objeto.I", 1.0)]] * 2, segmentos=8)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_estiba_cajas():
    """4. Quien estiba cajas (1,70 m): mujer robusta, cabeza despejada con corte asimétrico limpio
    (sin gorro champiñón), haciendo palanca A DOS MANOS con pata de cabra gruesa hacia abajo-derecha."""
    m = {
        "z_cadera": 0.76, "z_columna": 0.96, "z_pecho": 1.16, "z_hombro": 1.30,
        "z_cuello": 1.38, "z_cabeza": 1.47, "z_coronilla": 1.71,
        "ancho_cadera": 0.162, "z_rodilla": 0.41, "z_tobillo": 0.10,
        "ancho_hombro": 0.250, "largo_brazo": 0.28, "largo_antebrazo": 0.26, "largo_mano": 0.16,
        "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.58)
    rcab = (0.118, 0.126, 0.130)
    arm, j = crear_armadura_mundo2("Bloq_QuienEstibaCajas", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienEstibaCajas_Malla")

    c.anadir_pierna_canonica(j, "D", 0.116, 0.098, 0.072, largo_pie=0.20, ancho_pie=0.074, altura_bota=0.22, bota_acampanada=True)
    c.anadir_pierna_canonica(j, "I", 0.116, 0.098, 0.072, largo_pie=0.20, ancho_pie=0.074, altura_bota=0.22, bota_acampanada=True)
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.70), "rx": 0.27, "ry": 0.21, "rot": (0.05, -0.08, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.25, "ry": 0.19, "pesos": [("Columna", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, -0.01, 1.18), "rx": 0.25, "ry": 0.19, "pesos": [("Pecho", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.31), "rx": 0.18, "ry": 0.14, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, -0.01, 1.38), "rx": 0.10, "ry": 0.09, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.34), (0.0, -0.02, 1.48)], [0.064, 0.058], [[("Cuello", 1.0)]] * 2, segmentos=8)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # Pelo corto con cresta/flequillo ladeado asimétrico (cabeza limpia y fuerte, nunca champiñón).
    c.anadir_loft([
        {"centro": (-0.02, -0.03, 1.66), "rx": 0.115, "ry": 0.128, "rot": (-0.15, -0.28, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (-0.07, -0.05, 1.74), "rx": 0.082, "ry": 0.108, "rot": (-0.15, -0.35, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=10)
    c.anadir_brazo_canonico(j, "D", 0.082, 0.064, 0.044, manga_corta=True, escala_mano=1.38, curva_mano=0.72)
    c.anadir_brazo_canonico(j, "I", 0.082, 0.064, 0.044, manga_corta=True, escala_mano=1.38, curva_mano=0.72)
    # Objeto.I: Pata de cabra MUY GRUESA trabajada a dos manos haciendo palanca hacia abajo-derecha!
    pi = j["dedos_i"]
    eje = (j["dir_i"] * 0.88 + Vector((0.0, -0.45, -0.08))).normalized()
    p_atras = pi - eje * 0.44  # extremo largo agarrado por la otra mano!
    p_cuello = pi + eje * 0.62
    p_curva = p_cuello + eje * 0.12 + Vector((0.0, 0.0, 0.20))
    p_una = p_curva - eje * 0.20 + Vector((0.0, 0.0, 0.10))
    c.anadir_tubo([p_atras, pi, p_cuello, p_curva, p_una], [0.026, 0.030, 0.030, 0.028, 0.018], [[("Objeto.I", 1.0)]] * 5, segmentos=6)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_quien_cuida_frigorifico():
    """5. Quien cuida la cámara frigorífica (1,85 m): parka acolchada CORTA a medio muslo con faldón
    abierto (no abrigo largo del Mercado!), capucha-collarín, orejeras y llave de válvula a DOS MANOS."""
    m = {
        "z_cadera": 0.86, "z_columna": 1.08, "z_pecho": 1.29, "z_hombro": 1.45,
        "z_cuello": 1.53, "z_cabeza": 1.63, "z_coronilla": 1.86,
        "ancho_cadera": 0.160, "z_rodilla": 0.45, "z_tobillo": 0.10,
        "ancho_hombro": 0.290, "largo_brazo": 0.31, "largo_antebrazo": 0.28, "largo_mano": 0.16,
        "con_objeto_d": True, "con_faldilla": True,
    }
    cab = (0.0, -0.04, 1.74)
    rcab = (0.118, 0.128, 0.130)
    arm, j = crear_armadura_mundo2("Bloq_QuienCuidaFrigorifico", m, cab, rcab)
    c = ConstructorMalla("Bloq_QuienCuidaFrigorifico_Malla")

    c.anadir_pierna_canonica(j, "D", 0.120, 0.104, 0.086, largo_pie=0.22, ancho_pie=0.082, altura_bota=0.22)
    c.anadir_pierna_canonica(j, "I", 0.120, 0.104, 0.086, largo_pie=0.22, ancho_pie=0.082, altura_bota=0.22)
    # Parka térmica gruesa CORTA hasta la cadera alta/muslo superior con bajo sesgado (jamás abrigo largo!).
    c.anadir_loft([
        {"centro": (0.0, 0.02, 0.72), "rx": 0.34, "ry": 0.27, "rot": (0.10, 0.14, 0.0), "pliegues": (6, 0.05, 0.2), "pesos": [("Faldilla", 0.7), ("Cadera", 0.3)]},
        {"centro": (0.0, 0.01, 0.98), "rx": 0.35, "ry": 0.27, "pesos": [("Cadera", 0.5), ("Columna", 0.5)]},
        {"centro": (0.0, 0.00, 1.24), "rx": 0.34, "ry": 0.26, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.44), "rx": 0.27, "ry": 0.22, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
        {"centro": (0.0, 0.01, 1.54), "rx": 0.18, "ry": 0.16, "pesos": [("Pecho", 0.6), ("Cuello", 0.4)]},
    ], segmentos=14, cerrar_abajo=False)
    c.anadir_ovoide((0.0, 0.18, 1.54), (0.24, 0.17, 0.14), rot=(0.35, 0.0, 0.0), pesos=[("Pecho", 0.8), ("Cuello", 0.2)], seg_u=11, seg_v=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_ovoide((0.0, -0.03, 1.81), (0.130, 0.138, 0.090), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6)
    c.anadir_tubo([(-0.12, -0.02, 1.76), (-0.15, -0.01, 1.60)], [0.044, 0.030], [[("Cabeza", 1.0)]] * 2, segmentos=6)
    c.anadir_tubo([(0.12, -0.02, 1.76), (0.15, -0.01, 1.60)], [0.044, 0.030], [[("Cabeza", 1.0)]] * 2, segmentos=6)
    c.anadir_brazo_canonico(j, "D", 0.092, 0.076, 0.056, manga_corta=False, escala_mano=1.42, curva_mano=0.72, puño_ancho=1.22)
    c.anadir_brazo_canonico(j, "I", 0.092, 0.076, 0.056, manga_corta=False, escala_mano=1.40, curva_mano=0.70, puño_ancho=1.22)
    # Objeto.D: Llave industrial gigante HORIZONTAL-DIAGONAL (palanca a DOS MANOS a altura de pecho, jamás al cielo!).
    pd = j["dedos_d"]
    eje = Vector((-0.82, -0.52, -0.22)).normalized()
    p0 = pd - eje * 0.44  # mango largo cruzando hacia la mano izquierda!
    p1 = pd + eje * 0.44
    c.anadir_tubo([p0, p1], [0.028, 0.036], [[("Objeto.D", 1.0)]] * 2, segmentos=6)
    perp = Vector((0.0, 0.0, 1.0))
    c.anadir_tubo([p1, p1 + eje * 0.08 + perp * 0.14, p1 + eje * 0.25 + perp * 0.16], [0.036, 0.032, 0.026], [[("Objeto.D", 1.0)]] * 3, segmentos=6)
    c.anadir_tubo([p1, p1 + eje * 0.08 - perp * 0.14, p1 + eje * 0.25 - perp * 0.16], [0.036, 0.032, 0.026], [[("Objeto.D", 1.0)]] * 3, segmentos=6)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_habitante_inventario():
    """6. Habitante de inventario (1,68 m): cuerpo abierto y cuello largo de Is it gone (cero coma cerrada!),
    guardapolvo con bolsillos abultados, portapapeles GRANDE girado 35° a un lado y lápiz grueso al otro."""
    m = {
        "z_cadera": 0.76, "z_columna": 0.94, "z_pecho": 1.13, "z_hombro": 1.28,
        "z_cuello": 1.36, "z_cabeza": 1.48, "z_coronilla": 1.70,
        "ancho_cadera": 0.118, "z_rodilla": 0.41, "z_tobillo": 0.09,
        "ancho_hombro": 0.190, "largo_brazo": 0.28, "largo_antebrazo": 0.26, "largo_mano": 0.15,
        "con_objeto_d": True, "con_objeto_i": True, "con_faldilla": True,
    }
    cab = (0.0, -0.03, 1.59)
    rcab = (0.112, 0.126, 0.136)
    arm, j = crear_armadura_mundo2("Bloq_HabitanteInventario", m, cab, rcab)
    c = ConstructorMalla("Bloq_HabitanteInventario_Malla")

    c.anadir_pierna_canonica(j, "D", 0.078, 0.064, 0.050, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.078, 0.064, 0.050, largo_pie=0.19, ancho_pie=0.060, altura_bota=0.10)
    c.anadir_loft([
        {"centro": (0.0, 0.03, 0.48), "rx": 0.26, "ry": 0.19, "rot": (0.10, -0.14, 0.0), "pesos": [("Faldilla", 0.75), ("Cadera", 0.25)]},
        {"centro": (0.0, 0.01, 0.78), "rx": 0.22, "ry": 0.16, "pesos": [("Cadera", 0.65), ("Columna", 0.35)]},
        {"centro": (0.0, -0.01, 1.10), "rx": 0.19, "ry": 0.14, "pesos": [("Columna", 0.4), ("Pecho", 0.6)]},
        {"centro": (0.0, -0.02, 1.29), "rx": 0.16, "ry": 0.12, "pesos": [("Pecho", 0.85), ("Cuello", 0.15)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_ovoide((-0.23, -0.02, 0.70), (0.082, 0.100, 0.125), pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], seg_u=8, seg_v=6)
    c.anadir_ovoide((0.22, -0.01, 0.68), (0.078, 0.095, 0.118), pesos=[("Cadera", 0.7), ("Faldilla", 0.3)], seg_u=8, seg_v=6)
    c.anadir_tubo([(0.0, -0.02, 1.30), (0.0, -0.03, 1.48)], [0.050, 0.044], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_ovoide((-0.02, -0.07, 1.69), (0.110, 0.095, 0.062), rot=(0.25, -0.18, 0.0), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=6)
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.032, manga_corta=False, escala_mano=1.36, curva_mano=0.45)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.032, manga_corta=False, escala_mano=1.32, curva_mano=0.65)
    # Objeto.I: Portapapeles GRANDE con pinza sobresaliendo arriba, girado 35° para leerse en 3/4, perfil y 15 m!
    pi = j["dedos_i"] + Vector((0.02, -0.02, 0.14))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.18)), "rx": 0.21, "ry": 0.028, "rot": (0.14, 0.10, 0.58), "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.24)), "rx": 0.21, "ry": 0.028, "rot": (0.14, 0.10, 0.58), "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=4)
    c.anadir_ovoide(pi + Vector((0.0, 0.0, 0.27)), (0.065, 0.042, 0.042), pesos=[("Objeto.I", 1.0)], seg_u=6, seg_v=4)
    # Objeto.D: Lápiz de carpintero grueso y largo señalando.
    pd = j["dedos_d"]
    c.anadir_tubo([pd + Vector((0.08, 0.06, 0.08)), pd + Vector((-0.24, -0.24, 0.02))], [0.024, 0.011], [[("Objeto.D", 1.0)]] * 2, segmentos=5)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_amb_canal():
    """7. Estibador mirando el canal (1,91 m): alto de hombros caídos con capucha puntiaguda larga atrás,
    adujando el GRAN ARO HUECO DE CUERDA (rotado 38° para leerse también en perfil!) con las dos manos."""
    m = {
        "z_cadera": 0.94, "z_columna": 1.14, "z_pecho": 1.35, "z_hombro": 1.50,
        "z_cuello": 1.59, "z_cabeza": 1.69, "z_coronilla": 1.92,
        "ancho_cadera": 0.125, "z_rodilla": 0.49, "z_tobillo": 0.10,
        "ancho_hombro": 0.220, "largo_brazo": 0.33, "largo_antebrazo": 0.30, "largo_mano": 0.16,
        "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.81)
    rcab = (0.114, 0.126, 0.136)
    arm, j = crear_armadura_mundo2("Bloq_AmbCanal", m, cab, rcab)
    c = ConstructorMalla("Bloq_AmbCanal_Malla")

    c.anadir_pierna_canonica(j, "D", 0.086, 0.072, 0.058, largo_pie=0.22, ancho_pie=0.068, altura_bota=0.16)
    c.anadir_pierna_canonica(j, "I", 0.086, 0.072, 0.058, largo_pie=0.22, ancho_pie=0.068, altura_bota=0.16)
    c.anadir_loft([
        {"centro": (0.0, 0.01, 0.86), "rx": 0.23, "ry": 0.17, "rot": (0.06, -0.10, 0.0), "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, 0.00, 1.14), "rx": 0.21, "ry": 0.16, "pesos": [("Columna", 0.7), ("Pecho", 0.3)]},
        {"centro": (0.0, -0.01, 1.38), "rx": 0.215, "ry": 0.155, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.51), "rx": 0.145, "ry": 0.12, "pesos": [("Pecho", 0.75), ("Cuello", 0.25)]},
        {"centro": (0.0, -0.01, 1.59), "rx": 0.085, "ry": 0.08, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_loft([
        {"centro": (0.0, 0.10, 1.50), "rx": 0.17, "ry": 0.11, "rot": (0.55, 0.0, 0.0), "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, 0.32, 1.32), "rx": 0.10, "ry": 0.06, "rot": (0.55, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
        {"centro": (0.0, 0.42, 1.20), "rx": 0.03, "ry": 0.025, "rot": (0.55, 0.0, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=8)
    c.anadir_tubo([(0.0, -0.01, 1.54), (0.0, -0.02, 1.69)], [0.054, 0.050], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_brazo_canonico(j, "D", 0.066, 0.052, 0.036, manga_corta=False, escala_mano=1.34, curva_mano=0.65)
    c.anadir_brazo_canonico(j, "I", 0.066, 0.052, 0.036, manga_corta=False, escala_mano=1.32, curva_mano=0.72)
    # Objeto.I: GRAN ARO HUECO DE CUERDA rotado 40° (visible en frente, 3/4 Y PERFIL!) + cabo colgando.
    pi = j["dedos_i"]
    centro_aro = pi + Vector((0.06, -0.04, -0.27))
    pts_aro = []
    n_aro = 18
    for k in range(n_aro + 1):
        ang = (2.0 * math.pi * k) / n_aro
        ca, sa = math.cos(ang), math.sin(ang)
        pts_aro.append(centro_aro + Vector((ca * 0.19, ca * 0.16, sa * 0.26)))
    c.anadir_tubo(pts_aro, [0.042] * len(pts_aro), [[("Objeto.I", 1.0)]] * len(pts_aro), segmentos=6, cerrar_inicio=False, cerrar_fin=False)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_amb_muelle_este():
    """8. Cargador junto al voladizo (1,74 m): coleta limpia atrás, hombros orgánicos, postura con peso
    real cargando una GRAN POLEA DE CARGA CIRCULAR CON GANCHO FORJADO (3x más grande y rotunda!)."""
    m = {
        "z_cadera": 0.80, "z_columna": 0.99, "z_pecho": 1.19, "z_hombro": 1.34,
        "z_cuello": 1.42, "z_cabeza": 1.52, "z_coronilla": 1.75,
        "ancho_cadera": 0.138, "z_rodilla": 0.43, "z_tobillo": 0.09,
        "ancho_hombro": 0.245, "largo_brazo": 0.29, "largo_antebrazo": 0.27, "largo_mano": 0.15,
        "con_objeto_d": True, "con_pelo": True,
    }
    cab = (0.0, -0.03, 1.64)
    rcab = (0.114, 0.124, 0.132)
    arm, j = crear_armadura_mundo2("Bloq_AmbMuelleEste", m, cab, rcab)
    c = ConstructorMalla("Bloq_AmbMuelleEste_Malla")

    c.anadir_pierna_canonica(j, "D", 0.100, 0.088, 0.068, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.14)
    c.anadir_pierna_canonica(j, "I", 0.100, 0.088, 0.068, largo_pie=0.20, ancho_pie=0.068, altura_bota=0.14)
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.76), "rx": 0.21, "ry": 0.17, "pesos": [("Cadera", 0.8), ("Columna", 0.2)]},
        {"centro": (0.0, -0.01, 1.00), "rx": 0.23, "ry": 0.18, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.22), "rx": 0.25, "ry": 0.185, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.35), "rx": 0.175, "ry": 0.135, "pesos": [("Pecho", 0.8), ("Cuello", 0.2)]},
        {"centro": (0.0, -0.01, 1.42), "rx": 0.095, "ry": 0.085, "pesos": [("Pecho", 0.35), ("Cuello", 0.65)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.38), (0.0, -0.02, 1.52)], [0.058, 0.052], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    c.anadir_tubo([(0.0, 0.08, 1.66), (0.03, 0.20, 1.63), (0.05, 0.29, 1.52), (0.06, 0.31, 1.40)], [0.044, 0.054, 0.042, 0.020], [[("Pelo", 1.0)]] * 4, segmentos=7)
    c.anadir_brazo_canonico(j, "D", 0.076, 0.058, 0.040, manga_corta=True, escala_mano=1.34, curva_mano=0.68)
    c.anadir_brazo_canonico(j, "I", 0.076, 0.058, 0.040, manga_corta=True, escala_mano=1.32, curva_mano=0.55)
    # Objeto.D: GRAN POLEA / POLIPASTO DE CARGA (cuerpo ovalado con roldana acanalada + gran gancho forjado abajo!).
    pd = j["dedos_d"]
    p_anilla = pd + Vector((-0.02, -0.02, -0.10))
    c.anadir_tubo([pd, p_anilla], [0.020, 0.022], [[("Objeto.D", 1.0)]] * 2, segmentos=6)
    c.anadir_ovoide(p_anilla + Vector((0.0, 0.0, -0.17)), (0.145, 0.095, 0.175), rot=(0.0, 0.0, 0.55), pesos=[("Objeto.D", 1.0)], seg_u=12, seg_v=8)
    # Gran gancho de carga forjado debajo de la polea (inconfundible a 15 m y en perfil!).
    p_gan = p_anilla + Vector((0.0, 0.0, -0.34))
    c.anadir_tubo([
        p_gan, p_gan + Vector((0.0, 0.0, -0.10)), p_gan + Vector((-0.10, -0.06, -0.19)),
        p_gan + Vector((-0.15, -0.08, -0.10)), p_gan + Vector((-0.11, -0.06, -0.03)),
    ], [0.024, 0.024, 0.026, 0.022, 0.014], [[("Objeto.D", 1.0)]] * 5, segmentos=6)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


def _bloqueo_amb_mesa_origen():
    """9. Operario junto a la mesa de origen (1,58 m): adulta menuda erguida-inclinada hacia atrás
    (cero lectura de niña ni disco!), sosteniendo en alto una JARRA / BOTE ALTO DE MUESTRAS DE CAFÉ
    CON ASA para olerlo y un calador puntiagudo al costado derecho."""
    m = {
        "z_cadera": 0.72, "z_columna": 0.90, "z_pecho": 1.08, "z_hombro": 1.21,
        "z_cuello": 1.28, "z_cabeza": 1.38, "z_coronilla": 1.60,
        "ancho_cadera": 0.125, "z_rodilla": 0.39, "z_tobillo": 0.08,
        "ancho_hombro": 0.190, "largo_brazo": 0.25, "largo_antebrazo": 0.23, "largo_mano": 0.14,
        "con_objeto_d": True, "con_objeto_i": True,
    }
    cab = (0.0, -0.03, 1.49)
    rcab = (0.108, 0.118, 0.124)
    arm, j = crear_armadura_mundo2("Bloq_AmbMesaOrigen", m, cab, rcab)
    c = ConstructorMalla("Bloq_AmbMesaOrigen_Malla")

    c.anadir_pierna_canonica(j, "D", 0.084, 0.070, 0.054, largo_pie=0.18, ancho_pie=0.058, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.084, 0.070, 0.054, largo_pie=0.18, ancho_pie=0.058, altura_bota=0.10)
    c.anadir_loft([
        {"centro": (0.0, -0.01, 0.56), "rx": 0.23, "ry": 0.17, "rot": (0.06, -0.14, 0.0), "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 0.86), "rx": 0.185, "ry": 0.145, "pesos": [("Columna", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.0, -0.01, 1.12), "rx": 0.190, "ry": 0.140, "pesos": [("Pecho", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.140, "ry": 0.110, "pesos": [("Pecho", 0.7), ("Cuello", 0.3)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_tubo([(0.0, -0.01, 1.24), (0.0, -0.02, 1.38)], [0.048, 0.044], [[("Cuello", 1.0)]] * 2, segmentos=7)
    c.anadir_ovoide(cab, rcab, pesos=[("Cabeza", 1.0)], seg_u=11, seg_v=8)
    # Melena recta asimétrica corta a la mandíbula.
    c.anadir_loft([
        {"centro": (0.01, 0.01, 1.36), "rx": 0.165, "ry": 0.145, "rot": (0.04, 0.20, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.00, 0.00, 1.50), "rx": 0.142, "ry": 0.135, "pesos": [("Cabeza", 1.0)]},
        {"centro": (0.00, -0.01, 1.60), "rx": 0.105, "ry": 0.108, "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, cerrar_abajo=False)
    c.anadir_brazo_canonico(j, "D", 0.056, 0.044, 0.032, manga_corta=True, escala_mano=1.32, curva_mano=0.58)
    c.anadir_brazo_canonico(j, "I", 0.056, 0.044, 0.032, manga_corta=True, escala_mano=1.32, curva_mano=0.65)
    # Objeto.D: Calador de sacos grueso y largo con empuñadura.
    pd = j["dedos_d"]
    c.anadir_tubo([pd + Vector((0.10, 0.06, 0.04)), pd + Vector((-0.14, -0.14, -0.06)), pd + Vector((-0.36, -0.28, -0.14))], [0.028, 0.032, 0.010], [[("Objeto.D", 1.0)]] * 3, segmentos=6)
    # Objeto.I: JARRA / BOTE ALTO CÓNICO DE MUESTRAS DE CAFÉ con cuello estrecho, pico y gran asa en C!
    pi = j["dedos_i"] + Vector((0.08, -0.04, -0.02))
    c.anadir_loft([
        {"centro": pi + Vector((0.0, 0.0, -0.14)), "rx": 0.105, "ry": 0.105, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.04)), "rx": 0.075, "ry": 0.075, "pesos": [("Objeto.I", 1.0)]},
        {"centro": pi + Vector((0.0, 0.0, 0.14)), "rx": 0.095, "ry": 0.095, "pesos": [("Objeto.I", 1.0)]},
    ], segmentos=10, cerrar_arriba=False)
    c.anadir_tubo([
        pi + Vector((0.08, 0.0, 0.10)), pi + Vector((0.17, 0.0, 0.04)),
        pi + Vector((0.16, 0.0, -0.08)), pi + Vector((0.09, 0.0, -0.11)),
    ], [0.016] * 4, [[("Objeto.I", 1.0)]] * 4, segmentos=5)
    malla = c.finalizar()
    vincular_armadura(malla, arm)
    return arm, malla


CONSTRUCTORES_BLOQUEO = [
    _bloqueo_quien_cultiva,
    _bloqueo_quien_carga,
    _bloqueo_quien_repinta,
    _bloqueo_quien_estiba_cajas,
    _bloqueo_quien_cuida_frigorifico,
    _bloqueo_habitante_inventario,
    _bloqueo_amb_canal,
    _bloqueo_amb_muelle_este,
    _bloqueo_amb_mesa_origen,
]


def cargar_o_construir(idx, usar_finales):
    if not usar_finales:
        return CONSTRUCTORES_BLOQUEO[idx]()
    nombre_fbx = CATALOGO_M2[idx]["archivo"]
    ruta = os.path.join(CARPETA_FBX_M2, f"{nombre_fbx}.fbx")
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
    pose_coop = pose_copiada_m2()

    paso_x = 2.25
    x0 = -paso_x * 4.0
    angulos_propia = [38.0, 22.0, -24.0, 32.0, 24.0, 28.0, 26.0, 24.0, 30.0]

    for idx, ficha in enumerate(CATALOGO_M2):
        arm, malla = cargar_o_construir(idx, usar_finales)
        aplicar_pose_armadura(arm, pose_coop, grav_d=ficha["grav_d"] * 0.3, grav_i=ficha["grav_i"] * 0.3)
        colocar_copia(arm, malla, mat_negro, (x0 + idx * paso_x, 0.0, 3.35), 14.0, 0.95)

    for idx, ficha in enumerate(CATALOGO_M2):
        arm, malla = cargar_o_construir(idx, usar_finales)
        aplicar_pose_armadura(arm, ficha["pose_propia"], grav_d=ficha["grav_d"], grav_i=ficha["grav_i"])
        colocar_copia(arm, malla, mat_negro, (x0 + idx * paso_x, 0.0, 0.55), angulos_propia[idx], 1.0)

    for idx, ficha in enumerate(CATALOGO_M2):
        arm, malla = cargar_o_construir(idx, usar_finales)
        aplicar_pose_armadura(arm, ficha["pose_propia"], grav_d=ficha["grav_d"], grav_i=ficha["grav_i"])
        colocar_copia(arm, malla, mat_negro, (-9.4 + idx * 1.25, 0.0, -1.65), 82.0, 0.50)

    for idx, ficha in enumerate(CATALOGO_M2):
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
    print(f"[Port-Semblant] Siluetas Mundo 2 guardadas en {ruta_salida}")


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    usar_finales = "--finales" in argv
    ruta = os.path.join(CARPETA_CAPTURAS, "personajes-mundo2-siluetas.png")
    if "--salida" in argv:
        ruta = argv[argv.index("--salida") + 1]
    renderizar_siluetas(ruta, usar_finales=usar_finales)
