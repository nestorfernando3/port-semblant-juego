"""Genera los 21 modelos FBX del Mundo 3 (El Pasaje) en Assets/PortSemblant/Modelos/Mundo3/.

Ejecución desde la raíz del repositorio:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/mundo3/generar_todo.py
"""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import arquitectura_pasaje  # noqa: E402
import clave_estudio  # noqa: E402
import desarrollo_cafe  # noqa: E402
import umbral_escaparate  # noqa: E402
import vestido_y_dibujos  # noqa: E402


def main():
    clave_estudio.ejecutar()
    umbral_escaparate.ejecutar()
    desarrollo_cafe.ejecutar()
    arquitectura_pasaje.ejecutar()
    vestido_y_dibujos.ejecutar()
    print("[Mundo 3] Los 21 modelos FBX de El Pasaje generados correctamente.")


if __name__ == "__main__":
    main()
