"""
Lámina de bloqueo de siluetas en negro (iteración 2) de los siete cuerpos de Port-Semblant.
Corrige todos los puntos de la crítica independiente antes de pasar al modelado final.
"""

import math
import os
import sys
import bpy
from mathutils import Vector, Euler

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun import ConstructorMalla, limpiar_escena


def crear_material_negro():
    mat = bpy.data.materials.new("SiluetaNegra")
    mat.use_nodes = True
    nodos = mat.node_tree.nodes
    enlaces = mat.node_tree.links
    nodos.clear()
    emision = nodos.new("ShaderNodeEmission")
    emision.inputs["Color"].default_value = (0.02, 0.02, 0.022, 1.0)
    emision.inputs["Strength"].default_value = 1.0
    salida = nodos.new("ShaderNodeOutputMaterial")
    enlaces.new(emision.outputs["Emission"], salida.inputs["Surface"])
    return mat


def anadir_bota(c, tobillo, direccion_punta, altura_suela=0.045, largo=0.19, ancho=0.068, caña_extra=0.0):
    """Pie y bota de trabajo real con talón, empeine y puntera direccional (nunca bolitas redondas)."""
    p_tob = Vector(tobillo)
    fwd = Vector((direccion_punta[0], direccion_punta[1], 0.0)).normalized()
    lat = Vector((-fwd.y, fwd.x, 0.0))
    # Talón atrás, empeine al frente, suela plana en Z=0.
    p_talon = Vector((p_tob.x, p_tob.y, altura_suela)) - fwd * (largo * 0.30)
    p_medio = Vector((p_tob.x, p_tob.y, altura_suela * 1.15)) + fwd * (largo * 0.22)
    p_punta = Vector((p_tob.x, p_tob.y, altura_suela * 0.72)) + fwd * (largo * 0.72)
    c.anadir_tubo(
        [p_talon, p_medio, p_punta],
        [(ancho * 0.85, altura_suela), (ancho * 0.96, altura_suela * 1.15), (ancho * 0.62, altura_suela * 0.68)],
        [[("Cadera", 1)]] * 3, segmentos=8, referencia=lat,
    )
    if caña_extra > 0.0:
        c.anadir_tubo(
            [Vector((p_tob.x, p_tob.y, altura_suela * 1.2)), Vector((p_tob.x, p_tob.y, p_tob.z + caña_extra))],
            [ancho * 0.92, ancho * 1.16],
            [[("Cadera", 1)]] * 2, segmentos=8,
        )


def anadir_pez_colgado(c, origen, largo=0.40, ancho=0.11, giro_z=0.0, inclinacion_x=0.08):
    """Silueta clara y recortada de un pescado abierto/colgado de la cola (legible a 15 m)."""
    o = Vector(origen)
    m = Euler((inclinacion_x, 0.0, giro_z), "XYZ").to_matrix()
    # Cuerda corta + aleta caudal en V abierta arriba + cuerpo ancho abajo con cabeza apuntada.
    p_cuerda = o + m @ Vector((0, 0, -0.06))
    c.anadir_tubo([o, p_cuerda], [0.008, 0.008], [[("Mano.D", 1)]] * 2, segmentos=5)
    # Dos lóbulos de la cola en V (espacio negativo inconfundible de pez).
    p_nudo = p_cuerda + m @ Vector((0, 0, -0.055))
    c.anadir_tubo([p_nudo, p_cuerda + m @ Vector((-ancho * 0.78, 0, 0.015))], [0.018, 0.010], [[("Mano.D", 1)]] * 2, segmentos=5)
    c.anadir_tubo([p_nudo, p_cuerda + m @ Vector((ancho * 0.78, 0, 0.015))], [0.018, 0.010], [[("Mano.D", 1)]] * 2, segmentos=5)
    # Cuerpo abierto/aplanado del pescado colgando.
    anillos = [
        {"centro": p_nudo, "rx": ancho * 0.24, "ry": 0.018},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.30)), "rx": ancho * 0.85, "ry": 0.026},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.62)), "rx": ancho * 1.00, "ry": 0.028},
        {"centro": p_nudo + m @ Vector((0, 0, -largo * 0.88)), "rx": ancho * 0.56, "ry": 0.022},
        {"centro": p_nudo + m @ Vector((0, 0, -largo)), "rx": ancho * 0.14, "ry": 0.014},
    ]
    for a in anillos:
        a["rot"] = (inclinacion_x, 0.0, giro_z)
    c.anadir_loft(anillos, segmentos=10)


