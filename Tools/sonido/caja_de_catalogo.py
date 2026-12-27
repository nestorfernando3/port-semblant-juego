"""Reclamo «Altavoz» de Le Catalogue: un vals de caja de música en re menor, exacto y sin respiración.

Comparte tonalidad con la partitura de la ciudad para que ambas puedan sonar juntas sin chocar.
Lo que delata al simulacro es su perfección (misma intensidad, sin rubato), no la aspereza.
"""

from __future__ import annotations

import numpy as np

from nucleo import FS, normalizar_sonoridad, nota_a_hz, sumar_circular

PULSO = 0.60  # 100 pulsos por minuto
COMPASES = 8
DURACION = PULSO * 3 * COMPASES  # 14,4 s

# (compás, pulso, nota MIDI, duración en pulsos)
MELODIA = [
    (0, 0, 74, 1), (0, 1, 77, 1), (0, 2, 81, 1),
    (1, 0, 79, 2), (1, 2, 77, 1),
    (2, 0, 76, 1), (2, 1, 79, 1), (2, 2, 82, 1),
    (3, 0, 81, 3),
    (4, 0, 77, 1), (4, 1, 81, 1), (4, 2, 86, 1),
    (5, 0, 84, 2), (5, 2, 82, 1),
    (6, 0, 81, 1), (6, 1, 79, 1), (6, 2, 76, 1),
    (7, 0, 74, 3),
]
# Bajo y dos notas de acompañamiento por compás: Dm, Gm, C7, F, Dm, Bb, A7, Dm.
ACORDES = [
    (50, 57, 65), (55, 58, 62), (48, 58, 64), (53, 57, 60),
    (50, 57, 65), (46, 58, 62), (45, 55, 61), (50, 57, 65),
]


def _lamina(f0: float, dur_s: float, amp: float) -> np.ndarray:
    """Lámina de caja de música redondeada, con pocos parciales y ataque sin chasquido."""
    n = int(round(dur_s * FS))
    t = np.arange(n, dtype=np.float64) / FS
    ataque = 0.5 * (1.0 - np.cos(np.pi * np.clip(t / 0.007, 0.0, 1.0)))
    cierre = np.clip((dur_s - t) / 0.08, 0.0, 1.0)
    sig = (
        np.exp(-t / 0.75) * np.sin(2 * np.pi * f0 * t)
        + 0.20 * np.exp(-t / 0.32) * np.sin(2 * np.pi * 2 * f0 * t)
        + 0.07 * np.exp(-t / 0.10) * np.sin(2 * np.pi * 4 * f0 * t)
    )
    return amp * ataque * cierre * sig


def caja_de_catalogo(mundo: int) -> np.ndarray:
    """Una variante por mundo: 1 iguala, 2 estampa, 3 refleja, 4 numera, 5 imita la fiesta."""
    buf = np.zeros(int(round(DURACION * FS)), dtype=np.float64)

    def poner(compas: float, pulso: float, midi: int, dur_s: float, amp: float) -> None:
        inicio = ((compas * 3 + pulso) * PULSO) % DURACION
        sumar_circular(buf, _lamina(nota_a_hz(midi), dur_s, amp), int(round(inicio * FS)))

    melodia = MELODIA
    if mundo == 2:  # El sello: los cuatro primeros compases se estampan dos veces.
        primera = [m for m in MELODIA if m[0] < 4]
        melodia = primera + [(c + 4, p, n, d) for c, p, n, d in primera]

    for compas, pulso, midi, dur in melodia:
        largo = 0.42 if mundo == 4 else 0.55 + dur * PULSO
        poner(compas, pulso, midi, largo, 0.80)
        if mundo == 3:  # El reflejo: la misma nota, una octava arriba y medio pulso después.
            poner(compas, pulso + 0.5, midi + 12, 0.7, 0.20)
        if mundo == 5 and dur > 1:  # El folleto: un adorno idéntico en cada nota larga.
            poner(compas, pulso + 1.0, midi + 3 if midi in (74, 76, 81) else midi + 2, 0.4, 0.30)
            poner(compas, pulso + 1.5, midi, 0.5, 0.34)

    acordes = ACORDES[:4] * 2 if mundo == 2 else ACORDES
    for compas, (bajo, a, b) in enumerate(acordes):
        poner(compas, 0, bajo, 1.3, 0.50)
        for pulso in (1, 2):
            poner(compas, pulso, a, 0.55, 0.20)
            poner(compas, pulso, b, 0.55, 0.20)

    return normalizar_sonoridad(buf, objetivo_rms_db=-23.0, periodico=True)
