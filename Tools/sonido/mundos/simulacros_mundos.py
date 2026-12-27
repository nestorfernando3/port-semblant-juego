"""Doce melodías de simulacro para los mundos 2 a 5 (3 candidatas x 4 mundos), todas en bucle exacto.

Cada variante hereda la célula melódica y la familia tímbrica de su candidata del mundo 1
(Vitrina, Altavoz o Espejo), aplicando la lógica de cooptación de su mundo:
- Mundo 2 (Almacenes): el sello y la repetición mecánica (doble estampado de célula + pulso seco de sello).
- Mundo 3 (El Pasaje): el reflejo (doblaje especular e inversión brillante de escaparate).
- Mundo 4 (Ciudad Alta): el catálogo numerado (frases cortadas y equidistantes con índice metálico frío).
- Mundo 5 (Barrio Viejo): la fiesta de folleto (burla de la alegría impresa y rígida; ningún género ni carnaval real).
"""

from __future__ import annotations

import os
import sys

_PADRE = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
if _PADRE not in sys.path:
    sys.path.insert(0, _PADRE)

import numpy as np

from caja_de_catalogo import caja_de_catalogo
from nucleo import FS, normalizar_sonoridad, nota_a_hz, sumar_circular


# ---------------------------------------------------------------------------
# Timbres base emparentados con Tools/sonido/simulacros.py
# ---------------------------------------------------------------------------

def _nota_vitrina(
    f0: float,
    dur_s: float,
    amp: float,
    indice_fm: float = 0.85,
    relacion_fm: float = 3.0,
    factor_caida: float = 0.34,
) -> np.ndarray:
    n = max(16, int(round(dur_s * FS)))
    t = np.arange(n, dtype=np.float64) / FS
    ataque = 0.5 * (1.0 - np.cos(np.pi * np.clip(t / 0.005, 0.0, 1.0)))
    caida = np.exp(-t / max(dur_s * factor_caida, 0.015))
    env = ataque * caida * np.linspace(1.0, 0.0, n) ** 0.25

    mod_env = indice_fm * np.exp(-t / 0.12)
    mod = mod_env * np.sin(2.0 * np.pi * (relacion_fm * f0) * t)
    port = np.sin(2.0 * np.pi * f0 * t + mod)
    brillo = 0.22 * np.exp(-t / 0.05) * np.sin(2.0 * np.pi * (4.0 * f0) * t)
    return amp * env * (port + brillo)


