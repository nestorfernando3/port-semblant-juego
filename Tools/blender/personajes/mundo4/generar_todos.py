"""Genera y exporta los 17 personajes del Mundo 4 en Assets/PortSemblant/Personajes/Mundo4/."""

import os
import sys

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from siluetas import ELENCO_M4


def main():
    for id_p, nombre, _, mod, _ in ELENCO_M4:
        mod.construir(exportar=True)
    print(f"[Port-Semblant] Exportados los {len(ELENCO_M4)} personajes del Mundo 4.")


if __name__ == "__main__":
    main()
