"""Generación de estudios de audio (40 s, candidatas cortas y pasos) y espectrogramas PNG."""

from __future__ import annotations

import os
import tempfile

# Matplotlib necesita una carpeta escribible fuera del home restringido.
os.environ.setdefault("MPLCONFIGDIR", os.path.join(tempfile.gettempdir(), "mpl-port-semblant"))

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
from scipy import signal

from nucleo import FS, MetricasAudio, guardar_wav, lin_a_db, medir_audio


class SecuenciadorEstudio:
    """Misma regla sin repetición que SecuenciadorVivo.cs en Unity."""

    def __init__(self, cantidad: int, familias: list[int], semilla: int) -> None:
        self.cantidad = cantidad
        self.familias = familias
        self.rng = np.random.default_rng(semilla)
        self.ultimo = -1
        self.penultimo = -1
        self.familia_ant = -1
        self.racha_familia = 0
        self.trigramas: set[tuple[int, int, int]] = set()

    def siguiente(self) -> tuple[int, float, float, float]:
        candidatos = []
        for idx in range(self.cantidad):
            if idx == self.ultimo or (self.cantidad >= 3 and idx == self.penultimo):
                continue
            if self.penultimo >= 0 and (self.penultimo, self.ultimo, idx) in self.trigramas:
                continue
            if self.racha_familia >= 2 and self.familias[idx] == self.familia_ant:
                continue
            candidatos.append(idx)

        if not candidatos:
            self.trigramas.clear()
            candidatos = [i for i in range(self.cantidad) if i != self.ultimo]

        elegido = int(candidatos[int(self.rng.integers(0, len(candidatos)))])
        if self.penultimo >= 0:
            self.trigramas.add((self.penultimo, self.ultimo, elegido))
        if self.familias[elegido] == self.familia_ant:
            self.racha_familia += 1
        else:
            self.familia_ant = self.familias[elegido]
            self.racha_familia = 1
        self.penultimo = self.ultimo
        self.ultimo = elegido

        espera = float(self.rng.uniform(0.46, 1.55))
        altura = float(self.rng.uniform(0.88, 1.14))
        intensidad = float(self.rng.uniform(0.54, 1.0))
        return elegido, espera, altura, intensidad


def _remuestrear_altura(x: np.ndarray, altura: float) -> np.ndarray:
    """Cambia la altura por interpolación cúbica/lineal como AudioSource.pitch en Unity."""
    if abs(altura - 1.0) < 1e-4:
        return x
    n_nuevo = max(8, int(round(len(x) / altura)))
    pos = np.linspace(0.0, len(x) - 1, n_nuevo)
    return np.interp(pos, np.arange(len(x)), x)


def _render_simulacro_con_ruptura(
    clip_bucle: np.ndarray,
    total_s: float,
    t_aviso_ini: float,
    t_aviso_fin: float,
    t_ruptura: float,
    dur_mancha: float,
    ganancia: float,
) -> np.ndarray:
    """Simula entrada por aviso (5..7 s), bucle exacto (7..14 s) y quiebre durante la mancha."""
    n = int(round(total_s * FS))
    out = np.zeros(n, dtype=np.float64)
    largo = len(clip_bucle)
    fase = 0.0

    # Micro-cortes deterministas del simulacro al quebrarse.
    cortes = [(0.65, 0.85), (1.75, 2.08), (3.10, 3.65), (4.55, 5.20), (5.85, 6.50)]

    for i in range(n):
        t = i / FS
        if t < t_aviso_ini:
            continue
        if t < t_ruptura:
            aviso = np.clip((t - t_aviso_ini) / max(t_aviso_fin - t_aviso_ini, 1e-4), 0.0, 1.0)
            env = (aviso ** 1.35) * ganancia
            pitch = 1.0
        else:
            dt = t - t_ruptura
            prog = dt / max(dur_mancha, 1e-4)
            if prog >= 0.78:
                break
            caida = max(0.0, 1.0 - prog / 0.78) ** 1.5
            hueco = 1.0
            for a, b in cortes:
                if a <= dt <= b:
                    hueco = 0.08
                    break
            env = ganancia * caida * hueco
            pitch = 1.0 - 0.16 * (prog / 0.78) ** 1.3

        idx0 = int(fase) % largo
        idx1 = (idx0 + 1) % largo
        frac = fase - int(fase)
        muestra = clip_bucle[idx0] * (1.0 - frac) + clip_bucle[idx1] * frac
        out[i] = muestra * env
        fase = (fase + pitch) % largo
    return out