def _nota_espejo(
    f0: float,
    dur_s: float,
    amp: float,
    agudos: float = 1.0,
    rampa_s: float = 0.018,
) -> np.ndarray:
    n = max(16, int(round(dur_s * FS)))
    t = np.arange(n, dtype=np.float64) / FS
    sig = (
        1.00 * np.sin(2.0 * np.pi * f0 * t)
        + 0.36 * np.sin(2.0 * np.pi * 2.0 * f0 * t)
        + 0.18 * agudos * np.sin(2.0 * np.pi * 3.0 * f0 * t)
        + 0.09 * agudos * np.sin(2.0 * np.pi * 4.0 * f0 * t)
        + 0.05 * agudos * np.sin(2.0 * np.pi * 6.0 * f0 * t)
    )
    rampa = min(n // 3, max(1, int(round(rampa_s * FS))))
    env = np.ones(n, dtype=np.float64)
    env[:rampa] = 0.5 * (1.0 - np.cos(np.pi * np.linspace(0.0, 1.0, rampa)))
    env[-rampa:] = 0.5 * (1.0 + np.cos(np.pi * np.linspace(0.0, 1.0, rampa)))
    return amp * env * sig


def _golpe_sello(amp: float = 0.36, f_base: float = 185.0) -> np.ndarray:
    """Pulso seco y exacto de tampón/sello de almacén (sin ruido aleatorio, 100 % mecánico)."""
    dur = 0.065
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    env = (1.0 - np.exp(-t / 0.0015)) * np.exp(-t / 0.014)
    sig = (
        0.72 * np.sin(2.0 * np.pi * f_base * t)
        + 0.45 * np.sin(2.0 * np.pi * (f_base * 2.83) * t) * np.exp(-t / 0.008)
        + 0.30 * np.sin(2.0 * np.pi * 1680.0 * t) * np.exp(-t / 0.004)
    )
    return amp * env * sig


def _marca_indice(amp: float = 0.24, f0: float = 2480.0) -> np.ndarray:
    """Campanilla breve de índice numerado de oficina/catálogo."""
    dur = 0.075
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    env = (1.0 - np.exp(-t / 0.0012)) * np.exp(-t / 0.016)
    sig = np.sin(2.0 * np.pi * f0 * t) + 0.35 * np.sin(2.0 * np.pi * (f0 * 2.0) * t) * np.exp(-t / 0.007)
    return amp * env * sig


def _chasquido_folleto(amp: float = 0.22, f0: float = 1920.0) -> np.ndarray:
    """Chasquido plástico rígido de mecanismo de reclamo turístico (cero tambor real)."""
    dur = 0.036
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    env = (1.0 - np.exp(-t / 0.0008)) * np.exp(-t / 0.0065)
    sig = np.sin(2.0 * np.pi * f0 * t) + 0.50 * np.sin(2.0 * np.pi * (f0 * 1.49) * t)
    return amp * env * sig


# ---------------------------------------------------------------------------
# MUNDO 2 — Almacenes: el sello y la repetición
# ---------------------------------------------------------------------------

def m2_a_vitrina() -> np.ndarray:
    """Vitrina M2 (4.0 s): la célula inicial D-F#-A# se estampa dos veces con sello seco."""
    dur = 4.0
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.40
    # Célula de M1 [74,78,82] estampada dos veces antes de cerrar el contorno [79,84,78,75].
    notas = [
        (0, 74, 0.36, 0.96, 0.90),
        (1, 78, 0.34, 0.82, 0.70),
        (2, 82, 0.38, 1.00, 1.02),
        (3, 74, 0.36, 0.96, 0.90),
        (4, 78, 0.34, 0.82, 0.70),
        (5, 82, 0.42, 1.00, 1.02),
        (6, 79, 0.38, 0.78, 0.62),
        (7, 84, 0.44, 0.92, 0.92),
        (8, 78, 0.38, 0.86, 0.80),
        (9, 75, 0.36, 0.70, 0.52),
    ]
    for idx, midi, d, a, fm in notas:
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi), d, a, fm, factor_caida=0.28), int(round(idx * paso * FS)))

    for idx in (0, 3, 6, 8):
        sumar_circular(buf, _golpe_sello(0.42, 172.0), int(round(idx * paso * FS)))
    for t0, midi in [(0.0, 50), (1.2, 50), (2.4, 56), (3.2, 54)]:
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi), 0.32, 0.44, 0.25, factor_caida=0.28), int(round(t0 * FS)))
    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


def m2_b_altavoz() -> np.ndarray:
    """Altavoz M2: variante del vals de catálogo para este mundo."""
    return caja_de_catalogo(2)


def m2_c_espejo() -> np.ndarray:
    """Espejo M2 (4.8 s): meseta plana repitiendo dos veces el bloque inicial del palíndromo con sello."""
    dur = 4.8
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.60
    voz_alta = [72, 75, 76, 72, 75, 76, 79, 73]
    voz_baja = [65, 67, 65, 67, 69, 67, 65, 64]
    for i, midi in enumerate(voz_alta):
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.46, 0.88, rampa_s=0.012), int(round(i * paso * FS)))
    for i, midi in enumerate(voz_baja):
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.44, 0.54, rampa_s=0.012), int(round(((i + 0.5) * paso) % dur * FS)))
    for i in (0, 3, 6):
        sumar_circular(buf, _golpe_sello(0.38, 165.0), int(round(i * paso * FS)))
    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


# ---------------------------------------------------------------------------
# MUNDO 3 — El Pasaje: el reflejo (doblaje especular brillante de escaparate)
# ---------------------------------------------------------------------------