def cuerpo_quien_seca():
    """
    1. Quien seca el pescado (~2.02 m): alto, delgado, hombros caídos y cabeza inclinada (Is it gone),
    bajo de gabán abierto y sesgado, piernas en contrapposto real, mano grande alzando una vara corta
    con dos pescados abiertos colgando en espacio negativo + otra mano tendida con bandeja de sal.
    """
    c = ConstructorMalla("Bloqueo_QuienSeca")
    # Piernas largas asimétricas en apoyo de contrapposto (peso en pierna izq. +X, derecha adelantada y flexionada).
    c.anadir_tubo(
        [(0.11, 0.04, 0.96), (0.14, 0.06, 0.50), (0.15, 0.05, 0.08)],
        [0.088, 0.070, 0.056], [[("Cadera", 1)]] * 3, segmentos=9,
    )
    c.anadir_tubo(
        [(-0.12, 0.01, 0.94), (-0.19, -0.10, 0.49), (-0.16, -0.18, 0.08)],
        [0.088, 0.070, 0.056], [[("Cadera", 1)]] * 3, segmentos=9,
    )
    anadir_bota(c, (0.15, 0.05, 0.08), (0.35, -0.94), largo=0.20, ancho=0.062)
    anadir_bota(c, (-0.16, -0.18, 0.08), (-0.42, -0.91), largo=0.20, ancho=0.062)

    # Gabán largo de faena de campana orgánica (Is it gone), eje en curva S suave,
    # bajo SESGADO y abierto al paso (nunca cortado a regla horizontal).
    def forma_abierta(ang, rx, ry):
        # Abertura frontal en el faldón y caída asimétrica atrás/costado.
        onda = 1.0 + math.sin(ang * 3.0 + 0.7) * 0.09 + math.cos(ang * 5.0) * 0.04
        return math.cos(ang) * rx * onda, math.sin(ang) * ry * onda

    c.anadir_loft([
        {"centro": (0.04, 0.07, 0.44), "rx": 0.28, "ry": 0.22, "rot": (0.14, -0.22, 0.0), "forma": forma_abierta},
        {"centro": (0.02, 0.03, 0.76), "rx": 0.24, "ry": 0.19, "rot": (0.08, -0.12, 0.0), "forma": forma_abierta},
        {"centro": (0.00, 0.00, 1.06), "rx": 0.20, "ry": 0.16, "rot": (0.02, -0.05, 0.0)},
        {"centro": (0.03, -0.03, 1.36), "rx": 0.21, "ry": 0.15, "rot": (-0.04, 0.10, 0.0)},
        # Hombros caídos muy asimétricos (Is it gone).
        {"centro": (0.05, -0.05, 1.56), "rx": 0.24, "ry": 0.14, "rot": (-0.06, 0.24, 0.0)},
        {"centro": (0.06, -0.06, 1.66), "rx": 0.12, "ry": 0.10, "rot": (-0.06, 0.18, 0.0)},
    ], segmentos=16, cerrar_abajo=False, ruido=0.007, semilla=1)
    # Solapas caídas asimétricas (ropa de trabajo actual, cuello abierto).
    c.anadir_tubo([(0.12, -0.10, 1.54), (0.14, -0.12, 1.66), (0.07, -0.09, 1.70)], [0.032, 0.036, 0.018], [[("Pecho", 1)]] * 3, segmentos=6)
    c.anadir_tubo([(-0.04, -0.11, 1.48), (-0.07, -0.13, 1.60), (0.00, -0.09, 1.66)], [0.032, 0.036, 0.018], [[("Pecho", 1)]] * 3, segmentos=6)

    # Cuello largo de grulla y cabeza ovalada muy inclinada (sin moño de institutriz: pelo corto raso).
    c.anadir_tubo([(0.06, -0.06, 1.64), (0.09, -0.09, 1.77), (0.12, -0.11, 1.84)], [0.052, 0.044, 0.042], [[("Cuello", 1)]] * 3, segmentos=8)
    c.anadir_ovoide((0.15, -0.12, 1.94), (0.096, 0.116, 0.134), rot=(0.10, -0.32, 0.05))

    # Brazo derecho (-X) alzado sosteniendo firmemente por el mango la vara corta de secado con dos pescados.
    c.anadir_tubo(
        [(-0.18, -0.04, 1.50), (-0.36, -0.08, 1.42), (-0.48, -0.18, 1.58), (-0.54, -0.24, 1.72)],
        [0.062, 0.050, 0.042, 0.035], [[("Brazo.D", 1)]] * 4, segmentos=8,
    )
    c.anadir_mano((-0.54, -0.24, 1.72), (-0.80, -0.35, 0.42), (0.35, -0.60, 0.68), escala=1.35, curva=0.82)
    # Vara corta de secado sujeta en la mano y proyectada hacia fuera con dos pescados recortados.
    v0 = Vector((-0.52, -0.26, 1.74))
    v1 = Vector((-1.12, -0.34, 1.68))
    c.anadir_tubo([v0, v1], [0.015, 0.013], [[("Mano.D", 1)]] * 2, segmentos=6)
    anadir_pez_colgado(c, v0.lerp(v1, 0.46), largo=0.40, ancho=0.098, giro_z=0.16, inclinacion_x=0.05)
    anadir_pez_colgado(c, v0.lerp(v1, 0.90), largo=0.46, ancho=0.108, giro_z=-0.20, inclinacion_x=-0.04)

    # Brazo izquierdo (+X) LIBRE con claro espacio negativo respecto al torso, sosteniendo gesto de inspección/sal.
    c.anadir_tubo(
        [(0.26, -0.03, 1.58), (0.44, 0.02, 1.32), (0.50, -0.14, 1.18), (0.46, -0.28, 1.24)],
        [0.062, 0.050, 0.040, 0.034], [[("Brazo.I", 1)]] * 4, segmentos=8,
    )
    c.anadir_mano((0.46, -0.28, 1.24), (0.18, -0.82, 0.35), (-0.70, -0.20, 0.65), escala=1.40, curva=0.25)
    return c.finalizar()


