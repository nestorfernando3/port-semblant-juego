#!/usr/bin/env python3
"""Sintetiza todos los WAV de los mundos 2 a 5 en Assets/PortSemblant/Sonido/Mundo2..Mundo5
y sus estudios con espectrogramas en Estudios/sonido/mundos/.

No toca ningún WAV del mundo 1.
"""

from __future__ import annotations

import json
import os
import sys

RAIZ_MUNDOS = os.path.dirname(os.path.abspath(__file__))
RAIZ_SONIDO = os.path.abspath(os.path.join(RAIZ_MUNDOS, ".."))
for ruta in (RAIZ_MUNDOS, RAIZ_SONIDO):
    if ruta not in sys.path:
        sys.path.insert(0, ruta)

import numpy as np

from ambientes_y_pasos import todos_los_ambientes_y_pasos
from estudios_mundos import generar_todos_los_estudios_mundos
from nucleo import MetricasAudio, guardar_wav
from simulacros_mundos import todos_los_simulacros_mundos
from vivos_m2_m3 import bancos_mundos_2_y_3
from vivos_m4_m5 import (
    PASOS_IRREGULARES_CARNAVAL,
    PASOS_IRREGULARES_FIESTA,
    bancos_mundos_4_y_5,
)

LIMITE_MB = 60.0


def _verificar_metricas(metricas: list[MetricasAudio]) -> None:
    errores = []
    for m in metricas:
        if m.pico >= 0.90:
            errores.append(f"{m.nombre}: pico demasiado alto ({m.pico:.4f})")
        if m.pico < 0.06:
            errores.append(f"{m.nombre}: señal demasiado baja ({m.pico:.4f})")
        if abs(m.dc) > 2.5e-3:
            errores.append(f"{m.nombre}: desplazamiento DC ({m.dc:.5f})")
        if m.salto_bucle is not None:
            limite_salto = 0.005 if m.nombre.startswith("simulacro_") else 0.020
            if m.salto_bucle > limite_salto:
                errores.append(f"{m.nombre}: salto en el corte del bucle ({m.salto_bucle:.5f} > {limite_salto})")
    if errores:
        raise RuntimeError("Falló la verificación acústica:\n  " + "\n  ".join(errores))


def _verificar_pasos_irregulares_m5() -> None:
    for etiqueta, grupos in [("fiesta-calle", PASOS_IRREGULARES_FIESTA), ("comparsa-improvisa", PASOS_IRREGULARES_CARNAVAL)]:
        intervalos = []
        for g in grupos:
            ts = [t for t, _ in g]
            for a, b in zip(ts, ts[1:]):
                intervalos.append(b - a)
        arr = np.array(intervalos, dtype=np.float64)
        cv = float(np.std(arr) / np.mean(arr))
        if cv < 0.25:
            raise RuntimeError(f"Los pasos de {etiqueta} en mundo 5 son demasiado regulares (CV={cv:.3f}).")
        print(f"  Irregularidad de pasos {etiqueta}: intervalos={[round(x, 2) for x in intervalos]}, CV={cv:.3f}")


