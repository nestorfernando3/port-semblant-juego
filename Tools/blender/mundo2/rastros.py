"""Genera los 5 modelos de rastro reconocible del Mundo 2 (Almacenes del muelle):
  1. Mundo2/almacen_derrame_melaza.fbx  — Barrilillo volcado con charco espeso y lenguas viscosas de melaza.
  2. Mundo2/almacen_rastro_sal.fbx      — Esquina de saco rasgada derramando cristales y reguero blanco de sal.
  3. Mundo2/almacen_rastro_tierra.fbx   — Terrones de tierra roja, listón roto y surcos arrastrados.
  4. Mundo2/almacen_rastro_cafe.fbx     — Reguero de polvo de café y granos con una MANO ABIERTA marcada en el polvo.
  5. Mundo2/almacen_rastro_escarcha.fbx — Bloques partidos de hielo y estela de escarcha y salmuera.

Cada rastro apunta hacia +X Unity (cuando se rota 180° en los signos, apunta hacia +X mundo)
para que la vista siga la dirección de la huella sin ayuda.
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
    mano_cohesiva,
    prisma_perfil,
    rotar_x_unity,
    rotar_y_unity,
    rotar_z_unity,
    tubo_curvo,
    u,
)


# ---------------------------------------------------------------------------
# 1. DERRAME DE MELAZA (almacen_derrame_melaza.fbx)
#    Barrilillo inclinado de duelas y aros de hierro derramando un charco
#    oscuro y espeso con lenguas viscosas alargadas hacia +X.
# ---------------------------------------------------------------------------

def construir_derrame_melaza():
    limpiar_escena()
    piezas = []

    # Barrilillo pequeño tumbado horizontalmente sobre el suelo (-X = -0.58..-0.04), boca abierta hacia +X.
    barril = cilindro("BarrilMelaza", u(-0.62, 0.21, -0.04), 0.56, 0.19, 0.21, lados=10, material="madera_oscura", rot_deg=(0.0, 84.0, 0.0))
    rotar_y_unity(barril, (-0.34, 0.21, -0.04), 12.0)
    piezas.append(barril)
    for k, bx in enumerate((-0.52, -0.22)):
        aro = cilindro(f"AroBarril_{k}", u(bx, 0.21, -0.04), 0.045, 0.218, 0.218, lados=10, material="hierro", rot_deg=(0.0, 84.0, 0.0))
        rotar_y_unity(aro, (-0.34, 0.21, -0.04), 12.0)
        piezas.append(aro)
    # Tapón de madera caído a un lado.
    piezas.append(cilindro("TaponMadera", u(-0.08, 0.06, -0.28), 0.11, 0.045, 0.055, lados=8, material="madera", rot_deg=(0.0, 78.0, 22.0)))

    # Chorro espeso saliendo de la boca del barril y extendiéndose en lenguas viscosas hacia +X.
    perfil_charco = [
        (-0.22, -0.14), (-0.02, -0.28), (0.22, -0.22), (0.48, -0.26),
        (0.76, -0.12), (0.86, 0.02), (0.68, 0.14), (0.40, 0.26),
        (0.12, 0.24), (-0.14, 0.18), (-0.28, 0.04),
    ]
    piezas.append(prisma_perfil("CharcoMelaza", perfil_charco, largo=0.052, eje="Z", centro=u(0.05, 0.028, 0.02), material="melaza"))

    # Lenguas gruesas en relieve y goterones adelantados señalando +X.
    piezas.append(
        tubo_curvo(
            "LenguaMelazaA",
            [u(-0.18, 0.14, -0.02), u(0.08, 0.06, 0.02), u(0.46, 0.045, 0.05), u(0.84, 0.035, 0.02)],
            [0.075, 0.085, 0.065, 0.035],
            lados=6,
            material="melaza",
        )
    )
    piezas.append(
        esfera_organica("GoteronMelaza1", centro=u(0.96, 0.028, 0.08), radios=(0.12, 0.07, 0.030), seg_u=8, seg_v=4, material="melaza", ruido=0.14, semilla=5)
    )
    piezas.append(
        esfera_organica("GoteronMelaza2", centro=u(0.70, 0.026, -0.22), radios=(0.09, 0.065, 0.026), seg_u=8, seg_v=4, material="melaza", ruido=0.14, semilla=9)
    )

    mano_cohesiva(piezas, amplitud=0.006, frecuencia=3.2, semilla=19, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_derrame_melaza.fbx", max_tris=1200, angulo_arista=48.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 2. RASTRO DE SAL MARINA (almacen_rastro_sal.fbx)
#    Esquina de saco rasgado derramando crestas y bloques cristalinos blancos
#    de sal en un abanico que apunta hacia +X.
# ---------------------------------------------------------------------------

def construir_rastro_sal():
    limpiar_escena()
    piezas = []

    # Esquina de arpillera caída al lado izquierdo (-X = -0.36) con la boca abierta.
    piezas.append(
        esfera_organica("BolsaSalRota", centro=u(-0.38, 0.15, -0.04), radios=(0.28, 0.22, 0.16), seg_u=10, seg_v=5, material="saco", ruido=0.12, semilla=3)
    )
    piezas.append(
        tubo_curvo("CuerdaSacoSal", [u(-0.56, 0.14, -0.18), u(-0.40, 0.24, -0.18), u(-0.24, 0.16, -0.08)], 0.022, lados=5, material="cuerda")
    )

    # Reguero cristalino blanco saliendo de la bolsa en dirección +X.
    perfil_reguero = [
        (-0.22, -0.18), (0.08, -0.30), (0.44, -0.24), (0.82, -0.10),
        (0.92, 0.04), (0.64, 0.22), (0.24, 0.28), (-0.16, 0.20),
    ]
    piezas.append(prisma_perfil("BaseRegueroSal", perfil_reguero, largo=0.045, eje="Z", centro=u(0.05, 0.024, 0.02), material="sal"))

    # Montículos cónicos facetados y cristales cúbicos de sal marina (lectura mineral inconfundible).
    piezas.append(cilindro("ConoSalPrincipal", u(-0.04, 0.02, 0.02), 0.34, 0.34, 0.04, lados=7, material="sal"))
    piezas.append(cilindro("ConoSalMedio", u(0.32, 0.02, -0.06), 0.22, 0.24, 0.03, lados=6, material="sal"))
    piezas.append(cilindro("ConoSalPunta", u(0.62, 0.02, 0.06), 0.14, 0.16, 0.025, lados=6, material="sal"))

    cristales = [
        (0.18, 0.09, 0.20, 0.12, 0.11, 0.11, (14.0, 22.0, -8.0)),
        (0.46, 0.08, 0.16, 0.11, 0.10, 0.10, (-10.0, 38.0, 12.0)),
        (0.78, 0.06, -0.04, 0.09, 0.08, 0.09, (8.0, -24.0, 6.0)),
        (0.94, 0.05, 0.08, 0.075, 0.07, 0.075, (12.0, 18.0, -10.0)),
    ]
    for idx, (cx, cy, cz, sx, sy, sz, rot) in enumerate(cristales):
        piezas.append(caja_u(f"CristalSal_{idx}", cx, cy, cz, sx, sy, sz, material="sal", rot_deg=rot))

    mano_cohesiva(piezas, amplitud=0.005, frecuencia=3.8, semilla=27, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_rastro_sal.fbx", max_tris=1100, angulo_arista=36.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 3. RASTRO DE TIERRA ROJA (almacen_rastro_tierra.fbx)
#    Terrones de tierra roja de ladera, listones astillados de caja y surcos
#    de arrastre señalando hacia +X.
# ---------------------------------------------------------------------------

def construir_rastro_tierra():
    limpiar_escena()
    piezas = []

    # Dos tablones rotos de caja de estiba manchados de tierra roja.
    t1 = caja_u("TablonRotoA", -0.26, 0.045, -0.14, 0.62, 0.045, 0.14, material="madera_oscura")
    rotar_y_unity(t1, (-0.26, 0.045, -0.14), -18.0)
    rotar_z_unity(t1, (-0.26, 0.045, -0.14), 6.0)
    piezas.append(t1)

    t2 = caja_u("TablonRotoB", 0.16, 0.035, 0.22, 0.48, 0.04, 0.12, material="madera")
    rotar_y_unity(t2, (0.16, 0.035, 0.22), 24.0)
    piezas.append(t2)

    # Estela principal de polvo de tierra roja arrastrado en dirección +X.
    perfil_tierra = [
        (-0.46, -0.18), (-0.10, -0.28), (0.34, -0.24), (0.78, -0.12),
        (0.92, 0.02), (0.72, 0.18), (0.28, 0.24), (-0.22, 0.22),
    ]
    piezas.append(prisma_perfil("PolvoTierraRoja", perfil_tierra, largo=0.046, eje="Z", centro=u(0.02, 0.024, 0.0), material="tierra_roja"))

    # Terrones escarpados de tierra roja (siluetas angulosas) y dos surcos paralelos de arrastre.
    terrones = [
        (-0.18, 0.14, 0.04, 0.24, 0.20, 0.16, 11),
        (0.14, 0.12, -0.08, 0.20, 0.16, 0.14, 17),
        (0.42, 0.10, 0.06, 0.16, 0.14, 0.12, 23),
        (0.68, 0.08, -0.04, 0.13, 0.11, 0.09, 29),
        (0.88, 0.06, 0.04, 0.09, 0.08, 0.07, 37),
    ]
    for idx, (tx, ty, tz, rx, rz, ry, sem) in enumerate(terrones):
        piezas.append(
            esfera_organica(f"Terron_{idx}", centro=u(tx, ty, tz), radios=(rx, rz, ry), seg_u=7, seg_v=4, material="tierra_roja", ruido=0.22, semilla=sem)
        )

    mano_cohesiva(piezas, amplitud=0.006, frecuencia=3.4, semilla=33, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_rastro_tierra.fbx", max_tris=1100, angulo_arista=40.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 4. RASTRO DE POLVO DE CAFÉ CON LA MANO MARCADA (almacen_rastro_cafe.fbx)
#    Cama clara de polvo y arpillera/harina de café en el suelo con una MANO
#    ABIERTA esculpida en contraste oscuro encima, rodeada de granos tostados
#    que señalan hacia +X (la báscula).
# ---------------------------------------------------------------------------

def construir_rastro_cafe():
    limpiar_escena()
    piezas = []

    # Cama alargada de polvo derramado en tono ocre-saco (claro para que la mano oscura resalte al instante).
    perfil_polvo = [
        (-0.56, -0.24), (-0.18, -0.38), (0.28, -0.34), (0.72, -0.18),
        (0.92, 0.00), (0.70, 0.22), (0.26, 0.34), (-0.22, 0.36), (-0.58, 0.16),
    ]
    piezas.append(prisma_perfil("CamaPolvoCafe", perfil_polvo, largo=0.040, eje="Z", centro=u(0.0, 0.020, 0.0), material="saco"))

    # Borde exterior de tierra roja del cafetal.
    piezas.append(
        esfera_organica("HaloTierraCafe", centro=u(-0.34, 0.032, 0.22), radios=(0.24, 0.18, 0.032), seg_u=8, seg_v=4, material="tierra_roja", ruido=0.14, semilla=7)
    )

    # MANO ABIERTA MARCADA EN EL POLVO (orientada apuntando hacia +X, en dirección a la báscula).
    # Palma grande en relieve oscuro (marca_mano) + cinco dedos abiertos muy legibles desde arriba.
    y_h = 0.056
    xm, zm = -0.06, 0.0
    piezas.append(
        esfera_organica("HuellaManoPalma", centro=u(xm, y_h, zm), radios=(0.175, 0.165, 0.032), seg_u=10, seg_v=5, material="marca_mano", ruido=0.05, semilla=11)
    )
    # Dedos extendidos hacia +X Unity (dx, dz base -> dx, dz punta)
    dedos = [
        (0.02, -0.15, 0.18, -0.28, 0.036),   # pulgar
        (0.14, -0.10, 0.40, -0.16, 0.033),   # índice
        (0.16, -0.01, 0.46, -0.01, 0.035),   # corazón
        (0.14, 0.08, 0.41, 0.13, 0.032),     # anular
        (0.09, 0.14, 0.30, 0.24, 0.029),     # meñique
    ]
    for idx, (ax, az, bx, bz, rd) in enumerate(dedos):
        pts = [
            u(xm + ax, y_h, zm + az),
            u(xm + (ax + bx) * 0.5, y_h + 0.006, zm + (az + bz) * 0.5),
            u(xm + bx, y_h - 0.004, zm + bz),
        ]
        piezas.append(tubo_curvo(f"HuellaManoDedo_{idx}", pts, [rd, rd * 0.92, rd * 0.72], lados=5, material="marca_mano"))

    # Granos de café tostado sembrados delante de los dedos hacia +X (la vista sigue el grano hasta la báscula).
    granos = [
        (0.50, 0.048, -0.10, 22.0), (0.58, 0.048, 0.05, -18.0), (0.68, 0.045, -0.04, 10.0),
        (0.76, 0.042, 0.10, -34.0), (0.86, 0.040, -0.02, 28.0), (-0.42, 0.046, -0.12, -15.0),
        (-0.32, 0.048, 0.08, 40.0),
    ]
    for idx, (gx, gy, gz, ang) in enumerate(granos):
        gr = esfera_organica(f"GranoRastro_{idx}", centro=u(gx, gy, gz), radios=(0.064, 0.044, 0.034), seg_u=6, seg_v=4, material="cafe", ruido=0.05, semilla=41 + idx)
        rotar_y_unity(gr, (gx, gy, gz), ang)
        piezas.append(gr)

    mano_cohesiva(piezas, amplitud=0.004, frecuencia=3.6, semilla=47, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_rastro_cafe.fbx", max_tris=1200, angulo_arista=48.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 5. RASTRO DE ESCARCHA Y HIELO PARTIDO (almacen_rastro_escarcha.fbx)
#    Charco alargado de deshielo y salmuera con bloques partidos de hielo
#    en cuña apuntando hacia +X (la cámara frigorífica).
# ---------------------------------------------------------------------------

def construir_rastro_escarcha():
    limpiar_escena()
    piezas = []

    perfil_charco = [
        (-0.52, -0.16), (-0.16, -0.30), (0.28, -0.26), (0.74, -0.14),
        (0.92, 0.00), (0.70, 0.18), (0.22, 0.28), (-0.24, 0.24),
    ]
    piezas.append(prisma_perfil("CharcoSalmuera", perfil_charco, largo=0.038, eje="Z", centro=u(0.0, 0.020, 0.0), material="hielo"))

    # Bloques partidos de hielo de silueta cristalina inclinada (no cubos rectos).
    bloques = [
        (-0.24, 0.14, 0.04, 0.34, 0.26, 0.28, (8.0, 22.0, -10.0)),
        (0.14, 0.12, -0.08, 0.28, 0.22, 0.24, (-10.0, -28.0, 12.0)),
        (0.46, 0.09, 0.08, 0.22, 0.16, 0.18, (6.0, 35.0, -8.0)),
        (0.76, 0.06, -0.02, 0.15, 0.11, 0.13, (-8.0, 18.0, 10.0)),
    ]
    for idx, (bx, by, bz, sx, sy, sz, rot) in enumerate(bloques):
        piezas.append(caja_u(f"BloqueHielo_{idx}", bx, by, bz, sx, sy, sz, material="hielo", rot_deg=rot))

    # Astillas cristalinas de escarcha a lo largo del reguero.
    for idx, (sx, sz) in enumerate([(-0.04, 0.18), (0.34, -0.16), (0.62, 0.14), (0.90, 0.04)]):
        piezas.append(cilindro(f"Escarcha_{idx}", u(sx, 0.02, sz), 0.12, 0.09, 0.015, lados=5, material="sal"))

    mano_cohesiva(piezas, amplitud=0.005, frecuencia=3.8, semilla=59, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_rastro_escarcha.fbx", max_tris=1000, angulo_arista=34.0, apoyar_suelo=True)


def main():
    construir_derrame_melaza()
    construir_rastro_sal()
    construir_rastro_tierra()
    construir_rastro_cafe()
    construir_rastro_escarcha()


if __name__ == "__main__":
    main()
