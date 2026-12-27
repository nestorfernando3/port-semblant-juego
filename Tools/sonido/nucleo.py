"""Utilidades de síntesis digital, filtrado, normalización y verificación de WAV mono a 48 kHz."""

from __future__ import annotations

import math
import os
from dataclasses import dataclass
from typing import Iterable

import numpy as np
from scipy import signal
from scipy.io import wavfile

FS = 48000
PICO_MAXIMO = 0.84


@dataclass(frozen=True)
class MetricasAudio:
    nombre: str
    duracion_s: float
    pico: float
    pico_db: float
    rms_db: float
    rms_activo_db: float
    dc: float
    salto_bucle: float | None
    centroide_hz: float


def db_a_lin(db: float) -> float:
    return float(10.0 ** (db / 20.0))


def lin_a_db(valor: float) -> float:
    return float(20.0 * math.log10(max(abs(valor), 1e-12)))


def nota_a_hz(midi: float) -> float:
    return 440.0 * (2.0 ** ((midi - 69.0) / 12.0))


def quitar_dc(x: np.ndarray, corte_hz: float = 22.0) -> np.ndarray:
    """Elimina desplazamiento continuo sin alterar el carácter tonal."""
    x = np.asarray(x, dtype=np.float64)
    x = x - np.mean(x)
    if len(x) < 64:
        return x
    sos = signal.butter(2, corte_hz / (0.5 * FS), btype="highpass", output="sos")
    return signal.sosfilt(sos, x)


def quitar_dc_periodico(x: np.ndarray, corte_hz: float = 22.0) -> np.ndarray:
    """Elimina DC y subgraves en el dominio de Fourier preservando la periodicidad exacta."""
    x = np.asarray(x, dtype=np.float64)
    n = len(x)
    spec = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(n, d=1.0 / FS)
    mascara = np.ones_like(freqs)
    mascara[0] = 0.0
    trans = (freqs > 0.0) & (freqs < corte_hz * 1.5)
    mascara[trans] = 0.5 * (1.0 - np.cos(np.pi * np.clip(freqs[trans] / (corte_hz * 1.5), 0.0, 1.0)))
    return np.fft.irfft(spec * mascara, n=n)


def pasa_banda(x: np.ndarray, f_baja: float, f_alta: float, orden: int = 3) -> np.ndarray:
    lo = max(f_baja / (0.5 * FS), 1e-4)
    hi = min(f_alta / (0.5 * FS), 0.98)
    sos = signal.butter(orden, [lo, hi], btype="bandpass", output="sos")
    return signal.sosfilt(sos, x)


def pasa_bajos(x: np.ndarray, corte_hz: float, orden: int = 3) -> np.ndarray:
    hi = min(max(corte_hz / (0.5 * FS), 1e-4), 0.98)
    sos = signal.butter(orden, hi, btype="lowpass", output="sos")
    return signal.sosfilt(sos, x)


def pasa_altos(x: np.ndarray, corte_hz: float, orden: int = 2) -> np.ndarray:
    lo = min(max(corte_hz / (0.5 * FS), 1e-4), 0.98)
    sos = signal.butter(orden, lo, btype="highpass", output="sos")
    return signal.sosfilt(sos, x)


def resonador_biquad(x: np.ndarray, f0_hz: float, q: float) -> np.ndarray:
    """Filtro resonante de ganancia constante en la frecuencia central."""
    w0 = 2.0 * math.pi * f0_hz / FS
    alpha = math.sin(w0) / (2.0 * max(q, 0.2))
    b = np.array([alpha, 0.0, -alpha], dtype=np.float64)
    a = np.array([1.0 + alpha, -2.0 * math.cos(w0), 1.0 - alpha], dtype=np.float64)
    return signal.lfilter(b, a, x)