def cuerpo_quien_trae_vivo():
    """
    2. Quien lo trae vivo (~1.58 m): bajo, ancho, contrapeso físico real alejándose de una
    CANECA/BALDE GRANDE DE AGUA con asa en espacio negativo y cola de pez asomando por la boca.
    Sin joroba caricaturesca ni bloque detrás del hombro.
    """
    c = ConstructorMalla("Bloqueo_QuienTraeVivo")
    # Piernas firmes en paso pesado y ancho, rodillas distintas, botas altas de agua con planta direccional.
    c.anadir_tubo(
        [(-0.16, -0.02, 0.72), (-0.23, -0.10, 0.42), (-0.22, -0.08, 0.12)],
        [0.110, 0.095, 0.088], [[("Cadera", 1)]] * 3, segmentos=10,
    )
    c.anadir_tubo(
        [(0.16, 0.03, 0.72), (0.21, 0.08, 0.42), (0.24, 0.12, 0.12)],
        [0.110, 0.095, 0.088], [[("Cadera", 1)]] * 3, segmentos=10,
    )
    anadir_bota(c, (-0.22, -0.08, 0.12), (-0.45, -0.89), altura_suela=0.05, largo=0.21, ancho=0.080, caña_extra=0.28)
    anadir_bota(c, (0.24, 0.12, 0.12), (0.55, -0.83), altura_suela=0.05, largo=0.21, ancho=0.080, caña_extra=0.28)

    # Torso ancho y sólido en arco lateral real (contrapeso hacia +X al cargar el balde en -X),
    # bajo de chaqueta impermeable inclinado por la torsión de cadera.
    c.anadir_loft([
        {"centro": (0.00, 0.01, 0.64), "rx": 0.29, "ry": 0.22, "rot": (0.05, -0.20, 0.0), "pliegues": (4, 0.05, 0.3)},
        {"centro": (0.04, 0.00, 0.88), "rx": 0.31, "ry": 0.23, "rot": (0.03, -0.18, 0.0)},
        {"centro": (0.09, -0.02, 1.12), "rx": 0.29, "ry": 0.21, "rot": (0.00, -0.16, 0.0)},
        {"centro": (0.13, -0.03, 1.28), "rx": 0.24, "ry": 0.17, "rot": (-0.02, -0.18, 0.0)},
        # Cuello alzado de chubasquero sin bloque raro en el hombro.
        {"centro": (0.15, -0.04, 1.37), "rx": 0.15, "ry": 0.13, "rot": (0.02, -0.14, 0.0)},
    ], segmentos=16, cerrar_abajo=False, ruido=0.008, semilla=2)

    # Cabeza erguida con cuello visible (sin joroba caricaturesca) + gorro de faena ladeado.
    c.anadir_ovoide((0.17, -0.06, 1.47), (0.108, 0.114, 0.112), rot=(0.04, -0.12, 0.0))
    c.anadir_loft([
        {"centro": (0.17, -0.05, 1.52), "rx": 0.118, "ry": 0.124, "rot": (-0.10, -0.22, 0.0)},
        {"centro": (0.21, -0.02, 1.60), "rx": 0.098, "ry": 0.106, "rot": (-0.16, -0.34, 0.0)},
        {"centro": (0.27, 0.02, 1.63), "rx": 0.042, "ry": 0.046, "rot": (-0.22, -0.45, 0.0)},
    ], segmentos=12)

    # Brazo derecho (-X) estirado en tensión sosteniendo el ASA de un BALDE ALTO abierto alejado del muslo.
    c.anadir_tubo(
        [(-0.14, -0.02, 1.21), (-0.34, -0.05, 1.00), (-0.48, -0.12, 0.76)],
        [0.084, 0.068, 0.052], [[("Brazo.D", 1)]] * 3, segmentos=9,
    )
    c.anadir_mano((-0.48, -0.12, 0.76), (-0.18, -0.15, -0.96), (0.75, -0.40, -0.15), escala=1.32, curva=0.80)

    # BALDE / CANECA GRANDE con boca definida, asa arqueada con espacio negativo y COLA DE PEZ VIVO asomando.
    b_centro = Vector((-0.58, -0.15, 0.34))
    b_rot = (0.04, 0.14, 0.0)
    c.anadir_loft([
        {"centro": b_centro + Vector((-0.02, 0, -0.20)), "rx": 0.145, "ry": 0.145, "rot": b_rot},
        {"centro": b_centro + Vector((0.02, 0, 0.14)), "rx": 0.205, "ry": 0.205, "rot": b_rot},
        {"centro": b_centro + Vector((0.03, 0, 0.18)), "rx": 0.222, "ry": 0.222, "rot": b_rot},  # labio/borde del balde
    ], segmentos=14, cerrar_arriba=False)
    # Asa arqueada bien separada (hueco claro sobre el balde en frente y perfil).
    c.anadir_tubo([
        b_centro + Vector((0.03, -0.20, 0.16)),
        b_centro + Vector((0.06, -0.12, 0.36)),
        Vector((-0.51, -0.14, 0.70)),
        b_centro + Vector((0.06, 0.12, 0.36)),
        b_centro + Vector((0.03, 0.20, 0.16)),
    ], [0.015, 0.015, 0.020, 0.015, 0.015], [[("Mano.D", 1)]] * 5, segmentos=6)
    # Cola curva de pez vivo saliendo por el borde del balde (lee "pescado vivo" a 15 metros!).
    p_pez = b_centro + Vector((-0.07, -0.06, 0.18))
    c.anadir_tubo([p_pez, p_pez + Vector((-0.09, -0.04, 0.14)), p_pez + Vector((-0.14, -0.05, 0.22))],
                  [0.055, 0.026, 0.014], [[("Mano.D", 1)]] * 3, segmentos=6)
    c.anadir_tubo([p_pez + Vector((-0.12, -0.04, 0.19)), p_pez + Vector((-0.24, -0.06, 0.27))], [0.022, 0.012], [[("Mano.D", 1)]] * 2, segmentos=5)
    c.anadir_tubo([p_pez + Vector((-0.12, -0.04, 0.19)), p_pez + Vector((-0.09, -0.04, 0.34))], [0.022, 0.012], [[("Mano.D", 1)]] * 2, segmentos=5)

    # Brazo izquierdo (+X) alzado y abierto en contrapeso real (codo doblado y mano expresiva).
    c.anadir_tubo(
        [(0.34, -0.02, 1.28), (0.56, -0.02, 1.32), (0.68, -0.14, 1.18)],
        [0.084, 0.068, 0.050], [[("Brazo.I", 1)]] * 3, segmentos=9,
    )
    c.anadir_mano((0.68, -0.14, 1.18), (0.68, -0.52, -0.45), (-0.30, -0.35, 0.88), escala=1.34, curva=0.32)
    return c.finalizar()


