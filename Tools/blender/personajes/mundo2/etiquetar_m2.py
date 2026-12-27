"""Añade títulos y rótulos sobrios en español (sin flechas) a las láminas del Mundo 2 en Capturas/."""

import os
import sys
from PIL import Image, ImageDraw, ImageFont

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
if DIR_M2 not in sys.path:
    sys.path.insert(0, DIR_M2)

from poses_m2 import CATALOGO_M2

RAIZ = os.path.abspath(os.path.join(DIR_M2, "..", "..", "..", ".."))
CAPTURAS = os.path.join(RAIZ, "Capturas")


def cargar_fuente(tam):
    for ruta in (
        "/System/Library/Fonts/Helvetica.ttc",
        "/System/Library/Fonts/Supplemental/Arial.ttf",
    ):
        if os.path.exists(ruta):
            try:
                return ImageFont.truetype(ruta, tam)
            except Exception:
                pass
    return ImageFont.load_default()


def rotulo_centrado(draw, cx, y, texto, font, color):
    bbox = draw.textbbox((0, 0), texto, font=font)
    w = bbox[2] - bbox[0]
    draw.text((cx - w // 2, y), texto, fill=color, font=font)


def etiquetar_siluetas():
    ruta = os.path.join(CAPTURAS, "personajes-mundo2-siluetas.png")
    if not os.path.exists(ruta):
        return
    im = Image.open(ruta).convert("RGBA")
    draw = ImageDraw.Draw(im)
    f_tit = cargar_fuente(30)
    f_sec = cargar_fuente(20)
    f_et = cargar_fuente(18)
    f_sub = cargar_fuente(15)

    ink = (26, 24, 22)
    suave = (100, 93, 85)
    linea = (196, 189, 178)

    # Mapeo ortográfico de mundo2/siluetas.py: ortho_scale=21.8, res=2800x1600, cam_z=1.92.
    res_x, res_y = im.size
    alto_m = 21.8 * res_y / res_x

    def a_px(wx, wz):
        px = int((wx + 10.9) / 21.8 * res_x)
        py = int((1.92 + alto_m * 0.5 - wz) / alto_m * res_y)
        return px, py

    draw.text((54, 26), "PORT-SEMBLANT · MUNDO 2 (ALMACENES DEL MUELLE) · SILUETAS DE LOS NUEVE HABITANTES", fill=ink, font=f_tit)

    # Línea de suelo de Fila 1 (Pose copiada)
    y_f1 = a_px(0, 3.35)[1]
    draw.line([(54, y_f1), (res_x - 54, y_f1)], fill=linea, width=2)
    draw.text((54, y_f1 - 268), "Pose copiada del cartel («Mercancía»)", fill=suave, font=f_sec)

    # Línea de suelo de Fila 2 (Gesto propio) + rótulos por personaje
    y_f2 = a_px(0, 0.55)[1]
    draw.line([(54, y_f2), (res_x - 54, y_f2)], fill=linea, width=2)
    draw.text((54, y_f2 - 282), "Gesto propio de oficio (tres cuartos)", fill=suave, font=f_sec)

    paso_x = 2.25
    x0 = -paso_x * 4.0
    for idx, ficha in enumerate(CATALOGO_M2):
        cx, _ = a_px(x0 + idx * paso_x, 0.55)
        rotulo_centrado(draw, cx, y_f2 + 12, ficha["etiqueta"], f_et, ink)
        rotulo_centrado(draw, cx, y_f2 + 36, ficha["sub"], f_sub, suave)

    # Fila 3: Perfil a 82° (izquierda) y lectura a 15 m (derecha)
    y_p = a_px(0, -1.65)[1]
    draw.line([(54, y_p), (1560, y_p)], fill=linea, width=2)
    draw.text((54, y_p + 14), "Perfil a 82° en gesto propio (mismo orden 1 a 9)", fill=suave, font=f_sub)

    y_15 = a_px(0, -1.45)[1]
    draw.line([(1650, y_15), (res_x - 54, y_15)], fill=linea, width=2)
    draw.text((1650, y_15 + 14), "Lectura a quince metros (escala reducida)", fill=suave, font=f_sub)

    im.convert("RGB").save(ruta)
    print("[Port-Semblant] Etiquetada", ruta)


def etiquetar_lamina():
    ruta = os.path.join(CAPTURAS, "personajes-mundo2-lamina.png")
    if not os.path.exists(ruta):
        return
    im = Image.open(ruta).convert("RGBA")
    draw = ImageDraw.Draw(im)
    f_tit = cargar_fuente(30)
    f_sec = cargar_fuente(21)
    f_et = cargar_fuente(18)
    f_sub = cargar_fuente(15)

    ink = (26, 24, 22)
    suave = (96, 89, 82)
    linea = (194, 187, 176)

    # Mapeo ortográfico de mundo2/lamina.py: ortho_scale=21.8, res=2800x1750, cam_z=1.80.
    res_x, res_y = im.size
    alto_m = 21.8 * res_y / res_x

    def a_px(wx, wz):
        px = int((wx + 10.9) / 21.8 * res_x)
        py = int((1.80 + alto_m * 0.5 - wz) / alto_m * res_y)
        return px, py

    draw.text((54, 26), "PORT-SEMBLANT · MUNDO 2 (ALMACENES DEL MUELLE) · LÁMINA DE LOS NUEVE HABITANTES", fill=ink, font=f_tit)

    y1 = a_px(0, 3.85)[1]
    y2 = a_px(0, 0.65)[1]
    y3 = a_px(0, -2.55)[1]

    draw.line([(54, y1), (res_x - 54, y1)], fill=linea, width=2)
    draw.text((54, y1 - 275), "1. Grisalla · Pose copiada del cartel («Mercancía»)", fill=suave, font=f_sec)

    draw.line([(54, y2), (res_x - 54, y2)], fill=linea, width=2)
    draw.text((54, y2 - 285), "2. Grisalla · Gesto propio (peso, utensilios y trazo facial único)", fill=suave, font=f_sec)

    draw.line([(54, y3), (res_x - 54, y3)], fill=linea, width=2)
    draw.text((54, y3 - 285), "3. Color pintado · Paletas reales del Mundo 2 (cuerpos teñidos por la zona, sin color de piel)", fill=suave, font=f_sec)

    paso_x = 2.25
    x0 = -paso_x * 4.0
    f_id = cargar_fuente(14)
    for idx, ficha in enumerate(CATALOGO_M2):
        cx, _ = a_px(x0 + idx * paso_x, -2.55)
        rotulo_centrado(draw, cx, y3 + 12, ficha["etiqueta"], f_et, ink)
        rotulo_centrado(draw, cx, y3 + 35, ficha["id"], f_id, suave)
        rotulo_centrado(draw, cx, y3 + 53, ficha["sub"], f_id, suave)

    im.convert("RGB").save(ruta)
    print("[Port-Semblant] Etiquetada", ruta)


if __name__ == "__main__":
    etiquetar_siluetas()
    etiquetar_lamina()
