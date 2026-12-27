"""Genera las piezas de fachada de almacén y la silueta acristalada de El Pasaje:
  1. Mundo2/almacen_porton_carril.fbx  — Portón corredizo de madera sobre carril de hierro, roldanas y placa de muelle.
  2. Mundo2/almacen_ventana_alta.fbx   — Ventanal alto con parteluces, viga de izado y polea con cabo colgante.
  3. Mundo2/almacen_estiba_sacos.fbx   — Estiba densa de sacos atados y cajas de carga sobre tarima portuaria.
  4. Mundo2/almacen_pasaje_silueta.fbx — Silueta de vidrio y hierro de El Pasaje: 3 vanos de galería abovedada con
                                         arcos de forja, escaparates acristalados y faroles colgantes.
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
    rotar_y_unity,
    tubo_curvo,
    u,
)


# ---------------------------------------------------------------------------
# 1. PORTÓN CORREDIZO CON CARRIL Y NÚMERO DE MUELLE (almacen_porton_carril.fbx)
#    Se apoya contra la fachada mirando a +Z Unity. Ancho ~4.8 m, alto ~5.3 m.
# ---------------------------------------------------------------------------

def construir_porton_carril():
    limpiar_escena()
    piezas = []

    # Marco profundo de piedra/hierro rodeando el vano del portón.
    for sx in (-2.05, 2.05):
        piezas.append(caja_u(f"JambaPorton_{sx:.1f}", sx, 2.20, 0.08, 0.28, 4.40, 0.34, material="piedra"))
    piezas.append(caja_u("DintelPorton", 0.0, 4.45, 0.08, 4.45, 0.28, 0.38, material="piedra"))

    # Fondo oscuro de la nave entreabierta (al deslizar una hoja se percibe profundidad real).
    piezas.append(caja_u("HuecoInterior", 0.0, 2.15, -0.02, 3.85, 4.28, 0.10, material="hierro"))

    # Carril superior de hierro sobresaliendo hacia la derecha para el deslizamiento de las hojas.
    piezas.append(caja_u("CarrilSuperior", 0.45, 4.56, 0.34, 5.40, 0.14, 0.12, material="hierro"))
    for rx in (-2.05, -0.75, 0.55, 1.85, 2.95):
        piezas.append(caja_u(f"SoporteCarril_{rx:.1f}", rx, 4.56, 0.22, 0.10, 0.24, 0.28, material="hierro"))

    # Hoja izquierda cerrada y hoja derecha entreabierta (desplazada +0.42 m en X) con refuerzos en Z.
    hojas = [(-0.96, "Izq"), (1.36, "Der")]
    for hx, nom in hojas:
        piezas.append(caja_u(f"HojaTabla_{nom}", hx, 2.14, 0.22, 1.86, 4.18, 0.12, material="madera"))
        # Bastidores horizontales y verticales de madera oscura.
        for by in (0.24, 2.14, 4.02):
            piezas.append(caja_u(f"Travesano_{nom}_{by:.1f}", hx, by, 0.29, 1.88, 0.18, 0.07, material="madera_oscura"))
        for bx in (-0.84, 0.0, 0.84):
            piezas.append(caja_u(f"Montante_{nom}_{bx:.1f}", hx + bx, 2.14, 0.29, 0.14, 4.18, 0.06, material="madera_oscura"))
        # Tornapuntas diagonales.
        piezas.append(liston_u(f"DiagInf_{nom}", (hx - 0.78, 0.34, 0.30), (hx + 0.78, 2.04, 0.30), ancho=0.11, alto=0.05, material="madera_oscura"))
        piezas.append(liston_u(f"DiagSup_{nom}", (hx - 0.78, 2.24, 0.30), (hx + 0.78, 3.92, 0.30), ancho=0.11, alto=0.05, material="madera_oscura"))
        # Roldanas y herrajes colgando la hoja del carril de hierro.
        for dx in (-0.62, 0.62):
            piezas.append(caja_u(f"PletinaRoldana_{nom}_{dx:.1f}", hx + dx, 4.22, 0.34, 0.10, 0.72, 0.06, material="hierro"))
            piezas.append(cilindro(f"Roldana_{nom}_{dx:.1f}", u(hx + dx, 4.56, 0.27), 0.14, 0.13, 0.13, lados=8, material="hierro", rot_deg=(-90.0, 0.0, 0.0)))
        # Tirador de hierro.
        piezas.append(caja_u(f"Tirador_{nom}", hx + (-0.64 if nom == "Der" else 0.64), 1.48, 0.36, 0.07, 0.42, 0.10, material="hierro"))

    # Placa alta de número de muelle con marco metálico y barras romanas en relieve sobre el dintel.
    piezas.append(caja_u("MarcoNumeroMuelle", 0.0, 5.02, 0.20, 1.38, 0.56, 0.08, material="hierro"))
    piezas.append(caja_u("FondoNumeroMuelle", 0.0, 5.02, 0.25, 1.20, 0.42, 0.04, material="piedra_clara"))
    for bx in (-0.28, 0.0, 0.28):
        piezas.append(caja_u(f"TrazoNum_{bx:.2f}", bx, 5.02, 0.285, 0.09, 0.28, 0.03, material="hierro"))
    piezas.append(caja_u("TopeNumSup", 0.0, 5.16, 0.285, 0.72, 0.05, 0.03, material="hierro"))
    piezas.append(caja_u("TopeNumInf", 0.0, 4.88, 0.285, 0.72, 0.05, 0.03, material="hierro"))

    mano_cohesiva(piezas, amplitud=0.009, frecuencia=1.4, semilla=11, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_porton_carril.fbx", max_tris=1800, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 2. VENTANAL ALTO CON POLEA DE IZADO (almacen_ventana_alta.fbx)
#    Ventana industrial de 6 cuarterones de vidrio + viga de carga sobresaliente
#    con rueda de polea, cabo tenso y gancho colgando. Origen en base (y=0).
# ---------------------------------------------------------------------------

def construir_ventana_alta():
    limpiar_escena()
    piezas = []

    # Marco profundo del ventanal (ancho 3.2 m, alto 1.85 m, centrado en y = 1.05).
    piezas.append(caja_u("AlfeizarVentana", 0.0, 0.10, 0.14, 3.36, 0.20, 0.34, material="piedra"))
    piezas.append(caja_u("DintelVentana", 0.0, 2.02, 0.12, 3.36, 0.20, 0.28, material="piedra"))
    for sx in (-1.58, 1.58):
        piezas.append(caja_u(f"JambaVent_{sx:.1f}", sx, 1.06, 0.10, 0.20, 1.86, 0.26, material="piedra"))

    # Plano de vidrio brillante (recibe la luz de media mañana) y retícula industrial de hierro (3 x 2).
    piezas.append(caja_u("CristalVentana", 0.0, 1.06, 0.04, 2.98, 1.66, 0.05, material="vidrio"))
    for mx in (-0.52, 0.52):
        piezas.append(caja_u(f"ParteluzV_{mx:.2f}", mx, 1.06, 0.10, 0.08, 1.72, 0.10, material="hierro"))
    piezas.append(caja_u("ParteluzH", 0.0, 1.06, 0.10, 3.04, 0.08, 0.10, material="hierro"))

    # Viga de izado (pescante de polea) saliendo desde el dintel hacia +Z con tornapunta inferior.
    piezas.append(caja_u("VigaPolea", 0.0, 2.24, 0.72, 0.18, 0.20, 1.48, material="madera_oscura"))
    piezas.append(liston_u("TornapuntaPolea", (0.0, 1.98, 0.12), (0.0, 2.18, 1.12), ancho=0.10, alto=0.10, material="hierro"))

    # Rueda de polea de hierro en la punta + cabo colgante con gancho de carga.
    piezas.append(caja_u("ArmaduraPolea", 0.0, 1.98, 1.32, 0.12, 0.34, 0.16, material="hierro"))
    piezas.append(cilindro("RuedaPolea", u(-0.07, 1.94, 1.32), 0.14, 0.16, 0.16, lados=10, material="laton", rot_deg=(0.0, 0.0, -90.0)))
    piezas.append(
        tubo_curvo(
            "CaboPoleaA",
            [u(0.0, 1.94, 1.44), u(0.02, 1.15, 1.48), u(-0.02, 0.35, 1.44)],
            0.026,
            lados=5,
            material="cuerda",
        )
    )
    piezas.append(
        tubo_curvo(
            "CaboPoleaB",
            [u(0.0, 1.94, 1.20), u(-0.02, 1.25, 1.12), u(0.0, 0.65, 1.02)],
            0.024,
            lados=5,
            material="cuerda",
        )
    )
    # Gancho curvo de forja en la punta del cabo principal.
    piezas.append(
        tubo_curvo(
            "GanchoCarga",
            [u(-0.02, 0.36, 1.44), u(-0.02, 0.22, 1.44), u(-0.02, 0.12, 1.34), u(-0.02, 0.14, 1.24), u(-0.02, 0.24, 1.22)],
            0.024,
            lados=5,
            material="hierro",
        )
    )

    mano_cohesiva(piezas, amplitud=0.008, frecuencia=1.8, semilla=23, proteger_suelo=False)
    return exportar_modelo(piezas, "Mundo2/almacen_ventana_alta.fbx", max_tris=1400, angulo_arista=45.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 3. ESTIBA DE SACOS Y CAJAS SOBRE TARIMA (almacen_estiba_sacos.fbx)
#    Módulo denso de carga apilada para vestir esquinas, primeros términos y
#    pies de fachada. Huella ~2.45 x 1.85 x 1.60 m.
# ---------------------------------------------------------------------------

def construir_estiba_sacos():
    limpiar_escena()
    piezas = []

    # Tarima de madera oscura.
    for sx in (-0.98, 0.0, 0.98):
        piezas.append(caja_u(f"VigaEstiba_{sx:.1f}", sx, 0.06, 0.0, 0.14, 0.12, 1.42, material="madera_oscura"))
    for k in range(5):
        piezas.append(caja_u(f"TablaEstiba_{k}", 0.0, 0.145, -0.56 + k * 0.28, 2.28, 0.05, 0.23, material="madera"))

    # Dos cajas de estiba a la izquierda y atrás.
    piezas.append(caja_u("CajaEstibaA", -0.56, 0.62, -0.14, 0.96, 0.90, 0.88, material="madera"))
    piezas.append(caja_u("MarcoCajaA", -0.56, 0.62, 0.31, 0.98, 0.92, 0.05, material="madera_oscura"))
    c_sup = caja_u("CajaEstibaB", -0.48, 1.42, -0.16, 0.78, 0.72, 0.74, material="madera")
    rotar_y_unity(c_sup, (-0.48, 1.42, -0.16), 9.0)
    piezas.append(c_sup)

    # Tres sacos de arpillera apilados tumbados y uno erguido a la derecha.
    sacos = [
        (0.52, 0.42, 0.16, 0.56, 0.34, 0.28, 12.0, "saco"),
        (0.50, 0.44, -0.34, 0.54, 0.32, 0.28, -8.0, "saco_acento"),
        (0.46, 0.92, -0.06, 0.52, 0.34, 0.28, 18.0, "saco"),
        (0.08, 0.48, 0.38, 0.34, 0.28, 0.42, -20.0, "saco_acento"),
    ]
    for idx, (cx, cy, cz, rx, rz, ry, ang, mat_s) in enumerate(sacos):
        s = esfera_organica(f"SacoApilado_{idx}", centro=u(cx, cy, cz), radios=(rx, rz, ry), seg_u=10, seg_v=5, material=mat_s, ruido=0.09, semilla=31 + idx * 5)
        rotar_y_unity(s, (cx, cy, cz), ang)
        piezas.append(s)

    # Cuerda de amarre cruzando toda la pila de sacos.
    piezas.append(
        tubo_curvo(
            "AmarreEstiba",
            [u(-0.08, 0.18, 0.52), u(0.20, 0.88, 0.32), u(0.52, 1.24, -0.04), u(0.86, 0.84, -0.38), u(0.96, 0.18, -0.52)],
            0.026,
            lados=5,
            material="cuerda",
        )
    )

    mano_cohesiva(piezas, amplitud=0.008, frecuencia=1.9, semilla=43, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_estiba_sacos.fbx", max_tris=1600, angulo_arista=48.0, apoyar_suelo=True)


# ---------------------------------------------------------------------------
# 4. SILUETA DE VIDRIO Y HIERRO DE EL PASAJE (almacen_pasaje_silueta.fbx)
#    Galería cubierta de 3 vanos sucesivos a lo largo de +Z Unity (22 m de fondo,
#    9.6 m de ancho, 10.6 m de cumbrera): arcos de hierro forjado, bóveda de
#    vidrio nervada, escaparates acristalados a ambos lados, toldos y faroles.
# ---------------------------------------------------------------------------

def construir_pasaje_silueta():
    limpiar_escena()
    piezas = []

    ancho_medio = 4.6
    altura_imposta = 5.4
    flecha_arco = 4.4
    z_vanos = (0.0, 7.2, 14.4, 21.6)

    # 1. Cuatro pórticos de hierro con columnas esbeltas, arcos de medio punto y enjutas caladas.
    for v_idx, vz in enumerate(z_vanos):
        for sx in (-ancho_medio, ancho_medio):
            piezas.append(caja_u(f"ColPasaje_{v_idx}_{sx:.1f}", sx, altura_imposta * 0.5, vz, 0.34, altura_imposta, 0.36, material="hierro"))
            piezas.append(caja_u(f"BasaPasaje_{v_idx}_{sx:.1f}", sx, 0.45, vz, 0.56, 0.90, 0.56, material="piedra"))
            piezas.append(caja_u(f"CapitelPasaje_{v_idx}_{sx:.1f}", sx, altura_imposta - 0.16, vz, 0.50, 0.28, 0.50, material="hierro"))

        # Doble arco de hierro forjado (intradós y trasdós) formando la silueta inconfundible de pasaje acristalado.
        pts_in = []
        pts_out = []
        pasos = 12
        for k in range(pasos + 1):
            ang = math.pi * (1.0 - k / pasos)
            cx = math.cos(ang) * ancho_medio
            cy = altura_imposta + math.sin(ang) * flecha_arco
            pts_in.append(u(cx, cy, vz))
            pts_out.append(u(cx * 1.05, cy + 0.38, vz))
        piezas.append(tubo_curvo(f"ArcoIn_{v_idx}", pts_in, 0.11, lados=5, material="hierro"))
        piezas.append(tubo_curvo(f"ArcoOut_{v_idx}", pts_out, 0.09, lados=5, material="hierro"))

        # Tirante horizontal de hierro y péndola central con farol de galería colgante.
        piezas.append(liston_u(f"TirantePasaje_{v_idx}", (-ancho_medio, altura_imposta + 0.18, vz), (ancho_medio, altura_imposta + 0.18, vz), ancho=0.07, alto=0.07, material="hierro"))
        piezas.append(liston_u(f"Pendola_{v_idx}", (0.0, altura_imposta + flecha_arco, vz), (0.0, altura_imposta - 0.55, vz), ancho=0.055, alto=0.055, material="hierro"))
        # Farol octogonal de galería colgando en el eje central (ritmo en profundidad).
        piezas.append(cilindro(f"FarolGaleria_{v_idx}", u(0.0, altura_imposta - 1.08, vz), 0.54, 0.24, 0.34, lados=6, material="vidrio"))
        piezas.append(cilindro(f"SombreroFarol_{v_idx}", u(0.0, altura_imposta - 0.54, vz), 0.18, 0.38, 0.08, lados=6, material="hierro"))

    # 2. Bóveda longitudinal de vidrio con nervios y correas de hierro (deja leer la transparencia y la retícula).
    angulos_correa = (25.0, 55.0, 90.0, 125.0, 155.0)
    for c_i, deg in enumerate(angulos_correa):
        rad = math.radians(deg)
        cx = math.cos(rad) * (ancho_medio * 1.02)
        cy = altura_imposta + math.sin(rad) * (flecha_arco + 0.18)
        piezas.append(caja_u(f"CorreaBoveda_{c_i}", cx, cy, 10.8, 0.14, 0.16, 22.0, material="hierro"))

    # Paños acristalados ajustados exactamente a la curva del arco entre las correas (bóveda continua con lucernario).
    import bmesh
    from comun_m2 import malla_bm
    bm_v = bmesh.new()
    segs_v = 12
    grosor_v = 0.06
    z0_v, z1_v = -0.2, 21.8
    anillo_in_0, anillo_in_1 = [], []
    anillo_out_0, anillo_out_1 = [], []
    for k in range(segs_v + 1):
        ang = math.radians(10.0 + 160.0 * k / segs_v)
        rx_in = math.cos(ang) * (ancho_medio + 0.08)
        ry_in = altura_imposta + math.sin(ang) * (flecha_arco + 0.08)
        rx_out = math.cos(ang) * (ancho_medio + 0.08 + grosor_v)
        ry_out = altura_imposta + math.sin(ang) * (flecha_arco + 0.08 + grosor_v)
        anillo_in_0.append(bm_v.verts.new(u(rx_in, ry_in, z0_v)))
        anillo_in_1.append(bm_v.verts.new(u(rx_in, ry_in, z1_v)))
        anillo_out_0.append(bm_v.verts.new(u(rx_out, ry_out, z0_v)))
        anillo_out_1.append(bm_v.verts.new(u(rx_out, ry_out, z1_v)))
    for k in range(segs_v):
        bm_v.faces.new((anillo_out_0[k], anillo_out_0[k + 1], anillo_out_1[k + 1], anillo_out_1[k]))
        bm_v.faces.new((anillo_in_0[k + 1], anillo_in_0[k], anillo_in_1[k], anillo_in_1[k + 1]))
        bm_v.faces.new((anillo_in_0[k], anillo_in_0[k + 1], anillo_out_0[k + 1], anillo_out_0[k]))
        bm_v.faces.new((anillo_out_1[k], anillo_out_1[k + 1], anillo_in_1[k + 1], anillo_in_1[k]))
    piezas.append(malla_bm("BovedaVidrioContinua", bm_v, "vidrio"))

    # 3. Fachadas de escaparates acristalados y marquesinas a ambos lados de la galería.
    for lado, sx in (("Izq", -ancho_medio - 0.15), ("Der", ancho_medio + 0.15)):
        signo = 1.0 if sx < 0 else -1.0
        # Zócalo y cornisa continua.
        piezas.append(caja_u(f"ZocaloEscap_{lado}", sx, 0.42, 10.8, 0.34, 0.84, 21.8, material="piedra"))
        piezas.append(caja_u(f"CornisaEscap_{lado}", sx, altura_imposta - 0.12, 10.8, 0.42, 0.34, 21.8, material="hierro"))
        # Tres escaparates acristalados con parteluces finos de hierro y marquesina inclinada.
        for b_i in range(3):
            bz = 3.6 + b_i * 7.2
            piezas.append(caja_u(f"EscaparateVidrio_{lado}_{b_i}", sx, 2.85, bz, 0.14, 3.90, 6.40, material="vidrio"))
            for dz in (-2.0, 0.0, 2.0):
                piezas.append(caja_u(f"MullionEscap_{lado}_{b_i}_{dz:.0f}", sx + signo * 0.08, 2.85, bz + dz, 0.08, 3.96, 0.08, material="hierro"))
            piezas.append(caja_u(f"TravesanoEscap_{lado}_{b_i}", sx + signo * 0.08, 3.85, bz, 0.08, 0.08, 6.50, material="hierro"))
            # Marquesina o toldo estrecho sobre cada escaparate.
            piezas.append(caja_u(f"Marquesina_{lado}_{b_i}", sx + signo * 0.56, 4.18, bz, 0.92, 0.10, 6.20, material="tela"))

    # 4. Suelo continuo enlosado de piedra clara dentro de la galería (nunca acaba en vacío).
    piezas.append(caja_u("SueloGaleriaPasaje", 0.0, 0.02, 10.8, 10.2, 0.06, 22.4, material="piedra_clara"))

    mano_cohesiva(piezas, amplitud=0.012, frecuencia=0.9, semilla=71, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo2/almacen_pasaje_silueta.fbx", max_tris=2800, angulo_arista=42.0, apoyar_suelo=True)


def main():
    construir_porton_carril()
    construir_ventana_alta()
    construir_estiba_sacos()
    construir_pasaje_silueta()


if __name__ == "__main__":
    main()