def m3_a_vitrina() -> np.ndarray:
    """Vitrina M3 (4.0 s): contorno M1 + reflejo invertido brillante en octava/espejo de vidrio."""
    dur = 4.0
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.40
    melodia = [74, 78, 82, 79, 84, 81, 76, 80, 78, 75]
    eje = 79.0
    for idx, midi in enumerate(melodia):
        t0 = idx * paso
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi), 0.44, 0.86, 0.92, relacion_fm=3.0), int(round(t0 * FS)))
        # Reflejo invertido desplazado exactamente medio paso (+0.20 s) y una octava más aérea.
        inv = int(round(2.0 * eje - midi)) + 12
        t_ref = (t0 + 0.20) % dur
        dur_ref = 0.20 if idx == len(melodia) - 1 else 0.34
        sumar_circular(buf, _nota_vitrina(nota_a_hz(inv), dur_ref, 0.34, 0.55, relacion_fm=2.0), int(round(t_ref * FS)))
    for t0, midi in [(0.0, 50), (2.0, 56)]:
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi), 0.55, 0.36, 0.22), int(round(t0 * FS)))
    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


def m3_b_altavoz() -> np.ndarray:
    """Altavoz M3: variante del vals de catálogo para este mundo."""
    return caja_de_catalogo(3)


def m3_c_espejo() -> np.ndarray:
    """Espejo M3 (4.8 s): palíndromo octatónico reflejado simultáneamente en simetría especular aguda."""
    dur = 4.8
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.60
    voz_alta = [72, 75, 76, 79, 78, 76, 75, 73]
    eje = 75.5
    for i, midi in enumerate(voz_alta):
        t0 = i * paso
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.52, 0.78, agudos=1.35), int(round(t0 * FS)))
        inv = int(round(2.0 * eje - midi)) + 12
        t_ref = (t0 + 0.26) % dur
        # Termina justo antes del cierre del ciclo para que el corte del bucle quede con salto mínimo.
        sumar_circular(buf, _nota_espejo(nota_a_hz(inv), 0.30, 0.42, agudos=1.35), int(round(t_ref * FS)))
    for i, midi in enumerate([65, 67, 69, 70, 69, 67, 65, 64]):
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.48, 0.40, agudos=1.0), int(round(i * paso * FS)))
    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


# ---------------------------------------------------------------------------
# MUNDO 4 — Ciudad Alta: el catálogo numerado (frío, recortado, indexado)
# ---------------------------------------------------------------------------

def m4_a_vitrina() -> np.ndarray:
    """Vitrina M4 (4.0 s): contorno M1 cortado en fichas numeradas secas con ping de archivo."""
    dur = 4.0
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.40
    melodia = [74, 78, 82, 79, 84, 81, 76, 80, 78, 75]
    for idx, midi in enumerate(melodia):
        # Duración estrictamente recortada (0.19 s): fichas separadas por aire frío.
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi), 0.19, 0.94, 0.68, factor_caida=0.26), int(round(idx * paso * FS)))
    # Cuatro marcas numeradas equidistantes (entradas 1, 2, 3, 4 del catálogo) + octava grave rígida.
    for k, t0 in enumerate([0.0, 1.0, 2.0, 3.0]):
        sumar_circular(buf, _marca_indice(0.32, 2320.0 + k * 165.0), int(round(t0 * FS)))
        sumar_circular(buf, _nota_vitrina(nota_a_hz(50 if k % 2 == 0 else 56), 0.24, 0.48, 0.22, factor_caida=0.25), int(round(t0 * FS)))
    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


def m4_b_altavoz() -> np.ndarray:
    """Altavoz M4: variante del vals de catálogo para este mundo."""
    return caja_de_catalogo(4)


