"""Piezas vivas sintetizadas por código para los 10 usos de los mundos 2 (Almacenes) y 3 (El Pasaje).

Orden: en cada mundo primero el signo clave con sus dos usos (contrastados sin ver la pantalla),
luego el umbral, desarrollo y relectura. Cada banco se identifica por su idPersona.
"""

from __future__ import annotations

import math
import os
import sys

_PADRE = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
if _PADRE not in sys.path:
    sys.path.insert(0, _PADRE)

import numpy as np

from nucleo import (
    FS,
    envolvente_ar,
    fundido_bordes,
    normalizar_sonoridad,
    pasa_bajos,
    pasa_banda,
    resonador_biquad,
    ruido_rosa,
)
from sintesis_base import (
    aplicar_eco_corto,
    burbuja_minnaert,
    modos_amortiguados,
    pulso_impacto,
    tren_friccion_stick_slip,
)


# ===========================================================================
# MUNDO 2 · ALMACENES DEL MUELLE
# ===========================================================================

# --- Clave Uso 1: quien-cultiva (granos que caen y se remueven, hojas) ---

def _cultiva_granos_caen(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20100 + idx * 31)
    dur = [0.68, 0.94, 0.78, 1.08][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)

    # Lecho de cesta de mimbre y yute recibiendo el chorro de granos.
    lecho = pasa_banda(ruido_rosa(n, rng), 420.0, 2200.0, orden=3) * envolvente_ar(n, 0.08, dur * 0.55, 1.8)
    sig += 0.22 * lecho

    # Lluvia granular irregular de 45..78 granos de café rebotando.
    n_granos = [48, 68, 56, 78][idx]
    for _ in range(n_granos):
        t0 = float(rng.beta(1.4 + 0.2 * idx, 2.3) * (dur - 0.05))
        i0 = int(round(t0 * FS))
        lg = int(round(0.018 * FS))
        imp = np.zeros(lg, dtype=np.float64)
        imp[:6] = np.hanning(6)
        f0 = float(rng.uniform(1450.0, 3400.0))
        grano = modos_amortiguados(lg, imp, [(f0, 12.0, 1.0), (f0 * 1.62, 10.0, 0.55), (f0 * 2.35, 8.0, 0.28)])
        grano *= np.exp(-np.arange(lg) / (0.0042 * FS))
        amp = float(rng.uniform(0.24, 0.95))
        fin = min(n, i0 + lg)
        sig[i0:fin] += amp * grano[: fin - i0]

    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


