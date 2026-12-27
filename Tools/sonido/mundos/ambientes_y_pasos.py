"""Ambientes casi en silencio (bucle exacto 12 s) y pasos de superficie para mundos 2 a 5."""

from __future__ import annotations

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
    ruido_espectral_periodico,
    ruido_rosa,
    sumar_circular,
)
from sintesis_base import aplicar_eco_corto, modos_amortiguados, pisada_tierra_suelta


# ---------------------------------------------------------------------------
# Ambientes casi en silencio (12.0 s, estrictamente periódicos)
# ---------------------------------------------------------------------------

def ambiente_almacenes() -> np.ndarray:
    """Mundo 2: gran nave portuaria de piedra y vigas de madera, rumor muy lejano de canal (12 s)."""
    rng = np.random.default_rng(6201)
    dur = 12.0
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    nave = ruido_espectral_periodico(
        n,
        rng,
        62.0,
        1350.0,
        pendiente_db_oct=-4.5,
        resonancias=[(112.0, 22.0, 1.45), (245.0, 40.0, 1.05), (510.0, 80.0, 0.65)],
    )
    canal_lejano = ruido_espectral_periodico(n, rng, 48.0, 320.0, pendiente_db_oct=-4.0)
    aire_alto = ruido_espectral_periodico(n, rng, 580.0, 2200.0, pendiente_db_oct=-5.5)

    m1 = 0.76 + 0.16 * np.sin(2.0 * np.pi * (1.0 / dur) * t + 0.5) + 0.08 * np.sin(2.0 * np.pi * (3.0 / dur) * t)
    m2 = 0.66 + 0.24 * np.sin(2.0 * np.pi * (2.0 / dur) * t + 1.4) + 0.10 * np.sin(2.0 * np.pi * (4.0 / dur) * t)
    sig = 0.72 * nave * m1 + 0.40 * canal_lejano * m2 + 0.18 * aire_alto * m1

    # Un lejano crujido grave de viga de madera envuelto circularmente.
    lg = int(round(0.85 * FS))
    tt = np.arange(lg, dtype=np.float64) / FS
    viga = 0.09 * np.sin(2.0 * np.pi * (126.0 * tt - 3.5 * tt * tt)) * envolvente_ar(lg, 0.22, 0.45, 1.8)
    sumar_circular(sig, viga, int(round(5.2 * FS)))

    return normalizar_sonoridad(sig, objetivo_rms_db=-20.5, periodico=True)


def ambiente_pasaje() -> np.ndarray:
    """Mundo 3: galería estrecha de vidrio y hierro al mediodía, aire resonante claro y quieto (12 s)."""
    rng = np.random.default_rng(6302)
    dur = 12.0
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    boveda = ruido_espectral_periodico(
        n,
        rng,
        140.0,
        2900.0,
        pendiente_db_oct=-3.6,
        resonancias=[(295.0, 42.0, 1.25), (690.0, 95.0, 1.10), (1480.0, 180.0, 0.85)],
    )
    vidrio_aire = ruido_espectral_periodico(
        n,
        rng,
        1100.0,
        4200.0,
        pendiente_db_oct=-4.8,
        resonancias=[(2350.0, 280.0, 0.72)],
    )
    m1 = 0.78 + 0.14 * np.sin(2.0 * np.pi * (1.0 / dur) * t + 0.9) + 0.08 * np.sin(2.0 * np.pi * (2.0 / dur) * t)
    m2 = 0.70 + 0.20 * np.sin(2.0 * np.pi * (3.0 / dur) * t + 2.1) + 0.10 * np.sin(2.0 * np.pi * (5.0 / dur) * t)
    sig = 0.74 * boveda * m1 + 0.34 * vidrio_aire * m2
    return normalizar_sonoridad(sig, objetivo_rms_db=-20.5, periodico=True)


