"""Generador Blender para el Grupo 3 de Port-Semblant: las 8 piezas del Muelle.

Ejecucion desde la raiz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/muelle.py

Exporta en Assets/PortSemblant/Modelos/Muelle/:
  1. muelle_barco.fbx
  2. muelle_almacen.fbx
  3. muelle_bolardo.fbx
  4. muelle_pilote.fbx
  5. muelle_tablones.fbx
  6. muelle_cajas.fbx
  7. muelle_red.fbx
  8. muelle_farol.fbx
"""

import math
import os
import sys

import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import (
    caja,
    cilindro,
    esfera_organica,
    exportar_modelo,
    lamina_curva,
    limpiar_escena,
    liston,
    mano_de_dibujo,
    mat,
    prisma_perfil,
    revolucion,
    tubo_curvo,
    u,
)


def _malla(nombre, bm, material):
    """Convierte un bmesh en objeto en escena con normales recalculadas y material."""
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def _mano_cohesiva(objetos, amplitud=0.014, frecuencia=1.4, semilla=1, proteger_suelo=True, inclinar_xy=(0.0, 0.0), z_suelo=0.0):
    """Aplica mano_de_dibujo con la misma semilla a todas las piezas para no abrir costuras."""
    for obj in objetos:
        mano_de_dibujo(
            [obj],
            amplitud=amplitud,
            frecuencia=frecuencia,
            semilla=semilla,
            proteger_suelo=proteger_suelo,
            inclinar_xy=inclinar_xy,
            z_suelo=z_suelo,
        )


def _caja_u(nombre, cx, cy, cz, sx, sy, sz, material="madera", subdiv=(1, 1, 1), bisel=0.0, rot_deg=(0.0, 0.0, 0.0)):
    """Atajo para caja usando centro y dimensiones en ejes de Unity (X, Y arriba, Z frente)."""
    return caja(
        nombre,
        centro=u(cx, cy, cz),
        tamano=(sx, sz, sy),
        material=material,
        subdiv=(subdiv[0], subdiv[2], subdiv[1]),
        bisel=bisel,
        rot_deg=rot_deg,
    )


def _rotar_objeto_z_unity(obj, pivote_u, ang_deg):
    """Rota una malla alrededor de un pivote en torno al eje vertical (+Y Unity / +Z Blender)."""
    piv = u(*pivote_u)
    m = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(ang_deg), 4, "Z") @ Matrix.Translation(-piv)
    for v in obj.data.vertices:
        v.co = m @ v.co
    obj.data.update()


# ---------------------------------------------------------------------------
# 1. BARCO (muelle_barco.fbx)
# Segunda pasada: alargado y bajisimo como los barcos del horizonte de
# ig-city-lights.png (casi una raya de tinta sobre el agua), con proa
# exagerada en cuchilla, caseta baja agazapada, chimenea descomunal fuera de
# escala y mastil delgado de trazo nervioso.
# ---------------------------------------------------------------------------

