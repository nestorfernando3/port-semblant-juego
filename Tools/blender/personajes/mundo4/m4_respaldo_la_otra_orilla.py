"""
Respaldo de La Otra Orilla (RespaldoLaOtraOrilla.fbx, idPersona: respaldo-la-otra-orilla).
Mundo 4 · Signo clave (respaldo del nombre popular La Otra Orilla).
Dibujos: Staring at the woods (masa de espalda reconocible) y Muerte y mano (mano viva al hablar).
Estatura ~1,56 m: mujer mayor baja y ancha de caderas, falda-pantalón amplia moderna,
cárdigan corto abierto, trenza gruesa única sobre el hombro izquierdo y cesta plana ancha en la cadera.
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
    "z_columna": 0.88,
    "z_pecho": 1.05,
    "z_hombro": 1.21,
    "z_cuello": 1.27,
    "z_cabeza": 1.36,
    "z_coronilla": 1.56,
    "ancho_cadera": 0.165,
    "z_rodilla": 0.40,
    "z_tobillo": 0.09,
    "ancho_hombro": 0.235,
    "largo_brazo": 0.26,
    "largo_antebrazo": 0.24,
    "largo_mano": 0.15,
    "con_objeto_i": True,
    "con_pelo": True,
}


def construir(exportar=True):
    limpiar_escena()
    centro_cab = Vector((0.0, -0.03, 1.44))
    radios_cab = (0.102, 0.110, 0.114)
    arm, j = crear_armadura_m4("RespaldoLaOtraOrilla", MEDIDAS, centro_cab, radios_cab)
    c = ConstructorMalla("RespaldoLaOtraOrilla_Malla")

    # Falda-pantalón muy ancha moderna a media pantorrilla y zapatos recios.
    c.anadir_pierna_canonica(j, "D", 0.138, 0.145, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.10)
    c.anadir_pierna_canonica(j, "I", 0.138, 0.145, 0.056, MAT_SECUNDARIA, MAT_OSCURO, largo_pie=0.19, ancho_pie=0.068, altura_bota=0.10)

    # Cárdigan corto amplio abierto sobre blusa sencilla, volumen bajo y redondo en caderas.
    c.anadir_loft([
        {"centro": (0.00, 0.01, 0.62), "rx": 0.30, "ry": 0.24, "rot": (0.05, 0.10, 0.0), "pliegues": (5, 0.05, 0.5),
         "pesos": [("Cadera", 0.88), ("Columna", 0.12)]},
        {"centro": (0.00, 0.00, 0.86), "rx": 0.27, "ry": 0.21, "pesos": [("Cadera", 0.40), ("Columna", 0.60)]},
        {"centro": (0.00, -0.01, 1.08), "rx": 0.25, "ry": 0.19, "pesos": [("Columna", 0.35), ("Pecho", 0.65)]},
        {"centro": (0.00, -0.01, 1.22), "rx": 0.23, "ry": 0.16, "pesos": [("Pecho", 0.90), ("Cuello", 0.10)]},
        {"centro": (0.00, -0.01, 1.29), "rx": 0.14, "ry": 0.12, "pesos": [("Pecho", 0.60), ("Cuello", 0.40)]},
    ], segmentos=14, mat_idx=MAT_PRENDA, cerrar_abajo=False, ruido=0.007, semilla=404)

    # Cuello + cabeza + TRENZA GRUESA ÚNICA cayendo larga sobre el hombro izquierdo (+X) hasta el pecho.
    anadir_cuello_estandar(c, 1.25, 1.36, 0.056, 0.052)
    anadir_cabeza_estandar(c, centro_cab, radios_cab, estilo_rostro="arco", escala_rostro=1.02)
    c.anadir_ovoide(centro_cab + Vector((0.01, 0.03, 0.03)), (0.108, 0.118, 0.108), rot=(-0.12, 0.0, 0.0), pesos=[("Cabeza", 1.0)], seg_u=10, seg_v=7, mat_idx=MAT_OSCURO)
    # Trenza escultórica de cuentas/eslabones cayendo a un solo lado (perfil asimétrico muy claro).
    pts_trenza = [
        centro_cab + Vector((0.06, 0.09, -0.02)),
        Vector((0.14, 0.06, 1.28)),
        Vector((0.17, -0.06, 1.15)),
        Vector((0.15, -0.15, 1.00)),
        Vector((0.13, -0.17, 0.88)),
    ]
    rads_trenza = [0.048, 0.052, 0.048, 0.040, 0.022]
    pesos_tr = [
        [("Cabeza", 0.85), ("Pelo", 0.15)],
        [("Cabeza", 0.45), ("Pelo", 0.55)],
        [("Pelo", 0.70), ("Pecho", 0.30)],
        [("Pelo", 0.50), ("Pecho", 0.50)],
        [("Pelo", 0.40), ("Columna", 0.60)],
    ]
    c.anadir_tubo(pts_trenza, rads_trenza, pesos_tr, segmentos=8, mat_idx=MAT_OSCURO, ruido=0.008, semilla=44)

    # Brazos con manga tres cuartos suaves y manos grandes orgánicas.
    anadir_brazo_organico(c, j, "D", 0.070, 0.056, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.38, curva_mano=0.28)
    anadir_brazo_organico(c, j, "I", 0.070, 0.056, 0.038, MAT_PRENDA, MAT_CUERPO, MAT_CUERPO, manga_corta=True, escala_mano=1.32, curva_mano=0.70)

    # Objeto.I: CESTA ANCHA Y BAJA CON GRAN ASA ARQUEADA HUECA (agujero de aire clarísimo a 15 m, nunca masa amorfa!).
    po = [("Objeto.I", 1.0)]
    o = j["dedos_i"] + Vector((0.06, -0.02, -0.22))
    # Gran arco de asa fina uniendo la mano al borde ancho de la cesta (espacio negativo central!).
    c.anadir_tubo(
        [
            o + Vector((-0.18, 0.0, 0.04)),
            o + Vector((-0.14, 0.0, 0.18)),
            j["dedos_i"] + Vector((0.02, -0.01, -0.01)),
            o + Vector((0.18, 0.0, 0.18)),
            o + Vector((0.20, 0.0, 0.04)),
        ],
        [0.015, 0.015, 0.018, 0.015, 0.015], [po] * 5, segmentos=5, mat_idx=MAT_OSCURO,
    )
    # Cuenco horizontal ancho y plano debajo del asa.
    c.anadir_loft([
        {"centro": o + Vector((0.0, 0.0, -0.10)), "rx": 0.155, "ry": 0.125, "rot": (0.04, 0.06, 0.0), "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.01)), "rx": 0.235, "ry": 0.175, "rot": (0.04, 0.06, 0.0), "pesos": po},
        {"centro": o + Vector((0.0, 0.0, 0.05)), "rx": 0.248, "ry": 0.185, "rot": (0.04, 0.06, 0.0), "pesos": po},
    ], segmentos=12, mat_idx=MAT_OBJETO, cerrar_arriba=False, ruido=0.005, semilla=405)

    malla = c.finalizar()
    vincular_armadura(malla, arm)
    if exportar:
        exportar_personaje_m4(arm, malla, "RespaldoLaOtraOrilla")
    return arm, malla


if __name__ == "__main__":
    construir(exportar=True)
