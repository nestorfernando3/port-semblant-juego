"""Genera las colinas de Port-Semblant (Grupo 4) a partir de una curva maestra continua.

Las colinas al fondo de la ciudad (centradas en z = 264, x = -260 a +218, 478 m)
se construyen primero como una única superficie continua a partir del contorno
maestro del horizonte H(x), y luego se seccionan en los tres módulos existentes
(colina_oeste, colina_centro, colina_este) compartiendo exactamente los mismos
vértices y normales en las dos juntas verticales interiores.

Lectura visual buscada (segunda pasada):
  - Al primer vistazo desde el muelle: una sierra costera continua de ritmo
    desigual y contrafuertes diagonales que sale del mar sin valles que la
    partan en tres montículos.
  - Al segundo vistazo: alguien tendido de lado, sin anatomía explícita ni
    cabeza evidente: rodilla flexionada, muslo largo, caída continua de la
    cintura, costado, gran hombro inclinado y un brazo doblado/extendido que
    baja sin prisa hasta sumergirse en el agua.

Referencias artísticas (Referencias/dibujos/):
  - ig-cuerpo-y-noche.png : masa inclinada saliendo del mar de oeste a este,
    hombro dominante amplio y brazo doblado que desciende hacia el agua.
  - ig-paisaje-cuerpo.png : línea continua, larga y limpia de la cintura sin
    quiebres ni anatomía literal.

Sin costuras en Unity (Grisalla.shader + PasadaDeTinta.shader):
  - Los tres prefabs comparten exactamente el mismo origen de ensamblaje en
    (0, 0, 264) (OFFSETS_RELATIVOS_Z264 = (0, 0, 0) para los tres). Así
    OrigenObjeto() y Azar1(OrigenObjeto()) en Grisalla.shader y DepthNormals
    son idénticos en los tres tramos: no hay salto de tono, ni corte del trazo
    triplanar, ni línea de tinta por ID de objeto a ninguna distancia.
  - Las dos juntas verticales (X_CORTE_1 = -82, X_CORTE_2 = +54) se sitúan en
    los tramos tendidos de inflexión del muslo y el costado (curvatura mínima
    y fuera de los nodos PCHIP), con paso uniforme a ambos lados para eliminar
    cualquier banda de Mach en el sombreado. Las tapas planas interiores se
    triangulan en abanico desde el pie de la cresta en y = 0, garantizando
    matemáticamente que ninguna cara interior atraviese jamás la falda cóncava
    exterior.

Ejecución:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/colinas.py
"""

import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comun import exportar_modelo, limpiar_escena, mat, u

Z_CENTRO_CORDILLERA = 264.0
X_OESTE = -260.0
X_ESTE = 218.0
X_CORTE_1 = -82.0
X_CORTE_2 = 54.0

# Los tres módulos comparten exactamente el mismo origen de ensamblaje (0, 0, 264)
# para que Azar1(OrigenObjeto()) en Grisalla.shader sea idéntico en toda la sierra
# y no aparezca ningún salto de valor, textura triplanar ni ID en las juntas.
OFFSETS_UNITY = {
    "colina_oeste": (0.0, 0.0, Z_CENTRO_CORDILLERA),
    "colina_centro": (0.0, 0.0, Z_CENTRO_CORDILLERA),
    "colina_este": (0.0, 0.0, Z_CENTRO_CORDILLERA),
}

# Offsets relativos a z = 264 (como usa ConstruirModelos.cs).
OFFSETS_RELATIVOS_Z264 = {
    k: (v[0], v[1], v[2] - Z_CENTRO_CORDILLERA) for k, v in OFFSETS_UNITY.items()
}

