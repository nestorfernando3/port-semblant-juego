"""Modelos del Desarrollo del Mundo 3 (El Pasaje): la taza «Exotique», café, molino y saco.

Referencias de Néstor:
  - ig-girasol.png (taza y vapor expresivos a pulso, formas generosas)
  - ig-city-lights.png (carpintería vertical y barras metálicas)

Exporta en Assets/PortSemblant/Modelos/Mundo3/:
  1. pasaje_mostrador_cafe.fbx  (barra de café con fregadero de loza y mesita de mármol)
  2. pasaje_taza_cafe.fbx       (taza escultórica sobre plato con cuchara y vapor)
  3. pasaje_molino_cafe.fbx     (molino de café de hierro y latón con manivela y granos)
  4. pasaje_saco_cafe.fbx       (saco de café traído del Mundo 2, atado con cuerda y marca de mano)
"""

import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun_m3 import (  # noqa: E402
    caja_u,
    cilindro_u,
    esfera_organica,
    exportar_modelo,
    exportar_modelo_partes,
    limpiar_escena,
    liston_u,
    mano_de_dibujo,
    revolucion_u,
    tubo_u,
    u,
)


def construir_mostrador_cafe():
    """Mostrador de café del Pasaje con encimera de mármol, pila de lavado y mesita de velador.

    Exporta 2 sub-mallas (Barra_Cafe, Velador_Cafe) para que el velador delantero no ensanche la
    caja envolvente de la barra sobre las huellas y puntos de enlace.
    """
    limpiar_escena()
    barra = []
    velador = []

    # Cuerpo principal del mostrador (ancho 3.90 m, altura 0.96 m).
    barra.append(caja_u("CuerpoBarra", (0.0, 0.46, 0.0), (3.90, 0.92, 0.86), material="madera_oscura", subdiv=(3, 2, 1), bisel=0.015))
    barra.append(caja_u("EncimeraMarmol", (0.0, 0.95, 0.02), (4.04, 0.07, 0.96), material="piedra_clara", bisel=0.015))
    barra.append(caja_u("ZocaloBarra", (0.0, 0.07, 0.0), (3.96, 0.14, 0.92), material="hierro"))

    # Tres paneles frontales moldurados (+Z) y reposapiés de latón.
    for k in (-1, 0, 1):
        barra.append(caja_u(f"PanelBarra_{k+1}", (k * 1.18, 0.48, 0.44), (0.98, 0.56, 0.04), material="madera"))
    barra.append(cilindro_u("ReposapiesBarra", (-1.82, 0.18, 0.56), 3.64, 0.026, 0.026, lados=8, material="laton", rot_deg=(0.0, 90.0, 0.0)))
    for sx in (-1.55, 0.0, 1.55):
        barra.append(liston_u(f"SoportePie_{int(sx*10)}", (sx, 0.18, 0.42), (sx, 0.18, 0.56), 0.032, 0.032, material="hierro"))

    # Zona izquierda de lavado: pila honda de loza, grifo curvo y pila de platos (parte-lavado).
    lx = -1.28
    barra.append(caja_u("PilaLavado", (lx, 1.03, -0.02), (0.86, 0.18, 0.62), material="loza", bisel=0.015))
    barra.append(tubo_u("GrifoLavado", [(lx, 1.10, -0.26), (lx, 1.38, -0.24), (lx, 1.44, -0.08), (lx, 1.32, 0.02)], 0.022, lados=6, material="laton"))
    for k in range(4):
        barra.append(cilindro_u(f"PlatoApilado_{k}", (lx + 0.60, 0.99 + k * 0.035, -0.10), 0.028, 0.14, 0.16, lados=10, material="loza"))

    # Velador de bistró delante a la izquierda (bajo y despejado).
    vx, vz = -1.52, 1.38
    velador.append(revolucion_u("PieVelador", [(0.28, 0.0), (0.24, 0.06), (0.06, 0.14), (0.05, 0.72), (0.18, 0.75)], (vx, 0.0, vz), lados=8, material="hierro"))
    velador.append(cilindro_u("TapaVelador", (vx, 0.74, vz), 0.045, 0.42, 0.42, lados=12, material="piedra_clara"))

    mano_de_dibujo(barra + velador, amplitud=0.008, frecuencia=1.8, semilla=38)
    return exportar_modelo_partes(
        [("Barra_Cafe", barra), ("Velador_Cafe", velador)],
        "Mundo3/pasaje_mostrador_cafe.fbx",
        max_tris=2400,
        angulo_arista=45.0,
    )