def _cultiva_granos_remueven(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20150 + idx * 37)
    dur = [0.62, 0.88, 0.74, 1.02][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Dos o tres barridos de mano removiendo granos secos en la cesta.
    pases = [
        [(0.06, 0.44, 1.0)],
        [(0.05, 0.34, 0.88), (0.44, 0.36, 1.0)],
        [(0.04, 0.28, 0.80), (0.34, 0.32, 0.96)],
        [(0.05, 0.26, 0.78), (0.34, 0.30, 0.98), (0.68, 0.26, 0.84)],
    ][idx]
    env = np.zeros(n, dtype=np.float64)
    for t0, w, a in pases:
        env += a * np.exp(-0.5 * ((t - (t0 + w * 0.5)) / (w * 0.30)) ** 2)

    base = pasa_banda(rng.standard_normal(n), 1150.0, 4400.0, orden=3)
    textura = pasa_bajos(np.abs(rng.standard_normal(n)), 72.0, orden=2)
    textura /= max(float(np.mean(textura)), 1e-6)
    cesta = pasa_banda(ruido_rosa(n, rng), 260.0, 920.0, orden=2)
    sig = env * (0.72 * base * textura + 0.24 * cesta)

    for _ in range(18 + idx * 5):
        t0 = float(rng.uniform(0.06, dur * 0.86))
        i0 = int(round(t0 * FS))
        lg = int(round(0.012 * FS))
        imp = np.hanning(lg) * rng.standard_normal(lg)
        imp = pasa_banda(imp, 1800.0, 5200.0, orden=2) * np.exp(-np.arange(lg) / (0.003 * FS))
        fin = min(n, i0 + lg)
        sig[i0:fin] += float(rng.uniform(0.25, 0.7)) * imp[: fin - i0]

    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


def _cultiva_hojas(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20200 + idx * 41)
    dur = [0.76, 1.05, 0.86, 1.18][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    rosa = ruido_rosa(n, rng)

    # Susurro de hojas de cafeto: dos formantes vegetales secos + modulación de follaje.
    f1 = [1750.0, 2050.0, 1580.0, 1920.0][idx]
    f2 = [3700.0, 4250.0, 3350.0, 3950.0][idx]
    h1 = resonador_biquad(rosa, f1, 2.8)
    h2 = resonador_biquad(rosa, f2, 3.2)
    ond = 0.65 + 0.35 * np.sin(2.0 * np.pi * (3.6 + 0.7 * idx) * t + 0.8 * np.sin(2.0 * np.pi * 1.4 * t))
    sig = (0.70 * h1 + 0.56 * h2) * ond * envolvente_ar(n, 0.14, 0.36, 1.6)

    # Pequeños quiebres de pecíolo y hoja seca.
    for _ in range(5 + idx * 2):
        t0 = float(rng.uniform(0.10, dur * 0.78))
        i0 = int(round(t0 * FS))
        lg = int(round(0.015 * FS))
        cruj = pasa_banda(np.hanning(lg) * rng.standard_normal(lg), 2200.0, 5600.0, orden=2)
        fin = min(n, i0 + lg)
        sig[i0:fin] += float(rng.uniform(0.28, 0.62)) * cruj[: fin - i0]

    return normalizar_sonoridad(fundido_bordes(sig, 8.0, 28.0), objetivo_rms_db=-20.2, usar_activo=True)


# --- Clave Uso 2: quien-carga (cuerda tensa, báscula, madera) ---

def _carga_cuerda(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20300 + idx * 43)
    dur = [0.64, 0.90, 0.74, 1.04][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    f_ini = [12.0, 21.0, 10.0, 18.0][idx]
    f_fin = [26.0, 11.0, 22.0, 9.0][idx]
    tasa = f_ini + (f_fin - f_ini) * (t / dur) + 3.2 * np.sin(2.0 * np.pi * 1.4 * t)
    imp = tren_friccion_stick_slip(n, tasa, rng, ancho_pulso_s=0.0032)

    base = [132.0, 154.0, 118.0, 168.0][idx]
    cuerpo = pasa_bajos(
        modos_amortiguados(
            n,
            imp,
            [(base, 12.0, 1.15), (base * 1.74, 14.0, 0.78), (base * 2.88, 15.0, 0.45), (base * 4.5, 11.0, 0.22)],
        ),
        2200.0,
        orden=2,
    )
    roce = pasa_banda(rng.standard_normal(n), 680.0, 1950.0, orden=3)
    env_r = np.convolve(np.abs(imp), np.hanning(int(0.05 * FS)), mode="same")
    env_r /= max(float(np.max(env_r)), 1e-6)
    sig = envolvente_ar(n, 0.06, 0.18, 1.4) * (cuerpo + 0.18 * roce * env_r)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 22.0), objetivo_rms_db=-19.8, usar_activo=True)


def _carga_bascula(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20350 + idx * 47)
    dur = [0.60, 0.84, 0.72, 0.96][idx]
    n = int(round(dur * FS))

    # Pesas de hierro y brazo de báscula oscilando y asentándose en el tope.
    golpes = [
        [(0.015, 1.0, 0.008), (0.19, 0.52, 0.006)],
        [(0.012, 0.95, 0.009), (0.14, 0.64, 0.006), (0.38, 0.36, 0.006)],
        [(0.016, 0.88, 0.007), (0.26, 0.75, 0.008)],
        [(0.014, 1.0, 0.010), (0.21, 0.58, 0.007), (0.49, 0.42, 0.007)],
    ][idx]
    exc = pulso_impacto(n, golpes, rng, mezcla_ruido=0.25)
    f0 = [320.0, 285.0, 355.0, 302.0][idx]
    hierro = modos_amortiguados(
        n,
        exc,
        [(f0, 22.0, 1.0), (f0 * 1.83, 25.0, 0.74), (f0 * 2.91, 20.0, 0.48), (f0 * 4.42, 16.0, 0.28), (145.0, 9.0, 0.65)],
    )
    cadena = pasa_banda(exc, 1300.0, 3600.0, orden=2) * 0.18
    sig = hierro + cadena
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 26.0), objetivo_rms_db=-19.8, usar_activo=True)


def _carga_madera(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20400 + idx * 53)
    dur = [0.54, 0.76, 0.64, 0.88][idx]
    n = int(round(dur * FS))
    golpes = [
        [(0.015, 1.0, 0.018)],
        [(0.014, 0.92, 0.020), (0.24, 0.66, 0.016)],
        [(0.018, 0.86, 0.015), (0.13, 0.54, 0.014), (0.31, 0.72, 0.018)],
        [(0.016, 1.0, 0.022), (0.38, 0.60, 0.018)],
    ][idx]
    exc = pulso_impacto(n, golpes, rng, mezcla_ruido=0.28)
    f0 = [112.0, 98.0, 124.0, 104.0][idx]
    sig = pasa_bajos(
        modos_amortiguados(
            n,
            exc,
            [(f0, 11.0, 1.3), (f0 * 1.88, 13.0, 0.85), (f0 * 3.12, 14.0, 0.45), (f0 * 4.9, 10.0, 0.20)],
        ),
        1800.0,
        orden=2,
    )
    return normalizar_sonoridad(fundido_bordes(sig, 3.0, 26.0), objetivo_rms_db=-19.5, usar_activo=True)


