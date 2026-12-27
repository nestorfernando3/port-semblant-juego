"""Estudios de audio (~40 s por mundo + comparativas) y espectrogramas PNG en Estudios/sonido/mundos/."""

from __future__ import annotations

import os
import sys
import tempfile

os.environ.setdefault("MPLCONFIGDIR", os.path.join(tempfile.gettempdir(), "mpl-port-semblant"))

_PADRE = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
if _PADRE not in sys.path:
    sys.path.insert(0, _PADRE)

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
from scipy import signal
from scipy.io import wavfile

from estudios import (
    SecuenciadorEstudio,
    _remuestrear_altura,
    _render_simulacro_con_ruptura,
    guardar_espectrograma,
)
from nucleo import FS, MetricasAudio, guardar_wav, medir_audio


class SecuenciadorSinPulso(SecuenciadorEstudio):
    """Variante aperiódica para mundo 5: alterna ráfagas breves y pausas largas sin pulso regular."""

    def __init__(self, cantidad: int, familias: list[int], semilla: int) -> None:
        super().__init__(cantidad, familias, semilla)
        self.ultima_espera = -1.0

    def siguiente(self) -> tuple[int, float, float, float]:
        idx, _, altura, intensidad = super().siguiente()
        for _ in range(8):
            if self.rng.random() < 0.45:
                espera = float(self.rng.uniform(0.32, 0.72))
            else:
                espera = float(self.rng.uniform(0.95, 1.95))
            if self.ultima_espera < 0.0 or abs(espera - self.ultima_espera) > 0.16:
                break
        self.ultima_espera = espera
        return idx, espera, altura, intensidad


def _cargar_wav_float(ruta: str) -> np.ndarray:
    fs, datos = wavfile.read(ruta)
    if fs != FS:
        raise ValueError(f"Se esperaba {FS} Hz en {ruta}, encontrado {fs}.")
    return datos.astype(np.float64) / 32768.0


def render_estudio_mundo_40s(
    simulacro: np.ndarray,
    ambiente: np.ndarray,
    pasos: list[np.ndarray],
    ruptura: np.ndarray,
    trazo: np.ndarray,
    uso1_piezas: list[np.ndarray],
    uso1_familias: list[int],
    uso2_piezas: list[np.ndarray],
    uso2_familias: list[int],
    semilla1: int,
    semilla2: int,
    pasos_irregulares: bool = False,
    uso2_sin_pulso: bool = False,
) -> np.ndarray:
    """Genera un recorrido de 41 s:
    - 0.0..3.5 s: ambiente casi en silencio y pasos de la superficie del mundo
    - 3.5..11.0 s: aviso y bucle exacto del simulacro del mundo
    - 11.0..18.0 s: ruptura, trazo de tinta/agua (simulacro se apaga del todo) y entrada del uso 1
    - 18.0..28.5 s: uso 1 pleno del signo clave
    - 28.5..30.0 s: respiro de ambiente para separar visualmente los dos usos
    - 30.0..41.0 s: uso 2 pleno del signo clave
    """
    dur = 41.0
    n = int(round(dur * FS))
    mezcla = np.zeros(n, dtype=np.float64)

    # 1) Ambiente casi en silencio en todo el tramo.
    reps = int(np.ceil(n / len(ambiente)))
    mezcla += 0.13 * np.tile(ambiente, reps)[:n]

    # 2) Pasos sobre la superficie del mundo durante la entrada (0.5..3.0 s).
    tiempos_pasos = [0.42, 0.89, 1.78, 2.26] if pasos_irregulares else [0.55, 1.35, 2.15, 2.95]
    for k, tp in enumerate(tiempos_pasos):
        p = _remuestrear_altura(pasos[k % len(pasos)], 0.95 + 0.03 * k)
        i0 = int(round(tp * FS))
        fin = min(n, i0 + len(p))
        mezcla[i0:fin] += 0.24 * p[: fin - i0]

    # 3) Simulacro: entra 3.5..5.0 s, suena idéntico 5.0..11.0 s, quiebra 11.0..16.6 s y calla.
    mezcla += _render_simulacro_con_ruptura(
        simulacro,
        total_s=dur,
        t_aviso_ini=3.5,
        t_aviso_fin=5.0,
        t_ruptura=11.0,
        dur_mancha=7.2,
        ganancia=0.64,
    )

    # 4) Ruptura y trazo de tinta y agua (11.0..18.0 s).
    i_rup = int(round(11.0 * FS))
    mezcla[i_rup : min(n, i_rup + len(ruptura))] += 0.46 * ruptura[: min(len(ruptura), n - i_rup)]
    trazo_rec = trazo[: int(round(7.4 * FS))] * np.linspace(1.0, 0.0, int(round(7.4 * FS))) ** 0.35
    mezcla[i_rup : min(n, i_rup + len(trazo_rec))] += 0.44 * trazo_rec[: min(len(trazo_rec), n - i_rup)]

    # 5) Uso 1 del signo clave (entra gradualmente 12.6..18.0 s y suena pleno 18.0..28.4 s).
    sec1 = SecuenciadorEstudio(len(uso1_piezas), uso1_familias, semilla1)
    t_act = 12.8
    while t_act < 28.0:
        idx, espera, altura, intensidad = sec1.siguiente()
        presencia = float(np.clip((t_act - 12.4) / 5.2, 0.0, 1.0))
        if t_act > 27.0:
            presencia *= float(np.clip((28.2 - t_act) / 1.2, 0.0, 1.0))
        pieza = _remuestrear_altura(uso1_piezas[idx], altura)
        i0 = int(round(t_act * FS))
        fin = min(n, i0 + len(pieza))
        mezcla[i0:fin] += (0.68 * intensidad * presencia) * pieza[: fin - i0]
        t_act += espera

    # 6) Uso 2 del signo clave (suena pleno 30.0..40.6 s para comparar con uso 1).
    sec2 = (
        SecuenciadorSinPulso(len(uso2_piezas), uso2_familias, semilla2)
        if uso2_sin_pulso
        else SecuenciadorEstudio(len(uso2_piezas), uso2_familias, semilla2)
    )
    t_act = 30.1
    while t_act < dur - 0.5:
        idx, espera, altura, intensidad = sec2.siguiente()
        presencia = float(np.clip((t_act - 29.8) / 0.8, 0.0, 1.0))
        pieza = _remuestrear_altura(uso2_piezas[idx], altura)
        i0 = int(round(t_act * FS))
        fin = min(n, i0 + len(pieza))
        mezcla[i0:fin] += (0.68 * intensidad * presencia) * pieza[: fin - i0]
        t_act += espera

    pico = float(np.max(np.abs(mezcla)))
    if pico > 0.85:
        mezcla *= 0.85 / pico
    return mezcla