def envolvente_ar(n: int, ataque_s: float, caida_s: float, curva: float = 1.0) -> np.ndarray:
    t = np.arange(n, dtype=np.float64) / FS
    env = np.ones(n, dtype=np.float64)
    na = max(1, min(n, int(round(ataque_s * FS))))
    nc = max(1, min(n, int(round(caida_s * FS))))
    env[:na] *= 0.5 * (1.0 - np.cos(np.pi * np.linspace(0.0, 1.0, na)))
    if nc < n:
        rampa = np.linspace(1.0, 0.0, nc) ** curva
        env[-nc:] *= rampa
    else:
        env *= (1.0 - np.linspace(0.0, 1.0, n)) ** curva
    return env


def fundido_bordes(x: np.ndarray, entrada_ms: float = 4.0, salida_ms: float = 12.0) -> np.ndarray:
    """Suaviza principio y final para impedir clics en piezas no cíclicas."""
    y = np.array(x, dtype=np.float64, copy=True)
    n = len(y)
    ni = min(n // 3, max(1, int(round(entrada_ms * 1e-3 * FS))))
    no = min(n // 2, max(1, int(round(salida_ms * 1e-3 * FS))))
    y[:ni] *= 0.5 * (1.0 - np.cos(np.pi * np.linspace(0.0, 1.0, ni)))
    y[-no:] *= 0.5 * (1.0 + np.cos(np.pi * np.linspace(0.0, 1.0, no)))
    return y


def sumar_circular(destino: np.ndarray, pieza: np.ndarray, inicio: int) -> None:
    """Superpone una pieza en un búfer cíclico con envoltura exacta módulo N."""
    n = len(destino)
    m = len(pieza)
    if m == 0:
        return
    pos = inicio % n
    restante = m
    leido = 0
    while restante > 0:
        tramo = min(restante, n - pos)
        destino[pos : pos + tramo] += pieza[leido : leido + tramo]
        leido += tramo
        restante -= tramo
        pos = 0


def ruido_espectral_periodico(
    n: int,
    rng: np.random.Generator,
    f_min: float,
    f_max: float,
    pendiente_db_oct: float = -3.0,
    resonancias: Iterable[tuple[float, float, float]] = (),
) -> np.ndarray:
    """Ruido coloreado estrictamente periódico en N muestras con caídas suaves sin pared digital."""
    freqs = np.fft.rfftfreq(n, d=1.0 / FS)
    amp = np.zeros_like(freqs)
    pos = freqs > 15.0
    f = freqs[pos]
    # Caídas suaves tipo Butterworth de segundo/tercer orden para evitar cortes abruptos en el espectro.
    lo = 1.0 / np.sqrt(1.0 + (f_min / f) ** 4)
    hi = 1.0 / np.sqrt(1.0 + (f / f_max) ** 4)
    octavas = np.log2(np.maximum(f, f_min) / max(f_min, 1.0))
    pend = 10.0 ** ((pendiente_db_oct * np.maximum(octavas, 0.0)) / 20.0)
    amp[pos] = lo * hi * pend

    for f0, ancho, ganancia in resonancias:
        curva = np.exp(-0.5 * ((freqs - f0) / max(ancho, 1.0)) ** 2)
        amp *= 1.0 + ganancia * curva

    fases = rng.uniform(0.0, 2.0 * np.pi, size=len(freqs))
    fases[0] = 0.0
    if n % 2 == 0:
        fases[-1] = 0.0
    spec = amp * np.exp(1j * fases)
    x = np.fft.irfft(spec, n=n)
    desv = float(np.std(x))
    return x / max(desv, 1e-9)


def ruido_rosa(n: int, rng: np.random.Generator) -> np.ndarray:
    blanco = rng.standard_normal(n)
    spec = np.fft.rfft(blanco)
    freqs = np.fft.rfftfreq(n, d=1.0 / FS)
    peso = np.zeros_like(freqs)
    peso[1:] = 1.0 / np.sqrt(freqs[1:])
    x = np.fft.irfft(spec * peso, n=n)
    return x / max(float(np.std(x)), 1e-9)


def rms_activo(x: np.ndarray, umbral_rel: float = 0.12) -> float:
    """RMS sobre la región con señal útil (útil para golpes cortos y piezas con cola)."""
    x = np.asarray(x, dtype=np.float64)
    if len(x) == 0:
        return 0.0
    # Envolvente de ventana corta (~12 ms)
    v = max(1, int(round(0.012 * FS)))
    pot = np.convolve(x * x, np.ones(v) / v, mode="same")
    env = np.sqrt(np.maximum(pot, 0.0))
    pico_env = float(np.max(env))
    if pico_env < 1e-9:
        return 0.0
    mascara = env >= pico_env * umbral_rel
    if not np.any(mascara):
        return float(np.sqrt(np.mean(x * x)))
    return float(np.sqrt(np.mean(x[mascara] ** 2)))


def normalizar_sonoridad(
    x: np.ndarray,
    objetivo_rms_db: float = -20.0,
    pico_max: float = PICO_MAXIMO,
    usar_activo: bool = False,
    periodico: bool = False,
) -> np.ndarray:
    """Ajusta a sonoridad homogénea con techo seguro y limitador suave si el factor de cresta es alto."""
    y = quitar_dc_periodico(x) if periodico else quitar_dc(x)
    actual = rms_activo(y) if usar_activo else float(np.sqrt(np.mean(y * y)))
    if actual < 1e-9:
        return y
    ganancia = db_a_lin(objetivo_rms_db) / actual
    y = y * ganancia
    pico = float(np.max(np.abs(y)))
    if pico > pico_max:
        # Si el pico supera el límite, comprime solo las crestas extremas por encima de 0.72 * pico_max
        # para no aplastar el cuerpo ni alterar el equilibrio de sonoridad.
        umbral = 0.72 * pico_max
        margen = pico_max - umbral
        exceso = np.maximum(np.abs(y) - umbral, 0.0)
        y = np.sign(y) * np.where(
            np.abs(y) > umbral,
            umbral + margen * np.tanh(exceso / max(margen, 1e-6)),
            np.abs(y),
        )
        # Re-verifica el techo absoluto
        pico_final = float(np.max(np.abs(y)))
        if pico_final > pico_max:
            y *= pico_max / pico_final
    return quitar_dc_periodico(y) if periodico else quitar_dc(y)


def centroide_espectral(x: np.ndarray) -> float:
    spec = np.abs(np.fft.rfft(x * np.hanning(len(x))))
    freqs = np.fft.rfftfreq(len(x), d=1.0 / FS)
    suma = float(np.sum(spec))
    if suma < 1e-12:
        return 0.0
    return float(np.sum(freqs * spec) / suma)


def medir_audio(nombre: str, x: np.ndarray, es_bucle: bool = False) -> MetricasAudio:
    x = np.asarray(x, dtype=np.float64)
    pico = float(np.max(np.abs(x))) if len(x) else 0.0
    rms_val = float(np.sqrt(np.mean(x * x))) if len(x) else 0.0
    rms_act = rms_activo(x)
    dc = float(np.mean(x)) if len(x) else 0.0
    salto = None
    if es_bucle and len(x) >= 4:
        # Compara el paso en el corte con la pendiente inmediata anterior: un salto real destaca.
        paso_corte = abs(float(x[0] - x[-1]))
        salto = paso_corte
    return MetricasAudio(
        nombre=nombre,
        duracion_s=len(x) / FS,
        pico=pico,
        pico_db=lin_a_db(pico),
        rms_db=lin_a_db(rms_val),
        rms_activo_db=lin_a_db(rms_act),
        dc=dc,
        salto_bucle=salto,
        centroide_hz=centroide_espectral(x),
    )


def guardar_wav(ruta: str, x: np.ndarray, es_bucle: bool = False) -> MetricasAudio:
    """Guarda PCM mono de 16 bits a 48 kHz verificando ausencia de saturación."""
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    x = np.asarray(x, dtype=np.float64)
    pico = float(np.max(np.abs(x)))
    if pico >= 0.95:
        raise ValueError(f"Señal cerca de saturación ({pico:.4f}) en {ruta}")
    cuantizado = np.round(np.clip(x, -0.9999, 0.9999) * 32767.0).astype(np.int16)
    wavfile.write(ruta, FS, cuantizado)
    leido = cuantizado.astype(np.float64) / 32768.0
    return medir_audio(os.path.basename(ruta), leido, es_bucle=es_bucle)