def cuerpo_quien_frie():
    """
    3. Quien lo fríe (~1.76 m): espalda ancha y torso girado alejándose del fogón,
    melena asimétrica de Staring at the woods, ESPUMADERA ANCHA girada 3/4 en espacio negativo
    (nunca de canto) y brazo contrario tenso atrás sosteniendo un trapo/pinza (nada de saludo).
    """
    c = ConstructorMalla("Bloqueo_QuienFrie")
    # Piernas abiertas en postura plantada asimétrica, rodillas con flexión distinta y zapatos reales.
    c.anadir_tubo(
        [(-0.14, 0.03, 0.84), (-0.24, -0.06, 0.44), (-0.26, -0.04, 0.09)],
        [0.112, 0.092, 0.075], [[("Cadera", 1)]] * 3, segmentos=10,
    )
    c.anadir_tubo(
        [(0.15, 0.01, 0.84), (0.19, 0.05, 0.44), (0.22, 0.09, 0.09)],
        [0.112, 0.092, 0.075], [[("Cadera", 1)]] * 3, segmentos=10,
    )
    anadir_bota(c, (-0.26, -0.04, 0.09), (-0.52, -0.85), largo=0.20, ancho=0.072)
    anadir_bota(c, (0.22, 0.09, 0.09), (0.48, -0.88), largo=0.20, ancho=0.072)

    # Torso fuerte en torsión e inclinación hacia +X (apartándose del aceite caliente) con bajo sesgado.
    c.anadir_loft([
        {"centro": (0.02, 0.02, 0.74), "rx": 0.27, "ry": 0.20, "rot": (0.08, 0.16, -0.10), "pliegues": (5, 0.05, 0.4)},
        {"centro": (0.04, 0.00, 1.00), "rx": 0.24, "ry": 0.18, "rot": (0.04, 0.12, -0.14)},
        {"centro": (0.06, -0.01, 1.26), "rx": 0.28, "ry": 0.19, "rot": (0.00, 0.10, -0.18)},
        {"centro": (0.07, -0.01, 1.44), "rx": 0.29, "ry": 0.17, "rot": (-0.04, 0.08, -0.20)},
    ], segmentos=16, cerrar_abajo=False, ruido=0.007, semilla=3)

    # Cabeza ladeada + GRAN MELENA ASIMÉTRICA de Staring at the woods (más densa a un lado, borde inferior roto).
    c.anadir_ovoide((0.09, -0.07, 1.60), (0.104, 0.114, 0.124), rot=(0.06, 0.14, -0.16))
    c.anadir_loft([
        {"centro": (0.12, 0.05, 1.24), "rx": 0.33, "ry": 0.16, "rot": (0.06, 0.20, -0.14), "pliegues": (7, 0.12, 0.9)},
        {"centro": (0.11, 0.04, 1.42), "rx": 0.27, "ry": 0.17, "rot": (0.04, 0.15, -0.14), "pliegues": (6, 0.08, 0.3)},
        {"centro": (0.09, 0.01, 1.59), "rx": 0.21, "ry": 0.17, "rot": (0.02, 0.12, -0.14), "pliegues": (5, 0.06, 1.4)},
        {"centro": (0.07, -0.02, 1.73), "rx": 0.13, "ry": 0.13, "rot": (0.0, 0.10, -0.14)},
        {"centro": (0.06, -0.03, 1.78), "rx": 0.05, "ry": 0.05},
    ], segmentos=16, cerrar_abajo=False, ruido=0.012, semilla=33)

    # Brazo derecho (-X) extendido largo y tenso manejando la ESPUMADERA GRANDE / SARTÉN DE MANGO LARGO
    # alejada del torso y girada 3/4 para que el cazo ancho se lea de inmediato de frente, perfil y a 15 m.
    c.anadir_tubo(
        [(-0.20, -0.02, 1.40), (-0.42, -0.08, 1.32), (-0.56, -0.22, 1.24)],
        [0.092, 0.068, 0.046], [[("Brazo.D", 1)]] * 3, segmentos=9,
    )
    c.anadir_mano((-0.56, -0.22, 1.24), (-0.75, -0.60, -0.18), (0.20, -0.10, 0.96), escala=1.30, curva=0.72)
    # Mango grueso y largo saliendo en diagonal clara + pala ancha de espumadera orientada en 3/4 hacia cámara.
    m0 = Vector((-0.44, -0.16, 1.28))
    m1 = Vector((-1.02, -0.58, 1.06))
    c.anadir_tubo([m0, m1], [0.020, 0.018], [[("Mano.D", 1)]] * 2, segmentos=6)
    c.anadir_ovoide(m1 + Vector((-0.14, -0.08, -0.04)), (0.175, 0.042, 0.155), rot=(0.35, -0.25, 0.45))

    # Brazo izquierdo (+X): nada de saludo; doblado atrás-abajo sosteniendo un trapo/paño de cocina al vuelo
    # mientras el cuerpo se aparta del chisporroteo.
    c.anadir_tubo(
        [(0.34, 0.00, 1.40), (0.54, 0.06, 1.22), (0.48, -0.04, 1.00)],
        [0.092, 0.066, 0.046], [[("Brazo.I", 1)]] * 3, segmentos=9,
    )
    c.anadir_mano((0.48, -0.04, 1.00), (0.45, -0.35, -0.78), (-0.75, -0.40, -0.25), escala=1.30, curva=0.58)
    # Trapo de trabajo cayendo asimétrico de la mano (rompe el contorno y cuenta el calor).
    c.anadir_loft([
        {"centro": (0.56, -0.08, 0.90), "rx": 0.032, "ry": 0.025},
        {"centro": (0.62, -0.04, 0.72), "rx": 0.085, "ry": 0.038, "rot": (0.12, -0.25, 0.3)},
        {"centro": (0.69, 0.02, 0.56), "rx": 0.110, "ry": 0.032, "rot": (0.20, -0.35, 0.4), "pliegues": (3, 0.15, 0.5)},
    ], segmentos=10, cerrar_abajo=False)
    return c.finalizar()