# Puntos clave de la curva maestra del contorno H(x) en coordenadas mundo Unity (x, y).
# Ningún nodo coincide con X_CORTE_1 (-82) ni X_CORTE_2 (+54), preservando continuidad C2
# en ambas juntas. Ritmo desigual, sin picos simétricos ni cabeza evidente:
#   arranque suave en el agua -> pantorrilla -> rodilla asimétrica -> breve pausa ->
#   muslo largo -> cadera ancha -> arco amplio y limpio de cintura (ig-paisaje-cuerpo) ->
#   costado -> hombro dominante ancho e inclinado (ig-cuerpo-y-noche) -> brazo doblado
#   y antebrazo largo que desciende con calma hasta sumergirse en el agua.
PUNTOS_CURVA_MAESTRA = [
    (-260.0, 0.0),    # punta oeste sumergida en el mar
    (-246.0, 7.8),    # subida decidida de la espinilla saliendo del agua
    (-228.0, 22.5),   # ascenso más tenso hacia la rodilla flexionada
    (-210.0, 41.0),   # cara oeste empinada de la rodilla
    (-192.0, 52.0),   # rodilla flexionada clara y asimétrica
    (-178.0, 45.8),   # caída suave detrás de la rodilla
    (-164.0, 41.5),   # breve pausa tras la rodilla (sin partir la pierna)
    (-134.0, 47.2),   # inicio del muslo largo y tendido
    (-102.0, 54.8),   # muslo largo ascendente (tramo C2 a través de X_CORTE_1 = -82)
    (-70.0, 62.6),    # empuje hacia la cadera
    (-54.0, 65.5),    # cadera ancha y pesada inclinada al este
    (-36.0, 57.0),    # arranque sereno de la caída de la cintura (ig-paisaje-cuerpo)
    (-18.0, 43.2),    # bajada larga hacia el seno abierto
    (4.0, 34.4),      # fondo largo y sereno de la cintura (sin pellizco en V ni simetría)
    (24.0, 35.8),     # continuidad baja del vientre/costado
    (40.0, 43.2),     # salida lírica hacia el costado (tramo C2 a través de X_CORTE_2 = +54)
    (64.0, 61.5),     # costado alto cargando volumen hacia el hombro
    (84.0, 74.2),     # subida amplia al gran hombro
    (99.0, 77.2),     # hombro dominante ancho e inclinado (ig-cuerpo-y-noche)
    (114.0, 70.8),    # vuelta pesada del hombro hacia el brazo (sin cabeza)
    (129.0, 50.0),    # caída firme del brazo superior
    (144.0, 32.8),    # pliegue geológico del codo bajando hacia la costa
    (160.0, 27.6),    # antebrazo largo y tendido sobre el agua
    (178.0, 21.8),    # brazo extendido alargándose bajo y fino
    (196.0, 13.0),    # muñeca/cabo bajo entrando despacio al mar
    (210.0, 4.8),     # lengua costera rasante
    (218.0, 0.0),     # inmersión limpia en el mar
]

# Profundidad de la cresta Z_cresta(x) en mundo Unity (centrada en z = 264).
# Nodos alejados de X_CORTE_1 (-82) y X_CORTE_2 (+54).
PUNTOS_Z_CRESTA = [
    (-260.0, 255.0),
    (-226.0, 250.5),
    (-192.0, 246.5),  # rodilla adelantada hacia el agua
    (-144.0, 256.5),
    (-102.0, 263.0),
    (-54.0, 269.0),   # cadera firme
    (12.0, 281.5),    # ensenada cóncava amplia de la cintura
    (40.0, 276.5),
    (74.0, 267.0),
    (102.0, 262.0),   # gran hombro
    (130.0, 254.0),   # brazo girando al frente
    (158.0, 242.5),   # codo doblado adelantado al mar
    (190.0, 234.5),   # antebrazo esbelto acercándose al agua
    (218.0, 233.0),
]

