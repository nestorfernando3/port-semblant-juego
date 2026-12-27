"""Modelos Blender del umbral, la escalinata, la grúa y la relectura (Mundo 4: Ciudad Alta).

Exporta en Assets/PortSemblant/Modelos/Mundo4/:
  - banco_terraza.fbx     (Umbral: banco público gastado que todos llaman a su manera)
  - poste_placa.fbx       (Umbral: poste rígido de la placa pequeña que nadie mira)
  - escalinata_tramo.fbx  (Tramo modular de escalinata de piedra y barandilla: 6.0 x 1.5 x 4.8 m)
  - grua_puerto.fbx       (Desarrollo: grúa de hierro con número de inventario)
  - caja_relectura.fbx    (Relectura: caja de carga traída de los almacenes)
"""

import math
import os
import sys

RAIZ_BLENDER = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
if RAIZ_BLENDER not in sys.path:
    sys.path.insert(0, RAIZ_BLENDER)

from comun import (  # noqa: E402
    caja,
    cilindro,
    exportar_modelo,
    limpiar_escena,
    liston,
    mano_de_dibujo,
    revolucion,
    tubo_curvo,
    u,
)


def _caja_u(nombre, centro_u, tamano_u, material="piedra", subdiv=(1, 1, 1), bisel=0.0, rot_deg=(0.0, 0.0, 0.0)):
    dx, dy_u, dz_u = tamano_u
    return caja(
        nombre,
        centro=u(*centro_u),
        tamano=(dx, dz_u, dy_u),
        material=material,
        subdiv=subdiv,
        bisel=bisel,
        rot_deg=rot_deg,
    )


def _liston_u(nombre, a_u, b_u, ancho, alto=None, material="hierro", subdiv_largo=1):
    return liston(nombre, u(*a_u), u(*b_u), ancho, alto=alto, material=material, subdiv_largo=subdiv_largo)