# --- Umbral M2: quien-repinta (brocha y pintura espesa, sal) ---

def _repinta_brocha(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20500 + idx * 29)
    dur = [0.68, 0.92, 0.80][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    rosa = ruido_rosa(n, rng)
    # Arrastre húmedo y espeso de brocha ancha cargada.
    env = envolvente_ar(n, 0.10, 0.24, 1.5) * (0.72 + 0.28 * np.sin(np.pi * t / dur * (1.8 + 0.5 * idx)) ** 2)
    cuerpo = pasa_banda(rosa, 380.0, 1850.0, orden=3)
    cerda = pasa_banda(rng.standard_normal(n), 1500.0, 3200.0, orden=3) * 0.28
    sig = env * (cuerpo + cerda)
    return normalizar_sonoridad(fundido_bordes(sig, 6.0, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


def _repinta_pintura(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20530 + idx * 31)
    dur = [0.58, 0.82, 0.70][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)
    # Espesor viscoso removido + gotas densas cayendo al tablón.
    viscoso = pasa_banda(ruido_rosa(n, rng), 180.0, 740.0, orden=3) * envolvente_ar(n, 0.08, 0.28, 1.6)
    sig += 0.55 * viscoso
    for k in range(3 + idx):
        t0 = 0.08 + k * (dur * 0.22) + float(rng.uniform(-0.02, 0.03))
        b = float(rng.uniform(0.45, 0.90)) * burbuja_minnaert(float(rng.uniform(260.0, 620.0)), 0.022, 1.9, 0.11)
        i0 = int(round(max(0.01, t0) * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


def _repinta_sal(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20560 + idx * 37)
    dur = [0.46, 0.64, 0.54][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)
    for _ in range(28 + idx * 10):
        t0 = float(rng.beta(1.5, 2.2) * (dur - 0.03))
        i0 = int(round(t0 * FS))
        lg = max(10, int(round(rng.uniform(0.003, 0.008) * FS)))
        cr = pasa_banda(np.hanning(lg) * rng.standard_normal(lg), 2100.0, 6200.0, orden=2)
        fin = min(n, i0 + lg)
        sig[i0:fin] += float(rng.uniform(0.3, 0.95)) * cr[: fin - i0]
    sig += 0.20 * pasa_banda(ruido_rosa(n, rng), 500.0, 1600.0, orden=2) * envolvente_ar(n, 0.04, 0.20, 1.5)
    return normalizar_sonoridad(fundido_bordes(sig, 3.0, 18.0), objetivo_rms_db=-20.5, usar_activo=True)


# --- Desarrollo M2: quien-estiba-cajas (madera, clavo, cabo) ---

def _estiba_madera(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20600 + idx * 29)
    dur = [0.48, 0.68, 0.56][idx]
    n = int(round(dur * FS))
    golpes = [
        [(0.014, 1.0, 0.012), (0.17, 0.58, 0.010)],
        [(0.016, 0.90, 0.014), (0.28, 0.80, 0.012)],
        [(0.012, 0.95, 0.010), (0.11, 0.45, 0.009), (0.25, 0.68, 0.012)],
    ][idx]
    exc = pulso_impacto(n, golpes, rng, 0.30)
    f0 = [182.0, 164.0, 206.0][idx]
    sig = pasa_bajos(
        modos_amortiguados(n, exc, [(f0, 13.0, 1.1), (f0 * 2.15, 16.0, 0.72), (f0 * 3.6, 15.0, 0.42)]),
        2600.0,
        orden=2,
    )
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 20.0), objetivo_rms_db=-20.0, usar_activo=True)


def _estiba_clavo(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20630 + idx * 31)
    dur = [0.44, 0.62, 0.52][idx]
    n = int(round(dur * FS))
    tiempos = [
        [(0.012, 0.95, 0.003), (0.18, 1.0, 0.003)],
        [(0.010, 0.85, 0.003), (0.16, 0.92, 0.003), (0.34, 1.0, 0.003)],
        [(0.014, 1.0, 0.003), (0.24, 0.78, 0.003)],
    ][idx]
    exc = pulso_impacto(n, tiempos, rng, 0.40)
    f_m = [1960.0, 2240.0, 1780.0][idx]
    clavo = modos_amortiguados(n, exc, [(f_m, 26.0, 0.90), (f_m * 1.58, 22.0, 0.55), (f_m * 2.41, 18.0, 0.30)])
    tabla = modos_amortiguados(n, exc, [(240.0, 10.0, 0.95), (520.0, 12.0, 0.60)])
    sig = clavo * 0.75 + tabla
    return normalizar_sonoridad(fundido_bordes(sig, 1.5, 18.0), objetivo_rms_db=-20.0, usar_activo=True)


def _estiba_cabo(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20660 + idx * 37)
    dur = [0.58, 0.80, 0.68][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Roce áspero de cabo tensado y nudo apretado.
    fibra = pasa_banda(rng.standard_normal(n), 720.0, 2650.0, orden=3)
    env = envolvente_ar(n, 0.07, 0.22, 1.5) * (0.55 + 0.45 * np.sin(np.pi * np.clip(t / dur * 1.6, 0.0, 1.6)) ** 2)
    imp = tren_friccion_stick_slip(n, np.linspace(15.0, 28.0 + idx * 4.0, n), rng, 0.0024)
    cuerpo = modos_amortiguados(n, imp, [(290.0 + idx * 30.0, 12.0, 0.75), (640.0, 10.0, 0.42)])
    sig = 0.65 * fibra * env + 0.55 * cuerpo * envolvente_ar(n, 0.05, 0.16, 1.3)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 20.0), objetivo_rms_db=-20.0, usar_activo=True)


# --- Relectura M2: quien-cuida-frigorifico (crujido y gota) ---

def _frigorifico_crujido(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20700 + idx * 29)
    dur = [0.56, 0.78, 0.66][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)
    # Grietas súbitas en bloque de hielo sólido.
    for k in range(4 + idx * 2):
        t0 = 0.02 + k * (dur * 0.13) + float(rng.uniform(0.0, 0.04))
        i0 = int(round(min(t0, dur - 0.04) * FS))
        lg = int(round(0.045 * FS))
        imp = np.zeros(lg, dtype=np.float64)
        imp[:5] = np.hanning(5) * rng.choice([-1.0, 1.0])
        f0 = float(rng.uniform(1350.0, 3200.0))
        grieta = modos_amortiguados(lg, imp, [(f0, 18.0, 1.0), (f0 * 1.87, 15.0, 0.68), (f0 * 2.95, 12.0, 0.35), (310.0, 8.0, 0.42)])
        grieta *= np.exp(-np.arange(lg) / (0.011 * FS))
        fin = min(n, i0 + lg)
        sig[i0:fin] += float(rng.uniform(0.45, 1.0)) * grieta[: fin - i0]
    sig = aplicar_eco_corto(sig, [(34.0, 0.24), (78.0, 0.12)], 4600.0)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


def _frigorifico_gota(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20730 + idx * 31)
    dur = [0.64, 0.86, 0.74][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)
    gotas = [(0.04, 1420.0), (0.31, 1860.0)] if idx == 0 else (
        [(0.03, 1260.0), (0.24, 1680.0), (0.52, 2040.0)] if idx == 1 else [(0.05, 1540.0), (0.40, 1320.0)]
    )
    for t0, f0 in gotas:
        b = burbuja_minnaert(f0, 0.016, 4.2, 0.09)
        i0 = int(round(t0 * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]
    sig = aplicar_eco_corto(sig, [(42.0, 0.30), (96.0, 0.16), (154.0, 0.08)], 4200.0)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 28.0), objetivo_rms_db=-20.5, usar_activo=True)


def _frigorifico_escarcha(idx: int) -> np.ndarray:
    rng = np.random.default_rng(20760 + idx * 37)
    dur = [0.54, 0.72, 0.62][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    env = envolvente_ar(n, 0.06, 0.22, 1.5) * (0.6 + 0.4 * np.sin(np.pi * t / dur * 2.0) ** 2)
    esc = pasa_banda(rng.standard_normal(n), 2400.0, 6200.0, orden=3) * env
    frio = resonador_biquad(esc, 3400.0 + idx * 320.0, 6.0) * 0.45
    sig = aplicar_eco_corto(0.65 * esc + frio, [(36.0, 0.20)], 5200.0)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 20.0), objetivo_rms_db=-20.5, usar_activo=True)