def render_recorrido_40s(
    simulacro: np.ndarray,
    ambiente: np.ndarray,
    pasos_piedra: list[np.ndarray],
    ruptura: np.ndarray,
    trazo: np.ndarray,
    piezas_vivas: list[np.ndarray],
    familias: list[int],
    semilla: int,
) -> np.ndarray:
    """Recorrido de 40 s: silencio (0..5), simulacro (5..14), ruptura+mancha+secado (14..28), vivo (28..40)."""
    dur = 40.0
    n = int(round(dur * FS))
    mezcla = np.zeros(n, dtype=np.float64)

    # 1) Ambiente casi en silencio a lo largo de todo el recorrido.
    reps = int(np.ceil(n / len(ambiente)))
    cama = np.tile(ambiente, reps)[:n]
    mezcla += 0.13 * cama

    # 2) Tres pasos muy tenues sobre piedra entrando al mercado (0.9 s, 2.1 s, 3.3 s).
    for k, tp in enumerate([0.95, 2.15, 3.30]):
        paso = _remuestrear_altura(pasos_piedra[k % len(pasos_piedra)], 0.96 + 0.04 * k)
        i0 = int(round(tp * FS))
        fin = min(n, i0 + len(paso))
        mezcla[i0:fin] += 0.16 * paso[: fin - i0]

    # 3) Simulacro: entra gradualmente en 5..7 s, suena idéntico 7..14 s, se quiebra en 14..21 s.
    mezcla += _render_simulacro_con_ruptura(
        simulacro,
        total_s=dur,
        t_aviso_ini=5.0,
        t_aviso_fin=7.0,
        t_ruptura=14.0,
        dur_mancha=9.0,
        ganancia=0.64,
    )

    # 4) Ruptura y trazo de tinta y agua (14..23 s = 9 s de mancha).
    i_rup = int(round(14.0 * FS))
    mezcla[i_rup : min(n, i_rup + len(ruptura))] += 0.48 * ruptura[: min(len(ruptura), n - i_rup)]
    mezcla[i_rup : min(n, i_rup + len(trazo))] += 0.50 * trazo[: min(len(trazo), n - i_rup)]

    # 5) Sonido vivo compuesto en el momento desde t = 15.5 s (mancha + 5 s secado + vivo pleno 28..40 s).
    sec = SecuenciadorEstudio(len(piezas_vivas), familias, semilla)
    t_actual = 15.6
    while t_actual < dur - 0.35:
        idx, espera, altura, intensidad = sec.siguiente()
        dt = t_actual - 14.0
        if dt < 9.0:
            u = np.clip((dt - 1.5) / 7.5, 0.0, 1.0)
            presencia = 0.72 * (u * u * (3.0 - 2.0 * u))
        elif dt < 14.0:
            u = np.clip((dt - 9.0) / 5.0, 0.0, 1.0)
            presencia = 0.72 + 0.28 * (u * u * (3.0 - 2.0 * u))
        else:
            presencia = 1.0

        pieza = _remuestrear_altura(piezas_vivas[idx], altura)
        i0 = int(round(t_actual * FS))
        fin = min(n, i0 + len(pieza))
        mezcla[i0:fin] += (0.68 * intensidad * presencia) * pieza[: fin - i0]
        t_actual += espera

    # Techo seguro sin alterar equilibrio (garantía absoluta de cero saturación).
    pico = float(np.max(np.abs(mezcla)))
    if pico > 0.85:
        mezcla *= 0.85 / pico
    return mezcla


def render_pasos_y_ambientes(
    amb_muelle: np.ndarray,
    amb_mercado: np.ndarray,
    pasos_madera: list[np.ndarray],
    pasos_piedra: list[np.ndarray],
) -> np.ndarray:
    """Estudio de 12 s: muelle + pasos madera (0..5 s), cruce (5..7 s), mercado + pasos piedra (7..12 s)."""
    dur = 12.0
    n = int(round(dur * FS))
    t = np.arange(n, dtype=np.float64) / FS
    u = np.clip((t - 5.0) / 2.0, 0.0, 1.0)
    w_muelle = np.cos(0.5 * np.pi * u)
    w_mercado = np.sin(0.5 * np.pi * u)
    mezcla = 0.22 * (amb_muelle[:n] * w_muelle + amb_mercado[:n] * w_mercado)

    # 4 pasos sobre madera (embarcadero) y 4 pasos sobre piedra (mercado) con volumen legible en estudio.
    for k, tp in enumerate([0.8, 1.85, 2.95, 4.0]):
        p = pasos_madera[k % len(pasos_madera)]
        i0 = int(round(tp * FS))
        mezcla[i0 : i0 + len(p)] += 0.42 * p

    for k, tp in enumerate([7.4, 8.45, 9.55, 10.6]):
        p = pasos_piedra[k % len(pasos_piedra)]
        i0 = int(round(tp * FS))
        mezcla[i0 : i0 + len(p)] += 0.42 * p

    pico = float(np.max(np.abs(mezcla)))
    if pico > 0.85:
        mezcla *= 0.85 / pico
    return mezcla


