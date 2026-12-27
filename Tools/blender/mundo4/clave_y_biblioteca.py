"""Modelos Blender del signo clave y la Biblioteca de Hierro (Mundo 4: Ciudad Alta).

Referencias:
  - Biblioteca Schoelcher (Martinica) sin copiarla: pabellón octogonal de hierro
    y vidrio con cúpula nervada y linterna.
  - Referencias/dibujos/ig-city-lights.png (siluetas verticales y ventanales).

Exporta en Assets/PortSemblant/Modelos/Mundo4/:
  - estela_nombre.fbx      (Signo clave: el nombre de la ciudad)
  - biblioteca_hierro.fbx  (Biblioteca de hierro en la plaza alta)
  - atril_biblioteca.fbx   (Atril de hierro y madera con volumen abierto)
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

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
    mat,
    prisma_perfil,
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


def _crear_cupula_nervada(nombre, radio, altura, centro_y, lados=8, anillos=6, material="vidrio"):
    """Cúpula octogonal apuntada de hierro y vidrio para la Biblioteca de Hierro."""
    bm = bmesh.new()
    filas = []
    for j in range(anillos):
        t = j / anillos
        ang = t * math.pi * 0.48
        r = radio * (math.cos(ang) ** 0.85)
        y = centro_y + altura * (math.sin(ang) ** 0.92)
        anillo = []
        for i in range(lados):
            a = 2.0 * math.pi * (i + 0.5) / lados
            anillo.append(bm.verts.new(u(math.cos(a) * r, y, math.sin(a) * r)))
        filas.append(anillo)

    cima = bm.verts.new(u(0.0, centro_y + altura + 0.08, 0.0))
    for j in range(len(filas) - 1):
        for i in range(lados):
            ni = (i + 1) % lados
            bm.faces.new((filas[j][i], filas[j][ni], filas[j + 1][ni], filas[j + 1][i]))
    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((filas[-1][i], filas[-1][ni], cima))

    # Tapa inferior cerrada para estanqueidad.
    base_c = bm.verts.new(u(0.0, centro_y, 0.0))
    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((base_c, filas[0][ni], filas[0][i]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(nombre)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat(material))
    return obj


def generar_estela_nombre():
    """Estela cívica del signo clave (piedra y hierro forjado).

    Deja el frente +Z despejado en y=1.35..1.95 (z~0.38) para la placa oficial
    impresa que permanece intacta debajo, y en y=2.35..3.05 dos bastidores
    gemelos de hierro para los dos nombres en disputa («Port-Semblant» y
    «La Otra Orilla»).
    """
    limpiar_escena()
    piezas = []

    # Basamento escalonado de piedra tallada (retranqueado en +Z <= 0.36 para dejar libre la placa frontal).
    piezas.append(_caja_u("GradaInferior", (0.0, 0.12, -0.22), (4.20, 0.24, 1.16), material="piedra", bisel=0.03))
    piezas.append(_caja_u("GradaMedia", (0.0, 0.34, -0.16), (3.55, 0.20, 1.00), material="piedra_clara", bisel=0.025))
    piezas.append(_caja_u("ZocaloEstela", (0.0, 0.56, -0.10), (2.86, 0.24, 0.86), material="piedra", bisel=0.02))

    # Cuerpo central de piedra con frente plano en z=+0.34 donde reposa la placa oficial impresa.
    piezas.append(_caja_u("CuerpoEstela", (0.0, 1.38, 0.02), (2.46, 1.40, 0.64), material="piedra_clara", subdiv=(2, 2, 1), bisel=0.025))
    piezas.append(_caja_u("CornisaMedia", (0.0, 2.13, -0.02), (2.78, 0.14, 0.74), material="piedra", bisel=0.02))

    # Pilastras laterales de hierro fundido que suben hasta sostener ambos nombres en disputa.
    for signo, lado in ((-1.0, "Izq"), (1.0, "Der")):
        x_p = signo * 1.32
        piezas.append(
            revolucion(
                f"ColumnaEstela_{lado}",
                [
                    (0.14, 0.44),
                    (0.13, 0.62),
                    (0.085, 0.72),
                    (0.080, 2.12),
                    (0.11, 2.18),
                    (0.075, 2.26),
                    (0.070, 3.22),
                    (0.11, 3.30),
                    (0.04, 3.44),
                ],
                centro=u(x_p, 0.0, 0.06),
                lados=8,
                material="hierro",
            )
        )
        # Ménsula forjada DEBAJO del bastidor de cada nombre (deja limpio el vano 2.42..3.04).
        pts_mensula = [
            u(signo * 1.34, 1.98, 0.08),
            u(signo * 1.62, 2.08, 0.08),
            u(signo * 1.92, 2.24, 0.08),
            u(signo * 2.12, 2.40, 0.08),
        ]
        piezas.append(tubo_curvo(f"MensulaNombre_{lado}", pts_mensula, 0.036, lados=6, material="hierro"))
        piezas.append(_liston_u(f"TiranteSup_{lado}", (signo * 1.32, 3.06, 0.08), (signo * 2.24, 3.06, 0.08), 0.05, 0.05, material="hierro"))
        piezas.append(_liston_u(f"TiranteInf_{lado}", (signo * 1.32, 2.40, 0.08), (signo * 2.24, 2.40, 0.08), 0.048, 0.048, material="hierro"))
        piezas.append(_liston_u(f"RemateExt_{lado}", (signo * 2.24, 2.36, 0.08), (signo * 2.24, 3.12, 0.08), 0.052, 0.052, material="hierro"))

    # Moldura de piedra que enmarca en el cuerpo central el espacio de la placa oficial impresa.
    piezas.append(_caja_u("MolduraPlacaSup", (0.0, 1.90, 0.34), (1.96, 0.08, 0.08), material="piedra"))
    piezas.append(_caja_u("MolduraPlacaInf", (0.0, 1.08, 0.34), (1.96, 0.08, 0.08), material="piedra"))

    # Arco central superior de hierro forjado que une los dos lados sin imponer jerarquía.
    pts_arco = []
    for k in range(11):
        t = k / 10.0
        a = math.pi * (1.0 - t)
        pts_arco.append(u(math.cos(a) * 1.32, 3.16 + math.sin(a) * 0.62, 0.06))
    piezas.append(tubo_curvo("ArcoCoronacion", pts_arco, 0.048, lados=6, material="hierro"))

    # Cresta fina con tres picas forjadas y travesaño superior.
    piezas.append(_liston_u("TravesanoAlto", (-1.32, 3.16, 0.06), (1.32, 3.16, 0.06), 0.055, 0.055, material="hierro"))
    for idx, x_k in enumerate((-0.72, 0.0, 0.72)):
        h_top = 4.10 if idx == 1 else 3.74
        piezas.append(_liston_u(f"PicaCorona_{idx}", (x_k, 3.16, 0.06), (x_k, h_top, 0.06), 0.038, 0.038, material="hierro"))

    # Bolardos bajos de lectura en los extremos laterales (despejando el frente de la placa oficial).
    for signo in (-1.0, 1.0):
        piezas.append(_liston_u(f"PosteRiel_{int(signo)}", (signo * 1.92, 0.24, 0.26), (signo * 1.92, 0.94, 0.26), 0.052, 0.052, material="hierro"))
        piezas.append(_liston_u(f"BrazoRiel_{int(signo)}", (signo * 1.48, 0.90, 0.26), (signo * 1.96, 0.90, 0.26), 0.045, 0.045, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.011, frecuencia=1.8, semilla=41, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/estela_nombre.fbx", max_tris=2500, angulo_arista=44.0, apoyar_suelo=True)


def generar_biblioteca_hierro():
    """Biblioteca de Hierro de Ciudad Alta (referencia distante: Schoelcher de Martinica).

    Planta octogonal-cuadrada de 11.6 x 11.6 m, altura total ~12.4 m con cúpula
    de hierro y vidrio, galería porticada de arcos calados, frontón de acceso
    al frente (+Z) y estanterías visibles tras los ventanales altos.
    """
    limpiar_escena()
    piezas = []

    ancho = 10.6
    fondo = 9.4
    h_zocalo = 1.15
    h_muro = 6.20
    h_friso = 7.10

    # Basamento de piedra tallada con escalinata frontal de acceso.
    piezas.append(_caja_u("ZocaloBase", (0.0, h_zocalo * 0.5, 0.0), (ancho + 0.8, h_zocalo, fondo + 0.8), material="piedra", bisel=0.04))
    for i in range(3):
        dz = 0.45 * (2 - i)
        piezas.append(_caja_u(f"PeldanoBib_{i}", (0.0, 0.18 + i * 0.36, fondo * 0.5 + 0.55 + dz), (4.6 - i * 0.22, 0.36, 0.52), material="piedra_clara"))

    # Cuerpo principal de piedra clara retranqueado y grandes paños acristalados en los 4 lados.
    piezas.append(_caja_u("NucleoMuros", (0.0, h_zocalo + (h_muro - h_zocalo) * 0.5, 0.0), (ancho - 0.6, h_muro - h_zocalo, fondo - 0.6), material="piedra_clara"))

    # Ventanales altos acristalados con parteluces de hierro (3 por lado largo, 2 por costado).
    for xs in (-3.2, 0.0, 3.2):
        # Fachada frontal (+Z) y trasera (-Z).
        for s_z in (-1.0, 1.0):
            if s_z > 0.0 and abs(xs) < 0.1:
                # Portada central alta de madera oscura y arco de vidrio.
                piezas.append(_caja_u("PortadaMarco", (0.0, 3.20, fondo * 0.5 - 0.18), (2.55, 4.10, 0.26), material="hierro"))
                piezas.append(_caja_u("PortadaHoja", (0.0, 2.75, fondo * 0.5 - 0.20), (2.10, 3.15, 0.18), material="madera_oscura"))
                piezas.append(_caja_u("PortadaMontante", (0.0, 4.65, fondo * 0.5 - 0.18), (2.10, 0.85, 0.16), material="vidrio"))
                continue
            tag = f"{'F' if s_z > 0 else 'T'}_{int(xs * 10)}"
            piezas.append(_caja_u(f"Ventanal_{tag}", (xs, 3.85, s_z * (fondo * 0.5 - 0.24)), (1.95, 3.70, 0.14), material="vidrio"))
            piezas.append(_caja_u(f"ParteluzV_{tag}", (xs, 3.85, s_z * (fondo * 0.5 - 0.18)), (0.09, 3.75, 0.14), material="hierro"))
            piezas.append(_caja_u(f"ParteluzH_{tag}", (xs, 4.35, s_z * (fondo * 0.5 - 0.18)), (1.98, 0.09, 0.14), material="hierro"))
            # Silueta de anaqueles interiores de madera oscura detrás del vidrio.
            piezas.append(_caja_u(f"Anaquel_{tag}", (xs, 3.20, s_z * (fondo * 0.5 - 0.34)), (1.55, 2.20, 0.10), material="madera_oscura"))

    for zs in (-2.2, 2.2):
        for s_x in (-1.0, 1.0):
            tag = f"{'E' if s_x > 0 else 'O'}_{int(zs * 10)}"
            piezas.append(_caja_u(f"VentanalLat_{tag}", (s_x * (ancho * 0.5 - 0.24), 3.85, zs), (0.14, 3.70, 2.15), material="vidrio"))
            piezas.append(_caja_u(f"ParteluzLatV_{tag}", (s_x * (ancho * 0.5 - 0.18), 3.85, zs), (0.14, 3.75, 0.09), material="hierro"))
            piezas.append(_caja_u(f"ParteluzLatH_{tag}", (s_x * (ancho * 0.5 - 0.18), 4.35, zs), (0.14, 0.09, 2.18), material="hierro"))

    # Columnata exterior de hierro fundido (esquinas y tramos) que da el ritmo vertical.
    pos_cols = [
        (-ancho * 0.5, fondo * 0.5),
        (-1.65, fondo * 0.5),
        (1.65, fondo * 0.5),
        (ancho * 0.5, fondo * 0.5),
        (-ancho * 0.5, -fondo * 0.5),
        (ancho * 0.5, -fondo * 0.5),
        (-ancho * 0.5, 0.0),
        (ancho * 0.5, 0.0),
    ]
    for idx, (cx, cz) in enumerate(pos_cols):
        piezas.append(
            revolucion(
                f"ColumnaBib_{idx}",
                [
                    (0.24, h_zocalo),
                    (0.20, h_zocalo + 0.32),
                    (0.14, h_zocalo + 0.48),
                    (0.125, h_muro - 0.35),
                    (0.22, h_muro - 0.08),
                    (0.24, h_muro + 0.08),
                ],
                centro=u(cx, 0.0, cz),
                lados=8,
                material="hierro",
            )
        )

    # Entablamento / friso de hierro fundido, arcos de galería y cornisa volada con marquesina frontal.
    piezas.append(_caja_u("FrisoHierro", (0.0, h_muro + 0.45, 0.0), (ancho + 0.65, 0.90, fondo + 0.65), material="hierro", bisel=0.03))
    piezas.append(_caja_u("CornisaSuperior", (0.0, h_friso + 0.14, 0.0), (ancho + 1.25, 0.28, fondo + 1.25), material="hierro", bisel=0.03))
    # Arcos de hierro entre las columnas de la fachada frontal (+Z) y laterales.
    arcos_fachada = [
        ((-ancho * 0.5, fondo * 0.5), (-1.65, fondo * 0.5)),
        ((-1.65, fondo * 0.5), (1.65, fondo * 0.5)),
        ((1.65, fondo * 0.5), (ancho * 0.5, fondo * 0.5)),
        ((-ancho * 0.5, -fondo * 0.5), (-ancho * 0.5, 0.0)),
        ((-ancho * 0.5, 0.0), (-ancho * 0.5, fondo * 0.5)),
        ((ancho * 0.5, -fondo * 0.5), (ancho * 0.5, 0.0)),
        ((ancho * 0.5, 0.0), (ancho * 0.5, fondo * 0.5)),
    ]
    for idx_a, ((x0, z0), (x1, z1)) in enumerate(arcos_fachada):
        pts_a = []
        for k in range(7):
            t = k / 6.0
            xa = x0 + (x1 - x0) * t
            za = z0 + (z1 - z0) * t
            ya = h_muro - 0.68 + math.sin(math.pi * t) * 0.58
            pts_a.append(u(xa, ya, za))
        piezas.append(tubo_curvo(f"ArcoGaleria_{idx_a}", pts_a, 0.055, lados=5, material="hierro"))

    # Crestería perimetral ligera sobre la cornisa.
    for s_z in (-1.0, 1.0):
        piezas.append(_liston_u(f"CrestaZ_{int(s_z)}", (-ancho * 0.52, h_friso + 0.52, s_z * fondo * 0.52), (ancho * 0.52, h_friso + 0.52, s_z * fondo * 0.52), 0.045, 0.045, material="hierro"))
    for s_x in (-1.0, 1.0):
        piezas.append(_liston_u(f"CrestaX_{int(s_x)}", (s_x * ancho * 0.52, h_friso + 0.52, -fondo * 0.52), (s_x * ancho * 0.52, h_friso + 0.52, fondo * 0.52), 0.045, 0.045, material="hierro"))

    # Marquesina de hierro y vidrio sobre el pórtico frontal (+Z).
    piezas.append(_caja_u("Marquesina", (0.0, 5.45, fondo * 0.5 + 0.95), (4.60, 0.14, 1.85), material="hierro", rot_deg=(-12.0, 0.0, 0.0)))

    # Tambor octogonal + cúpula de vidrio y costillas de hierro + linterna alta.
    piezas.append(
        revolucion(
            "TamborCupula",
            [(3.85, h_friso + 0.25), (3.85, h_friso + 1.45), (3.95, h_friso + 1.62), (3.65, h_friso + 1.70)],
            centro=u(0.0, 0.0, 0.0),
            lados=8,
            material="hierro",
            rot_deg=(0.0, 0.0, 22.5),
        )
    )
    piezas.append(_crear_cupula_nervada("CupulaVidrio", radio=3.55, altura=2.85, centro_y=h_friso + 1.65, lados=8, anillos=5, material="vidrio"))

    # 8 costillas exteriores de hierro sobre las aristas de la cúpula.
    for i in range(8):
        a = 2.0 * math.pi * (i + 0.5) / 8.0
        pts_nervio = []
        for j in range(6):
            t = j / 5.0
            ang = t * math.pi * 0.48
            r = 3.62 * (math.cos(ang) ** 0.85)
            y = h_friso + 1.65 + 2.90 * (math.sin(ang) ** 0.92)
            pts_nervio.append(u(math.cos(a) * r, y, math.sin(a) * r))
        piezas.append(tubo_curvo(f"CostillaCupula_{i}", pts_nervio, 0.058, lados=5, material="hierro"))

    # Linterna superior octogonal y aguja de remate (silueta inconfundible desde la llegada).
    y_lint = h_friso + 4.42
    piezas.append(
        revolucion(
            "LinternaBase",
            [(0.95, y_lint), (0.95, y_lint + 0.95), (1.12, y_lint + 1.10), (0.55, y_lint + 1.55), (0.06, y_lint + 2.15)],
            centro=u(0.0, 0.0, 0.0),
            lados=8,
            material="hierro",
            rot_deg=(0.0, 0.0, 22.5),
        )
    )

    mano_de_dibujo(piezas, amplitud=0.015, frecuencia=1.1, semilla=42, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/biblioteca_hierro.fbx", max_tris=4000, angulo_arista=46.0, apoyar_suelo=True)


def generar_atril_biblioteca():
    """Atril de lectura de hierro fundido y madera con libro abierto y tomos apilados."""
    limpiar_escena()
    piezas = []

    # Pie trípode y columna torneada de hierro fundido.
    piezas.append(
        revolucion(
            "FusteAtril",
            [
                (0.30, 0.0),
                (0.28, 0.08),
                (0.14, 0.22),
                (0.055, 0.34),
                (0.048, 0.96),
                (0.085, 1.04),
                (0.065, 1.12),
            ],
            centro=u(0.0, 0.0, 0.0),
            lados=8,
            material="hierro",
        )
    )
    for k in range(3):
        a = 2.0 * math.pi * k / 3.0 + math.pi / 6.0
        piezas.append(_liston_u(f"PataAtril_{k}", (0.0, 0.14, 0.0), (math.cos(a) * 0.38, 0.03, math.sin(a) * 0.38), 0.055, 0.05, material="hierro"))

    # Tablero inclinado hacia el frente (+Z en Unity con rot_deg X negativo en Blender) y tope frontal limpio.
    piezas.append(_caja_u("TableroAtril", (0.0, 1.18, 0.02), (0.86, 0.055, 0.62), material="madera_oscura", bisel=0.01, rot_deg=(-22.0, 0.0, 0.0)))
    piezas.append(_caja_u("TopeLibros", (0.0, 1.07, 0.29), (0.86, 0.075, 0.045), material="hierro", rot_deg=(-22.0, 0.0, 0.0)))

    # Libro abierto de gran formato apoyado sobre el tablero inclinado.
    piezas.append(_caja_u("TapaLibro", (0.0, 1.225, 0.02), (0.72, 0.025, 0.48), material="madera_oscura", rot_deg=(-22.0, 0.0, 0.0)))
    piezas.append(_caja_u("PaginaIzq", (-0.17, 1.26, 0.03), (0.32, 0.032, 0.44), material="piedra_clara", rot_deg=(-22.0, 6.0, 0.0)))
    piezas.append(_caja_u("PaginaDer", (0.17, 1.26, 0.03), (0.32, 0.032, 0.44), material="piedra_clara", rot_deg=(-22.0, -6.0, 0.0)))

    # Pequeña pila de tres tomos al pie del atril.
    piezas.append(_caja_u("Tomo1", (0.38, 0.05, 0.10), (0.36, 0.10, 0.26), material="madera_oscura", rot_deg=(0.0, 0.0, 14.0)))
    piezas.append(_caja_u("Tomo2", (0.36, 0.145, 0.11), (0.33, 0.09, 0.24), material="madera", rot_deg=(0.0, 0.0, -8.0)))
    piezas.append(_caja_u("Tomo3", (0.38, 0.23, 0.09), (0.30, 0.08, 0.22), material="madera_oscura", rot_deg=(0.0, 0.0, 22.0)))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.2, semilla=43, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/atril_biblioteca.fbx", max_tris=1200, angulo_arista=45.0, apoyar_suelo=True)


def generar():
    return {
        "estela_nombre": generar_estela_nombre(),
        "biblioteca_hierro": generar_biblioteca_hierro(),
        "atril_biblioteca": generar_atril_biblioteca(),
    }


if __name__ == "__main__":
    generar()
