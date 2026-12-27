"""Genera los modelos del signo clave del Mundo 2 (Almacenes del muelle):
  1. Mundo2/almacen_saco_cafe.fbx  — Saco de café monumental sobre tarima con marca de mano, atadura y granos derramados.
  2. Mundo2/almacen_bascula.fbx    — Báscula portuaria de plataforma y romana con contrapesos y cuadrante alto.

Referencias visuales:
  - ig-is-it-gone.png: volumen ovoide blando y asimétrico con tinta corrida.
  - ig-muerte-y-mano.png: mano abierta con dedos marcados en relieve.
  - ig-girasol.png e ig-city-lights.png: ligero desplome dibujado a mano y forja portuaria.

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo2/clave_cafe.py
"""

import math
import os
import sys

import bmesh

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun_m2 import (  # noqa: E402
    caja_u,
    cilindro,
    esfera_organica,
    exportar_modelo,
    limpiar_escena,
    liston_u,
    malla_bm,
    mano_cohesiva,
    prisma_perfil,
    revolucion,
    rotar_y_unity,
    rotar_z_unity,
    tubo_curvo,
    u,
)


# ---------------------------------------------------------------------------
# 1. SACO DE CAFÉ MONUMENTAL CON MARCA DE MANO (almacen_saco_cafe.fbx)
#    Signo central del mundo: más grande (~2.45 x 2.38 x 1.65 m), sobre tarima
#    pesada, mano abierta bien legible al frente (+Z) y cascada de granos.
# ---------------------------------------------------------------------------