def main() -> None:
    raiz_repo = os.path.abspath(os.path.join(RAIZ_MUNDOS, "..", "..", ".."))
    carpeta_sonido = os.path.join(raiz_repo, "Assets", "PortSemblant", "Sonido")
    carpeta_estudios = os.path.join(raiz_repo, "Estudios", "sonido", "mundos")

    simulacros = todos_los_simulacros_mundos()
    amb_pasos = todos_los_ambientes_y_pasos()
    vivos = {}
    vivos.update(bancos_mundos_2_y_3())
    vivos.update(bancos_mundos_4_y_5())

    metricas_assets: list[MetricasAudio] = []
    total_bytes = 0
    manifiesto: dict[str, object] = {"mundos": {}}

    for orden in (2, 3, 4, 5):
        carpeta_m = os.path.join(carpeta_sonido, f"Mundo{orden}")
        os.makedirs(carpeta_m, exist_ok=True)
        info_m = {
            "simulacros": [],
            "ambientes_y_pasos": [],
            "personas": {},
        }

        for nombre, muestras in simulacros[orden].items():
            ruta = os.path.join(carpeta_m, nombre + ".wav")
            metricas_assets.append(guardar_wav(ruta, muestras, es_bucle=True))
            total_bytes += os.path.getsize(ruta)
            info_m["simulacros"].append(nombre)

        for nombre, (muestras, es_bucle) in amb_pasos[orden].items():
            ruta = os.path.join(carpeta_m, nombre + ".wav")
            metricas_assets.append(guardar_wav(ruta, muestras, es_bucle=es_bucle))
            total_bytes += os.path.getsize(ruta)
            info_m["ambientes_y_pasos"].append(nombre)

        for id_persona, piezas in vivos[orden].items():
            lista_p = []
            for nombre, familia, muestras in piezas:
                ruta = os.path.join(carpeta_m, nombre + ".wav")
                metricas_assets.append(guardar_wav(ruta, muestras, es_bucle=False))
                total_bytes += os.path.getsize(ruta)
                lista_p.append({"clip": nombre, "familia": familia})
            info_m["personas"][id_persona] = lista_p

        manifiesto["mundos"][str(orden)] = info_m

    _verificar_metricas(metricas_assets)
    _verificar_pasos_irregulares_m5()

    total_mb = total_bytes / (1024.0 * 1024.0)
    print(f"\nTotal WAV nuevos (Mundo2..Mundo5): {len(metricas_assets)} archivos, {total_mb:.2f} MiB (límite {LIMITE_MB:.0f} MiB)")
    if total_mb >= LIMITE_MB:
        raise RuntimeError(f"El conjunto nuevo supera el límite de {LIMITE_MB} MB: {total_mb:.2f} MiB")

    # Resumen por mundo y contraste espectral entre los dos usos de cada signo clave.
    pares_clave = [
        (2, "quien-cultiva", "quien-carga"),
        (3, "la-vendedora", "taller-telon"),
        (4, "quien-cuida-biblioteca", "quien-canta-plaza"),
        (5, "quienes-habitan", "fiesta-calle"),
    ]
    print("\n=== Contraste de centroides en signos clave ===")
    por_nombre = {m.nombre: m for m in metricas_assets}
    for orden, u1, u2 in pares_clave:
        c1 = np.mean([por_nombre[n + ".wav"].centroide_hz for n, _, _ in vivos[orden][u1]])
        c2 = np.mean([por_nombre[n + ".wav"].centroide_hz for n, _, _ in vivos[orden][u2]])
        print(f"  Mundo {orden}: {u1:24s} ({c1:6.0f} Hz)  vs  {u2:20s} ({c2:6.0f} Hz)  | delta={abs(c1 - c2):5.0f} Hz")

    print("\n=== Bucles (simulacros y ambientes) ===")
    for m in metricas_assets:
        if m.salto_bucle is not None:
            print(
                f"  {m.nombre:30s} dur={m.duracion_s:5.2f}s  pico={m.pico_db:6.2f} dB  "
                f"RMS={m.rms_db:6.2f} dB  salto={m.salto_bucle:.5f}  cent={m.centroide_hz:5.0f} Hz"
            )

    metricas_est = generar_todos_los_estudios_mundos(
        carpeta_estudios,
        carpeta_sonido,
        simulacros,
        amb_pasos,
        vivos,
    )
    _verificar_metricas(metricas_est)
    print(f"\n=== Estudios generados en Estudios/sonido/mundos ({len(metricas_est)} WAV + PNG + mosaico) ===")
    for m in metricas_est:
        print(f"  {m.nombre:38s} dur={m.duracion_s:5.2f}s  pico={m.pico_db:6.2f} dB  RMS={m.rms_db:6.2f} dB")

    with open(os.path.join(RAIZ_MUNDOS, "manifiesto.json"), "w", encoding="utf-8") as fh:
        json.dump(manifiesto, fh, ensure_ascii=False, indent=2)

    print("\nGeneración de mundos 2 a 5 completada sin saturación ni saltos de bucle.")


if __name__ == "__main__":
    main()