def render_ambientes_y_pasos_mundos(
    ambientes: list[np.ndarray],
    pasos_por_mundo: list[list[np.ndarray]],
) -> np.ndarray:
    """Estudio de 24 s: 6 s por mundo (2, 3, 4, 5) con cruce suave entre ambientes y 4 pasos de cada superficie."""
    dur = 24.0
    n = int(round(dur * FS))
    mezcla = np.zeros(n, dtype=np.float64)
    cruce = 1.6

    for idx_m, amb in enumerate(ambientes):
        t_ini = idx_m * 6.0
        t_fin = (idx_m + 1) * 6.0
        reps = int(np.ceil(n / len(amb)))
        cama = np.tile(amb, reps)[:n]
        t = np.arange(n, dtype=np.float64) / FS
        w = np.zeros(n, dtype=np.float64)

        if idx_m == 0:
            en = (t >= 0.0) & (t < t_fin - cruce * 0.5)
            w[en] = 1.0
        else:
            sub = (t >= t_ini - cruce * 0.5) & (t < t_ini + cruce * 0.5)
            u = (t[sub] - (t_ini - cruce * 0.5)) / cruce
            w[sub] = np.sin(0.5 * np.pi * u)
            en = (t >= t_ini + cruce * 0.5) & (t < (t_fin - cruce * 0.5 if idx_m < 3 else dur))
            w[en] = 1.0

        if idx_m < 3:
            baj = (t >= t_fin - cruce * 0.5) & (t < t_fin + cruce * 0.5)
            u = (t[baj] - (t_fin - cruce * 0.5)) / cruce
            w[baj] = np.cos(0.5 * np.pi * u)

        mezcla += 0.24 * cama * w

        # Pasos propios del mundo (en mundo 5 los intervalos no son regulares).
        offsets = [0.65, 1.32, 2.74, 3.31] if idx_m == 3 else [0.8, 1.85, 2.9, 3.95]
        for k, off in enumerate(offsets):
            p = pasos_por_mundo[idx_m][k % len(pasos_por_mundo[idx_m])]
            i0 = int(round((t_ini + off) * FS))
            fin = min(n, i0 + len(p))
            mezcla[i0:fin] += 0.42 * p[: fin - i0]

    pico = float(np.max(np.abs(mezcla)))
    if pico > 0.85:
        mezcla *= 0.85 / pico
    return mezcla