def m4_c_espejo() -> np.ndarray:
    """Espejo M4 (4.8 s): mesetas cortas separadas por silencios geométricos e índice numerado."""
    dur = 4.8
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.60
    voz_alta = [72, 75, 76, 79, 78, 76, 75, 73]
    voz_baja = [60, 63, 64, 67, 66, 64, 63, 61]
    for i, midi in enumerate(voz_alta):
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.30, 0.90, agudos=0.85, rampa_s=0.010), int(round(i * paso * FS)))
        sumar_circular(buf, _nota_espejo(nota_a_hz(voz_baja[i]), 0.28, 0.50, agudos=0.75, rampa_s=0.010), int(round(i * paso * FS)))
        if i % 2 == 0:
            sumar_circular(buf, _marca_indice(0.28, 2240.0 + (i // 2) * 180.0), int(round(i * paso * FS)))
    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


# ---------------------------------------------------------------------------
# MUNDO 5 — Barrio Viejo: la fiesta de folleto
# (Se burla del folleto plástico e impreso: NINGÚN género ni carnaval real.)
# ---------------------------------------------------------------------------

def m5_a_vitrina() -> np.ndarray:
    """Vitrina M5 (4.0 s): alegría sintética de folleto turístico sobre la célula M1 con adornos rígidos."""
    dur = 4.0
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.40
    melodia = [74, 78, 82, 79, 84, 81, 76, 80, 78, 75]
    for idx, midi in enumerate(melodia):
        t0 = idx * paso
        # Adorno artificial de dos notas excesivamente simétrico (sonrisa congelada de folleto).
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi), 0.22, 0.92, 1.15, relacion_fm=2.0, factor_caida=0.25), int(round(t0 * FS)))
        if idx % 2 == 0:
            sumar_circular(buf, _nota_vitrina(nota_a_hz(midi + 4), 0.14, 0.56, 1.25, relacion_fm=2.0, factor_caida=0.22), int(round((t0 + 0.20) * FS)))
        sumar_circular(buf, _chasquido_folleto(0.24, 1850.0 + (idx % 2) * 320.0), int(round(t0 * FS)))
    for k, t0 in enumerate([0.0, 0.8, 1.6, 2.4, 3.2]):
        midi_b = 54 if k % 2 == 0 else 58
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi_b), 0.22, 0.40, 0.35, relacion_fm=2.0), int(round(t0 * FS)))
    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


def m5_b_altavoz() -> np.ndarray:
    """Altavoz M5: variante del vals de catálogo para este mundo."""
    return caja_de_catalogo(5)


def m5_c_espejo() -> np.ndarray:
    """Espejo M5 (4.8 s): organillo plástico plano de folleto turístico sobre el palíndromo M1."""
    dur = 4.8
    n = int(round(dur * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.60
    voz_alta = [72, 75, 76, 79, 78, 76, 75, 73]
    for i, midi in enumerate(voz_alta):
        t0 = i * paso
        # Trino artificial congelado sobre cada nota del palíndromo.
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.24, 0.86, agudos=1.65, rampa_s=0.008), int(round(t0 * FS)))
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi + 3), 0.20, 0.62, agudos=1.80, rampa_s=0.008), int(round((t0 + 0.28) * FS)))
        sumar_circular(buf, _chasquido_folleto(0.20, 1980.0), int(round(t0 * FS)))
    for i, midi in enumerate([65, 67, 69, 70, 69, 67, 65, 64]):
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.26, 0.46, agudos=1.3, rampa_s=0.008), int(round(i * paso * FS)))
    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


def todos_los_simulacros_mundos() -> dict[int, dict[str, np.ndarray]]:
    """Devuelve {orden_mundo: {nombre_archivo_sin_ext: muestras}} para los mundos 2 a 5."""
    return {
        2: {
            "simulacro_m2_a_vitrina": m2_a_vitrina(),
            "simulacro_m2_b_altavoz": m2_b_altavoz(),
            "simulacro_m2_c_espejo": m2_c_espejo(),
        },
        3: {
            "simulacro_m3_a_vitrina": m3_a_vitrina(),
            "simulacro_m3_b_altavoz": m3_b_altavoz(),
            "simulacro_m3_c_espejo": m3_c_espejo(),
        },
        4: {
            "simulacro_m4_a_vitrina": m4_a_vitrina(),
            "simulacro_m4_b_altavoz": m4_b_altavoz(),
            "simulacro_m4_c_espejo": m4_c_espejo(),
        },
        5: {
            "simulacro_m5_a_vitrina": m5_a_vitrina(),
            "simulacro_m5_b_altavoz": m5_b_altavoz(),
            "simulacro_m5_c_espejo": m5_c_espejo(),
        },
    }
