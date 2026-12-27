"""Tres candidatas originales y distintas para la melodía del simulacro (bucle exacto).

Todas evitan vibrato, rubato, ruido orgánico, clichés de marcas y géneros reconocibles:
suenan impecables, cerradas y mecánicas, como el color impreso de Le Catalogue.
"""

from __future__ import annotations

import numpy as np

from caja_de_catalogo import caja_de_catalogo
from nucleo import FS, nota_a_hz, normalizar_sonoridad, sumar_circular


def _nota_vitrina(f0: float, dur_s: float, amp: float, indice_fm: float = 0.85) -> np.ndarray:
    """Timbre cristalino de mecanismo esmaltado (FM limpia de relación entera 3:1, sin madera)."""
    n = int(round(dur_s * FS))
    t = np.arange(n, dtype=np.float64) / FS
    # Envolvente de precisión mecánica: ataque cosenoidal limpio de 6 ms y caída exponencial exacta.
    ataque = 0.5 * (1.0 - np.cos(np.pi * np.clip(t / 0.006, 0.0, 1.0)))
    caida = np.exp(-t / (dur_s * 0.34))
    env = ataque * caida * np.linspace(1.0, 0.0, n) ** 0.25

    mod_env = indice_fm * np.exp(-t / 0.14)
    modulador = mod_env * np.sin(2.0 * np.pi * (3.0 * f0) * t)
    portadora = np.sin(2.0 * np.pi * f0 * t + modulador)
    brillo = 0.22 * np.exp(-t / 0.055) * np.sin(2.0 * np.pi * (4.0 * f0) * t)
    return amp * env * (portadora + brillo)


def candidata_a_vitrina() -> np.ndarray:
    """Candidata A (Vitrina): 4.0 s en 5/8 mecánico, escala sintética simétrica, timbre vítreo."""
    duracion = 4.0
    n = int(round(duracion * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.40  # 10 pasos exactos (dos compases de 5)

    # Contorno original sin tónica tradicional: tonos enteros desplazados con cuarta aumentada.
    # Notas MIDI: D5(74), F#5(78), A#5(82), G5(79), C6(84), A5(81), E5(76), G#5(80)
    melodia = [
        (0, 74, 0.52, 0.95, 0.90),
        (1, 78, 0.46, 0.78, 0.65),
        (2, 82, 0.56, 1.00, 1.05),
        (3, 79, 0.44, 0.72, 0.55),
        (4, 84, 0.64, 0.92, 0.95),
        (5, 81, 0.48, 0.80, 0.65),
        (6, 76, 0.52, 0.88, 0.80),
        (7, 80, 0.46, 0.74, 0.60),
        (8, 78, 0.58, 0.90, 0.85),
        (9, 75, 0.48, 0.68, 0.50),
    ]
    for idx, midi, d, a, fm in melodia:
        inicio = int(round(idx * paso * FS))
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi), d, a, fm), inicio)

    # Doble pulso grave de relojería de escaparate (marca la geometría 3 + 2).
    bajos = [
        (0.0, 50, 0.38, 0.42),
        (1.2, 56, 0.34, 0.34),
        (2.0, 50, 0.38, 0.40),
        (3.2, 54, 0.34, 0.32),
    ]
    for t0, midi, d, a in bajos:
        sumar_circular(buf, _nota_vitrina(nota_a_hz(midi), d, a, indice_fm=0.28), int(round(t0 * FS)))

    # Microtic mecánico cristalino cada dos pasos (exactitud de catálogo).
    for idx in (0, 2, 5, 7):
        tic = _nota_vitrina(nota_a_hz(98), 0.055, 0.16, indice_fm=0.35)
        sumar_circular(buf, tic, int(round(idx * paso * FS)))

    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


def candidata_b_altavoz() -> np.ndarray:
    """Candidata B (Altavoz): vals de caja de música en re menor, 14,4 s, perfecto y sin respiración."""
    return caja_de_catalogo(1)


def _nota_espejo(f0: float, dur_s: float, amp: float) -> np.ndarray:
    """Órgano sintético liso y plano: 5 armónicos puros en meseta, sin grano ni decaimiento."""
    n = int(round(dur_s * FS))
    t = np.arange(n, dtype=np.float64) / FS
    sig = (
        1.00 * np.sin(2.0 * np.pi * f0 * t)
        + 0.36 * np.sin(2.0 * np.pi * 2.0 * f0 * t)
        + 0.18 * np.sin(2.0 * np.pi * 3.0 * f0 * t)
        + 0.09 * np.sin(2.0 * np.pi * 4.0 * f0 * t)
        + 0.05 * np.sin(2.0 * np.pi * 6.0 * f0 * t)
    )
    # Meseta plana (equivalente acústico del color impreso sin degradado).
    rampa = max(1, int(round(0.018 * FS)))
    env = np.ones(n, dtype=np.float64)
    env[:rampa] = 0.5 * (1.0 - np.cos(np.pi * np.linspace(0.0, 1.0, rampa)))
    env[-rampa:] = 0.5 * (1.0 + np.cos(np.pi * np.linspace(0.0, 1.0, rampa)))
    return amp * env * sig


def candidata_c_espejo() -> np.ndarray:
    """Candidata C (Espejo): 4.8 s en canon palindrómico octatónico, meseta plana y lisa."""
    duracion = 4.8
    n = int(round(duracion * FS))
    buf = np.zeros(n, dtype=np.float64)
    paso = 0.60  # 8 pulsos isócronos exactos = 4.8 s

    # Palíndromo melódico sobre escala octatónica (sin centro tonal tradicional):
    # C5(72), Eb5(75), E5(76), G5(79), F#5(78), E5(76), Eb5(75), Db5(73)
    voz_alta = [72, 75, 76, 79, 78, 76, 75, 73]
    # Segunda voz en espejo desplazada medio ciclo y una quinta justa/disminuida por debajo.
    voz_baja = [65, 67, 69, 70, 69, 67, 65, 64]

    for i, midi in enumerate(voz_alta):
        inicio = int(round(i * paso * FS))
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.56, 0.88), inicio)

    for i, midi in enumerate(voz_baja):
        inicio = int(round(((i + 0.5) * paso) % duracion * FS))
        sumar_circular(buf, _nota_espejo(nota_a_hz(midi), 0.54, 0.56), inicio)

    return normalizar_sonoridad(buf, objetivo_rms_db=-20.0, periodico=True)


def todas_las_candidatas() -> dict[str, np.ndarray]:
    return {
        "simulacro_a_vitrina": candidata_a_vitrina(),
        "simulacro_b_altavoz": candidata_b_altavoz(),
        "simulacro_c_espejo": candidata_c_espejo(),
    }
