"""
Lámina en grisalla y acrílico denso de los 17 habitantes del Mundo 4 (Ciudad Alta):
- Fila superior de cada bloque: Grisalla en pose copiada del cartel del mundo 4 (Estatua).
- Fila inferior de cada bloque: Acrílico denso con la paleta real de su signo (ConstruirMundo4.Datos.cs) en gesto propio.
Sin color de piel propio: todo cuerpo se tiñe solo por la paleta de la zona y el valor de la prenda.
"""

import math
import os
import sys
import bpy

DIR_ACTUAL = os.path.dirname(os.path.abspath(__file__))
if DIR_ACTUAL not in sys.path:
    sys.path.insert(0, DIR_ACTUAL)

from comun_m4 import (
    CARPETA_CAPTURAS,
    limpiar_escena,
    aplicar_pose_armadura,
    hornear_malla_posada,
    crear_material_pintado_bandas,
)
import importlib.util
from poses_m4 import POSE_CARTEL_MUNDO4, GESTOS_MUNDO4, GRAVEDAD_M4

_spec = importlib.util.spec_from_file_location("siluetas_m4", os.path.join(DIR_ACTUAL, "siluetas.py"))
_mod_sil = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_mod_sil)
ELENCO_M4 = _mod_sil.ELENCO_M4

# Paletas exactas tomadas de Assets/PortSemblant/Editor/Mundos/ConstruirMundo4.Datos.cs.
PALETA_BIBLIOTECA = [
    (0.82, 0.06, 0.18),  # 0 granate carmín
    (1.00, 0.76, 0.10),  # 1 oro vivo de archivo
    (0.10, 0.26, 0.86),  # 2 azul noche ultramar
    (0.96, 0.90, 0.76),  # 3 vitela cálida
]
PALETA_PLAZA = [
    (1.00, 0.34, 0.04),  # 0 naranja cadmio puro
    (0.95, 0.06, 0.56),  # 1 magenta pintado
    (0.04, 0.82, 0.70),  # 2 verde agua vibrante
    (0.97, 0.88, 0.74),  # 3 cal soleada
]
PALETA_GRUA = [
    (0.94, 0.18, 0.08),  # 0 rojo minio vivo
    (0.06, 0.64, 0.80),  # 1 azul puerto limpio
    (1.00, 0.78, 0.10),  # 2 latón luminoso
    (0.95, 0.89, 0.78),  # 3 piedra tibia clara
]
PALETA_BANCO = [
    (0.96, 0.24, 0.12),  # 0 bermellón terracota
    (1.00, 0.76, 0.08),  # 1 amarillo cadmio dorado
    (0.08, 0.42, 0.90),  # 2 azul cobalto intenso
    (0.97, 0.91, 0.78),  # 3 crema luminoso
]
PALETA_CAJA = [
    (0.90, 0.18, 0.14),  # 0 carmín caña y melaza
    (0.06, 0.72, 0.56),  # 1 verde salino limpio
    (1.00, 0.76, 0.10),  # 2 caña dorada
    (0.96, 0.90, 0.78),  # 3 arpillera clara
]

# Valores de grisalla y pigmento por ranura (sincronizados con ConstruirPersonajesMundo4.cs):
# [Mat_PrendaPrincipal, Mat_PrendaSecundaria, Mat_Cuerpo, Mat_Oscuro, Mat_Tinta, Mat_Objeto]
# Mat_Cuerpo usa valores medios variados en grisalla (0,38 a 0,66) y pigmento pleno de la paleta,
# siempre distinto de la ropa contigua y variado entre personas (sin caras en blanco papel).
ACABADOS_M4 = {
    "quien-cuida-biblioteca": (PALETA_BIBLIOTECA, [(0.44, 0), (0.66, 3), (0.54, 1), (0.18, 2), (0.04, 2), (0.76, 2)]),
    "quien-canta-plaza":      (PALETA_PLAZA,      [(0.64, 0), (0.44, 3), (0.38, 2), (0.16, 1), (0.04, 1), (0.78, 1)]),
    "respaldo-port-semblant": (PALETA_BIBLIOTECA, [(0.42, 2), (0.74, 3), (0.62, 0), (0.18, 2), (0.04, 2), (0.80, 1)]),
    "respaldo-la-otra-orilla":(PALETA_PLAZA,      [(0.58, 1), (0.46, 2), (0.46, 0), (0.18, 2), (0.04, 2), (0.82, 3)]),
    "quien-mantiene-grua":    (PALETA_GRUA,       [(0.42, 1), (0.72, 3), (0.40, 0), (0.16, 1), (0.04, 1), (0.82, 2)]),
    "trabajador-grua-a":      (PALETA_GRUA,       [(0.56, 0), (0.44, 3), (0.52, 1), (0.18, 1), (0.04, 1), (0.84, 2)]),
    "trabajador-grua-b":      (PALETA_GRUA,       [(0.64, 2), (0.42, 1), (0.48, 0), (0.18, 1), (0.04, 1), (0.78, 3)]),
    "quien-usa-banco":        (PALETA_BANCO,      [(0.58, 0), (0.46, 2), (0.56, 1), (0.20, 2), (0.04, 2), (0.78, 3)]),
    "respaldo-placa-banco":   (PALETA_BANCO,      [(0.44, 2), (0.72, 3), (0.44, 0), (0.18, 2), (0.04, 2), (0.82, 1)]),
    "respaldo-nombre-banco":  (PALETA_BANCO,      [(0.66, 1), (0.44, 3), (0.40, 2), (0.18, 0), (0.04, 2), (0.78, 0)]),
    "quien-anota-caja":       (PALETA_CAJA,       [(0.54, 1), (0.72, 3), (0.50, 2), (0.18, 0), (0.04, 1), (0.82, 0)]),
    "respaldo-sello-aduana":  (PALETA_CAJA,       [(0.46, 0), (0.40, 3), (0.60, 1), (0.18, 0), (0.04, 0), (0.82, 2)]),
    "respaldo-sello-carga":   (PALETA_CAJA,       [(0.64, 2), (0.42, 1), (0.38, 0), (0.16, 0), (0.04, 0), (0.78, 3)]),
    "ambiente-manda-a":       (PALETA_PLAZA,      [(0.56, 1), (0.42, 0), (0.52, 2), (0.18, 1), (0.04, 2), (0.84, 3)]),
    "ambiente-manda-b":       (PALETA_BIBLIOTECA, [(0.48, 2), (0.40, 0), (0.66, 1), (0.18, 2), (0.04, 2), (0.80, 3)]),
    "ambiente-lector-bib":    (PALETA_BIBLIOTECA, [(0.64, 1), (0.44, 3), (0.42, 2), (0.18, 0), (0.04, 2), (0.80, 0)]),
    "ambiente-vecino-quiosco":(PALETA_PLAZA,      [(0.52, 2), (0.44, 0), (0.62, 1), (0.18, 1), (0.04, 2), (0.82, 3)]),
}


