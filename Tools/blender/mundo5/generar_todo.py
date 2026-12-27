"""Genera todos los modelos FBX propios del Mundo 5 (Barrio Viejo).

Uso:
    /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo5/generar_todo.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import arquitectura
import casa_postal
import fiesta_y_signos
import vida_barrio


def main():
    total = 0
    print("=== Mundo 5 · Barrio Viejo: generando 15 modelos FBX ===")
    # 1. Signo clave primero: la casa de la postal por fuera y por dentro.
    total += casa_postal.construir_casa_exterior()
    total += casa_postal.construir_casa_interior()

    # 2. Arquitectura curva de fachadas copiadas, arcos y mirador de salida.
    total += arquitectura.construir_fachada_copiada()
    total += arquitectura.construir_fachada_esquina_curva()
    total += arquitectura.construir_arco_callejon()
    total += arquitectura.construir_puerta_mirador_mar()

    # 3. Luces de fiesta y piezas de signos (umbral, carnaval, relectura, ambiente).
    total += fiesta_y_signos.construir_guirnalda_fiesta()
    total += fiesta_y_signos.construir_farol_noche()
    total += fiesta_y_signos.construir_caballete_postal()
    total += fiesta_y_signos.construir_tambor_carnaval()
    total += fiesta_y_signos.construir_perchero_mascaras()
    total += fiesta_y_signos.construir_macetero_noche()

    # 4. Vida del barrio: ropa tendida, tarima del carnaval y rincón de postales.
    total += vida_barrio.construir_tendedero_ropa()
    total += vida_barrio.construir_tarima_carnaval()
    total += vida_barrio.construir_puesto_postales()

    print(f"=== Mundo 5 completado: 15 FBX exportados ({total} triángulos totales) ===")


if __name__ == "__main__":
    main()