def construir_taza_cafe():
    """Taza escultórica de café sobre plato, con asa curva, cuchara y espiral pintada de vapor."""
    limpiar_escena()
    piezas = []

    # Plato hondo de loza (escala generosa para leerse clara en cuadro).
    perfil_plato = [(0.16, 0.0), (0.30, 0.025), (0.36, 0.065), (0.33, 0.075), (0.18, 0.038)]
    piezas.append(revolucion_u("PlatoTaza", perfil_plato, (0.0, 0.0, 0.0), lados=14, material="loza"))

    # Cuerpo de la taza acampanado con borde grueso.
    perfil_taza = [(0.13, 0.035), (0.16, 0.10), (0.21, 0.22), (0.23, 0.34), (0.245, 0.40), (0.215, 0.40), (0.19, 0.33)]
    piezas.append(revolucion_u("CuerpoTaza", perfil_taza, (0.0, 0.0, 0.0), lados=14, material="loza"))
    # Superficie oscura del café dentro.
    piezas.append(cilindro_u("CafeDentro", (0.0, 0.34, 0.0), 0.025, 0.20, 0.20, lados=12, material="madera_oscura"))

    # Asa curva suave expresiva a la derecha (+X).
    asa_pts = []
    for k in range(11):
        t = k / 10.0
        ang = math.radians(78.0 - t * 156.0)
        asa_pts.append((0.20 + math.cos(ang) * 0.175, 0.24 + math.sin(ang) * 0.125, 0.0))
    piezas.append(tubo_u("AsaTaza", asa_pts, 0.026, lados=8, material="loza"))

    # Cucharilla apoyada en el borde del plato.
    piezas.append(liston_u("MangoCuchara", (-0.18, 0.055, 0.22), (0.24, 0.065, 0.28), 0.024, 0.012, material="laton"))
    piezas.append(cilindro_u("CuencoCuchara", (0.27, 0.055, 0.28), 0.016, 0.048, 0.055, lados=8, material="laton"))

    # Espiral orgánica de vapor (13 puntos suaves, eco de ig-girasol.png y los humos del mercado).
    vapor_pts = []
    vapor_rads = []
    for k in range(13):
        t = k / 12.0
        vx = math.sin(t * math.pi * 2.1) * (0.035 + 0.032 * t)
        vy = 0.42 + t * 0.56
        vz = math.cos(t * math.pi * 1.6) * 0.022 * t
        vapor_pts.append((vx, vy, vz))
        vapor_rads.append(0.018 + math.sin(t * math.pi) * 0.024)
    piezas.append(tubo_u("VaporTaza", vapor_pts, vapor_rads, lados=6, material="humo"))

    mano_de_dibujo(piezas, amplitud=0.007, frecuencia=3.2, semilla=39)
    return exportar_modelo(piezas, "Mundo3/pasaje_taza_cafe.fbx", max_tris=1200, angulo_arista=45.0)


def construir_molino_cafe():
    """Molino de café de hierro y latón con tolva acampanada, cajón de madera y rueda de manivela."""
    limpiar_escena()
    piezas = []

    # Base de madera con cajoncito y tirador de latón.
    piezas.append(caja_u("BaseMolino", (0.0, 0.16, 0.0), (0.40, 0.32, 0.40), material="madera", bisel=0.015))
    piezas.append(caja_u("MolduraBase", (0.0, 0.03, 0.0), (0.45, 0.06, 0.45), material="madera_oscura"))
    piezas.append(caja_u("FrenteCajon", (0.0, 0.14, 0.21), (0.28, 0.16, 0.03), material="madera_oscura"))
    piezas.append(cilindro_u("TiradorMolino", (0.0, 0.14, 0.23), 0.04, 0.032, 0.032, lados=8, material="laton", rot_deg=(-90.0, 0.0, 0.0)))

    # Cuerpo cilíndrico de hierro y tolva acampanada de latón arriba.
    piezas.append(cilindro_u("TamborHierro", (0.0, 0.32, 0.0), 0.22, 0.15, 0.14, lados=10, material="hierro"))
    perfil_tolva = [(0.11, 0.52), (0.14, 0.60), (0.23, 0.74), (0.25, 0.78), (0.21, 0.78), (0.12, 0.60)]
    piezas.append(revolucion_u("TolvaLaton", perfil_tolva, (0.0, 0.0, 0.0), lados=12, material="laton"))

    # Rueda lateral de hierro con manivela de madera (eje en +X).
    rx = 0.24
    piezas.append(cilindro_u("EjeRueda", (0.12, 0.44, 0.0), 0.16, 0.028, 0.028, lados=8, material="hierro", rot_deg=(0.0, 90.0, 0.0)))
    aro_pts = [(rx, 0.44 + math.cos(2.0 * math.pi * k / 12.0) * 0.22, math.sin(2.0 * math.pi * k / 12.0) * 0.22) for k in range(12)]
    piezas.append(tubo_u("AroRueda", aro_pts, 0.022, lados=6, material="hierro", cerrar=True))
    for k in range(4):
        a = math.radians(k * 90.0)
        piezas.append(liston_u(f"RadioRueda_{k}", (rx, 0.44, 0.0), (rx, 0.44 + math.cos(a) * 0.21, math.sin(a) * 0.21), 0.022, 0.022, material="hierro"))
    piezas.append(cilindro_u("PunoManivela", (rx + 0.02, 0.44, 0.21), 0.13, 0.024, 0.030, lados=8, material="madera", rot_deg=(0.0, 90.0, 0.0)))

    # Montoncito de granos de café derramados junto a la base (pista visual de Rastrear).
    for i, (gx, gz, sr) in enumerate(((-0.26, 0.18, 0.065), (-0.18, 0.26, 0.055), (-0.30, 0.06, 0.050))):
        piezas.append(esfera_organica(f"GranoMonton_{i}", u(gx, sr * 0.65, gz), (sr, sr * 0.85, sr * 0.62), seg_u=6, seg_v=4, material="madera_oscura", ruido=0.18, semilla=10 + i))

    mano_de_dibujo(piezas, amplitud=0.007, frecuencia=2.6, semilla=40)
    return exportar_modelo(piezas, "Mundo3/pasaje_molino_cafe.fbx", max_tris=1400, angulo_arista=45.0)