# ===========================================================================
# MUNDO 3 · EL PASAJE
# ===========================================================================

# --- Clave Uso 1: la-vendedora (pasos libres con eco, tela, papel) ---

def _vendedora_pasos(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30100 + idx * 31)
    dur = [0.76, 1.05, 0.88, 1.18][idx]
    n = int(round(dur * FS))
    sig = np.zeros(n, dtype=np.float64)
    secuencias = [
        [(0.03, 0.95), (0.41, 0.78)],
        [(0.02, 0.90), (0.36, 0.82), (0.74, 0.68)],
        [(0.04, 1.00), (0.46, 0.74)],
        [(0.03, 0.86), (0.34, 0.92), (0.72, 0.76)],
    ][idx]
    for t0, amp in secuencias:
        i0 = int(round(t0 * FS))
        lg = int(round(0.22 * FS))
        tt = np.arange(lg, dtype=np.float64) / FS
        exc = np.zeros(lg, dtype=np.float64)
        exc[: int(0.005 * FS)] = np.hanning(int(0.005 * FS))
        f0 = float(rng.uniform(980.0, 1260.0))
        losa = modos_amortiguados(lg, exc, [(f0, 11.0, 0.9), (f0 * 1.68, 9.0, 0.55), (290.0, 6.0, 0.55)]) * np.exp(-tt / 0.024)
        fin = min(n, i0 + lg)
        sig[i0:fin] += amp * losa[: fin - i0]
    sig = aplicar_eco_corto(sig, [(30.0, 0.34), (66.0, 0.20), (118.0, 0.11)], 3400.0)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 28.0), objetivo_rms_db=-20.0, usar_activo=True)