def cuerpo_quien_vende_hielo():
    """
    4. Quien vende hielo (~1.90 m): demuele el muñeco rectangular. Espina dorsal curvada en diagonal
    cargando un BLOQUE DE HIELO PESADO agarrado con TENAZAS GRUESAS en espacio negativo junto a la pierna,
    gorra de visera ladeada, brazo libre en contrapeso con guante térmico grande y zancada firme.
    """
    c = ConstructorMalla("Bloqueo_QuienVendeHielo")
    # Zancada larga y firme con peso en la pierna izquierda (+X) y derecha flexionada absorbiendo carga.
    c.anadir_tubo(
        [(-0.14, 0.00, 0.94), (-0.24, -0.14, 0.50), (-0.22, -0.08, 0.10)],
        [0.102, 0.086, 0.072], [[("Cadera", 1)]] * 3, segmentos=9,
    )
    c.anadir_tubo(
        [(0.14, 0.04, 0.96), (0.22, 0.08, 0.50), (0.28, 0.16, 0.10)],
        [0.102, 0.086, 0.072], [[("Cadera", 1)]] * 3, segmentos=9,
    )
    anadir_bota(c, (-0.22, -0.08, 0.10), (-0.30, -0.95), altura_suela=0.055, largo=0.22, ancho=0.075)
    anadir_bota(c, (0.28, 0.16, 0.10), (0.45, -0.89), altura_suela=0.055, largo=0.22, ancho=0.075)

    # Chaleco térmico con curva dorsal clara hacia +X (contrapeso del bloque de hielo en -X) y bajo sesgado.
    c.anadir_loft([
        {"centro": (0.02, 0.02, 0.90), "rx": 0.22, "ry": 0.17, "rot": (0.08, -0.22, 0.0)},
        {"centro": (0.06, 0.00, 1.14), "rx": 0.25, "ry": 0.19, "rot": (0.06, -0.20, 0.0)},
        {"centro": (0.10, -0.02, 1.38), "rx": 0.28, "ry": 0.20, "rot": (0.04, -0.22, 0.0)},
        {"centro": (0.14, -0.04, 1.56), "rx": 0.27, "ry": 0.17, "rot": (0.02, -0.24, 0.0)},
    ], segmentos=14, cerrar_abajo=False, ruido=0.007, semilla=4)

    # Cuello inclinado + cabeza + GORRA CON VISERA LARGA girada para que recorte pico claro en frente y perfil.
    c.anadir_tubo([(0.14, -0.04, 1.55), (0.17, -0.08, 1.69)], [0.062, 0.055], [[("Cuello", 1)]] * 2, segmentos=8)
    c.anadir_ovoide((0.18, -0.10, 1.78), (0.098, 0.114, 0.120), rot=(0.14, -0.16, -0.35))
    c.anadir_ovoide((0.18, -0.09, 1.85), (0.106, 0.124, 0.074), rot=(0.14, -0.16, -0.35))
    # Visera pronunciada orientada al frente-lado derecho (-X/-Y) para recortar pico claro sin sobresalir atrás.
    c.anadir_loft([
        {"centro": (0.14, -0.17, 1.83), "rx": 0.090, "ry": 0.024, "rot": (0.22, -0.10, -0.35)},
        {"centro": (0.04, -0.30, 1.80), "rx": 0.068, "ry": 0.014, "rot": (0.22, -0.10, -0.35)},
    ], segmentos=10)

    # Brazo derecho (-X) cargado en tensión vertical-diagonal sosteniendo TENAZAS GRUESAS + BLOQUE DE HIELO.
    c.anadir_tubo(
        [(-0.12, -0.02, 1.48), (-0.34, -0.06, 1.24), (-0.48, -0.12, 0.98)],
        [0.072, 0.058, 0.048], [[("Brazo.D", 1)]] * 3, segmentos=8,
    )
    c.anadir_mano((-0.48, -0.12, 0.98), (-0.20, -0.18, -0.96), (0.82, -0.25, 0.10), escala=1.38, curva=0.78)

    # TENAZAS ESCULTÓRICAS GRUESAS (legibles a 15 m) mordiendo un BLOQUE ANGULAR DE HIELO suspendido.
    piv = Vector((-0.55, -0.15, 0.84))
    c.anadir_tubo(
        [piv + Vector((0.02, 0, 0.12)), piv, piv + Vector((-0.24, -0.02, -0.12)), piv + Vector((-0.26, -0.02, -0.34)), piv + Vector((-0.14, -0.02, -0.40))],
        [0.022, 0.028, 0.026, 0.024, 0.018], [[("Mano.D", 1)]] * 5, segmentos=6,
    )
    c.anadir_tubo(
        [piv + Vector((0.06, 0, 0.12)), piv, piv + Vector((0.22, -0.02, -0.12)), piv + Vector((0.24, -0.02, -0.34)), piv + Vector((0.14, -0.02, -0.40))],
        [0.022, 0.028, 0.026, 0.024, 0.018], [[("Mano.D", 1)]] * 5, segmentos=6,
    )
    # Bloque de hielo angular (prisma escultórico con aristas claras) dentro de las tenazas.
    bloque_c = piv + Vector((-0.01, -0.02, -0.34))
    rot_b = (0.08, 0.14, 0.28)
    c.anadir_loft([
        {"centro": bloque_c + Vector((0, 0, -0.17)), "rx": 0.19, "ry": 0.16, "rot": rot_b},
        {"centro": bloque_c + Vector((0.01, 0, 0.00)), "rx": 0.20, "ry": 0.17, "rot": rot_b},
        {"centro": bloque_c + Vector((-0.01, 0, 0.17)), "rx": 0.18, "ry": 0.15, "rot": rot_b},
    ], segmentos=4, cerrar_abajo=True, cerrar_arriba=True)

    # Brazo izquierdo (+X) doblado en tensión de contrapeso (codo alto, antebrazo abajo-fuera con guante grueso, sin saludo).
    c.anadir_tubo(
        [(0.38, -0.02, 1.56), (0.62, 0.02, 1.44), (0.70, -0.14, 1.24)],
        [0.072, 0.060, 0.058], [[("Brazo.I", 1)]] * 3, segmentos=8,
    )
    c.anadir_mano((0.70, -0.14, 1.24), (0.55, -0.45, -0.68), (-0.45, -0.50, 0.72), escala=1.48, curva=0.55)
    return c.finalizar()


