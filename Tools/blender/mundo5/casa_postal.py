"""Genera los modelos del signo clave del Mundo 5: la casa de la postal por fuera y por dentro.

Referencias de Néstor:
  - ig-girasol.png: casita con hastial ligeramente ladeado, vano arqueado y chimenea torcida.
  - ig-cuerpo-y-noche.png: perfiles suaves y pincelada nocturna densa.
  - ig-city-lights.png: ventanas encendidas en la noche sobre fachadas oscuras.

Exporta en Assets/PortSemblant/Modelos/Mundo5/:
  - casa_postal_exterior.fbx (<= 3800 tris): fachada de la postal, sala hueca transitable
    con puerta arqueada de 2,4 m y evidencia visible de construcción reciente (ladrillos frescos,
    puntales de madera y escalera de obra junto al costado).
  - casa_postal_interior.fbx (<= 2400 tris): mesa de madera, lámpara encendida, platos y tazas,
    sillas ligeramente torcidas, alacena con postal apoyada, alfombra y cortina doméstica.
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun_m5 import (
    caja_u,
    cilindro_u,
    esfera_u,
    exportar_m5,
    lamina_u,
    limpiar_escena,
    liston_u,
    mano_de_dibujo,
    prisma_u,
    revolucion_u,
    tubo_u,
)


def _ventana_postigos(prefijo, cx, cy, z_frente, ancho=1.12, alto=1.62, abierta=True):
    """Ventana nocturna con luz interior cálida y dos hojas de postigos de celosía."""
    piezas = []
    # Marco de madera oscura y hueco iluminado.
    piezas.append(caja_u(f"{prefijo}_marco_sup", cx, cy + alto * 0.5 + 0.05, z_frente + 0.04, ancho + 0.20, 0.11, 0.14, "madera_oscura"))
    piezas.append(caja_u(f"{prefijo}_alfeizar", cx, cy - alto * 0.5 - 0.06, z_frente + 0.08, ancho + 0.28, 0.12, 0.22, "piedra_clara"))
    piezas.append(caja_u(f"{prefijo}_jamba_i", cx - ancho * 0.5 - 0.05, cy, z_frente + 0.04, 0.10, alto, 0.12, "madera_oscura"))
    piezas.append(caja_u(f"{prefijo}_jamba_d", cx + ancho * 0.5 + 0.05, cy, z_frente + 0.04, 0.10, alto, 0.12, "madera_oscura"))
    # Vidrio nocturno encendido (recoge luz cálida en grisalla y óleo).
    piezas.append(caja_u(f"{prefijo}_luz", cx, cy, z_frente - 0.01, ancho - 0.04, alto - 0.06, 0.05, "luz_fiesta"))
    # Parteluz en cruz fina.
    piezas.append(caja_u(f"{prefijo}_cruz_v", cx, cy, z_frente + 0.025, 0.05, alto - 0.04, 0.04, "madera_oscura"))
    piezas.append(caja_u(f"{prefijo}_cruz_h", cx, cy + 0.14, z_frente + 0.025, ancho - 0.04, 0.05, 0.04, "madera_oscura"))

    # Dos postigos abiertos hacia los lados con ligera asimetría manual.
    hoja_w = ancho * 0.48
    for sgn, tag, ang in ((-1.0, "i", -16.0 if abierta else -4.0), (1.0, "d", 14.0 if abierta else 4.0)):
        px = cx + sgn * (ancho * 0.5 + hoja_w * 0.5 + 0.06)
        piezas.append(
            caja_u(f"{prefijo}_post_{tag}", px, cy, z_frente + 0.08, hoja_w, alto - 0.04, 0.06, "madera_oscura", rot_u=(0.0, ang, 0.0))
        )
    return piezas


def construir_casa_exterior():
    limpiar_escena()
    piezas = []

    # Dimensiones en coordenadas Unity:
    # Fachada frontal en z = 0.0 (mira hacia +Z, la plaza); interior hueco de z = -5.6 a z = 0.0,
    # ancho x en [-4.4, +4.4], puerta frontal abierta de x in [-1.25, +1.25], y in [0, 2.85].
    zf = 0.0
    zb = -5.6
    y_piso2 = 3.35
    y_alero = 5.85

    # Zócalo de piedra a ambos lados de la entrada abierta y solera interior continua.
    piezas.append(caja_u("solera_interior", 0.0, 0.05, -2.80, 8.80, 0.10, 5.75, "piedra_calle", subdiv=(2, 1, 2)))
    piezas.append(caja_u("umbral_entrada", 0.0, 0.06, 0.24, 2.85, 0.12, 0.56, "piedra_clara"))

    # Planta baja frontal partida por el gran vano arqueado de entrada (x in [-1.25, +1.25]).
    piezas.append(caja_u("muro_frente_izq", -2.82, 1.68, zf, 3.16, 3.36, 0.36, "estuco_fachada", subdiv=(2, 2, 1)))
    piezas.append(caja_u("muro_frente_der", 2.82, 1.68, zf, 3.16, 3.36, 0.36, "estuco_fachada", subdiv=(2, 2, 1)))
    piezas.append(caja_u("zocalo_frente_izq", -2.82, 0.32, zf + 0.04, 3.22, 0.64, 0.42, "piedra_calle"))
    piezas.append(caja_u("zocalo_frente_der", 2.82, 0.32, zf + 0.04, 3.22, 0.64, 0.42, "piedra_calle"))
    piezas.append(caja_u("dintel_entrada", 0.0, 3.10, zf, 2.80, 0.52, 0.38, "estuco_fachada"))

    # Arco moldeado de piedra clara rodeando el vano de la puerta abierta.
    piezas.append(caja_u("jamba_puerta_i", -1.28, 1.42, zf + 0.08, 0.24, 2.84, 0.44, "piedra_clara"))
    piezas.append(caja_u("jamba_puerta_d", 1.28, 1.42, zf + 0.08, 0.24, 2.84, 0.44, "piedra_clara"))
    n_arco = 7
    for i in range(n_arco):
        tm = math.pi * ((i + 0.5) / n_arco)
        ax = math.cos(tm) * 1.24
        ay = 2.52 + math.sin(tm) * 0.44
        ang_z = math.degrees(math.atan2(0.44 * math.cos(tm), -1.24 * math.sin(tm)))
        piezas.append(caja_u(f"dovela_{i}", ax, ay, zf + 0.12, 0.36, 0.22, 0.28, "piedra_clara", rot_u=(0.0, 0.0, ang_z)))
    # Hoja de puerta abierta hacia el interior izquierdo (invita a entrar).
    piezas.append(caja_u("hoja_puerta_abierta", -1.16, 1.38, -0.58, 0.09, 2.62, 1.05, "madera_oscura", rot_u=(0.0, 14.0, 0.0)))

    # Ventana baja izquierda iluminada desde la sala interior.
    piezas.extend(_ventana_postigos("vent_baja_i", -2.85, 1.82, zf + 0.18, ancho=1.08, alto=1.32, abierta=True))
    # Ventana baja derecha también encendida.
    piezas.extend(_ventana_postigos("vent_baja_d", 2.85, 1.82, zf + 0.18, ancho=1.08, alto=1.32, abierta=True))

    # Planta alta de fachada frontal (de y=3.35 a y=5.85) + hastial escalonado (a la manera de ig-girasol.png).
    piezas.append(caja_u("muro_frente_alto", 0.0, 4.60, zf, 8.80, 2.50, 0.36, "estuco_fachada", subdiv=(3, 2, 1)))
    piezas.append(caja_u("cornisa_media", 0.0, y_piso2 + 0.04, zf + 0.18, 9.10, 0.18, 0.44, "piedra_clara"))
    piezas.append(caja_u("cornisa_alero", 0.0, y_alero, zf + 0.24, 9.20, 0.20, 0.56, "piedra_clara"))

    # Hastial triangular ligeramente asimétrico al frente (silueta postal inconfundible).
    perfil_hastial = [
        (-4.35, y_alero),
        (-2.20, y_alero + 0.92),
        (-0.18, y_alero + 1.62),
        (2.35, y_alero + 0.85),
        (4.35, y_alero),
    ]
    piezas.append(prisma_u("hastial_frente", perfil_hastial, 0.36, 0.0, 0.0, zf, "estuco_fachada"))
    # Ojo de buey nocturno en el hastial (anillo de piedra y luz cálida).
    piezas.append(cilindro_u("oculo_luz", -0.10, y_alero + 0.72, zf + 0.16, 0.12, 0.40, 0.40, lados=10, material="luz_fiesta", rot_b=(90.0, 0.0, 0.0)))
    pts_aro = [
        (-0.10 + math.cos(2.0 * math.pi * k / 10.0) * 0.44, y_alero + 0.72 + math.sin(2.0 * math.pi * k / 10.0) * 0.44, zf + 0.22)
        for k in range(10)
    ]
    piezas.append(tubo_u("oculo_aro", pts_aro, 0.055, lados=5, material="piedra_clara", cerrar=True))

    # Dos ventanas altas con postigos y balcón corrido de hierro forjado.
    piezas.extend(_ventana_postigos("vent_alta_i", -2.35, 4.62, zf + 0.18, ancho=1.18, alto=1.68, abierta=True))
    piezas.extend(_ventana_postigos("vent_alta_d", 2.35, 4.62, zf + 0.18, ancho=1.18, alto=1.68, abierta=True))

    # Balcón de hierro forjado (losa, 4 ménsulas y barandilla calada).
    piezas.append(caja_u("balcon_losa", 0.0, y_piso2 + 0.08, zf + 0.62, 6.20, 0.14, 1.05, "piedra_clara"))
    for bx in (-2.7, -0.9, 0.9, 2.7):
        piezas.append(liston_u(f"mensula_{bx:.1f}", (bx, y_piso2 - 0.48, zf + 0.16), (bx, y_piso2 + 0.04, zf + 1.02), 0.08, 0.09, "hierro"))
    # Barandilla: pasamanos y barrotes finos.
    piezas.append(liston_u("baranda_sup_f", (-3.06, y_piso2 + 1.02, zf + 1.10), (3.06, y_piso2 + 1.02, zf + 1.10), 0.05, 0.05, "hierro"))
    piezas.append(liston_u("baranda_inf_f", (-3.06, y_piso2 + 0.22, zf + 1.10), (3.06, y_piso2 + 0.22, zf + 1.10), 0.04, 0.04, "hierro"))
    for sgn, tag in ((-1.0, "i"), (1.0, "d")):
        piezas.append(liston_u(f"baranda_lat_{tag}", (sgn * 3.06, y_piso2 + 1.02, zf + 0.16), (sgn * 3.06, y_piso2 + 1.02, zf + 1.10), 0.05, 0.05, "hierro"))
        piezas.append(liston_u(f"baranda_lat_p_{tag}", (sgn * 3.06, y_piso2 + 0.14, zf + 1.10), (sgn * 3.06, y_piso2 + 1.04, zf + 1.10), 0.055, 0.055, "hierro"))
    for k in range(13):
        kx = -2.80 + k * (5.60 / 12.0)
        piezas.append(liston_u(f"barrote_{k}", (kx, y_piso2 + 0.16, zf + 1.10), (kx, y_piso2 + 1.02, zf + 1.10), 0.028, 0.028, "hierro"))

    # Farol cálido colgado sobre el dintel de la puerta (luz acogedora de hogar).
    piezas.append(liston_u("farol_sop", (0.0, 3.24, zf + 0.18), (0.0, 3.24, zf + 0.62), 0.04, 0.04, "hierro"))
    piezas.append(esfera_u("farol_globo", 0.0, 3.02, zf + 0.58, 0.18, 0.22, 0.18, seg_u=8, seg_v=6, material="luz_fiesta", ruido=0.05, semilla=4))

    # Muros interiores / laterales y techo del salón transitable (z de 0 a -5.6).
    piezas.append(caja_u("muro_fondo", 0.0, 2.95, zb, 8.80, 5.90, 0.34, "estuco_noche", subdiv=(2, 2, 1)))
    piezas.append(caja_u("muro_lat_izq", -4.24, 2.95, -2.80, 0.34, 5.90, 5.60, "estuco_noche", subdiv=(1, 2, 2)))
    # Costado derecho: mitad inferior abierta parcialmente en arco y mitad trasera con LADRILLOS FRESCOS (respuesta clara!).
    piezas.append(caja_u("muro_lat_der_sup", 4.24, 4.60, -2.80, 0.34, 2.50, 5.60, "estuco_noche"))
    piezas.append(caja_u("muro_lat_der_tramo", 4.24, 1.68, -4.15, 0.34, 3.36, 2.90, "ladrillo_fresco", subdiv=(1, 2, 2)))
    piezas.append(caja_u("pilar_lat_der", 4.24, 1.68, -0.45, 0.38, 3.36, 0.72, "ladrillo_fresco"))
    # Forjado / techo del salón interior (y = 3.35) para cobijar el interior.
    piezas.append(caja_u("forjado_techo", 0.0, y_piso2, -2.80, 8.60, 0.22, 5.50, "madera_oscura"))

    # Cubierta a dos aguas con teja oscura, hastial trasero cerrado y chimenea torcida (ig-girasol.png).
    perfil_hastial_fondo = [
        (-4.35, y_alero),
        (-0.12, y_alero + 1.56),
        (4.35, y_alero),
    ]
    piezas.append(prisma_u("hastial_fondo", perfil_hastial_fondo, 0.34, 0.0, 0.0, zb, "estuco_noche"))
    piezas.append(caja_u("tejado_izq", -2.30, y_alero + 0.78, -2.85, 5.10, 0.22, 6.45, "teja", subdiv=(2, 1, 2), rot_u=(0.0, 0.0, 19.5)))
    piezas.append(caja_u("tejado_der", 2.30, y_alero + 0.76, -2.85, 5.10, 0.22, 6.45, "teja", subdiv=(2, 1, 2), rot_u=(0.0, 0.0, -19.0)))
    piezas.append(caja_u("cumbrera", 0.0, y_alero + 1.62, -2.85, 0.38, 0.28, 6.50, "teja"))
    # Chimenea ligeramente inclinada al fondo izquierdo.
    piezas.append(caja_u("chimenea", -2.60, y_alero + 1.55, -4.10, 0.72, 1.55, 0.72, "ladrillo_fresco", rot_u=(3.0, 4.0, -4.5)))
    piezas.append(caja_u("remate_chimenea", -2.65, y_alero + 2.34, -4.12, 0.88, 0.16, 0.88, "piedra_clara", rot_u=(3.0, 4.0, -4.5)))

    # EVIDENCIA DE OBRA RECIENTE (Respuesta clara sin texto: construida hace poco a partir de la postal!):
    # 1. Puntales diagonales de madera apuntalando el flanco de la fachada nueva (costado derecho, x = +4.45..+5.35).
    piezas.append(liston_u("puntal_obra_1", (4.40, 4.75, -0.35), (5.38, 0.02, -0.95), 0.11, 0.11, "madera"))
    piezas.append(liston_u("puntal_obra_2", (4.40, 3.60, -1.95), (5.28, 0.02, -2.45), 0.11, 0.11, "madera"))
    piezas.append(liston_u("travesano_obra", (4.95, 1.80, -0.75), (4.95, 1.80, -2.35), 0.08, 0.08, "madera_oscura"))
    # 2. Pila irregular de ladrillos frescos y mortero junto al zócalo derecho (sin invadir el frente ni los candidatos).
    ladrillos = [
        (4.78, 0.11, -3.45, 0.42, 0.22, 0.24, 6.0),
        (5.12, 0.11, -3.65, 0.40, 0.22, 0.24, -12.0),
        (4.92, 0.33, -3.55, 0.42, 0.22, 0.24, 14.0),
        (4.84, 0.55, -3.52, 0.38, 0.22, 0.22, -4.0),
    ]
    for idx, (lx, ly, lz, wx, wy, wz, gy) in enumerate(ladrillos):
        piezas.append(caja_u(f"ladrillo_{idx}", lx, ly, lz, wx, wy, wz, "ladrillo_fresco", rot_u=(0.0, gy, 0.0)))
    # 3. Escalera de mano apoyada contra el muro izquierdo de la fachada (x = -4.55).
    piezas.append(liston_u("escalera_izq", (-4.82, 0.02, -1.30), (-4.42, 4.25, -1.30), 0.075, 0.075, "madera"))
    piezas.append(liston_u("escalera_der", (-4.82, 0.02, -2.02), (-4.42, 4.25, -2.02), 0.075, 0.075, "madera"))
    for k in range(7):
        t = (k + 0.7) / 7.8
        ex = -4.82 + 0.40 * t
        ey = 0.02 + 4.23 * t
        piezas.append(liston_u(f"peldano_{k}", (ex, ey, -1.30), (ex, ey, -2.02), 0.055, 0.045, "madera_oscura"))

    mano_de_dibujo(piezas, amplitud=0.018, frecuencia=1.4, semilla=51, proteger_suelo=True, inclinar_xz=(0.008, -0.004))
    return exportar_m5(piezas, "casa_postal_exterior.fbx", max_tris=3800, angulo_arista=48.0, apoyar_suelo=True)


def construir_casa_interior():
    """Mobiliario vivido del interior de la Casa de la Postal (se coloca en el mismo origen que la casa)."""
    limpiar_escena()
    piezas = []

    # Alfombra tejida en el centro del salón (y = 0.02 para apoyar limpia sobre la solera).
    piezas.append(caja_u("alfombra_sala", 0.15, 0.025, -3.05, 3.60, 0.03, 2.55, "tela", subdiv=(2, 1, 2)))

    # Mesa de comedor de madera (centro en (0.15, 0, -3.05), tapa en y = 0.78 m para no tapar la visual de cámara).
    mx, mz = 0.15, -3.05
    piezas.append(caja_u("mesa_tapa", mx, 0.76, mz, 1.95, 0.08, 1.12, "madera", subdiv=(2, 1, 1)))
    for dx, dz, tag in ((-0.82, -0.44, "1"), (0.82, -0.44, "2"), (-0.82, 0.44, "3"), (0.82, 0.44, "4")):
        piezas.append(liston_u(f"mesa_pata_{tag}", (mx + dx * 1.04, 0.0, mz + dz * 1.04), (mx + dx, 0.73, mz + dz), 0.075, 0.075, "madera_oscura"))
    piezas.append(liston_u("mesa_trav_l", (mx - 0.80, 0.22, mz), (mx + 0.80, 0.22, mz), 0.06, 0.06, "madera_oscura"))

    # Vida cotidiana sobre la mesa: lámpara cálida de petróleo/noche, jarra de cerámica, dos cuencos y taza.
    piezas.append(revolucion_u("lampara_pie", [(0.11, 0.0), (0.09, 0.05), (0.04, 0.14), (0.08, 0.20)], mx - 0.25, 0.80, mz + 0.06, lados=8, material="ceramica"))
    piezas.append(esfera_u("lampara_luz", mx - 0.25, 1.12, mz + 0.06, 0.14, 0.18, 0.14, seg_u=8, seg_v=6, material="luz_fiesta", ruido=0.04, semilla=9))
    piezas.append(revolucion_u("jarra", [(0.08, 0.0), (0.12, 0.10), (0.06, 0.24), (0.09, 0.29)], mx + 0.34, 0.80, mz - 0.12, lados=8, material="ceramica"))
    piezas.append(revolucion_u("cuenco_1", [(0.08, 0.0), (0.15, 0.08), (0.14, 0.10)], mx - 0.56, 0.80, mz - 0.18, lados=8, material="ceramica"))
    piezas.append(revolucion_u("cuenco_2", [(0.07, 0.0), (0.13, 0.07), (0.12, 0.09)], mx + 0.54, 0.80, mz + 0.20, lados=8, material="ceramica"))
    piezas.append(cilindro_u("taza_caliente", mx + 0.06, 0.80, mz + 0.26, 0.11, 0.055, 0.065, lados=8, material="ceramica"))

    # Dos sillas de madera ligeramente apartadas (como si alguien acabara de levantarse).
    for idx, (sx, sz, giro_y) in enumerate(((mx - 1.38, mz - 0.10, 74.0), (mx + 1.36, mz + 0.22, -108.0))):
        a = math.radians(giro_y)
        ca, sa = math.cos(a), math.sin(a)

        def loc(lx, ly, lz):
            return (sx + lx * ca + lz * sa, ly, sz - lx * sa + lz * ca)

        piezas.append(caja_u(f"silla_{idx}_asiento", sx, 0.46, sz, 0.48, 0.06, 0.46, "madera", rot_u=(0.0, giro_y, 0.0)))
        for p_i, (lx, lz) in enumerate(((-0.20, -0.19), (0.20, -0.19), (-0.20, 0.19), (0.20, 0.19))):
            piezas.append(liston_u(f"silla_{idx}_p_{p_i}", loc(lx, 0.0, lz), loc(lx, 0.45, lz), 0.05, 0.05, "madera_oscura"))
        # Respaldo ligeramente inclinado.
        piezas.append(liston_u(f"silla_{idx}_ri", loc(-0.20, 0.45, -0.19), loc(-0.20, 0.98, -0.25), 0.05, 0.05, "madera_oscura"))
        piezas.append(liston_u(f"silla_{idx}_rd", loc(0.20, 0.45, -0.19), loc(0.20, 0.98, -0.25), 0.05, 0.05, "madera_oscura"))
        piezas.append(liston_u(f"silla_{idx}_r1", loc(-0.20, 0.72, -0.22), loc(0.20, 0.72, -0.22), 0.04, 0.09, "madera"))
        piezas.append(liston_u(f"silla_{idx}_r2", loc(-0.20, 0.93, -0.24), loc(0.20, 0.93, -0.24), 0.04, 0.10, "madera"))

    # Alacena / aparador contra el muro del fondo (z = -5.02) con platos, libros y la postal apoyada como un objeto más.
    ax, az = -1.65, -5.02
    piezas.append(caja_u("alacena_base", ax, 0.48, az, 1.85, 0.96, 0.62, "madera_oscura"))
    piezas.append(caja_u("alacena_tapa", ax, 0.98, az + 0.03, 1.94, 0.07, 0.68, "madera"))
    piezas.append(caja_u("alacena_estante_i", ax - 0.86, 1.56, az - 0.08, 0.08, 1.12, 0.36, "madera_oscura"))
    piezas.append(caja_u("alacena_estante_d", ax + 0.86, 1.56, az - 0.08, 0.08, 1.12, 0.36, "madera_oscura"))
    piezas.append(caja_u("alacena_balda_1", ax, 1.52, az - 0.08, 1.76, 0.06, 0.34, "madera"))
    piezas.append(caja_u("alacena_balda_2", ax, 2.08, az - 0.08, 1.82, 0.07, 0.38, "madera"))
    # Objetos domésticos en las baldas (pila de platos, libros y un marco pequeño apoyado).
    piezas.append(cilindro_u("platos_pila", ax - 0.48, 1.02, az + 0.05, 0.16, 0.14, 0.15, lados=8, material="ceramica"))
    piezas.append(caja_u("libros_1", ax + 0.42, 1.16, az - 0.04, 0.12, 0.28, 0.22, "tela_fiesta", rot_u=(0.0, 0.0, 8.0)))
    piezas.append(caja_u("libros_2", ax + 0.56, 1.15, az - 0.04, 0.11, 0.26, 0.22, "tela", rot_u=(0.0, 0.0, -5.0)))
    piezas.append(caja_u("postal_en_casa", ax - 0.02, 1.76, az - 0.02, 0.36, 0.42, 0.04, "estuco_fachada", rot_u=(14.0, 8.0, 0.0)))

    # Cortina / tela doméstica colgada junto a la ventana izquierda (x = -3.72, z = -1.65) y hamaca recogida al fondo derecho.
    rej_cortina = []
    for i in range(6):
        tx = i / 5.0
        z_c = -2.35 + tx * 1.40
        ond = math.sin(tx * 3.0 * math.pi) * 0.07
        rej_cortina.append([
            (-3.88 + ond, 2.95, z_c),
            (-3.82 + ond * 1.4, 1.75, z_c + 0.04),
            (-3.72 + ond * 1.6, 0.35, z_c + 0.08),
        ])
    piezas.append(lamina_u("cortina_sala", rej_cortina, material="tela", grosor=0.028))

    # Hamaca recogida en diagonal en el rincón fondo-derecho (x = 1.6..3.6, z = -4.9..-3.6).
    rej_hamaca = []
    for i in range(7):
        t = i / 6.0
        hx = 1.45 + t * 2.35
        hz = -4.85 + t * 1.15
        pandeo = math.sin(t * math.pi) * 0.58
        ancho = 0.06 + math.sin(t * math.pi) * 0.42
        hy = 1.48 - pandeo
        rej_hamaca.append([
            (hx - ancho * 0.35, hy + 0.14, hz - ancho * 0.45),
            (hx, hy, hz),
            (hx + ancho * 0.35, hy + 0.14, hz + ancho * 0.45),
        ])
    piezas.append(lamina_u("hamaca_rincon", rej_hamaca, material="tela_fiesta", grosor=0.026))
    piezas.append(tubo_u("hamaca_cuerda_a", [(1.12, 2.02, -5.40), (1.45, 1.48, -4.85)], 0.025, lados=5, material="cuerda"))
    piezas.append(tubo_u("hamaca_cuerda_b", [(3.80, 1.48, -3.70), (4.04, 2.02, -3.52)], 0.025, lados=5, material="cuerda"))
    # Argollas de hierro clavadas en el muro del fondo y en el lateral: la hamaca nunca cuelga del aire.
    piezas.append(caja_u("hamaca_argolla_a", 1.12, 2.04, -5.41, 0.12, 0.16, 0.10, "hierro"))
    piezas.append(caja_u("hamaca_argolla_b", 4.05, 2.04, -3.52, 0.10, 0.16, 0.12, "hierro"))

    # Lámpara de techo colgando suave en el centro alto (y = 2.68 m, por encima de la cabeza de la figura).
    piezas.append(tubo_u("lampara_techo_cable", [(0.15, 3.24, -3.05), (0.15, 2.78, -3.05)], 0.02, lados=5, material="hierro"))
    piezas.append(revolucion_u("lampara_pantalla", [(0.08, 0.18), (0.34, 0.02), (0.38, 0.0)], 0.15, 2.60, -3.05, lados=10, material="tela"))
    piezas.append(esfera_u("lampara_bombilla", 0.15, 2.58, -3.05, 0.11, 0.12, 0.11, seg_u=8, seg_v=5, material="luz_fiesta", ruido=0.03, semilla=12))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.2, semilla=52, proteger_suelo=True)
    return exportar_m5(piezas, "casa_postal_interior.fbx", max_tris=2400, angulo_arista=48.0, apoyar_suelo=True)


if __name__ == "__main__":
    construir_casa_exterior()
    construir_casa_interior()
