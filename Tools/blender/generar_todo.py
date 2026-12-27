"""Regenera todos los FBX de los cinco grupos de modelos de Port-Semblant.

Uso desde la raíz del proyecto:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/generar_todo.py
"""

import os
import sys

CARPETA = os.path.dirname(os.path.abspath(__file__))
if CARPETA not in sys.path:
    sys.path.insert(0, CARPETA)

import puestos
import mercado
import muelle
import colinas
import pescados


def ejecutar():
    total = 0
    for nombre, modulo in (
        ("Puestos del mercado", puestos),
        ("Mercado de Hierro", mercado),
        ("Muelle", muelle),
        ("Colinas", colinas),
        ("Pescados", pescados),
    ):
        print(f"\n=== {nombre} ===")
        funcion = getattr(modulo, "generar", None) or getattr(modulo, "main")
        funcion()
        total += 1
    print(f"\n[Port-Semblant] Regeneración completa ({total} grupos).")


if __name__ == "__main__":
    ejecutar()
