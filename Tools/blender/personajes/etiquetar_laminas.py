"""Añade encabezados sobrios en español (sin flechas) a las láminas de revisión en Capturas/."""

import os
from PIL import Image, ImageDraw, ImageFont

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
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


def etiqueta(draw, x, y, texto, font, fondo=(245, 242, 236, 220), tinta=(26, 24, 22)):
    bbox = draw.textbbox((x, y), texto, font=font)
    pad = 8
    draw.rectangle([bbox[0] - pad, bbox[1] - pad + 2, bbox[2] + pad, bbox[3] + pad - 1], fill=fondo)
    draw.text((x, y), texto, fill=tinta, font=font)


def etiquetar_siluetas():
    ruta = os.path.join(CAPTURAS, "personajes-siluetas.png")
    if not os.path.exists(ruta):
        return
    im = Image.open(ruta).convert("RGBA")
    draw = ImageDraw.Draw(im)
    f_tit = cargar_fuente(28)
    f_et = cargar_fuente(20)
    f_sub = cargar_fuente(17)

    ink = (26, 24, 22)
    suave = (105, 98, 90)
    draw.text((52, 26), "PORT-SEMBLANT · SILUETAS DE LOS SIETE CUERPOS", fill=ink, font=f_tit)

    # Mapeo ortográfico de siluetas.py: ortho_scale=16.4, res=2400x1280, cam_z=1.58.
    alto_m = 16.4 * 1280.0 / 2400.0
    def a_px(wx, wz):
        return int((wx + 8.2) / 16.4 * 2400.0), int((1.58 + alto_m * 0.5 - wz) / alto_m * 1280.0)

    y_suelo = a_px(0, 1.35)[1]
    draw.line([(52, y_suelo), (2348, y_suelo)], fill=(195, 188, 176), width=2)

    nombres = [
        ("1. Seca el pescado", "2,00 m · Is it gone"),
        ("2. Lo trae vivo", "1,58 m · Baile"),
        ("3. Lo fríe", "1,76 m · Staring"),
        ("4. Vende hielo", "1,90 m · Mano"),
        ("5. Paso: paraguas", "1,84 m · Luna"),
        ("6. Paso: mochila", "1,50 m · Baile"),
        ("7. La Figura", "1,94 m · Aguada"),
    ]
    paso_x = 2.22
    x0 = -paso_x * 3.0
    for idx, (t1, t2) in enumerate(nombres):
        cx, _ = a_px(x0 + idx * paso_x, 1.35)
        draw.text((cx - 88, y_suelo + 14), t1, fill=ink, font=f_et)
        draw.text((cx - 88, y_suelo + 40), t2, fill=suave, font=f_sub)

    y_p = a_px(0, -0.68)[1]
    draw.line([(52, y_p), (1380, y_p)], fill=(205, 198, 186), width=2)
    draw.text((70, y_p + 16), "Perfil y espalda (3 de espaldas, 6 de perfil)", fill=suave, font=f_sub)

    y_15 = a_px(0, -0.52)[1]
    draw.line([(1460, y_15), (2348, y_15)], fill=(205, 198, 186), width=2)
    draw.text((1510, y_15 + 16), "Lectura a quince metros (escala reducida)", fill=suave, font=f_sub)

    im.convert("RGB").save(ruta)
    print("[Port-Semblant] Etiquetada", ruta)


def etiquetar_lamina():
    ruta = os.path.join(CAPTURAS, "personajes-lamina.png")
    if not os.path.exists(ruta):
        return
    im = Image.open(ruta).convert("RGBA")
    draw = ImageDraw.Draw(im)
    f = cargar_fuente(22)
    w, h = im.size
    mx, my = w // 2 + 4, h // 2 + 4

    etiqueta(draw, 22, 18, "Grisalla · Pose cooptada (cuatro vendedores idénticos y dos de paso)", f)
    etiqueta(draw, mx + 22, 18, "Grisalla · Gesto propio (peso, pausas y oficio)", f)
    etiqueta(draw, 22, my + 18, "Color · Paleta 1 (quien seca el pescado) · Gesto propio", f)
    etiqueta(draw, mx + 22, my + 18, "Color · Paleta 2 (quien trae el pescado) · Gesto propio", f)

    im.convert("RGB").save(ruta)
    print("[Port-Semblant] Etiquetada", ruta)


def etiquetar_figura():
    ruta = os.path.join(CAPTURAS, "personajes-figura.png")
    if not os.path.exists(ruta):
        return
    im = Image.open(ruta).convert("RGBA")
    draw = ImageDraw.Draw(im)
    f = cargar_fuente(20)
    w, h = im.size
    cw = (w - 18) // 4 + 6
    ch = (h - 6) // 2 + 6

    arriba = ["Definición 0 (aguada)", "Definición 0,5", "Definición 1 (círculo abierto)", "Espalda y giro del velo"]
    abajo = ["Postura: quieta", "Postura: caminar", "Postura: señalar", "Postura: soltar"]
    for i, txt in enumerate(arriba):
        etiqueta(draw, i * cw + 16, 14, txt, f)
    for i, txt in enumerate(abajo):
        etiqueta(draw, i * cw + 16, ch + 14, txt, f)

    im.convert("RGB").save(ruta)
    print("[Port-Semblant] Etiquetada", ruta)


if __name__ == "__main__":
    etiquetar_siluetas()
    etiquetar_lamina()
    etiquetar_figura()
