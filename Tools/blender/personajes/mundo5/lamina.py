"""
Lámina en grisalla de empaste y óleo nocturno de los 10 habitantes del Mundo 5 (Barrio Viejo):
- Fila superior: Grisalla de empaste en pose copiada del cartel del mundo 5 (Fachada).
- Fila intermedia: Óleo nocturno con la paleta principal de cada signo (ConstruirMundo5.Datos.cs) en gesto propio.
- Fila inferior: Óleo nocturno en vista girada (espaldas y tres cuartos) con paleta alternativa en la clave.
Los cinco personajes del carnaval/fiesta aparecen sin máscara modelada (frente despejada con ApoyoMascara).
"""

import math
import os
import sys
import bpy

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m5 import (
    CARPETA_CAPTURAS,
    limpiar_escena,
    aplicar_pose_armadura,
    hornear_malla_posada,
    crear_material_empaste_oleo,
)
import importlib.util
from poses_m5 import POSE_CARTEL_MUNDO5, GESTOS_MUNDO5, GRAVEDAD_M5

_spec = importlib.util.spec_from_file_location("siluetas_m5", os.path.join(DIR_ACTUAL, "siluetas.py"))
_mod_sil = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_mod_sil)
ELENCO_M5 = _mod_sil.ELENCO_M5

# Paletas exactas tomadas de Assets/PortSemblant/Editor/Mundos/ConstruirMundo5.Datos.cs.
PALETA_HABITANTES = [
    (0.96, 0.66, 0.20),  # 0 ámbar luminoso
    (0.14, 0.46, 0.56),  # 1 azul petróleo vivo
    (0.88, 0.54, 0.58),  # 2 rosa sucio cálido
    (0.80, 0.68, 0.52),  # 3 ocre cálido
]
PALETA_FIESTA = [
    (0.94, 0.22, 0.20),  # 0 rojo fiesta luminoso
    (0.14, 0.74, 0.76),  # 1 turquesa vibrante
    (0.99, 0.95, 0.84),  # 2 blanco cálido
    (0.86, 0.56, 0.42),  # 3 terracota cálida
]
PALETA_UMBRAL = [
    (0.88, 0.54, 0.20),  # 0 naranja óleo
    (0.16, 0.42, 0.56),  # 1 azul nocturno
    (0.95, 0.78, 0.44),  # 2 ámbar farol
    (0.70, 0.60, 0.50),  # 3 piedra cálida
]
PALETA_CARNAVAL = [
    (0.92, 0.34, 0.24),  # 0 carmín cálido
    (0.16, 0.68, 0.72),  # 1 turquesa noche
    (0.98, 0.82, 0.30),  # 2 dorado farol
    (0.82, 0.66, 0.52),  # 3 arena nocturna
]
PALETA_RELECTURA = [
    (0.86, 0.28, 0.34),  # 0 carmín taller
    (0.16, 0.52, 0.48),  # 1 verde marino
    (0.96, 0.88, 0.70),  # 2 marfil cálido
    (0.76, 0.66, 0.56),  # 3 lino nocturno
]

# Valores de grisalla y pigmento por ranura (sincronizados con ConstruirPersonajesMundo5.cs):
# [Mat_PrendaPrincipal, Mat_PrendaSecundaria, Mat_Cuerpo, Mat_Oscuro, Mat_Tinta, Mat_Objeto]
# Mat_Cuerpo usa valores medios variados en grisalla (0,38 a 0,62) y pigmento pleno de la paleta,
# siempre distinto de la ropa contigua y variado entre personas (sin caras en blanco papel).
ACABADOS_M5 = {
    "quienes-habitan":      (PALETA_HABITANTES, PALETA_FIESTA,     [(0.64, 0), (0.44, 3), (0.44, 1), (0.18, 1), (0.04, 1), (0.88, 2)]),
    "fiesta-calle":         (PALETA_FIESTA,     PALETA_HABITANTES, [(0.56, 0), (0.48, 1), (0.42, 3), (0.18, 0), (0.04, 1), (0.90, 2)]),
    "habitante-vecino":     (PALETA_HABITANTES, PALETA_FIESTA,     [(0.50, 1), (0.44, 3), (0.62, 2), (0.20, 1), (0.04, 1), (0.86, 0)]),
    "fiesta-vecino":        (PALETA_FIESTA,     PALETA_HABITANTES, [(0.58, 1), (0.44, 2), (0.38, 0), (0.16, 0), (0.04, 1), (0.84, 3)]),
    "comparsa-improvisa":   (PALETA_CARNAVAL,   PALETA_FIESTA,     [(0.58, 0), (0.48, 1), (0.54, 2), (0.18, 1), (0.04, 1), (0.86, 3)]),
    "comparsa-vecino-b":    (PALETA_CARNAVAL,   PALETA_FIESTA,     [(0.46, 1), (0.66, 2), (0.40, 0), (0.18, 0), (0.04, 1), (0.82, 3)]),
    "comparsa-vecino-c":    (PALETA_CARNAVAL,   PALETA_FIESTA,     [(0.64, 2), (0.46, 0), (0.48, 1), (0.18, 1), (0.04, 1), (0.86, 3)]),
    "vecina-fachada":       (PALETA_UMBRAL,     PALETA_HABITANTES, [(0.50, 1), (0.66, 0), (0.58, 2), (0.18, 1), (0.04, 1), (0.82, 3)]),
    "vendedora-barrio":     (PALETA_RELECTURA,  PALETA_HABITANTES, [(0.54, 0), (0.72, 2), (0.42, 1), (0.18, 1), (0.04, 1), (0.82, 3)]),
    "vecina-ya-vivia-aqui": (PALETA_HABITANTES, PALETA_UMBRAL,     [(0.62, 2), (0.44, 1), (0.52, 0), (0.18, 1), (0.04, 1), (0.86, 3)]),
}


