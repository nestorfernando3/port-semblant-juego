"""Modelos del Umbral del Mundo 3 (El Pasaje): escaparate con reflejo y bastidor de trastienda.

Referencias de Néstor:
  - ig-luna-y-paraguas.png (reflejo limpio en plano inclinado que invierte y delata)
  - ig-city-lights.png (cuadrícula de escaparates de hierro y vidrio)

Exporta en Assets/PortSemblant/Modelos/Mundo3/:
  1. pasaje_escaparate_reflejo.fbx  (fachada de escaparate parisino-caribeño con ala-espejo inclinada)
  2. pasaje_trastienda_bastidor.fbx (armazón oculto de trastienda y cajas sin maquillar revelados en el reflejo)
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun_m3 import (  # noqa: E402
    caja_u,
    cilindro_u,
    cinta_plana,
    exportar_modelo,
    limpiar_escena,
    liston_u,
    mano_de_dibujo,
)


def construir_escaparate_reflejo():
    """Escaparate de hierro y vidrio abierto al frente (con reflejos diagonales de cristal)
    y hoja lateral en ángulo de espejo que revela la trastienda oculta."""
    limpiar_escena()
    piezas = []

    # Zócalo de piedra moldurado y pilastras laterales de hierro (ancho 4.40 m, alto 3.95 m).
    piezas.append(caja_u("ZocaloEscaparate", (0.0, 0.34, 0.0), (4.30, 0.68, 0.92), material="piedra", subdiv=(2, 1, 1), bisel=0.015))
    piezas.append(caja_u("RepisaEscaparate", (0.0, 0.70, 0.04), (4.42, 0.08, 1.02), material="piedra_clara", bisel=0.012))

    for sx in (-1.0, 1.0):
        piezas.append(caja_u(f"PilastraEsc_{int(sx)}", (sx * 2.08, 2.24, 0.24), (0.20, 3.16, 0.44), material="hierro"))
    piezas.append(caja_u("CornisaEsc", (0.0, 3.82, 0.28), (4.56, 0.22, 0.62), material="hierro", bisel=0.015))
    piezas.append(caja_u("FrisoEsc", (0.0, 3.56, 0.24), (4.24, 0.30, 0.40), material="piedra_clara"))

    # Vitrina izquierda-centro (x = -1.96..+0.62): abierta al frente para ver el montaje interior,
    # con montantes de hierro y dos reflejos diagonales finos de cristal pintado en la esquina superior.
    piezas.append(caja_u("FondoVitrina", (-0.66, 2.08, -0.34), (2.70, 2.74, 0.14), material="madera_oscura"))
    piezas.append(caja_u("TechoVitrina", (-0.66, 3.42, 0.04), (2.70, 0.08, 0.86), material="madera_oscura"))
    piezas.append(caja_u("ParteluzCentro", (0.66, 2.08, 0.42), (0.10, 2.74, 0.12), material="hierro"))
    piezas.append(caja_u("TravesanoAltoCristal", (-0.66, 2.98, 0.42), (2.66, 0.07, 0.10), material="hierro"))
    piezas.append(caja_u("JambaBajaCristal", (-0.66, 0.78, 0.42), (2.66, 0.08, 0.10), material="hierro"))

    # Destellos diagonales pintados en las esquinas del cristal (indican vidrio sin tapar el interior).
    piezas.append(liston_u("BrilloCristalA", (-1.82, 2.86, 0.42), (-1.28, 2.22, 0.42), 0.042, 0.016, material="vidrio"))
    piezas.append(liston_u("BrilloCristalB", (-1.62, 2.86, 0.42), (-1.34, 2.52, 0.42), 0.024, 0.016, material="vidrio"))
    piezas.append(liston_u("BrilloCristalC", (0.12, 1.38, 0.42), (0.50, 0.94, 0.42), 0.032, 0.016, material="vidrio"))

    # Peana y abanico "embellecido" dentro de la vitrina (ahora 100% visibles).
    piezas.append(cilindro_u("PeanaVitrina", (-0.66, 0.74, 0.02), 0.62, 0.36, 0.28, lados=10, material="piedra_clara"))
    piezas.append(cilindro_u("AnilloPeana", (-0.66, 1.34, 0.02), 0.05, 0.30, 0.30, lados=10, material="laton"))
    for ang_deg in (-48.0, -24.0, 0.0, 24.0, 48.0):
        a = math.radians(ang_deg)
        piezas.append(liston_u(f"HojaVitrina_{int(ang_deg)}", (-0.66, 1.40, 0.02), (-0.66 + math.sin(a) * 0.56, 1.40 + math.cos(a) * 0.66, 0.02), 0.062, 0.026, material="laton"))
    # Cortinilla lateral recogida dentro de la vitrina.
    piezas.append(caja_u("CortinaVitrina", (-1.78, 2.08, -0.02), (0.34, 2.56, 0.38), material="acento_m3", bisel=0.02))

    # Hoja lateral de ESPEJO INCLINADO (lado derecho, x = +0.74..+1.98, girada -24° para mirar al pasillo).
    # Normal exterior exacta en Unity para rot_deg=(0, 0, -24) en Blender: nx = sin(24°), nz = cos(24°).
    ang_deg = -24.0
    rad = math.radians(24.0)
    nx, nz = math.sin(rad), math.cos(rad)
    rx, rz = math.cos(rad), -math.sin(rad)

    mx, my, mz = 1.36, 2.08, 0.56
    piezas.append(caja_u("MarcoEspejo", (mx, my, mz), (1.28, 2.66, 0.08), material="laton", rot_deg=(0.0, 0.0, ang_deg)))
    # Luna desplazada limpiamente hacia fuera a lo largo de la normal (+0.055), sin solapamiento.
    lx, ly, lz = mx + nx * 0.055, my, mz + nz * 0.055
    piezas.append(caja_u("LunaEspejo", (lx, ly, lz), (1.12, 2.48, 0.024), material="vidrio", rot_deg=(0.0, 0.0, ang_deg)))

    # Reflejo pintado en relieve limpio sobre la luna (+0.082): puntales cruzados y caja de trastienda.
    def pt_espejo(u_lat, y_alt):
        return (mx + nx * 0.082 + rx * u_lat, y_alt, mz + nz * 0.082 + rz * u_lat)

    piezas.append(liston_u("ReflejoPosteA", pt_espejo(-0.34, 1.04), pt_espejo(-0.34, 2.98), 0.048, 0.018, material="madera_oscura"))
    piezas.append(liston_u("ReflejoPosteB", pt_espejo(0.34, 1.04), pt_espejo(0.34, 2.98), 0.048, 0.018, material="madera_oscura"))
    piezas.append(liston_u("ReflejoCruzA", pt_espejo(-0.32, 1.12), pt_espejo(0.32, 2.84), 0.040, 0.016, material="hierro"))
    piezas.append(liston_u("ReflejoCruzB", pt_espejo(0.32, 1.12), pt_espejo(-0.32, 2.84), 0.040, 0.016, material="hierro"))
    cx_r, cy_r, cz_r = pt_espejo(0.02, 1.30)
    piezas.append(caja_u("ReflejoCaja", (cx_r, cy_r, cz_r), (0.44, 0.34, 0.026), material="madera", rot_deg=(0.0, 0.0, ang_deg)))

    # Arco decorativo bajo el friso.
    arco = [(-1.92 + k * 0.48, 3.04 + math.sin(math.pi * k / 8.0) * 0.28) for k in range(9)]
    piezas.append(cinta_plana("ArcoVitrina", arco, ancho_prof=0.05, espesor_rad=0.038, plano="XY", desp_prof=0.44, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=1.7, semilla=36)
    return exportar_modelo(piezas, "Mundo3/pasaje_escaparate_reflejo.fbx", max_tris=2600, angulo_arista=45.0)


def construir_trastienda_bastidor():
    """Bastidor oculto, puntales, cubos y caja sin maquillar que el reflejo del escaparate delata."""
    limpiar_escena()
    piezas = []

    for sx in (-1.0, 1.0):
        piezas.append(caja_u(f"PosteBastidor_{int(sx)}", (sx * 0.52, 0.96, 0.0), (0.08, 1.92, 0.08), material="madera"))
    piezas.append(caja_u("TravesanoSupB", (0.0, 1.88, 0.0), (1.16, 0.09, 0.09), material="madera_oscura"))
    piezas.append(caja_u("TravesanoMedB", (0.0, 0.96, 0.0), (1.06, 0.08, 0.08), material="madera_oscura"))
    piezas.append(liston_u("CruzBastidorA", (-0.48, 0.12, 0.02), (0.48, 1.82, 0.02), 0.055, 0.035, material="madera"))
    piezas.append(liston_u("CruzBastidorB", (0.48, 0.12, -0.02), (-0.48, 1.82, -0.02), 0.055, 0.035, material="madera"))

    piezas.append(liston_u("PuntalBastidor", (0.0, 0.08, 0.62), (0.0, 1.38, 0.02), 0.065, 0.065, material="hierro"))
    piezas.append(caja_u("ContrapesoHierro", (0.0, 0.12, 0.62), (0.34, 0.24, 0.26), material="hierro"))
    piezas.append(caja_u("CajaEmbalaje", (-0.42, 0.28, 0.42), (0.56, 0.56, 0.48), material="madera", bisel=0.012, rot_deg=(0.0, 0.0, -14.0)))
    piezas.append(cilindro_u("CuboLimpieza", (0.44, 0.0, 0.36), 0.34, 0.14, 0.18, lados=8, material="laton"))
    piezas.append(liston_u("PaloEscobilla", (0.46, 0.26, 0.36), (0.66, 1.24, 0.46), 0.030, 0.030, material="madera_oscura"))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=2.0, semilla=37)
    return exportar_modelo(piezas, "Mundo3/pasaje_trastienda_bastidor.fbx", max_tris=1400, angulo_arista=45.0)


def ejecutar():
    construir_escaparate_reflejo()
    construir_trastienda_bastidor()


if __name__ == "__main__":
    ejecutar()