def guardar_espectrograma(
    ruta_png: str,
    x: np.ndarray,
    titulo: str,
    marcas: list[tuple[float, str]] = (),
    fmax_hz: float = 8000.0,
) -> None:
    """Genera PNG con forma de onda y espectrograma logarítmico en dB con marcas temporales."""
    os.makedirs(os.path.dirname(ruta_png), exist_ok=True)
    dur = len(x) / FS
    t = np.arange(len(x), dtype=np.float64) / FS
    m = medir_audio(os.path.basename(ruta_png), x)

    # Usa rejilla 2x2 con columna propia para la barra de color, garantizando alineación exacta en X.
    fig = plt.figure(figsize=(13.2, 6.5), dpi=140)
    gs = fig.add_gridspec(2, 2, width_ratios=[42, 1], height_ratios=[1.0, 2.6], wspace=0.03, hspace=0.10)
    ax_w = fig.add_subplot(gs[0, 0])
    ax_s = fig.add_subplot(gs[1, 0], sharex=ax_w)
    ax_c = fig.add_subplot(gs[1, 1])
    fig.patch.set_facecolor("#F7F5F0")

    # Forma de onda
    paso_vis = max(1, len(x) // 6000)
    ax_w.set_facecolor("#FCFBF8")
    ax_w.plot(t[::paso_vis], x[::paso_vis], color="#2B3A42", linewidth=0.65)
    ax_w.axhline(0.0, color="#8C8C8C", linewidth=0.5, alpha=0.6)
    ax_w.set_ylim(-1.02, 1.02)
    ax_w.set_xlim(0.0, dur)
    ax_w.tick_params(labelbottom=False)
    ax_w.set_ylabel("Amplitud")
    ax_w.set_title(
        f"{titulo}   |   pico {m.pico_db:.1f} dBFS   |   RMS {m.rms_db:.1f} dBFS   |   centroide {m.centroide_hz:.0f} Hz",
        fontsize=10.5,
        fontweight="bold",
        color="#1D2326",
        pad=8,
    )
    ax_w.grid(axis="y", alpha=0.25, linestyle="--")

    # Espectrograma STFT
    nperseg = 2048
    noverlap = 1536
    freqs, tiempos, sxx = signal.spectrogram(
        x, fs=FS, window="hann", nperseg=nperseg, noverlap=noverlap, mode="magnitude"
    )
    mascara = (freqs >= 30.0) & (freqs <= fmax_hz)
    freqs_v = freqs[mascara]
    db = 20.0 * np.log10(np.maximum(sxx[mascara, :], 1e-7))
    vmax = max(float(np.percentile(db, 99.6)), -30.0)
    vmin = vmax - 72.0

    pcm = ax_s.pcolormesh(tiempos, freqs_v, db, shading="gouraud", cmap="magma", vmin=vmin, vmax=vmax)
    ax_s.set_yscale("log")
    ax_s.set_ylim(40.0, fmax_hz)
    ax_s.set_yticks([60, 125, 250, 500, 1000, 2000, 4000, 8000])
    ax_s.get_yaxis().set_major_formatter(matplotlib.ticker.ScalarFormatter())
    ax_s.set_ylabel("Frecuencia (Hz)")
    ax_s.set_xlabel("Tiempo (s)")
    ax_s.set_xlim(0.0, dur)

    cbar = fig.colorbar(pcm, cax=ax_c)
    cbar.set_label("Nivel (dB)", fontsize=9)

    for tx, etiqueta in marcas:
        ax_w.axvline(tx, color="#B83B28", linestyle="--", linewidth=1.0, alpha=0.85)
        ax_s.axvline(tx, color="#F2E9D8", linestyle="--", linewidth=1.0, alpha=0.85)
        ax_w.text(
            tx + dur * 0.006,
            0.86,
            etiqueta,
            fontsize=8.2,
            color="#8F2213",
            fontweight="bold",
            va="top",
        )

    fig.subplots_adjust(left=0.07, right=0.93, top=0.93, bottom=0.09)
    fig.savefig(ruta_png, facecolor=fig.get_facecolor())
    plt.close(fig)


def generar_estudios(
    carpeta_estudios: str,
    candidatas: dict[str, np.ndarray],
    piezas: dict[str, tuple[np.ndarray, bool]],
    candidata_principal: str = "simulacro_b_altavoz",
) -> list[MetricasAudio]:
    """Produce los 5 estudios obligatorios más el de pasos y ambientes, con su PNG cada uno."""
    os.makedirs(carpeta_estudios, exist_ok=True)
    metricas: list[MetricasAudio] = []

    # 1) Tres candidatas cortas (2 vueltas completas para verificar continuidad e identidad del bucle).
    titulos_cand = {
        "simulacro_a_vitrina": ("candidata_a_vitrina", "Candidata A: Vitrina (2 vueltas de 4,0 s, pulso 5/8)"),
        "simulacro_b_altavoz": ("candidata_b_altavoz", "Candidata B: Altavoz (2 vueltas de 3,6 s, banda radial 1950)"),
        "simulacro_c_espejo": ("candidata_c_espejo", "Candidata C: Espejo (2 vueltas de 4,8 s, canon palindrómico)"),
    }
    for clave, (nombre_est, titulo) in titulos_cand.items():
        bucle = candidatas[clave]
        doble = np.concatenate([bucle, bucle])
        ruta_wav = os.path.join(carpeta_estudios, nombre_est + ".wav")
        ruta_png = os.path.join(carpeta_estudios, nombre_est + ".png")
        metricas.append(guardar_wav(ruta_wav, doble, es_bucle=True))
        guardar_espectrograma(
            ruta_png,
            doble,
            titulo,
            marcas=[(len(bucle) / FS, "Corte exacto (vuelta 2)")],
            fmax_hz=8000.0,
        )

    # 2) Dos recorridos de 40 s (silencio, simulacro, ruptura 9 s + secado 5 s, sonido vivo).
    sim = candidatas[candidata_principal]
    amb_mercado = piezas["ambiente_mercado"][0]
    amb_muelle = piezas["ambiente_muelle"][0]
    pasos_madera = [piezas[f"paso_madera_{i:02d}"][0] for i in range(1, 5)]
    pasos_piedra = [piezas[f"paso_piedra_{i:02d}"][0] for i in range(1, 5)]
    ruptura = piezas["trazo_ruptura"][0]
    trazo = piezas["trazo_tinta_agua"][0]

    secador_piezas = (
        [piezas[f"vivo_secador_cuerda_{i:02d}"][0] for i in range(1, 5)]
        + [piezas[f"vivo_secador_viento_{i:02d}"][0] for i in range(1, 5)]
        + [piezas[f"vivo_secador_madera_{i:02d}"][0] for i in range(1, 5)]
    )
    pescador_piezas = (
        [piezas[f"vivo_pescador_agua_{i:02d}"][0] for i in range(1, 5)]
        + [piezas[f"vivo_pescador_red_{i:02d}"][0] for i in range(1, 5)]
        + [piezas[f"vivo_pescador_casco_{i:02d}"][0] for i in range(1, 5)]
    )
    familias = [0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2]
    marcas_40 = [
        (0.0, "Silencio"),
        (5.0, "Aviso"),
        (7.0, "Simulacro"),
        (14.0, "Ruptura y mancha (9 s)"),
        (23.0, "Secado (5 s)"),
        (28.0, "Sonido vivo"),
    ]

    rec_secador = render_recorrido_40s(
        sim, amb_mercado, pasos_piedra, ruptura, trazo, secador_piezas, familias, semilla=101
    )
    metricas.append(guardar_wav(os.path.join(carpeta_estudios, "recorrido_40s_secador.wav"), rec_secador))
    guardar_espectrograma(
        os.path.join(carpeta_estudios, "recorrido_40s_secador.png"),
        rec_secador,
        "Recorrido 40 s (quien seca el pescado: cuerda, viento, madera)",
        marcas=marcas_40,
        fmax_hz=8000.0,
    )

    rec_pescador = render_recorrido_40s(
        sim, amb_mercado, pasos_piedra, ruptura, trazo, pescador_piezas, familias, semilla=202
    )
    metricas.append(guardar_wav(os.path.join(carpeta_estudios, "recorrido_40s_pescador.wav"), rec_pescador))
    guardar_espectrograma(
        os.path.join(carpeta_estudios, "recorrido_40s_pescador.png"),
        rec_pescador,
        "Recorrido 40 s (quien pesca: agua, red, casco)",
        marcas=marcas_40,
        fmax_hz=8000.0,
    )

    # 3) Estudio comparativo de ambientes y pasos (madera frente a piedra).
    rec_pasos = render_pasos_y_ambientes(amb_muelle, amb_mercado, pasos_madera, pasos_piedra)
    metricas.append(guardar_wav(os.path.join(carpeta_estudios, "pasos_y_ambientes.wav"), rec_pasos))
    guardar_espectrograma(
        os.path.join(carpeta_estudios, "pasos_y_ambientes.png"),
        rec_pasos,
        "Ambientes (muelle y mercado) y pasos (madera frente a piedra)",
        marcas=[(0.0, "Muelle y madera"), (5.0, "Cruce"), (7.0, "Mercado y piedra")],
        fmax_hz=8000.0,
    )

    return metricas