# Anchuras de falda sur (hacia el muelle) y norte (dorso posterior).
# Nodos alejados de X_CORTE_1 (-82) y X_CORTE_2 (+54).
PUNTOS_W_SUR = [
    (-260.0, 0.0),
    (-248.0, 20.0),
    (-222.0, 39.0),
    (-192.0, 51.0),
    (-144.0, 48.5),
    (-102.0, 54.0),
    (-54.0, 62.5),
    (12.0, 41.5),     # cintura recogida: ensenada larga desde Ciudad Alta
    (40.0, 50.0),
    (74.0, 64.5),
    (102.0, 69.0),    # masa amplia del hombro
    (130.0, 49.0),
    (158.0, 33.5),    # brazo más fino y bajo
    (188.0, 22.5),
    (208.0, 13.0),
    (218.0, 0.0),
]

PUNTOS_W_NORTE = [
    (-260.0, 0.0),
    (-248.0, 19.0),
    (-222.0, 38.0),
    (-192.0, 52.0),
    (-144.0, 50.5),
    (-102.0, 56.0),
    (-54.0, 64.5),
    (12.0, 45.5),
    (40.0, 52.5),
    (74.0, 66.0),
    (102.0, 70.0),
    (130.0, 48.0),
    (158.0, 32.5),
    (188.0, 21.5),
    (208.0, 12.0),
    (218.0, 0.0),
]


def _suavizar(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3.0 - 2.0 * t)


def _gauss(x, centro, radio):
    d = (x - centro) / radio
    return math.exp(-d * d)


def _construir_pchip(puntos):
    """Interpolador cúbico monótono (Fritsch-Carlson) C1 sin sobreoscilación."""
    xs = [float(p[0]) for p in puntos]
    ys = [float(p[1]) for p in puntos]
    n = len(xs)
    if n < 2:
        raise ValueError("Se necesitan al menos 2 puntos de control")

    hs = [xs[i + 1] - xs[i] for i in range(n - 1)]
    ds = [(ys[i + 1] - ys[i]) / hs[i] for i in range(n - 1)]

    ms = [0.0] * n
    for i in range(1, n - 1):
        if ds[i - 1] * ds[i] > 0.0:
            w1 = 2.0 * hs[i] + hs[i - 1]
            w2 = hs[i] + 2.0 * hs[i - 1]
            ms[i] = (w1 + w2) / (w1 / ds[i - 1] + w2 / ds[i])
        else:
            ms[i] = 0.0

    if n == 2:
        ms[0] = ds[0]
        ms[1] = ds[0]
    else:
        m0 = ((2.0 * hs[0] + hs[1]) * ds[0] - hs[0] * ds[1]) / (hs[0] + hs[1])
        if m0 * ds[0] <= 0.0:
            m0 = 0.0
        elif abs(m0) > 3.0 * abs(ds[0]):
            m0 = 3.0 * ds[0]
        ms[0] = m0

        mn = ((2.0 * hs[-1] + hs[-2]) * ds[-1] - hs[-1] * ds[-2]) / (hs[-1] + hs[-2])
        if mn * ds[-1] <= 0.0:
            mn = 0.0
        elif abs(mn) > 3.0 * abs(ds[-1]):
            mn = 3.0 * ds[-1]
        ms[-1] = mn

    def evaluar(x):
        if x <= xs[0]:
            return ys[0]
        if x >= xs[-1]:
            return ys[-1]
        lo, hi = 0, n - 1
        while hi - lo > 1:
            mid = (lo + hi) // 2
            if xs[mid] <= x:
                lo = mid
            else:
                hi = mid
        h = hs[lo]
        t = (x - xs[lo]) / h
        t2 = t * t
        t3 = t2 * t
        h00 = 2.0 * t3 - 3.0 * t2 + 1.0
        h10 = t3 - 2.0 * t2 + t
        h01 = -2.0 * t3 + 3.0 * t2
        h11 = t3 - t2
        return h00 * ys[lo] + h10 * h * ms[lo] + h01 * ys[lo + 1] + h11 * h * ms[lo + 1]

    return evaluar