def generar_banco_terraza():
    """Banco de piedra, hierro forjado y listones de madera gastada en la terraza del umbral."""
    limpiar_escena()
    piezas = []

    # Dos bloques de piedra tallada como apoyos extremos + un pie central de hierro.
    for signo, lado in ((-1.0, "Izq"), (1.0, "Der")):
        x = signo * 1.48
        piezas.append(_caja_u(f"BasePiedra_{lado}", (x, 0.24, 0.0), (0.34, 0.48, 0.78), material="piedra", bisel=0.025))
        piezas.append(_caja_u(f"RematePiedra_{lado}", (x, 0.50, 0.0), (0.38, 0.07, 0.84), material="piedra_clara", bisel=0.015))
        # Voluta de hierro forjado como reposabrazos y soporte del respaldo.
        pts_brazo = [
            u(x, 0.54, 0.34),
            u(x, 0.72, 0.30),
            u(x, 0.76, 0.02),
            u(x, 0.74, -0.26),
            u(x, 1.04, -0.36),
        ]
        piezas.append(tubo_curvo(f"Reposabrazos_{lado}", pts_brazo, 0.030, lados=6, material="hierro"))

    # Soporte central de hierro bajo los listones.
    piezas.append(_liston_u("PataCentroA", (0.0, 0.0, 0.24), (0.0, 0.48, 0.24), 0.055, 0.055, material="hierro"))
    piezas.append(_liston_u("PataCentroB", (0.0, 0.0, -0.24), (0.0, 0.48, -0.24), 0.055, 0.055, material="hierro"))
    piezas.append(_liston_u("RespaldoCentro", (0.0, 0.46, -0.24), (0.0, 1.02, -0.35), 0.05, 0.05, material="hierro"))

    # Cuatro listones de asiento en madera cálida ligeramente combados por el uso.
    for i in range(4):
        z_l = -0.22 + i * 0.165
        piezas.append(_caja_u(f"ListonAsiento_{i}", (0.0, 0.51, z_l), (3.24, 0.055, 0.13), material="madera", subdiv=(3, 1, 1), bisel=0.01))

    # Tres listones de respaldo en madera oscura.
    for i in range(3):
        y_r = 0.68 + i * 0.155
        z_r = -0.29 - i * 0.032
        piezas.append(_caja_u(f"ListonRespaldo_{i}", (0.0, y_r, z_r), (3.18, 0.115, 0.048), material="madera_oscura", subdiv=(3, 1, 1), bisel=0.008, rot_deg=(-12.0, 0.0, 0.0)))

    mano_de_dibujo(piezas, amplitud=0.010, frecuencia=1.9, semilla=44, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/banco_terraza.fbx", max_tris=1800, angulo_arista=44.0, apoyar_suelo=True)


def generar_poste_placa():
    """Poste rígido municipal de hierro fundido para la placa oficial pequeña del umbral."""
    limpiar_escena()
    piezas = []

    piezas.append(
        revolucion(
            "PostePlaca",
            [
                (0.24, 0.00),
                (0.24, 0.12),
                (0.18, 0.24),
                (0.10, 0.36),
                (0.068, 0.46),
                (0.060, 1.62),
                (0.095, 1.68),
                (0.062, 1.76),
                (0.056, 2.02),
                (0.092, 2.10),
                (0.032, 2.24),
            ],
            centro=u(0.0, 0.0, 0.0),
            lados=8,
            material="hierro",
        )
    )
    # Bastidor plano de hierro detrás de donde se monta la pequeña placa impresa.
    piezas.append(_caja_u("MarcoPlaca", (0.0, 1.66, 0.08), (1.16, 0.56, 0.07), material="hierro", bisel=0.012))
    piezas.append(_liston_u("CartelaIzq", (0.0, 1.22, 0.04), (-0.42, 1.40, 0.08), 0.038, 0.038, material="hierro"))
    piezas.append(_liston_u("CartelaDer", (0.0, 1.22, 0.04), (0.42, 1.40, 0.08), 0.038, 0.038, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.006, frecuencia=2.2, semilla=45, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/poste_placa.fbx", max_tris=1000, angulo_arista=42.0, apoyar_suelo=True)


def generar_escalinata_tramo():
    """Tramo modular de gran escalinata de piedra y barandilla de hierro.

    Medidas exactas en Unity para encajar terraza con terraza:
      - Ancho útil: 6.00 m (-3.00 a +3.00); con muretes laterales: 6.72 m
      - Recorrido Z: 4.80 m (de z = -2.40 abajo a z = +2.40 arriba)
      - Desnivel Y: 1.50 m (7 peldaños de 0.2143 m de altura x 0.6857 m de huella)
    """
    limpiar_escena()
    piezas = []

    ancho_paso = 6.00
    n_peldanos = 7
    alto_total = 1.50
    largo_total = 4.80
    dz = largo_total / n_peldanos
    dy = alto_total / n_peldanos

    # Peldaños escalonados macizos apoyados en el suelo (sin huecos bajo la escalera).
    for i in range(n_peldanos):
        z_centro = -largo_total * 0.5 + dz * (i + 0.5)
        h_bloque = dy * (i + 1)
        piezas.append(
            _caja_u(
                f"Peldano_{i}",
                (0.0, h_bloque * 0.5, z_centro),
                (ancho_paso, h_bloque, dz + 0.02),
                material="piedra_clara" if i % 2 == 0 else "piedra",
                bisel=0.015,
            )
        )

    # Muretes laterales escalonados y barandillas de hierro forjado a ambos lados.
    for signo, lado in ((-1.0, "Oeste"), (1.0, "Este")):
        x_m = signo * (ancho_paso * 0.5 + 0.22)
    # Dado inferior y dado superior en los extremos del tramo con sombrerete tallado.
        piezas.append(_caja_u(f"DadoInf_{lado}", (x_m, 0.56, -largo_total * 0.5 - 0.06), (0.48, 1.12, 0.48), material="piedra", bisel=0.02))
        piezas.append(_caja_u(f"TapaInf_{lado}", (x_m, 1.16, -largo_total * 0.5 - 0.06), (0.56, 0.09, 0.56), material="piedra_clara", bisel=0.015))
        piezas.append(_caja_u(f"DadoSup_{lado}", (x_m, (alto_total + 1.05) * 0.5, largo_total * 0.5 + 0.06), (0.48, alto_total + 1.05, 0.48), material="piedra", bisel=0.02))
        piezas.append(_caja_u(f"TapaSup_{lado}", (x_m, alto_total + 1.09, largo_total * 0.5 + 0.06), (0.56, 0.09, 0.56), material="piedra_clara", bisel=0.015))
        # Murete inclinado que acompaña la pendiente.
        piezas.append(
            _liston_u(
                f"ZancaPiedra_{lado}",
                (x_m, 0.48, -largo_total * 0.5),
                (x_m, alto_total + 0.48, largo_total * 0.5),
                ancho=0.38,
                alto=0.72,
                material="piedra",
            )
        )
        # Pasamanos y barra inferior de hierro forjado.
        piezas.append(
            _liston_u(
                f"Pasamanos_{lado}",
                (x_m, 1.08, -largo_total * 0.5),
                (x_m, alto_total + 1.08, largo_total * 0.5),
                ancho=0.075,
                alto=0.065,
                material="hierro",
            )
        )
        piezas.append(
            _liston_u(
                f"BarraBaja_{lado}",
                (x_m, 0.78, -largo_total * 0.5),
                (x_m, alto_total + 0.78, largo_total * 0.5),
                ancho=0.055,
                alto=0.055,
                material="hierro",
            )
        )
        for k in range(5):
            t = (k + 0.5) / 5.0
            zb = -largo_total * 0.5 + largo_total * t
            yb = alto_total * t
            piezas.append(_liston_u(f"Balaustre_{lado}_{k}", (x_m, yb + 0.50, zb), (x_m, yb + 1.08, zb), 0.045, 0.045, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=1.4, semilla=46, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/escalinata_tramo.fbx", max_tris=1800, angulo_arista=45.0, apoyar_suelo=True)


def generar_grua_puerto():
    """Grúa portuaria de hierro roblonado en el cantil oeste (signo de desarrollo).

    Plinto giratorio de piedra (frente +Z despejado para la placa de inventario
    «N° 407»), torre de celosía de hierro, pluma diagonal inclinada hacia -X
    (sobre el puerto), tambor de torno y cable con gancho de carga.
    """
    limpiar_escena()
    piezas = []

    # Pedestal circular de piedra con plataforma cuadrada de anclaje.
    piezas.append(_caja_u("BaseCuadradaGrua", (0.0, 0.28, 0.0), (2.70, 0.56, 2.70), material="piedra", bisel=0.03))
    piezas.append(
        revolucion(
            "TamborPiedraGrua",
            [(1.24, 0.54), (1.16, 1.38), (1.28, 1.50), (1.08, 1.62)],
            centro=u(0.0, 0.0, 0.0),
            lados=10,
            material="piedra_clara",
        )
    )
    # Corona metálica giratoria y caja del cabrestante.
    piezas.append(cilindro("CoronaGiro", u(0.0, 1.62, 0.0), 0.32, 1.04, 0.98, lados=10, material="hierro"))
    piezas.append(_caja_u("CasetaTorno", (0.55, 2.38, -0.10), (1.35, 1.05, 1.25), material="hierro", bisel=0.02))
    # Contrapeso de piedra oscura en el extremo +X.
    piezas.append(_caja_u("Contrapeso", (1.52, 2.24, -0.10), (0.85, 0.92, 1.08), material="piedra", bisel=0.02))
    # Tambor de cable de madera oscura y volante de torno.
    piezas.append(cilindro("TamborCable", u(-0.18, 2.35, -0.45), 0.90, 0.28, 0.28, lados=10, material="madera_oscura", rot_deg=(90.0, 0.0, 0.0)))

    # Torre vertical de celosía (4 pies de hierro desde y=1.90 hasta y=5.40).
    p_inf = [(-0.55, 1.90, -0.45), (0.55, 1.90, -0.45), (0.55, 1.90, 0.45), (-0.55, 1.90, 0.45)]
    p_sup = [(-0.34, 5.40, -0.28), (0.34, 5.40, -0.28), (0.34, 5.40, 0.28), (-0.34, 5.40, 0.28)]
    for i in range(4):
        piezas.append(_liston_u(f"PilarTorre_{i}", p_inf[i], p_sup[i], 0.11, 0.11, material="hierro"))
        ni = (i + 1) % 4
        # Dos cruces de San Andrés por cara.
        m0 = tuple((p_inf[i][c] + p_sup[i][c]) * 0.5 for c in range(3))
        m1 = tuple((p_inf[ni][c] + p_sup[ni][c]) * 0.5 for c in range(3))
        piezas.append(_liston_u(f"DiagA_{i}", p_inf[i], m1, 0.055, 0.055, material="hierro"))
        piezas.append(_liston_u(f"DiagB_{i}", m0, p_sup[ni], 0.055, 0.055, material="hierro"))
        piezas.append(_liston_u(f"TravesanoSup_{i}", p_sup[i], p_sup[ni], 0.085, 0.085, material="hierro"))

    # Pluma en celosía proyectada en diagonal hacia -X (larga y expresiva, hasta x=-5.6, y=8.4).
    pluma_base = [(-0.42, 2.20, -0.32), (-0.42, 2.20, 0.32), (-0.42, 2.86, 0.0)]
    pluma_punta = [(-5.45, 7.95, -0.14), (-5.45, 7.95, 0.14), (-5.45, 8.32, 0.0)]
    for i in range(3):
        piezas.append(_liston_u(f"CordonPluma_{i}", pluma_base[i], pluma_punta[i], 0.095, 0.095, material="hierro"))
    for k in range(5):
        t0 = k / 5.0
        t1 = (k + 1) / 5.0
        a0 = tuple(pluma_base[0][c] + (pluma_punta[0][c] - pluma_base[0][c]) * t0 for c in range(3))
        a1 = tuple(pluma_base[2][c] + (pluma_punta[2][c] - pluma_base[2][c]) * t1 for c in range(3))
        b0 = tuple(pluma_base[1][c] + (pluma_punta[1][c] - pluma_base[1][c]) * t0 for c in range(3))
        piezas.append(_liston_u(f"CelosiaPlumaL_{k}", a0, a1, 0.048, 0.048, material="hierro"))
        piezas.append(_liston_u(f"CelosiaPlumaR_{k}", b0, a1, 0.048, 0.048, material="hierro"))

    # Tirante superior de acero desde la cabeza de la torre a la punta de la pluma.
    piezas.append(_liston_u("TiranteCabeza", (0.0, 5.40, 0.0), (-5.40, 8.26, 0.0), 0.055, 0.055, material="hierro"))
    # Polea en la punta y cable con gancho pesado que cuelga a la vista en (-4.8, 2.5, 0).
    piezas.append(cilindro("PoleaPunta", u(-5.48, 7.98, -0.12), 0.24, 0.30, 0.30, lados=10, material="hierro", rot_deg=(90.0, 0.0, 0.0)))
    piezas.append(_liston_u("CableCarga", (-5.48, 7.80, 0.0), (-5.48, 3.15, 0.0), 0.040, 0.040, material="cuerda"))
    # Pasteca y gancho forjado curvo (la «cosa» palpable de la grúa).
    piezas.append(_caja_u("PastecaGancho", (-5.48, 2.98, 0.0), (0.34, 0.42, 0.24), material="hierro", bisel=0.02))
    pts_gancho = [
        u(-5.48, 2.78, 0.0),
        u(-5.48, 2.52, 0.0),
        u(-5.26, 2.30, 0.0),
        u(-5.48, 2.12, 0.0),
        u(-5.76, 2.26, 0.0),
        u(-5.78, 2.48, 0.0),
    ]
    piezas.append(tubo_curvo("GanchoForjado", pts_gancho, 0.068, lados=6, material="hierro"))

    # Dos pescantes de hierro soldados a la torre de la grúa por encima de la caseta para colgar ambos nombres sin que nada flote:
    # izquierda (-X) para «Grue N° 407» (chapa remachada) y derecha (+X) para la tela cosida «La Garúa».
    piezas.append(_liston_u("BrazoNombreIzqSup", (-0.42, 3.55, 0.42), (-2.38, 3.55, 0.42), 0.055, 0.055, material="hierro"))
    piezas.append(_liston_u("BrazoNombreIzqInf", (-0.42, 2.86, 0.42), (-2.38, 2.86, 0.42), 0.045, 0.045, material="hierro"))
    piezas.append(_liston_u("TornapuntaNombreIzq", (-0.46, 2.48, 0.42), (-1.45, 2.86, 0.42), 0.042, 0.042, material="hierro"))

    piezas.append(_liston_u("PescanteTelaDer", (0.42, 3.55, 0.42), (2.28, 3.55, 0.42), 0.055, 0.055, material="hierro"))
    piezas.append(_liston_u("TornapuntaTelaDer", (0.46, 2.94, 0.42), (1.35, 3.55, 0.42), 0.042, 0.042, material="hierro"))
    piezas.append(_liston_u("VarillaInferiorTela", (0.58, 2.84, 0.42), (2.18, 2.84, 0.42), 0.036, 0.036, material="madera_oscura"))

    mano_de_dibujo(piezas, amplitud=0.014, frecuencia=1.4, semilla=47, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/grua_puerto.fbx", max_tris=3200, angulo_arista=45.0, apoyar_suelo=True)


def generar_caja_relectura():
    """Caja portuaria con flejes de hierro y cuerda sobre carretilla de piedra (relectura del mundo 2)."""
    limpiar_escena()
    piezas = []

    # Tarima baja de madera oscura con dos ruedas de hierro recogidas bajo el borde frontal (+Z <= 0.60).
    piezas.append(_caja_u("TarimaBase", (0.0, 0.16, -0.06), (1.84, 0.14, 1.24), material="madera_oscura", bisel=0.015))
    for signo in (-1.0, 1.0):
        piezas.append(cilindro(f"RuedaCarreta_{int(signo)}", u(signo * 0.65, 0.10, 0.44), 0.12, 0.14, 0.14, lados=10, material="hierro", rot_deg=(90.0, 0.0, 0.0)))
        piezas.append(cilindro(f"RuedaTras_{int(signo)}", u(signo * 0.65, 0.10, -0.68), 0.12, 0.14, 0.14, lados=10, material="hierro", rot_deg=(90.0, 0.0, 0.0)))

    # Caja grande de tablas con travesaños diagonales y esquineras de hierro (frente en z <= 0.56).
    piezas.append(_caja_u("CuerpoCaja", (0.0, 0.86, -0.04), (1.44, 1.24, 1.08), material="madera", subdiv=(2, 2, 2), bisel=0.02))
    # Tapa levemente desclavada y girada dejando asomar el interior (saco/granos).
    piezas.append(_caja_u("TapaCaja", (0.05, 1.52, -0.08), (1.46, 0.09, 1.06), material="madera_oscura", bisel=0.01, rot_deg=(4.0, 0.0, 6.0)))

    # Marcos de madera, riostra diagonal y flejes de hierro en el frente y los costados.
    for s_x in (-1.0, 1.0):
        for s_z in (-1.0, 1.0):
            piezas.append(_caja_u(f"Esquinera_{int(s_x)}_{int(s_z)}", (s_x * 0.72, 0.86, -0.04 + s_z * 0.54), (0.09, 1.28, 0.09), material="hierro"))
    for y_f in (0.34, 1.38):
        piezas.append(_caja_u(f"FlejeFrente_{int(y_f * 10)}", (0.0, y_f, 0.51), (1.50, 0.09, 0.04), material="hierro"))
        piezas.append(_caja_u(f"FlejeAtras_{int(y_f * 10)}", (0.0, y_f, -0.59), (1.50, 0.09, 0.04), material="hierro"))
    piezas.append(_liston_u("RiostraCajaFrente", (-0.66, 0.38, 0.51), (0.66, 1.34, 0.51), 0.065, 0.04, material="madera_oscura"))
    piezas.append(_liston_u("AsaCarretaIzq", (-0.92, 0.22, 0.42), (-1.42, 0.62, 0.42), 0.05, 0.05, material="hierro"))
    piezas.append(_liston_u("AsaCarretaDer", (-0.92, 0.22, -0.42), (-1.42, 0.62, -0.42), 0.05, 0.05, material="hierro"))
    piezas.append(_liston_u("BarraAsaCarreta", (-1.42, 0.62, -0.44), (-1.42, 0.62, 0.44), 0.05, 0.05, material="madera_oscura"))

    # Lazos de cuerda portuaria atados al costado.
    pts_cuerda = [
        u(-0.74, 0.24, 0.30),
        u(-0.82, 0.58, 0.36),
        u(-0.78, 1.08, 0.20),
        u(-0.76, 1.46, 0.0),
    ]
    piezas.append(tubo_curvo("CuerdaCaja", pts_cuerda, 0.032, lados=6, material="cuerda"))

    # Segunda caja menor ladeada junto a la principal para armar el grupo de carga.
    piezas.append(_caja_u("CajaMenor", (1.28, 0.42, -0.18), (0.78, 0.72, 0.72), material="madera_oscura", bisel=0.015, rot_deg=(0.0, 0.0, -18.0)))

    mano_de_dibujo(piezas, amplitud=0.011, frecuencia=2.0, semilla=48, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/caja_relectura.fbx", max_tris=1400, angulo_arista=44.0, apoyar_suelo=True)


def generar():
    return {
        "banco_terraza": generar_banco_terraza(),
        "poste_placa": generar_poste_placa(),
        "escalinata_tramo": generar_escalinata_tramo(),
        "grua_puerto": generar_grua_puerto(),
        "caja_relectura": generar_caja_relectura(),
    }


if __name__ == "__main__":
    generar()
