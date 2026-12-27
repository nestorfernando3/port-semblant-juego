"""
La fiesta que la cruza (FiestaCalle.fbx, idPersona: fiesta-calle).
Mundo 5 · Signo clave (Uso 2: la fiesta que cruza la casa de la postal).
Dibujos: Baile (cuerpo altísimo elástico) y Cuerpo y noche (trazo largo de brazo).
Estatura ~2,02 m: persona muy alta y zancuda, chaqueta bomber corta echada sobre un solo hombro
con manga vacía cayendo al costado, cabeza despejada con ApoyoMascara (SIN máscara modelada)
y cinta larga de tela lisa anudada a la mano derecha.
"""

import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m5 import (
    ConstructorMalla, limpiar_escena, crear_armadura_m5, vincular_armadura,
    exportar_personaje_m5, anadir_cuello_estandar, anadir_cabeza_estandar,
    anadir_brazo_organico,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 1.04,
    "z_columna": 1.24,
    "z_pecho": 1.44,
    "z_hombro": 1.62,
    "z_cuello": 1.69,
    "z_cabeza": 1.81,
    "z_coronilla": 2.02,
    "ancho_cadera": 0.132,
    "z_rodilla": 0.55,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.242,
    "largo_brazo": 0.35,
    "largo_antebrazo": 0.33,
    "largo_mano": 0.17,
    "con_objeto_d": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.91))
    radios_cab = (0.094, 0.108, 0.116)
    arm, j = crear_armadura_m5("FiestaCalle", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("FiestaCalle_Malla")

    # Piernas muy largas en pantalón urbano holgado y botas altas de cordones.
    c.anadir_pierna_canonica(j, "D", 0.086, 0.072, 0.062, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.066, altura_bota=0.20)
    c.anadir_pierna_canonica(j, "I", 0.086, 0.072, 0.062, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.22, ancho_pie=0.066, altura_bota=0.20)

    # Camiseta ajustada de cuello abierto + chaqueta bomber echada solo sobre el hombro izquierdo (+X)
    # dejando su manga izquierda vacía colgando en diagonal (ropa de calle a medio vestir, cero folclore).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 1.00), "rx": 0.19, "ry": 0.15, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.26), "rx": 0.20, "ry": 0.15, "pesos": [("Columna", 0.60), ("Pecho", 0.40)]},
        {"centro": (0.0, -0.01, 1.54), "rx": 0.23, "ry": 0.15, "pesos": [("Pecho", 0.92), ("Cuello", 0.08)]},
        {"centro": (0.0, -0.01, 1.67), "rx": 0.13, "ry": 0.11, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False)

    # Chaqueta bomber asimétrica de caída suave sobre el hombro izquierdo (+X) y espalda.
    c.anadir_loft([
        {"centro": (0.12, 0.14, 0.96), "rx": 0.23, "ry": 0.11, "rot": (0.18, -0.26, 0.0), "pliegues": (4, 0.06, 0.3),
         "pesos": [("Faldilla", 0.55), ("Columna", 0.45)]},
        {"centro": (0.10, 0.10, 1.28), "rx": 0.24, "ry": 0.13, "rot": (0.10, -0.18, 0.0), "pesos": [("Pecho", 0.65), ("Columna", 0.35)]},
        {"centro": (0.06, 0.02, 1.54), "rx": 0.21, "ry": 0.16, "rot": (0.0, -0.14, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.007, semilla=502)
    # Manga vacía fluida de la chaqueta colgando larga por el costado izquierdo (+X) en espacio negativo.
    c.anadir_tubo(
        [(0.23, 0.04, 1.52), (0.35, 0.08, 1.26), (0.41, 0.12, 1.00), (0.40, 0.14, 0.80)],
        [0.074, 0.068, 0.060, 0.042],
        [[("Pecho", 1.0)], [("Pecho", 0.5), ("Columna", 0.5)], [("Columna", 0.5), ("Faldilla", 0.5)], [("Faldilla", 1.0)]],
        segmentos=8, mat_idx=MAT_PRENDA, aplastamiento=0.65,
    )

    # Cuello largo + cabeza despejada con pelo muy corto (totalmente libre delante para ApoyoMascara, SIN máscara modelada!).
    anadir_cuello_estandar(c, 1.66, 1.81, 0.052, 0.048)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="largo", escala_rostro=1.0)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.03, 0.02)), (0.095, 0.104, 0.098), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=6, mat_idx=MAT_OSCURO)

    # Brazos larguísimos en manga corta con hombros suaves y manos orgánicas de baile.
    anadir_brazo_organico(c, j, "D", 0.066, 0.052, 0.036, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.45)
    anadir_brazo_organico(c, j, "I", 0.066, 0.052, 0.036, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.28)

    # Objeto.D: NUDO Y CINTA DE TELA EN S NACIENDO DIRECTAMENTE DE LA PALMA DERECHA (sin pieza separada ni vara oscura invisible).
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    # Nudo de tela y empuñadura corta en el mismo material claro de la cinta, abrazando la palma.
    c.anadir_ovoide(o, (0.044, 0.038, 0.044), pesos=po, seg_u=8, seg_v=6, mat_idx=MAT_OBJETO)
    punta = o + Vector((-0.09, -0.01, 0.06))
    c.anadir_tubo(
        [o + Vector((0.05, 0.01, -0.04)), o, punta],
        [0.022, 0.026, 0.024], [po] * 3, segmentos=6, mat_idx=MAT_OBJETO,
    )
    # Onda amplia en S trazada en el plano frontal XZ, continua desde el nudo en la mano.
    pts_cinta = [
        o,
        punta,
        punta + Vector((-0.20, -0.02, -0.08)),
        punta + Vector((-0.34, 0.02, -0.28)),
        punta + Vector((-0.16, 0.04, -0.48)),
        punta + Vector((-0.34, 0.06, -0.68)),
    ]
    c.anadir_tubo(
        pts_cinta,
        [(0.028, 0.014), (0.044, 0.014), (0.074, 0.014), (0.088, 0.014), (0.076, 0.012), (0.034, 0.008)],
        [po] * len(pts_cinta), segmentos=6, mat_idx=MAT_OBJETO, referencia=Vector((0.0, -1.0, 0.0)),
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m5(arm, malla, "FiestaCalle")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
