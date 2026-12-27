"""
Lámina de siluetas en negro de los 10 habitantes del Mundo 5 (Barrio Viejo):
muestra cada persona en pose copiada del cartel del mundo 5 (Fachada) y en gesto propio
(3/4 + escala a 15 m). Los cinco del carnaval/fiesta aparecen sin máscara modelada (llevan ApoyoMascara).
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
    crear_material_silueta_negra,
)
from poses_m5 import POSE_CARTEL_MUNDO5, GESTOS_MUNDO5, GRAVEDAD_M5

import m5_quienes_habitan
import m5_fiesta_calle
import m5_habitante_vecino
import m5_fiesta_vecino
import m5_comparsa_improvisa
import m5_comparsa_vecino_b
import m5_comparsa_vecino_c
import m5_vecina_fachada
import m5_vendedora_barrio
import m5_vecina_ya_vivia_aqui

# Orden: primero el signo clave, después desarrollo (carnaval), umbral, relectura y ambiente.
ELENCO_M5 = [
    ("quienes-habitan", "1. Quienes habitan", "1,76 m · Clave", m5_quienes_habitan, 20.0),
    ("fiesta-calle", "2. Fiesta calle", "2,02 m · Clave (ApoyoMascara)", m5_fiesta_calle, -18.0),
    ("habitante-vecino", "3. Vecino balcón", "1,62 m · Clave", m5_habitante_vecino, 22.0),
    ("fiesta-vecino", "4. Músico tambor", "1,54 m · Clave (ApoyoMascara)", m5_fiesta_vecino, 24.0),
    ("comparsa-improvisa", "5. Tamborero", "1,58 m · Carnaval (ApoyoMascara)", m5_comparsa_improvisa, 22.0),
    ("comparsa-vecino-b", "6. Vecino tarima", "1,94 m · Carnaval (ApoyoMascara)", m5_comparsa_vecino_b, -22.0),
    ("comparsa-vecino-c", "7. Comparsa perchero", "1,49 m · Carnaval (ApoyoMascara)", m5_comparsa_vecino_c, -20.0),
    ("vecina-fachada", "8. Vecina fachada", "1,84 m · Umbral", m5_vecina_fachada, 22.0),
    ("vendedora-barrio", "9. Vendedora postal", "1,70 m · Relectura", m5_vendedora_barrio, 20.0),
    ("vecina-ya-vivia-aqui", "10. Ya vivía aquí", "1,66 m · Ambiente", m5_vecina_ya_vivia_aqui, 18.0),
]


def renderizar_siluetas_m5(ruta_salida):
    mallas_guardadas = []
    for id_p, _, _, mod, ang in ELENCO_M5:
        arm, malla = mod.construir(exportar=False)
        gd, gi = GRAVEDAD_M5.get(id_p, (0.0, 0.0))

        aplicar_pose_armadura(arm, POSE_CARTEL_MUNDO5, gd, gi)
        cop_c = hornear_malla_posada(arm, malla, id_p + "_Coopt")
        vc = [tuple(v.co) for v in cop_c.data.vertices]
        fc = [tuple(p.vertices) for p in cop_c.data.polygons]

        aplicar_pose_armadura(arm, GESTOS_MUNDO5[id_p], gd, gi)
        cop_p = hornear_malla_posada(arm, malla, id_p + "_Prop")
        vp = [tuple(v.co) for v in cop_p.data.vertices]
        fp = [tuple(p.vertices) for p in cop_p.data.polygons]

        mallas_guardadas.append((id_p, vc, fc, vp, fp, ang))

    limpiar_escena()
    escena = bpy.context.scene
    escena.render.engine = "CYCLES"
    escena.cycles.device = "CPU"
    escena.cycles.samples = 6
    escena.cycles.use_denoising = False
    res_x, res_y = 2800, 1520
    escena.render.resolution_x = res_x
    escena.render.resolution_y = res_y
    escena.render.resolution_percentage = 100
    escena.render.image_settings.file_format = "PNG"
    escena.view_settings.view_transform = "Standard"

    mundo = bpy.data.worlds.new("Papel")
    escena.world = mundo
    mundo.use_nodes = True
    nw = mundo.node_tree.nodes
    ew = mundo.node_tree.links
    nw.clear()
    bg = nw.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (0.94, 0.92, 0.87, 1.0)
    bg.inputs["Strength"].default_value = 1.0
    out_w = nw.new("ShaderNodeOutputWorld")
    ew.new(bg.outputs["Background"], out_w.inputs["Surface"])

    mat_negro = crear_material_silueta_negra()

    def instanciar(nombre, verts, faces, loc, rot_z_deg, escala=1.0):
        me = bpy.data.meshes.new(nombre)
        me.from_pydata(verts, [], faces)
        me.update()
        me.materials.append(mat_negro)
        obj = bpy.data.objects.new(nombre, me)
        escena.collection.objects.link(obj)
        obj.location = loc
        obj.rotation_euler = (0.0, 0.0, math.radians(rot_z_deg))
        obj.scale = (escala, escala, escala)
        return obj

    # 10 cuerpos en fila única generosa:
    # Fila 1 (arriba): Pose copiada del cartel del mundo 5 (Fachada), z = 6.25
    # Fila 2 (medio): Gesto propio de oficio, z = 3.10
    # Fila 3 (abajo izq): Perfiles/espaldas (escala 0.56), z = 0.72
    # Fila 3 (abajo der): Lectura a 15 metros (escala 0.32), z = 0.85
    paso = 2.02
    x0 = -paso * 4.5
    for i, (id_p, vc, fc, vp, fp, ang) in enumerate(mallas_guardadas):
        x = x0 + i * paso
        instanciar(id_p + "_c", vc, fc, (x, 0.0, 6.05), 10.0, 0.96)
        instanciar(id_p + "_p", vp, fp, (x, 0.0, 3.00), ang, 0.96)

    for i, (id_p, _, _, vp, fp, _) in enumerate(mallas_guardadas):
        ang_p = 170.0 if i in (0, 7) else 76.0
        instanciar(id_p + "_prof", vp, fp, (-9.45 + i * 1.06, 0.0, 0.72), ang_p, 0.52)

    for i, (id_p, _, _, vp, fp, ang) in enumerate(mallas_guardadas):
        instanciar(id_p + "_15m", vp, fp, (1.55 + i * 0.88, 0.0, 0.88), ang, 0.32)

    ortho_w = 21.4
    cam_z = 4.60
    cam_data = bpy.data.cameras.new("Camara")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = ortho_w
    cam_obj = bpy.data.objects.new("Camara", cam_data)
    escena.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -12.0, cam_z)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    escena.camera = cam_obj

    os.makedirs(os.path.dirname(os.path.abspath(ruta_salida)), exist_ok=True)
    escena.render.filepath = os.path.abspath(ruta_salida)
    bpy.ops.render.render(write_still=True)
    print(f"[Port-Semblant] Siluetas Mundo 5 (sin rótulos) guardadas en {ruta_salida}")


if __name__ == "__main__":
    salida = sys.argv[sys.argv.index("--salida") + 1] if "--salida" in sys.argv else os.path.join(CARPETA_CAPTURAS, "personajes-mundo5-siluetas.png")
    renderizar_siluetas_m5(salida)
