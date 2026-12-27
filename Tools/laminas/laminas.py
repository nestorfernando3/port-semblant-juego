"""Dibuja las láminas impresas de Le Catalogue: litografías planas de tres tintas sobre papel crema.

Uso, desde la raíz del proyecto:  python3 Tools/laminas/laminas.py [nombre ...]
Escribe PNG en Assets/PortSemblant/Texturas/Laminas. Todo es dibujo por código, sin imágenes generadas.
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

RAIZ = Path(__file__).resolve().parents[2]
SALIDA = RAIZ / "Assets/PortSemblant/Texturas/Laminas"
FUENTE = RAIZ / "Assets/PortSemblant/Resources/Fuentes/Lato-Regular.ttf"
S = 3  # sobremuestreo

# Los mismos valores que PaletaImpresa.cs.
CARMIN, MOSTAZA, CREMA, NEGRO = "#A82B45", "#DEB052", "#EDE0C4", "#1C1A21"
LAMINAS = {}


def lamina(ancho, alto):
    def registrar(f):
        LAMINAS[f.__name__] = (ancho, alto, f)
        return f
    return registrar


def curva(puntos, cerrada=False, pasos=14):
    """Catmull-Rom por los puntos dados."""
    p = [np.array(q, float) for q in puntos]
    n = len(p)
    tramos = n if cerrada else n - 1
    out = []
    for i in range(tramos):
        a, b, c, d = ((p[(i + k) % n] for k in (-1, 0, 1, 2)) if cerrada else
                      (p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, n - 1)]))
        for t in np.linspace(0, 1, pasos, endpoint=False):
            out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    if not cerrada:
        out.append(tuple(p[-1]))
    return out


class Lienzo:
    def __init__(self, w, h, fondo=CREMA):
        self.w, self.h = w, h
        self.im = Image.new("RGB", (w * S, h * S), fondo)
        self.d = ImageDraw.Draw(self.im)

    def rect(self, x0, y0, x1, y1, c):
        self.d.rectangle([x0 * S, y0 * S, x1 * S - 1, y1 * S - 1], fill=c)

    def marco(self, m, g, c):
        for x0, y0, x1, y1 in ((m, m, self.w - m, m + g), (m, self.h - m - g, self.w - m, self.h - m),
                               (m, m, m + g, self.h - m), (self.w - m - g, m, self.w - m, self.h - m)):
            self.rect(x0, y0, x1, y1, c)

    def poli(self, pts, c, linea=0, tinta=NEGRO):
        self.d.polygon([(x * S, y * S) for x, y in pts], fill=c)
        if linea:
            self.linea(list(pts) + [pts[0]], linea, tinta)

    def linea(self, pts, g, c=NEGRO):
        q = [(x * S, y * S) for x, y in pts]
        self.d.line(q, fill=c, width=max(1, round(g * S)), joint="curve")
        r = g * S / 2
        for x, y in (q[0], q[-1]):
            self.d.ellipse([x - r, y - r, x + r, y + r], fill=c)

    def disco(self, x, y, r, c, ry=None, linea=0, tinta=NEGRO):
        ry = ry or r
        if linea:
            self.d.ellipse([(x - r - linea) * S, (y - ry - linea) * S, (x + r + linea) * S, (y + ry + linea) * S], fill=tinta)
        self.d.ellipse([(x - r) * S, (y - ry) * S, (x + r) * S, (y + ry) * S], fill=c)

    def aro(self, x, y, r, g, c=CARMIN, dentro=CREMA):
        """El círculo cerrado: la marca del simulacro."""
        self.disco(x, y, r + g / 2, c, linea=max(2, g * .16))
        self.disco(x, y, r - g / 2, dentro, linea=max(2, g * .16))

    def trama(self, pts, c, paso=9, desde=.15, hasta=.75, vertical=True):
        """Trama mecánica de imprenta: puntos en retícula que crecen de un borde al otro."""
        m = Image.new("L", self.im.size, 0)
        ImageDraw.Draw(m).polygon([(x * S, y * S) for x, y in pts], fill=255)
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        capa = Image.new("L", self.im.size, 0)
        dc = ImageDraw.Draw(capa)
        x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
        fila, y = 0, y0
        while y <= y1:
            x = x0 + (paso / 2 if fila % 2 else 0)
            while x <= x1:
                t = (y - y0) / max(1, y1 - y0) if vertical else (x - x0) / max(1, x1 - x0)
                r = paso * .62 * (desde + (hasta - desde) * t)
                dc.ellipse([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], fill=255)
                x += paso
            y += paso * .55
            fila += 1
        self.im.paste(Image.new("RGB", self.im.size, c), (0, 0), Image.fromarray(np.minimum(np.array(m), np.array(capa))))
        self.d = ImageDraw.Draw(self.im)

    def texto(self, t, x, y, cuerpo, c=NEGRO, aire=.08, ancho=None, peso=.035):
        """Versales con aire, centradas en (x, y). Si se da ancho, el cuerpo baja hasta caber."""
        while True:
            f = ImageFont.truetype(str(FUENTE), round(cuerpo * S))
            anchos = [f.getlength(k) for k in t]
            total = sum(anchos) + aire * cuerpo * S * (len(t) - 1)
            if not ancho or total <= ancho * S:
                break
            cuerpo *= .97
        px, g = x * S - total / 2, round(cuerpo * S * peso)
        caja = f.getbbox("H")
        py = y * S - (caja[1] + caja[3]) / 2
        for k, a in zip(t, anchos):
            self.d.text((px, py), k, font=f, fill=c, stroke_width=g, stroke_fill=c)
            px += a + aire * cuerpo * S

    def rombo(self, x, y, r, c):
        self.poli([(x, y - r), (x + r, y), (x, y + r), (x - r, y)], c)

    def orla(self, u, fondo=CARMIN):
        """Marco de catálogo: borde de color, doble filete de tinta y cantoneras."""
        self.marco(0, u, fondo)
        self.marco(0, u * .16, NEGRO)
        self.marco(u, u * .14, NEGRO)
        self.marco(u * 1.45, u * .07, NEGRO)
        for x in (u * .56, self.w - u * .56):
            for y in (u * .56, self.h - u * .56):
                self.rombo(x, y, u * .30, MOSTAZA)

    def rayos(self, x, y, r, n, c, caja):
        x0, y0, x1, y1 = caja
        tapa = Image.new("L", self.im.size, 0)
        ImageDraw.Draw(tapa).rectangle([x0 * S, y0 * S, x1 * S, y1 * S], fill=255)
        capa = Image.new("L", self.im.size, 0)
        dc = ImageDraw.Draw(capa)
        for i in range(n):
            a, b = 2 * math.pi * i / n, 2 * math.pi * (i + .5) / n
            dc.polygon([(x * S, y * S), ((x + r * math.cos(a)) * S, (y + r * math.sin(a)) * S),
                        ((x + r * math.cos(b)) * S, (y + r * math.sin(b)) * S)], fill=255)
        self.im.paste(Image.new("RGB", self.im.size, c), (0, 0), Image.fromarray(np.minimum(np.array(tapa), np.array(capa))))
        self.d = ImageDraw.Draw(self.im)

    def guardar(self, nombre):
        SALIDA.mkdir(parents=True, exist_ok=True)
        self.im.resize((self.w, self.h), Image.LANCZOS).save(SALIDA / f"{nombre}.png", optimize=True)


# ---- Motivos ----

def pez(l, x, y, a, c=MOSTAZA, mira=-1, g=None):
    """Pez de lámina de historia natural, de largo a."""
    g = g or a * .012
    P = lambda u, v: (x + mira * u * a, y + v * a)
    l.poli([P(-.30, 0), P(-.50, -.17), P(-.44, 0), P(-.50, .17)], CARMIN, g)
    l.poli(curva([P(-.10, -.13), P(.02, -.25), P(.16, -.15)]) + [P(.05, -.08)], CARMIN, g)
    l.poli(curva([P(-.02, .13), P(-.04, .23), P(.10, .14)]), CARMIN, g)
    cuerpo = curva([P(.50, .01), P(.34, -.11), P(.10, -.165), P(-.16, -.10), P(-.33, -.035),
                    P(-.33, .035), P(-.16, .10), P(.10, .155), P(.34, .10)], True)
    l.poli(cuerpo, c, g)
    l.trama([p for p in cuerpo if p[1] >= y] or cuerpo, NEGRO, max(4, a * .022), .10, .62)
    for i in range(5):
        for j in range(-1, 2):
            u, v = .10 - i * .075 + (j % 2) * .035, j * .052 * (1 - i * .12)
            l.linea(curva([P(u + .012, v - .028), P(u - .016, v), P(u + .012, v + .028)]), g * .8)
    l.linea(curva([P(.27, -.115), P(.215, 0), P(.27, .11)]), g * 1.2)
    l.disco(*P(.36, -.03), a * .024, CREMA, linea=g)
    l.disco(*P(.36, -.03), a * .010, NEGRO)
    l.linea(cuerpo + [cuerpo[0]], g * 1.3)


def olas(l, x0, x1, y, alto, filas, c=NEGRO, g=3):
    for f in range(filas):
        yy, paso = y + f * alto / filas, (x1 - x0) / 9
        pts = [(x0 + (x1 - x0) * i / 120, yy + math.sin(((x1 - x0) * i / 120 + f * paso * .5) / paso * 2 * math.pi) * alto / filas * .22)
               for i in range(121)]
        l.linea(pts, g, c)


def dama(l, x, y, h, brazo=True, dentro=MOSTAZA, mano=(.30, -.40)):
    """La figura vista por el catálogo: túnica recortada y cabeza cerrada. (x, y) es el suelo; h, su altura."""
    P = lambda u, v: (x + u * h, y + v * h)
    tunica = curva([P(-.055, -.735), P(-.10, -.66), P(-.095, -.50), P(-.125, -.30), P(-.18, -.10), P(-.235, 0)]) + \
        curva([P(.235, 0), P(.18, -.10), P(.125, -.30), P(.095, -.50), P(.10, -.66), P(.055, -.735)])
    l.poli(tunica, NEGRO)
    for u in (-.12, -.055, .012, .075, .14):
        l.linea(curva([P(u * .42, -.50), P(u * .62, -.28), P(u * 1.15, -.03)]), h * .0055, CREMA)
    l.linea(curva([P(-.094, -.52), P(0, -.495), P(.094, -.52)]), h * .017, CARMIN)
    if brazo:
        mx, my = mano
        l.linea(curva([P(.07, -.665), P((.07 + mx) / 2, (-.665 + my) / 2 + .065), P(mx, my)]), h * .047, NEGRO)
        l.disco(*P(mx, my), h * .024, CREMA, linea=h * .006)
    l.rect(*P(-.018, -.79), *P(.018, -.725), NEGRO)
    l.aro(x, y - .865 * h, h * .088, h * .040, CARMIN, dentro)


def palma(l, x, y, h, g=3):
    tronco = curva([(x - h * .035, y), (x + h * .02, y - h * .4), (x + h * .09, y - h * .78)]) + \
        curva([(x + h * .125, y - h * .78), (x + h * .07, y - h * .4), (x + h * .035, y)])
    l.poli(tronco, NEGRO)
    cx, cy = x + h * .11, y - h * .79
    for a, r in ((-170, .34), (-140, .37), (-100, .30), (-62, .33), (-28, .36), (8, .30)):
        t = math.radians(a)
        fx, fy = cx + math.cos(t) * r * h, cy + math.sin(t) * r * h * .62 + h * .06
        mx, my = (cx + fx) / 2, (cy + fy) / 2 - h * .10
        l.poli(curva([(cx, cy), (mx, my - h * .03), (fx, fy)]) + curva([(fx, fy), (mx, my + h * .035), (cx, cy)]), MOSTAZA, g)
        l.linea(curva([(cx, cy), (mx, my), (fx, fy)]), g * .7)


def cesta(l, x, y, a):
    b = a * .62
    l.linea(curva([(x - a * .42, y - b), (x, y - b - a * .55), (x + a * .42, y - b)]), a * .05)
    cuerpo = [(x - a * .5, y - b), (x + a * .5, y - b), (x + a * .38, y), (x - a * .38, y)]
    l.poli(cuerpo, MOSTAZA, a * .022)
    for f in range(4):
        for c in range(8):
            if (f + c) % 2 == 0:
                k = 1 - f * .055
                x0, x1 = x + a * k * (-.48 + c * .12), x + a * k * (-.48 + (c + 1) * .12)
                l.rect(x0, y - b + f * b / 4 + a * .02, x1, y - b + (f + 1) * b / 4 - a * .01, CARMIN)
    l.linea(cuerpo + [cuerpo[0]], a * .026)


def saco(l, x, y, a):
    s = curva([(x - a * .17, y - a * .92), (x - a * .40, y - a * .62), (x - a * .46, y - a * .25), (x - a * .36, y)]) + \
        curva([(x + a * .36, y), (x + a * .46, y - a * .25), (x + a * .40, y - a * .62), (x + a * .17, y - a * .92)])
    l.poli(curva([(x - a * .14, y - a * .9), (x - a * .26, y - a * 1.12), (x, y - a * 1.05), (x + a * .26, y - a * 1.12), (x + a * .14, y - a * .9)]), MOSTAZA, a * .02)
    l.poli(s, MOSTAZA, a * .024)
    l.trama(s, NEGRO, max(4, a * .05), .02, .42)
    l.linea([(x - a * .19, y - a * .92), (x + a * .19, y - a * .92)], a * .06, CARMIN)
    for dx, dy in ((-.13, -.42), (.12, -.36), (0, -.62)):
        l.disco(x + dx * a, y + dy * a, a * .085, NEGRO, a * .125)
        l.linea(curva([(x + dx * a, y + dy * a - a * .1), (x + dx * a + a * .03, y + dy * a), (x + dx * a, y + dy * a + a * .1)]), a * .02, CREMA)


def hielo(l, x, y, a):
    q = a * .5
    frente = [(x - q, y - q * .8), (x + q * .35, y - q * .8), (x + q * .35, y + q), (x - q, y + q)]
    techo = [(x - q, y - q * .8), (x - q * .4, y - q * 1.3), (x + q * .95, y - q * 1.3), (x + q * .35, y - q * .8)]
    lado = [(x + q * .35, y - q * .8), (x + q * .95, y - q * 1.3), (x + q * .95, y + q * .5), (x + q * .35, y + q)]
    l.poli(frente, CREMA, a * .03)
    l.poli(techo, CREMA, a * .03)
    l.poli(lado, MOSTAZA, a * .03)
    l.trama(lado, NEGRO, max(4, a * .06), .15, .55)
    for d in (.12, .28, .62):
        l.linea([(x - q * .8 + d * a, y - q * .55), (x - q * .8 + d * a - a * .16, y + q * (.1 + d))], a * .025)


def abanico(l, x, y, r):
    a0, a1, n = 200, 340, 9
    for i in range(n):
        a, b = (math.radians(a0 + (a1 - a0) * (i + k) / n) for k in (0, 1))
        l.poli([(x, y), (x + r * math.cos(a), y + r * math.sin(a)), (x + r * 1.04 * math.cos((a + b) / 2), y + r * 1.04 * math.sin((a + b) / 2)),
                (x + r * math.cos(b), y + r * math.sin(b))], (CARMIN, MOSTAZA)[i % 2], r * .014)
    for k in (.42, .80):
        l.linea([(x + r * k * math.cos(math.radians(t)), y + r * k * math.sin(math.radians(t))) for t in range(a0, a1 + 1, 4)], r * .02)
    l.disco(x, y, r * .07, NEGRO)


def taza(l, x, y, a):
    l.disco(x, y + a * .40, a * .72, CARMIN, a * .10, linea=a * .025)
    l.aro(x + a * .52, y + a * .02, a * .15, a * .07, NEGRO)
    c = [(x - a * .5, y - a * .25), (x + a * .5, y - a * .25)] + curva([(x + a * .5, y - a * .25), (x + a * .40, y + a * .20), (x + a * .16, y + a * .38)]) + \
        curva([(x - a * .16, y + a * .38), (x - a * .40, y + a * .20), (x - a * .5, y - a * .25)])
    l.poli(c, MOSTAZA, a * .03)
    l.trama(c, NEGRO, a * .05, .02, .45)
    l.disco(x, y - a * .25, a * .5, NEGRO, a * .09)
    for d in (-.2, 0, .2):
        l.linea(curva([(x + d * a, y - a * .42), (x + d * a + a * .07, y - a * .56), (x + d * a - a * .05, y - a * .70), (x + d * a + a * .03, y - a * .84)]), a * .028)


def casa(l, x, y, a):
    h = a * .78
    l.rect(x - a * .5, y - h, x + a * .5, y, NEGRO)
    l.rect(x - a * .475, y - h, x + a * .475, y - a * .025, CREMA)
    l.trama([(x + a * .1, y - h), (x + a * .475, y - h), (x + a * .475, y - a * .025), (x + a * .1, y - a * .025)], NEGRO, max(4, a * .032), .02, .42, False)
    l.poli([(x - a * .60, y - h), (x, y - h - a * .34), (x + a * .60, y - h)], CARMIN, a * .025)
    for dx in (-.29, .29):
        l.rect(x + (dx - .10) * a, y - h + a * .10, x + (dx + .10) * a, y - h + a * .40, NEGRO)
        l.rect(x + (dx - .078) * a, y - h + a * .122, x + (dx - .008) * a, y - h + a * .378, MOSTAZA)
        l.rect(x + (dx + .008) * a, y - h + a * .122, x + (dx + .078) * a, y - h + a * .378, MOSTAZA)
    l.rect(x - a * .46, y - h + a * .42, x + a * .46, y - h + a * .45, NEGRO)
    for i in range(15):
        l.rect(x + (-.44 + i * .0625) * a, y - h + a * .44, x + (-.427 + i * .0625) * a, y - h + a * .54, NEGRO)
    l.rect(x - a * .11, y - a * .30, x + a * .11, y, NEGRO)
    l.rect(x - a * .085, y - a * .275, x + a * .085, y, CARMIN)


def toldo(l, x0, x1, y0, y1, n, pico=.34):
    a, corte = (x1 - x0) / n, y1 - (y1 - y0) * pico
    for i in range(n):
        c = (CARMIN, CREMA)[i % 2]
        l.disco(x0 + (i + .5) * a, corte, a / 2, c, (y1 - corte), linea=2.5)
        l.rect(x0 + i * a, y0, x0 + (i + 1) * a, corte, c)
        l.linea([(x0 + i * a, y0), (x0 + i * a, corte)], 2.5)
    l.linea([(x1, y0), (x1, corte)], 2.5)
    l.rect(x0, y0, x1, y0 + 5, NEGRO)
    l.linea([(x0, corte), (x1, corte)], 2.5)


# ---- Letreros apaisados ----

def letrero(l, titulo, pie, motivo, am=.7, u=20, doble=True):
    """Rótulo: motivo a un lado (o a los dos), título en el centro y pie de catálogo. am: ancho del motivo / alto."""
    w, h = l.w, l.h
    l.orla(u)
    lado = h * .86
    ocupa = u * 2.4 + lado * am
    motivo(l, u * 2.4 + lado * am / 2, h * .5, lado)
    if doble:
        motivo(l, w - u * 2.4 - lado * am / 2, h * .5, lado)
    libre = w - ocupa * 2 - u * 2 if doble else w - ocupa - u * 4
    x = w / 2 if doble else ocupa + u * 1.2 + libre / 2
    l.texto(titulo, x, h * .43, h * .44, NEGRO, ancho=libre)
    l.rect(x - libre * .42, h * .655, x + libre * .42, h * .67, CARMIN)
    l.texto(pie, x, h * .775, h * .10, CARMIN, aire=.2, ancho=libre * .92, peso=.02)


@lamina(1536, 384)
def poisson(l):
    w, h = l.w, l.h
    l.orla(20)
    pez(l, w * .185, h * .5, h * .95)
    pez(l, w * .815, h * .5, h * .95, mira=1)
    l.texto("POISSON", w / 2, h * .43, h * .40, ancho=w * .36)
    l.rect(w * .36, h * .655, w * .64, h * .67, CARMIN)
    l.texto("LE CATALOGUE · N° 12", w / 2, h * .765, h * .10, CARMIN, aire=.2, peso=.02)


@lamina(720, 420)
def poisson_gemelo(l):
    l.orla(22)
    pez(l, l.w * .5, l.h * .44, l.w * .70)
    l.texto("N° 12", l.w / 2, l.h * .785, l.h * .12, CARMIN, aire=.2)


@lamina(1632, 312)
def toile(l):
    toldo(l, 0, l.w, 0, l.h, 17, .20)
    l.rect(l.w * .23, l.h * .17, l.w * .77, l.h * .72, NEGRO)
    l.rect(l.w * .234, l.h * .19, l.w * .766, l.h * .70, CREMA)
    l.texto("TOILE RAYÉE", l.w / 2, l.h * .40, l.h * .30, ancho=l.w * .48)
    l.texto("LE CATALOGUE · N° 27", l.w / 2, l.h * .60, l.h * .085, CARMIN, aire=.24, peso=.02)


@lamina(720, 420)
def toile_gemela(l):
    l.orla(22)
    toldo(l, 66, l.w - 66, 70, l.h * .68, 7, .30)
    l.texto("N° 27", l.w / 2, l.h * .81, l.h * .11, CARMIN, aire=.2)


@lamina(1150, 420)
def panier(l):
    letrero(l, "PANIER", "LE CATALOGUE · N° 7", lambda l, x, y, a: cesta(l, x, y + a * .36, a * .62), 0.62, doble=False)


@lamina(1470, 492)
def entrepot(l):
    letrero(l, "ENTREPÔT", "LE CATALOGUE · N° 31", lambda l, x, y, a: caja(l, x, y, a * .62), 0.62, doble=False)


def caja(l, x, y, a):
    l.rect(x - a / 2, y - a * .42, x + a / 2, y + a * .42, NEGRO)
    for i in range(4):
        l.rect(x - a * .47, y - a * .39 + i * a * .197, x + a * .47, y - a * .39 + (i + 1) * a * .197 - a * .018, MOSTAZA)
    l.trama([(x - a * .47, y - a * .39), (x + a * .47, y - a * .39), (x + a * .47, y + a * .39), (x - a * .47, y + a * .39)], NEGRO, max(4, a * .05), .02, .40)
    for dx in (-.36, .36):
        l.rect(x + (dx - .05) * a, y - a * .42, x + (dx + .05) * a, y + a * .42, CARMIN)
    l.aro(x, y, a * .15, a * .065)


@lamina(1386, 504)
def produit(l):
    w, h = l.w, l.h
    l.orla(22)
    for x in (w * .15, w * .85):
        sello(l, x, h * .5, h * .28)
    l.texto("PRODUIT", w / 2, h * .335, h * .27, ancho=w * .46)
    l.texto("DE FRANCE", w / 2, h * .625, h * .20, CARMIN, aire=.14, ancho=w * .46)
    l.texto("LE CATALOGUE · N° 40", w / 2, h * .815, h * .07, aire=.24, peso=.02)


def sello(l, x, y, r):
    for i in range(24):
        a = 2 * math.pi * i / 24
        l.disco(x + r * .93 * math.cos(a), y + r * .93 * math.sin(a), r * .15, CARMIN)
    l.disco(x, y, r * .93, CARMIN)
    l.disco(x, y, r * .78, CREMA)
    l.aro(x, y, r * .44, r * .20, CARMIN, MOSTAZA)


@lamina(860, 460)
def produit_gemelo(l):
    l.orla(22)
    sello(l, l.w * .24, l.h / 2, l.h * .30)
    l.texto("PRODUIT", l.w * .66, l.h * .38, l.h * .20, ancho=l.w * .46)
    l.texto("DE FRANCE", l.w * .66, l.h * .63, l.h * .14, CARMIN, ancho=l.w * .46)


@lamina(1488, 480)
def cafe(l):
    letrero(l, "CAFÉ D’ORIGINE", "LE CATALOGUE · N° 52 · 9 F", lambda l, x, y, a: saco(l, x, y + a * .42, a * .72), 0.7, doble=False)


@lamina(640, 400)
def tarif(l):
    l.orla(20, MOSTAZA)
    l.texto("TARIF", l.w / 2, l.h * .30, l.h * .15, CARMIN, aire=.2)
    l.texto("9 F", l.w / 2, l.h * .62, l.h * .36)


@lamina(1290, 432)
def glace(l):
    letrero(l, "GLACE", "LE CATALOGUE · N° 14", lambda l, x, y, a: hielo(l, x, y + a * .05, a * .60), 0.62)


@lamina(1536, 116)
def cinta(l):
    l.im.paste(CARMIN, (0, 0, l.w * S, l.h * S))
    for y in (0, l.h - 14):
        l.rect(0, y, l.w, y + 14, NEGRO)
        for i in range(0, l.w, 32):
            l.rect(i, y + 3, i + 16, y + 11, MOSTAZA)
    for i in range(4):
        x = l.w * (i + .5) / 4
        l.texto("FERMÉ" if i % 2 == 0 else "LE CATALOGUE", x, l.h / 2, 46 if i % 2 == 0 else 30, CREMA, aire=.2)
        l.aro(l.w * i / 4 if i else 0, l.h / 2, 18, 8, MOSTAZA, CARMIN)
    l.aro(l.w, l.h / 2, 18, 8, MOSTAZA, CARMIN)


@lamina(640, 440)
def medallon(l):
    l.orla(22)
    l.rayos(l.w / 2, l.h / 2, 600, 28, MOSTAZA, (36, 36, l.w - 36, l.h - 36))
    l.aro(l.w / 2, l.h / 2, 104, 44, CARMIN, CREMA)
    l.texto("N°", l.w / 2, l.h / 2, 74)


@lamina(1440, 940)
def eventail(l):
    ilustracion(l, "ÉVENTAIL", "LE CATALOGUE · N° 63", lambda: abanico(l, l.w / 2, l.h * .69, l.h * .50))


@lamina(1460, 900)
def exotique(l):
    ilustracion(l, "EXOTIQUE", "LE CATALOGUE · N° 64", lambda: taza(l, l.w / 2, l.h * .43, l.h * .46))


@lamina(1440, 820)
def cenefa(l):
    ilustracion(l, "TOILE RAYÉE", "LE CATALOGUE · N° 27", lambda: toldo(l, l.w * .12, l.w * .88, l.h * .15, l.h * .62, 11, .28))


def ilustracion(l, titulo, pie, dibujar, u=30):
    w, h = l.w, l.h
    l.trama([(u, u), (w - u, u), (w - u, h * .74), (u, h * .74)], MOSTAZA, 14, .08, .62)
    dibujar()
    l.rect(0, h * .75, w, h, CREMA)
    l.rect(0, h * .75, w, h * .757, NEGRO)
    l.texto(titulo, w / 2, h * .835, h * .115, aire=.2, ancho=w * .8)
    l.texto(pie, w / 2, h * .918, h * .038, CARMIN, aire=.26, peso=.02)
    l.orla(u)


def estampa_costera(l, x0, y0, x1, y1, horizonte):
    """Cielo con sol y trama, mar de líneas y playa."""
    w, h = x1 - x0, y1 - y0
    l.rayos(x0 + w * .30, y0 + h * .30, w, 32, MOSTAZA, (x0, y0, x1, horizonte))
    l.disco(x0 + w * .30, y0 + h * .30, h * .10, CARMIN, linea=4)
    l.rect(x0, horizonte, x1, y1, CARMIN)
    olas(l, x0, x1, horizonte + h * .05, h * .16, 4, CREMA, 4)
    l.rect(x0, horizonte - 3, x1, horizonte + 3, NEGRO)
    playa = curva([(x0, y1 - h * .20), (x0 + w * .35, y1 - h * .16), (x0 + w * .7, y1 - h * .21), (x1, y1 - h * .15)]) + [(x1, y1), (x0, y1)]
    l.poli(playa, MOSTAZA, 4)
    l.trama(playa, NEGRO, 12, .02, .30)


def filacteria(l, titulo, pie, y0, u):
    l.rect(0, y0, l.w, l.h, CREMA)
    l.rect(0, y0, l.w, y0 + u * .16, NEGRO)
    alto = l.h - u - y0
    l.texto(titulo, l.w / 2, y0 + alto * .40, alto * .42, aire=.16, ancho=l.w * .76)
    l.texto(pie, l.w / 2, y0 + alto * .77, alto * .15, CARMIN, aire=.24, ancho=l.w * .72, peso=.02)


@lamina(1424, 992)
def postal_vendeuse(l):
    u, w, h = 30, l.w, l.h
    estampa_costera(l, u, u, w - u, h * .84, h * .50)
    palma(l, w * .73, h * .80, h * .66, 4)
    dama(l, w * .47, h * .80, h * .66, mano=(-.34, -.60))
    bandeja(l, w * .47 - h * .66 * .34, h * .80 - h * .66 * .62, h * .17)
    l.rect(w * .855, h * .065, w * .955, h * .235, NEGRO)
    l.rect(w * .860, h * .072, w * .950, h * .228, MOSTAZA)
    l.aro(w * .905, h * .15, h * .042, h * .018)
    filacteria(l, "LA VENDEUSE", "LE CATALOGUE · CARTE POSTALE N° 9", h * .80, u)
    l.orla(u)


def bandeja(l, x, y, a):
    for dx, c in ((-.42, CARMIN), (0, MOSTAZA), (.42, CARMIN)):
        l.disco(x + dx * a, y - a * .28, a * .24, c, linea=a * .03)
    l.poli([(x - a, y - a * .08), (x + a, y - a * .08), (x + a * .8, y + a * .10), (x - a * .8, y + a * .10)], CREMA, a * .035)


@lamina(1410, 456)
def facade(l):
    letrero(l, "FAÇADE", "LE CATALOGUE · N° 88", lambda l, x, y, a: casa(l, x, y + a * .42, a * .72), 0.88)


@lamina(1140, 840)
def carte_maison(l):
    u, w, h = 26, l.w, l.h
    l.rayos(w * .5, h * .55, w, 36, MOSTAZA, (u, u, w - u, h * .82))
    casa(l, w / 2, h * .78, h * .62)
    filacteria(l, "MAISON TYPIQUE", "LE CATALOGUE · CARTE POSTALE N° 88", h * .78, u)
    l.orla(u)


@lamina(1380, 920)
def danse(l):
    u, w, h = 28, l.w, l.h
    l.texto("LA DANSE", w / 2, h * .15, h * .125, aire=.2)
    l.texto("EN TROIS PAS", w / 2, h * .255, h * .050, CARMIN, aire=.3)
    for i in range(3):
        x0 = w * (.075 + i * .292)
        l.rect(x0, h * .32, x0 + w * .266, h * .84, NEGRO)
        l.rect(x0 + 5, h * .32 + 5, x0 + w * .266 - 5, h * .84 - 5, CREMA)
        l.trama([(x0 + 5, h * .5), (x0 + w * .266 - 5, h * .5), (x0 + w * .266 - 5, h * .835), (x0 + 5, h * .835)], (MOSTAZA, CARMIN, MOSTAZA)[i], 13, .05, .75)
        dama(l, x0 + w * .125, h * .81, h * .42, mano=((.27, -.42), (.24, -.86), (-.28, -.52))[i])
        l.disco(x0 + w * .036, h * .385, h * .032, CARMIN)
        l.texto("123"[i], x0 + w * .036, h * .385, h * .040, CREMA)
    l.texto("LE CATALOGUE · N° 71", w / 2, h * .90, h * .034, CARMIN, aire=.26, peso=.02)
    l.orla(u)


@lamina(1320, 432)
def passage(l):
    letrero(l, "LE PASSAGE", "LE CATALOGUE · N° 9", lambda l, x, y, a: abanico(l, x, y + a * .24, a * .56), 1.06, doble=False)


@lamina(1550, 430)
def maison(l):
    letrero(l, "MAISON TYPIQUE", "LE CATALOGUE · N° 88", lambda l, x, y, a: casa(l, x, y + a * .42, a * .72), 0.88, doble=False)


# ---- Carteles de la figura con el círculo cerrado ----

def cartel(l, titulo, numero, escena, u=34):
    w, h = l.w, l.h
    escena(u, w, h)
    l.rect(0, 0, w, h * .098, CREMA)
    l.rect(0, h * .098, w, h * .102, NEGRO)
    l.texto("LE CATALOGUE", w / 2, h * .063, h * .038, CARMIN, aire=.24, ancho=w * .76)
    filacteria(l, titulo, f"PORT-SEMBLANT · N° {numero}", h * .845, u)
    l.orla(u)


@lamina(1024, 1444)
def cartel_figure(l):
    def escena(u, w, h):
        hz = h * .60
        l.rayos(w / 2, h * .285, h, 40, MOSTAZA, (u, u, w - u, hz))
        l.rect(u, hz, w - u, h * .86, CARMIN)
        olas(l, u, w - u, hz + h * .03, h * .15, 6, CREMA, 4)
        l.rect(u, hz - 3, w - u, hz + 3, NEGRO)
        muelle = [(w * .40, hz), (w * .60, hz), (w * .84, h * .86), (w * .16, h * .86)]
        l.poli(muelle, CREMA, 5)
        for i in range(1, 9):
            t = (i / 9) ** 1.5
            y, m = hz + (h * .86 - hz) * t, w * (.10 + .24 * t)
            l.linea([(w / 2 - m, y), (w / 2 + m, y)], 4)
        dama(l, w * .5, h * .815, h * .62, mano=(.27, -.47))
        x, y = w * .5 + h * .62 * .27, h * .815 - h * .62 * .47
        l.linea(curva([(x, y), (x + w * .06, y + h * .09), (x + w * .02, y + h * .17), (x + w * .12, y + h * .26)]), 5)
    cartel(l, "LA FIGURE", 1, escena)


@lamina(1024, 1410)
def cartel_marchande(l):
    def escena(u, w, h):
        l.trama([(u, h * .1), (w - u, h * .1), (w - u, h * .62), (u, h * .62)], MOSTAZA, 17, .15, .85)
        dama(l, w * .44, h * .90, h * .72, mano=(.30, -.52))
        toldo(l, u, w - u, h * .10, h * .205, 9, .30)
        l.rect(u, h * .635, w - u, h * .86, CARMIN)
        l.rect(u, h * .62, w - u, h * .65, NEGRO)
        l.rect(u, h * .626, w - u, h * .643, CREMA)
        for i in range(1, 7):
            l.rect(u + (w - 2 * u) * i / 7 - 2, h * .65, u + (w - 2 * u) * i / 7 + 2, h * .86, NEGRO)
        x, y = w * .44 + h * .72 * .30, h * .90 - h * .72 * .52
        l.poli([(x - w * .19, y), (x + w * .19, y), (x + w * .15, y + h * .026), (x - w * .15, y + h * .026)], CREMA, 5)
        pez(l, x, y - h * .028, w * .33, mira=1)
    cartel(l, "LA MARCHANDE", 2, escena)


@lamina(1024, 1390)
def cartel_marchandise(l):
    def escena(u, w, h):
        l.trama([(u, h * .1), (w - u, h * .1), (w - u, h * .86), (u, h * .86)], CARMIN, 17, .05, .55)
        l.rect(w * .13, h * .15, w * .87, h * .82, NEGRO)
        l.rect(w * .145, h * .161, w * .855, h * .809, MOSTAZA)
        for i in range(1, 6):
            l.rect(w * (.145 + .71 * i / 6) - 2, h * .161, w * (.145 + .71 * i / 6) + 2, h * .809, NEGRO)
        dama(l, w * .47, h * .795, h * .565, dentro=CREMA, mano=(.24, -.47))
        for y in (.20, .765):
            l.rect(w * .115, h * y, w * .885, h * (y + .030), NEGRO)
            l.rect(w * .12, h * (y + .004), w * .88, h * (y + .026), CARMIN)
        x, y = w * .47 + h * .565 * .24, h * .795 - h * .565 * .47
        l.linea([(x, y), (x + w * .02, y + h * .05)], 5)
        l.poli([(x + w * .02, y + h * .045), (x + w * .10, y + h * .08), (x + w * .10, y + h * .19), (x - w * .06, y + h * .19), (x - w * .06, y + h * .08)], CREMA, 5)
        l.texto("9 F", x + w * .02, y + h * .135, h * .042, CARMIN)
    cartel(l, "LA MARCHANDISE", 3, escena)


@lamina(1140, 1430)
def cartel_carte(l):
    def escena(u, w, h):
        estampa_costera(l, u, h * .10, w - u, h * .86, h * .56)
        palma(l, w * .20, h * .82, h * .52, 5)
        dama(l, w * .56, h * .835, h * .60, mano=(.30, -.66))
        bandeja(l, w * .56 + h * .60 * .30, h * .835 - h * .60 * .685, h * .062)
    cartel(l, "LA CARTE POSTALE", 4, escena)


@lamina(1024, 1424)
def cartel_facade(l):
    def escena(u, w, h):
        l.rayos(w / 2, h * .30, h, 40, MOSTAZA, (u, u, w - u, h * .86))
        a, x, y = w * .66, w / 2, h * .85
        casa(l, x, y, a)
        l.aro(x, y - a * .78 - a * .30, a * .17, a * .075, CARMIN, MOSTAZA)
        for s in (-1, 1):
            l.linea(curva([(x + s * a * .5, y - a * .62), (x + s * a * .62, y - a * .50), (x + s * a * .60, y - a * .30)]), a * .06)
            l.disco(x + s * a * .60, y - a * .28, a * .035, CREMA, linea=4)
    cartel(l, "LA FAÇADE", 6, escena)


# ---- Friso y láminas de la Ciudad Alta ----

@lamina(1450, 170)
def friso(l):
    toldo(l, 0, l.w, 0, l.h, 16, .30)
    l.rect(l.w * .30, l.h * .16, l.w * .70, l.h * .62, CREMA)
    l.linea([(l.w * .30, l.h * .16), (l.w * .70, l.h * .16), (l.w * .70, l.h * .62), (l.w * .30, l.h * .62), (l.w * .30, l.h * .16)], 3)
    l.texto("LE CATALOGUE", l.w / 2, l.h * .39, l.h * .27, CARMIN, aire=.24, ancho=l.w * .36)


def rotulo_plano(l, titulo, pie, u=22):
    """Placa oficial: título a todo el ancho entre dos rosetas pequeñas y banda de pie."""
    w, h = l.w, l.h
    l.rect(0, h * .70, w, h, MOSTAZA)
    l.rect(0, h * .70, w, h * .715, NEGRO)
    l.texto(titulo, w / 2, h * .42, h * .34, ancho=w * .82)
    l.texto(pie, w / 2, h * .795, h * .075, aire=.24, ancho=w * .7, peso=.02)
    for x in (w * .09, w * .91):
        l.aro(x, h * .795, h * .042, h * .02)
    l.orla(u)


@lamina(1100, 480)
def ville_banc(l):
    rotulo_plano(l, "BANC N° 12", "LE CATALOGUE · REG. 12")


@lamina(1560, 560)
def ville_grue(l):
    rotulo_plano(l, "GRUE N° 407", "LE CATALOGUE · INV. 407")


@lamina(1488, 496)
def ville_port_semblant(l):
    rotulo_plano(l, "PORT-SEMBLANT", "LE CATALOGUE · VILLE")


@lamina(1342, 506)
def ville_produit(l):
    rotulo_plano(l, "PRODUIT DE FRANCE", "LE CATALOGUE · PORT")


@lamina(1024, 1440)
def cartel_statue(l):
    def escena(u, w, h):
        l.rayos(w / 2, h * .25, h, 40, MOSTAZA, (u, u, w - u, h * .86))
        for k, (a, y0, y1) in enumerate(((.34, .60, .65), (.26, .65, .81), (.38, .81, .845))):
            l.rect(w * (.5 - a), h * y0, w * (.5 + a), h * y1, NEGRO)
            l.rect(w * (.5 - a) + 5, h * y0 + 5, w * (.5 + a) - 5, h * y1 - 5, (CREMA, CARMIN, CREMA)[k])
        l.texto("N° 05", w / 2, h * .73, h * .060, CREMA)
        dama(l, w * .5, h * .60, h * .40, dentro=CREMA, mano=(.27, -.88))
        x, y = w * .5 + h * .40 * .27, h * .60 - h * .40 * .88
        l.linea([(x, y + h * .035), (x, y - h * .055)], 12)
        l.aro(x, y - h * .072, h * .020, h * .012, CARMIN, MOSTAZA)
    cartel(l, "LA STATUE", 5, escena)


def muelle_vacio(l, x0, y0, x1, y1, figura=True):
    """El primer cuadro del juego visto por Le Catalogue: embarcadero, nave del mercado y la figura de espaldas."""
    w, h = x1 - x0, y1 - y0
    hz = y0 + h * .48
    l.rayos(x0 + w * .5, hz, w, 30, MOSTAZA, (x0, y0, x1, hz))
    nave = [(x0 + w * .28, hz)] + [(x0 + w * (.5 + .22 * math.cos(t)), hz - h * .10 - h * .16 * math.sin(t)) for t in np.linspace(math.pi, 0, 24)] + [(x0 + w * .72, hz)]
    l.poli(nave, NEGRO)
    for i in range(5):
        x = x0 + w * (.33 + i * .085)
        l.rect(x - w * .022, hz - h * .10, x + w * .022, hz - h * .015, MOSTAZA)
    l.rect(x0, hz, x1, y1, CARMIN)
    olas(l, x0, x1, hz + h * .06, h * .44, 5, CREMA, max(2, h * .006))
    l.rect(x0, hz - 2, x1, hz + 3, NEGRO)
    l.poli([(x0 + w * .46, hz), (x0 + w * .54, hz), (x0 + w * .72, y1), (x0 + w * .28, y1)], CREMA, max(2, h * .008))
    for i in range(1, 7):
        t = (i / 7) ** 1.5
        m = w * (.04 + .18 * t)
        l.linea([(x0 + w * .5 - m, hz + (y1 - hz) * t), (x0 + w * .5 + m, hz + (y1 - hz) * t)], max(2, h * .005))
    if figura:
        dama(l, x0 + w * .5, y1 - h * .07, h * .56, brazo=False)


@lamina(1376, 800)
def ville_catalogo_abierto(l):
    w, h = l.w, l.h
    for k, (titulo, pie) in enumerate((("BUREAU VIDE", "LE CATALOGUE"), ("PORT-SEMBLANT", "N° 01 · 480 F"))):
        x0, x1 = w * .5 * k + 34, w * .5 * (k + 1) - 34
        cx = (x0 + x1) / 2
        l.texto(titulo, cx, h * .115, h * .066, aire=.16, ancho=w * .38)
        l.rect(x0 - 5, h * .195, x1 + 5, h * .82, NEGRO)
        l.rect(x0, h * .20, x1, h * .813, CREMA)
        if k:
            muelle_vacio(l, x0, h * .20, x1, h * .813)
        else:
            l.rect(x0, h * .20, x1, h * .62, MOSTAZA)
            for i in range(6):
                l.rect(x0 + (x1 - x0) * i / 5 - 4, h * .20, x0 + (x1 - x0) * i / 5 + 4, h * .62, NEGRO)
            l.rect(x0, h * .40, x1, h * .41, NEGRO)
            l.rect(x0, h * .62, x1, h * .632, NEGRO)
            l.rect(cx - 150, h * .60, cx + 150, h * .635, NEGRO)
            l.rect(cx - 130, h * .635, cx + 130, h * .76, CARMIN)
            l.linea([(cx - 130, h * .635), (cx - 130, h * .77)], 7)
            l.linea([(cx + 130, h * .635), (cx + 130, h * .77)], 7)
            l.aro(cx, h * .50, 42, 17, NEGRO, CREMA)
        l.texto(pie, cx, h * .895, h * .040, CARMIN, aire=.24)
        l.marco(0, 10, NEGRO)
    l.trama([(w / 2 - 34, 10), (w / 2, 10), (w / 2, h - 10), (w / 2 - 34, h - 10)], NEGRO, 9, .02, .75, False)
    l.rect(w / 2 - 3, 0, w / 2 + 3, h, NEGRO)


@lamina(1240, 904)
def ville_primer_cuadro(l):
    u, w, h = 30, l.w, l.h
    # La ventana coincide con la foto que CuadroDelJugadorEnVenta pone encima.
    x0, x1, y0, y1 = w * .0636, w * .9364, h * .078, h * .7655
    l.rect(x0 - 4, y0 - 4, x1 + 4, y1 + 4, NEGRO)
    muelle_vacio(l, x0, y0, x1, y1)
    l.rect(0, y1 + 4, w, h, CREMA)
    l.rect(0, 0, x0 - 4, h, CREMA)
    l.rect(x1 + 4, 0, w, h, CREMA)
    l.rect(0, 0, w, y0 - 4, CREMA)
    l.texto("LE CATALOGUE · N° 01", w * .36, h * .885, h * .060, aire=.14, ancho=w * .54)
    l.rect(w * .73, h * .835, w * .93, h * .935, CARMIN)
    l.texto("480 F", w * .83, h * .885, h * .062, CREMA)
    l.orla(u)


@lamina(1024, 1024)
def ville_molde(l):
    metal, claro = "#2B2725", "#A79C86"
    w, h = l.w, l.h
    l.rect(0, 0, w, h, metal)
    l.marco(36, 20, claro)
    l.marco(70, 6, CARMIN)
    t = curva([(w * .45, h * .40), (w * .40, h * .52), (w * .34, h * .76)]) + curva([(w * .66, h * .76), (w * .60, h * .52), (w * .55, h * .40)])
    l.poli(t, claro)
    l.linea(curva([(w * .46, h * .43), (w * .34, h * .50), (w * .25, h * .44)]), 34, claro)
    l.disco(w / 2, h * .27, h * .11, CARMIN)
    l.disco(w / 2, h * .27, h * .065, metal)
    l.texto("EUGOLATAC EL", w / 2, h * .855, h * .062, claro, aire=.2, ancho=w * .74)


if __name__ == "__main__":
    pedidas = sys.argv[1:] or list(LAMINAS)
    for nombre in pedidas:
        w, h, f = LAMINAS[nombre]
        l = Lienzo(w, h)
        f(l)
        l.guardar(nombre)
        print(nombre, w, h)