def _vendedora_tela(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30150 + idx * 37)
    dur = [0.68, 0.96, 0.82, 1.12][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    rosa = ruido_rosa(n, rng)
    # Paño y vestido en movimiento suave por la galería (cálido y fluido, sin chasquido mecánico).
    ond = np.sin(np.pi * np.clip(t / dur * 1.4, 0.0, 1.0)) ** 1.3 + 0.55 * np.sin(np.pi * np.clip((t / dur - 0.32) / 0.68, 0.0, 1.0)) ** 1.5
    suave = pasa_banda(rosa, 420.0, 2150.0, orden=3)
    aire = pasa_banda(rng.standard_normal(n), 1200.0, 3100.0, orden=2) * 0.25
    sig = (suave + aire) * ond * envolvente_ar(n, 0.10, 0.30, 1.6)
    return normalizar_sonoridad(fundido_bordes(sig, 8.0, 28.0), objetivo_rms_db=-20.2, usar_activo=True)


def _vendedora_papel(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30200 + idx * 41)
    dur = [0.58, 0.82, 0.68, 0.94][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Pliego ligero abierto a mano: dos o tres ondas de roce de papel fino.
    env = envolvente_ar(n, 0.05, 0.20, 1.4) * (0.45 + 0.55 * np.sin(np.pi * t / dur * (2.0 + 0.5 * idx)) ** 2)
    hoja = pasa_banda(rng.standard_normal(n), 1300.0, 4400.0, orden=3)
    pliegue = pasa_banda(ruido_rosa(n, rng), 340.0, 1100.0, orden=2) * 0.35
    sig = (hoja + pliegue) * env
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


# --- Clave Uso 2: taller-telon (obturador mecánico, telón tenso, lámina/pincel) ---

def _taller_obturador(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30300 + idx * 43)
    dur = [0.44, 0.62, 0.52, 0.72][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Disparo mecánico de obturador de fuelle: apertura seca + breve zumbido de relojería + cierre.
    apertura = 0.015
    cierre = [0.095, 0.185, 0.135, 0.250][idx]
    rearme = cierre + 0.14
    exc = pulso_impacto(n, [(apertura, 1.0, 0.0025), (cierre, 0.86, 0.0025), (rearme, 0.55, 0.004)], rng, 0.45)

    mecanismo = modos_amortiguados(
        n,
        exc,
        [(1820.0, 24.0, 1.0), (3180.0, 22.0, 0.78), (4720.0, 18.0, 0.45), (680.0, 14.0, 0.52)],
    )
    # Micro-escape de relojería entre apertura y cierre.
    escape = np.zeros(n, dtype=np.float64)
    i1, i2 = int(round(apertura * FS)), int(round(cierre * FS))
    if i2 > i1 + 64:
        tt = np.arange(i2 - i1, dtype=np.float64) / FS
        escape[i1:i2] = 0.24 * np.sin(2.0 * np.pi * (420.0 + 40.0 * idx) * tt) * (0.5 + 0.5 * np.sin(2.0 * np.pi * 64.0 * tt))
    sig = aplicar_eco_corto(mecanismo + escape, [(28.0, 0.22)], 5400.0)
    return normalizar_sonoridad(fundido_bordes(sig, 1.0, 18.0), objetivo_rms_db=-19.8, usar_activo=True)


def _taller_telon(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30350 + idx * 47)
    dur = [0.68, 0.94, 0.78, 1.06][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Bastidor grande y telón tenso izado en polea de madera (cuerpo grave + chirrido breve de polea).
    tasa = np.linspace(14.0 + idx * 3.0, 26.0 - idx * 2.0, n)
    imp = tren_friccion_stick_slip(n, tasa, rng, 0.0028)
    bastidor = modos_amortiguados(n, imp, [(158.0 + idx * 14.0, 12.0, 1.1), (340.0, 14.0, 0.70), (790.0, 16.0, 0.42)])
    lona = pasa_banda(ruido_rosa(n, rng), 190.0, 920.0, orden=3) * envolvente_ar(n, 0.08, 0.28, 1.5)
    sig = envolvente_ar(n, 0.06, 0.22, 1.4) * (0.75 * bastidor + 0.58 * lona)
    return normalizar_sonoridad(fundido_bordes(sig, 4.0, 24.0), objetivo_rms_db=-19.8, usar_activo=True)


def _taller_lamina(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30400 + idx * 53)
    dur = [0.54, 0.76, 0.64, 0.86][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Cartón grueso encajado en marco + pasada seca de pincel firmando el telón.
    exc = pulso_impacto(n, [(0.02, 0.92, 0.008), (0.24, 0.60, 0.006)], rng, 0.35)
    carton = modos_amortiguados(n, exc, [(360.0, 10.0, 0.95), (840.0, 11.0, 0.62), (1680.0, 9.0, 0.35)])
    pincel = pasa_banda(rng.standard_normal(n), 1750.0, 4400.0, orden=3) * np.exp(-0.5 * ((t - dur * 0.56) / (dur * 0.18)) ** 2)
    sig = carton + 0.52 * pincel
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 20.0), objetivo_rms_db=-20.0, usar_activo=True)


# --- Umbral M3: quien-limpia-cristal (vidrio frotado) ---

def _escaparate_frotado(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30500 + idx * 29)
    dur = [0.68, 0.94, 0.80][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Pasada circular de paño sobre vidrio de escaparate.
    env = envolvente_ar(n, 0.10, 0.24, 1.5) * (0.52 + 0.48 * np.sin(np.pi * t / dur * (2.0 + 0.5 * idx)) ** 2)
    pano = pasa_banda(ruido_rosa(n, rng), 920.0, 3400.0, orden=3)
    vidrio = resonador_biquad(pano, 1950.0 + idx * 240.0, 8.0) * 0.45
    sig = (pano + vidrio) * env
    return normalizar_sonoridad(fundido_bordes(sig, 6.0, 24.0), objetivo_rms_db=-20.2, usar_activo=True)


def _escaparate_chirrido(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30530 + idx * 31)
    dur = [0.48, 0.66, 0.56][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / dur
    # Micro-chirrido limpio y breve de dedo/paño sobre cristal húmedo (contenido, nada estridente).
    f0 = [2150.0, 2420.0, 1980.0][idx]
    f_inst = f0 * (1.0 + 0.08 * np.sin(np.pi * u) - 0.04 * u)
    fase = 2.0 * np.pi * np.cumsum(f_inst / FS)
    tono = (0.75 * np.sin(fase) + 0.22 * np.sin(2.0 * fase)) * np.sin(np.pi * u) ** 2.2
    roce = pasa_banda(rng.standard_normal(n), 1200.0, 3800.0, orden=3) * envolvente_ar(n, 0.05, 0.18, 1.4)
    sig = 0.52 * tono + 0.45 * roce
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 22.0), objetivo_rms_db=-20.8, usar_activo=True)


def _escaparate_cristal(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30560 + idx * 37)
    dur = [0.50, 0.68, 0.58][idx]
    n = int(round(dur * FS))
    exc = pulso_impacto(n, [(0.014, 1.0, 0.004), (0.21, 0.45, 0.004)], rng, 0.22)
    f0 = [680.0, 760.0, 620.0][idx]
    sig = modos_amortiguados(n, exc, [(f0, 28.0, 1.0), (f0 * 2.14, 24.0, 0.65), (f0 * 3.82, 20.0, 0.35)])
    sig = aplicar_eco_corto(sig, [(28.0, 0.26), (64.0, 0.12)], 4400.0)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 26.0), objetivo_rms_db=-20.2, usar_activo=True)


# --- Desarrollo M3: quien-lava-tazas (loza y agua) ---

def _taza_loza(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30600 + idx * 29)
    dur = [0.46, 0.64, 0.54][idx]
    n = int(round(dur * FS))
    golpes = [
        [(0.012, 1.0, 0.0025), (0.14, 0.55, 0.0025)],
        [(0.010, 0.85, 0.0025), (0.22, 0.95, 0.0028)],
        [(0.014, 0.90, 0.0025), (0.09, 0.48, 0.0022), (0.28, 0.72, 0.0025)],
    ][idx]
    exc = pulso_impacto(n, golpes, rng, 0.20)
    f0 = [1380.0, 1560.0, 1240.0][idx]
    sig = modos_amortiguados(n, exc, [(f0, 34.0, 1.0), (f0 * 1.94, 30.0, 0.68), (f0 * 3.12, 24.0, 0.38)])
    sig = aplicar_eco_corto(sig, [(26.0, 0.24)], 5000.0)
    return normalizar_sonoridad(fundido_bordes(sig, 1.5, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


def _taza_agua(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30630 + idx * 31)
    dur = [0.68, 0.94, 0.80][idx]
    n = int(round(dur * FS))
    sig = 0.48 * pasa_banda(ruido_rosa(n, rng), 260.0, 1650.0, orden=3) * envolvente_ar(n, 0.08, 0.28, 1.6)
    for _ in range(18 + idx * 6):
        t0 = float(rng.uniform(0.03, dur * 0.76))
        b = float(rng.uniform(0.20, 0.58)) * burbuja_minnaert(
            float(np.exp(rng.uniform(math.log(580.0), math.log(2600.0)))),
            float(rng.uniform(0.010, 0.028)),
            3.6,
            0.12,
        )
        i0 = int(round(t0 * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


def _taza_escurrido(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30660 + idx * 37)
    dur = [0.60, 0.82, 0.70][idx]
    n = int(round(dur * FS))
    exc = pulso_impacto(n, [(0.018, 0.92, 0.004)], rng, 0.24)
    f0 = [1160.0, 1420.0, 1290.0][idx]
    sig = modos_amortiguados(n, exc, [(f0, 26.0, 0.85), (f0 * 2.02, 22.0, 0.50), (380.0, 8.0, 0.45)])
    for _ in range(7 + idx * 3):
        t0 = float(rng.uniform(0.10, dur * 0.84))
        b = float(rng.uniform(0.24, 0.52)) * burbuja_minnaert(float(rng.uniform(1100.0, 2800.0)), 0.013, 3.8, 0.07)
        i0 = int(round(t0 * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 24.0), objetivo_rms_db=-20.2, usar_activo=True)


# --- Relectura M3: quien-cose-toldo (tela, aguja e hilo) ---

def _toldo_tela(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30700 + idx * 29)
    dur = [0.62, 0.86, 0.72][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    lona = pasa_banda(ruido_rosa(n, rng), 260.0, 1550.0, orden=3)
    env = envolvente_ar(n, 0.06, 0.26, 1.5) * (0.55 + 0.45 * np.sin(np.pi * t / dur * (1.8 + 0.4 * idx)) ** 2)
    golpe = pulso_impacto(n, [(0.04, 0.75, 0.016)], rng, 0.55)
    sig = 0.72 * lona * env + 0.42 * pasa_banda(golpe, 180.0, 950.0, orden=2)
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


def _toldo_aguja(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30730 + idx * 31)
    dur = [0.40, 0.54, 0.46][idx]
    n = int(round(dur * FS))
    # Punzada seca de aguja atravesando lona tensa + microtoque de dedal metálico.
    exc = pulso_impacto(n, [(0.018, 1.0, 0.0022), (0.19, 0.72, 0.0022)], rng, 0.42)
    punzada = modos_amortiguados(n, exc, [(1680.0, 14.0, 0.90), (3450.0, 16.0, 0.65), (5100.0, 14.0, 0.32)])
    lona = pasa_banda(exc, 420.0, 1400.0, orden=2) * 0.45
    sig = punzada + lona
    return normalizar_sonoridad(fundido_bordes(sig, 1.5, 16.0), objetivo_rms_db=-20.2, usar_activo=True)


def _toldo_hilo(idx: int) -> np.ndarray:
    rng = np.random.default_rng(30760 + idx * 37)
    dur = [0.56, 0.78, 0.66][idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / dur
    # Tirón largo y terso de hilo encerado pasando por la costura.
    ruido = rng.standard_normal(n)
    b_baja = pasa_banda(ruido, 1150.0, 2600.0, orden=3)
    b_alta = pasa_banda(ruido, 2400.0, 4800.0, orden=3)
    env = envolvente_ar(n, 0.07, 0.22, 1.6)
    sig = env * ((1.0 - u) * 0.65 * b_baja + u * 0.75 * b_alta)
    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 20.0), objetivo_rms_db=-20.4, usar_activo=True)


def bancos_mundos_2_y_3() -> dict[int, dict[str, list[tuple[str, int, np.ndarray]]]]:
    """Devuelve {orden_mundo: {idPersona: [(nombre_clip, familia, muestras), ...]}}."""
    return {
        2: {
            "quien-cultiva": (
                [(f"vivo_cultiva_granos_caen_{i + 1:02d}", 0, _cultiva_granos_caen(i)) for i in range(4)]
                + [(f"vivo_cultiva_granos_remueven_{i + 1:02d}", 1, _cultiva_granos_remueven(i)) for i in range(4)]
                + [(f"vivo_cultiva_hojas_{i + 1:02d}", 2, _cultiva_hojas(i)) for i in range(4)]
            ),
            "quien-carga": (
                [(f"vivo_carga_cuerda_{i + 1:02d}", 0, _carga_cuerda(i)) for i in range(4)]
                + [(f"vivo_carga_bascula_{i + 1:02d}", 1, _carga_bascula(i)) for i in range(4)]
                + [(f"vivo_carga_madera_{i + 1:02d}", 2, _carga_madera(i)) for i in range(4)]
            ),
            "quien-repinta": (
                [(f"vivo_repinta_brocha_{i + 1:02d}", 0, _repinta_brocha(i)) for i in range(3)]
                + [(f"vivo_repinta_pintura_{i + 1:02d}", 1, _repinta_pintura(i)) for i in range(3)]
                + [(f"vivo_repinta_sal_{i + 1:02d}", 2, _repinta_sal(i)) for i in range(3)]
            ),
            "quien-estiba-cajas": (
                [(f"vivo_estiba_madera_{i + 1:02d}", 0, _estiba_madera(i)) for i in range(3)]
                + [(f"vivo_estiba_clavo_{i + 1:02d}", 1, _estiba_clavo(i)) for i in range(3)]
                + [(f"vivo_estiba_cabo_{i + 1:02d}", 2, _estiba_cabo(i)) for i in range(3)]
            ),
            "quien-cuida-frigorifico": (
                [(f"vivo_frigorifico_crujido_{i + 1:02d}", 0, _frigorifico_crujido(i)) for i in range(3)]
                + [(f"vivo_frigorifico_gota_{i + 1:02d}", 1, _frigorifico_gota(i)) for i in range(3)]
                + [(f"vivo_frigorifico_escarcha_{i + 1:02d}", 2, _frigorifico_escarcha(i)) for i in range(3)]
            ),
        },
        3: {
            "la-vendedora": (
                [(f"vivo_vendedora_pasos_{i + 1:02d}", 0, _vendedora_pasos(i)) for i in range(4)]
                + [(f"vivo_vendedora_tela_{i + 1:02d}", 1, _vendedora_tela(i)) for i in range(4)]
                + [(f"vivo_vendedora_papel_{i + 1:02d}", 2, _vendedora_papel(i)) for i in range(4)]
            ),
            "taller-telon": (
                [(f"vivo_taller_obturador_{i + 1:02d}", 0, _taller_obturador(i)) for i in range(4)]
                + [(f"vivo_taller_telon_{i + 1:02d}", 1, _taller_telon(i)) for i in range(4)]
                + [(f"vivo_taller_lamina_{i + 1:02d}", 2, _taller_lamina(i)) for i in range(4)]
            ),
            "quien-limpia-cristal": (
                [(f"vivo_escaparate_frotado_{i + 1:02d}", 0, _escaparate_frotado(i)) for i in range(3)]
                + [(f"vivo_escaparate_chirrido_{i + 1:02d}", 1, _escaparate_chirrido(i)) for i in range(3)]
                + [(f"vivo_escaparate_cristal_{i + 1:02d}", 2, _escaparate_cristal(i)) for i in range(3)]
            ),
            "quien-lava-tazas": (
                [(f"vivo_taza_loza_{i + 1:02d}", 0, _taza_loza(i)) for i in range(3)]
                + [(f"vivo_taza_agua_{i + 1:02d}", 1, _taza_agua(i)) for i in range(3)]
                + [(f"vivo_taza_escurrido_{i + 1:02d}", 2, _taza_escurrido(i)) for i in range(3)]
            ),
            "quien-cose-toldo": (
                [(f"vivo_toldo_tela_{i + 1:02d}", 0, _toldo_tela(i)) for i in range(3)]
                + [(f"vivo_toldo_aguja_{i + 1:02d}", 1, _toldo_aguja(i)) for i in range(3)]
                + [(f"vivo_toldo_hilo_{i + 1:02d}", 2, _toldo_hilo(i)) for i in range(3)]
            ),
        },
    }