def cuerpo_transeunte_paraguas():
    """
    5. Persona de paso 1 (~1.84 m): fidelidad directa a Luna y paraguas.
    Paraguas MÁS BAJO y recogido abrazando la silueta, codo y muñeca libres en espacio negativo,
    abrigo afinado y abierto al paso en zancada legible también de frente, bolso con correa clara.
    """
    c = ConstructorMalla("Bloqueo_TranseunteParaguas")
    # Zancada viva visible en frente 3/4 y en perfil (separación clara entre piernas y pies reales).
    c.anadir_tubo([(-0.12, -0.05, 0.66), (-0.19, -0.19, 0.34), (-0.22, -0.26, 0.08)], [0.066, 0.054, 0.044], [[("Cadera", 1)]] * 3, segmentos=8)
    c.anadir_tubo([(0.12, 0.06, 0.66), (0.18, 0.19, 0.34), (0.22, 0.26, 0.08)], [0.066, 0.054, 0.044], [[("Cadera", 1)]] * 3, segmentos=8)
    anadir_bota(c, (-0.22, -0.26, 0.08), (-0.25, -0.97), largo=0.19, ancho=0.055)
    anadir_bota(c, (0.22, 0.26, 0.08), (0.20, -0.98), largo=0.19, ancho=0.055)

    # Abrigo largo sobrio y ahusado hacia abajo (como la columna orgánica de Luna y paraguas),
    # con bajo diagonal abierto al paso (nunca recto horizontal).
    c.anadir_loft([
        {"centro": (0.00, 0.01, 0.46), "rx": 0.19, "ry": 0.24, "rot": (0.22, 0.12, 0.0), "pliegues": (4, 0.05, 0.4)},
        {"centro": (0.00, 0.00, 0.88), "rx": 0.20, "ry": 0.17, "rot": (0.08, 0.04, 0.0)},
        {"centro": (0.01, -0.02, 1.32), "rx": 0.22, "ry": 0.16, "rot": (0.04, -0.02, 0.0)},
        {"centro": (0.02, -0.04, 1.54), "rx": 0.23, "ry": 0.14, "rot": (0.06, -0.06, 0.0)},
        {"centro": (0.02, -0.05, 1.63), "rx": 0.12, "ry": 0.11},
    ], segmentos=14, cerrar_abajo=False, ruido=0.005, semilla=5)
    # Cabeza suavemente inclinada bajo el paraguas.
    c.anadir_ovoide((0.03, -0.07, 1.73), (0.094, 0.106, 0.118), rot=(0.18, -0.10, 0.0))

    # Brazo derecho (-X) con CODO Y MUÑECA claramente fuera del pecho sosteniendo la vara del paraguas.
    c.anadir_tubo(
        [(-0.20, -0.03, 1.50), (-0.36, -0.08, 1.34), (-0.34, -0.24, 1.48)],
        [0.060, 0.050, 0.038], [[("Brazo.D", 1)]] * 3, segmentos=8,
    )
    c.anadir_mano((-0.34, -0.24, 1.48), (0.18, -0.25, 0.94), (0.85, -0.20, 0.10), escala=1.14, curva=0.80)

    # PARAGUAS recogido más cerca de la cabeza, diámetro armónico e inclinado contra el viento (Luna y paraguas).
    eje = Vector((0.28, 0.12, 0.95)).normalized()
    p0 = Vector((-0.34, -0.26, 1.34))
    p_copa = p0 + eje * 0.66
    p_punta = p0 + eje * 0.78
    c.anadir_tubo([p0, p_punta], [0.014, 0.011], [[("Mano.D", 1)]] * 2, segmentos=6)
    rot_p = (-0.12, 0.28, 0.0)
    c.anadir_loft([
        {"centro": p_copa - eje * 0.14, "rx": 0.50, "ry": 0.50, "rot": rot_p, "pliegues": (8, 0.045, 0.0)},
        {"centro": p_copa - eje * 0.02, "rx": 0.39, "ry": 0.39, "rot": rot_p, "pliegues": (8, 0.03, 0.0)},
        {"centro": p_copa + eje * 0.06, "rx": 0.21, "ry": 0.21, "rot": rot_p},
        {"centro": p_copa + eje * 0.10, "rx": 0.035, "ry": 0.035, "rot": rot_p},
    ], segmentos=16, cerrar_abajo=False)

    # Brazo izquierdo (+X) separado del torso llevando bolsa colgada de asas claras en espacio negativo.
    c.anadir_tubo([(0.21, -0.02, 1.50), (0.35, 0.02, 1.24), (0.40, -0.06, 1.00)], [0.060, 0.048, 0.038], [[("Brazo.I", 1)]] * 3, segmentos=8)
    c.anadir_mano((0.40, -0.06, 1.00), (0.12, -0.15, -0.96), (-0.82, -0.25, 0.10), escala=1.12, curva=0.72)
    # Dos asas separadas dejando hueco claro + bolso rectangular blando separado de la pierna.
    b_top = Vector((0.46, -0.08, 0.90))
    c.anadir_tubo([b_top, b_top + Vector((-0.05, -0.08, -0.16))], [0.012, 0.012], [[("Mano.I", 1)]] * 2, segmentos=5)
    c.anadir_tubo([b_top, b_top + Vector((0.06, 0.08, -0.16))], [0.012, 0.012], [[("Mano.I", 1)]] * 2, segmentos=5)
    c.anadir_loft([
        {"centro": b_top + Vector((0.02, 0.00, -0.16)), "rx": 0.075, "ry": 0.135, "rot": (0.08, 0.12, 0.15)},
        {"centro": b_top + Vector((0.05, 0.02, -0.40)), "rx": 0.095, "ry": 0.165, "rot": (0.08, 0.12, 0.15)},
    ], segmentos=10, ruido=0.008, semilla=55)
    return c.finalizar()


