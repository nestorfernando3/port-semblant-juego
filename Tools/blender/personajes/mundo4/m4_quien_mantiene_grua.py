"""
Quien mantiene la grúa (QuienMantieneGrua.fbx, idPersona: quien-mantiene-grua).
Mundo 4 · Desarrollo (la grúa Grue N° 407 / La Garúa).
Dibujos: Cuerpo y noche (brazo en arco de fuerza) y Muerte y mano (mano firme con herramienta).
Estatura ~1,74 m: mecánica portuaria, peto/overol de lona con un tirante suelto caído,
coleta alta tirante atrás, gafas de taller subidas en la frente y llave inglesa grande de hierro.
"""

import os
import sys
from mathutils import Vector

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m4 import (
    ConstructorMalla, limpiar_escena, crear_armadura_m4, vincular_armadura,
    exportar_personaje_m4, anadir_cuello_estandar, anadir_cabeza_estandar,
    anadir_brazo_organico,
    MAT_PRENDA, MAT_SECUNDARIA, MAT_CUERPO, MAT_OSCURO, MAT_TINTA, MAT_OBJETO,
)

MEDIDAS = {
    "z_cadera": 0.85,
    "z_columna": 1.04,
    "z_pecho": 1.24,
    "z_hombro": 1.40,
    "z_cuello": 1.46,
    "z_cabeza": 1.54,
    "z_coronilla": 1.74,
    "ancho_cadera": 0.142,
    "z_rodilla": 0.45,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.245,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.16,
    "con_objeto_d": True,
    "con_pelo": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.63))
    radios_cab = (0.096, 0.110, 0.116)
    arm, j = crear_armadura_m4("QuienMantieneGrua", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("QuienMantieneGrua_Malla")

    # Piernas de overol de lona gruesa con botas pesadas de puntera reforzada.
    c.anadir_pierna_canonica(j, "D", 0.106, 0.092, 0.076, MAT_PRENDA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.072, altura_bota=0.18)
    c.anadir_pierna_canonica(j, "I", 0.106, 0.092, 0.076, MAT_PRENDA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.072, altura_bota=0.18)

    # Camiseta interior ajustada de taller (MAT_SECUNDARIA) + cuerpo del peto asimétrico (un tirante abrochado y otro caído).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.82), "rx": 0.23, "ry": 0.18, "pesos": [("Cadera", 0.85), ("Columna", 0.15)]},
        {"centro": (0.0, 0.00, 1.06), "rx": 0.21, "ry": 0.165, "pesos": [("Columna", 0.65), ("Pecho", 0.35)]},
        {"centro": (0.0, -0.01, 1.32), "rx": 0.24, "ry": 0.168, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.44), "rx": 0.17, "ry": 0.13, "pesos": [("Pecho", 0.70), ("Cuello", 0.30)]},
    ], segmentos=12, mat_idx=MAT_SECUNDARIA, cerrar_abajo=False)

    # Parte superior del peto/overol con bolsillo de pecho inclinado (solo sujeto por hombro derecho -X).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.78), "rx": 0.245, "ry": 0.192, "pesos": [("Cadera", 0.90), ("Columna", 0.10)]},
        {"centro": (-0.02, -0.01, 1.04), "rx": 0.228, "ry": 0.178, "rot": (0.0, 0.14, 0.0), "pesos": [("Columna", 0.75), ("Pecho", 0.25)]},
        {"centro": (-0.05, -0.03, 1.24), "rx": 0.165, "ry": 0.155, "rot": (0.0, 0.28, 0.0), "pesos": [("Pecho", 1.0)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.005, semilla=405)
    # Tirante derecho puesto sobre el hombro (-X).
    c.anadir_tubo([(-0.12, -0.15, 1.22), (-0.13, -0.04, 1.44), (-0.12, 0.15, 1.18)], [0.024, 0.026, 0.024], [[("Pecho", 1.0)]] * 3, segmentos=5, mat_idx=MAT_PRENDA, aplastamiento=0.45)
    # Tirante izquierdo SUELTO colgando en lazo amplio lateral en la cadera (+X) — detalle asimétrico claro de taller.
    c.anadir_tubo([(0.20, 0.08, 0.92), (0.35, 0.02, 0.76), (0.31, -0.06, 0.56), (0.19, -0.14, 0.78)], [0.026] * 4, [[("Cadera", 1.0)]] * 4, segmentos=5, mat_idx=MAT_PRENDA, aplastamiento=0.45)

    # Cuello + cabeza + COLETA ALTA TIRANTE proyectada atrás-arriba + gafas protectoras en la frente.
    anadir_cuello_estandar(c, 1.42, 1.54, 0.054, 0.050)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.02)
    c.anadir_ovoide(centro_cab + Vector((0.0, 0.02, 0.03)), (0.100, 0.114, 0.104), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    # Coleta alta en arco libre hacia atrás (+Y) bien recortada en perfil y 3/4.
    c.anadir_tubo(
        [
            centro_cab + Vector((0.0, 0.10, 0.08)),
            centro_cab + Vector((0.02, 0.20, 0.12)),
            centro_cab + Vector((0.04, 0.28, 0.02)),
            centro_cab + Vector((0.05, 0.30, -0.14)),
        ],
        [0.036, 0.052, 0.044, 0.018],
        [[("Cabeza", 1.0)], [("Cabeza", 0.55), ("Pelo", 0.45)], [("Pelo", 1.0)], [("Pelo", 1.0)]],
        segmentos=8, mat_idx=MAT_OSCURO,
    )
    # Gafas de taller subidas sobre la frente (dos copas metálicas + cinta).
    for sx in (-0.042, 0.042):
        c.anadir_ovoide(centro_cab + Vector((sx, -0.095, 0.085)), (0.032, 0.024, 0.028), pesos=[("Cabeza", 1.0)], seg_u=8, seg_v=5, mat_idx=MAT_OBJETO)

    # Brazos con manga corta suave y manos grandes orgánicas de mecánica.
    anadir_brazo_organico(c, j, "D", 0.070, 0.056, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.36, curva_mano=0.76)
    anadir_brazo_organico(c, j, "I", 0.070, 0.056, 0.038, MAT_SECUNDARIA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.34, curva_mano=0.38)

    # Objeto.D: GRAN LLAVE INGLESA / DE BOCA ABIERTA EN C sujeta directo por la palma.
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    eje = Vector((-0.55, -0.68, 0.48)).normalized()
    lat = Vector((0.68, -0.55, 0.0)).normalized()
    p0 = o - eje * 0.14
    p1 = o + eje * 0.40
    c.anadir_tubo([p0, o, p1], [(0.022, 0.012), (0.023, 0.012), (0.024, 0.012)], [po] * 3, segmentos=6, mat_idx=MAT_OBJETO, referencia=lat)
    # Quijada abierta en C grande en el extremo (espacio negativo inconfundible de llave!).
    c.anadir_tubo(
        [p1, p1 + eje * 0.05 + lat * 0.085, p1 + eje * 0.15 + lat * 0.075],
        [(0.020, 0.014), (0.022, 0.014), (0.016, 0.012)], [po] * 3, segmentos=5, mat_idx=MAT_OBJETO,
    )
    c.anadir_tubo(
        [p1, p1 + eje * 0.05 - lat * 0.085, p1 + eje * 0.15 - lat * 0.075],
        [(0.020, 0.014), (0.022, 0.014), (0.016, 0.012)], [po] * 3, segmentos=5, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "QuienMantieneGrua")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
