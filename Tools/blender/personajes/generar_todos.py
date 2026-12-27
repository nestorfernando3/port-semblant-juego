"""Genera y exporta los seis personajes en FBX dentro de Assets/PortSemblant/Personajes/."""

import os
import sys

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

import quien_seca
import quien_trae_vivo
import quien_frie
import quien_vende_hielo
import transeunte_paraguas
import transeunte_mochila


def main():
    modulos = [
        quien_seca,
        quien_trae_vivo,
        quien_frie,
        quien_vende_hielo,
        transeunte_paraguas,
        transeunte_mochila,
    ]
    for mod in modulos:
        mod.construir()
    print("[Port-Semblant] Los seis personajes se han exportado correctamente.")


if __name__ == "__main__":
    main()