def guardar_mosaico_simulacros(
    ruta_png: str,
    simulacros_m1: dict[str, np.ndarray],
    simulacros_m25: dict[int, dict[str, np.ndarray]],
) -> None:
    """Genera un PNG comparativo (3 filas = Vitrina/Altavoz/Espejo, 5 columnas = Mundos 1..5, 2 vueltas)."""
    os.makedirs(os.path.dirname(ruta_png), exist_ok=True)
    filas = [
        ("Vitrina", "a_vitrina"),
        ("Altavoz", "b_altavoz"),
        ("Espejo", "c_espejo"),
    ]
    titulos_col = [
        "M1: Mercado",
        "M2: Sello",
        "M3: Reflejo",
        "M4: Catálogo",
        "M5: Folleto",
    ]
    fig, axes = plt.subplots(3, 5, figsize=(18.5, 9.2), dpi=130, sharey=True)
    fig.patch.set_facecolor("#F7F5F0")

    for r, (etq, suf) in enumerate(filas):
        for c in range(5):
            ax = axes[r, c]
            if c == 0:
                bucle = simulacros_m1[f"simulacro_{suf}"]
            else:
                bucle = simulacros_m25[c + 1][f"simulacro_m{c + 1}_{suf}"]
            doble = np.concatenate([bucle, bucle])
            freqs, tiempos, sxx = signal.spectrogram(
                doble, fs=FS, window="hann", nperseg=1024, noverlap=768, mode="magnitude"
            )
            mascara = (freqs >= 60.0) & (freqs <= 6500.0)
            db = 20.0 * np.log10(np.maximum(sxx[mascara, :], 1e-7))
            vmax = max(float(np.percentile(db, 99.5)), -30.0)
            ax.pcolormesh(tiempos, freqs[mascara], db, shading="gouraud", cmap="magma", vmin=vmax - 68.0, vmax=vmax)
            ax.axvline(len(bucle) / FS, color="#F2E9D8", linestyle="--", linewidth=0.9, alpha=0.85)
            ax.set_yscale("log")
            ax.set_ylim(70.0, 6500.0)
            if r == 0:
                ax.set_title(titulos_col[c], fontsize=10, fontweight="bold")
            if c == 0:
                ax.set_ylabel(f"{etq}\nHz", fontsize=9, fontweight="bold")
            if r == 2:
                ax.set_xlabel("Tiempo (s)", fontsize=8)
            m = medir_audio(f"m{c+1}_{suf}", bucle, es_bucle=True)
            ax.text(
                0.03,
                0.05,
                f"cent {m.centroide_hz:.0f} Hz",
                transform=ax.transAxes,
                color="#F7F5F0",
                fontsize=7.5,
                fontweight="bold",
                bbox=dict(facecolor="#1A1A1D", alpha=0.55, edgecolor="none", pad=1.5),
            )

    fig.suptitle(
        "Parentesco y transformación de los simulacros en los cinco mundos (2 vueltas exactas, línea en el corte)",
        fontsize=12,
        fontweight="bold",
        color="#1D2326",
    )
    fig.tight_layout(rect=[0.0, 0.0, 1.0, 0.96])
    fig.savefig(ruta_png, facecolor=fig.get_facecolor())
    plt.close(fig)