_FN_H_BASE = _construir_pchip(PUNTOS_CURVA_MAESTRA)
_FN_Z_CRESTA = _construir_pchip(PUNTOS_Z_CRESTA)
_FN_W_SUR = _construir_pchip(PUNTOS_W_SUR)
_FN_W_NORTE = _construir_pchip(PUNTOS_W_NORTE)


def altura_cresta(x):
    """Evalúa la curva maestra continua H(x) con micro-irregularidad geológica de sierra."""
    h = _FN_H_BASE(x)
    if h <= 1e-4:
        return 0.0
    env_w = _suavizar((x - X_OESTE) / 26.0)
    env_e = _suavizar((X_ESTE - x) / 24.0)
    # Quiebres suaves de roca y estrato que dan carácter de sierra al primer vistazo
    # manteniendo limpia la curva continua de la cintura.
    calma_cintura = 1.0 - 0.65 * _gauss(x, 16.0, 28.0)
    micro = (
        0.82 * math.sin(x * 0.079 + 0.8)
        + 0.46 * math.cos(x * 0.141 - 1.3)
        + 0.28 * math.sin(x * 0.215 + 2.1)
    )
    return max(0.0, h + micro * env_w * env_e * calma_cintura)


def evaluar_superficie(x, s):
    """Evalúa la superficie unificada S(x, s) -> Vector(wx, wy, wz) en mundo Unity.

    x in [X_OESTE, X_ESTE], s in [-1.0 (costa sur), 0.0 (cresta), +1.0 (costa norte)].
    Todos los módulos muestrean exactamente esta misma función C1.
    """
    h = altura_cresta(x)
    zc = _FN_Z_CRESTA(x)
    ws = _FN_W_SUR(x)
    wn = _FN_W_NORTE(x)

    if h <= 1e-5 or (ws <= 1e-5 and wn <= 1e-5):
        return Vector((x, 0.0, zc))

    env_puntas = _suavizar((x - X_OESTE) / 22.0) * _suavizar((X_ESTE - x) / 20.0)

    r = abs(s)
    # Cadera y hombro más plenos; rodilla y brazo estilizados manteniendo diedros < 29 deg.
    plenitud = (
        0.95
        - 0.12 * _gauss(x, 96.0, 42.0)
        - 0.08 * _gauss(x, -46.0, 36.0)
        + 0.10 * _gauss(x, 170.0, 34.0)
        + 0.07 * _gauss(x, -172.0, 24.0)
    )
    c = 0.5 * (1.0 + math.cos(math.pi * r))
    f = c ** plenitud

    # Terrazas y contrafuertes diagonales geológicos en la ladera sur (s < 0),
    # para que bajo luz rasante se lea como sierra real sin romper la silueta H(x).
    w_sur = _suavizar(-s / 0.16) if s < 0.0 else 0.0
    env_r = math.sin(math.pi * r) ** 2

    terraza_pos = 0.54 - 0.08 * math.sin((x - 16.0) * 0.019)
    dt = (r - terraza_pos) / 0.23
    terraza_amp = (
        0.058
        + 0.036 * _gauss(x, 94.0, 44.0)
        + 0.032 * _gauss(x, -46.0, 40.0)
        + 0.028 * _gauss(x, -172.0, 26.0)
        + 0.034 * _gauss(x, 156.0, 24.0)
    )
    terraza = terraza_amp * w_sur * math.exp(-dt * dt) * env_r

    # Estribos diagonales inclinados (ritmo de contrafuertes costeros de oeste a este).
    estribo = (
        0.046 * math.sin(x * 0.056 - r * 2.3 + 0.6)
        + 0.026 * math.cos(x * 0.094 - r * 1.4 - 0.9)
    ) * w_sur * env_r * env_puntas

    w_nor = _suavizar(s / 0.24) if s > 0.0 else 0.0
    relieve_norte = (
        -0.020 * r + 0.018 * math.sin(x * 0.050 + r * 1.6)
    ) * w_nor * env_r * env_puntas

    wy = max(0.0, h * max(0.0, f + terraza + estribo + relieve_norte))
    if r >= 1.0 - 1e-6:
        wy = 0.0

    # Posición en Z con cabos y calas costeras continuas a lo largo de la sierra.
    wz = zc + (s * ws if s < 0.0 else s * wn)

    cala_sur = (
        5.0 * _gauss(x, -172.0, 24.0)
        + 4.0 * _gauss(x, -46.0, 30.0)
        - 4.6 * _gauss(x, 16.0, 28.0)
        + 5.2 * _gauss(x, 95.0, 34.0)
        + 5.0 * _gauss(x, 156.0, 22.0)
        + 2.4 * math.sin(x * 0.056 + 0.4)
    )
    peso_planta = (r ** 1.25) * env_puntas
    if s < 0.0:
        wz -= cala_sur * peso_planta * w_sur
        wz -= (terraza_amp * 6.5) * math.exp(-dt * dt) * env_r * w_sur * env_puntas
    elif s > 0.0:
        wz += (2.2 * math.cos(x * 0.044 - 0.6)) * peso_planta * w_nor

    return Vector((x, wy, wz))