def construir_saco_cafe():
    """Saco de café de arpillera llegado de los Almacenes (Mundo 2), atado con cuerda y marca de mano."""
    limpiar_escena()
    piezas = []

    # Cuerpo regordete y caído del saco (perfil orgánico apoyado en y = 0).
    perfil_saco = [
        (0.28, 0.00),
        (0.42, 0.14),
        (0.44, 0.36),
        (0.39, 0.62),
        (0.28, 0.82),
        (0.16, 0.94),
        (0.23, 1.08),
        (0.20, 1.12),
    ]
    piezas.append(revolucion_u("CuerpoSaco", perfil_saco, (0.0, 0.0, 0.0), lados=12, material="tela"))

    # Cuerda de cáñamo ciñendo el cuello del saco en dos vueltas.
    piezas.append(cilindro_u("CuerdaCuelloA", (0.0, 0.90, 0.0), 0.038, 0.185, 0.185, lados=12, material="cuerda"))
    piezas.append(cilindro_u("CuerdaCuelloB", (0.0, 0.945, 0.0), 0.034, 0.175, 0.175, lados=12, material="cuerda"))
    piezas.append(tubo_u("CaboSuelto", [(0.16, 0.92, 0.08), (0.24, 0.78, 0.14), (0.28, 0.62, 0.12)], 0.018, lados=6, material="cuerda"))

    # Dos orejas/esquinas de arpillera en la base.
    for sx in (-1.0, 1.0):
        piezas.append(esfera_organica(f"EsquinaSaco_{int(sx)}", u(sx * 0.36, 0.11, 0.06), (0.14, 0.11, 0.10), seg_u=6, seg_v=5, material="tela", ruido=0.14, semilla=int(sx + 5)))

    # Sello / marca de mano en relieve sutil sobre el vientre del saco (+Z, puente visual con el Mundo 2).
    piezas.append(cilindro_u("PalmaMarca", (0.0, 0.47, 0.42), 0.026, 0.105, 0.105, lados=8, material="acento_m3", rot_deg=(-90.0, 0.0, 0.0)))
    for k, ang_deg in enumerate((-30.0, -10.0, 10.0, 30.0)):
        a = math.radians(ang_deg)
        piezas.append(liston_u(f"DedoMarca_{k}", (math.sin(a) * 0.055, 0.53, 0.42), (math.sin(a) * 0.14, 0.67, 0.39), 0.026, 0.020, material="acento_m3"))
    piezas.append(liston_u("PulgarMarca", (0.08, 0.46, 0.42), (0.19, 0.52, 0.39), 0.028, 0.020, material="acento_m3"))

    mano_de_dibujo(piezas, amplitud=0.016, frecuencia=2.4, semilla=41)
    return exportar_modelo(piezas, "Mundo3/pasaje_saco_cafe.fbx", max_tris=1200, angulo_arista=48.0)


def ejecutar():
    construir_mostrador_cafe()
    construir_taza_cafe()
    construir_molino_cafe()
    construir_saco_cafe()


if __name__ == "__main__":
    ejecutar()
