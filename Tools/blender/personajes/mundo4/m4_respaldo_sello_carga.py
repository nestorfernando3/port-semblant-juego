"""
Respaldo de carga (RespaldoSelloCarga.fbx, idPersona: respaldo-sello-carga).
Mundo 4 · Relectura (respaldo del nombre de origen Caña y Sal).
Dibujos: Cuerpo y noche (espalda ancha poderosa, brazo tenso) y Muerte y mano (manos recias).
Estatura ~1,60 m: cargador bajo y macizo de espalda ancha, camiseta sin mangas con faja lumbar
ancha de carga, cinta fina en la frente y mazo grande de madera en T para cajas de estiba.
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
    "z_cadera": 0.72,
    "z_columna": 0.90,
    "z_pecho": 1.10,
    "z_hombro": 1.27,
    "z_cuello": 1.33,
    "z_cabeza": 1.40,
    "z_coronilla": 1.60,
    "ancho_cadera": 0.162,
    "z_rodilla": 0.40,
    "z_tobillo": 0.10,
    "ancho_hombro": 0.305,
    "largo_brazo": 0.27,
    "largo_antebrazo": 0.25,
    "largo_mano": 0.16,
    "con_objeto_d": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.04, 1.49))
    radios_cab = (0.102, 0.110, 0.108)
    arm, j = crear_armadura_m4("RespaldoSelloCarga", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoSelloCarga_Malla")

    # Piernas cortas anchas en pantalón recio arremangado y botas de carga.
    c.anadir_pierna_canonica(j, "D", 0.118, 0.102, 0.082, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.078, altura_bota=0.16)
    c.anadir_pierna_canonica(j, "I", 0.118, 0.102, 0.082, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.21, ancho_pie=0.078, altura_bota=0.16)

    # Torso triangular invertido muy ancho arriba con camiseta de tirantes gruesos (brazos desnudos teñidos por paleta!).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.68), "rx": 0.23, "ry": 0.18, "pesos": [("Cadera", 0.90), ("Columna", 0.10)]},
        {"centro": (0.0, 0.00, 0.92), "rx": 0.24, "ry": 0.19, "pesos": [("Columna", 0.72), ("Pecho", 0.28)]},
        {"centro": (0.0, -0.01, 1.15), "rx": 0.32, "ry": 0.22, "pesos": [("Columna", 0.20), ("Pecho", 0.80)]},
        {"centro": (0.0, -0.01, 1.28), "rx": 0.30, "ry": 0.19, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.0, -0.01, 1.35), "rx": 0.15, "ry": 0.13, "pesos": [("Pecho", 0.55), ("Cuello", 0.45)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.006, semilla=413)

    # Faja lumbar ancha de estibador ciñendo la cintura (corte claro de volumen en silueta).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.74), "rx": 0.258, "ry": 0.208, "pesos": [("Cadera", 0.75), ("Columna", 0.25)]},
        {"centro": (0.0, 0.00, 0.92), "rx": 0.262, "ry": 0.210, "pesos": [("Columna", 0.80), ("Cadera", 0.20)]},
    ], segmentos=12, mat_idx=MAT_OSCURO)

    # Cuello ancho corto + cabeza despejada con cinta deportiva/obrera fina en la frente (nunca pañuelo folclórico).
    anadir_cuello_estandar(c, 1.31, 1.40, 0.074, 0.066)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="ancho", escala_rostro=1.08)
    # Cinta de sudor estrecha con pequeño nudo atrás.
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, 0.0, 0.042)), "rx": 0.107, "ry": 0.116, "rot": (-0.08, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.0, 0.068)), "rx": 0.106, "ry": 0.115, "rot": (-0.08, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=12, mat_idx=MAT_OBJETO)
    c.anadir_tubo([centro_cab + Vector((0.0, 0.11, 0.05)), centro_cab + Vector((0.05, 0.18, 0.01))], [0.016, 0.012], [[("Cabeza", 1.0)]] * 2, segmentos=5, mat_idx=MAT_OBJETO)

    # Brazos musculosos descubiertos con hombros orgánicos suaves y manos grandes.
    anadir_brazo_organico(c, j, "D", 0.082, 0.066, 0.048, MAT_CUERPO, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.42, curva_mano=0.80, puño_ancho=0.92)
    anadir_brazo_organico(c, j, "I", 0.082, 0.066, 0.048, MAT_CUERPO, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.40, curva_mano=0.45, puño_ancho=0.92)

    # Objeto.D: MAZO GRANDE DE MADERA DE ESTIBADOR EN T (atravesando la palma derecha sin huelgo).
    po = [("Objeto.D", 1.0)]
    o = j["agarre_d"]
    eje = Vector((-0.34, -0.20, 0.92)).normalized()
    p_base = o - eje * 0.22
    p_top = o + eje * 0.42
    c.anadir_tubo([p_base, o, p_top], [0.022, 0.025, 0.024], [po] * 3, segmentos=7, mat_idx=MAT_OSCURO)
    # Cabeza cilíndrica-octogonal ancha de mazo de madera perpendicular al mango (forma en T maciza).
    dir_t = Vector((0.88, -0.34, 0.32)).normalized()
    c.anadir_tubo(
        [p_top - dir_t * 0.16, p_top - dir_t * 0.08, p_top + dir_t * 0.08, p_top + dir_t * 0.16],
        [0.062, 0.072, 0.072, 0.062], [po] * 4, segmentos=8, mat_idx=MAT_OBJETO,
    )

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoSelloCarga")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