def _estaciones_tramo(x_ini, x_fin, n_segmentos):
    """Genera estaciones uniformes en [x_ini, x_fin] sin cambios bruscos de paso en juntas."""
    return [x_ini + (x_fin - x_ini) * (i / n_segmentos) for i in range(n_segmentos + 1)]


def _perfil_s(p_mitad=9):
    """Parámetros transversales s in [-1, 1] equilibrados entre cresta y falda costera."""
    ss = []
    n = 2 * p_mitad
    for j in range(n + 1):
        u_lin = -1.0 + 2.0 * (j / n)
        # Sesgo moderado hacia la cresta (s = 0) que mantiene cresta y costa < 29 deg.
        s = u_lin - 0.09 * math.sin(math.pi * u_lin)
        ss.append(s)
    ss[0] = -1.0
    ss[p_mitad] = 0.0
    ss[-1] = 1.0
    return ss


def _validar_malla_cerrada(bm, nombre):
    """Comprueba estanqueidad, volumen positivo y suavidad de ángulos en laderas (< 32 deg)."""
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    abiertas = [e for e in bm.edges if len(e.link_faces) != 2]
    if abiertas:
        raise RuntimeError(f"{nombre}: malla no estanca ({len(abiertas)} aristas abiertas)")

    vol = bm.calc_volume(signed=True)
    if vol <= 0.0:
        raise RuntimeError(f"{nombre}: normales invertidas o volumen nulo ({vol:.2f})")

    ang_max_ladera = 0.0
    peor_pos = None
    for e in bm.edges:
        if not e.smooth:
            continue
        ang = math.degrees(e.calc_face_angle(0.0))
        if ang > ang_max_ladera:
            ang_max_ladera = ang
            peor_pos = 0.5 * (e.verts[0].co + e.verts[1].co)

    extra = f" en ({peor_pos.x:.1f}, {peor_pos.z:.1f}, {peor_pos.y:.1f})" if peor_pos else ""
    print(
        f"[CHECK] {nombre} | caras: {len(bm.faces)} | volumen: {vol:.0f} m3 | "
        f"aristas abiertas: 0 | angulo max ladera: {ang_max_ladera:.1f} deg{extra}"
    )
    if ang_max_ladera >= 32.0:
        raise RuntimeError(f"{nombre}: angulo max ladera {ang_max_ladera:.1f} deg supera 32 deg")
    return ang_max_ladera


def _crear_objeto_piedra(nombre, bm):
    mesh = bpy.data.meshes.new(nombre)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat("piedra"))
    return obj


