#!/usr/bin/env python3
"""Punto de entrada: sintetiza todos los WAV en Assets/PortSemblant/Sonido y los estudios en Estudios/sonido."""

from __future__ import annotations

import os
import sys

RAIZ_SCRIPT = os.path.dirname(os.path.abspath(__file__))
if RAIZ_SCRIPT not in sys.path:
    sys.path.insert(0, RAIZ_SCRIPT)

from estudios import generar_estudios
from nucleo import MetricasAudio, guardar_wav
from simulacros import todas_las_candidatas
from vivos import todas_las_piezas


def _imprimir_tabla(titulo: str, metricas: list[MetricasAudio]) -> None:
    print(f"\n=== {titulo} ({len(metricas)} archivos) ===")
    print(f"{'Archivo':32s} {'Dur(s)':>6s} {'Pico(dB)':>8s} {'RMS(dB)':>8s} {'Act(dB)':>8s} {'Salto':>8s} {'Cent(Hz)':>8s}")
    for m in metricas:
        salto = f"{m.salto_bucle:.5f}" if m.salto_bucle is not None else "   -"
        print(
            f"{m.nombre:32s} {m.duracion_s:6.2f} {m.pico_db:8.2f} {m.rms_db:8.2f} "
            f"{m.rms_activo_db:8.2f} {salto:>8s} {m.centroide_hz:8.0f}"
        )


def _verificar_calidad(metricas: list[MetricasAudio]) -> None:
    errores = []
    for m in metricas:
        if m.pico >= 0.90:
            errores.append(f"{m.nombre}: pico demasiado alto ({m.pico:.4f})")
        if abs(m.dc) > 2e-3:
            errores.append(f"{m.nombre}: desplazamiento DC ({m.dc:.5f})")
        if m.salto_bucle is not None and m.salto_bucle > 0.025:
            errores.append(f"{m.nombre}: salto en el corte del bucle ({m.salto_bucle:.5f})")
    if errores:
        raise RuntimeError("Falló la verificación acústica:\n  " + "\n  ".join(errores))


def main() -> None:
    raiz_repo = os.path.abspath(os.path.join(RAIZ_SCRIPT, "..", ".."))
    carpeta_sonido = os.path.join(raiz_repo, "Assets", "PortSemblant", "Sonido")
    carpeta_estudios = os.path.join(raiz_repo, "Estudios", "sonido")

    candidatas = todas_las_candidatas()
    piezas = todas_las_piezas()

    metricas_assets: list[MetricasAudio] = []
    for nombre, muestras in candidatas.items():
        ruta = os.path.join(carpeta_sonido, nombre + ".wav")
        metricas_assets.append(guardar_wav(ruta, muestras, es_bucle=True))

    for nombre, (muestras, es_bucle) in piezas.items():
        ruta = os.path.join(carpeta_sonido, nombre + ".wav")
        metricas_assets.append(guardar_wav(ruta, muestras, es_bucle=es_bucle))

    _imprimir_tabla("Recursos WAV (Assets/PortSemblant/Sonido)", metricas_assets)
    _verificar_calidad(metricas_assets)

    metricas_estudios = generar_estudios(carpeta_estudios, candidatas, piezas)
    _imprimir_tabla("Estudios (Estudios/sonido)", metricas_estudios)
    _verificar_calidad(metricas_estudios)
    print("\nGeneración de sonido completada sin saturación ni clics de bucle.")


if __name__ == "__main__":
    main()
