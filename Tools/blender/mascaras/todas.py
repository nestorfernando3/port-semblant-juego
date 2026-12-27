"""Ejecuta los seis scripts de máscaras y exporta todos los FBX a Assets/PortSemblant/Mascaras/."""

import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import importlib

MODULOS = [
    "01_dirigible",
    "02_paraguas",
    "03_flor_laton",
    "04_arco_mano",
    "05_vela_coral",
    "06_gancho",
]


def ejecutar():
    resumen = []
    for nombre in MODULOS:
        mod = importlib.import_module(nombre)
        ruta, tris, tam = mod.construir()
        resumen.append((nombre, os.path.basename(ruta), tris, tam.x, tam.z, tam.y))

    print("\nResumen de máscaras exportadas:")
    for _, archivo, tris, w, h, d in resumen:
        print(f"  {archivo:28s} | {tris:4d} tris | {w:.3f} x {h:.3f} x {d:.3f} m")


if __name__ == "__main__":
    ejecutar()