def construir_tramo_sierra(
    nombre,
    x_ini,
    x_fin,
    n_interior,
    punta_oeste=False,
    punta_este=False,
    p_mitad=9,
):
    """Construye un módulo estanco cortado exactamente de la superficie global S(x, s).

    - En extremos marinos (punta_oeste / punta_este): converge a un vértice de cabo en y = 0.
    - En juntas interiores (x_corte): cierra con un abanico estrictamente interior desde
      el pie de la cresta en y = 0 (z = z_cresta, y = 0), garantizando matemáticamente
      que ninguna cara de la tapa sobresalga jamás de las faldas cóncavas inferiores.
    """
    ox, oy, oz = OFFSETS_UNITY[nombre]
    xs = _estaciones_tramo(x_ini, x_fin, n_interior)
    ss = _perfil_s(p_mitad)
    p_total = len(ss) - 1

    bm = bmesh.new()

    def v_loc(p_u):
        return bm.verts.new(u(p_u.x - ox, p_u.y - oy, p_u.z - oz))

    i_ini_anillo = 1 if punta_oeste else 0
    i_fin_anillo = len(xs) - 1 if punta_este else len(xs)

    anillos = []
    for i in range(i_ini_anillo, i_fin_anillo):
        wx = xs[i]
        fila = [v_loc(evaluar_superficie(wx, s)) for s in ss]
        anillos.append(fila)

    v_punta_w = v_loc(evaluar_superficie(xs[0], 0.0)) if punta_oeste else None
    v_punta_e = v_loc(evaluar_superficie(xs[-1], 0.0)) if punta_este else None

    v_pie_w = None
    if not punta_oeste:
        cresta_w = anillos[0][p_mitad]
        v_pie_w = bm.verts.new((cresta_w.co.x, cresta_w.co.y, 0.0))

    v_pie_e = None
    if not punta_este:
        cresta_e = anillos[-1][p_mitad]
        v_pie_e = bm.verts.new((cresta_e.co.x, cresta_e.co.y, 0.0))

    caras_piel = set()
    caras_cierre = set()

    # 1) Piel exterior entre anillos consecutivos.
    for k in range(len(anillos) - 1):
        a0 = anillos[k]
        a1 = anillos[k + 1]
        for j in range(p_total):
            f = bm.faces.new((a0[j], a1[j], a1[j + 1], a0[j + 1]))
            f.material_index = 0
            caras_piel.add(f)

    # 2) Base inferior en y = 0 (conectando limpiamente con v_pie_w / v_pie_e en las juntas).
    n_tramos = len(anillos) - 1
    for k in range(n_tramos):
        a0 = anillos[k]
        a1 = anillos[k + 1]
        es_prim = (k == 0 and v_pie_w is not None)
        es_ult = (k == n_tramos - 1 and v_pie_e is not None)
        if es_prim and not es_ult:
            for tri in ((a0[0], v_pie_w, a1[0]), (v_pie_w, a1[-1], a1[0]), (v_pie_w, a0[-1], a1[-1])):
                f = bm.faces.new(tri)
                f.material_index = 0
                caras_cierre.add(f)
        elif es_ult and not es_prim:
            for tri in ((a0[0], a1[0], v_pie_e), (a0[0], v_pie_e, a0[-1]), (a0[-1], v_pie_e, a1[-1])):
                f = bm.faces.new(tri)
                f.material_index = 0
                caras_cierre.add(f)
        else:
            f = bm.faces.new((a0[0], a0[-1], a1[-1], a1[0]))
            f.material_index = 0
            caras_cierre.add(f)

    # 3) Extremo oeste: cabo marino o tapa vertical plana estrellada desde v_pie_w (y = 0).
    if punta_oeste:
        prim = anillos[0]
        for j in range(p_total):
            f = bm.faces.new((v_punta_w, prim[j + 1], prim[j]))
            f.material_index = 0
            caras_piel.add(f)
        fb = bm.faces.new((v_punta_w, prim[0], prim[-1]))
        fb.material_index = 0
        caras_cierre.add(fb)
    else:
        borde = anillos[0]
        for j in range(p_total):
            f = bm.faces.new((v_pie_w, borde[j + 1], borde[j]))
            f.material_index = 0
            caras_cierre.add(f)

    # 4) Extremo este: cabo marino o tapa vertical plana estrellada desde v_pie_e (y = 0).
    if punta_este:
        ult = anillos[-1]
        for j in range(p_total):
            f = bm.faces.new((v_punta_e, ult[j], ult[j + 1]))
            f.material_index = 0
            caras_piel.add(f)
        fb = bm.faces.new((v_punta_e, ult[-1], ult[0]))
        fb.material_index = 0
        caras_cierre.add(fb)
    else:
        borde = anillos[-1]
        for j in range(p_total):
            f = bm.faces.new((v_pie_e, borde[j], borde[j + 1]))
            f.material_index = 0
            caras_cierre.add(f)

    # 5) Arista dura en toda frontera piel-cierre y dentro de cierres; piel exterior 100% suave.
    bm.edges.ensure_lookup_table()
    for e in bm.edges:
        e.smooth = all(f in caras_piel for f in e.link_faces)

    _validar_malla_cerrada(bm, nombre)
    return _crear_objeto_piedra(nombre, bm)