def construir_barco():
    limpiar_escena()
    piezas = []

    # 1. Casco larguisimo (~20.4 m) y bajisimo en el combes (~1.38-1.42 m),
    #    con proa hacia -X lanzada agresivamente hacia delante y arriba.
    #    (x, semi_manga_borda, semi_manga_pantoque, y_quilla, y_borda)
    estaciones = [
        (-11.25, 0.032, 0.014, 3.02, 3.92),  # punta afilada de proa exagerada
        (-10.30, 0.17,  0.06,  1.62, 3.30),  # lanzamiento agresivo hacia delante
        (-9.00,  0.50,  0.22,  0.60, 2.56),  # curva ascendente de la proa
        (-7.35,  0.98,  0.56,  0.12, 1.92),  # entrada al cuerpo rasante
        (-5.25,  1.42,  1.06,  0.00, 1.54),
        (-2.65,  1.66,  1.36,  0.00, 1.40),  # combes bajisimo (1.40 m)
        (0.15,   1.72,  1.42,  0.00, 1.38),  # cintura rasa (1.38 m)
        (2.95,   1.68,  1.38,  0.00, 1.42),
        (5.40,   1.54,  1.20,  0.02, 1.52),
        (7.35,   1.18,  0.76,  0.24, 1.66),
        (8.55,   0.70,  0.34,  0.62, 1.78),
        (9.10,   0.24,  0.12,  1.08, 1.86),  # popa baja y limpia
    ]

    bm_casco = bmesh.new()
    anillos_casco = []
    grosor_borda = 0.12
    profundidad_borda = 0.22

    for x, bw, bc, yk, yg in estaciones:
        ymid = yk + 0.56 * (yg - yk)
        ych = yk + 0.26 * (yg - yk)
        bmid = bw * 0.94
        bw_in = max(0.015, bw - grosor_borda)
        y_cub = yg - min(profundidad_borda, (yg - yk) * 0.34)

        perfil = [
            u(x, y_cub, bw_in),      # 0 cubierta estribor
            u(x, yg, bw_in),         # 1 borde interior estribor
            u(x, yg, bw),            # 2 borde exterior estribor
            u(x, ymid, bmid),        # 3 costado medio estribor
            u(x, ych, bc),           # 4 pantoque estribor
            u(x, yk, 0.0),           # 5 quilla
            u(x, ych, -bc),          # 6 pantoque babor
            u(x, ymid, -bmid),       # 7 costado medio babor
            u(x, yg, -bw),           # 8 borde exterior babor
            u(x, yg, -bw_in),        # 9 borde interior babor
            u(x, y_cub, -bw_in),     # 10 cubierta babor
        ]
        anillos_casco.append([bm_casco.verts.new(p) for p in perfil])

    n_est = len(estaciones)
    n_pts = len(anillos_casco[0])
    for i in range(n_est - 1):
        a0 = anillos_casco[i]
        a1 = anillos_casco[i + 1]
        for k in range(n_pts - 1):
            bm_casco.faces.new((a0[k], a0[k + 1], a1[k + 1], a1[k]))
        bm_casco.faces.new((a0[10], a0[0], a1[0], a1[10]))

    bm_casco.faces.new(list(reversed(anillos_casco[0])))
    bm_casco.faces.new(anillos_casco[-1])
    piezas.append(_malla("Casco", bm_casco, "madera_oscura"))

    # Cubierta rasa de madera siguiendo la linea baja del casco.
    bm_cub = bmesh.new()
    filas_cub = []
    for x, bw, _, yk, yg in estaciones:
        bw_in = max(0.015, bw - grosor_borda + 0.01)
        y_cub = yg - min(profundidad_borda, (yg - yk) * 0.34) + 0.015
        filas_cub.append((
            bm_cub.verts.new(u(x, y_cub, -bw_in)),
            bm_cub.verts.new(u(x, y_cub, bw_in)),
            bm_cub.verts.new(u(x, y_cub - 0.04, -bw_in)),
            bm_cub.verts.new(u(x, y_cub - 0.04, bw_in)),
        ))
    for i in range(n_est - 1):
        p0, p1 = filas_cub[i], filas_cub[i + 1]
        bm_cub.faces.new((p0[0], p1[0], p1[1], p0[1]))
        bm_cub.faces.new((p0[2], p0[3], p1[3], p1[2]))
    piezas.append(_malla("Cubierta", bm_cub, "madera"))

    # Roda de proa afilada y exagerada en cuchilla de hierro soldada al casco (sin rendija) y rematada en pico.
    pts_roda = [
        u(-5.40, 0.01, 0.0),
        u(-7.32, 0.14, 0.0),
        u(-8.96, 0.62, 0.0),
        u(-10.26, 1.66, 0.0),
        u(-11.20, 3.04, 0.0),
        u(-11.30, 3.88, 0.0),
        u(-11.48, 4.08, 0.0),
    ]
    rads_roda = [0.065, 0.085, 0.095, 0.098, 0.092, 0.072, 0.032]
    piezas.append(tubo_curvo("RodaProa", pts_roda, rads_roda, lados=4, material="hierro", escala_ab=(0.65, 1.45)))

    # Pala baja del timon en popa.
    piezas.append(
        prisma_perfil(
            "Timon",
            [(-0.28, 0.0), (0.28, 0.08), (0.22, 0.78), (-0.32, 0.72)],
            largo=0.09,
            eje="Y",
            centro=u(8.35, 0.10, 0.0),
            material="hierro",
        )
    )

    # Cintones finos de hierro acentuando la raya horizontal del casco.
    for signo in (-1.0, 1.0):
        pts_cinton = [
            u(x, yg - 0.16, signo * (bw + 0.035))
            for x, bw, _, _, yg in estaciones
        ]
        piezas.append(
            tubo_curvo(
                f"Cinton_{'E' if signo > 0 else 'B'}",
                pts_cinton,
                0.052,
                lados=4,
                material="hierro",
                escala_ab=(0.70, 1.35),
            )
        )

    # Escotilla de carga muy baja y alargada en cubierta para no engordar la silueta.
    piezas.append(_caja_u("EscotillaCarga", -1.65, 1.36, 0.0, 3.65, 0.28, 1.56, material="madera_oscura"))
    piezas.append(_caja_u("TapaEscotilla", -1.65, 1.53, 0.0, 3.76, 0.07, 1.66, material="madera"))

    # 2. Caseta baja y larga agazapada sobre la cubierta (~1.25 m sobre borda, sin puente alto).
    caseta_perfil = [
        (1.30, 1.16),
        (6.55, 1.30),
        (6.38, 2.48),
        (3.55, 2.66),
        (1.06, 2.74),
    ]
    piezas.append(prisma_perfil("CasetaBaja", caseta_perfil, largo=2.34, eje="Y", centro=u(0.0, 0.0, 0.0), material="piedra_clara"))

    # Techo fino quebrado con leve visera hacia proa.
    techo_caseta = [
        (0.76, 2.70),
        (3.55, 2.64),
        (6.52, 2.46),
        (6.54, 2.58),
        (3.55, 2.76),
        (0.74, 2.83),
    ]
    piezas.append(prisma_perfil("TechoCaseta", techo_caseta, largo=2.56, eje="Y", centro=u(0.0, 0.0, 0.0), material="madera_oscura"))

    # Tambucho bajo trasero que cae suavemente hacia la popa.
    tambucho_perfil = [
        (6.40, 1.34),
        (7.55, 1.48),
        (7.42, 2.02),
        (6.36, 2.12),
    ]
    piezas.append(prisma_perfil("TambuchoPopa", tambucho_perfil, largo=1.68, eje="Y", centro=u(0.0, 0.0, 0.0), material="madera_oscura"))

    # Ventanucos desiguales en los costados y frente de la caseta baja (sin ojos de buey de catalogo).
    ventanas_lado = [
        (1.92, 2.26, 0.84, 0.34),  # rendija horizontal adelantada
        (3.22, 2.04, 0.46, 0.44),  # hueco pequeno cuadrado mas bajo
        (5.68, 2.12, 0.34, 0.50),  # ranura vertical trasera
    ]
    for signo in (-1.0, 1.0):
        z_cara = signo * 1.185
        for idx, (vx, vy, vw, vh) in enumerate(ventanas_lado):
            piezas.append(_caja_u(f"VentMarco_{'E' if signo > 0 else 'B'}_{idx}", vx, vy, z_cara, vw + 0.12, vh + 0.10, 0.06, material="madera_oscura"))
            piezas.append(_caja_u(f"VentHueco_{'E' if signo > 0 else 'B'}_{idx}", vx, vy, z_cara + signo * 0.025, vw, vh, 0.04, material="hierro"))
    # Dos mirillas frontales desiguales siguiendo el desplome adelantado de la caseta.
    piezas.append(_caja_u("VentProaA", 1.14, 2.34, -0.46, 0.09, 0.34, 0.72, material="hierro", rot_deg=(0.0, -8.5, 0.0)))
    piezas.append(_caja_u("VentProaB", 1.15, 2.26, 0.52, 0.09, 0.42, 0.44, material="hierro", rot_deg=(0.0, -8.5, 0.0)))

    # 3. CHIMENEA DESCOMUNAL FUERA DE ESCALA (diametro ~1.10-1.26 m, sube hasta y ~8.3 m,
    #    inclinada 12.5 grados hacia popa, boca ligeramente ensanchada y boca hueca).
    bx_ch, by_ch = 4.48, 2.38
    ang_ch = math.radians(12.5)
    ax_ch = math.sin(ang_ch)
    ay_ch = math.cos(ang_ch)
    # Vector perpendicular al eje en el plano X-Y para las secciones transversales.
    px_ch = math.cos(ang_ch)
    py_ch = -math.sin(ang_ch)

    bm_ch = bmesh.new()
    lados_ch = 12
    # (distancia_eje, radio, corte_horizontal_extra)
    secciones_ch = [
        (0.00, 0.65, False),  # cuello pesado empotrado en la caseta
        (0.32, 0.57, False),
        (2.10, 0.53, False),  # leve cintura expresiva
        (4.55, 0.58, False),  # comienza a ensancharse hacia la boca
        (5.72, 0.64, False),  # boca ensanchada potente (~1.28 m)
        (6.02, 0.67, True),   # labio exterior biselado casi horizontal
        (6.00, 0.55, True),   # borde interior de boca
        (5.45, 0.51, False),  # fondo oscuro hundido de la chimenea
    ]
    anillos_ch = []
    for s, rad, horiz in secciones_ch:
        cx = bx_ch + ax_ch * s
        cy = by_ch + ay_ch * s
        anillo = []
        for i in range(lados_ch):
            a = 2.0 * math.pi * i / lados_ch
            ca = math.cos(a)
            sa = math.sin(a)
            if horiz:
                # Boca cortada casi horizontal (leve caida hacia popa) como un buen vapor dibujado.
                vx = cx + ca * rad / max(0.5, ay_ch) * 0.96
                vy = cy - ca * rad * 0.08
            else:
                vx = cx + px_ch * (ca * rad)
                vy = cy + py_ch * (ca * rad)
            vz = sa * rad
            anillo.append(bm_ch.verts.new(u(vx, vy, vz)))
        anillos_ch.append(anillo)

    for j in range(len(anillos_ch) - 1):
        for i in range(lados_ch):
            ni = (i + 1) % lados_ch
            bm_ch.faces.new((anillos_ch[j][i], anillos_ch[j][ni], anillos_ch[j + 1][ni], anillos_ch[j + 1][i]))
    # Tapa base y tapa interior del fondo de boca.
    c_base = bm_ch.verts.new(u(bx_ch, by_ch, 0.0))
    c_int = bm_ch.verts.new(u(bx_ch + ax_ch * 5.45, by_ch + ay_ch * 5.45, 0.0))
    for i in range(lados_ch):
        ni = (i + 1) % lados_ch
        bm_ch.faces.new((c_base, anillos_ch[0][ni], anillos_ch[0][i]))
        bm_ch.faces.new((c_int, anillos_ch[-1][i], anillos_ch[-1][ni]))
    piezas.append(_malla("ChimeneaGigante", bm_ch, "hierro"))

    # Tres aros gruesos abrazando la chimenea monumental.
    for idx_a, (s_aro, r_aro, mat_aro) in enumerate(((1.65, 0.59, "hierro"), (3.55, 0.61, "madera_oscura"), (5.30, 0.68, "hierro"))):
        piezas.append(
            cilindro(
                f"AroChimenea_{idx_a}",
                base=u(bx_ch + ax_ch * s_aro, by_ch + ay_ch * s_aro, 0.0),
                alto=0.18,
                radio_inf=r_aro,
                radio_sup=r_aro,
                lados=10,
                material=mat_aro,
                rot_deg=(0.0, 12.5, 0.0),
                tapas=False,
            )
        )

    # Tubo de vapor fino y torcido pegado al costado proel de la chimenea con dos bridas de amarre.
    pts_vapor = [
        u(bx_ch - 0.60, by_ch + 0.08, 0.02),
        u(bx_ch + ax_ch * 1.4 - 0.62, by_ch + ay_ch * 1.4, 0.04),
        u(bx_ch + ax_ch * 2.9 - 0.58, by_ch + ay_ch * 2.9, -0.02),
        u(bx_ch + ax_ch * 4.4 - 0.65, by_ch + ay_ch * 4.4, 0.03),
        u(bx_ch + ax_ch * 5.35 - 0.72, by_ch + ay_ch * 5.35, 0.01),
        u(bx_ch + ax_ch * 5.82 - 0.90, by_ch + ay_ch * 5.82, 0.00),
    ]
    piezas.append(tubo_curvo("TuboVapor", pts_vapor, [0.052, 0.048, 0.045, 0.042, 0.040, 0.052], lados=4, material="hierro"))
    for idx_br, s_br in enumerate((1.75, 4.35)):
        piezas.append(
            liston(
                f"BridaVapor_{idx_br}",
                u(bx_ch + ax_ch * s_br - 0.45, by_ch + ay_ch * s_br, 0.02),
                u(bx_ch + ax_ch * s_br - 0.66, by_ch + ay_ch * s_br, 0.02),
                0.05,
                0.06,
                material="hierro",
            )
        )

    # 4. Mastil proel larguirucho y delgado de trazo nervioso (sin recargar de jarcia).
    pts_mastil = [
        u(-4.95, 1.24, 0.00),
        u(-4.84, 2.35, 0.02),
        u(-4.72, 3.60, -0.01),
        u(-4.61, 4.95, 0.02),
        u(-4.48, 6.25, 0.00),
        u(-4.35, 7.42, -0.02),
    ]
    rads_mastil = [0.095, 0.082, 0.070, 0.058, 0.046, 0.034]
    piezas.append(tubo_curvo("MastilNervioso", pts_mastil, rads_mastil, lados=6, material="hierro"))

    # Cruceta minima torcida en leve escorzo X-Z para leerse como trazo en cruz tambien en silueta de perfil.
    piezas.append(liston("CrucetaMinima", u(-4.92, 5.44, -0.74), u(-4.18, 5.80, 0.88), 0.064, 0.064, material="hierro"))

    # Dos tirantes sobrios con leve comba natural (estay a la proa y estay hacia la caseta).
    pts_estay_proa = [
        u(-4.39, 7.12, -0.01),
        u(-6.60, 5.88, 0.00),
        u(-8.85, 4.78, 0.00),
        u(-11.12, 3.82, 0.00),
    ]
    piezas.append(tubo_curvo("EstayProa", pts_estay_proa, 0.030, lados=4, material="cuerda"))

    pts_estay_popa = [
        u(-4.39, 7.12, -0.01),
        u(-2.55, 5.50, 0.00),
        u(-0.70, 4.02, 0.00),
        u(1.12, 2.74, 0.00),
    ]
    piezas.append(tubo_curvo("EstayCaseta", pts_estay_popa, 0.028, lados=4, material="cuerda"))

    # Dos pares sobrios de bitas bajas en proa y popa.
    for idx, (bx, by, bz) in enumerate([(-6.55, 1.56, 0.68), (-6.55, 1.56, -0.68), (7.85, 1.54, 0.56), (7.85, 1.54, -0.56)]):
        piezas.append(_caja_u(f"BitaBase_{idx}", bx, by + 0.04, bz, 0.40, 0.08, 0.18, material="hierro"))
        piezas.append(cilindro(f"BitaA_{idx}", u(bx - 0.10, by + 0.07, bz), 0.26, 0.055, 0.062, lados=5, material="hierro"))
        piezas.append(cilindro(f"BitaB_{idx}", u(bx + 0.10, by + 0.07, bz), 0.26, 0.055, 0.062, lados=5, material="hierro"))

    # Pulso suave de mano dibujada respetando el apoyo en y = 0.
    _mano_cohesiva(piezas, amplitud=0.024, frecuencia=0.36, semilla=19, proteger_suelo=True, inclinar_xy=(0.0, 0.006))
    return exportar_modelo(piezas, "Muelle/muelle_barco.fbx", max_tris=1500, angulo_arista=48.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 2. ALMACEN (muelle_almacen.fbx)
# Segunda pasada: mas alto que ancho (aleros ~8.5-10.1 m, cumbrera quebrada
# ~11.4-12.7 m, base ~8.5 x 9.0 m), cuatro muros que se inclinan cada uno a su
# manera, cumbrera quebrada en 3 tramos, chimenea estrecha torcida pegada al
# faldon (ig-girasol.png) y vanos de tamanos distintos (ig-city-lights.png).
# ---------------------------------------------------------------------------

def construir_almacen():
    limpiar_escena()
    piezas = []

    # 1. Esqueleto de vertices explicitos en coordenadas de Unity (X, Y arriba, Z frente):
    #    4 estaciones a lo largo de Z (0 = trasera -Z, 1 = media-trasera, 2 = media-frontal, 3 = frente +Z).
    #    - Muro oeste (-X): se vence hacia fuera arriba (~-0.58 m) y sube a alero alto (~9.4-10.05 m).
    #    - Muro este (+X): se recoge hacia dentro (~-0.46 m) y queda ~0.95 m mas bajo (~8.48-9.10 m).
    #    - Fachada frontal (+Z): se inclina hacia delante (+0.38 m) con leve quiebre en planta en x = -1.10.
    #    - Muro trasero (-Z): se mete hacia dentro (+0.32 m).
    W_bot = [
        Vector((-4.20, 0.0, -4.42)),
        Vector((-4.20, 0.0, -1.45)),
        Vector((-4.20, 0.0,  1.55)),
        Vector((-4.20, 0.0,  4.34)),
    ]
    W_top = [
        Vector((-4.76,  9.75, -4.10)),
        Vector((-4.84,  9.35, -1.35)),
        Vector((-4.82,  9.65,  1.68)),
        Vector((-4.78, 10.05,  4.72)),
    ]
    E_bot = [
        Vector((4.25, 0.0, -4.48)),
        Vector((4.25, 0.0, -1.50)),
        Vector((4.25, 0.0,  1.50)),
        Vector((4.25, 0.0,  4.32)),
    ]
    E_top = [
        Vector((3.76, 8.85, -4.15)),
        Vector((3.72, 8.48, -1.40)),
        Vector((3.78, 8.72,  1.62)),
        Vector((3.84, 9.10,  4.68)),
    ]
    # Quiebre sutil en planta en la fachada frontal (+Z): divide el frente en dos planos ligeramente angulados.
    K_bot = Vector((-1.10, 0.0,  4.56))
    K_top = Vector((-1.36, 9.72, 4.96))

    # Cumbrera quebrada en 3 tramos: mas alta y picuda al frente (+Z), hundida/desplazada en el centro, levantada atras.
    R_pts = [
        Vector((-0.26, 12.16, -4.00)),  # hastial trasero levantado asimetrico
        Vector(( 0.50, 11.22, -1.36)),  # tramo vencido y hundido en el centro-trasero
        Vector((-0.20, 11.78,  1.66)),  # quiebre intermedio en X y altura
        Vector((-0.64, 12.74,  4.94)),  # hastial frontal alto y picudo
    ]

    def _bilerp(p00, p10, p11, p01, tx, ty):
        a = p00.lerp(p10, tx)
        b = p01.lerp(p11, tx)
        return a.lerp(b, ty)

    def _uv(p):
        return u(p.x, p.y, p.z)

    # Normal aproximada saliente de un cuadrilatero en coordenadas Unity.
    def _marco_quad(p00, p10, p11, p01, tx, ty, hacia_fuera):
        c = _bilerp(p00, p10, p11, p01, tx, ty)
        th = (_bilerp(p00, p10, p11, p01, min(1.0, tx + 0.05), ty) - _bilerp(p00, p10, p11, p01, max(0.0, tx - 0.05), ty)).normalized()
        tv_raw = (_bilerp(p00, p10, p11, p01, tx, min(1.0, ty + 0.05)) - _bilerp(p00, p10, p11, p01, tx, max(0.0, ty - 0.05))).normalized()
        no = th.cross(tv_raw)
        if no.dot(hacia_fuera) < 0.0:
            no = -no
        no.normalize()
        tv = no.cross(th).normalized()
        if tv.y < 0.0:
            tv = -tv
        return c, th, tv, no

    def _caja_marco(nombre, centro, th, tv, no, ancho, alto, prof, material):
        bm = bmesh.new()
        hw, hh, hd = ancho * 0.5, alto * 0.5, prof * 0.5
        esquinas = [
            centro + th * (-hw) + tv * (-hh) + no * (-hd),
            centro + th * ( hw) + tv * (-hh) + no * (-hd),
            centro + th * ( hw) + tv * ( hh) + no * (-hd),
            centro + th * (-hw) + tv * ( hh) + no * (-hd),
            centro + th * (-hw) + tv * (-hh) + no * ( hd),
            centro + th * ( hw) + tv * (-hh) + no * ( hd),
            centro + th * ( hw) + tv * ( hh) + no * ( hd),
            centro + th * (-hw) + tv * ( hh) + no * ( hd),
        ]
        vs = [bm.verts.new(_uv(p)) for p in esquinas]
        caras = [
            (0, 3, 2, 1), (4, 5, 6, 7),
            (0, 1, 5, 4), (2, 3, 7, 6),
            (0, 4, 7, 3), (1, 2, 6, 5),
        ]
        for f in caras:
            bm.faces.new([vs[k] for k in f])
        return _malla(nombre, bm, material)

    def _colocar_vano(nombre, p00, p10, p11, p01, tx, ty, hacia_fuera, ancho, alto, tilt_deg=0.0, postigo=None, parteluz=False):
        c, th, tv, no = _marco_quad(p00, p10, p11, p01, tx, ty, hacia_fuera)
        if abs(tilt_deg) > 1e-3:
            ang = math.radians(tilt_deg)
            th_r = (th * math.cos(ang) + tv * math.sin(ang)).normalized()
            tv_r = (-th * math.sin(ang) + tv * math.cos(ang)).normalized()
            th, tv = th_r, tv_r

        # Marco en inglete con hueco real (ahorra triangulos y da relieve nitido a la pasada de tinta).
        g_m = 0.085
        hw, hh = ancho * 0.5, alto * 0.5
        hw_e, hh_e = hw + g_m, hh + g_m
        bm_m = bmesh.new()
        esquinas_in = ((-hw, -hh), (hw, -hh), (hw, hh), (-hw, hh))
        esquinas_ex = ((-hw_e, -hh_e), (hw_e, -hh_e), (hw_e, hh_e), (-hw_e, hh_e))
        v_in_b = [bm_m.verts.new(_uv(c + th * ix + tv * iy - no * 0.03)) for ix, iy in esquinas_in]
        v_in_f = [bm_m.verts.new(_uv(c + th * ix + tv * iy + no * 0.11)) for ix, iy in esquinas_in]
        v_ex_b = [bm_m.verts.new(_uv(c + th * ex + tv * ey - no * 0.03)) for ex, ey in esquinas_ex]
        v_ex_f = [bm_m.verts.new(_uv(c + th * ex + tv * ey + no * 0.11)) for ex, ey in esquinas_ex]
        for k in range(4):
            nk = (k + 1) % 4
            bm_m.faces.new((v_in_f[k], v_ex_f[k], v_ex_f[nk], v_in_f[nk]))  # frente del marco
            bm_m.faces.new((v_ex_b[k], v_ex_b[nk], v_ex_f[nk], v_ex_f[k]))  # canto exterior
            bm_m.faces.new((v_in_f[k], v_in_f[nk], v_in_b[nk], v_in_b[k]))  # jamba interior
            bm_m.faces.new((v_in_b[k], v_in_b[nk], v_ex_b[nk], v_ex_b[k]))  # trasera cerrada
        piezas.append(_malla(f"{nombre}_Marco", bm_m, "madera_oscura"))

        # Fondo oscuro rehundido dentro del marco (volumen cerrado para normales siempre hacia fuera).
        piezas.append(_caja_marco(f"{nombre}_Fondo", c + no * 0.008, th, tv, no, ancho, alto, 0.05, "hierro"))

        piezas.append(_caja_marco(f"{nombre}_Alfeizar", c + tv * (-hh_e - 0.045) + no * 0.095, th, tv, no, ancho + 0.28, 0.11, 0.22, "piedra"))

        if parteluz:
            piezas.append(_caja_marco(f"{nombre}_Parteluz", c + th * (ancho * 0.06) + no * 0.055, th, tv, no, 0.065, alto, 0.06, "madera"))

        if postigo is not None:
            # Contraventana ladeada abierta hacia un costado (+1 o -1).
            sgn = 1.0 if postigo >= 0 else -1.0
            ang_p = math.radians(34.0)
            w_p = ancho * 0.58
            bis = c + th * (sgn * (ancho * 0.5 + g_m * 0.4)) + no * 0.09
            dir_p = (th * (sgn * math.cos(ang_p)) + no * math.sin(ang_p)).normalized()
            no_p = dir_p.cross(tv).normalized()
            piezas.append(_caja_marco(f"{nombre}_Postigo", bis + dir_p * (w_p * 0.5), dir_p, tv, no_p, w_p, alto * 0.96, 0.065, "madera_oscura"))

    # 2. Volumen principal con los 4 muros inclinados y gran porton arqueado REHUNDIDO en +Z.
    bm = bmesh.new()
    vW_b = [bm.verts.new(_uv(p)) for p in W_bot]
    vW_t = [bm.verts.new(_uv(p)) for p in W_top]
    vE_b = [bm.verts.new(_uv(p)) for p in E_bot]
    vE_t = [bm.verts.new(_uv(p)) for p in E_top]
    vR   = [bm.verts.new(_uv(p)) for p in R_pts]
    vK_b = bm.verts.new(_uv(K_bot))
    vK_t = bm.verts.new(_uv(K_top))

    # Muros laterales oeste (-X) y este (+X), cierre inferior y cierre bajo tejado.
    for i in range(3):
        bm.faces.new((vW_b[i], vW_b[i + 1], vW_t[i + 1], vW_t[i]))
        bm.faces.new((vE_b[i], vE_t[i], vE_t[i + 1], vE_b[i + 1]))
        bm.faces.new((vW_b[i], vE_b[i], vE_b[i + 1], vW_b[i + 1]))
        # Triangulacion explicita identica a los faldones de cubierta para que nunca asome muro sobre la chapa.
        bm.faces.new((vW_t[i], vW_t[i + 1], vR[i + 1]))
        bm.faces.new((vW_t[i], vR[i + 1], vR[i]))
        bm.faces.new((vR[i], vR[i + 1], vE_t[i + 1]))
        bm.faces.new((vR[i], vE_t[i + 1], vE_t[i]))

    # Muro trasero (-Z) inclinado hacia dentro + hastial trasero.
    bm.faces.new((vW_b[0], vW_t[0], vE_t[0], vE_b[0]))
    bm.faces.new((vW_t[0], vR[0], vE_t[0]))

    # Fachada frontal (+Z) parte derecha (-X hasta el quiebre K) + hastial superior completo.
    bm.faces.new((vW_b[3], vK_b, vK_t, vW_t[3]))
    bm.faces.new((vW_t[3], vK_t, vR[3]))
    bm.faces.new((vK_t, vE_t[3], vR[3]))

    # Fachada frontal (+Z) parte izquierda (del quiebre K al muro este E):
    # lleva recortado el GRAN PORTON ARQUEADO (~3.1 m ancho x ~4.15 m alto) con tunel real de 0.44 m!
    c_f, th_f, tv_f, no_f = _marco_quad(K_bot, E_bot[3], E_top[3], K_top, 0.40, 0.25, Vector((0.0, 0.0, 1.0)))

    tx_a = 0.085  # borde hacia K (x ~ -0.65)
    tx_b = 0.675  # borde hacia E (x ~ +2.48 -> ancho ~3.13 m!)
    ty_imp = 0.285  # arranque del arco (y ~ 2.68 m)
    ty_pico = 0.445  # clave del arco (y ~ 4.18 m!)

    # 11 puntos del contorno del arco (A[0] suelo izq -> A[1] imposta -> A[2..8] arco -> A[9] imposta -> A[10] suelo der).
    arco_uv = [(tx_a, 0.0), (tx_a, ty_imp)]
    n_seg_arco = 8
    tx_c = 0.5 * (tx_a + tx_b)
    rx_a = 0.5 * (tx_b - tx_a)
    ry_a = ty_pico - ty_imp
    for k in range(1, n_seg_arco):
        ang = math.pi * (1.0 - k / n_seg_arco)
        # Ligero descentramiento artesanal de la clave del arco (eco de ig-girasol.png).
        sesgo = 0.015 * math.sin(ang)
        arco_uv.append((tx_c + math.cos(ang) * rx_a + sesgo, ty_imp + math.sin(ang) * ry_a))
    arco_uv.append((tx_b, ty_imp))
    arco_uv.append((tx_b, 0.0))

    prof_arco = 0.44
    arco_pts_ext = [_bilerp(K_bot, E_bot[3], E_top[3], K_top, tx, ty) for tx, ty in arco_uv]
    arco_pts_int = [p - no_f * prof_arco for p in arco_pts_ext]

    vA = [bm.verts.new(_uv(p)) for p in arco_pts_ext]
    vB = [bm.verts.new(_uv(p)) for p in arco_pts_int]

    # Puntos intermedios en bordes izquierdo, superior y derecho del panel para enmallar en quads limpios.
    vL_mid = bm.verts.new(_uv(_bilerp(K_bot, E_bot[3], E_top[3], K_top, 0.0, ty_imp)))
    vR_mid = bm.verts.new(_uv(_bilerp(K_bot, E_bot[3], E_top[3], K_top, 1.0, ty_imp)))
    # 7 puntos en el borde superior (de K_top a E_top[3]) correspondientes a A[2..8].
    vTop_ring = [vK_t]
    for k in range(1, 6):
        vTop_ring.append(bm.verts.new(_uv(_bilerp(K_bot, E_bot[3], E_top[3], K_top, k / 6.0, 1.0))))
    vTop_ring.append(vE_t[3])

    # Quads del muro alrededor del vano arqueado.
    bm.faces.new((vK_b, vA[0], vA[1], vL_mid))
    bm.faces.new((vL_mid, vA[1], vA[2], vK_t))
    for k in range(6):
        bm.faces.new((vTop_ring[k], vA[k + 2], vA[k + 3], vTop_ring[k + 1]))
    bm.faces.new((vE_t[3], vA[8], vA[9], vR_mid))
    bm.faces.new((vR_mid, vA[9], vA[10], vE_b[3]))

    # Tunel interior del arco (jambas e intrados profundos 0.44 m) y fondo cerrado detras del porton.
    for k in range(len(vA) - 1):
        bm.faces.new((vA[k], vB[k], vB[k + 1], vA[k + 1]))
    bm.faces.new((vA[10], vA[0], vB[0], vB[10]))  # umbral en el suelo
    bm.faces.new(list(reversed(vB)))  # fondo interno del hueco
    # Piso bajo el triangulo del quiebre frontal.
    bm.faces.new((vW_b[3], vE_b[3], vK_b))
    piezas.append(_malla("MuroPrincipal", bm, "piedra_clara"))

    # 3. Marco de piedra arqueado alrededor del porton + doble hoja arqueada de madera oscura + herrajes torcidos.
    bm_aro = bmesh.new()
    aro_ext_f = []
    aro_ext_b = []
    aro_int_f = []
    aro_int_b = []
    ancho_aro = 0.24
    for idx_k, (tx, ty) in enumerate(arco_uv):
        p_in = arco_pts_ext[idx_k]
        if idx_k == 0:
            dir_out = -th_f
        elif idx_k == len(arco_uv) - 1:
            dir_out = th_f
        else:
            p_cent = _bilerp(K_bot, E_bot[3], E_top[3], K_top, tx_c, ty_imp * 0.72)
            dir_out = (p_in - p_cent)
            dir_out = (dir_out - no_f * dir_out.dot(no_f)).normalized()
        # Grosor ligeramente irregular de piedra tallada a mano.
        w_loc = ancho_aro * (1.0 + 0.14 * math.sin(idx_k * 1.7 + 0.4))
        p_out = p_in + dir_out * w_loc
        if idx_k in (0, len(arco_uv) - 1):
            p_out.y = 0.0
        aro_int_f.append(bm_aro.verts.new(_uv(p_in + no_f * 0.08)))
        aro_int_b.append(bm_aro.verts.new(_uv(p_in - no_f * 0.06)))
        aro_ext_f.append(bm_aro.verts.new(_uv(p_out + no_f * 0.08)))
        aro_ext_b.append(bm_aro.verts.new(_uv(p_out - no_f * 0.06)))
    for k in range(len(arco_uv) - 1):
        bm_aro.faces.new((aro_int_f[k], aro_ext_f[k], aro_ext_f[k + 1], aro_int_f[k + 1]))
        bm_aro.faces.new((aro_ext_f[k], aro_ext_b[k], aro_ext_b[k + 1], aro_ext_f[k + 1]))
        bm_aro.faces.new((aro_int_b[k], aro_int_f[k], aro_int_f[k + 1], aro_int_b[k + 1]))
    piezas.append(_malla("ArcoPiedraPorton", bm_aro, "piedra"))

    # Hojas arqueadas de madera oscura rehundidas 0.34 m dentro del arco.
    bm_puerta = bmesh.new()
    prof_hoja = 0.32
    p_frente = [bm_puerta.verts.new(_uv(p - no_f * prof_hoja)) for p in arco_pts_ext]
    p_atras = [bm_puerta.verts.new(_uv(p - no_f * (prof_hoja + 0.09))) for p in arco_pts_ext]
    bm_puerta.faces.new(p_frente)
    bm_puerta.faces.new(list(reversed(p_atras)))
    for k in range(len(p_frente)):
        nk = (k + 1) % len(p_frente)
        bm_puerta.faces.new((p_frente[k], p_atras[k], p_atras[nk], p_frente[nk]))
    piezas.append(_malla("HojasPorton", bm_puerta, "madera_oscura"))

    # Liston central, travesanos y 4 bisagras largas de hierro forjado sobre las hojas del porton.
    c_porton = _bilerp(K_bot, E_bot[3], E_top[3], K_top, tx_c, 0.21) - no_f * (prof_hoja - 0.03)
    piezas.append(_caja_marco("TapajuntasPorton", c_porton, th_f, tv_f, no_f, 0.11, 3.85, 0.07, "hierro"))
    for idx_b, ty_b in enumerate((0.095, 0.245)):
        p_iz = _bilerp(K_bot, E_bot[3], E_top[3], K_top, tx_a + 0.12, ty_b) - no_f * (prof_hoja - 0.04)
        p_de = _bilerp(K_bot, E_bot[3], E_top[3], K_top, tx_b - 0.12, ty_b) - no_f * (prof_hoja - 0.04)
        piezas.append(_caja_marco(f"HerrajeIzq_{idx_b}", p_iz, th_f, tv_f, no_f, 1.12, 0.11, 0.05, "hierro"))
        piezas.append(_caja_marco(f"HerrajeDer_{idx_b}", p_de, th_f, tv_f, no_f, 1.12, 0.11, 0.05, "hierro"))

    # 4. Zocalo irregular de piedra pegado a la base de los 4 muros (altura desigual 0.72-1.08 m).
    def _zocalo_tramo(nombre, p_a, p_b, p_a_top, p_b_top, h_a, h_b, hacia_fuera, grosor=0.14):
        bm_z = bmesh.new()
        dir_a = (p_a_top - p_a).normalized()
        dir_b = (p_b_top - p_b).normalized()
        pa_u = p_a + dir_a * (h_a / max(0.5, dir_a.y))
        pb_u = p_b + dir_b * (h_b / max(0.5, dir_b.y))
        no = (p_b - p_a).cross(dir_a)
        if no.dot(hacia_fuera) < 0.0:
            no = -no
        no.normalize()
        # Extiende un poco hacia dentro para no dejar ranuras.
        f0, f1, f2, f3 = p_a + no * grosor, p_b + no * grosor, pb_u + no * grosor, pa_u + no * grosor
        b0, b1, b2, b3 = p_a - no * 0.05, p_b - no * 0.05, pb_u - no * 0.05, pa_u - no * 0.05
        f0.y = f1.y = b0.y = b1.y = 0.0
        vs = [bm_z.verts.new(_uv(p)) for p in (f0, f1, f2, f3, b0, b1, b2, b3)]
        for c_f in ((0, 1, 2, 3), (4, 7, 6, 5), (3, 2, 6, 7), (0, 4, 5, 1), (0, 3, 7, 4), (1, 5, 6, 2)):
            bm_z.faces.new([vs[k] for k in c_f])
        piezas.append(_malla(nombre, bm_z, "piedra"))

    _zocalo_tramo("ZocaloOeste", W_bot[0], W_bot[3], W_top[0], W_top[3], 0.96, 0.78, Vector((-1.0, 0.0, 0.0)))
    _zocalo_tramo("ZocaloEste", E_bot[0], E_bot[3], E_top[0], E_top[3], 0.82, 1.06, Vector((1.0, 0.0, 0.0)))
    _zocalo_tramo("ZocaloTrasero", W_bot[0], E_bot[0], W_top[0], E_top[0], 0.96, 0.82, Vector((0.0, 0.0, -1.0)))
    _zocalo_tramo("ZocaloFrenteOeste", W_bot[3], K_bot, W_top[3], K_top, 0.78, 0.92, Vector((0.0, 0.0, 1.0)))
    _zocalo_tramo("ZocaloFrenteEste", arco_pts_ext[-1], E_bot[3], _bilerp(K_bot, E_bot[3], E_top[3], K_top, tx_b, 1.0), E_top[3], 0.95, 1.06, Vector((0.0, 0.0, 1.0)))

    # 5. Marquesina corta LADEADA sobre el porton arqueado (despeja el arco de piedra e inclina ~8 grados) + 2 escuadras.
    p_m_izq_b = _bilerp(K_bot, E_bot[3], E_top[3], K_top, tx_a - 0.03, 0.482)
    p_m_der_b = _bilerp(K_bot, E_bot[3], E_top[3], K_top, tx_b + 0.08, 0.552)  # mas alta hacia el lado este!
    vol_marq = 1.22
    p_m_izq_f = p_m_izq_b + no_f * vol_marq + Vector((0.0, -0.44, 0.0))
    p_m_der_f = p_m_der_b + no_f * (vol_marq + 0.14) + Vector((0.0, -0.34, 0.0))

    bm_mq = bmesh.new()
    up_mq = Vector((0.0, 0.12, 0.0))
    mq_pts = [
        p_m_izq_b - no_f * 0.06, p_m_der_b - no_f * 0.06, p_m_der_f, p_m_izq_f,
        p_m_izq_b - no_f * 0.06 + up_mq, p_m_der_b - no_f * 0.06 + up_mq, p_m_der_f + up_mq, p_m_izq_f + up_mq,
    ]
    vs_mq = [bm_mq.verts.new(_uv(p)) for p in mq_pts]
    for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (0, 4, 7, 3), (1, 2, 6, 5)):
        bm_mq.faces.new([vs_mq[k] for k in f])
    piezas.append(_malla("MarquesinaLadeada", bm_mq, "hierro"))

    # Dos escuadras de hierro forjado desiguales bajo la marquesina ladeada.
    piezas.append(liston("EscuadraMarq_A", _uv(p_m_izq_b + Vector((0.20, -0.82, 0.02))), _uv(p_m_izq_f + Vector((0.20, 0.02, -0.18))), 0.085, 0.085, material="hierro"))
    piezas.append(liston("EscuadraMarq_B", _uv(p_m_der_b + Vector((-0.24, -1.04, 0.02))), _uv(p_m_der_f + Vector((-0.24, 0.02, -0.18))), 0.085, 0.085, material="hierro"))

    # 6. Cubierta de chapa/hierro con CUMBRERA QUEBRADA en 3 tramos + correas de madera oscura asomando.
    #    Calcula esquinas con volados desiguales sobre los aleros oeste (0.66 m) y este (0.50 m).
    alero_W = []
    alero_E = []
    cumbre_C = []
    for i in range(4):
        dz_ext = -0.36 if i == 0 else (0.50 if i == 3 else 0.0)
        r_p = R_pts[i] + Vector((0.0, 0.0, dz_ext))
        cumbre_C.append(r_p)

        dw = (W_top[i] - R_pts[i]).normalized()
        alero_W.append(W_top[i] + dw * 0.66 + Vector((0.0, 0.0, dz_ext)))
        de = (E_top[i] - R_pts[i]).normalized()
        alero_E.append(E_top[i] + de * 0.50 + Vector((0.0, 0.0, dz_ext)))

    def _construir_faldon(nombre, borde_ext, borde_cumbre, grosor=0.22):
        bm_f = bmesh.new()
        n = len(borde_ext)
        up = Vector((0.0, grosor, 0.0))
        ext_inf = [bm_f.verts.new(_uv(p + Vector((0.0, 0.02, 0.0)))) for p in borde_ext]
        cum_inf = [bm_f.verts.new(_uv(p + Vector((0.0, 0.02, 0.0)))) for p in borde_cumbre]
        ext_sup = [bm_f.verts.new(_uv(p + up)) for p in borde_ext]
        cum_sup = [bm_f.verts.new(_uv(p + up)) for p in borde_cumbre]
        for i in range(n - 1):
            # Misma diagonal explicita (ext[i] -> cum[i+1]) que el cierre del muro para cero traspasos.
            bm_f.faces.new((ext_sup[i], ext_sup[i + 1], cum_sup[i + 1]))
            bm_f.faces.new((ext_sup[i], cum_sup[i + 1], cum_sup[i]))
            bm_f.faces.new((ext_inf[i], cum_inf[i + 1], ext_inf[i + 1]))
            bm_f.faces.new((ext_inf[i], cum_inf[i], cum_inf[i + 1]))
            bm_f.faces.new((ext_inf[i], ext_inf[i + 1], ext_sup[i + 1], ext_sup[i]))
            bm_f.faces.new((cum_inf[i], cum_sup[i], cum_sup[i + 1], cum_inf[i + 1]))
        bm_f.faces.new((ext_inf[0], ext_sup[0], cum_sup[0], cum_inf[0]))
        bm_f.faces.new((ext_inf[-1], cum_inf[-1], cum_sup[-1], ext_sup[-1]))
        piezas.append(_malla(nombre, bm_f, "hierro"))

    _construir_faldon("FaldonOeste", alero_W, cumbre_C, grosor=0.22)
    _construir_faldon("FaldonEste", alero_E, cumbre_C, grosor=0.22)

    # Remate grueso de la cumbrera quebrada siguiendo los 3 tramos.
    pts_cumbrera = [_uv(p + Vector((0.0, 0.25, 0.0))) for p in cumbre_C]
    piezas.append(tubo_curvo("CumbreraQuebrada", pts_cumbrera, [0.16, 0.14, 0.15, 0.17], lados=4, material="hierro", escala_ab=(1.35, 0.72)))

    # Nervios irregulares de chapa sobre los quiebres del tejado.
    for i in (1, 2):
        piezas.append(liston(f"NervioW_{i}", _uv(alero_W[i] + Vector((0.0, 0.24, 0.0))), _uv(cumbre_C[i] + Vector((0.0, 0.24, 0.0))), 0.08, 0.07, material="hierro"))
        piezas.append(liston(f"NervioE_{i}", _uv(alero_E[i] + Vector((0.0, 0.24, 0.0))), _uv(cumbre_C[i] + Vector((0.0, 0.24, 0.0))), 0.08, 0.07, material="hierro"))

    # Cabezas de correas de madera oscura asomando bajo los hastiales frontal y trasero (sin atravesar el valle del tejado).
    for idx_c, frac in enumerate((0.28, 0.66)):
        for nom_l, alero_l in (("W", alero_W), ("E", alero_E)):
            p_f = alero_l[3].lerp(cumbre_C[3], frac) + Vector((0.0, -0.14, 0.0))
            piezas.append(liston(f"Correa{nom_l}F_{idx_c}", _uv(p_f + Vector((0.0, 0.0, -0.65))), _uv(p_f + Vector((0.0, -0.02, 0.34 - 0.08 * idx_c))), 0.17, 0.20, material="madera_oscura"))
            p_b = alero_l[0].lerp(cumbre_C[0], frac) + Vector((0.0, -0.14, 0.0))
            piezas.append(liston(f"Correa{nom_l}B_{idx_c}", _uv(p_b + Vector((0.0, 0.0, 0.65))), _uv(p_b + Vector((0.0, -0.02, -0.30 + 0.06 * idx_c))), 0.17, 0.20, material="madera_oscura"))

    # 7. Chimenea estrecha y ligeramente torcida pegada al faldon este (eco directo de ig-girasol.png!).
    #    Colocada sobre el valle trasero-central para recortarse nitida contra el cielo tambien en la silueta de lado.
    bm_ch = bmesh.new()
    ch_niveles = [
        # (cx,   cy,    cz,   sx,   sz)
        (2.86,  8.15, -1.42, 0.78, 0.72),  # empotrada limpia en el faldon este
        (2.98, 10.30, -1.50, 0.68, 0.64),  # fuste estrecho que se vence hacia fuera
        (3.16, 12.55, -1.62, 0.56, 0.54),  # cima alta ligeramente torcida (~4.8 grados)
        (3.19, 12.74, -1.64, 0.72, 0.68),  # reborde saliente de piedra
        (3.20, 12.88, -1.65, 0.62, 0.58),
        (3.21, 13.00, -1.66, 0.40, 0.38),  # cuello de tiro soldado a la capucha (nada flotante)
    ]
    ch_anillos = []
    for cx, cy, cz, sx, sz in ch_niveles:
        hx_c, hz_c = sx * 0.5, sz * 0.5
        ch_anillos.append([
            bm_ch.verts.new(u(cx - hx_c, cy, cz - hz_c)),
            bm_ch.verts.new(u(cx + hx_c, cy, cz - hz_c)),
            bm_ch.verts.new(u(cx + hx_c, cy, cz + hz_c)),
            bm_ch.verts.new(u(cx - hx_c, cy, cz + hz_c)),
        ])
    for j in range(len(ch_anillos) - 1):
        for k in range(4):
            nk = (k + 1) % 4
            bm_ch.faces.new((ch_anillos[j][k], ch_anillos[j][nk], ch_anillos[j + 1][nk], ch_anillos[j + 1][k]))
    bm_ch.faces.new(list(reversed(ch_anillos[0])))
    bm_ch.faces.new(ch_anillos[-1])
    piezas.append(_malla("ChimeneaTorcida", bm_ch, "piedra"))
    # Sombrerete chato e inclinado de hierro apoyado directamente sobre el cuello de tiro.
    piezas.append(_caja_u("ChimeneaCapucha", 3.22, 13.04, -1.67, 0.60, 0.10, 0.56, material="hierro", rot_deg=(4.0, 8.0, -5.0)))

    # 8. Pescante largo torcido sobresaliendo del hastial frontal (+Z) con polea y gancho de carga.
    p_pesc_a = Vector((-0.68, 11.42, 4.45))
    p_pesc_b = Vector((-0.88, 11.64, 6.72))  # sobresale ~1.85 m, levemente alzado y desviado!
    piezas.append(liston("VigaPescante", _uv(p_pesc_a), _uv(p_pesc_b), 0.22, 0.25, material="madera_oscura"))
    piezas.append(liston("TornapuntaPescante", _uv(Vector((-0.72, 10.18, 4.78))), _uv(Vector((-0.84, 11.55, 6.26))), 0.16, 0.16, material="madera_oscura"))
    piezas.append(
        cilindro(
            "RuedaPolea",
            base=_uv(Vector((-0.95, 11.12, 6.46))),
            alto=0.14,
            radio_inf=0.34,
            radio_sup=0.34,
            lados=8,
            material="hierro",
            rot_deg=(0.0, 90.0, 0.0),
        )
    )
    piezas.append(liston("HorquillaPolea", _uv(Vector((-0.87, 11.60, 6.48))), _uv(Vector((-0.88, 11.12, 6.46))), 0.12, 0.10, material="hierro"))
    pts_cuerda = [
        _uv(Vector((-0.88, 11.16, 6.72))),
        _uv(Vector((-0.90,  9.95, 6.74))),
        _uv(Vector((-0.85,  8.80, 6.70))),
        _uv(Vector((-0.91,  7.88, 6.73))),
    ]
    piezas.append(tubo_curvo("CuerdaPolea", pts_cuerda, 0.036, lados=4, material="cuerda"))
    pts_gancho = [
        _uv(Vector((-0.91, 7.92, 6.73))),
        _uv(Vector((-0.91, 7.62, 6.79))),
        _uv(Vector((-0.91, 7.46, 6.62))),
        _uv(Vector((-0.91, 7.64, 6.50))),
    ]
    piezas.append(tubo_curvo("GanchoPolea", pts_gancho, 0.048, lados=4, material="hierro"))

    # 9. Vanos de TAMANOS, PROPORCIONES Y ALTURAS DISTINTOS en todas las fachadas (ig-city-lights.png).
    #    Frente (+Z):
    #    - Compuerta alta estrecha y vertical descentrada a la derecha (-X, plano W..K): ~1.36 x 2.32 m con batiente abierto.
    _colocar_vano("CompuertaAlta", W_bot[3], K_bot, K_top, W_top[3], 0.48, 0.68, Vector((0.0, 0.0, 1.0)), 1.36, 2.32, tilt_deg=-2.0, postigo=-1)
    #    - Ventanuco diminuto alto cerca del hastial (lado izquierdo del frente, plano K..E).
    _colocar_vano("VentanucoFrente", K_bot, E_bot[3], E_top[3], K_top, 0.56, 0.80, Vector((0.0, 0.0, 1.0)), 0.58, 0.74, tilt_deg=5.0)
    #    - Ranura minuscula bajo la punta del hastial (en el triangulo superior del frente).
    p_ran = Vector((-0.80, 10.65, 4.92))
    piezas.append(_caja_marco("RanuraHastial", p_ran, th_f, tv_f, no_f, 0.42, 0.90, 0.14, "hierro"))
    piezas.append(_caja_marco("AlfeizarHastial", p_ran - tv_f * 0.48 + no_f * 0.06, th_f, tv_f, no_f, 0.62, 0.11, 0.20, "piedra"))

    #    Costado ESTE (+X, muy visible en 3/4 y silueta): 4 vanos de tamanos radicalmente distintos!
    #    - Ranura vertical altisima y estrecha en tramo delantero (0.58 x 2.85 m).
    _colocar_vano("VanoEste_Ranura", E_bot[2], E_bot[3], E_top[3], E_top[2], 0.52, 0.60, Vector((1.0, 0.0, 0.0)), 0.58, 2.85, tilt_deg=1.8)
    #    - Ventanita baja cuadrada con contraventana abierta en tramo central-trasero (1.04 x 0.96 m).
    _colocar_vano("VanoEste_Baja", E_bot[0], E_bot[1], E_top[1], E_top[0], 0.62, 0.28, Vector((1.0, 0.0, 0.0)), 1.04, 0.96, tilt_deg=-3.0, postigo=1)
    #    - Hueco medio torcido con parteluz arriba atras (1.24 x 1.48 m).
    _colocar_vano("VanoEste_Media", E_bot[0], E_bot[1], E_top[1], E_top[0], 0.34, 0.70, Vector((1.0, 0.0, 0.0)), 1.24, 1.48, tilt_deg=-4.2, parteluz=True)
    #    - Ventanuco diminuto alto en el centro (0.50 x 0.56 m).
    _colocar_vano("VanoEste_Alto", E_bot[1], E_bot[2], E_top[2], E_top[1], 0.54, 0.84, Vector((1.0, 0.0, 0.0)), 0.50, 0.56, tilt_deg=4.5)

    #    Costado OESTE (-X, vencido hacia fuera): 3 vanos desiguales!
    _colocar_vano("VanoOeste_Ranura", W_bot[0], W_bot[1], W_top[1], W_top[0], 0.45, 0.58, Vector((-1.0, 0.0, 0.0)), 0.60, 2.90, tilt_deg=-2.2)
    _colocar_vano("VanoOeste_Media", W_bot[2], W_bot[3], W_top[3], W_top[2], 0.44, 0.64, Vector((-1.0, 0.0, 0.0)), 1.28, 1.36, tilt_deg=3.5, postigo=-1)
    _colocar_vano("VanoOeste_Baja", W_bot[1], W_bot[2], W_top[2], W_top[1], 0.58, 0.24, Vector((-1.0, 0.0, 0.0)), 0.96, 0.84, tilt_deg=-2.5)

    #    Muro TRASERO (-Z, inclinado hacia dentro): 2 vanos asimetricos.
    _colocar_vano("VanoAtras_Alto", W_bot[0], E_bot[0], E_top[0], W_top[0], 0.28, 0.68, Vector((0.0, 0.0, -1.0)), 0.72, 2.35, tilt_deg=2.4)
    _colocar_vano("VanoAtras_Bajo", W_bot[0], E_bot[0], E_top[0], W_top[0], 0.72, 0.34, Vector((0.0, 0.0, -1.0)), 1.05, 1.15, tilt_deg=-3.8, parteluz=True)

    # Pulso cohesivo suave de mano dibujada (sin anular las inclinaciones individuales de cada muro).
    _mano_cohesiva(piezas, amplitud=0.024, frecuencia=0.44, semilla=29, proteger_suelo=True)
    return exportar_modelo(piezas, "Muelle/muelle_almacen.fbx", max_tris=1500, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 3. BOLARDO (muelle_bolardo.fbx)
# ~0.48 m x 0.70 m x 0.48 m. Bolardo portuario frances de hierro fundido:
# base octogonal con pernos, fuste acinturado, cabeza ancha de techo PLANO en
# seta/T con doble oreja horizontal simetrica y 3 vueltas nitidas de cabo.
# ---------------------------------------------------------------------------

def construir_bolardo():
    limpiar_escena()
    piezas = []

    # Placa base octogonal achaflanada.
    perfil_base = [
        (0.238, 0.00),
        (0.238, 0.044),
        (0.214, 0.070),
        (0.168, 0.074),
    ]
    piezas.append(revolucion("PlacaBase", perfil_base, centro=u(0.0, 0.0, 0.0), lados=8, material="hierro"))

    # 6 pernos hexagonales de anclaje repartidos alrededor de la placa base.
    for i in range(6):
        ang = math.radians(30.0 + i * 60.0)
        px = math.cos(ang) * 0.188
        pz = math.sin(ang) * 0.188
        piezas.append(cilindro(f"Perno_{i}", u(px, 0.056, pz), alto=0.038, radio_inf=0.024, radio_sup=0.020, lados=6, material="hierro"))

    # Fuste troncoconico levemente acinturado y cabeza ancha de techo PLANO en seta.
    perfil_cuerpo = [
        (0.168, 0.070),
        (0.146, 0.135),
        (0.116, 0.205),
        (0.104, 0.320),
        (0.106, 0.470),
        (0.128, 0.525),
        (0.186, 0.562),
        (0.194, 0.625),
        (0.186, 0.678),
        (0.164, 0.696),
        (0.010, 0.698),
    ]
    piezas.append(revolucion("CuerpoBolardo", perfil_cuerpo, centro=u(0.0, 0.0, 0.0), lados=14, material="hierro"))

    # Collarin inferior de fundicion marcando el arranque de la cintura.
    perfil_collar = [
        (0.124, 0.155),
        (0.142, 0.172),
        (0.140, 0.198),
        (0.118, 0.212),
    ]
    piezas.append(revolucion("Collarin", perfil_collar, centro=u(0.0, 0.0, 0.0), lados=10, material="hierro", tapas=False))

    # Doble oreja horizontal simetrica clasica de bita portuaria en +-X (nunca pico curvo).
    for sx, nom in ((-1.0, "Izq"), (1.0, "Der")):
        piezas.append(
            cilindro(
                f"Oreja_{nom}",
                base=u(sx * 0.145, 0.608, 0.0),
                alto=0.125,
                radio_inf=0.056,
                radio_sup=0.044,
                lados=8,
                material="hierro",
                rot_deg=(0.0, 90.0 * sx, 0.0),
            )
        )

    # 3 vueltas nitidas de cabo grueso de canamo abrazando la cintura y cayendo en bucle sobre la base.
    pts_cabo = []
    rads_cabo = []
    n_vueltas = 30
    ang_inicio = math.radians(18.0)
    for i in range(n_vueltas):
        t = i / (n_vueltas - 1)
        ang = ang_inicio + t * 2.0 * math.pi * 3.0
        r = 0.135 + 0.004 * math.sin(t * 10.0)
        y = 0.485 - t * 0.245
        pts_cabo.append(u(math.cos(ang) * r, y, math.sin(ang) * r))
        rads_cabo.append(0.0285 + 0.0018 * math.sin(i * 1.3))

    # Caida continua en espiral suave formando un bucle apoyado junto a la placa octogonal.
    caida_polar = [
        (40.0, 0.155, 0.192, 0.029),
        (60.0, 0.184, 0.132, 0.029),
        (78.0, 0.214, 0.080, 0.029),
        (96.0, 0.244, 0.042, 0.028),
        (118.0, 0.264, 0.029, 0.028),
        (144.0, 0.258, 0.028, 0.027),
        (170.0, 0.228, 0.027, 0.024),
    ]
    for deg, r, cy, cr in caida_polar:
        a = math.radians(deg)
        pts_cabo.append(u(math.cos(a) * r, cy, math.sin(a) * r))
        rads_cabo.append(cr)

    piezas.append(tubo_curvo("CaboAmarre", pts_cabo, rads_cabo, lados=6, material="cuerda"))

    _mano_cohesiva(piezas, amplitud=0.005, frecuencia=3.8, semilla=31, proteger_suelo=True, inclinar_xy=(0.010, -0.005))
    return exportar_modelo(piezas, "Muelle/muelle_bolardo.fbx", max_tris=1500, angulo_arista=46.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 4. PILOTE (muelle_pilote.fbx)
# Diametro ~0.36 m, alto 3.0 m. Tronco gastado levemente torcido con testa
# biselada organica, dos zunchos metalicos marcados con pernos, argolla de
# amarre limpia y 3 vueltas de cabo de canamo arriba. Sin munon lateral.
# ---------------------------------------------------------------------------

def construir_pilote():
    limpiar_escena()
    piezas = []

    alto = 3.00
    n_seg = 11
    lados = 10

    def _eje_pilote(t):
        cx = 0.034 * math.sin(t * math.pi * 1.15) - 0.014 * t
        cz = 0.022 * math.sin(t * math.pi * 1.65 + 0.5)
        # Ligero desgaste por marea hacia el tercio medio y ahusado natural hacia la testa.
        desgaste = -0.012 * math.exp(-((t - 0.38) ** 2) / 0.04)
        r = 0.188 - 0.028 * t + desgaste + 0.007 * math.sin(t * 7.5)
        return cx, cz, r

    # Tronco ahusado con testa biselada/gastada organica en tres escalones suaves (y = 2.84..3.00).
    bm = bmesh.new()
    anillos = []
    alturas = [alto * (j / n_seg) for j in range(n_seg)] + [2.85, 2.94, 3.00]
    factores_testa = {len(alturas) - 3: 0.96, len(alturas) - 2: 0.80, len(alturas) - 1: 0.56}
    for j, y in enumerate(alturas):
        t = y / alto
        cx, cz, r = _eje_pilote(t)
        r *= factores_testa.get(j, 1.0)
        anillo = []
        for i in range(lados):
            a = 2.0 * math.pi * i / lados
            r_loc = r * (1.0 + 0.048 * math.sin(a * 3.0 + y * 2.1) + 0.028 * math.cos(a * 5.0 - y * 1.3))
            # Corte en sesgo desgastado en la cima del pilote.
            dy_testa = 0.038 * math.cos(a - 0.55) * max(0.0, (y - 2.75) / 0.25)
            anillo.append(bm.verts.new(u(cx + math.cos(a) * r_loc, y + dy_testa, cz + math.sin(a) * r_loc)))
        anillos.append(anillo)

    for j in range(len(anillos) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((anillos[j][i], anillos[j][ni], anillos[j + 1][ni], anillos[j + 1][i]))

    cx0, cz0, _ = _eje_pilote(0.0)
    cx1, cz1, _ = _eje_pilote(1.0)
    c_inf = bm.verts.new(u(cx0, 0.0, cz0))
    c_sup = bm.verts.new(u(cx1, 3.01, cz1))
    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((c_inf, anillos[0][ni], anillos[0][i]))
        bm.faces.new((c_sup, anillos[-1][i], anillos[-1][ni]))
    piezas.append(_malla("TroncoPilote", bm, "madera_oscura"))

    # Dos zunchos metalicos mas marcados con orejetas de apriete y 4 pernos en cada uno.
    for idx, y_z in enumerate((2.66, 1.72)):
        t = y_z / alto
        cx, cz, r = _eje_pilote(t)
        r_ext = r + 0.028
        r_int = r - 0.008
        h_z = 0.115
        perfil_z = [
            (r_int, -h_z * 0.5),
            (r_ext, -h_z * 0.5),
            (r_ext + 0.008, 0.0),
            (r_ext, h_z * 0.5),
            (r_int, h_z * 0.5),
        ]
        piezas.append(revolucion(f"Zuncho_{idx}", perfil_z, centro=u(cx, y_z, cz), lados=12, material="hierro", tapas=False))
        ang_or = 0.0 if idx == 0 else math.pi
        sx = math.cos(ang_or)
        piezas.append(_caja_u(f"OrejetaA_{idx}", cx + sx * (r_ext + 0.032), y_z, cz + 0.026, 0.082, 0.102, 0.026, material="hierro"))
        piezas.append(_caja_u(f"OrejetaB_{idx}", cx + sx * (r_ext + 0.032), y_z, cz - 0.026, 0.082, 0.102, 0.026, material="hierro"))
        piezas.append(
            cilindro(
                f"PernoZuncho_{idx}",
                base=u(cx + sx * (r_ext + 0.042), y_z, cz - 0.058),
                alto=0.116,
                radio_inf=0.024,
                radio_sup=0.024,
                lados=6,
                material="hierro",
                rot_deg=(-90.0, 0.0, 0.0),
            )
        )
        for p_ang in (90.0, 180.0, 270.0):
            ar = math.radians(p_ang + (0.0 if idx == 0 else 180.0))
            px = cx + math.cos(ar) * (r_ext - 0.004)
            pz = cz + math.sin(ar) * (r_ext - 0.004)
            # Orientacion radial aproximada del remache sobre el zuncho.
            rot_r = (-90.0 * math.sin(ar), 90.0 * math.cos(ar), 0.0)
            piezas.append(cilindro(f"Remache_{idx}_{int(p_ang)}", u(px, y_z, pz), 0.028, 0.023, 0.019, lados=6, material="hierro", rot_deg=rot_r))

    # Argolla de amarre clara colgada de un cancamo bajo el zuncho inferior (+Z/+X para lectura limpia).
    t_a = 1.98 / alto
    cx_a, cz_a, r_a = _eje_pilote(t_a)
    piezas.append(_caja_u("PlacaArgolla", cx_a + r_a + 0.008, 2.00, cz_a, 0.045, 0.14, 0.10, material="hierro"))
    piezas.append(_caja_u("CancamoArgolla", cx_a + r_a + 0.042, 2.00, cz_a, 0.075, 0.052, 0.052, material="hierro"))
    pts_arg = []
    for k in range(12):
        a = 2.0 * math.pi * k / 12
        pts_arg.append(u(cx_a + r_a + 0.095 + math.cos(a) * 0.058, 1.91 + math.sin(a) * 0.092, cz_a + math.cos(a) * 0.028))
    piezas.append(tubo_curvo("ArgollaPilote", pts_arg, 0.020, lados=5, material="hierro", cerrar=True))

    # 3 vueltas nitidas de cabo de canamo enrolladas en la zona alta (entre zunchos) + chicote colgante.
    pts_cuerda = []
    rads_cuerda = []
    n_vueltas = 30
    ang_base_cabo = math.radians(155.0)
    for i in range(n_vueltas):
        t_v = i / (n_vueltas - 1)
        y_v = 2.50 - t_v * 0.28
        cx_v, cz_v, r_v = _eje_pilote(y_v / alto)
        ang = ang_base_cabo + t_v * 2.0 * math.pi * 3.0
        r_c = r_v + 0.028 + 0.004 * math.sin(t_v * 11.0)
        pts_cuerda.append(u(cx_v + math.cos(ang) * r_c, y_v, cz_v + math.sin(ang) * r_c))
        rads_cuerda.append(0.027 + 0.002 * math.sin(i * 1.5))

    # Chicote corto cayendo limpio por el flanco -X/-Z (opuesto a la argolla).
    for dy, dr, da in ((0.08, 0.014, 18.0), (0.18, 0.020, 30.0), (0.29, 0.016, 38.0)):
        y_c = 2.22 - dy
        cx_v, cz_v, r_v = _eje_pilote(y_c / alto)
        a = ang_base_cabo + math.radians(da)
        pts_cuerda.append(u(cx_v + math.cos(a) * (r_v + 0.028 + dr), y_c, cz_v + math.sin(a) * (r_v + 0.028 + dr)))
        rads_cuerda.append(0.025)

    piezas.append(tubo_curvo("CaboPilote", pts_cuerda, rads_cuerda, lados=5, material="cuerda"))

    _mano_cohesiva(piezas, amplitud=0.008, frecuencia=1.8, semilla=41, proteger_suelo=True, inclinar_xy=(0.008, -0.005))
    return exportar_modelo(piezas, "Muelle/muelle_pilote.fbx", max_tris=1500, angulo_arista=48.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 5. TABLONES (muelle_tablones.fbx)
# Modulo repetible de embarcadero artesanal: 5.0 m ancho x 0.60 m alto x 4.00 m
# exactos en Z. Dos vigas longitudinales remetidas en x = +-2.0 m (linea de
# pilotes), 10 tablones separados por rendijas amplias (4 cm) con puntas muy
# escalonadas (+-8 a 14 cm) y guardacantones oscuros con pernos en x = +-2.45.
# ---------------------------------------------------------------------------

def construir_tablones():
    limpiar_escena()
    piezas = []

    largo_z = 4.00

    # 1. Dos vigas longitudinales gruesas remetidas en x = +-2.00 m (sin taco central de pale).
    for sx, nombre in ((-1.0, "Izq"), (1.0, "Der")):
        piezas.append(_caja_u(f"VigaLong_{nombre}", sx * 2.00, 0.18, 0.0, 0.30, 0.36, largo_z, material="madera_oscura", subdiv=(1, 1, 3)))

    # Dos travesanos estructurales interiores uniendo las dos vigas bajo el tablero.
    for idx, tz in enumerate((-1.10, 1.10)):
        piezas.append(_caja_u(f"Travesano_{idx}", 0.0, 0.37, tz, 4.18, 0.16, 0.22, material="madera_oscura", subdiv=(2, 1, 1)))

    # 2. Diez tablones transversales individuales con rendijas anchas (4.0-4.8 cm) y puntas muy escalonadas.
    n_tablones = 10
    paso_z = largo_z / n_tablones  # 0.400 m exacto
    # Puntas exteriores entre +-2.39 y +-2.58 m (escalonamiento artesanal de hasta 19 cm entre tablas).
    ext_izq = (-2.57, -2.41, -2.53, -2.43, -2.59, -2.40, -2.55, -2.44, -2.58, -2.42)
    ext_der = (2.43, 2.58, 2.41, 2.56, 2.44, 2.59, 2.40, 2.54, 2.42, 2.57)
    anchos_z = (0.354, 0.360, 0.348, 0.358, 0.352, 0.362, 0.350, 0.356, 0.352, 0.358)
    grosores_y = (0.132, 0.136, 0.130, 0.134, 0.136, 0.130, 0.134, 0.132, 0.136, 0.132)

    for i in range(n_tablones):
        zc = -largo_z * 0.5 + (i + 0.5) * paso_z
        x_min = ext_izq[i]
        x_max = ext_der[i]
        lx = x_max - x_min
        cx = 0.5 * (x_min + x_max)
        wz = anchos_z[i]
        hy = grosores_y[i]
        # Cara superior de pisada clavada en y = 0.600 m (variacion manual minima +-2 mm).
        y_top = 0.598 + 0.002 * math.sin(i * 1.9)
        cy = y_top - hy * 0.5
        giro_sutil = 0.45 * math.sin(i * 2.5 + 0.4)
        t_obj = _caja_u(
            f"Tablon_{i:02d}",
            cx,
            cy,
            zc,
            lx,
            hy,
            wz,
            material="madera",
            subdiv=(4, 1, 1),
            rot_deg=(0.0, 0.0, giro_sutil),
        )
        for v in t_obj.data.vertices:
            ond = 0.003 * math.sin(v.co.x * 1.5 + i * 1.7)
            if v.co.z < 0.53:
                v.co.z += ond
            else:
                v.co.z += ond * 0.30
            # Biselado irregular manual en las puntas exteriores de cada tablon.
            if abs(v.co.x) > 2.34:
                v.co.x += 0.015 * math.sin(v.co.y * 6.0 + i * 2.3)
        t_obj.data.update()
        piezas.append(t_obj)

    # 3. Guardacantones de madera oscura en ambos bordes longitudinales + pernos de hierro.
    for sx, nombre in ((-1.0, "Izq"), (1.0, "Der")):
        piezas.append(_caja_u(f"GuardacantonA_{nombre}", sx * 2.33, 0.552, -1.04, 0.13, 0.096, 1.76, material="madera_oscura", subdiv=(1, 1, 2)))
        piezas.append(_caja_u(f"GuardacantonB_{nombre}", sx * 2.33, 0.552, 1.04, 0.13, 0.096, 1.76, material="madera_oscura", subdiv=(1, 1, 2)))

        for j, pz in enumerate((-1.62, -0.96, -0.30, 0.36, 1.02, 1.66)):
            piezas.append(
                cilindro(
                    f"PernoGuard_{nombre}_{j}",
                    base=u(sx * 2.33, 0.588, pz),
                    alto=0.014,
                    radio_inf=0.026,
                    radio_sup=0.022,
                    lados=6,
                    material="hierro",
                )
            )
        # Pletinas y pernos uniendo las vigas remetidas con los travesanos.
        for k, bz in enumerate((-1.10, 1.10)):
            piezas.append(_caja_u(f"PletinaViga_{nombre}_{k}", sx * 2.16, 0.28, bz, 0.04, 0.32, 0.11, material="hierro"))
            piezas.append(
                cilindro(
                    f"PernoViga_{nombre}_{k}",
                    base=u(sx * 2.18, 0.22, bz),
                    alto=0.028,
                    radio_inf=0.024,
                    radio_sup=0.020,
                    lados=6,
                    material="hierro",
                    rot_deg=(0.0, 90.0 * sx, 0.0),
                )
            )

    return exportar_modelo(piezas, "Muelle/muelle_tablones.fbx", max_tris=1500, angulo_arista=46.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 6. CAJAS (muelle_cajas.fbx)
# Conjunto portuario asimetrico de 3 piezas: caja grande con armazon saliente
# y diagonales (~1.05 x 0.84 x 0.94 m), caja mediana descentrada encima
# (rel -0.22, -0.14) girada ~28 grados, y tercera caja baja en el suelo al
# costado (+0.62, +0.26, girada -18 grados) con tablilla salida y cuerda suelta.
# ---------------------------------------------------------------------------

def construir_cajas():
    limpiar_escena()
    piezas = []

    # 1. Caja grande principal: 1.05 (X) x 0.84 (Y) x 0.94 (Z), desplazada a (-0.22, 0, -0.10).
    gx, gy, gz = 1.05, 0.84, 0.94
    bx, bz = -0.22, -0.10
    marco = 0.092
    retranqueo = 0.052

    # Nucleo de tablones bien rehundidos para marcar fuerte el armazon visto.
    piezas.append(_caja_u("CajaGrandePaneles", bx, gy * 0.5, bz, gx - 2 * retranqueo, gy - 0.08, gz - 2 * retranqueo, material="madera", subdiv=(2, 1, 2)))

    # 4 postes esquineros y 8 largueros salientes.
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            piezas.append(
                _caja_u(
                    f"PosteG_{int(sx)}_{int(sz)}",
                    bx + sx * (gx * 0.5 - marco * 0.5),
                    gy * 0.5,
                    bz + sz * (gz * 0.5 - marco * 0.5),
                    marco,
                    gy,
                    marco,
                    material="madera_oscura",
                )
            )
    for sy_nom, cy in (("Inf", marco * 0.5), ("Sup", gy - marco * 0.5)):
        for sz in (-1.0, 1.0):
            piezas.append(_caja_u(f"LargX_{sy_nom}_{int(sz)}", bx, cy, bz + sz * (gz * 0.5 - marco * 0.44), gx - 2 * marco + 0.02, marco, marco * 0.88, material="madera_oscura"))
        for sx in (-1.0, 1.0):
            piezas.append(_caja_u(f"LargZ_{sy_nom}_{int(sx)}", bx + sx * (gx * 0.5 - marco * 0.44), cy, bz, marco * 0.88, marco, gz - 2 * marco + 0.02, material="madera_oscura"))

    # 4 riostras diagonales anchas y planas a ras dentro del armazon.
    for sz in (-1.0, 1.0):
        z_cara = bz + sz * (gz * 0.5 - retranqueo + 0.018)
        piezas.append(
            liston(
                f"DiagZ_{int(sz)}",
                u(bx - gx * 0.5 + marco * 0.85, marco * 0.85, z_cara),
                u(bx + gx * 0.5 - marco * 0.85, gy - marco * 0.85, z_cara),
                0.036,
                0.082,
                material="madera_oscura",
            )
        )
    for sx in (-1.0, 1.0):
        x_cara = bx + sx * (gx * 0.5 - retranqueo + 0.018)
        piezas.append(
            liston(
                f"DiagX_{int(sx)}",
                u(x_cara, marco * 0.85, bz - gz * 0.5 + marco * 0.85),
                u(x_cara, gy - marco * 0.85, bz + gz * 0.5 - marco * 0.85),
                0.036,
                0.082,
                material="madera_oscura",
            )
        )

    # Tres tablones separados de tapa sobre la caja grande.
    for i, tz in enumerate((-0.26, 0.0, 0.26)):
        piezas.append(_caja_u(f"TapaG_{i}", bx, gy - 0.016, bz + tz, gx - 0.14, 0.032, 0.23, material="madera"))

    # 8 escuadras de hierro en las esquinas de la caja grande.
    for sy_idx, cy in enumerate((0.068, gy - 0.068)):
        for sx in (-1.0, 1.0):
            for sz in (-1.0, 1.0):
                piezas.append(_caja_u(f"EscG_X_{sy_idx}_{int(sx)}_{int(sz)}", bx + sx * (gx * 0.5 - 0.07), cy, bz + sz * (gz * 0.5 + 0.008), 0.14, 0.085, 0.018, material="hierro"))
                piezas.append(_caja_u(f"EscG_Z_{sy_idx}_{int(sx)}_{int(sz)}", bx + sx * (gx * 0.5 + 0.008), cy, bz + sz * (gz * 0.5 - 0.07), 0.018, 0.085, 0.14, material="hierro"))

    # 2. Caja mediana apoyada encima, CLARAMENTE descentrada (rel -0.22, -0.14) y girada +28 grados.
    mx, my, mz = 0.62, 0.46, 0.52
    ox, oy, oz = bx - 0.22, gy, bz - 0.14
    m_b = 0.056
    piezas_med = []
    piezas_med.append(_caja_u("CajaMedCuerpo", ox, oy + my * 0.5, oz, mx - 0.05, my - 0.04, mz - 0.05, material="madera"))
    for cy in (oy + m_b * 0.5, oy + my - m_b * 0.5):
        for sz in (-1.0, 1.0):
            piezas_med.append(_caja_u(f"MedListX_{cy:.2f}_{int(sz)}", ox, cy, oz + sz * (mz * 0.5 - m_b * 0.4), mx, m_b, m_b * 0.8, material="madera_oscura"))
        for sx in (-1.0, 1.0):
            piezas_med.append(_caja_u(f"MedListZ_{cy:.2f}_{int(sx)}", ox + sx * (mx * 0.5 - m_b * 0.4), cy, oz, m_b * 0.8, m_b, mz, material="madera_oscura"))
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            piezas_med.append(_caja_u(f"MedPoste_{int(sx)}_{int(sz)}", ox + sx * (mx * 0.5 - m_b * 0.4), oy + my * 0.5, oz + sz * (mz * 0.5 - m_b * 0.4), m_b * 0.8, my, m_b * 0.8, material="madera_oscura"))
    # Dos flejes metalicos de embalaje asimetricos (sin lazo de regalo).
    for fx in (-0.14, 0.14):
        piezas_med.append(_caja_u(f"FlejeMed_{fx:.2f}", ox + fx, oy + my * 0.5, oz, 0.032, my + 0.016, mz + 0.016, material="hierro"))
    for o in piezas_med:
        _rotar_objeto_z_unity(o, (ox, oy, oz), 28.0)
    piezas.extend(piezas_med)

    # 3. Tercera caja baja pequena en el suelo al costado (+0.62, +0.26), girada -18 grados, con tablilla salida.
    sx_c, sy_c, sz_c = 0.54, 0.36, 0.44
    cx3, cz3 = 0.62, 0.26
    m3 = 0.048
    piezas_baja = []
    piezas_baja.append(_caja_u("CajaBajaCuerpo", cx3, sy_c * 0.5, cz3, sx_c - 0.04, sy_c - 0.04, sz_c - 0.04, material="madera"))
    for cy in (m3 * 0.5, sy_c - m3 * 0.5):
        for sz in (-1.0, 1.0):
            piezas_baja.append(_caja_u(f"BajaLX_{cy:.2f}_{int(sz)}", cx3, cy, cz3 + sz * (sz_c * 0.5 - m3 * 0.4), sx_c, m3, m3 * 0.78, material="madera_oscura"))
        for sx in (-1.0, 1.0):
            piezas_baja.append(_caja_u(f"BajaLZ_{cy:.2f}_{int(sx)}", cx3 + sx * (sx_c * 0.5 - m3 * 0.4), cy, cz3, m3 * 0.78, m3, sz_c, material="madera_oscura"))
    # Tablilla superior apalancada y salida hacia afuera para romper la silueta rectangular.
    piezas_baja.append(
        _caja_u(
            "TablillaSuelta",
            cx3 + 0.08,
            sy_c + 0.025,
            cz3 + 0.06,
            0.66,
            0.030,
            0.13,
            material="madera",
            rot_deg=(3.0, -7.0, 14.0),
        )
    )
    for o in piezas_baja:
        _rotar_objeto_z_unity(o, (cx3, 0.0, cz3), -18.0)
    piezas.extend(piezas_baja)

    # Cuerda suelta de carga cayendo desde la caja grande por el costado hasta ovillarse en el suelo sin atravesar tablas.
    pts_cuerda = [
        u(bx + 0.24, gy + 0.022, bz + 0.14),
        u(bx + 0.48, gy + 0.018, bz + 0.28),
        u(bx + 0.55, 0.62, bz + 0.32),
        u(0.36, 0.39, 0.18),
        u(0.46, 0.385, 0.04),
        u(0.66, 0.38, -0.02),
        u(0.86, 0.20, 0.04),
        u(0.92, 0.028, 0.18),
        u(0.86, 0.026, 0.42),
        u(0.68, 0.024, 0.54),
    ]
    piezas.append(tubo_curvo("CuerdaCarga", pts_cuerda, 0.022, lados=5, material="cuerda"))

    _mano_cohesiva(piezas, amplitud=0.008, frecuencia=2.2, semilla=53, proteger_suelo=True, inclinar_xy=(0.010, 0.005))
    return exportar_modelo(piezas, "Muelle/muelle_cajas.fbx", max_tris=1500, angulo_arista=46.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 7. RED (muelle_red.fbx)
# Red de pesca VERDADERAMENTE CALADA con rombos abiertos por donde pasa la luz:
# caballete bajo de estacas gastadas (~0.88 m), 14 hebras diagonales cruzadas
# en malla de rombos huecos, 7 flotadores esfericos/ovalados de corcho bien
# separados, 6 plomos de hierro y ovillo abierto de cuerdas en la base.
# ---------------------------------------------------------------------------

def construir_red():
    limpiar_escena()
    piezas = []

    # 1. Caballete bajo asimetrico de madera gastada (~0.88 m alto) para tender la red.
    piezas.append(
        cilindro(
            "EstacaIzq",
            base=u(-0.46, 0.0, -0.07),
            alto=0.88,
            radio_inf=0.038,
            radio_sup=0.028,
            lados=6,
            anillos=2,
            material="madera_oscura",
            rot_deg=(3.5, 5.5, 0.0),
        )
    )
    piezas.append(
        cilindro(
            "EstacaDer",
            base=u(0.44, 0.0, 0.05),
            alto=0.82,
            radio_inf=0.036,
            radio_sup=0.027,
            lados=6,
            anillos=2,
            material="madera_oscura",
            rot_deg=(-4.0, -6.0, 0.0),
        )
    )
    # Riostra corta apoyada en la estaca izquierda.
    piezas.append(liston("ApoyoEstaca", u(-0.42, 0.44, -0.05), u(-0.58, 0.0, 0.16), 0.036, 0.036, material="madera_oscura"))
    # Vara transversal irregular ligeramente arqueada sobre las estacas.
    pts_vara = [
        u(-0.62, 0.78, -0.08),
        u(-0.30, 0.80, -0.04),
        u(0.04, 0.79, 0.00),
        u(0.36, 0.75, 0.04),
        u(0.58, 0.72, 0.06),
    ]
    piezas.append(tubo_curvo("VaraSecado", pts_vara, [0.022, 0.028, 0.029, 0.027, 0.020], lados=5, material="madera_oscura"))

    # 2. Superficie parametrica del pano drapeado (una sola hoja abierta para dejar pasar la luz).
    def _sup_red(un, vn):
        # un en [-1..1] ancho X, vn en [0..1] caida desde la vara al suelo.
        half_w = 0.47 - 0.05 * math.sin(vn * math.pi) + 0.06 * (vn ** 1.6)
        x = un * half_w - 0.01
        y_top = 0.785 - 0.048 * (1.0 - un * un) - 0.025 * un
        y_bot = 0.042 + 0.070 * (max(0.0, un) ** 1.3) + 0.016 * math.sin(un * 4.0)
        y = y_top * (1.0 - vn) + y_bot * vn + 0.030 * math.sin(vn * math.pi) * math.cos(un * 1.7)
        z_top = -0.01 + 0.045 * un
        z = z_top + 0.36 * (vn ** 1.25) + 0.068 * math.sin(vn * math.pi) + 0.028 * math.sin(un * 3.6 + 0.4) * vn
        return u(x, y, z)

    # Recorta una linea diagonal u = u0 + pend * v al rectangulo [-1, 1] x [0, 1].
    def _recortar_diagonal(u0, pend):
        v_min, v_max = 0.0, 1.0
        for u_lim in (-1.0, 1.0):
            v_c = (u_lim - u0) / pend
            if (pend > 0 and u_lim == -1.0) or (pend < 0 and u_lim == 1.0):
                v_min = max(v_min, v_c)
            else:
                v_max = min(v_max, v_c)
        if v_max - v_min < 0.16:
            return None
        return v_min, v_max

    # 7 hebras en cada diagonal (14 hebras totales) formando ~20 rombos huecos de ~12 cm.
    pend = 1.72
    desplazamientos_a = (-2.18, -1.72, -1.26, -0.80, -0.34, 0.12, 0.58)
    desplazamientos_b = (-0.58, -0.12, 0.34, 0.80, 1.26, 1.72, 2.18)

    for fam, (sgn, lista_u0) in enumerate(((1.0, desplazamientos_a), (-1.0, desplazamientos_b))):
        for idx, u0 in enumerate(lista_u0):
            rango = _recortar_diagonal(u0, sgn * pend)
            if rango is None:
                continue
            v0, v1 = rango
            largo_v = v1 - v0
            n_pts = 6 if largo_v > 0.55 else 4
            pts_h = []
            for k in range(n_pts):
                v = v0 + largo_v * (k / (n_pts - 1))
                un = u0 + sgn * pend * v
                pts_h.append(_sup_red(un, v))
            piezas.append(
                tubo_curvo(
                    f"Hebra_{fam}_{idx}",
                    pts_h,
                    0.0085,
                    lados=3,
                    material="red",
                    tapas=False,
                )
            )

    # Dos bordes laterales calados y relingas superior e inferior de cuerda.
    for sx, nom in ((-1.0, "Izq"), (1.0, "Der")):
        pts_lat = [_sup_red(sx, k / 5.0) for k in range(6)]
        piezas.append(tubo_curvo(f"Orillo_{nom}", pts_lat, 0.011, lados=3, material="red", tapas=False))

    pts_sup = [_sup_red(-1.0 + 2.0 * (k / 10.0), 0.0) + Vector((0.0, 0.015, 0.010)) for k in range(11)]
    piezas.append(tubo_curvo("RelingaSup", pts_sup, 0.014, lados=4, material="cuerda"))

    pts_inf = [_sup_red(-1.0 + 2.0 * (k / 10.0), 1.0) for k in range(11)]
    piezas.append(tubo_curvo("RelingaInf", pts_inf, 0.012, lados=4, material="cuerda"))

    # 3. Pequeno ovillo abierto de dos lazos cerrados de cuerda recogidos limpiamente en la base.
    lazo_a = [
        u(-0.44 + 0.18 * math.cos(2.0 * math.pi * k / 8), 0.026 + 0.014 * math.sin(4.0 * math.pi * k / 8), 0.36 + 0.10 * math.sin(2.0 * math.pi * k / 8))
        for k in range(8)
    ]
    lazo_b = [
        u(-0.24 + 0.17 * math.cos(2.0 * math.pi * k / 8), 0.036 + 0.018 * math.cos(4.0 * math.pi * k / 8), 0.41 + 0.11 * math.sin(2.0 * math.pi * k / 8))
        for k in range(8)
    ]
    piezas.append(tubo_curvo("OvilloBaseA", lazo_a, 0.011, lados=3, material="red", cerrar=True))
    piezas.append(tubo_curvo("OvilloBaseB", lazo_b, 0.011, lados=3, material="cuerda", cerrar=True))

    # 4. 7 flotadores claramente esfericos/ovalados de corcho (madera) coronando bien visibles sobre la relinga superior.
    perfil_flot = [
        (0.015, -0.048),
        (0.048, -0.026),
        (0.048, 0.026),
        (0.015, 0.048),
    ]
    us_flot = (-0.90, -0.60, -0.30, 0.00, 0.30, 0.60, 0.90)
    for idx, uf in enumerate(us_flot):
        p_c = _sup_red(uf, 0.0) + Vector((0.0, 0.022, 0.042))
        p_a = _sup_red(max(-1.0, uf - 0.08), 0.0)
        p_b = _sup_red(min(1.0, uf + 0.08), 0.0)
        tang = (p_b - p_a).normalized()
        rot_e = Vector((0.0, 0.0, 1.0)).rotation_difference(tang).to_euler("XYZ")
        piezas.append(
            revolucion(
                f"Flotador_{idx}",
                perfil_flot,
                centro=p_c,
                lados=6,
                material="madera",
                rot_deg=tuple(math.degrees(c) for c in rot_e),
            )
        )

    # 5. 6 plomos pequenos de hierro bien visibles en la relinga inferior.
    perfil_plomo = [(0.011, -0.028), (0.028, 0.0), (0.011, 0.028)]
    us_plomo = (-0.82, -0.49, -0.16, 0.16, 0.49, 0.82)
    for idx, up in enumerate(us_plomo):
        p_c = _sup_red(up, 1.0)
        p_a = _sup_red(max(-1.0, up - 0.08), 1.0)
        p_b = _sup_red(min(1.0, up + 0.08), 1.0)
        tang = (p_b - p_a).normalized()
        rot_e = Vector((0.0, 0.0, 1.0)).rotation_difference(tang).to_euler("XYZ")
        piezas.append(
            revolucion(
                f"Plomo_{idx}",
                perfil_plomo,
                centro=p_c,
                lados=5,
                material="hierro",
                rot_deg=tuple(math.degrees(c) for c in rot_e),
            )
        )

    _mano_cohesiva(piezas, amplitud=0.006, frecuencia=2.5, semilla=61, proteger_suelo=True)
    return exportar_modelo(piezas, "Muelle/muelle_red.fbx", max_tris=1500, angulo_arista=50.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 8. FAROL APAGADO (muelle_farol.fbx)
# Segunda pasada: que cabecee. Base pesada irregular en (0, 0, 0), poste
# vencido por el salitre hacia +Z (con leve desvio en X), travesano pequeno
# torcido, cuello exageradamente largo que sube hasta ~3.84 m y se dobla con
# pesadez hacia abajo (ig-is-it-gone.png), tirante unico irregular y lampara
# hexagonal alargada con caperuza suave (ig-luna-y-paraguas.png) inclinada
# ~27 grados mirando hacia el suelo. Sin luz ni brillo.
# ---------------------------------------------------------------------------

def construir_farol():
    limpiar_escena()
    piezas = []

    # 1. Pedestal pesado ligeramente irregular y vencido desde la base (minY = 0.000).
    bm_ped = bmesh.new()
    lados_ped = 8
    # (y, radio, ox, oz)
    niveles_ped = [
        (0.000, 0.245, 0.000, 0.000),
        (0.085, 0.238, 0.003, 0.006),
        (0.140, 0.196, 0.005, 0.011),
        (0.240, 0.168, 0.007, 0.018),
        (0.490, 0.146, 0.011, 0.034),
        (0.545, 0.174, 0.012, 0.038),
        (0.615, 0.122, 0.014, 0.044),
        (0.680, 0.076, 0.016, 0.050),
    ]
    anillos_ped = []
    for idx_n, (py, rad, ox, oz) in enumerate(niveles_ped):
        anillo = []
        for i in range(lados_ped):
            a = 2.0 * math.pi * i / lados_ped
            # Ligera irregularidad de fundicion artesanal; el asiento del suelo queda plano en y = 0.
            r_loc = rad * (1.0 + 0.045 * math.sin(a * 3.0 + idx_n * 0.9) + 0.025 * math.cos(a * 2.0 - 0.5))
            anillo.append(bm_ped.verts.new(u(ox + math.cos(a) * r_loc, py, oz + math.sin(a) * r_loc)))
        anillos_ped.append(anillo)

    for j in range(len(anillos_ped) - 1):
        for i in range(lados_ped):
            ni = (i + 1) % lados_ped
            bm_ped.faces.new((anillos_ped[j][i], anillos_ped[j][ni], anillos_ped[j + 1][ni], anillos_ped[j + 1][i]))
    c_p0 = bm_ped.verts.new(u(0.0, 0.0, 0.0))
    c_p1 = bm_ped.verts.new(u(0.016, 0.685, 0.050))
    for i in range(lados_ped):
        ni = (i + 1) % lados_ped
        bm_ped.faces.new((c_p0, anillos_ped[0][ni], anillos_ped[0][i]))
        bm_ped.faces.new((c_p1, anillos_ped[-1][i], anillos_ped[-1][ni]))
    piezas.append(_malla("PedestalVencido", bm_ped, "hierro"))

    # 2. Poste vencido + cuello exageradamente largo que cabecea (curva fluida sin quiebres facetados).
    #    Nace vencido hacia +Z con leve desvio (~3.5 grados) en X, sube hasta ~3.85 m,
    #    avanza lejos hasta z ~1.35 m y se dobla pesadamente hacia abajo y ligeramente hacia el poste.
    espina = [
        # (x,     y,     z,     radio)
        (0.015, 0.58, 0.045, 0.072),
        (0.032, 0.96, 0.100, 0.058),
        (0.058, 1.42, 0.185, 0.049),
        (0.088, 1.92, 0.290, 0.043),
        (0.120, 2.42, 0.415, 0.038),
        (0.150, 2.86, 0.555, 0.033),
        (0.175, 3.22, 0.705, 0.029),
        (0.194, 3.50, 0.855, 0.026),
        (0.208, 3.70, 0.995, 0.024),
        (0.217, 3.81, 1.120, 0.023),
        (0.222, 3.85, 1.225, 0.022),
        (0.223, 3.83, 1.300, 0.022),
        (0.221, 3.75, 1.348, 0.021),
        (0.217, 3.63, 1.356, 0.021),
        (0.212, 3.49, 1.328, 0.021),
        (0.205, 3.34, 1.272, 0.022),
        (0.197, 3.20, 1.202, 0.026),
    ]
    pts_espina = [u(x, y, z) for x, y, z, _ in espina]
    rads_espina = [r for _, _, _, r in espina]
    piezas.append(tubo_curvo("PosteYCuello", pts_espina, rads_espina, lados=8, material="hierro"))

    # Collarin de transicion alineado al desplome del poste alrededor de y = 2.42 m.
    piezas.append(
        cilindro(
            "CollarinPoste",
            base=u(0.118, 2.38, 0.406),
            alto=0.11,
            radio_inf=0.056,
            radio_sup=0.048,
            lados=8,
            material="hierro",
            rot_deg=(-14.5, 3.5, 0.0),
        )
    )

    # 3. Pequeno travesano torcido a media altura (asimetrico, sin bolas de catalogo).
    pts_trav = [
        u(-0.22, 1.93, 0.285),
        u(-0.04, 1.98, 0.302),
        u(0.095, 2.02, 0.315),
        u(0.22,  2.07, 0.324),
        u(0.34,  2.13, 0.332),
    ]
    piezas.append(tubo_curvo("TravesanoTorcido", pts_trav, [0.015, 0.019, 0.023, 0.018, 0.014], lados=6, material="hierro"))

    # 4. Unico tirante fino de hierro forjado algo irregular bajo la curva del cuello (sin voluta victoriana cursi).
    pts_tirante = [
        u(0.118, 2.36, 0.405),
        u(0.145, 2.68, 0.585),
        u(0.168, 3.00, 0.740),
        u(0.188, 3.34, 0.875),
        u(0.208, 3.68, 0.995),
    ]
    piezas.append(tubo_curvo("TiranteForjado", pts_tirante, 0.015, lados=5, material="hierro"))

    # 5. Lampara hexagonal alargada y levemente asimetrica con caperuza de paraguas
    #    (ig-luna-y-paraguas.png), inclinada ~29 grados mirando hacia el suelo y el poste.
    pivote_u = Vector((0.197, 3.20, 1.202))
    ang_cabeceo = math.radians(29.0)
    ang_ladeo = math.radians(-3.5)
    c_x, s_x = math.cos(ang_cabeceo), math.sin(ang_cabeceo)
    c_z, s_z = math.cos(ang_ladeo), math.sin(ang_ladeo)

    def _p_lampara(lx, ly, lz):
        # Ligera asimetria de mano dibujada en el cuerpo de la lampara.
        # Rota primero en X (+29 deg: -ly cae hacia -Z, mirando al suelo junto al poste) y leve ladeo en Z.
        x1 = lx * c_z - ly * s_z
        y1 = lx * s_z + ly * c_z
        z1 = lz
        y2 = y1 * c_x - z1 * s_x
        z2 = y1 * s_x + z1 * c_x
        return u(pivote_u.x + x1, pivote_u.y + y2, pivote_u.z + z2)

    def _rev_lampara(nombre, perfil_ry, lados, material, tapas=True, asim=0.0):
        bm = bmesh.new()
        filas = []
        for idx_r, (rad, ly) in enumerate(perfil_ry):
            anillo = []
            r_ef = max(rad, 1e-4)
            for i in range(lados):
                a = 2.0 * math.pi * i / lados
                # Leve asimetria organica (borde del sombrero cae algo mas hacia delante +Z).
                escala_a = 1.0 + asim * (0.65 * math.sin(a) + 0.35 * math.cos(a * 2.0 + 0.5))
                dy_a = -0.012 * asim * math.sin(a) if idx_r == len(perfil_ry) - 1 else 0.0
                anillo.append(bm.verts.new(_p_lampara(math.cos(a) * r_ef * escala_a, ly + dy_a, math.sin(a) * r_ef * escala_a)))
            filas.append(anillo)
        for j in range(len(filas) - 1):
            for i in range(lados):
                ni = (i + 1) % lados
                bm.faces.new((filas[j][i], filas[j][ni], filas[j + 1][ni], filas[j + 1][i]))
        if tapas:
            c0 = bm.verts.new(_p_lampara(0.0, perfil_ry[0][1], 0.0))
            c1 = bm.verts.new(_p_lampara(0.0, perfil_ry[-1][1], 0.0))
            for i in range(lados):
                ni = (i + 1) % lados
                bm.faces.new((c0, filas[0][ni], filas[0][i]))
                bm.faces.new((c1, filas[-1][i], filas[-1][ni]))
        return _malla(nombre, bm, material)

    # Caperuza suave curva tipo paraguas (ig-luna-y-paraguas.png) cubriendo la cabeza de la lampara.
    perfil_sombrero = [
        (0.014,  0.045),  # arranque suave en el cuello
        (0.032,  0.000),
        (0.068, -0.052),
        (0.145, -0.102),
        (0.220, -0.152),
        (0.268, -0.200),  # ala ancha curva de paraguas
        (0.244, -0.214),
        (0.148, -0.206),
    ]
    piezas.append(_rev_lampara("CaperuzaParaguas", perfil_sombrero, lados=10, material="hierro", tapas=True, asim=0.07))

    # Aro hexagonal superior bajo la caperuza.
    perfil_aro_sup = [
        (0.132, -0.195),
        (0.156, -0.195),
        (0.156, -0.228),
        (0.132, -0.228),
    ]
    piezas.append(_rev_lampara("AroSupLampara", perfil_aro_sup, lados=6, material="hierro", tapas=False, asim=0.04))

    # Cuerpo hexagonal alargado y ahusado de vidrio apagado (sin luz ni brillo).
    perfil_vidrio = [
        (0.126, -0.220),
        (0.104, -0.430),
        (0.072, -0.655),
    ]
    piezas.append(_rev_lampara("VidrioApagado", perfil_vidrio, lados=6, material="vidrio", tapas=True, asim=0.04))

    # 6 nervios finos de hierro forjado envolviendo las aristas del hexagono.
    for i in range(6):
        a = 2.0 * math.pi * i / 6.0
        escala_a = 1.0 + 0.04 * (0.65 * math.sin(a) + 0.35 * math.cos(a * 2.0 + 0.5))
        p_sup = _p_lampara(math.cos(a) * 0.142 * escala_a, -0.215, math.sin(a) * 0.142 * escala_a)
        p_inf = _p_lampara(math.cos(a) * 0.084 * escala_a, -0.665, math.sin(a) * 0.084 * escala_a)
        piezas.append(liston(f"NervioLampara_{i}", p_sup, p_inf, 0.017, 0.017, material="hierro"))

    # Base hexagonal de hierro y remate inferior afilado apuntando hacia los tablones.
    perfil_base_lamp = [
        (0.098, -0.650),
        (0.082, -0.688),
        (0.044, -0.728),
        (0.016, -0.775),
        (0.005, -0.815),
    ]
    piezas.append(_rev_lampara("BaseLampara", perfil_base_lamp, lados=6, material="hierro", tapas=True, asim=0.03))

    # Pulso suave de mano dibujada respetando el apoyo exacto en el suelo.
    _mano_cohesiva(piezas, amplitud=0.005, frecuencia=1.5, semilla=79, proteger_suelo=True)
    return exportar_modelo(piezas, "Muelle/muelle_farol.fbx", max_tris=1500, angulo_arista=46.0, apoyar_suelo=True)


def generar_segunda_pasada():
    """Exporta unicamente las 3 piezas redisenadas de la segunda pasada (barco, almacen y farol)."""
    constructores = [
        ("barco", construir_barco),
        ("almacen", construir_almacen),
        ("farol", construir_farol),
    ]
    total_tris = 0
    for nombre, fn in constructores:
        tris = fn()
        total_tris += tris
    print(f"[Muelle - 2a pasada] 3 modelos exportados (barco, almacen, farol). Suma: {total_tris} triangulos.")
    return total_tris


def main():
    constructores = [
        ("barco", construir_barco),
        ("almacen", construir_almacen),
        ("bolardo", construir_bolardo),
        ("pilote", construir_pilote),
        ("tablones", construir_tablones),
        ("cajas", construir_cajas),
        ("red", construir_red),
        ("farol", construir_farol),
    ]
    total_tris = 0
    for nombre, fn in constructores:
        tris = fn()
        total_tris += tris
    print(f"[Muelle] 8 modelos exportados correctamente. Suma total: {total_tris} triangulos.")


if __name__ == "__main__":
    main()