def cuerpo_transeunte_mochila():
    """
    6. Persona de paso 2 (~1.50 m, Baile): energía de zancada abierta también en frente 3/4,
    mano alzada bien despegada de la cara en espacio negativo, mochila definida más baja y limpia.
    """
    c = ConstructorMalla("Bloqueo_TranseunteMochila")
    # Zancada ágil con separación amplia entre muslos, rodillas y zapatillas (espacio negativo claro en 3/4 y perfil).
    c.anadir_tubo([(-0.13, 0.01, 0.72), (-0.26, -0.18, 0.39), (-0.30, -0.32, 0.09)], [0.088, 0.096, 0.050], [[("Cadera", 1)]] * 3, segmentos=10)
    c.anadir_tubo([(0.13, 0.07, 0.72), (0.22, 0.24, 0.42), (0.28, 0.38, 0.12)], [0.088, 0.096, 0.050], [[("Cadera", 1)]] * 3, segmentos=10)
    anadir_bota(c, (-0.30, -0.32, 0.09), (-0.35, -0.94), altura_suela=0.042, largo=0.19, ancho=0.060)
    anadir_bota(c, (0.28, 0.38, 0.12), (0.25, -0.97), altura_suela=0.042, largo=0.19, ancho=0.060)

    # Torso inclinado adelante en diagonal de Baile + chaqueta corta abierta al vuelo.
    c.anadir_loft([
        {"centro": (0.00, 0.06, 0.68), "rx": 0.18, "ry": 0.16, "rot": (0.28, 0.0, 0.0)},
        {"centro": (0.00, -0.02, 0.92), "rx": 0.16, "ry": 0.13, "rot": (0.26, 0.0, 0.0)},
        {"centro": (0.00, -0.10, 1.15), "rx": 0.18, "ry": 0.13, "rot": (0.22, 0.0, 0.0)},
    ], segmentos=14)
    # Vuelo trasero vivo de chaqueta corta.
    c.anadir_loft([
        {"centro": (0.00, 0.24, 0.75), "rx": 0.21, "ry": 0.065, "rot": (0.50, 0.0, 0.0)},
        {"centro": (0.00, 0.10, 1.02), "rx": 0.17, "ry": 0.055, "rot": (0.30, 0.0, 0.0)},
    ], segmentos=10, cerrar_abajo=False)

    # Mochila clara, colocada más abajo sobre la espalda media (no como joroba sobre el hombro).
    c.anadir_loft([
        {"centro": (0.01, 0.22, 0.78), "rx": 0.15, "ry": 0.11, "rot": (0.28, 0.04, 0.0)},
        {"centro": (0.01, 0.19, 0.96), "rx": 0.16, "ry": 0.13, "rot": (0.24, 0.04, 0.0)},
        {"centro": (0.01, 0.14, 1.12), "rx": 0.13, "ry": 0.10, "rot": (0.20, 0.04, 0.0)},
    ], segmentos=12, ruido=0.008, semilla=6)
    c.anadir_ovoide((0.01, 0.30, 0.88), (0.11, 0.075, 0.10), rot=(0.24, 0.04, 0.0))

    # Cuello proyectado + cabeza viva + mechones despeinados hacia atrás.
    c.anadir_tubo([(0.00, -0.12, 1.16), (0.00, -0.18, 1.26)], [0.046, 0.042], [[("Cuello", 1)]] * 2, segmentos=8)
    c.anadir_ovoide((0.00, -0.21, 1.36), (0.094, 0.104, 0.112), rot=(0.18, 0.08, 0.0))
    c.anadir_ovoide((-0.07, -0.12, 1.46), (0.062, 0.095, 0.062), rot=(-0.35, 0.25, 0.3))
    c.anadir_ovoide((0.08, -0.11, 1.48), (0.072, 0.112, 0.058), rot=(-0.40, -0.30, -0.25))
    c.anadir_ovoide((0.01, -0.07, 1.42), (0.080, 0.098, 0.052), rot=(-0.45, 0.0, 0.0))

    # Brazo izquierdo (+X) BIEN DESPEGADO DE LA CARA en espacio negativo señalando al paso con mano expresiva.
    c.anadir_tubo(
        [(0.17, -0.09, 1.12), (0.34, -0.16, 1.04), (0.44, -0.34, 1.16)],
        [0.056, 0.046, 0.036], [[("Brazo.I", 1)]] * 3, segmentos=8,
    )
    c.anadir_mano((0.44, -0.34, 1.16), (0.52, -0.78, 0.25), (-0.30, -0.25, 0.90), escala=1.22, curva=0.22)

    # Brazo derecho (-X) lanzado atrás-fuera en equilibrio vivo de Baile.
    c.anadir_tubo(
        [(-0.17, -0.09, 1.12), (-0.34, 0.06, 0.98), (-0.46, 0.26, 0.88)],
        [0.056, 0.046, 0.036], [[("Brazo.D", 1)]] * 3, segmentos=8,
    )
    c.anadir_mano((-0.46, 0.26, 0.88), (-0.42, 0.78, -0.35), (0.55, 0.35, 0.70), escala=1.22, curva=0.25)
    return c.finalizar()


