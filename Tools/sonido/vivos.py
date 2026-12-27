"""Síntesis de piezas vivas (secador y pescador), trazo de tinta y agua, ambientes y pasos."""

from __future__ import annotations

import math

import numpy as np

from nucleo import (
    FS,
    envolvente_ar,
    fundido_bordes,
    normalizar_sonoridad,
    pasa_altos,
    pasa_bajos,
    pasa_banda,
    resonador_biquad,
    ruido_espectral_periodico,
    ruido_rosa,
    sumar_circular,
)


def _modos_damped(
    n: int,
    excitacion: np.ndarray,
    modos: list[tuple[float, float, float]],
) -> np.ndarray:
    """Banco de resonadores biquad para cuerpos de madera, casco o plomo."""
    out = np.zeros(n, dtype=np.float64)
    for f0, q, peso in modos:
        if 30.0 < f0 < 0.45 * FS:
            out += peso * resonador_biquad(excitacion, f0, q)
    return out


def _burbuja_minnaert(f0: float, tau: float, chirp: float, dur_s: float) -> np.ndarray:
    """Burbuja acústica física con deslizamiento ascendente de frecuencia (Minnaert)."""
    n = max(16, int(round(dur_s * FS)))
    t = np.arange(n, dtype=np.float64) / FS
    fase = 2.0 * np.pi * f0 * (t + 0.5 * chirp * t * t)
    env = (1.0 - np.exp(-t / 0.0012)) * np.exp(-t / max(tau, 0.004))
    return env * np.sin(fase)


# ---------------------------------------------------------------------------
# Versión 1: quien seca el pescado (cuerda, viento, madera)
# ---------------------------------------------------------------------------

