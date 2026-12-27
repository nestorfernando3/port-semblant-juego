#!/usr/bin/env python3
"""Prepara las piezas generadas con Lyria (Gemini) para el juego.

Uso: python3 Tools/musica/preparar.py <pista.mp3> <nombre_sin_extension>

Recorta silencios de los extremos, iguala la sonoridad a -20 LUFS, suaviza entrada y salida y añade
un respiro de 4 s al final, para que cada vuelta del bucle empiece desde el silencio.
Escribe Assets/PortSemblant/Musica/<nombre>.ogg y muestra medidas de tonalidad, pulso y picos.
"""

import json
import os
import re
import subprocess
import sys

import numpy as np

FS = 48000
RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
NOTAS = ["do", "do#", "re", "mib", "mi", "fa", "fa#", "sol", "lab", "la", "sib", "si"]
MAYOR = np.array([6.35, 2.23, 3.48, 2.33, 4.38, 4.09, 2.52, 5.19, 2.39, 3.66, 2.29, 2.88])
MENOR = np.array([6.33, 2.68, 3.52, 5.38, 2.60, 3.53, 2.54, 4.75, 3.98, 2.69, 3.34, 3.17])


def leer(ruta: str) -> np.ndarray:
    crudo = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", ruta, "-f", "f32le", "-ac", "2", "-ar", str(FS), "-"],
        check=True, capture_output=True).stdout
    return np.frombuffer(crudo, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def sonoridad(ruta: str) -> tuple[float, float]:
    err = subprocess.run(
        ["ffmpeg", "-hide_banner", "-i", ruta, "-af", "loudnorm=print_format=json", "-f", "null", "-"],
        check=True, capture_output=True, text=True).stderr
    datos = json.loads(re.search(r"\{[^{}]*\}", err).group(0))
    return float(datos["input_i"]), float(datos["input_tp"])


def tonalidad(mono: np.ndarray) -> str:
    n = 16384
    marcos = np.lib.stride_tricks.sliding_window_view(mono, n)[:: n // 2] * np.hanning(n)
    mag = np.abs(np.fft.rfft(marcos, axis=1)).mean(axis=0)
    f = np.fft.rfftfreq(n, 1 / FS)
    uso = (f > 80) & (f < 2000)
    clase = np.round(12 * np.log2(f[uso] / 440.0) + 69).astype(int) % 12
    croma = np.bincount(clase, weights=mag[uso], minlength=12)
    puntos = [(np.corrcoef(croma, np.roll(p, k))[0, 1], f"{NOTAS[k]} {m}")
              for k in range(12) for p, m in ((MAYOR, "mayor"), (MENOR, "menor"))]
    return ", ".join(f"{n} ({c:.2f})" for c, n in sorted(puntos, reverse=True)[:2])


def main() -> None:
    entrada, nombre = sys.argv[1:3]
    x = leer(entrada)
    env = np.abs(x).max(axis=1)
    activas = np.flatnonzero(env > 10 ** (-50 / 20))
    x = x[activas[0]: activas[-1] + 1].copy()

    entra, sale = int(0.05 * FS), int(3.0 * FS)
    x[:entra] *= np.linspace(0, 1, entra)[:, None]
    x[-sale:] *= (0.5 + 0.5 * np.cos(np.linspace(0, np.pi, sale)))[:, None]

    lufs, _ = sonoridad(entrada)
    ganancia = min(10 ** ((-20.0 - lufs) / 20), 0.84 / np.abs(x).max())
    x = np.vstack([x * ganancia, np.zeros((4 * FS, 2))])

    destino = os.path.join(RAIZ, "Assets", "PortSemblant", "Musica", nombre + ".ogg")
    subprocess.run(
        ["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ac", "2", "-ar", str(FS), "-i", "-",
         "-map_metadata", "-1", "-c:a", "libvorbis" if "libvorbis" in subprocess.run(
             ["ffmpeg", "-hide_banner", "-encoders"], capture_output=True, text=True).stdout else "vorbis",
         "-strict", "-2", "-q:a", "7", destino],
        input=x.astype(np.float32).tobytes(), check=True)

    lufs_fin, pico = sonoridad(destino)
    tramos = np.array_split(x[: -4 * FS].mean(axis=1), 12)
    curva = " ".join(f"{20 * np.log10(np.sqrt((t ** 2).mean()) + 1e-9):.0f}" for t in tramos)
    print(f"{nombre}: {len(x) / FS:.1f} s, {lufs_fin:.1f} LUFS, pico {pico:.1f} dBTP, "
          f"{os.path.getsize(destino) / 1e6:.1f} MB\n  tonalidad: {tonalidad(x.mean(axis=1))}\n  energía por tramo (dB): {curva}")


if __name__ == "__main__":
    main()
