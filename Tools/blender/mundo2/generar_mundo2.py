"""Genera de una sola pasada los 19 modelos FBX del Mundo 2 (Almacenes del muelle).

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo2/generar_mundo2.py
"""

import os
import sys

CARPETA = os.path.dirname(os.path.abspath(__file__))
if CARPETA not in sys.path:
    sys.path.insert(0, CARPETA)

import clave_cafe  # noqa: E402
import umbral_huellas  # noqa: E402
import cajas_y_frio  # noqa: E402
import arquitectura  # noqa: E402
import rastros  # noqa: E402
import fachadas_y_pasaje  # noqa: E402


def main():
    print("=== Generando los 19 modelos FBX del Mundo 2 (Almacenes del muelle) ===")
    clave_cafe.main()
    umbral_huellas.main()
    cajas_y_frio.main()
    arquitectura.main()
    rastros.main()
    fachadas_y_pasaje.main()
    print("=== Los 19 modelos del Mundo 2 fueron exportados correctamente ===")


if __name__ == "__main__":
    main()