def _secador_cuerda(idx: int) -> np.ndarray:
    """Crujido tenso de cuerda de cáñamo por fricción palo-deslizamiento (stick-slip)."""
    rng = np.random.default_rng(1100 + idx * 37)
    durs = [0.52, 0.74, 0.62, 0.88]
    dur = durs[idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Trayectoria de cadencia de micro-deslizamientos: varía entre tensión creciente y relajación.
    f_ini = [17.0, 29.0, 14.0, 24.0][idx]
    f_fin = [36.0, 15.0, 28.0, 12.0][idx]
    tasa = f_ini + (f_fin - f_ini) * (t / dur) + 4.5 * np.sin(2.0 * np.pi * (1.2 + 0.3 * idx) * t)
    tasa = np.clip(tasa, 7.0, 52.0)

    # Tren estocástico de pulsos suaves de fricción (sin impulsos de 1 muestra que brillen a 8 kHz).
    fase = np.cumsum(tasa / FS)
    cruces = np.where(np.floor(fase[1:]) > np.floor(fase[:-1]))[0] + 1
    impulsos = np.zeros(n, dtype=np.float64)
    lg_p = max(12, int(round(0.0022 * FS)))
    forma_p = np.hanning(lg_p)
    for c in cruces:
        desp = int(rng.integers(-6, 7))
        pos = min(max(c + desp, 0), n - lg_p)
        impulsos[pos : pos + lg_p] += rng.uniform(0.55, 1.15) * rng.choice([-1.0, 1.0]) * forma_p

    # Resonancias fibrosas de la cuerda y la vara donde cuelga.
    base = [235.0, 275.0, 205.0, 310.0][idx]
    modos = [
        (base, 14.0, 1.0),
        (base * 1.78, 16.0, 0.72),
        (base * 2.94, 18.0, 0.52),
        (base * 4.65, 14.0, 0.30),
        (base * 6.80, 10.0, 0.14),
    ]
    cuerpo = pasa_bajos(_modos_damped(n, impulsos, modos), 3200.0, orden=2)

    # Roce seco de fibras de cáñamo acotado en medios-agudos naturales.
    roce = pasa_banda(rng.standard_normal(n), 1500.0, 3400.0, orden=3)
    env_roce = np.convolve(np.abs(impulsos), np.hanning(int(0.045 * FS)), mode="same")
    env_roce /= max(float(np.max(env_roce)), 1e-6)

    env_global = envolvente_ar(n, 0.05 + 0.02 * idx, 0.14 + 0.03 * idx, curva=1.4)
    sig = env_global * (cuerpo + 0.18 * roce * env_roce)
    return normalizar_sonoridad(fundido_bordes(sig), objetivo_rms_db=-20.0, usar_activo=True)


def _secador_viento(idx: int) -> np.ndarray:
    """Ráfaga seca de brisa costera sobre el toldo de lona y los pescados colgados."""
    rng = np.random.default_rng(1200 + idx * 41)
    durs = [1.15, 1.65, 1.38, 2.05]
    dur = durs[idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    rosa = ruido_rosa(n, rng)

    # Dos bandas cálidas que se cruzan suavemente para dar sensación de ráfaga en movimiento.
    f1 = [340.0, 430.0, 290.0, 390.0][idx]
    f2 = [760.0, 920.0, 640.0, 840.0][idx]
    f3 = [1550.0, 1850.0, 1320.0, 1680.0][idx]

    b1 = resonador_biquad(rosa, f1, 3.2)
    b2 = resonador_biquad(rosa, f2, 3.8)
    b3 = resonador_biquad(rosa, f3, 4.2)

    u = t / dur
    peso1 = np.sin(np.pi * np.clip(u * 1.15, 0.0, 1.0)) ** 1.4
    peso2 = np.sin(np.pi * np.clip((u - 0.12) / 0.88, 0.0, 1.0)) ** 1.6
    peso3 = np.sin(np.pi * np.clip((u - 0.22) / 0.72, 0.0, 1.0)) ** 2.0

    # Aleteo sutil del toldo de lona (modulación orgánica 4..7 Hz).
    aleteo_f = [5.2, 6.4, 4.6, 5.8][idx]
    aleteo = 1.0 + 0.16 * np.sin(2.0 * np.pi * aleteo_f * t + 0.7 * np.sin(2.0 * np.pi * 1.3 * t))
    aire = pasa_banda(rosa, 260.0, 2600.0, orden=2) * 0.28

    sig = (0.75 * b1 * peso1 + 0.65 * b2 * peso2 * aleteo + 0.42 * b3 * peso3 + aire * peso1)
    env = envolvente_ar(n, 0.22 + 0.05 * idx, 0.42 + 0.08 * idx, curva=1.6)
    return normalizar_sonoridad(fundido_bordes(sig * env, 12.0, 30.0), objetivo_rms_db=-20.5, usar_activo=True)


def _secador_madera(idx: int) -> np.ndarray:
    """Golpe seco o acomodo de vara y mostrador de madera al sol."""
    rng = np.random.default_rng(1300 + idx * 47)
    durs = [0.34, 0.56, 0.42, 0.68]
    dur = durs[idx]
    n = int(round(dur * FS))

    # Excitación: golpe simple, doble golpe suave o ligero acomodo con micro-golpes.
    exc = np.zeros(n, dtype=np.float64)
    golpes = [
        [(0.012, 1.0, 0.004)],
        [(0.014, 0.92, 0.005), (0.145, 0.62, 0.004)],
        [(0.010, 0.85, 0.003), (0.075, 0.45, 0.004), (0.210, 0.70, 0.005)],
        [(0.015, 0.72, 0.006), (0.195, 0.98, 0.005), (0.310, 0.40, 0.004)],
    ][idx]

    for t0, amp, ancho in golpes:
        i0 = int(round(t0 * FS))
        lg = max(8, int(round(ancho * FS)))
        pulso = np.hanning(lg) * (0.65 + 0.35 * rng.standard_normal(lg))
        fin = min(n, i0 + lg)
        exc[i0:fin] += amp * pulso[: fin - i0]

    # Modos de barra/tabla de madera seca (cálidos y secos, 210..2600 Hz).
    f0 = [230.0, 195.0, 265.0, 215.0][idx]
    modos = [
        (f0, 18.0, 1.00),
        (f0 * 2.24, 22.0, 0.78),
        (f0 * 3.71, 24.0, 0.54),
        (f0 * 5.42, 20.0, 0.34),
        (f0 * 7.85, 16.0, 0.22),
        (f0 * 10.6, 12.0, 0.14),
    ]
    cuerpo = pasa_bajos(_modos_damped(n, exc, modos), 3400.0, orden=2)
    chasquido = pasa_banda(exc, 1200.0, 3200.0, orden=2) * 0.14
    sig = cuerpo + chasquido
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 20.0), objetivo_rms_db=-20.0, usar_activo=True)