def ambiente_ciudad_alta() -> np.ndarray:
    """Mundo 4: terrazas en lo alto con viento de atardecer entre balcones y cables (12 s)."""
    rng = np.random.default_rng(6403)
    dur = 12.0
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    viento_bajo = ruido_espectral_periodico(n, rng, 75.0, 820.0, pendiente_db_oct=-3.8)
    viento_alto = ruido_espectral_periodico(
        n,
        rng,
        360.0,
        2800.0,
        pendiente_db_oct=-4.2,
        resonancias=[(540.0, 75.0, 1.15), (1080.0, 140.0, 0.78)],
    )
    rafaga = 0.56 + 0.28 * np.sin(2.0 * np.pi * (1.0 / dur) * t + 0.2) + 0.16 * np.sin(2.0 * np.pi * (2.0 / dur) * t + 2.3)
    silbo_cable = 0.045 * np.sin(2.0 * np.pi * (392.0 * t + 1.2 * np.sin(2.0 * np.pi * (1.0 / dur) * t))) * rafaga

    sig = 0.68 * viento_bajo * (0.72 + 0.28 * rafaga) + 0.48 * viento_alto * rafaga + silbo_cable
    return normalizar_sonoridad(sig, objetivo_rms_db=-20.5, periodico=True)


def ambiente_barrio_viejo() -> np.ndarray:
    """Mundo 5: noche cálida en calles curvas, aire grave y lejano rumor marino (12 s)."""
    rng = np.random.default_rng(6504)
    dur = 12.0
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    noche_grave = ruido_espectral_periodico(
        n,
        rng,
        42.0,
        460.0,
        pendiente_db_oct=-4.6,
        resonancias=[(95.0, 20.0, 1.15), (210.0, 38.0, 0.72)],
    )
    aire_calle = ruido_espectral_periodico(n, rng, 280.0, 1750.0, pendiente_db_oct=-5.2)
    m1 = 0.72 + 0.18 * np.sin(2.0 * np.pi * (1.0 / dur) * t + 1.5) + 0.10 * np.sin(2.0 * np.pi * (2.0 / dur) * t)
    m2 = 0.68 + 0.22 * np.sin(2.0 * np.pi * (3.0 / dur) * t + 0.4)

    sig = 0.78 * noche_grave * m1 + 0.26 * aire_calle * m2
    return normalizar_sonoridad(sig, objetivo_rms_db=-20.5, periodico=True)


# ---------------------------------------------------------------------------
# Pasos según superficie de cada mundo (4 variantes cada una)
# ---------------------------------------------------------------------------