def renderizar_lamina_m4(ruta_salida):
    mallas_guardadas = []
    for id_p, _, _, mod, ang in ELENCO_M4:
        arm, malla = mod.construir(exportar=False)
        gd, gi = GRAVEDAD_M4.get(id_p, (0.0, 0.0))

        aplicar_pose_armadura(arm, POSE_CARTEL_MUNDO4, gd, gi)
        cop_c = hornear_malla_posada(arm, malla, id_p + "_Coopt")
        vc = [tuple(v.co) for v in cop_c.data.vertices]
        fc = [tuple(p.vertices) for p in cop_c.data.polygons]
        mc = [p.material_index for p in cop_c.data.polygons]

        aplicar_pose_armadura(arm, GESTOS_MUNDO4[id_p], gd, gi)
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
    escena.render.resolution_y = 1860
    escena.render.resolution_percentage = 100
    escena.render.image_settings.file_format = "PNG"
    escena.view_settings.view_transform = "Standard"

    mundo = bpy.data.worlds.new("PapelAtardecer")
    escena.world = mundo
    mundo.use_nodes = True
    nw = mundo.node_tree.nodes
    nw.clear()
    bg = nw.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (0.918, 0.894, 0.851, 1.0)
    bg.inputs["Strength"].default_value = 1.0
    out_w = nw.new("ShaderNodeOutputWorld")
    mundo.node_tree.links.new(bg.outputs["Background"], out_w.inputs["Surface"])

    def instanciar(nombre, verts, faces, mat_indices, paleta, tabla, fuerza_color, loc, rot_z_deg, escala=0.96):
        me = bpy.data.meshes.new(nombre)
        me.from_pydata(verts, [], faces)
        for idx_s, (val, pig) in enumerate(tabla):
            col = paleta[pig] if fuerza_color > 0.01 else None
            # Cuerpo (ranura 2) toma pigmento pleno de la paleta igual que la ropa (solo tinta 4 queda en negro).
            f_slot = 0.0 if idx_s == 4 else fuerza_color
            me.materials.append(crear_material_pintado_bandas(f"{nombre}_M{idx_s}", val, col, f_slot))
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

    paso_b1 = 1.94
    x0_b1 = -paso_b1 * 4.0
    for i in range(9):
        id_p, vc, fc, mc, vp, fp, mp, ang = mallas_guardadas[i]
        paleta, tabla = ACABADOS_M4[id_p]
        x = x0_b1 + i * paso_b1
        instanciar(id_p + "_gris", vc, fc, mc, paleta, tabla, 0.0, (x, 0.0, 9.75), 14.0)
        instanciar(id_p + "_col", vp, fp, mp, paleta, tabla, 0.92, (x, 0.0, 6.95), ang)

    paso_b2 = 2.06
    x0_b2 = -paso_b2 * 3.5
    for k in range(8):
        idx = 9 + k
        id_p, vc, fc, mc, vp, fp, mp, ang = mallas_guardadas[idx]
        paleta, tabla = ACABADOS_M4[id_p]
        x = x0_b2 + k * paso_b2
        instanciar(id_p + "_gris", vc, fc, mc, paleta, tabla, 0.0, (x, 0.0, 3.85), 14.0)
        instanciar(id_p + "_col", vp, fp, mp, paleta, tabla, 0.92, (x, 0.0, 1.05), ang)

    cam_data = bpy.data.cameras.new("Camara")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 18.8
    cam_obj = bpy.data.objects.new("Camara", cam_data)
    escena.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -12.0, 5.65)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    escena.camera = cam_obj

    os.makedirs(os.path.dirname(os.path.abspath(ruta_salida)), exist_ok=True)
    escena.render.filepath = os.path.abspath(ruta_salida)
    bpy.ops.render.render(write_still=True)
    print(f"[Port-Semblant] Lámina pintada Mundo 4 guardada en {ruta_salida}")


if __name__ == "__main__":
    salida = sys.argv[sys.argv.index("--salida") + 1] if "--salida" in sys.argv else os.path.join(CARPETA_CAPTURAS, "personajes-mundo4-lamina.png")
    renderizar_lamina_m4(salida)
