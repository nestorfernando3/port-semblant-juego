"""
Respaldo de la placa (RespaldoPlacaBanco.fbx, idPersona: respaldo-placa-banco).
Mundo 4 · Umbral (respaldo de la placa oficial Banc N° 12).
Dibujos: City Lights (silueta estrecha rectilínea) y Muerte y mano (gesto de anotar).
Estatura ~1,78 m: empleado técnico estrecho, chaqueta corta abotonada de cuello alto,
peinado geométrico en punta hacia atrás y portapapeles/tablilla rectangular en la mano izquierda.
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
    "z_cadera": 0.88,
    "z_columna": 1.07,
    "z_pecho": 1.26,
    "z_hombro": 1.43,
    "z_cuello": 1.49,
    "z_cabeza": 1.58,
    "z_coronilla": 1.78,
    "ancho_cadera": 0.114,
    "z_rodilla": 0.46,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.210,
    "largo_brazo": 0.29,
    "largo_antebrazo": 0.27,
    "largo_mano": 0.15,
    "con_objeto_i": True,
    "con_faldilla": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.67))
    radios_cab = (0.088, 0.106, 0.114)
    arm, j = crear_armadura_m4("RespaldoPlacaBanco", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoPlacaBanco_Malla")

    # Pantalón recto muy estrecho y zapatos sobrios.
    c.anadir_pierna_canonica(j, "D", 0.076, 0.064, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.056, altura_bota=0.11)
    c.anadir_pierna_canonica(j, "I", 0.076, 0.064, 0.052, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.20, ancho_pie=0.056, altura_bota=0.11)

    # Chaqueta técnica ceñida con faldón corto acampanado bajo cinturón y cuello alto rígido (muy distinta de #3!).
    c.anadir_loft([
        {"centro": (0.0, 0.00, 0.72), "rx": 0.255, "ry": 0.195, "rot": (0.03, 0.06, 0.0), "pesos": [("Faldilla", 0.65), ("Cadera", 0.35)]},
        {"centro": (0.0, 0.00, 0.96), "rx": 0.155, "ry": 0.130, "pesos": [("Cadera", 0.45), ("Columna", 0.55)]},
        {"centro": (0.0, -0.01, 1.24), "rx": 0.205, "ry": 0.145, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.0, -0.01, 1.42), "rx": 0.210, "ry": 0.138, "pesos": [("Pecho", 0.88), ("Cuello", 0.12)]},
        # Cuello alto alzado de topógrafo.
        {"centro": (0.0, -0.01, 1.56), "rx": 0.105, "ry": 0.098, "pesos": [("Pecho", 0.25), ("Cuello", 0.75)]},
    ], segmentos=12, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.003, semilla=409)
    # Cinturón técnico marcando la cintura estrecha sobre el faldón corto.
    c.anadir_loft([
        {"centro": (0.0, 0.0, 0.93), "rx": 0.172, "ry": 0.142, "pesos": [("Cadera", 0.6), ("Columna", 0.4)]},
        {"centro": (0.0, 0.0, 0.99), "rx": 0.172, "ry": 0.142, "pesos": [("Cadera", 0.4), ("Columna", 0.6)]},
    ], segmentos=12, mat_idx=MAT_OSCURO)

    # Cuello + cabeza fina + peinado anguloso barrido hacia atrás en cuña limpia.
    anadir_cuello_estandar(c, 1.48, 1.59, 0.048, 0.044)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="anguloso", escala_rostro=1.0)
    c.anadir_loft([
        {"centro": centro_cab + Vector((0.0, -0.03, 0.06)), "rx": 0.090, "ry": 0.105, "rot": (-0.20, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.06, 0.122)), "rx": 0.084, "ry": 0.122, "rot": (-0.30, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
        {"centro": centro_cab + Vector((0.0, 0.14, 0.135)), "rx": 0.042, "ry": 0.048, "rot": (-0.35, 0.0, 0.0), "pesos": [("Cabeza", 1.0)]},
    ], segmentos=10, mat_idx=MAT_OSCURO)

    # Brazos estrechos con hombros suaves y manos finas orgánicas.
    anadir_brazo_organico(c, j, "D", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.38)
    anadir_brazo_organico(c, j, "I", 0.056, 0.044, 0.032, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=False, escala_mano=1.24, curva_mano=0.68)

    # Objeto.I: GRAN PORTAPAPELES / TABLILLA RECTANGULAR (sujeto directamente en la palma izquierda).
    po = [("Objeto.I", 1.0)]
    o = j["agarre_i"] + Vector((0.03, -0.01, 0.02))
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.22)), "rx": 0.195, "ry": 0.024, "rot": (0.08, -0.10, 0.08), "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.24)), "rx": 0.195, "ry": 0.024, "rot": (0.08, -0.10, 0.08), "pesos": po},
    ], segmentos=4, mat_idx=MAT_OBJETO)
    # Gran pinza metálica sobresaliendo claramente arriba del borde recto.
    c.anadir_loft([
        {"centro": o + Vector((0.0, -0.015, 0.22)), "rx": 0.075, "ry": 0.032, "pesos": po},
        {"centro": o + Vector((0.0, -0.015, 0.30)), "rx": 0.052, "ry": 0.024, "pesos": po},
    ], segmentos=6, mat_idx=MAT_OSCURO)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoPlacaBanco")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