# ---------------------------------------------------------------------------
# Versión 2: quien pesca (agua, red, casco)
# ---------------------------------------------------------------------------

def _pescador_agua(idx: int) -> np.ndarray:
    """Chapoteo, burbujas físicas de Minnaert y vaivén de agua en balde o junto al muelle."""
    rng = np.random.default_rng(2100 + idx * 53)
    durs = [0.68, 1.12, 0.85, 1.48]
    dur = durs[idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    sig = np.zeros(n, dtype=np.float64)

    # Cuerpo de agua en movimiento (bajo-medio líquido).
    rosa = ruido_rosa(n, rng)
    cuerpo_agua = pasa_banda(rosa, 110.0, 620.0, orden=3)
    env_ola = envolvente_ar(n, 0.08 + 0.03 * idx, 0.26 + 0.07 * idx, curva=1.7)
    if idx in (1, 3):
        env_ola *= 0.65 + 0.35 * np.sin(np.pi * np.clip(t / dur * 2.2, 0.0, 2.0)) ** 2
    sig += 0.52 * cuerpo_agua * env_ola

    # Rociado fino de salpicadura.
    spray = pasa_banda(rng.standard_normal(n), 2400.0, 6400.0, orden=2)
    env_spray = envolvente_ar(n, 0.025, dur * 0.65, curva=2.4)
    sig += 0.14 * spray * env_spray

    # Racimo de burbujas de Minnaert con deslizamiento ascendente característico del agua.
    n_burbujas = [16, 28, 22, 34][idx]
    for _ in range(n_burbujas):
        t0 = float(rng.uniform(0.02, dur * 0.72))
        f0 = float(np.exp(rng.uniform(math.log(420.0), math.log(2450.0))))
        tau = float(rng.uniform(0.010, 0.038))
        chirp = float(rng.uniform(1.8, 5.2))
        amp = float(rng.uniform(0.18, 0.55)) * (1.0 - 0.35 * (t0 / dur))
        b = amp * _burbuja_minnaert(f0, tau, chirp, min(0.18, tau * 5.0))
        i0 = int(round(t0 * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]

    return normalizar_sonoridad(fundido_bordes(sig, 5.0, 24.0), objetivo_rms_db=-20.0, usar_activo=True)


def _pescador_red(idx: int) -> np.ndarray:
    """Arrastre y sacudida de red húmeda con pequeños plomos golpeándose suavemente."""
    rng = np.random.default_rng(2200 + idx * 59)
    durs = [0.54, 0.86, 0.66, 1.02]
    dur = durs[idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    sig = np.zeros(n, dtype=np.float64)

    # Roce granular de malla húmeda en 1..3 tirones.
    tirones = [
        [(0.06, 0.32, 1.0)],
        [(0.05, 0.28, 0.85), (0.38, 0.36, 1.0)],
        [(0.04, 0.22, 0.78), (0.28, 0.26, 0.95)],
        [(0.05, 0.24, 0.75), (0.34, 0.28, 0.92), (0.64, 0.28, 0.82)],
    ][idx]
    ruido_malla = pasa_banda(rng.standard_normal(n), 820.0, 3400.0, orden=3)
    # Grano de nudos mojados: modulación rápida irregular.
    grano = pasa_bajos(np.abs(rng.standard_normal(n)), 58.0, orden=2)
    grano /= max(float(np.mean(grano)), 1e-6)

    env_red = np.zeros(n, dtype=np.float64)
    for t0, ancho, amp in tirones:
        env_red += amp * np.exp(-0.5 * ((t - (t0 + ancho * 0.5)) / (ancho * 0.32)) ** 2)
    sig += 0.65 * ruido_malla * grano * env_red

    # Pequeños plomos y gotas de la red al sacudirse (clics metálicos apagados + gotas).
    n_plomos = [5, 8, 6, 10][idx]
    for _ in range(n_plomos):
        t0 = float(rng.uniform(0.05, dur * 0.80))
        i0 = int(round(t0 * FS))
        lg = int(round(0.065 * FS))
        imp = np.zeros(lg, dtype=np.float64)
        imp[:6] = np.hanning(6)
        f_p = float(rng.uniform(1350.0, 2150.0))
        plomo = _modos_damped(
            lg,
            imp,
            [(f_p, 14.0, 1.0), (f_p * 1.69, 12.0, 0.62), (f_p * 2.54, 10.0, 0.36)],
        )
        plomo *= np.exp(-np.arange(lg) / (0.018 * FS))
        amp = float(rng.uniform(0.25, 0.60))
        fin = min(n, i0 + lg)
        sig[i0:fin] += amp * plomo[: fin - i0]

    # Microgotas que caen de la malla.
    for _ in range(6 + idx * 2):
        t0 = float(rng.uniform(0.08, dur * 0.86))
        b = float(rng.uniform(0.14, 0.32)) * _burbuja_minnaert(
            float(rng.uniform(1400.0, 3400.0)), 0.012, 3.8, 0.06
        )
        i0 = int(round(t0 * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]

    return normalizar_sonoridad(fundido_bordes(sig, 6.0, 22.0), objetivo_rms_db=-20.0, usar_activo=True)


def _pescador_casco(idx: int) -> np.ndarray:
    """Casco hueco de bote contra el agua y defensas: resonancia grave húmeda y crujido lento."""
    rng = np.random.default_rng(2300 + idx * 61)
    durs = [0.68, 1.05, 0.84, 1.32]
    dur = durs[idx]
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Golpe sordo del casco sobre el agua/defensa.
    exc = np.zeros(n, dtype=np.float64)
    impactos = [
        [(0.020, 1.0, 0.022)],
        [(0.022, 0.90, 0.024), (0.42, 0.58, 0.020)],
        [(0.018, 0.95, 0.018), (0.24, 0.44, 0.016)],
        [(0.025, 0.82, 0.028), (0.58, 0.72, 0.025)],
    ][idx]
    for t0, amp, ancho in impactos:
        i0 = int(round(t0 * FS))
        lg = max(16, int(round(ancho * FS)))
        pulso = np.hanning(lg) * (0.75 + 0.25 * rng.standard_normal(lg))
        fin = min(n, i0 + lg)
        exc[i0:fin] += amp * pulso[: fin - i0]

    # Modos huecos profundos de casco de madera mojada (84..480 Hz).
    f0 = [94.0, 84.0, 108.0, 88.0][idx]
    modos = [
        (f0, 11.0, 1.25),
        (f0 * 1.62, 13.0, 0.92),
        (f0 * 2.48, 15.0, 0.58),
        (f0 * 3.85, 14.0, 0.30),
        (f0 * 5.60, 10.0, 0.14),
    ]
    cuerpo = _modos_damped(n, exc, modos)

    # En dos variantes añade un gemido lento y grave de madera húmeda contra el agua.
    if idx in (1, 3):
        desliz = 0.22 * np.sin(2.0 * np.pi * (f0 * 1.35 * t - 14.0 * t * t / dur))
        desliz *= envolvente_ar(n, 0.16, 0.45, curva=1.8)
        cuerpo += desliz

    # Lamer sordo del agua contra el costado del casco.
    agua_casco = pasa_banda(ruido_rosa(n, rng), 90.0, 380.0, orden=2)
    cuerpo += 0.22 * agua_casco * envolvente_ar(n, 0.08, dur * 0.7, curva=1.5)

    return normalizar_sonoridad(fundido_bordes(cuerpo, 4.0, 30.0), objetivo_rms_db=-19.5, usar_activo=True)


# ---------------------------------------------------------------------------
# Trazo de tinta y agua (ruptura inicial + 9 s de avance capilar)
# ---------------------------------------------------------------------------

def trazo_ruptura() -> np.ndarray:
    """Quiebre del cartel impreso al empezar a rehacerse el signo (2.4 s)."""
    rng = np.random.default_rng(3101)
    dur = 2.4
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    sig = np.zeros(n, dtype=np.float64)

    # 1) Rasgado seco del barniz impreso (0.00..0.48 s): microchasquidos agudos y caída seca.
    for i in range(14):
        t0 = 0.008 + i * 0.026 + float(rng.uniform(-0.006, 0.008))
        if t0 >= 0.46:
            break
        i0 = int(round(t0 * FS))
        lg = int(round(0.018 * FS))
        imp = np.hanning(lg) * rng.standard_normal(lg)
        imp = pasa_banda(imp, 1900.0 + i * 140.0, 7200.0, orden=2)
        amp = float(rng.uniform(0.45, 1.0)) * (1.0 - t0 / 0.55)
        fin = min(n, i0 + lg)
        sig[i0:fin] += amp * imp[: fin - i0]

    # 2) Expansión de tinta y agua que rompe la rigidez (0.08..2.40 s).
    rosa = ruido_rosa(n, rng)
    lavado_agudo = pasa_banda(rosa, 900.0, 3800.0, orden=3)
    lavado_medio = pasa_banda(rosa, 260.0, 1200.0, orden=3)
    env_a = np.where(t > 0.06, np.exp(-(t - 0.06) / 0.55) * (1.0 - np.exp(-(t - 0.06) / 0.04)), 0.0)
    env_m = np.where(t > 0.10, np.exp(-(t - 0.10) / 0.95) * (1.0 - np.exp(-(t - 0.10) / 0.12)), 0.0)
    sig += 0.58 * lavado_agudo * env_a + 0.72 * lavado_medio * env_m

    # 3) Gotas de agua limpia abriéndose sobre el papel.
    for _ in range(18):
        t0 = float(rng.uniform(0.12, 1.55))
        b = float(rng.uniform(0.14, 0.36)) * _burbuja_minnaert(
            float(rng.uniform(520.0, 2100.0)), float(rng.uniform(0.014, 0.042)), 3.2, 0.14
        )
        i0 = int(round(t0 * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]

    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 40.0), objetivo_rms_db=-19.5, usar_activo=True)


def trazo_tinta_agua() -> np.ndarray:
    """Gesto sonoro de 9.0 s que acompaña el avance capilar de la acuarela en ZonaDeColor."""
    rng = np.random.default_rng(3202)
    dur = 9.0
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = t / dur

    # Curva derivada de ZonaDeColor.cs: capilaridad rápida que se frena + dos pulsos de pincel.
    velocidad_capilar = 2.2 * np.power(np.maximum(1.0 - u, 0.0), 1.2)
    velocidad_capilar /= max(float(np.max(velocidad_capilar)), 1e-6)
    pulso1 = 0.48 * np.exp(-0.5 * ((t - 2.25) / 0.62) ** 2)
    pulso2 = 0.36 * np.exp(-0.5 * ((t - 5.35) / 0.72) ** 2)
    env_avance = np.clip(0.88 * velocidad_capilar + pulso1 + pulso2, 0.0, 1.25)
    env_avance *= 1.0 - np.exp(-t / 0.14)
    env_avance *= np.clip((dur - t) / 1.4, 0.0, 1.0) ** 1.3

    rosa = ruido_rosa(n, rng)
    # Transición espectral de pincel húmedo agudo a papel saturado cálido al frenar la mancha.
    banda_brillo = pasa_banda(rosa, 1450.0, 4400.0, orden=3)
    banda_agua = pasa_banda(rosa, 420.0, 1550.0, orden=3)
    banda_papel = pasa_banda(rosa, 160.0, 540.0, orden=3)

    w_brillo = np.power(np.maximum(1.0 - u, 0.0), 1.6) + 0.35 * (pulso1 + pulso2)
    w_agua = np.sin(np.pi * np.clip(u * 1.05, 0.0, 1.0)) ** 0.8 + 0.4 * (pulso1 + pulso2)
    w_papel = np.sin(np.pi * np.clip((u - 0.10) / 0.90, 0.0, 1.0)) ** 1.1

    sig = env_avance * (0.48 * banda_brillo * w_brillo + 0.76 * banda_agua * w_agua + 0.62 * banda_papel * w_papel)

    # Efervescencia capilar muy delicada (poros del papel absorbiendo agua y pigmento).
    n_poros = 75
    for _ in range(n_poros):
        t0 = float(rng.beta(1.3, 2.2) * (dur - 0.8))
        f0 = float(np.exp(rng.uniform(math.log(620.0), math.log(2800.0))))
        b = float(rng.uniform(0.05, 0.16)) * _burbuja_minnaert(f0, 0.015, 2.6, 0.08)
        i0 = int(round(t0 * FS))
        fin = min(n, i0 + len(b))
        sig[i0:fin] += b[: fin - i0]

    # Veladura armónica líquida muy tenue que se disuelve (sin pulso rígido ni bucle).
    bruma = (
        0.045 * np.sin(2.0 * np.pi * (293.66 * t + 1.8 * np.sin(0.6 * t)))
        + 0.032 * np.sin(2.0 * np.pi * (440.00 * t - 1.4 * np.sin(0.45 * t)))
    ) * (pulso1 + pulso2 + 0.25 * np.sin(np.pi * u) ** 2)
    sig += bruma

    return normalizar_sonoridad(fundido_bordes(sig, 8.0, 80.0), objetivo_rms_db=-20.0, usar_activo=False)


# ---------------------------------------------------------------------------
# Ambientes casi en silencio (bucles exactos de 14.0 s)
# ---------------------------------------------------------------------------

def ambiente_muelle() -> np.ndarray:
    """Ambiente abierto del muelle antes del amanecer: oleaje lejano y brisa marina (14 s exactos)."""
    rng = np.random.default_rng(4101)
    dur = 14.0
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Oleaje lento y brisa abierta que se solapan con suavidad (sin muesca ni corte digital).
    oleaje = ruido_espectral_periodico(n, rng, 45.0, 420.0, pendiente_db_oct=-4.0)
    respiracion = 0.62 + 0.24 * np.sin(2.0 * np.pi * (2.0 / dur) * t) + 0.14 * np.sin(2.0 * np.pi * (3.0 / dur) * t + 1.1)

    brisa = ruido_espectral_periodico(n, rng, 210.0, 2400.0, pendiente_db_oct=-4.5)
    mod_brisa = 0.74 + 0.18 * np.sin(2.0 * np.pi * (1.0 / dur) * t + 2.0) + 0.08 * np.sin(2.0 * np.pi * (4.0 / dur) * t)

    # Dos lejanos crujidos sordos de pilotes sumergidos, envueltos circularmente.
    sig = 0.76 * oleaje * respiracion + 0.36 * brisa * mod_brisa
    for t0, f0 in [(3.4, 118.0), (10.1, 102.0)]:
        lg = int(round(0.95 * FS))
        tt = np.arange(lg, dtype=np.float64) / FS
        pilote = 0.12 * np.sin(2.0 * np.pi * (f0 * tt - 4.0 * tt * tt)) * envolvente_ar(lg, 0.18, 0.52, 1.8)
        sumar_circular(sig, pilote, int(round(t0 * FS)))

    return normalizar_sonoridad(sig, objetivo_rms_db=-20.5, periodico=True)


def ambiente_mercado() -> np.ndarray:
    """Ambiente cubierto del Mercado de Hierro al amanecer: aire bajo nave metálica (14 s exactos)."""
    rng = np.random.default_rng(4202)
    dur = 14.0
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Resonancia hueca de la armadura de hierro (modos amplios de nave cubierta, caída natural en agudos).
    nave = ruido_espectral_periodico(
        n,
        rng,
        85.0,
        1800.0,
        pendiente_db_oct=-4.2,
        resonancias=[(148.0, 26.0, 1.5), (322.0, 48.0, 1.2), (685.0, 95.0, 0.85)],
    )
    corriente = ruido_espectral_periodico(
        n,
        rng,
        650.0,
        3200.0,
        pendiente_db_oct=-5.5,
        resonancias=[(1620.0, 260.0, 0.70)],
    )
    mod_nave = 0.78 + 0.14 * np.sin(2.0 * np.pi * (1.0 / dur) * t + 0.4) + 0.08 * np.sin(2.0 * np.pi * (3.0 / dur) * t)
    mod_techo = 0.68 + 0.22 * np.sin(2.0 * np.pi * (2.0 / dur) * t + 1.9) + 0.10 * np.sin(2.0 * np.pi * (5.0 / dur) * t)

    sig = 0.76 * nave * mod_nave + 0.32 * corriente * mod_techo
    return normalizar_sonoridad(sig, objetivo_rms_db=-20.5, periodico=True)


# ---------------------------------------------------------------------------
# Pasos de la figura (muy tenues en mezcla; distintos sobre madera y piedra)
# ---------------------------------------------------------------------------

def _paso_madera(idx: int) -> np.ndarray:
    """Paso ligero sobre tablas huecas del embarcadero: cuerpo cálido grave-medio y roce suave."""
    rng = np.random.default_rng(5100 + idx * 67)
    durs = [0.18, 0.20, 0.17, 0.19]
    n = int(round(durs[idx] * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Contacto blando y cálido sobre tablas huecas (acotado por debajo de 1600 Hz).
    lg_imp = int(round(0.016 * FS))
    exc = np.zeros(n, dtype=np.float64)
    exc[:lg_imp] = np.hanning(lg_imp) * (0.85 + 0.15 * rng.standard_normal(lg_imp))
    exc = pasa_bajos(exc, 1100.0, orden=3)

    f0 = [145.0, 162.0, 134.0, 156.0][idx]
    tabla = _modos_damped(
        n,
        exc,
        [(f0, 9.0, 1.25), (f0 * 1.95, 11.0, 0.82), (f0 * 3.18, 10.0, 0.36)],
    )
    roce = pasa_banda(rng.standard_normal(n), 320.0, 1250.0, orden=3) * np.exp(-t / 0.028)
    sig = pasa_bajos(tabla + 0.16 * roce, 1600.0, orden=3)
    return normalizar_sonoridad(fundido_bordes(sig, 2.0, 18.0), objetivo_rms_db=-21.0, usar_activo=True)


def _paso_piedra(idx: int) -> np.ndarray:
    """Paso ligero sobre piedra de la explanada o el mercado: seco, breve y más agudo."""
    rng = np.random.default_rng(5200 + idx * 71)
    durs = [0.12, 0.13, 0.11, 0.14]
    n = int(round(durs[idx] * FS))
    t = np.arange(n, dtype=np.float64) / FS

    # Golpe mineral breve + pequeño grano de arena/polvo en la pisada.
    lg_imp = int(round(0.005 * FS))
    exc = np.zeros(n, dtype=np.float64)
    exc[:lg_imp] = np.hanning(lg_imp) * (0.6 + 0.4 * rng.standard_normal(lg_imp))

    f0 = [1480.0, 1720.0, 1360.0, 1620.0][idx]
    piedra = _modos_damped(
        n,
        exc,
        [(f0, 8.0, 0.85), (f0 * 1.68, 7.0, 0.65), (f0 * 2.55, 6.0, 0.45)],
    )
    grano = pasa_banda(rng.standard_normal(n), 1800.0, 5600.0, orden=3) * np.exp(-t / 0.018)
    apoyo = pasa_banda(exc, 240.0, 620.0, orden=2) * 0.20
    sig = piedra * np.exp(-t / 0.025) + 0.42 * grano + apoyo
    return normalizar_sonoridad(fundido_bordes(sig, 1.0, 14.0), objetivo_rms_db=-21.0, usar_activo=True)


def todas_las_piezas() -> dict[str, tuple[np.ndarray, bool]]:
    """Devuelve {nombre_sin_ext: (muestras, es_bucle)} para todas las piezas no simulacro."""
    out: dict[str, tuple[np.ndarray, bool]] = {}
    for i in range(4):
        out[f"vivo_secador_cuerda_{i + 1:02d}"] = (_secador_cuerda(i), False)
        out[f"vivo_secador_viento_{i + 1:02d}"] = (_secador_viento(i), False)
        out[f"vivo_secador_madera_{i + 1:02d}"] = (_secador_madera(i), False)
        out[f"vivo_pescador_agua_{i + 1:02d}"] = (_pescador_agua(i), False)
        out[f"vivo_pescador_red_{i + 1:02d}"] = (_pescador_red(i), False)
        out[f"vivo_pescador_casco_{i + 1:02d}"] = (_pescador_casco(i), False)
        out[f"paso_madera_{i + 1:02d}"] = (_paso_madera(i), False)
        out[f"paso_piedra_{i + 1:02d}"] = (_paso_piedra(i), False)

    out["trazo_ruptura"] = (trazo_ruptura(), False)
    out["trazo_tinta_agua"] = (trazo_tinta_agua(), False)
    out["ambiente_muelle"] = (ambiente_muelle(), True)
    out["ambiente_mercado"] = (ambiente_mercado(), True)
    return out
