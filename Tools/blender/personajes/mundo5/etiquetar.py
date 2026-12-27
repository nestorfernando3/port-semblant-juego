"""Rotula en español (sin flechas) las láminas de siluetas y color del Mundo 5."""

import os
import sys
from PIL import Image, ImageDraw, ImageFont

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
CAPTURAS = os.path.join(RAIZ, "Capturas")

NOMBRES_M5 = [
    ("1. Quienes habitan", "1,76 m · Clave"),
    ("2. Fiesta calle", "2,02 m · Clave · ApoyoMascara"),
    ("3. Vecino balcón", "1,62 m · Clave"),
    ("4. Músico tambor", "1,54 m · Clave · ApoyoMascara"),
    ("5. Tamborero", "1,58 m · Carnaval · ApoyoMascara"),
    ("6. Vecino tarima", "1,94 m · Carnaval · ApoyoMascara"),
    ("7. Comparsa perchero", "1,49 m · Carnaval · ApoyoMascara"),
    ("8. Vecina fachada", "1,84 m · Umbral"),
    ("9. Vendedora postal", "1,70 m · Relectura"),
    ("10. Ya vivía aquí", "1,66 m · Ambiente"),
]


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


def rotular_siluetas(ruta_origen, ruta_destino):
    im = Image.open(ruta_origen).convert("RGB")
    draw = ImageDraw.Draw(im)
    res_x, res_y = im.size
    f_tit = cargar_fuente(34)
    f_sec = cargar_fuente(22)
    f_nom = cargar_fuente(18)
    f_sub = cargar_fuente(13)
    tinta = (26, 24, 22)
    suave = (102, 95, 86)
    linea = (196, 189, 178)

    ortho_w = 21.4
    cam_z = 4.60
    alto_m = ortho_w * res_y / res_x

    def a_px(wx, wz):
        return int((wx + ortho_w * 0.5) / ortho_w * res_x), int((cam_z + alto_m * 0.5 - wz) / alto_m * res_y)

    draw.text((48, 20), "PORT-SEMBLANT · MUNDO 5 (BARRIO VIEJO) · SILUETAS DE LOS 10 HABITANTES", fill=tinta, font=f_tit)

    _, py1 = a_px(0.0, 6.05)
    draw.line([(48, py1), (res_x - 48, py1)], fill=linea, width=2)
    draw.text((52, py1 - 295), "Pose copiada del cartel del mundo 5 (Fachada)", fill=suave, font=f_sec)

    _, py2 = a_px(0.0, 3.00)
    draw.line([(48, py2), (res_x - 48, py2)], fill=linea, width=2)
    # Colocado a la derecha en la banda despejada sobre 7 a 10 para no cruzar la cinta alzada de 2.
    draw.text((1780, py2 - 315), "Gesto propio (ApoyoMascara libre en carnaval)", fill=suave, font=f_sec)

    paso = 2.02
    x0 = -paso * 4.5
    for i in range(10):
        cx, py = a_px(x0 + i * paso, 3.00)
        draw.text((cx - 96, py + 12), NOMBRES_M5[i][0], fill=tinta, font=f_nom)
        draw.text((cx - 96, py + 35), NOMBRES_M5[i][1], fill=suave, font=f_sub)

    _, py_p = a_px(0.0, 0.72)
    draw.line([(48, py_p), (1460, py_p)], fill=linea, width=2)
    draw.text((56, py_p + 12), "Perfiles y espaldas (1 y 8 de espaldas, resto de perfil)", fill=suave, font=f_sec)

    _, py_15 = a_px(0.0, 0.88)
    draw.line([(1540, py_15), (res_x - 48, py_15)], fill=linea, width=2)
    draw.text((1555, py_15 + 12), "Lectura a quince metros (escala reducida)", fill=suave, font=f_sec)

    im.save(ruta_destino)
    print(f"[Port-Semblant] Rotulada {ruta_destino}")


def rotular_lamina(ruta_origen, ruta_destino):
    src = Image.open(ruta_origen).convert("RGB")
    res_x, src_y = src.size
    margen_sup = 84
    res_y = src_y + margen_sup
    im = Image.new("RGB", (res_x, res_y), (40, 44, 54))
    im.paste(src, (0, margen_sup))
    draw = ImageDraw.Draw(im)
    f_tit = cargar_fuente(34)
    f_sec = cargar_fuente(22)
    f_nom = cargar_fuente(18)
    tinta = (238, 232, 220)
    suave = (182, 186, 198)
    linea = (84, 90, 108)

    ortho_w = 21.4
    cam_z = 4.55
    alto_m = ortho_w * src_y / res_x

    def a_px(wx, wz):
        return int((wx + ortho_w * 0.5) / ortho_w * res_x), margen_sup + int((cam_z + alto_m * 0.5 - wz) / alto_m * src_y)

    draw.text((48, 16), "PORT-SEMBLANT · MUNDO 5 (BARRIO VIEJO) · GRISALLA EMPASTE Y ÓLEO NOCTURNO", fill=tinta, font=f_tit)
    draw.text((48, 56), "Grisalla de empaste · Pose copiada del cartel del mundo 5 (Fachada)", fill=suave, font=f_sec)

    _, py1 = a_px(0.0, 6.45)
    draw.line([(48, py1), (res_x - 48, py1)], fill=linea, width=2)

    _, py2 = a_px(0.0, 3.45)
    draw.line([(48, py2), (res_x - 48, py2)], fill=linea, width=2)
    draw.text((1780, py2 - 315), "Óleo nocturno (paleta principal) · Gesto propio", fill=suave, font=f_sec)

    _, py3 = a_px(0.0, 0.55)
    draw.line([(48, py3), (res_x - 48, py3)], fill=linea, width=2)
    draw.text((1680, py3 - 295), "Óleo nocturno · Vista de espaldas / tres cuartos", fill=suave, font=f_sec)

    paso = 2.02
    x0 = -paso * 4.5
    for i in range(10):
        cx, py = a_px(x0 + i * paso, 3.45)
        draw.text((cx - 94, py + 12), NOMBRES_M5[i][0], fill=tinta, font=f_nom)

    im.save(ruta_destino)
    print(f"[Port-Semblant] Rotulada {ruta_destino}")


if __name__ == "__main__":
    modo = sys.argv[1] if len(sys.argv) > 1 else "siluetas"
    if modo == "siluetas":
        src = sys.argv[2] if len(sys.argv) > 2 else os.path.join(CAPTURAS, "personajes-mundo5-siluetas.png")
        dst = sys.argv[3] if len(sys.argv) > 3 else os.path.join(CAPTURAS, "personajes-mundo5-siluetas.png")
        rotular_siluetas(src, dst)
    elif modo == "lamina":
        src = sys.argv[2] if len(sys.argv) > 2 else os.path.join(CAPTURAS, "personajes-mundo5-lamina.png")
        dst = sys.argv[3] if len(sys.argv) > 3 else os.path.join(CAPTURAS, "personajes-mundo5-lamina.png")
        rotular_lamina(src, dst)