def generar_todos_los_estudios_mundos(
    carpeta_estudios_mundos: str,
    carpeta_sonido_m1: str,
    simulacros_m25: dict[int, dict[str, np.ndarray]],
    ambientes_pasos: dict[int, dict[str, tuple[np.ndarray, bool]]],
    bancos_vivos: dict[int, dict[str, list[tuple[str, int, np.ndarray]]]],
) -> list[MetricasAudio]:
    """Genera los 4 estudios de ~41 s (uno por mundo) + ambientes/pasos + mosaico de simulacros."""
    os.makedirs(carpeta_estudios_mundos, exist_ok=True)
    metricas: list[MetricasAudio] = []

    ruptura = _cargar_wav_float(os.path.join(carpeta_sonido_m1, "trazo_ruptura.wav"))
    trazo = _cargar_wav_float(os.path.join(carpeta_sonido_m1, "trazo_tinta_agua.wav"))
    simulacros_m1 = {
        "simulacro_a_vitrina": _cargar_wav_float(os.path.join(carpeta_sonido_m1, "simulacro_a_vitrina.wav")),
        "simulacro_b_altavoz": _cargar_wav_float(os.path.join(carpeta_sonido_m1, "simulacro_b_altavoz.wav")),
        "simulacro_c_espejo": _cargar_wav_float(os.path.join(carpeta_sonido_m1, "simulacro_c_espejo.wav")),
    }

    fichas = [
        (
            2,
            "estudio_mundo2_almacenes",
            "Mundo 2 (Almacenes): simulacro Altavoz, ruptura y saco de café (quien cultiva vs quien carga)",
            "ambiente_almacenes",
            "paso_sal_",
            "quien-cultiva",
            "Uso 1: cultiva (granos, hojas)",
            "quien-carga",
            "Uso 2: carga (cuerda, báscula)",
            False,
            False,
        ),
        (
            3,
            "estudio_mundo3_pasaje",
            "Mundo 3 (El Pasaje): simulacro Altavoz, ruptura y postal (la vendedora vs taller del telón)",
            "ambiente_pasaje",
            "paso_baldosa_",
            "la-vendedora",
            "Uso 1: vendedora (pasos, tela)",
            "taller-telon",
            "Uso 2: taller (obturador, telón)",
            False,
            False,
        ),
        (
            4,
            "estudio_mundo4_ciudad_alta",
            "Mundo 4 (Ciudad Alta): simulacro Altavoz, ruptura y nombre (biblioteca vs plaza)",
            "ambiente_ciudad_alta",
            "paso_escalera_",
            "quien-cuida-biblioteca",
            "Uso 1: biblioteca (papel, eco)",
            "quien-canta-plaza",
            "Uso 2: plaza (voz, palma, tiza)",
            False,
            False,
        ),
        (
            5,
            "estudio_mundo5_barrio_viejo",
            "Mundo 5 (Barrio Viejo): simulacro Altavoz, ruptura y casa (quienes habitan vs fiesta)",
            "ambiente_barrio_viejo",
            "paso_tierra_",
            "quienes-habitan",
            "Uso 1: habitan (patio, mesa)",
            "fiesta-calle",
            "Uso 2: fiesta (pasos irreg., cintas)",
            True,
            True,
        ),
    ]

    for orden, slug, titulo, nom_amb, pref_paso, p1, etq1, p2, etq2, p_irreg, sin_pulso in fichas:
        sim = simulacros_m25[orden][f"simulacro_m{orden}_b_altavoz"]
        amb = ambientes_pasos[orden][nom_amb][0]
        pasos = [ambientes_pasos[orden][f"{pref_paso}{i + 1:02d}"][0] for i in range(4)]

        u1 = bancos_vivos[orden][p1]
        u2 = bancos_vivos[orden][p2]
        audio = render_estudio_mundo_40s(
            sim,
            amb,
            pasos,
            ruptura,
            trazo,
            [x[2] for x in u1],
            [x[1] for x in u1],
            [x[2] for x in u2],
            [x[1] for x in u2],
            semilla1=orden * 100 + 11,
            semilla2=orden * 100 + 29,
            pasos_irregulares=p_irreg,
            uso2_sin_pulso=sin_pulso,
        )
        ruta_wav = os.path.join(carpeta_estudios_mundos, slug + ".wav")
        ruta_png = os.path.join(carpeta_estudios_mundos, slug + ".png")
        metricas.append(guardar_wav(ruta_wav, audio))
        guardar_espectrograma(
            ruta_png,
            audio,
            titulo,
            marcas=[
                (0.2, "Pasos"),
                (3.5, "Simulacro"),
                (11.0, "Ruptura"),
                (18.0, etq1),
                (30.0, etq2),
            ],
            fmax_hz=8000.0,
        )

    # Estudio comparativo de ambientes (cruces suaves) y pasos de los mundos 2..5.
    ambs = [
        ambientes_pasos[2]["ambiente_almacenes"][0],
        ambientes_pasos[3]["ambiente_pasaje"][0],
        ambientes_pasos[4]["ambiente_ciudad_alta"][0],
        ambientes_pasos[5]["ambiente_barrio_viejo"][0],
    ]
    pasos_todos = [
        [ambientes_pasos[2][f"paso_sal_{i + 1:02d}"][0] for i in range(4)],
        [ambientes_pasos[3][f"paso_baldosa_{i + 1:02d}"][0] for i in range(4)],
        [ambientes_pasos[4][f"paso_escalera_{i + 1:02d}"][0] for i in range(4)],
        [ambientes_pasos[5][f"paso_tierra_{i + 1:02d}"][0] for i in range(4)],
    ]
    est_amb = render_ambientes_y_pasos_mundos(ambs, pasos_todos)
    metricas.append(guardar_wav(os.path.join(carpeta_estudios_mundos, "ambientes_y_pasos_mundos_2_a_5.wav"), est_amb))
    guardar_espectrograma(
        os.path.join(carpeta_estudios_mundos, "ambientes_y_pasos_mundos_2_a_5.png"),
        est_amb,
        "Ambientes con cruce suave y pasos de los mundos 2 a 5 (sal, baldosa, escalera, tierra)",
        marcas=[
            (0.2, "M2: Nave y sal"),
            (6.0, "M3: Galería y baldosa"),
            (12.0, "M4: Viento y escalera"),
            (18.0, "M5: Noche y tierra (irreg.)"),
        ],
        fmax_hz=8000.0,
    )

    # Mosaico visual de los 15 simulacros (3 candidatas x 5 mundos).
    guardar_mosaico_simulacros(
        os.path.join(carpeta_estudios_mundos, "simulacros_cinco_mundos.png"),
        simulacros_m1,
        simulacros_m25,
    )

    return metricas