def _construir_cuerpo_saco(nombre, centro_u, rx, ry_alto, rz, material, semilla=1, inclinar_x=0.0):
    """Construye un saco de arpillera abombado, con cintura atada, orejas superiores y pliegues blandos."""
    bm = bmesh.new()
    cx, cy, cz = centro_u
    lados = 14
    niveles = [
        # (frac_y, esc_x, esc_z, desfase_x)
        (0.00, 0.78, 0.74, 0.00),
        (0.10, 0.98, 0.94, 0.02),
        (0.28, 1.06, 1.02, 0.03),
        (0.50, 1.00, 0.96, 0.01),
        (0.70, 0.84, 0.80, -0.02),
        (0.84, 0.56, 0.50, -0.02),
        (0.90, 0.34, 0.30, -0.01),  # cuello apretado por la cuerda
        (0.96, 0.44, 0.34, 0.00),   # corona arrugada arriba
        (1.00, 0.30, 0.22, 0.01),
    ]

    anillos = []
    for j, (fy, ex, ez, dx) in enumerate(niveles):
        y = cy + fy * ry_alto
        anillo = []
        for i in range(lados):
            a = 2.0 * math.pi * i / lados
            ca, sa = math.cos(a), math.sin(a)
            # Orejas suaves en los costados inferiores y superiores, típicas de saco cosido.
            oreja = 1.0 + 0.08 * math.cos(2.0 * a) * (1.0 - abs(fy - 0.25))
            # Pliegues orgánicos verticales cerca del cuello.
            pliegue = 1.0 + 0.07 * math.sin(a * 5.0 + semilla) * max(0.0, (fy - 0.65) / 0.35)
            # Pequeño abombamiento asimétrico del grano asentado.
            asimetria = 1.0 + 0.05 * math.sin(a + fy * 3.1 + semilla * 1.7)
            px = cx + dx * rx + (y - cy) * inclinar_x + ca * rx * ex * oreja * pliegue * asimetria
            pz = cz + sa * rz * ez * pliegue * asimetria
            # Sutil fruncido arriba en la boca del saco.
            dy = 0.03 * math.sin(a * 3.0 + semilla) * max(0.0, (fy - 0.88) / 0.12)
            anillo.append(bm.verts.new(u(px, y + dy, pz)))
        anillos.append(anillo)

    for j in range(len(anillos) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((anillos[j][i], anillos[j][ni], anillos[j + 1][ni], anillos[j + 1][i]))

    c_inf = bm.verts.new(u(cx, cy, cz))
    c_sup = bm.verts.new(u(cx + ry_alto * inclinar_x, cy + ry_alto * 0.99, cz))
    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((c_inf, anillos[0][ni], anillos[0][i]))
        bm.faces.new((c_sup, anillos[-1][i], anillos[-1][ni]))

    return malla_bm(nombre, bm, material)


def construir_saco_cafe():
    limpiar_escena()
    piezas = []

    # 1. Tarima pesada de carga sobre tres vigas gruesas (altura total 0.22 m, ancho 2.30 m).
    for sx in (-0.96, 0.0, 0.96):
        piezas.append(caja_u(f"TarimaViga_{sx:.2f}", sx, 0.075, 0.0, 0.18, 0.15, 1.56, material="madera_oscura"))
    for k in range(6):
        tz = -0.62 + k * 0.248
        piezas.append(caja_u(f"TarimaTabla_{k}", 0.0, 0.185, tz, 2.28, 0.06, 0.205, material="madera"))

    # 2. Saco protagonista monumental de café (acento puro: saco_acento), 2.16 m de alto sobre la tarima.
    piezas.append(
        _construir_cuerpo_saco(
            "SacoCafePrincipal",
            centro_u=(-0.14, 0.21, 0.02),
            rx=0.72,
            ry_alto=2.14,
            rz=0.56,
            material="saco_acento",
            semilla=7,
            inclinar_x=0.04,
        )
    )

    # Doble vuelta gruesa de cuerda de cáñamo apretando el cuello + cabos colgantes.
    for v_idx, vy in enumerate((2.08, 2.15)):
        pts_c = [
            u(-0.06 + math.cos(2.0 * math.pi * i / 12.0) * 0.29, vy, 0.02 + math.sin(2.0 * math.pi * i / 12.0) * 0.24)
            for i in range(12)
        ]
        piezas.append(tubo_curvo(f"AtaduraCuello_{v_idx}", pts_c, 0.036, lados=5, material="cuerda", cerrar=True))
    piezas.append(
        tubo_curvo(
            "CaboSuelto",
            [u(0.20, 2.10, 0.18), u(0.34, 1.88, 0.28), u(0.40, 1.62, 0.34)],
            [0.032, 0.026, 0.020],
            lados=5,
            material="cuerda",
        )
    )

    # Orejas cosidas en las dos esquinas bajas del saco.
    for signo, nom in ((-1.0, "Izq"), (1.0, "Der")):
        oreja = esfera_organica(
            f"OrejaBase_{nom}",
            centro=u(-0.14 + signo * 0.66, 0.34, 0.08),
            radios=(0.18, 0.14, 0.12),
            seg_u=8,
            seg_v=5,
            material="saco_acento",
            ruido=0.08,
            semilla=3 if signo < 0 else 5,
        )
        piezas.append(oreja)

    # 3. MARCA DE UNA MANO amplia y contundente en bajorrelieve de tierra roja/café en la cara frontal (+Z).
    z_marca = 0.585
    x_m, y_m = -0.14, 1.14
    piezas.append(
        esfera_organica(
            "ManoPalma",
            centro=u(x_m, y_m, z_marca),
            radios=(0.165, 0.048, 0.175),
            seg_u=10,
            seg_v=6,
            material="marca_mano",
            ruido=0.06,
            semilla=11,
        )
    )
    dedos = [
        (-0.14, -0.03, -0.29, 0.09, 0.035),  # pulgar
        (-0.10, 0.13, -0.15, 0.36, 0.032),   # índice
        (-0.01, 0.15, -0.01, 0.42, 0.034),   # corazón
        (0.08, 0.14, 0.12, 0.37, 0.031),     # anular
        (0.14, 0.09, 0.23, 0.27, 0.028),     # meñique
    ]
    for idx, (ax, ay, bx, by, r_d) in enumerate(dedos):
        pts_d = [
            u(x_m + ax, y_m + ay, z_marca - 0.008),
            u(x_m + (ax + bx) * 0.5, y_m + (ay + by) * 0.5, z_marca + 0.010),
            u(x_m + bx, y_m + by, z_marca - 0.015),
        ]
        piezas.append(tubo_curvo(f"ManoDedo_{idx}", pts_d, [r_d, r_d * 0.92, r_d * 0.72], lados=5, material="marca_mano"))

    # 4. Segundo saco inclinado/apoyado a la derecha (+X) con boca entreabierta y granos derramados.
    saco_apoyo = _construir_cuerpo_saco(
        "SacoApoyoDer",
        centro_u=(0.76, 0.21, -0.08),
        rx=0.44,
        ry_alto=1.32,
        rz=0.38,
        material="saco",
        semilla=19,
        inclinar_x=-0.16,
    )
    rotar_y_unity(saco_apoyo, (0.76, 0.21, -0.08), -22.0)
    piezas.append(saco_apoyo)

    # Derrame generoso de granos y polvo de café cayendo por el frente y costado de la tarima.
    piezas.append(
        esfera_organica(
            "MontonPolvoCafeA",
            centro=u(0.38, 0.25, 0.58),
            radios=(0.42, 0.32, 0.11),
            seg_u=10,
            seg_v=5,
            material="cafe",
            ruido=0.14,
            semilla=23,
        )
    )
    piezas.append(
        esfera_organica(
            "MontonPolvoCafeB",
            centro=u(0.76, 0.07, 0.68),
            radios=(0.34, 0.26, 0.075),
            seg_u=8,
            seg_v=4,
            material="tierra_roja",
            ruido=0.16,
            semilla=29,
        )
    )
    for g_idx, (gx, gy, gz) in enumerate([
        (0.20, 0.25, 0.66), (0.50, 0.25, 0.70), (0.02, 0.25, 0.68),
        (0.62, 0.08, 0.76), (0.90, 0.06, 0.74), (-0.18, 0.24, 0.64),
    ]):
        piezas.append(
            esfera_organica(
                f"Grano_{g_idx}",
                centro=u(gx, gy, gz),
                radios=(0.056, 0.036, 0.032),
                seg_u=6,
                seg_v=4,
                material="cafe",
                ruido=0.05,
                semilla=31 + g_idx,
            )
        )

    mano_cohesiva(piezas, amplitud=0.010, frecuencia=1.6, semilla=41, proteger_suelo=True, inclinar_xy=(0.012, 0.004))
    return exportar_modelo(piezas, "Mundo2/almacen_saco_cafe.fbx", max_tris=2400, angulo_arista=48.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 2. BÁSCULA PORTUARIA DE ROMANA (almacen_bascula.fbx)
#    Plataforma de madera y hierro, columna acanalada, barra graduada con pilón
#    corredizo, platillo colgante cargado de pesas de tarifa y arco indicador.
#    Huella ~2.10 x 2.36 x 1.38 m.
# ---------------------------------------------------------------------------

def construir_bascula():
    limpiar_escena()
    piezas = []

    # 1. Bastidor de fundición con 4 patas cortas y plataforma entablada (lado izquierdo -X).
    piezas.append(caja_u("BastidorBase", -0.22, 0.14, 0.0, 1.36, 0.16, 1.18, material="hierro"))
    for sx in (-0.84, 0.40):
        for sz in (-0.52, 0.52):
            piezas.append(cilindro(f"RuedaPata_{sx:.1f}_{sz:.1f}", u(sx, 0.0, sz), 0.12, 0.085, 0.07, lados=8, material="hierro"))

    # Plataforma de pesaje ligeramente elevada con 5 tablones de madera.
    piezas.append(caja_u("MarcoPlataforma", -0.22, 0.25, 0.0, 1.24, 0.07, 1.06, material="hierro"))
    for k in range(5):
        tz = -0.40 + k * 0.20
        piezas.append(caja_u(f"TablaPlat_{k}", -0.22, 0.295, tz, 1.16, 0.038, 0.17, material="madera"))

    # Respaldo / guardasacos de hierro en el lado derecho de la plataforma (+X).
    for sz in (-0.42, 0.42):
        piezas.append(caja_u(f"PosteRespaldo_{sz:.1f}", 0.36, 0.84, sz, 0.08, 1.12, 0.08, material="hierro"))
    for ty in (0.62, 1.04, 1.36):
        piezas.append(caja_u(f"BarraRespaldo_{ty:.1f}", 0.36, ty, 0.0, 0.06, 0.07, 0.90, material="hierro"))

    # 2. Columna principal de fundición a la derecha (+X = 0.58) con pedestal moldeado y arco de lectura.
    perfil_col = [
        (0.24, 0.00),
        (0.24, 0.12),
        (0.18, 0.24),
        (0.14, 0.42),
        (0.11, 1.20),
        (0.13, 1.38),
        (0.10, 1.66),
        (0.15, 1.80),
        (0.15, 1.92),
    ]
    piezas.append(revolucion("ColumnaBascula", perfil_col, centro=u(0.58, 0.0, 0.0), lados=8, material="hierro"))

    # Horquilla superior que sostiene el brazo de la romana.
    piezas.append(caja_u("CabezaHorquilla", 0.58, 2.02, 0.0, 0.32, 0.22, 0.24, material="hierro"))
    piezas.append(cilindro("PivoteBrazo", u(0.58, 2.04, -0.15), 0.30, 0.045, 0.045, lados=8, material="laton", rot_deg=(-90.0, 0.0, 0.0)))

    # 3. Gran brazo de romana inclinado (inclinación ligera hacia la derecha: el peso de las tarifas vence).
    brazo_a = (-0.54, 2.18, 0.0)
    brazo_b = (1.02, 1.88, 0.0)
    piezas.append(liston_u("BrazoRomanaPrincipal", brazo_a, brazo_b, ancho=0.075, alto=0.11, material="laton"))
    # Regla paralela inferior de contrapeso fino.
    piezas.append(liston_u("BrazoRomanaFino", (-0.18, 2.01, 0.0), (0.94, 1.79, 0.0), ancho=0.045, alto=0.048, material="hierro"))

    # Pilón corredizo de latón desplazado hacia el lado de la tarifa (+X).
    pilon = caja_u("PilonCorredizo", 0.34, 1.98, 0.0, 0.16, 0.20, 0.13, material="laton")
    rotar_z_unity(pilon, (0.34, 1.98, 0.0), -10.5)
    piezas.append(pilon)

    # Varilla vertical de transmisión conectando la plataforma con el brazo izquierdo.
    piezas.append(liston_u("VarillaTransmision", (0.28, 0.26, 0.0), (0.28, 2.04, 0.0), ancho=0.045, alto=0.045, material="hierro"))

    # 4. Cuadrante semicircular de hierro y latón coronando la báscula (silueta icónica en altura).
    pts_arco = []
    for k in range(11):
        ang = math.radians(15.0 + k * 15.0)
        pts_arco.append(u(0.58 + math.cos(ang) * 0.36, 2.04 + math.sin(ang) * 0.32, 0.0))
    piezas.append(tubo_curvo("ArcoCuadrante", pts_arco, 0.034, lados=6, material="laton"))
    # Aguja indicadora desplazada hacia la derecha (desequilibrio visible sin texto).
    piezas.append(liston_u("AgujaIndicadora", (0.58, 2.04, 0.03), (0.76, 2.30, 0.03), ancho=0.028, alto=0.028, material="hierro"))

    # 5. Platillo colgante en el extremo derecho (+X = 1.00) cargado con pila de pesas de fundición.
    piezas.append(liston_u("VarillaPlatillo", (0.98, 1.88, 0.0), (0.98, 1.12, 0.0), ancho=0.032, alto=0.032, material="hierro"))
    # Brazo y gancho frontal para colgar físicamente la etiqueta de tarifa (nada flota).
    piezas.append(liston_u("GanchoTarifaA", (0.98, 1.86, 0.0), (0.98, 1.84, 0.21), ancho=0.028, alto=0.028, material="hierro"))
    piezas.append(liston_u("GanchoTarifaB", (0.98, 1.84, 0.21), (0.98, 1.72, 0.21), ancho=0.022, alto=0.022, material="hierro"))
    piezas.append(cilindro("PlatilloPesas", u(0.98, 1.04, 0.0), 0.08, 0.26, 0.28, lados=10, material="hierro"))
    # Cuatro pesas apiladas en pirámide (evocan las tarifas añadidas que inclinan la balanza).
    for idx_p, (r_p, h_p, y_p, mat_p) in enumerate([
        (0.22, 0.11, 1.12, "hierro"),
        (0.19, 0.10, 1.23, "laton"),
        (0.16, 0.10, 1.33, "hierro"),
        (0.13, 0.09, 1.43, "laton"),
    ]):
        piezas.append(cilindro(f"PesaTarifa_{idx_p}", u(0.98, y_p, 0.0), h_p, r_p, r_p * 0.94, lados=10, material=mat_p))

    # Pequeño saco de muestra apoyado en la plataforma para dar escala inmediata.
    saco_muestra = _construir_cuerpo_saco(
        "SacoSobreBascula",
        centro_u=(-0.34, 0.31, -0.04),
        rx=0.34,
        ry_alto=0.82,
        rz=0.28,
        material="saco",
        semilla=53,
        inclinar_x=0.08,
    )
    piezas.append(saco_muestra)

    mano_cohesiva(piezas, amplitud=0.007, frecuencia=1.9, semilla=61, proteger_suelo=True, inclinar_xy=(-0.010, 0.004))
    return exportar_modelo(piezas, "Mundo2/almacen_bascula.fbx", max_tris=2200, angulo_arista=45.0, apoyar_suelo=True)


def main():
    construir_saco_cafe()
    construir_bascula()


if __name__ == "__main__":
    main()
