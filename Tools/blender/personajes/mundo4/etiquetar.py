"""Rotula en español (sin flechas) las láminas de siluetas y color del Mundo 4."""

import os
import sys
from PIL import Image, ImageDraw, ImageFont

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
CAPTURAS = os.path.join(RAIZ, "Capturas")

NOMBRES_M4 = [
    ("1. Cuida biblioteca", "1,96 m · Clave"),
    ("2. Canta en plaza", "1,66 m · Clave"),
    ("3. Resp. Port-Semblant", "1,84 m · Clave"),
    ("4. Resp. Otra Orilla", "1,56 m · Clave"),
    ("5. Mantiene grúa", "1,74 m · Grúa"),
    ("6. Trabajador grúa A", "1,92 m · Grúa"),
    ("7. Trabajador grúa B", "1,54 m · Grúa"),
    ("8. Usa el banco", "1,48 m · Umbral"),
    ("9. Resp. placa banco", "1,78 m · Umbral"),
    ("10. Resp. Mirador", "1,88 m · Umbral"),
    ("11. Anota la caja", "1,62 m · Relectura"),
    ("12. Resp. aduana", "1,90 m · Relectura"),
    ("13. Resp. carga", "1,60 m · Relectura"),
    ("14. Mural manda A", "1,70 m · Ambiente"),
    ("15. Mural manda B", "1,98 m · Ambiente"),
    ("16. Lector pórtico", "1,64 m · Ambiente"),
    ("17. Vecino quiosco", "1,82 m · Ambiente"),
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
    src = Image.open(ruta_origen).convert("RGB")
    res_x, src_y = src.size
    margen_sup = 88
    res_y = src_y + margen_sup
    im = Image.new("RGB", (res_x, res_y), (240, 235, 222))
    im.paste(src, (0, margen_sup))
    draw = ImageDraw.Draw(im)
    f_tit = cargar_fuente(34)
    f_sec = cargar_fuente(22)
    f_nom = cargar_fuente(19)
    f_sub = cargar_fuente(15)
    tinta = (26, 24, 22)
    suave = (102, 95, 86)
    linea = (196, 189, 178)

    ortho_w = 18.6
    cam_z = 5.65
    alto_m = ortho_w * src_y / res_x

    def a_px(wx, wz):
        return int((wx + ortho_w * 0.5) / ortho_w * res_x), margen_sup + int((cam_z + alto_m * 0.5 - wz) / alto_m * src_y)

    draw.text((48, 18), "PORT-SEMBLANT · MUNDO 4 (CIUDAD ALTA) · SILUETAS DE LOS 17 HABITANTES", fill=tinta, font=f_tit)
    draw.text((48, 60), "1 a 9 · Pose copiada del cartel del mundo 4 (Estatua)", fill=suave, font=f_sec)

    for z_suelo, etiqueta, dy_txt in (
        (9.80, None, 0),
        (7.05, "1 a 9 · Gesto propio de oficio", -355),
        (3.95, "10 a 17 · Pose copiada del cartel del mundo 4 (Estatua)", -355),
        (1.20, "10 a 17 · Gesto propio de oficio", -355),
        (-0.42, "Lectura a quince metros (los 17 cuerpos en gesto propio)", -145),
    ):
        _, py = a_px(0.0, z_suelo)
        draw.line([(48, py), (res_x - 48, py)], fill=linea, width=2)
        if etiqueta:
            draw.text((52, py + dy_txt), etiqueta, fill=suave, font=f_sec)

    paso_b1 = 1.92
    x0_b1 = -paso_b1 * 4.0
    for i in range(9):
        cx, py = a_px(x0_b1 + i * paso_b1, 7.05)
        draw.text((cx - 88, py + 12), NOMBRES_M4[i][0], fill=tinta, font=f_nom)
        draw.text((cx - 88, py + 36), NOMBRES_M4[i][1], fill=suave, font=f_sub)

    paso_b2 = 2.04
    x0_b2 = -paso_b2 * 3.5
    for k in range(8):
        idx = 9 + k
        cx, py = a_px(x0_b2 + k * paso_b2, 1.20)
        draw.text((cx - 92, py + 12), NOMBRES_M4[idx][0], fill=tinta, font=f_nom)
        draw.text((cx - 92, py + 36), NOMBRES_M4[idx][1], fill=suave, font=f_sub)

    paso_15 = 1.00
    x0_15 = -paso_15 * 8.0
    for i in range(17):
        cx, py = a_px(x0_15 + i * paso_15, -0.42)
        draw.text((cx - 8, py + 8), str(i + 1), fill=suave, font=f_sub)

    im.save(ruta_destino)
    print(f"[Port-Semblant] Rotulada {ruta_destino}")


def rotular_lamina(ruta_origen, ruta_destino):
    src = Image.open(ruta_origen).convert("RGB")
    res_x, src_y = src.size
    margen_sup = 88
    res_y = src_y + margen_sup
    im = Image.new("RGB", (res_x, res_y), (234, 228, 217))
    im.paste(src, (0, margen_sup))
    draw = ImageDraw.Draw(im)
    f_tit = cargar_fuente(34)
    f_sec = cargar_fuente(22)
    f_nom = cargar_fuente(18)
    tinta = (26, 24, 22)
    suave = (92, 85, 76)
    linea = (190, 182, 170)

    ortho_w = 18.8
    cam_z = 5.65
    alto_m = ortho_w * src_y / res_x

    def a_px(wx, wz):
        return int((wx + ortho_w * 0.5) / ortho_w * res_x), margen_sup + int((cam_z + alto_m * 0.5 - wz) / alto_m * src_y)

    draw.text((48, 18), "PORT-SEMBLANT · MUNDO 4 (CIUDAD ALTA) · GRISALLA Y ACRÍLICO DENSO", fill=tinta, font=f_tit)
    draw.text((48, 60), "1 a 9 · Grisalla · Pose copiada del cartel (Estatua)", fill=suave, font=f_sec)

    for z_suelo, etiqueta in (
        (9.75, None),
        (6.95, "1 a 9 · Acrílico denso (paletas de zona) · Gesto propio"),
        (3.85, "10 a 17 · Grisalla · Pose copiada del cartel (Estatua)"),
        (1.05, "10 a 17 · Acrílico denso (paletas de zona) · Gesto propio"),
    ):
        _, py = a_px(0.0, z_suelo)
        draw.line([(48, py), (res_x - 48, py)], fill=linea, width=2)
        if etiqueta:
            draw.text((52, py - 355), etiqueta, fill=suave, font=f_sec)

    paso_b1 = 1.94
    x0_b1 = -paso_b1 * 4.0
    for i in range(9):
        cx, py = a_px(x0_b1 + i * paso_b1, 6.95)
        draw.text((cx - 88, py + 12), NOMBRES_M4[i][0], fill=tinta, font=f_nom)

    paso_b2 = 2.06
    x0_b2 = -paso_b2 * 3.5
    for k in range(8):
        idx = 9 + k
        cx, py = a_px(x0_b2 + k * paso_b2, 1.05)
        draw.text((cx - 92, py + 12), NOMBRES_M4[idx][0], fill=tinta, font=f_nom)

    im.save(ruta_destino)
    print(f"[Port-Semblant] Rotulada {ruta_destino}")


if __name__ == "__main__":
    modo = sys.argv[1] if len(sys.argv) > 1 else "siluetas"
    if modo == "siluetas":
        src = sys.argv[2] if len(sys.argv) > 2 else os.path.join(CAPTURAS, "personajes-mundo4-siluetas.png")
        dst = sys.argv[3] if len(sys.argv) > 3 else os.path.join(CAPTURAS, "personajes-mundo4-siluetas.png")
        rotular_siluetas(src, dst)
    elif modo == "lamina":
        src = sys.argv[2] if len(sys.argv) > 2 else os.path.join(CAPTURAS, "personajes-mundo4-lamina.png")
        dst = sys.argv[3] if len(sys.argv) > 3 else os.path.join(CAPTURAS, "personajes-mundo4-lamina.png")
        rotular_lamina(src, dst)
