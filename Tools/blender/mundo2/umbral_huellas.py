"""Genera los modelos del umbral del Mundo 2 (Almacenes del muelle):
  1. Mundo2/almacen_huella_pintura.fbx  — Par de huellas de bota con salpicaduras y gotas de tinta/pintura.
  2. Mundo2/almacen_zapatos_pintura.fbx — Botas manchadas de pintura sobre cajón bajo junto a bote volcado y brocha.

Referencias visuales:
  - ig-is-it-gone.png: manchas con salpicaduras radiales y gotas escurridas.
  - ig-girasol.png: volúmenes simples de contorno limpio y trazo manual.

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo2/umbral_huellas.py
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
    rotar_x_unity,
    rotar_y_unity,
    rotar_z_unity,
    tubo_curvo,
    u,
)


# ---------------------------------------------------------------------------
# 1. PISADAS DE ZAPATO CON PINTURA FRESCA (almacen_huella_pintura.fbx)
#    Dos pisadas grandes y muy legibles en marcha hacia +X Unity (suela arqueada,
#    puente estrecho, tacón separado y estela de gotas en dirección del paso).
#    Huella ~1.58 x 0.08 x 0.88 m.
# ---------------------------------------------------------------------------

def _pisada(nombre_pref, cx, cz, giro_y, material):
    """Construye una huella de zapato inconfundible: suela delantera arqueada, tacón separado y dibujo de suela."""
    partes = []
    # Suela delantera en forma orgánica de pie (más ancha en los dedos, estrecha hacia el puente).
    perfil_suela = [
        (-0.08, -0.095),
        (0.06, -0.145),
        (0.22, -0.155),
        (0.34, -0.110),
        (0.40, -0.020),
        (0.36, 0.090),
        (0.24, 0.145),
        (0.08, 0.135),
        (-0.08, 0.085),
    ]
    suela = prisma_perfil(f"{nombre_pref}_Suela", perfil_suela, largo=0.048, eje="Z", centro=u(cx + 0.05, 0.025, cz), material=material)
    rotar_y_unity(suela, (cx, 0.025, cz), giro_y)
    partes.append(suela)

    # Relieve de dibujo transversal en la suela para reforzar la lectura de bota de trabajo.
    for r_i, rx in enumerate((0.12, 0.24)):
        barra = caja_u(f"{nombre_pref}_Taco_{r_i}", cx + rx, 0.052, cz, 0.045, 0.016, 0.21, material="cuero")
        rotar_y_unity(barra, (cx, 0.052, cz), giro_y)
        partes.append(barra)

    # Tacón en herradura claramente separado por el puente de 7 cm.
    perfil_tacon = [
        (-0.34, -0.085),
        (-0.24, -0.115),
        (-0.14, -0.110),
        (-0.14, 0.110),
        (-0.24, 0.115),
        (-0.34, 0.085),
    ]
    tacon = prisma_perfil(f"{nombre_pref}_Tacon", perfil_tacon, largo=0.052, eje="Z", centro=u(cx, 0.027, cz), material=material)
    rotar_y_unity(tacon, (cx, 0.027, cz), giro_y)
    partes.append(tacon)
    return partes


def construir_huella_pintura():
    limpiar_escena()
    piezas = []

    # Dos pisadas bien separadas en zancada hacia +X (pie izquierdo atrás, pie derecho adelante).
    piezas.extend(_pisada("PisadaIzq", -0.34, -0.22, -8.0, "pintura"))
    piezas.extend(_pisada("PisadaDer", 0.34, 0.22, 6.0, "pintura"))

    # Estela clara de gotas y salpicaduras de pintura dirigidas hacia +X (la vista sigue el paso sin ayuda).
    gotas = [
        (-0.68, 0.018, -0.24, 0.075, 0.055, 0.022),
        (-0.04, 0.022, -0.04, 0.105, 0.068, 0.024),
        (0.10, 0.018, 0.06, 0.062, 0.048, 0.020),
        (0.68, 0.022, 0.26, 0.095, 0.065, 0.024),
        (0.84, 0.016, 0.22, 0.055, 0.042, 0.018),
    ]
    for idx, (gx, gy, gz, rx, rz, ry) in enumerate(gotas):
        piezas.append(
            esfera_organica(
                f"Gota_{idx}",
                centro=u(gx, gy, gz),
                radios=(rx, rz, ry),
                seg_u=8,
                seg_v=4,
                material="pintura" if idx % 2 == 0 else "tierra_roja",
                ruido=0.14,
                semilla=13 + idx * 3,
            )
        )

    mano_cohesiva(piezas, amplitud=0.004, frecuencia=3.5, semilla=17, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_huella_pintura.fbx", max_tris=1100, angulo_arista=50.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 2. ZAPATOS MANCHADOS DE PINTURA Y BOTE VOLCADO (almacen_zapatos_pintura.fbx)
#    Par de botas de trabajo con suelas y punteras salpicadas, junto a un bote
#    de pintura inclinado con brocha ancha y plantilla de letrero apoyada.
#    Huella ~1.18 x 0.78 x 0.92 m.
# ---------------------------------------------------------------------------

def _construir_bota(nombre_pref, cx, cy, cz, giro_y, semilla):
    """Construye una bota robusta de puerto con silueta reconocible: tacón, empeine curvo, caña ahusada y salpicadura."""
    partes = []
    # Perfil lateral 2D de la bota (en plano Z-Y Unity, extruido en X) para silueta inconfundible.
    perfil_suela = [
        (-0.18, 0.00),
        (-0.04, 0.00),
        (-0.03, 0.025),
        (0.03, 0.025),
        (0.05, 0.00),
        (0.22, 0.00),
        (0.24, 0.045),
        (-0.18, 0.055),
    ]
    suela = prisma_perfil(f"{nombre_pref}_Suela", perfil_suela, largo=0.145, eje="X", centro=u(cx, cy, cz), material="hierro")
    # Empeine y tobillo moldeados con perfil de bota (silueta en L orgánica).
    perfil_cuerpo = [
        (-0.16, 0.048),
        (0.21, 0.040),
        (0.22, 0.095),
        (0.14, 0.145),
        (0.03, 0.175),
        (0.01, 0.365),
        (-0.15, 0.350),
        (-0.17, 0.160),
    ]
    cuerpo = prisma_perfil(f"{nombre_pref}_Cuerpo", perfil_cuerpo, largo=0.132, eje="X", centro=u(cx, cy, cz), material="cuero")
    # Puntera redondeada frontal para suavizar la caja del perfil.
    puntera = esfera_organica(
        f"{nombre_pref}_Puntera",
        centro=u(cx, cy + 0.088, cz + 0.16),
        radios=(0.072, 0.095, 0.058),
        seg_u=10,
        seg_v=5,
        material="cuero",
        ruido=0.04,
        semilla=semilla,
    )
    # Borde doblado superior de la caña (boca abierta de la bota).
    boca = cilindro(
        f"{nombre_pref}_Boca",
        base=u(cx, cy + 0.335, cz - 0.07),
        alto=0.045,
        radio_inf=0.076,
        radio_sup=0.084,
        lados=10,
        material="madera_oscura",
    )
    # Mancha fresca y gotas de pintura cubriendo puntera y borde de la suela.
    mancha = esfera_organica(
        f"{nombre_pref}_ManchaPintura",
        centro=u(cx + 0.012, cy + 0.105, cz + 0.20),
        radios=(0.068, 0.078, 0.044),
        seg_u=8,
        seg_v=4,
        material="pintura",
        ruido=0.14,
        semilla=semilla + 7,
    )
    for p in (suela, cuerpo, puntera, boca, mancha):
        rotar_y_unity(p, (cx, cy, cz), giro_y)
        partes.append(p)
    return partes


def construir_zapatos_pintura():
    limpiar_escena()
    piezas = []

    # 1. Cajón bajo de madera sobre el que descansan las botas del repintador (altura 0.36 m).
    piezas.append(caja_u("CajonZapatos", -0.14, 0.18, -0.02, 0.78, 0.36, 0.62, material="madera"))
    for sx in (-0.49, 0.21):
        piezas.append(caja_u(f"ListonCajon_{sx:.2f}", sx, 0.18, -0.02, 0.06, 0.38, 0.65, material="madera_oscura"))
    piezas.append(caja_u("TapaCajon", -0.14, 0.375, -0.02, 0.82, 0.036, 0.66, material="madera_oscura"))

    # 2. Par de botas manchadas de pintura encima del cajón (ligeramente giradas en ángulos distintos).
    piezas.extend(_construir_bota("BotaIzq", -0.32, 0.39, 0.02, -16.0, semilla=3))
    piezas.extend(_construir_bota("BotaDer", -0.02, 0.39, 0.05, 18.0, semilla=9))

    # 3. Bote de pintura metálico de pie a la derecha del cajón, con reguero derramado y brocha cruzada.
    piezas.append(cilindro("BotePintura", u(0.46, 0.0, 0.04), 0.34, 0.145, 0.155, lados=12, material="hierro"))
    piezas.append(cilindro("PinturaInterior", u(0.46, 0.31, 0.04), 0.035, 0.138, 0.138, lados=10, material="pintura"))
    # Asa metálica caída sobre el costado del bote.
    pts_asa = [
        u(0.31, 0.28, 0.04),
        u(0.31, 0.16, 0.18),
        u(0.46, 0.10, 0.24),
        u(0.61, 0.16, 0.18),
        u(0.61, 0.28, 0.04),
    ]
    piezas.append(tubo_curvo("AsaBote", pts_asa, 0.012, lados=4, material="hierro"))

    # Brocha ancha apoyada en diagonal sobre la boca del bote (mango madera + virola hierro + cerdas con pintura).
    mango = caja_u("BrochaMango", 0.38, 0.39, 0.08, 0.32, 0.028, 0.052, material="madera")
    virola = caja_u("BrochaVirola", 0.56, 0.39, 0.08, 0.06, 0.032, 0.092, material="hierro")
    cerdas = caja_u("BrochaCerdas", 0.65, 0.39, 0.08, 0.13, 0.028, 0.098, material="pintura")
    for p in (mango, virola, cerdas):
        rotar_y_unity(p, (0.48, 0.39, 0.08), -26.0)
        piezas.append(p)

    # Charco fresco derramado al pie del bote y frente al cajón.
    piezas.append(
        esfera_organica(
            "CharcoBote",
            centro=u(0.42, 0.022, 0.28),
            radios=(0.24, 0.18, 0.026),
            seg_u=10,
            seg_v=4,
            material="pintura",
            ruido=0.18,
            semilla=21,
        )
    )

    # Plantilla metálica de rotular apoyada contra el frente izquierdo del cajón (pista visual de falsificación).
    plantilla = caja_u("PlantillaRotulo", -0.34, 0.22, 0.34, 0.38, 0.32, 0.022, material="laton")
    rotar_x_unity(plantilla, (-0.34, 0.0, 0.34), -18.0)
    piezas.append(plantilla)

    mano_cohesiva(piezas, amplitud=0.006, frecuencia=2.4, semilla=27, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_zapatos_pintura.fbx", max_tris=1400, angulo_arista=46.0, apoyar_suelo=True)


def main():
    construir_huella_pintura()
    construir_zapatos_pintura()


if __name__ == "__main__":
    main()