def cuerpo_la_figura():
    """
    7. La Figura (~1.94 m flotando): la silueta MÁS LIGERA, ESBELTA Y SUSPENDIDA de toda la lámina.
    Sin base piramidal ni corte horizontal: velo estrecho sinuoso que se deshace en colas irregulares
    suspendidas sobre el suelo; UN SOLO BRAZO articulado (codo, antebrazo, muñeca, mano alargada)
    bien sacado al espacio negativo (como Muerte y mano); hilo de tinta libre y vivo; círculo abierto caligráfico.
    """
    c = ConstructorMalla("Bloqueo_LaFigura")
    # Cuerpo etéreo esbelto en S vertical, suspendido ~0.26 m sobre el suelo con jirones/colas que flotan.
    anillos = []
    for j in range(15):
        t = j / 14.0
        z = 0.28 + t * 1.28
        abajo = 1.0 - t
        if t < 0.32:
            r = 0.22 - t * 0.22  # estrecho, sin falda piramidal pesada!
        elif t < 0.72:
            r = 0.15 - (t - 0.32) * 0.08
        elif t < 0.90:
            r = 0.118 + math.sin((t - 0.72) / 0.18 * math.pi) * 0.025
        else:
            r = 0.118 * (1.0 - (t - 0.90) / 0.10 * 0.72)
        ond_x = math.sin(t * 3.1 - 0.4) * 0.045
        ond_y = 0.12 * abajo * abajo + math.cos(t * 2.3) * 0.02
        anillos.append({
            "centro": (ond_x, ond_y, z),
            "rx": r,
            "ry": r * (0.85 + 0.20 * abajo),
            "pliegues": (5, 0.14 * abajo, t * 2.8),
        })
    c.anadir_loft(anillos, segmentos=20, cerrar_abajo=False, cerrar_arriba=True)

    # Cuatro jirones/colas finas e irregulares deshaciéndose en aguada por debajo del velo (suspendidas, nunca tocando plano).
    jirones = [
        [(0.06, 0.10, 0.42), (0.12, 0.18, 0.24), (0.16, 0.26, 0.11)],
        [(-0.08, 0.06, 0.38), (-0.12, 0.14, 0.22), (-0.11, 0.20, 0.14)],
        [(0.00, 0.14, 0.34), (0.04, 0.26, 0.17), (0.08, 0.36, 0.07)],
        [(-0.02, -0.04, 0.36), (-0.04, 0.02, 0.23), (-0.03, 0.05, 0.18)],
    ]
    for pts_j in jirones:
        c.anadir_tubo(pts_j, [0.055, 0.028, 0.006], [[("Cadera", 1)]] * 3, segmentos=6)

    # CÍRCULO ABIERTO caligráfico con ligera inclinación 3/4 (en Unity hace billboard a cámara, aquí se lee abierto en frente y perfil).
    centro_c = Vector((0.02, -0.02, 1.79))
    radio_c = 0.160
    rot_c = Euler((0.08, 0.05, -0.45), "XYZ").to_matrix()
    pts_arco = []
    rads_arco = []
    n_arc = 24
    for i in range(n_arc):
        u = i / (n_arc - 1)
        ang = math.radians(24.0 + u * 282.0)  # apertura clara de 78 grados
        local = Vector((math.cos(ang) * radio_c * 0.94, 0.0, math.sin(ang) * radio_c * 1.08))
        pts_arco.append(centro_c + rot_c @ local)
        rads_arco.append(0.032 * (1.0 - 0.68 * u) + 0.004 * math.sin(u * 11.0))
    c.anadir_tubo(pts_arco, rads_arco, [[("Cabeza", 1)]] * n_arc, segmentos=6, referencia=Vector((0.0, -1.0, 0.0)))

    # UN SOLO BRAZO (derecho, -X) SACADO LIMPIAMENTE AL ESPACIO NEGATIVO (inspirado en el brazo curvo de Muerte y mano):
    # hombro continuo -> brazo -> CODO CLARO -> antebrazo esbelto -> MUÑECA -> MANO ALARGADA trazando.
    pts_brazo = [
        (-0.08, 0.00, 1.44),
        (-0.26, -0.02, 1.38),
        (-0.42, -0.06, 1.24),  # codo marcado bien fuera del torso
        (-0.54, -0.16, 1.32),  # antebrazo alzado con gracia
        (-0.64, -0.24, 1.38),  # muñeca flexible
    ]
    rads_brazo = [0.052, 0.038, 0.030, 0.024, 0.018]
    c.anadir_tubo(pts_brazo, rads_brazo, [[("Brazo.D", 1)]] * len(pts_brazo), segmentos=8)
    # Mano etérea alargada con dedos legibles en espacio negativo.
    c.anadir_mano((-0.64, -0.24, 1.38), (-0.72, -0.58, 0.32), (0.28, -0.25, 0.92), escala=1.22, curva=0.18, separar_indice=True)

    # HILO DE TINTA VIVO saliendo de la punta de la mano en trazo libre ondulante (nunca bastón pegado a la falda).
    origen_hilo = Vector((-0.82, -0.38, 1.44))
    pts_hilo = []
    rads_hilo = []
    for i in range(22):
        u = i / 21.0
        p = origen_hilo + Vector((
            -0.36 * math.sin(u * 2.6) - 0.18 * u,
            0.22 * u + 0.10 * math.sin(u * 4.5),
            -1.15 * (u ** 1.12) + 0.14 * math.sin(u * 6.2),
        ))
        if p.z < 0.12:
            p.z = 0.12 + 0.04 * math.sin(u * 9.0)
        pts_hilo.append(p)
        rads_hilo.append(0.015 * (1.0 - 0.72 * u) + 0.004 * math.sin(u * math.pi))
    c.anadir_tubo(pts_hilo, rads_hilo, [[("Mano.D", 1)]] * len(pts_hilo), segmentos=6)
    return c.finalizar()


def renderizar_lamina(ruta_png):
    limpiar_escena()
    escena = bpy.context.scene
    escena.render.engine = "CYCLES"
    escena.cycles.device = "CPU"
    escena.cycles.samples = 8
    escena.cycles.use_denoising = False
    escena.render.resolution_x = 2400
    escena.render.resolution_y = 1280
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

    constructores = [
        ("Seca", cuerpo_quien_seca),
        ("TraeVivo", cuerpo_quien_trae_vivo),
        ("Frie", cuerpo_quien_frie),
        ("Hielo", cuerpo_quien_vende_hielo),
        ("Paraguas", cuerpo_transeunte_paraguas),
        ("Mochila", cuerpo_transeunte_mochila),
        ("Figura", cuerpo_la_figura),
    ]

    # Fila superior: 7 cuerpos en 3/4 con aire generoso para que ninguna silueta toque a la vecina.
    paso_x = 2.22
    x0 = -paso_x * 3.0
    angulos_frente = [18.0, 20.0, 22.0, 20.0, 28.0, 48.0, 14.0]
    for idx, (nombre, fn) in enumerate(constructores):
        obj = fn()
        obj.data.materials.clear()
        obj.data.materials.append(mat_negro)
        obj.location = (x0 + idx * paso_x, 0.0, 1.35)
        obj.rotation_euler = (0.0, 0.0, math.radians(angulos_frente[idx]))

    # Fila inferior izquierda: perfil y espalda (3 de espaldas como Staring at the woods, 6 de perfil).
    for idx, (nombre, fn) in enumerate(constructores):
        obj_p = fn()
        obj_p.data.materials.clear()
        obj_p.data.materials.append(mat_negro)
        obj_p.scale = (0.48, 0.48, 0.48)
        obj_p.location = (-6.85 + idx * 1.12, 0.0, -0.68)
        ang_perfil = math.radians(172.0 if idx == 2 else (78.0 if idx != 6 else 64.0))
        obj_p.rotation_euler = (0.0, 0.0, ang_perfil)

    # Fila inferior derecha: lectura a quince metros (escala reducida).
    for idx, (nombre, fn) in enumerate(constructores):
        obj_d = fn()
        obj_d.data.materials.clear()
        obj_d.data.materials.append(mat_negro)
        obj_d.scale = (0.25, 0.25, 0.25)
        obj_d.location = (1.95 + idx * 0.78, 0.0, -0.52)
        obj_d.rotation_euler = (0.0, 0.0, math.radians(angulos_frente[idx]))

    cam_data = bpy.data.cameras.new("Camara")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 16.4
    cam_obj = bpy.data.objects.new("Camara", cam_data)
    escena.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -10.0, 1.58)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    escena.camera = cam_obj

    os.makedirs(os.path.dirname(os.path.abspath(ruta_png)), exist_ok=True)
    escena.render.filepath = os.path.abspath(ruta_png)
    bpy.ops.render.render(write_still=True)
    print(f"[Port-Semblant] Lámina de siluetas v2 guardada en {ruta_png}")


if __name__ == "__main__":
    salida = os.path.abspath(os.path.join(DIR_ACTUAL, "..", "..", "..", "Capturas", "personajes-siluetas.png"))
    renderizar_lamina(salida)