def _paso_sal(idx: int) -> np.ndarray:
    """Mundo 2: pisada sobre suelo con salitre y granos de sal (crujido granular agudo-medio)."""
    rng = np.random.default_rng(7200 + idx * 37)
    durs = [0.17, 0.19, 0.16, 0.20]
    dur = durs[idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Base breve de apoyo sobre piedra/muelle (160..540 Hz).
    apoyo = pasa_banda(ruido_rosa(n, rng), 140.0, 520.0, orden=3) * np.exp(-t / 0.022) * (1.0 - np.exp(-t / 0.003))
    sig = 0.42 * apoyo

    # Nube de 22..32 micro-fracturas cristalinas de sal bajo la suela (2200..6600 Hz).
    n_granos = [22, 28, 25, 32][idx]
    for _ in range(n_granos):
        t0 = float(rng.beta(1.5, 3.2) * (dur * 0.78))
        i0 = int(round(t0 * FS))
        lg = max(12, int(round(rng.uniform(0.003, 0.009) * FS)))
        cr = np.hanning(lg) * rng.standard_normal(lg)
        f_lo = float(rng.uniform(1900.0, 3400.0))
        cr = pasa_banda(cr, f_lo, min(f_lo + 2600.0, 7200.0), orden=2)
        amp = float(rng.uniform(0.28, 0.92)) * (1.0 - 0.35 * (t0 / dur))
        fin = min(n, i0 + lg)
        sig[i0:fin] += amp * cr[: fin - i0]

    return normalizar_sonoridad(fundido_bordes(sig, 1.5, 16.0), objetivo_rms_db=-21.0, usar_activo=True)


def _paso_baldosa(idx: int) -> np.ndarray:
    """Mundo 3: pisada limpia sobre baldosa pulida con breve eco de galería de vidrio."""
    rng = np.random.default_rng(7300 + idx * 41)
    durs = [0.30, 0.33, 0.28, 0.34]
    dur = durs[idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    lg_imp = int(round(0.004 * FS))
    exc = np.zeros(n, dtype=np.float64)
    exc[:lg_imp] = np.hanning(lg_imp) * (0.7 + 0.3 * rng.standard_normal(lg_imp))

    f0 = [1180.0, 1340.0, 1080.0, 1260.0][idx]
    losa = modos_amortiguados(
        n,
        exc,
        [(f0, 12.0, 1.0), (f0 * 1.72, 11.0, 0.70), (f0 * 2.65, 9.0, 0.42), (340.0, 7.0, 0.38)],
    ) * np.exp(-t / 0.022)
    roce = pasa_banda(rng.standard_normal(n), 2100.0, 5200.0, orden=3) * np.exp(-t / 0.012) * 0.26
    seco = losa + roce

    # Cola breve de galería acristalada (reflexiones entre paredes y bóveda de vidrio).
    con_eco = aplicar_eco_corto(
        seco,
        [(26.0 + idx * 2.0, 0.34), (58.0 + idx * 3.0, 0.22), (102.0, 0.13), (156.0, 0.07)],
        corte_bajos_hz=3600.0,
    )
    return normalizar_sonoridad(fundido_bordes(con_eco, 1.0, 26.0), objetivo_rms_db=-21.0, usar_activo=True)


def _paso_escalera(idx: int) -> np.ndarray:
    """Mundo 4: pisada firme sobre peldaño de piedra de escalinata (resonancia pétrea y doble apoyo)."""
    rng = np.random.default_rng(7400 + idx * 43)
    durs = [0.22, 0.24, 0.21, 0.25]
    dur = durs[idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Tacón + punta sobre peldaño de piedra tallada.
    exc = np.zeros(n, dtype=np.float64)
    for t0, amp, w in [(0.004, 1.0, 0.006), (0.042 + 0.005 * idx, 0.48, 0.007)]:
        i0 = int(round(t0 * FS))
        lg = max(8, int(round(w * FS)))
        exc[i0 : i0 + lg] += amp * np.hanning(lg) * (0.65 + 0.35 * rng.standard_normal(lg))

    f0 = [410.0, 465.0, 380.0, 440.0][idx]
    peldano = modos_amortiguados(
        n,
        exc,
        [(f0, 9.0, 1.0), (f0 * 2.18, 10.0, 0.72), (f0 * 3.85, 8.0, 0.46), (175.0, 6.0, 0.55)],
    )
    gravilla = pasa_banda(rng.standard_normal(n), 1600.0, 4800.0, orden=2) * np.exp(-t / 0.028) * 0.24
    sig = aplicar_eco_corto(peldano + gravilla, [(32.0, 0.20), (74.0, 0.10)], corte_bajos_hz=2600.0)
    return normalizar_sonoridad(fundido_bordes(sig, 1.5, 22.0), objetivo_rms_db=-21.0, usar_activo=True)


def _paso_tierra(idx: int) -> np.ndarray:
    """Mundo 5: pisada blanda y polvorienta sobre tierra nocturna del Barrio Viejo."""
    rng = np.random.default_rng(7500 + idx * 47)
    durs = [0.19, 0.21, 0.18, 0.22]
    n = int(round(durs[idx] * FS))
    sig = pisada_tierra_suelta(n, 0.008, 1.0, rng, con_piedra=0.16 + 0.05 * idx)
    sig = pasa_bajos(sig, 3800.0, orden=2)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 22.0), objetivo_rms_db=-21.0, usar_activo=True)


def todos_los_ambientes_y_pasos() -> dict[int, dict[str, tuple[np.ndarray, bool]]]:
    """Devuelve {orden_mundo: {nombre_sin_ext: (muestras, es_bucle)}} para mundos 2 a 5."""
    return {
        2: {
            "ambiente_almacenes": (ambiente_almacenes(), True),
            **{f"paso_sal_{i + 1:02d}": (_paso_sal(i), False) for i in range(4)},
        },
        3: {
            "ambiente_pasaje": (ambiente_pasaje(), True),
            **{f"paso_baldosa_{i + 1:02d}": (_paso_baldosa(i), False) for i in range(4)},
        },
        4: {
            "ambiente_ciudad_alta": (ambiente_ciudad_alta(), True),
            **{f"paso_escalera_{i + 1:02d}": (_paso_escalera(i), False) for i in range(4)},
        },
        5: {
            "ambiente_barrio_viejo": (ambiente_barrio_viejo(), True),
            **{f"paso_tierra_{i + 1:02d}": (_paso_tierra(i), False) for i in range(4)},
        },
    }
