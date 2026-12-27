"""Genera los modelos de Desarrollo y Relectura del Mundo 2 (Almacenes del muelle):
  1. Mundo2/almacen_cajas_sello.fbx         — Trío de cajas portuarias clavadas con listones, flejes y rendijas de carga.
  2. Mundo2/almacen_camara_frigorifica.fbx  — Portón blindado de cámara frigorífica con palanca, tuberías con escarcha e hielo.

Referencias visuales:
  - ig-city-lights.png: arquitectura portuaria densa de hierro y mampostería.
  - ig-girasol.png: geometría con leve desplome manual y líneas fuertes.

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo2/cajas_y_frio.py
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
    tubo_curvo,
    u,
)


# ---------------------------------------------------------------------------
# 1. CAJAS DE EMBARQUE CON FLEJES (almacen_cajas_sello.fbx)
#    Trío asimétrico: gran caja principal en centro-izq, caja media a la derecha
#    y caja alta encima algo ladeada. Deja frente limpio (+Z) para sellos impresos.
#    Huella ~2.65 x 2.18 x 1.50 m.
# ---------------------------------------------------------------------------

def _caja_portuaria(pref, cx, cy_base, cz, ancho, alto, fondo, giro_y=0.0, abierta=False, mat_madera="madera"):
    """Caja de madera de embarque con bastidor perimetral, diagonal frontal y flejes de hierro."""
    partes = []
    cy = cy_base + alto * 0.5
    # Cuerpo interior ligeramente retranqueado para marcar el relieve de las tablas.
    partes.append(caja_u(f"{pref}_Cuerpo", cx, cy, cz, ancho - 0.08, alto - 0.06, fondo - 0.08, material=mat_madera))

    # 4 postes de esquina y listones horizontales superior e inferior.
    for sx in (-1.0, 1.0):
        for sz in (-1.0, 1.0):
            partes.append(
                caja_u(
                    f"{pref}_Esquina_{int(sx)}_{int(sz)}",
                    cx + sx * (ancho * 0.5 - 0.045),
                    cy,
                    cz + sz * (fondo * 0.5 - 0.045),
                    0.09,
                    alto,
                    0.09,
                    material="madera_oscura",
                )
            )
    for sy in (-1.0, 1.0):
        yc = cy + sy * (alto * 0.5 - 0.045)
        for sz in (-1.0, 1.0):
            partes.append(
                caja_u(
                    f"{pref}_ListonX_{int(sy)}_{int(sz)}",
                    cx,
                    yc,
                    cz + sz * (fondo * 0.5 - 0.032),
                    ancho,
                    0.09,
                    0.064,
                    material="madera_oscura",
                )
            )
        for sx in (-1.0, 1.0):
            partes.append(
                caja_u(
                    f"{pref}_ListonZ_{int(sy)}_{int(sx)}",
                    cx + sx * (ancho * 0.5 - 0.032),
                    yc,
                    cz,
                    0.064,
                    0.09,
                    fondo,
                    material="madera_oscura",
                )
            )

    # Diagonal de refuerzo en la cara trasera y costados (la cara +Z queda despejada para el sello).
    partes.append(
        liston_u(
            f"{pref}_DiagTrasera",
            (cx - ancho * 0.44, cy_base + 0.08, cz - fondo * 0.5 + 0.02),
            (cx + ancho * 0.44, cy_base + alto - 0.08, cz - fondo * 0.5 + 0.02),
            ancho=0.045,
            alto=0.085,
            material="madera_oscura",
        )
    )
    for sx in (-1.0, 1.0):
        partes.append(
            liston_u(
                f"{pref}_DiagLado_{int(sx)}",
                (cx + sx * (ancho * 0.5 - 0.02), cy_base + 0.08, cz - fondo * 0.42),
                (cx + sx * (ancho * 0.5 - 0.02), cy_base + alto - 0.08, cz + fondo * 0.42),
                ancho=0.045,
                alto=0.080,
                material="madera_oscura",
            )
        )

    # Dos flejes metálicos de hierro rodeando la caja en las zonas exteriores.
    for sx in (-0.34, 0.34):
        fx = cx + sx * ancho
        partes.append(caja_u(f"{pref}_FlejeSup_{sx:.2f}", fx, cy_base + alto + 0.008, cz, 0.055, 0.022, fondo + 0.02, material="hierro"))
        partes.append(caja_u(f"{pref}_FlejeFrente_{sx:.2f}", fx, cy, cz + fondo * 0.5 + 0.006, 0.055, alto + 0.01, 0.018, material="hierro"))

    # Si está entreabierta, una tabla superior levantada deja asomar arpillera / carga local dentro.
    if abierta:
        tabla_lev = caja_u(f"{pref}_TablaLevantada", cx + 0.06, cy_base + alto + 0.08, cz + 0.06, ancho * 0.72, 0.045, fondo * 0.36, material="madera")
        rotar_y_unity(tabla_lev, (cx, cy_base + alto, cz), 14.0)
        partes.append(tabla_lev)
        partes.append(
            esfera_organica(
                f"{pref}_BultoInterior",
                centro=u(cx - 0.05, cy_base + alto + 0.03, cz - 0.02),
                radios=(ancho * 0.24, fondo * 0.22, 0.12),
                seg_u=8,
                seg_v=4,
                material="saco_acento",
                ruido=0.10,
                semilla=11,
            )
        )

    if abs(giro_y) > 1e-4:
        for p in partes:
            rotar_y_unity(p, (cx, cy_base, cz), giro_y)
    return partes


def construir_cajas_sello():
    limpiar_escena()
    piezas = []

    # 1. Gran caja principal izquierda (base firme para el sello «Produit de France»).
    piezas.extend(_caja_portuaria("CajaMayor", -0.58, 0.0, 0.0, 1.32, 1.18, 1.16, giro_y=3.0, abierta=False, mat_madera="madera"))
    # 2. Caja media a la derecha, ligeramente girada y entreabierta dejando ver la carga interior.
    piezas.extend(_caja_portuaria("CajaDerecha", 0.72, 0.0, 0.08, 1.14, 0.96, 1.06, giro_y=-9.0, abierta=True, mat_madera="madera"))
    # 3. Tercera caja apilada arriba-izquierda (crea silueta escalonada inconfundible).
    piezas.extend(_caja_portuaria("CajaSuperior", -0.44, 1.18, -0.06, 0.98, 0.88, 0.92, giro_y=-6.0, abierta=False, mat_madera="madera"))

    # Regueros sutiles en la base derecha e izquierda evocando melaza/sal/tierra filtrándose por las rendijas.
    piezas.append(
        esfera_organica(
            "FiltracionMelaza",
            centro=u(-0.82, 0.025, 0.60),
            radios=(0.24, 0.16, 0.028),
            seg_u=8,
            seg_v=4,
            material="melaza",
            ruido=0.15,
            semilla=7,
        )
    )
    piezas.append(
        esfera_organica(
            "FiltracionSal",
            centro=u(0.18, 0.032, 0.62),
            radios=(0.22, 0.15, 0.042),
            seg_u=8,
            seg_v=4,
            material="sal",
            ruido=0.14,
            semilla=13,
        )
    )
    piezas.append(
        esfera_organica(
            "FiltracionTierra",
            centro=u(0.96, 0.030, 0.64),
            radios=(0.25, 0.17, 0.038),
            seg_u=8,
            seg_v=4,
            material="tierra_roja",
            ruido=0.16,
            semilla=19,
        )
    )

    mano_cohesiva(piezas, amplitud=0.008, frecuencia=1.6, semilla=33, proteger_suelo=True, inclinar_xy=(0.008, 0.003))
    return exportar_modelo(piezas, "Mundo2/almacen_cajas_sello.fbx", max_tris=2200, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 2. CÁMARA FRIGORÍFICA (almacen_camara_frigorifica.fbx)
#    Fachada de bóveda térmica de mampostería y portón grueso remachado de hierro,
#    palanca de cierre de frigorífico, tuberías escarchadas, caja condensadora con
#    lamas arriba y bloques de hielo al pie. Mira hacia +Z Unity.
#    Huella ~3.60 x 3.85 x 1.85 m.
# ---------------------------------------------------------------------------

def construir_camara_frigorifica():
    limpiar_escena()
    piezas = []

    # 1. Cuerpo principal de mampostería aislada con zócalo de piedra y cornisa pesada.
    piezas.append(caja_u("BloqueFrigorifico", 0.0, 1.75, -0.25, 3.40, 3.50, 1.35, material="piedra_clara"))
    piezas.append(caja_u("ZocaloFrigorifico", 0.0, 0.34, -0.25, 3.56, 0.68, 1.48, material="piedra"))
    piezas.append(caja_u("CornisaFrigorifico", 0.0, 3.56, -0.20, 3.64, 0.24, 1.56, material="piedra"))

    # 2. Marco grueso de hierro y doble portón aislado sobresaliendo hacia +Z.
    piezas.append(caja_u("MarcoPuertaFrio", 0.0, 1.42, 0.44, 2.04, 2.74, 0.22, material="hierro"))
    piezas.append(caja_u("HojaFrioIzq", -0.44, 1.40, 0.54, 0.84, 2.48, 0.16, material="piedra"))
    piezas.append(caja_u("HojaFrioDer", 0.44, 1.40, 0.54, 0.84, 2.48, 0.16, material="piedra"))

    # 4 bisagras largas forjadas de hierro + barra vertical de cerrojo + gran palanca de frigorífico.
    for sy in (0.64, 2.12):
        piezas.append(caja_u(f"BisagraFrioIzq_{sy:.1f}", -0.62, sy, 0.64, 0.56, 0.11, 0.06, material="hierro"))
        piezas.append(caja_u(f"BisagraFrioDer_{sy:.1f}", 0.62, sy, 0.64, 0.56, 0.11, 0.06, material="hierro"))
    piezas.append(caja_u("BarraCierreFrio", 0.04, 1.40, 0.66, 0.08, 2.34, 0.07, material="hierro"))
    # Gran manivela / palanca saliente característica de cámara frigorífica portuaria.
    piezas.append(caja_u("CajaCerrojo", 0.10, 1.36, 0.69, 0.24, 0.26, 0.10, material="hierro"))
    piezas.append(liston_u("PalancaFrigorifico", (0.12, 1.36, 0.74), (0.48, 1.52, 0.78), ancho=0.055, alto=0.055, material="laton"))
    piezas.append(esfera_organica("PomoPalanca", u(0.50, 1.53, 0.78), (0.052, 0.052, 0.052), seg_u=8, seg_v=5, material="laton", ruido=0.03, semilla=5))

    # 3. Termómetro / reloj de presión de hierro y latón junto al dintel.
    piezas.append(cilindro("ManometroCaja", u(-0.78, 2.98, 0.43), 0.12, 0.17, 0.17, lados=10, material="hierro", rot_deg=(-90.0, 0.0, 0.0)))
    piezas.append(cilindro("ManometroEsfera", u(-0.78, 2.98, 0.54), 0.03, 0.13, 0.13, lados=10, material="hielo", rot_deg=(-90.0, 0.0, 0.0)))

    # 4. Condensador de lamas sobre la cornisa + tuberías exteriores de enfriamiento recubiertas de escarcha.
    piezas.append(caja_u("CajaCondensador", 0.72, 3.96, -0.18, 1.38, 0.68, 0.88, material="hierro"))
    for k in range(4):
        ly = 3.74 + k * 0.14
        piezas.append(caja_u(f"LamaCond_{k}", 0.72, ly, 0.28, 1.18, 0.055, 0.08, material="piedra_clara"))

    # Dos tuberías gruesas bajando por el costado derecho (+X) hasta el suelo con escarcha acumulada.
    for idx_t, tx in enumerate((1.24, 1.46)):
        pts_tubo = [
            u(tx, 3.72, 0.26),
            u(tx, 3.55, 0.52),
            u(tx, 2.20, 0.52),
            u(tx, 0.65, 0.52),
            u(tx, 0.45, 0.24),
        ]
        piezas.append(tubo_curvo(f"TuberiaFrio_{idx_t}", pts_tubo, 0.068 if idx_t == 0 else 0.052, lados=7, material="hielo" if idx_t == 0 else "hierro"))
        for by in (1.15, 2.45):
            piezas.append(caja_u(f"BridaTubo_{idx_t}_{by:.1f}", tx, by, 0.47, 0.18, 0.07, 0.14, material="hierro"))

    # 5. Umbral de madera y pila de bloques de hielo translúcido / escarcha delante del portón.
    piezas.append(caja_u("UmbralFrio", 0.0, 0.07, 0.76, 2.30, 0.14, 0.58, material="madera_oscura"))
    b1 = caja_u("BloqueHieloA", -1.16, 0.26, 0.74, 0.56, 0.50, 0.48, material="hielo")
    rotar_y_unity(b1, (-1.16, 0.0, 0.74), 14.0)
    b2 = caja_u("BloqueHieloB", -1.12, 0.70, 0.70, 0.42, 0.38, 0.38, material="hielo")
    rotar_y_unity(b2, (-1.12, 0.5, 0.70), -22.0)
    piezas.extend([b1, b2])

    # Escarcha y charco helado saliendo por debajo de la puerta hacia el callejón.
    piezas.append(
        esfera_organica(
            "EscarchaUmbral",
            centro=u(0.32, 0.04, 1.06),
            radios=(0.54, 0.28, 0.045),
            seg_u=10,
            seg_v=4,
            material="hielo",
            ruido=0.18,
            semilla=43,
        )
    )

    mano_cohesiva(piezas, amplitud=0.011, frecuencia=1.1, semilla=47, proteger_suelo=True, inclinar_xy=(0.010, -0.004))
    return exportar_modelo(piezas, "Mundo2/almacen_camara_frigorifica.fbx", max_tris=2200, angulo_arista=45.0, apoyar_suelo=True)


def main():
    construir_cajas_sello()
    construir_camara_frigorifica()


if __name__ == "__main__":
    main()
