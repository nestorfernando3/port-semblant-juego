"""Modelos Blender de la Oficina vacía de Le Catalogue y el Balcón (Mundo 4: Ciudad Alta).

Referencias:
  - Diseño: la oficina vacía de Le Catalogue (máquina que
    imprime sola, sillas con polvo, un único camino de pisadas, el molde del cartel
    del prólogo, catálogo abierto en la página de la misma oficina, primer cuadro del
    jugador impreso y a la venta, urnas selladas sin abrir) y el balcón panorámico.

Exporta en Assets/PortSemblant/Modelos/Mundo4/:
  - oficina_pabellon.fbx    (Pabellón acristalado abierto con archivadores, urnas y sillas con polvo)
  - escritorio_catalogo.fbx (Escritorio vacío, silla girada con polvo, catálogo abierto y caballete)
  - prensa_catalogo.fbx     (Máquina que imprime sola placas + mesa con el molde del cartel del prólogo)
  - balcon_barandilla.fbx   (Tramo de barandilla forjada del balcón sobre la ciudad)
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
    esfera_organica,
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


def _anadir_silla_con_polvo(piezas, tag, sx, sz, giro_deg):
    """Silla administrativa vacía apartada con capa y motas de polvo sobre el asiento."""
    ang = math.radians(giro_deg)
    co, se = math.cos(ang), math.sin(ang)
    piezas.append(_caja_u(f"Asiento_{tag}", (sx, 0.48, sz), (0.56, 0.075, 0.54), material="madera_oscura", bisel=0.012, rot_deg=(0.0, 0.0, giro_deg)))
    # Capa pálida de polvo acumulada en el asiento sin usar.
    piezas.append(esfera_organica(f"PolvoAsiento_{tag}", u(sx, 0.525, sz), (0.22, 0.20, 0.04), seg_u=8, seg_v=5, material="piedra_clara", ruido=0.14, semilla=len(piezas) + 3))
    rx_b = -0.24 * se
    rz_b = 0.24 * co
    piezas.append(_caja_u(f"Respaldo_{tag}", (sx + rx_b, 0.87, sz + rz_b), (0.54, 0.72, 0.065), material="madera_oscura", bisel=0.012, rot_deg=(-5.0, 0.0, giro_deg)))
    for dx_p in (-0.20, 0.20):
        for dz_p in (-0.20, 0.20):
            rx = dx_p * co - dz_p * se
            rz = dx_p * se + dz_p * co
            piezas.append(_liston_u(f"Pata_{tag}_{int(dx_p * 10)}_{int(dz_p * 10)}", (sx + rx, 0.0, sz + rz), (sx + rx, 0.46, sz + rz), 0.044, 0.044, material="hierro"))


def generar_oficina_pabellon():
    """Pabellón de la Oficina vacía de Le Catalogue (11.0 x 7.4 m, alto 4.9 m).

    Abierto al sur (-Z) y al este (+X) para no tapar la cámara. Incluye archivadores,
    urnas selladas sin abrir y dos puestos secundarios abandonados con sillas cubiertas de polvo.
    """
    limpiar_escena()
    piezas = []

    ancho = 11.0
    fondo = 7.2
    alto = 4.9

    piezas.append(_caja_u("ZocaloNorte", (0.0, 0.35, fondo * 0.5), (ancho + 0.4, 0.70, 0.42), material="piedra", bisel=0.02))
    piezas.append(_caja_u("ZocaloOeste", (-ancho * 0.5, 0.35, 0.0), (0.42, 0.70, fondo + 0.4), material="piedra", bisel=0.02))

    # Se omite el pilar intermedio sur (2.4, -fondo*0.5) para despejar el caballete del primer cuadro.
    cols = [
        (-ancho * 0.5, -fondo * 0.5),
        (-1.8, -fondo * 0.5),
        (ancho * 0.5, -fondo * 0.5),
        (-ancho * 0.5, fondo * 0.5),
        (-1.8, fondo * 0.5),
        (2.4, fondo * 0.5),
        (ancho * 0.5, fondo * 0.5),
        (-ancho * 0.5, 0.0),
    ]
    for idx, (cx, cz) in enumerate(cols):
        piezas.append(
            revolucion(
                f"PilarOficina_{idx}",
                [(0.20, 0.0), (0.18, 0.35), (0.11, 0.50), (0.10, alto - 0.32), (0.18, alto - 0.08), (0.20, alto)],
                centro=u(cx, 0.0, cz),
                lados=8,
                material="hierro",
            )
        )

    # Gran ventanal trasero al norte (+Z).
    piezas.append(_caja_u("VentanalNorteA", (-3.65, 2.55, fondo * 0.5 + 0.03), (3.10, 3.60, 0.04), material="vidrio"))
    piezas.append(_caja_u("VentanalNorteB", (0.30, 2.55, fondo * 0.5 + 0.03), (3.65, 3.60, 0.04), material="vidrio"))
    piezas.append(_caja_u("VentanalNorteC", (3.95, 2.55, fondo * 0.5 + 0.03), (2.65, 3.60, 0.04), material="vidrio"))
    for y_t in (1.75, 3.45):
        piezas.append(_liston_u(f"TravesanoNorte_{int(y_t * 10)}", (-ancho * 0.5, y_t, fondo * 0.5), (ancho * 0.5, y_t, fondo * 0.5), 0.14, 0.085, material="hierro"))
    for idx_m, xm in enumerate((-3.65, 0.30, 3.95)):
        piezas.append(_liston_u(f"ParteluzNorte_{idx_m}", (xm, 0.70, fondo * 0.5), (xm, alto - 0.16, fondo * 0.5), 0.12, 0.075, material="hierro"))

    # Muro oeste (-X) con dos archivadores polvorientos.
    piezas.append(_caja_u("MuroOeste", (-ancho * 0.5, 2.55, 0.0), (0.26, 3.70, fondo - 0.3), material="piedra_clara"))
    for idx, z_a in enumerate((-1.55, 1.45)):
        piezas.append(_caja_u(f"Archivador_{idx}", (-ancho * 0.5 + 0.52, 1.38, z_a), (0.68, 2.35, 1.85), material="madera_oscura", bisel=0.015))
        for fila in range(4):
            y_c = 0.65 + fila * 0.48
            piezas.append(_caja_u(f"Cajon_{idx}_{fila}", (-ancho * 0.5 + 0.87, y_c, z_a), (0.05, 0.34, 1.58), material="madera"))
            piezas.append(_caja_u(f"Tirador_{idx}_{fila}", (-ancho * 0.5 + 0.91, y_c, z_a), (0.04, 0.06, 0.22), material="hierro"))

    # Dos urnas de voto selladas y cubiertas de polvo (nadie recuerda haber votado).
    for idx, (ux, uz) in enumerate(((-3.85, -2.55), (-2.95, -2.55))):
        piezas.append(_caja_u(f"PedestalUrna_{idx}", (ux, 0.38, uz), (0.62, 0.76, 0.62), material="piedra"))
        piezas.append(_caja_u(f"UrnaSellada_{idx}", (ux, 1.04, uz), (0.56, 0.54, 0.56), material="madera", bisel=0.012))
        piezas.append(_caja_u(f"PrecintoUrna_{idx}", (ux, 1.33, uz), (0.60, 0.05, 0.14), material="hierro"))

    # Dos sillas vacías adicionales cubiertas de polvo (una apartada al fondo izquierdo y otra al fondo derecho).
    _anadir_silla_con_polvo(piezas, "VaciaIzq", -3.35, 2.45, 32.0)
    _anadir_silla_con_polvo(piezas, "VaciaDer", 3.85, 2.35, -62.0)
    # Pequeña mesa auxiliar vacía con polvo bajo el ventanal derecho.
    piezas.append(_caja_u("MesaVaciaDer", (4.15, 0.78, 2.95), (1.45, 0.08, 0.72), material="madera", bisel=0.01))
    for dx_m in (-0.64, 0.64):
        for dz_m in (-0.28, 0.28):
            piezas.append(_liston_u(f"PataMesaD_{int(dx_m * 10)}_{int(dz_m * 10)}", (4.15 + dx_m, 0.0, 2.95 + dz_m), (4.15 + dx_m, 0.75, 2.95 + dz_m), 0.045, 0.045, material="hierro"))

    # Cornisa y cerchas de cubierta calada.
    piezas.append(_caja_u("VigaNorte", (0.0, alto, fondo * 0.5), (ancho + 0.5, 0.34, 0.38), material="hierro"))
    piezas.append(_caja_u("VigaSur", (0.0, alto, -fondo * 0.5), (ancho + 0.5, 0.34, 0.38), material="hierro"))
    piezas.append(_caja_u("VigaOeste", (-ancho * 0.5, alto, 0.0), (0.38, 0.34, fondo + 0.5), material="hierro"))
    piezas.append(_caja_u("VigaEste", (ancho * 0.5, alto, 0.0), (0.38, 0.34, fondo + 0.5), material="hierro"))
    for idx, x_c in enumerate((-ancho * 0.5, -1.8, 2.4, ancho * 0.5)):
        pts_c = [u(x_c, alto + 0.14 + math.sin(math.pi * (k / 6.0)) * 0.72, -fondo * 0.5 + fondo * (k / 6.0)) for k in range(7)]
        piezas.append(tubo_curvo(f"CerchaOficina_{idx}", pts_c, 0.068, lados=6, material="hierro"))
    piezas.append(_liston_u("CumbreraOficina", (-ancho * 0.5, alto + 0.86, 0.0), (ancho * 0.5, alto + 0.86, 0.0), 0.085, 0.085, material="hierro"))

    mano_de_dibujo(piezas, amplitud=0.011, frecuencia=1.3, semilla=49, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/oficina_pabellon.fbx", max_tris=3500, angulo_arista=45.0, apoyar_suelo=True)


def generar_escritorio_catalogo():
    """Escritorio vacío de Le Catalogue, silla girada con polvo, catálogo abierto y caballete."""
    limpiar_escena()
    piezas = []

    piezas.append(_caja_u("TableroEscritorio", (0.0, 0.82, 0.0), (2.80, 0.10, 1.32), material="madera_oscura", bisel=0.02))
    piezas.append(_caja_u("CuerpoIzq", (-1.02, 0.39, 0.0), (0.62, 0.78, 1.12), material="madera", bisel=0.015))
    piezas.append(_caja_u("CuerpoDer", (1.02, 0.39, 0.0), (0.62, 0.78, 1.12), material="madera", bisel=0.015))
    piezas.append(_caja_u("FrenteEscritorio", (0.0, 0.44, -0.44), (1.50, 0.68, 0.08), material="madera_oscura"))

    # Silla girada y apartada detrás del escritorio (+Z) con capa de polvo visible.
    _anadir_silla_con_polvo(piezas, "Principal", -0.32, 1.18, -48.0)

    # Lámpara de escritorio de brazo curvo.
    piezas.append(cilindro("BaseLampara", u(-1.08, 0.87, 0.30), 0.06, 0.16, 0.14, lados=10, material="hierro"))
    pts_lamp = [u(-1.08, 0.92, 0.30), u(-1.06, 1.34, 0.28), u(-0.92, 1.48, 0.14), u(-0.80, 1.38, 0.04)]
    piezas.append(tubo_curvo("BrazoLampara", pts_lamp, 0.022, lados=6, material="hierro"))
    piezas.append(cilindro("PantallaLampara", u(-0.78, 1.24, 0.02), 0.16, 0.22, 0.07, lados=10, material="hierro", rot_deg=(-18.0, 18.0, 0.0)))

    # Gran libro abierto del Catálogo apoyado en atril inclinado hacia quien entra (-Z).
    piezas.append(_caja_u("AtrilCatalogo", (0.0, 0.93, -0.02), (1.36, 0.09, 0.82), material="madera_oscura", rot_deg=(16.0, 0.0, 0.0)))
    piezas.append(_caja_u("LomoCatalogo", (0.0, 1.01, -0.02), (0.08, 0.06, 0.78), material="hierro", rot_deg=(16.0, 0.0, 0.0)))
    piezas.append(_caja_u("HojaCatalogoIzq", (-0.34, 1.05, -0.02), (0.60, 0.045, 0.74), material="piedra_clara", rot_deg=(16.0, -5.0, 0.0)))
    piezas.append(_caja_u("HojaCatalogoDer", (0.34, 1.05, -0.02), (0.60, 0.045, 0.74), material="piedra_clara", rot_deg=(16.0, 5.0, 0.0)))

    # Pila de placas en blanco sin instalar en la esquina derecha del escritorio.
    for i in range(4):
        piezas.append(_caja_u(f"PlacaPila_{i}", (1.06, 0.90 + i * 0.045, 0.22), (0.56, 0.035, 0.34), material="piedra", rot_deg=(0.0, 0.0, -6.0 + i * 4.5)))

    # Caballete de exposición junto al escritorio (+X) para el primer cuadro del jugador en venta.
    ex, ez = 2.38, -0.05
    piezas.append(_liston_u("CaballetePataIzq", (ex - 0.56, 0.0, ez - 0.24), (ex - 0.14, 2.26, ez + 0.14), 0.062, 0.062, material="madera_oscura"))
    piezas.append(_liston_u("CaballetePataDer", (ex + 0.56, 0.0, ez - 0.24), (ex + 0.14, 2.26, ez + 0.14), 0.062, 0.062, material="madera_oscura"))
    piezas.append(_liston_u("CaballetePieAtras", (ex, 0.0, ez + 0.88), (ex, 2.20, ez + 0.14), 0.058, 0.058, material="madera_oscura"))
    piezas.append(_caja_u("RepisaCaballete", (ex, 0.94, ez - 0.14), (1.58, 0.075, 0.18), material="madera", rot_deg=(-10.0, 0.0, 0.0)))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.0, semilla=50, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/escritorio_catalogo.fbx", max_tris=2200, angulo_arista=44.0, apoyar_suelo=True)


def generar_prensa_catalogo():
    """Máquina automática de Le Catalogue que imprime placas sola + mesa lateral
    con el molde tallado del cartel del prólogo (frente mirando hacia -Z).
    """
    limpiar_escena()
    piezas = []

    # Bancada pesada de hierro fundido y dos bastidores laterales en A.
    piezas.append(_caja_u("BancadaPrensa", (0.0, 0.18, 0.0), (1.88, 0.36, 1.48), material="hierro", bisel=0.02))
    for s_x, lado in ((-1.0, "Izq"), (1.0, "Der")):
        bx = s_x * 0.78
        piezas.append(_caja_u(f"BastidorBase_{lado}", (bx, 0.76, 0.0), (0.14, 0.92, 1.24), material="hierro", bisel=0.015))
        piezas.append(_liston_u(f"PataAFront_{lado}", (bx, 0.36, -0.54), (bx, 1.98, 0.05), 0.11, 0.11, material="hierro"))
        piezas.append(_liston_u(f"PataAAtras_{lado}", (bx, 0.36, 0.54), (bx, 1.98, 0.05), 0.11, 0.11, material="hierro"))

    # Bobina superior de papel continuo blanco (sin operador; gira sola).
    piezas.append(cilindro("BobinaPapel", u(-0.68, 1.88, 0.10), 1.36, 0.34, 0.34, lados=12, material="piedra_clara", rot_deg=(0.0, 90.0, 0.0)))
    piezas.append(cilindro("EjeBobina", u(-0.88, 1.88, 0.10), 1.76, 0.05, 0.05, lados=8, material="hierro", rot_deg=(0.0, 90.0, 0.0)))

    # Banda de papel cayendo de la bobina hacia la prensa y mesa de salida inclinada hacia -Z.
    piezas.append(_caja_u("BandaPapel", (0.0, 1.46, -0.14), (1.22, 0.72, 0.03), material="piedra_clara", rot_deg=(24.0, 0.0, 0.0)))
    piezas.append(_caja_u("RampaSalida", (0.0, 0.80, -0.82), (1.32, 0.08, 1.02), material="hierro", rot_deg=(22.0, 0.0, 0.0)))
    piezas.append(_caja_u("BandejaRecogida", (0.0, 0.28, -1.36), (1.38, 0.56, 0.62), material="madera_oscura", bisel=0.015))

    # Tintero superior de hierro y tubería de tinta.
    piezas.append(_caja_u("TinteroPrensa", (0.0, 1.42, 0.38), (1.28, 0.24, 0.32), material="hierro"))

    # Volante de inercia fijo de soporte en el costado izquierdo (-X) y caja de motor trasero.
    piezas.append(_caja_u("CajaMotor", (0.0, 0.62, 0.58), (0.86, 0.52, 0.46), material="hierro", bisel=0.02))
    aro_vol = [u(-0.96, 1.18 + math.sin(2.0 * math.pi * k / 12.0) * 0.44, 0.05 + math.cos(2.0 * math.pi * k / 12.0) * 0.44) for k in range(12)]
    piezas.append(tubo_curvo("AroVolante", aro_vol, 0.045, lados=6, material="hierro", cerrar=True))
    for k in range(3):
        a = k * math.pi / 3.0
        piezas.append(_liston_u(f"RadioVol_{k}", (-0.96, 1.18 - math.sin(a) * 0.42, 0.05 - math.cos(a) * 0.42), (-0.96, 1.18 + math.sin(a) * 0.42, 0.05 + math.cos(a) * 0.42), 0.036, 0.036, material="hierro"))

    # Mesa lateral de grabado a la derecha (+X) sosteniendo inclinado EL MOLDE DEL CARTEL DEL PRÓLOGO.
    mx, mz = 1.62, -0.25
    piezas.append(_caja_u("MesaMoldeTapa", (mx, 0.78, mz), (1.18, 0.09, 0.92), material="madera", bisel=0.015))
    for dx_p in (-0.50, 0.50):
        for dz_p in (-0.38, 0.38):
            piezas.append(_liston_u(f"PataMesaMolde_{int(dx_p * 10)}_{int(dz_p * 10)}", (mx + dx_p, 0.0, mz + dz_p), (mx + dx_p, 0.76, mz + dz_p), 0.055, 0.055, material="hierro"))
    # Marco inclinado de la plancha de grabado (soporte exacto para la textura invertida del cartel del prólogo).
    piezas.append(_caja_u("CunaMoldePrologo", (mx, 1.16, mz + 0.04), (0.96, 0.86, 0.08), material="hierro", bisel=0.015, rot_deg=(-26.0, 0.0, 0.0)))
    # Rodillo entintador manual apoyado junto al molde.
    piezas.append(cilindro("RodilloMano", u(mx - 0.44, 0.88, mz - 0.34), 0.34, 0.055, 0.055, lados=8, material="hierro", rot_deg=(0.0, 90.0, 0.0)))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=2.0, semilla=57, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/prensa_catalogo.fbx", max_tris=2600, angulo_arista=44.0, apoyar_suelo=True)


def generar_balcon_barandilla():
    """Tramo modular de barandilla de piedra y hierro forjado del Balcón (ancho 6.0 m)."""
    limpiar_escena()
    piezas = []

    ancho = 6.0
    piezas.append(_caja_u("ZocaloBalcon", (0.0, 0.18, 0.0), (ancho, 0.36, 0.34), material="piedra", bisel=0.02))
    for signo, lado in ((-1.0, "Izq"), (1.0, "Der")):
        x = signo * (ancho * 0.5 - 0.22)
        piezas.append(_caja_u(f"PilarBalcon_{lado}", (x, 0.58, 0.0), (0.44, 1.16, 0.44), material="piedra_clara", bisel=0.025))
        piezas.append(_caja_u(f"CoronaPilar_{lado}", (x, 1.20, 0.0), (0.52, 0.10, 0.52), material="piedra", bisel=0.015))

    piezas.append(_liston_u("PasamanosBalcon", (-ancho * 0.5 + 0.2, 1.10, 0.0), (ancho * 0.5 - 0.2, 1.10, 0.0), 0.08, 0.06, material="hierro"))
    piezas.append(_liston_u("BarraInfBalcon", (-ancho * 0.5 + 0.2, 0.46, 0.0), (ancho * 0.5 - 0.2, 0.46, 0.0), 0.055, 0.055, material="hierro"))
    piezas.append(_liston_u("BarraSupBalcon", (-ancho * 0.5 + 0.2, 0.96, 0.0), (ancho * 0.5 - 0.2, 0.96, 0.0), 0.045, 0.045, material="hierro"))

    n_bar = 11
    for i in range(n_bar):
        t = (i + 0.5) / n_bar
        xb = -2.42 + 4.84 * t
        piezas.append(_liston_u(f"BarroteBalcon_{i}", (xb, 0.36, 0.0), (xb, 1.10, 0.0), 0.036, 0.036, material="hierro"))
        if i % 2 == 1 and i < n_bar - 1:
            xm = xb + (4.84 / n_bar) * 0.5
            aro = [
                u(xm + math.cos(2.0 * math.pi * k / 8.0) * 0.14, 0.72 + math.sin(2.0 * math.pi * k / 8.0) * 0.18, 0.0)
                for k in range(8)
            ]
            piezas.append(tubo_curvo(f"AroBalcon_{i}", aro, 0.022, lados=5, material="hierro", cerrar=True))

    mano_de_dibujo(piezas, amplitud=0.008, frecuencia=1.8, semilla=51, proteger_suelo=True)
    return exportar_modelo(piezas, "Mundo4/balcon_barandilla.fbx", max_tris=1600, angulo_arista=44.0, apoyar_suelo=True)


def generar():
    return {
        "oficina_pabellon": generar_oficina_pabellon(),
        "escritorio_catalogo": generar_escritorio_catalogo(),
        "prensa_catalogo": generar_prensa_catalogo(),
        "balcon_barandilla": generar_balcon_barandilla(),
    }


if __name__ == "__main__":
    generar()
