"""Genera los modelos arquitectónicos y de ambiente del Mundo 2 (Almacenes del muelle):
  1. Mundo2/almacen_portico_nave.fbx  — Pórtico modular de Nave Alta (12 m luz x 13.4 m alto), pilastras de piedra,
                                         cercha de madera pesada, tirantes de hierro y linternón de luz cenital.
  2. Mundo2/almacen_muelle_carga.fbx  — Módulo de muelle de carga (6 m ancho x 4.7 m alto) con defensa de madera,
                                         marquesina en voladizo y viga pescante con polea.
  3. Mundo2/almacen_grua_puerto.fbx   — Grúa portuaria de celosía de 19 m para el horizonte (pórtico, caseta, pluma, gancho).
  4. Mundo2/almacen_monticulo_sal.fbx — Montículo de sal marina con pala de madera, sacos de salmuera y barril.

Referencias visuales:
  - ig-city-lights.png: frentes portuarios escalonados, torres y grúas del muelle.
  - ig-girasol.png: siluetas con leve desplome manual y hastiales claros.
  - ig-paisaje-cuerpo.png: lomas suaves y terrazas de sal y tierra.

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo2/arquitectura.py
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun_m2 import (  # noqa: E402
    caja_u,
    cilindro,
    esfera_organica,
    exportar_modelo,
    limpiar_escena,
    liston_u,
    mano_cohesiva,
    prisma_perfil,
    rotar_y_unity,
    rotar_z_unity,
    tubo_curvo,
    u,
)


# ---------------------------------------------------------------------------
# 1. PÓRTICO DE NAVE ALTA DE ALMACÉN (almacen_portico_nave.fbx)
#    Distinto del Mercado de Hierro: mampostería masiva + cercha de madera
#    (pendolón y tornapuntas) + linternón elevado de ventilación / luz de media mañana.
#    Luz libre interior: 11.2 m (pilastras en x = +-6.0 m), altura total 13.4 m.
# ---------------------------------------------------------------------------

def construir_portico_nave():
    limpiar_escena()
    piezas = []

    h_muro = 8.40
    h_cumbre = 11.80
    x_pilar = 6.00

    # 1. Dos pilastras gruesas de mampostería con zócalo de piedra, contrafuertes y ménsulas de apoyo.
    for sx, nom in ((-1.0, "Izq"), (1.0, "Der")):
        px = sx * x_pilar
        piezas.append(caja_u(f"ZocaloPilar_{nom}", px, 0.70, 0.0, 1.32, 1.40, 1.18, material="piedra"))
        piezas.append(caja_u(f"Pilastra_{nom}", px, 4.90, 0.0, 1.04, 7.00, 0.92, material="piedra_clara"))
        piezas.append(caja_u(f"Contrafuerte_{nom}", px + sx * 0.62, 2.60, 0.0, 0.44, 5.20, 0.68, material="piedra"))
        piezas.append(caja_u(f"CapitelPiedra_{nom}", px, h_muro + 0.16, 0.0, 1.24, 0.34, 1.08, material="piedra"))
        # Jabalcón pesado de madera oscura transfiriendo carga del tirante a la pilastra.
        piezas.append(
            liston_u(
                f"Jabalcon_{nom}",
                (px - sx * 0.46, 6.25, 0.0),
                (px - sx * 2.35, h_muro + 0.05, 0.0),
                ancho=0.28,
                alto=0.30,
                material="madera_oscura",
            )
        )

    # 2. Gran cercha de madera portuaria (tirante inferior, dos pares inclinados, pendolón, puente y tornapuntas).
    piezas.append(caja_u("TiranteMadera", 0.0, h_muro + 0.14, 0.0, 11.40, 0.34, 0.34, material="madera_oscura"))
    # Dos pares inclinados volando ligeramente fuera de las pilastras como alero portuario.
    piezas.append(liston_u("ParIzq", (-6.90, h_muro - 0.16, 0.0), (0.0, h_cumbre, 0.0), ancho=0.32, alto=0.36, material="madera_oscura"))
    piezas.append(liston_u("ParDer", (6.90, h_muro - 0.16, 0.0), (0.0, h_cumbre, 0.0), ancho=0.32, alto=0.36, material="madera_oscura"))
    # Pendolón central y barra puente intermedia.
    piezas.append(liston_u("PendolonCentral", (0.0, h_muro + 0.18, 0.0), (0.0, h_cumbre - 0.10, 0.0), ancho=0.24, alto=0.28, material="madera_oscura"))
    piezas.append(caja_u("VigaPuenteCercha", 0.0, 10.10, 0.0, 5.60, 0.24, 0.26, material="madera"))

    # Montantes y tornapuntas simétricos + pletinas / tirantes de hierro forjado.
    for sx, nom in ((-1.0, "Izq"), (1.0, "Der")):
        piezas.append(
            liston_u(
                f"TornapuntaCentro_{nom}",
                (0.0, h_muro + 0.32, 0.0),
                (sx * 2.55, 10.15, 0.0),
                ancho=0.20,
                alto=0.22,
                material="madera",
            )
        )
        piezas.append(
            liston_u(
                f"TiranteHierro_{nom}",
                (sx * 2.85, h_muro + 0.16, 0.0),
                (sx * 2.85, 10.22, 0.0),
                ancho=0.07,
                alto=0.07,
                material="hierro",
            )
        )
        piezas.append(
            liston_u(
                f"TornapuntaExt_{nom}",
                (sx * 2.85, h_muro + 0.24, 0.0),
                (sx * 4.55, 9.25, 0.0),
                ancho=0.18,
                alto=0.20,
                material="madera",
            )
        )
    # Abrazadera de hierro en el pie del pendolón y en la cumbrera.
    piezas.append(caja_u("EstriboPendolon", 0.0, h_muro + 0.22, 0.0, 0.38, 0.56, 0.40, material="hierro"))
    piezas.append(caja_u("PlacaCumbrera", 0.0, h_cumbre - 0.12, 0.0, 0.52, 0.42, 0.40, material="hierro"))

    # 3. Linternón elevado de ventilación y luz de media mañana (altura hasta 13.40 m).
    for sx, nom in ((-1.0, "Izq"), (1.0, "Der")):
        piezas.append(caja_u(f"PosteLinternon_{nom}", sx * 1.45, 12.10, 0.0, 0.18, 1.48, 0.22, material="hierro"))
    piezas.append(liston_u("FaldonLintIzq", (-1.85, 12.70, 0.0), (0.0, 13.40, 0.0), ancho=0.20, alto=0.26, material="hierro"))
    piezas.append(liston_u("FaldonLintDer", (1.85, 12.70, 0.0), (0.0, 13.40, 0.0), ancho=0.20, alto=0.26, material="hierro"))

    mano_cohesiva(piezas, amplitud=0.015, frecuencia=0.75, semilla=71, proteger_suelo=True, inclinar_xy=(0.006, 0.0))
    return exportar_modelo(piezas, "Mundo2/almacen_portico_nave.fbx", max_tris=2400, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 2. MÓDULO DE MUELLE DE CARGA (almacen_muelle_carga.fbx)
#    Frente de muelle de carga en voladizo (6.0 m ancho X, 4.75 m alto Y, 3.6 m fondo Z):
#    defensa de madera pesada al borde del cantil, postes con jabalcones, marquesina
#    inclinada de carga y viga pescante con polea de hierro. Mira hacia +Z Unity.
# ---------------------------------------------------------------------------

def construir_muelle_carga():
    limpiar_escena()
    piezas = []

    # 1. Defensa de borde de carga + durmientes transversales que anclan el muelle a los postes.
    piezas.append(caja_u("DefensaBorde", 0.0, 0.16, 1.55, 6.00, 0.32, 0.32, material="madera_oscura"))
    for sx in (-2.45, 0.0, 2.45):
        piezas.append(caja_u(f"DurmienteMuelle_{sx:.1f}", sx, 0.08, 0.15, 0.24, 0.16, 2.86, material="madera_oscura"))
    for sx in (-2.55, 0.0, 2.55):
        piezas.append(caja_u(f"ChapaDefensa_{sx:.1f}", sx, 0.16, 1.72, 0.36, 0.30, 0.05, material="hierro"))

    # 2. Dos postes traseros altos de madera y hierro + travesaño longitudinal de soporte.
    for sx, nom in ((-2.45, "Izq"), (2.45, "Der")):
        piezas.append(caja_u(f"BasaPoste_{nom}", sx, 0.24, -1.25, 0.42, 0.48, 0.42, material="piedra"))
        piezas.append(caja_u(f"PosteCarga_{nom}", sx, 2.20, -1.25, 0.26, 3.92, 0.26, material="madera_oscura"))
        # Gran escuadra en voladizo hacia +Z sosteniendo la marquesina sobre la zona de carga.
        piezas.append(
            liston_u(
                f"TiranteMarquesina_{nom}",
                (sx, 2.75, -1.16),
                (sx, 3.62, 1.25),
                ancho=0.16,
                alto=0.20,
                material="madera_oscura",
            )
        )
        piezas.append(
            liston_u(
                f"TensorHierro_{nom}",
                (sx, 4.22, -1.20),
                (sx, 3.62, 1.28),
                ancho=0.06,
                alto=0.06,
                material="hierro",
            )
        )

    piezas.append(caja_u("VigaCorreaTrasera", 0.0, 4.18, -1.22, 6.00, 0.22, 0.22, material="madera_oscura"))
    piezas.append(caja_u("VigaCorreaFrente", 0.0, 3.58, 1.32, 6.00, 0.18, 0.18, material="madera_oscura"))

    # 3. Cubierta inclinada de chapa nervada de hierro sobre el muelle de carga.
    perfil_techo = [
        (-1.45, 4.30),
        (1.62, 3.54),
        (1.62, 3.68),
        (-1.45, 4.44),
    ]
    piezas.append(prisma_perfil("CubiertaMarquesina", perfil_techo, largo=6.00, eje="X", centro=u(0.0, 0.0, 0.0), material="hierro"))
    # Cinco nervios de chapa visibles a lo largo del faldón.
    for k in range(5):
        nx = -2.40 + k * 1.20
        piezas.append(liston_u(f"NervioMarq_{k}", (nx, 4.45, -1.42), (nx, 3.69, 1.58), ancho=0.075, alto=0.065, material="hierro"))

    # 4. Viga pescante central sobresaliendo hacia el canal (+Z) con rueda de polea y cable corto.
    piezas.append(caja_u("VigaPescanteMuelle", 0.0, 4.38, 0.42, 0.22, 0.24, 3.55, material="madera_oscura"))
    piezas.append(caja_u("HorquillaPescante", 0.0, 4.12, 2.02, 0.16, 0.42, 0.16, material="hierro"))
    piezas.append(
        cilindro(
            "PoleaMuelle",
            base=u(-0.07, 3.86, 2.02),
            alto=0.14,
            radio_inf=0.26,
            radio_sup=0.26,
            lados=10,
            material="hierro",
            rot_deg=(0.0, 90.0, 0.0),
        )
    )
    piezas.append(
        tubo_curvo(
            "CuerdaMuelle",
            [u(0.0, 3.86, 2.24), u(0.0, 3.10, 2.22), u(0.03, 2.45, 2.20)],
            0.032,
            lados=5,
            material="cuerda",
        )
    )

    mano_cohesiva(piezas, amplitud=0.010, frecuencia=1.1, semilla=79, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_muelle_carga.fbx", max_tris=1600, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 3. GRÚA PORTUARIA DE CELOSÍA (almacen_grua_puerto.fbx)
#    Hito vertical del horizonte (19.5 m alto): pórtico de cuatro patas sobre rieles,
#    caseta de operador con visera, pluma inclinada en celosía larga, contrapeso
#    trasero y gancho suspendido. Inspirada en el frente portuario de ig-city-lights.png.
# ---------------------------------------------------------------------------

def construir_grua_puerto():
    limpiar_escena()
    piezas = []

    # 1. Cuatro patas inclinadas del pórtico sobre dos vigas de rodadura (ancho 5.2 m, fondo 4.4 m, altura 5.8 m).
    for sx in (-1.0, 1.0):
        piezas.append(caja_u(f"VigaRiel_{int(sx)}", sx * 2.50, 0.24, 0.0, 0.56, 0.48, 5.20, material="hierro"))
        for sz in (-1.0, 1.0):
            piezas.append(
                liston_u(
                    f"PataPortico_{int(sx)}_{int(sz)}",
                    (sx * 2.45, 0.42, sz * 2.15),
                    (sx * 1.45, 5.80, sz * 1.35),
                    ancho=0.28,
                    alto=0.28,
                    material="hierro",
                )
            )
    # Vigas de coronación del pórtico y plataforma giratoria.
    piezas.append(caja_u("CoronaPortico", 0.0, 5.95, 0.0, 3.50, 0.42, 3.20, material="hierro"))
    # Riostras en cruz en los costados del pórtico.
    for sx in (-1.0, 1.0):
        piezas.append(liston_u(f"RiostraA_{int(sx)}", (sx * 2.30, 1.2, -1.95), (sx * 1.65, 5.3, 1.35), 0.14, 0.14, material="hierro"))
        piezas.append(liston_u(f"RiostraB_{int(sx)}", (sx * 2.30, 1.2, 1.95), (sx * 1.65, 5.3, -1.35), 0.14, 0.14, material="hierro"))

    # 2. Tambor giratorio, caseta de hierro/madera con ventanal y contrapeso trasero (-X).
    piezas.append(cilindro("TamborGiro", u(0.0, 6.14, 0.0), 0.62, 1.35, 1.35, lados=10, material="hierro"))
    piezas.append(caja_u("CasetaGrua", -0.35, 8.20, 0.0, 3.80, 2.95, 2.45, material="piedra"))
    piezas.append(caja_u("TechoCasetaGrua", -0.25, 9.78, 0.0, 4.25, 0.24, 2.70, material="hierro"))
    piezas.append(caja_u("VentanalCaseta", 1.56, 8.55, 0.0, 0.14, 1.05, 1.78, material="vidrio"))
    # Bloque de contrapeso masivo a la espalda (-X).
    piezas.append(caja_u("ContrapesoGrua", -2.85, 7.65, 0.0, 1.55, 1.85, 2.20, material="hierro"))

    # 3. Caballete superior (torreta de cables sobre la caseta) hasta y = 13.8 m.
    for sz in (-0.95, 0.95):
        piezas.append(liston_u(f"TorretaFrente_{sz:.1f}", (0.85, 9.75, sz), (-0.45, 13.75, sz * 0.55), 0.20, 0.20, material="hierro"))
        piezas.append(liston_u(f"TorretaAtras_{sz:.1f}", (-2.15, 9.75, sz), (-0.45, 13.75, sz * 0.55), 0.20, 0.20, material="hierro"))
    piezas.append(caja_u("CabezalTorreta", -0.45, 13.82, 0.0, 0.62, 0.42, 1.45, material="hierro"))

    # 4. Gran pluma inclinada en celosía proyectada hacia +X (de (1.2, 7.2) a (9.8, 19.2)).
    n_tramos = 7
    p0 = (1.15, 7.35)
    p1 = (9.65, 19.15)
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    L = math.hypot(dx, dy)
    nx, ny = -dy / L, dx / L  # normal perpendicular en el plano XY

    def _cordon(frac, lado_n, lado_z):
        # La pluma se estrecha elegantemente hacia la punta.
        alto_p = 0.64 * (1.0 - 0.52 * frac)
        ancho_z = 0.72 * (1.0 - 0.48 * frac)
        return (
            p0[0] + dx * frac + nx * lado_n * alto_p,
            p0[1] + dy * frac + ny * lado_n * alto_p,
            lado_z * ancho_z,
        )

    for ln, n_nom in ((-1.0, "Inf"), (1.0, "Sup")):
        for lz, z_nom in ((-1.0, "B"), (1.0, "E")):
            piezas.append(
                liston_u(
                    f"CordonPluma_{n_nom}_{z_nom}",
                    _cordon(0.0, ln, lz),
                    _cordon(1.0, ln, lz),
                    ancho=0.14,
                    alto=0.14,
                    material="hierro",
                )
            )

    # Diagonales Warren en los dos costados de la pluma + travesaños.
    for i in range(n_tramos):
        f0 = i / n_tramos
        f1 = (i + 1) / n_tramos
        par = (i % 2 == 0)
        for lz in (-1.0, 1.0):
            a = _cordon(f0, -1.0 if par else 1.0, lz)
            b = _cordon(f1, 1.0 if par else -1.0, lz)
            piezas.append(liston_u(f"DiagPluma_{i}_{int(lz)}", a, b, 0.085, 0.085, material="hierro"))
        # Travesaño de amarre cada dos tramos.
        if i % 2 == 1:
            piezas.append(liston_u(f"TravSup_{i}", _cordon(f0, 1.0, -1.0), _cordon(f0, 1.0, 1.0), 0.09, 0.09, material="hierro"))
            piezas.append(liston_u(f"TravInf_{i}", _cordon(f0, -1.0, -1.0), _cordon(f0, -1.0, 1.0), 0.09, 0.09, material="hierro"))

    # Polea de punta + tirantes de cable desde la torreta + gancho suspendido.
    piezas.append(
        cilindro(
            "PoleaPuntaGrua",
            base=u(9.75, 19.20, -0.18),
            alto=0.36,
            radio_inf=0.46,
            radio_sup=0.46,
            lados=10,
            material="hierro",
            rot_deg=(-90.0, 0.0, 0.0),
        )
    )
    for sz in (-0.42, 0.42):
        piezas.append(liston_u(f"TirantePluma_{sz:.1f}", (-0.45, 13.85, sz), (9.55, 19.20, sz * 0.65), 0.055, 0.055, material="cuerda"))
    piezas.append(liston_u("CableCargaGrua", (9.85, 18.95, 0.0), (9.85, 9.60, 0.0), 0.055, 0.055, material="cuerda"))
    piezas.append(caja_u("PastecaGrua", 9.85, 9.35, 0.0, 0.42, 0.62, 0.28, material="hierro"))
    pts_g = [u(9.85, 9.05, 0.0), u(9.85, 8.55, 0.14), u(9.85, 8.32, -0.06), u(9.85, 8.58, -0.24)]
    piezas.append(tubo_curvo("GanchoGrua", pts_g, 0.075, lados=5, material="hierro"))

    mano_cohesiva(piezas, amplitud=0.025, frecuencia=0.35, semilla=83, proteger_suelo=True, inclinar_xy=(0.008, 0.004))
    return exportar_modelo(piezas, "Mundo2/almacen_grua_puerto.fbx", max_tris=2400, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 4. MONTÍCULO DE SAL, PALA Y BARRIL (almacen_monticulo_sal.fbx)
#    Da cuerpo material al «polvo y sal» de los almacenes: cúmulo cónico facetado
#    de sal blanca, pala de estiba clavada en la ladera, barril zunchado y dos sacos.
#    Huella ~2.45 x 1.38 x 1.92 m.
# ---------------------------------------------------------------------------

def construir_monticulo_sal():
    limpiar_escena()
    piezas = []

    # 1. Montículo cónico derramado de sal marina con falda plana asentada en y=0 (sin aspecto de bola).
    import bmesh
    bm_sal = bmesh.new()
    lados_sal = 14
    niveles_sal = [
        (0.00, 1.02, 0.88),
        (0.18, 0.80, 0.68),
        (0.42, 0.56, 0.48),
        (0.68, 0.30, 0.26),
        (0.86, 0.10, 0.09),
    ]
    anillos_sal = []
    for fy, rx, rz in niveles_sal:
        anillo = []
        for i in range(lados_sal):
            a = 2.0 * math.pi * i / lados_sal
            ond = 1.0 + 0.11 * math.sin(a * 3.0 + fy * 4.0) + 0.06 * math.cos(a * 5.0 - 0.7)
            px = -0.22 + math.cos(a) * rx * ond
            pz = 0.02 + math.sin(a) * rz * ond
            anillo.append(bm_sal.verts.new(u(px, fy, pz)))
        anillos_sal.append(anillo)
    for j in range(len(anillos_sal) - 1):
        for i in range(lados_sal):
            ni = (i + 1) % lados_sal
            bm_sal.faces.new((anillos_sal[j][i], anillos_sal[j][ni], anillos_sal[j + 1][ni], anillos_sal[j + 1][i]))
    c_inf = bm_sal.verts.new(u(-0.22, 0.0, 0.02))
    c_sup = bm_sal.verts.new(u(-0.22, 0.90, 0.02))
    for i in range(lados_sal):
        ni = (i + 1) % lados_sal
        bm_sal.faces.new((c_inf, anillos_sal[0][ni], anillos_sal[0][i]))
        bm_sal.faces.new((c_sup, anillos_sal[-1][i], anillos_sal[-1][ni]))
    from comun_m2 import malla_bm
    piezas.append(malla_bm("MontonSalPrincipal", bm_sal, "sal"))

    bm_sal2 = bmesh.new()
    anillos_s2 = []
    for fy, rx, rz in [(0.00, 0.56, 0.50), (0.16, 0.38, 0.34), (0.34, 0.14, 0.12)]:
        anillo = []
        for i in range(10):
            a = 2.0 * math.pi * i / 10
            ond = 1.0 + 0.10 * math.cos(a * 3.0 + 1.1)
            anillo.append(bm_sal2.verts.new(u(0.36 + math.cos(a) * rx * ond, fy, 0.36 + math.sin(a) * rz * ond)))
        anillos_s2.append(anillo)
    for j in range(len(anillos_s2) - 1):
        for i in range(10):
            ni = (i + 1) % 10
            bm_sal2.faces.new((anillos_s2[j][i], anillos_s2[j][ni], anillos_s2[j + 1][ni], anillos_s2[j + 1][i]))
    c2_inf = bm_sal2.verts.new(u(0.36, 0.0, 0.36))
    c2_sup = bm_sal2.verts.new(u(0.36, 0.38, 0.36))
    for i in range(10):
        ni = (i + 1) % 10
        bm_sal2.faces.new((c2_inf, anillos_s2[0][ni], anillos_s2[0][i]))
        bm_sal2.faces.new((c2_sup, anillos_s2[-1][i], anillos_s2[-1][ni]))
    piezas.append(malla_bm("MontonSalSecundario", bm_sal2, "sal"))

    # 2. Pala de madera y hierro clavada en sesgo dentro del montículo de sal.
    piezas.append(liston_u("MangoPala", (-0.18, 0.55, 0.14), (0.28, 1.34, 0.34), ancho=0.055, alto=0.055, material="madera"))
    piezas.append(caja_u("EmpunaduraPala", 0.29, 1.36, 0.35, 0.22, 0.06, 0.06, material="madera_oscura"))
    hoja = caja_u("HojaPala", -0.25, 0.46, 0.10, 0.30, 0.04, 0.34, material="hierro")
    rotar_z_unity(hoja, (-0.25, 0.46, 0.10), -34.0)
    piezas.append(hoja)

    # 3. Barril de salazón con tres aros de hierro a la derecha (+X).
    piezas.append(cilindro("BarrilCuerpo", u(0.84, 0.0, -0.22), 0.94, 0.34, 0.34, lados=12, anillos=2, material="madera_oscura"))
    for hy in (0.14, 0.48, 0.80):
        piezas.append(cilindro(f"AroBarril_{hy:.1f}", u(0.84, hy, -0.22), 0.055, 0.362, 0.362, lados=12, material="hierro", tapas=False))
    # Costra de sal derramada sobre la tapa del barril.
    piezas.append(esfera_organica("SalSobreBarril", u(0.84, 0.96, -0.22), (0.24, 0.22, 0.06), seg_u=8, seg_v=4, material="sal", ruido=0.14, semilla=103))

    # 4. Saco de arpillera desplomado al lado izquierdo (-X).
    piezas.append(
        esfera_organica(
            "SacoSalA",
            centro=u(-0.98, 0.24, 0.34),
            radios=(0.36, 0.26, 0.24),
            seg_u=10,
            seg_v=5,
            material="saco",
            ruido=0.12,
            semilla=107,
        )
    )

    mano_cohesiva(piezas, amplitud=0.008, frecuencia=1.7, semilla=113, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_monticulo_sal.fbx", max_tris=1200, angulo_arista=48.0, apoyar_suelo=True)


def main():
    construir_portico_nave()
    construir_muelle_carga()
    construir_grua_puerto()
    construir_monticulo_sal()


if __name__ == "__main__":
    main()