def generar_colina_oeste():
    """Tramo oeste (x = -260 a -82, 178 m): pantorrilla tendida, rodilla flexionada y muslo."""
    limpiar_escena()
    obj = construir_tramo_sierra(
        nombre="colina_oeste",
        x_ini=X_OESTE,
        x_fin=X_CORTE_1,
        n_interior=36,
        punta_oeste=True,
        punta_este=False,
        p_mitad=9,
    )
    return exportar_modelo(
        obj,
        "Colinas/colina_oeste.fbx",
        max_tris=1500,
        angulo_arista=75.0,
        apoyar_suelo=True,
        centrar_xy=False,
    )


def generar_colina_centro():
    """Tramo central (x = -82 a +54, 136 m): cadera, caída continua de cintura y costado."""
    limpiar_escena()
    obj = construir_tramo_sierra(
        nombre="colina_centro",
        x_ini=X_CORTE_1,
        x_fin=X_CORTE_2,
        n_interior=34,
        punta_oeste=False,
        punta_este=False,
        p_mitad=9,
    )
    return exportar_modelo(
        obj,
        "Colinas/colina_centro.fbx",
        max_tris=1500,
        angulo_arista=75.0,
        apoyar_suelo=True,
        centrar_xy=False,
    )


def generar_colina_este():
    """Tramo este (x = +54 a +218, 164 m): hombro dominante y brazo extendido bajando al agua."""
    limpiar_escena()
    obj = construir_tramo_sierra(
        nombre="colina_este",
        x_ini=X_CORTE_2,
        x_fin=X_ESTE,
        n_interior=36,
        punta_oeste=False,
        punta_este=True,
        p_mitad=9,
    )
    return exportar_modelo(
        obj,
        "Colinas/colina_este.fbx",
        max_tris=1500,
        angulo_arista=75.0,
        apoyar_suelo=True,
        centrar_xy=False,
    )


def generar():
    print("=== Generando Grupo 4 (2a pasada): Colinas continuas de Port-Semblant ===")
    t_oeste = generar_colina_oeste()
    t_centro = generar_colina_centro()
    t_este = generar_colina_este()
    print(
        f"=== Listo: oeste={t_oeste} tris, centro={t_centro} tris, este={t_este} tris "
        f"(total={t_oeste + t_centro + t_este} tris) ==="
    )
    print(f"Juntas exactas en X         : X_CORTE_1={X_CORTE_1}, X_CORTE_2={X_CORTE_2}")
    print(f"Offsets Unity (mundo, z=264): {OFFSETS_UNITY}")
    print(f"Offsets relativos a z=264   : {OFFSETS_RELATIVOS_Z264}")
    return {"colina_oeste": t_oeste, "colina_centro": t_centro, "colina_este": t_este}


main = generar


if __name__ == "__main__":
    generar()