def renderizar_lamina_m5(ruta_salida):
    mallas_guardadas = []
    for id_p, _, _, mod, ang in ELENCO_M5:
        arm, malla = mod.construir(exportar=False)
        gd, gi = GRAVEDAD_M5.get(id_p, (0.0, 0.0))

        aplicar_pose_armadura(arm, POSE_CARTEL_MUNDO5, gd, gi)
        cop_c = hornear_malla_posada(arm, malla, id_p + "_Coopt")
        vc = [tuple(v.co) for v in cop_c.data.vertices]
        fc = [tuple(p.vertices) for p in cop_c.data.polygons]
        mc = [p.material_index for p in cop_c.data.polygons]

        aplicar_pose_armadura(arm, GESTOS_MUNDO5[id_p], gd, gi)
        cop_p = hornear_malla_posada(arm, malla, id_p + "_Prop")
        vp = [tuple(v.co) for v in cop_p.data.vertices]
        fp = [tuple(p.vertices) for p in cop_p.data.polygons]
        mp = [p.material_index for p in cop_p.data.polygons]

        mallas_guardadas.append((id_p, vc, fc, mc, vp, fp, mp, ang))

    limpiar_escena()
    escena = bpy.context.scene
    escena.render.engine = "CYCLES"
    escena.cycles.device = "CPU"
    escena.cycles.samples = 12
    escena.cycles.use_denoising = False
    escena.render.resolution_x = 2800
    escena.render.resolution_y = 1580
    escena.render.resolution_percentage = 100
    escena.render.image_settings.file_format = "PNG"
    escena.view_settings.view_transform = "Standard"

    # Fondo nocturno azulado suave del Barrio Viejo para que el empaste y el óleo luminoso respiren.
    mundo = bpy.data.worlds.new("NocheBarrio")
    escena.world = mundo
    mundo.use_nodes = True
    nw = mundo.node_tree.nodes
    nw.clear()
    bg = nw.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (0.157, 0.173, 0.212, 1.0)
    bg.inputs["Strength"].default_value = 1.0
    out_w = nw.new("ShaderNodeOutputWorld")
    mundo.node_tree.links.new(bg.outputs["Background"], out_w.inputs["Surface"])

    def instanciar(nombre, verts, faces, mat_indices, paleta, tabla, fuerza_color, loc, rot_z_deg, escala=0.94):
        me = bpy.data.meshes.new(nombre)
        me.from_pydata(verts, [], faces)
        for idx_s, (val, pig) in enumerate(tabla):
            col = paleta[pig] if fuerza_color > 0.01 else None
            # Cuerpo (ranura 2) toma pigmento pleno de la paleta igual que la ropa (solo tinta 4 queda en negro).
            f_slot = 0.0 if idx_s == 4 else fuerza_color
            me.materials.append(crear_material_empaste_oleo(f"{nombre}_M{idx_s}", val, col, f_slot))
        for p, m_i in zip(me.polygons, mat_indices):
            p.material_index = min(m_i, len(tabla) - 1)
            p.use_smooth = True
        me.update()
        obj = bpy.data.objects.new(nombre, me)
        escena.collection.objects.link(obj)
        obj.location = loc
        obj.rotation_euler = (0.0, 0.0, math.radians(rot_z_deg))
        obj.scale = (escala, escala, escala)
        return obj

    paso = 2.02
    x0 = -paso * 4.5
    for i, (id_p, vc, fc, mc, vp, fp, mp, ang) in enumerate(mallas_guardadas):
        pal_a, pal_b, tabla = ACABADOS_M5[id_p]
        x = x0 + i * paso
        # Fila 1: Grisalla de empaste en pose copiada (Fachada).
        instanciar(id_p + "_gris", vc, fc, mc, pal_a, tabla, 0.0, (x, 0.0, 6.45), 10.0)
        # Fila 2: Óleo nocturno principal en gesto propio (3/4 frontal).
        instanciar(id_p + "_col", vp, fp, mp, pal_a, tabla, 0.92, (x, 0.0, 3.45), ang)
        # Fila 3: Vista girada (espalda / perfil) con paleta alternativa donde aplica.
        ang_g = 152.0 if i in (0, 2, 5, 7, 9) else -135.0
        instanciar(id_p + "_alt", vp, fp, mp, pal_b, tabla, 0.90, (x, 0.0, 0.55), ang_g, escala=0.88)

    cam_data = bpy.data.cameras.new("Camara")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 21.4
    cam_obj = bpy.data.objects.new("Camara", cam_data)
    escena.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -12.0, 4.55)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    escena.camera = cam_obj

    os.makedirs(os.path.dirname(os.path.abspath(ruta_salida)), exist_ok=True)
    escena.render.filepath = os.path.abspath(ruta_salida)
    bpy.ops.render.render(write_still=True)
    print(f"[Port-Semblant] Lámina pintada Mundo 5 guardada en {ruta_salida}")


if __name__ == "__main__":
    salida = sys.argv[sys.argv.index("--salida") + 1] if "--salida" in sys.argv else os.path.join(CARPETA_CAPTURAS, "personajes-mundo5-lamina.png")
    renderizar_lamina_m5(salida)
