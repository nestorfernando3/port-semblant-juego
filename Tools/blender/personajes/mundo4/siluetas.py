"""
Lámina de siluetas en negro de los 17 habitantes del Mundo 4 (Ciudad Alta):
muestra cada persona en pose copiada del cartel (Estatua) y en gesto propio (3/4 + escala a 15 m).
Genera primero una copia sin nombres (para crítica independiente) y la lámina final en Capturas/.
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
    crear_material_silueta_negra,
)
from poses_m4 import POSE_CARTEL_MUNDO4, GESTOS_MUNDO4

import m4_quien_cuida_biblioteca
import m4_quien_canta_plaza
import m4_respaldo_port_semblant
import m4_respaldo_la_otra_orilla
import m4_quien_mantiene_grua
import m4_trabajador_grua_a
import m4_trabajador_grua_b
import m4_quien_usa_banco
import m4_respaldo_placa_banco
import m4_respaldo_nombre_banco
import m4_quien_anota_caja
import m4_respaldo_sello_aduana
import m4_respaldo_sello_carga
import m4_ambiente_manda_a
import m4_ambiente_manda_b
import m4_ambiente_lector_bib
import m4_ambiente_vecino_quiosco

# Orden: primero el signo clave, luego desarrollo, umbral, relectura y ambiente.
ELENCO_M4 = [
    ("quien-cuida-biblioteca", "1. Cuida biblioteca", "1,96 m · Clave", m4_quien_cuida_biblioteca, 20.0),
    ("quien-canta-plaza", "2. Canta en plaza", "1,66 m · Clave", m4_quien_canta_plaza, -18.0),
    ("respaldo-port-semblant", "3. Resp. Port-Semblant", "1,84 m · Clave", m4_respaldo_port_semblant, 22.0),
    ("respaldo-la-otra-orilla", "4. Resp. Otra Orilla", "1,56 m · Clave", m4_respaldo_la_otra_orilla, -22.0),
    ("quien-mantiene-grua", "5. Mantiene grúa", "1,74 m · Grúa", m4_quien_mantiene_grua, 24.0),
    ("trabajador-grua-a", "6. Trabajador grúa A", "1,92 m · Grúa", m4_trabajador_grua_a, 18.0),
    ("trabajador-grua-b", "7. Trabajador grúa B", "1,54 m · Grúa", m4_trabajador_grua_b, 26.0),
    ("quien-usa-banco", "8. Usa el banco", "1,48 m · Umbral", m4_quien_usa_banco, 28.0),
    ("respaldo-placa-banco", "9. Resp. placa banco", "1,78 m · Umbral", m4_respaldo_placa_banco, -20.0),
    ("respaldo-nombre-banco", "10. Resp. Mirador", "1,88 m · Umbral", m4_respaldo_nombre_banco, -22.0),
    ("quien-anota-caja", "11. Anota la caja", "1,62 m · Relectura", m4_quien_anota_caja, 20.0),
    ("respaldo-sello-aduana", "12. Resp. aduana", "1,90 m · Relectura", m4_respaldo_sello_aduana, 24.0),
    ("respaldo-sello-carga", "13. Resp. carga", "1,60 m · Relectura", m4_respaldo_sello_carga, 26.0),
    ("ambiente-manda-a", "14. Mural manda A", "1,70 m · Ambiente", m4_ambiente_manda_a, -22.0),
    ("ambiente-manda-b", "15. Mural manda B", "1,98 m · Ambiente", m4_ambiente_manda_b, 24.0),
    ("ambiente-lector-bib", "16. Lector pórtico", "1,64 m · Ambiente", m4_ambiente_lector_bib, -24.0),
    ("ambiente-vecino-quiosco", "17. Vecino quiosco", "1,82 m · Ambiente", m4_ambiente_vecino_quiosco, -18.0),
]


def renderizar_siluetas_m4(ruta_salida):
    # Pre-horneamos las 17 mallas en pose copiada y gesto propio en una escena limpia acumulada.
    mallas_guardadas = []  # lista de (id_p, verts_coopt, faces_coopt, verts_prop, faces_prop, ang)
    for id_p, _, _, mod, ang in ELENCO_M4:
        arm, malla = mod.construir(exportar=False)
        from poses_m4 import GRAVEDAD_M4
        gd, gi = GRAVEDAD_M4.get(id_p, (0.0, 0.0))

        aplicar_pose_armadura(arm, POSE_CARTEL_MUNDO4, gd, gi)
        cop_c = hornear_malla_posada(arm, malla, id_p + "_Coopt")
        vc = [tuple(v.co) for v in cop_c.data.vertices]
        fc = [tuple(p.vertices) for p in cop_c.data.polygons]

        aplicar_pose_armadura(arm, GESTOS_MUNDO4[id_p], gd, gi)
        cop_p = hornear_malla_posada(arm, malla, id_p + "_Prop")
        vp = [tuple(v.co) for v in cop_p.data.vertices]
        fp = [tuple(p.vertices) for p in cop_p.data.polygons]

        mallas_guardadas.append((id_p, vc, fc, vp, fp, ang))

    # Escena de render limpia con los 17 cuerpos dispuestos en dos bloques (9 arriba + 8 abajo):
    # cada bloque muestra fila superior en pose copiada (Estatua) y fila inferior en gesto propio + tira a 15 m.
    limpiar_escena()
    escena = bpy.context.scene
    escena.render.engine = "CYCLES"
    escena.cycles.device = "CPU"
    escena.cycles.samples = 6
    escena.cycles.use_denoising = False
    res_x, res_y = 2800, 1960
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

    # Rejilla ortográfica: ancho = 18.6 m, alto = 18.6 * 1960 / 2800 = 13.02 m.
    # Filas Z:
    # Bloque 1 (1..9): Cooptada z = 9.95, Propia z = 7.20
    # Bloque 2 (10..17): Cooptada z = 4.10, Propia z = 1.35
    # Tira a 15 m (1..17 en escala 0.34): z = -0.35
    paso_b1 = 1.92
    x0_b1 = -paso_b1 * 4.0
    for i in range(9):
        id_p, vc, fc, vp, fp, ang = mallas_guardadas[i]
        x = x0_b1 + i * paso_b1
        instanciar(id_p + "_c", vc, fc, (x, 0.0, 9.80), 14.0, 0.96)
        instanciar(id_p + "_p", vp, fp, (x, 0.0, 7.05), ang, 0.96)

    paso_b2 = 2.04
    x0_b2 = -paso_b2 * 3.5
    for k in range(8):
        idx = 9 + k
        id_p, vc, fc, vp, fp, ang = mallas_guardadas[idx]
        x = x0_b2 + k * paso_b2
        instanciar(id_p + "_c", vc, fc, (x, 0.0, 3.95), 14.0, 0.96)
        instanciar(id_p + "_p", vp, fp, (x, 0.0, 1.20), ang, 0.96)

    # Tira inferior a quince metros: los 17 cuerpos seguidos en gesto propio.
    paso_15 = 1.00
    x0_15 = -paso_15 * 8.0
    for i in range(17):
        id_p, _, _, vp, fp, ang = mallas_guardadas[i]
        instanciar(id_p + "_15m", vp, fp, (x0_15 + i * paso_15, 0.0, -0.42), ang, 0.34)

    ortho_w = 18.6
    cam_z = 5.65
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
    print(f"[Port-Semblant] Siluetas Mundo 4 (sin rótulos) guardadas en {ruta_salida}")


if __name__ == "__main__":
    salida = sys.argv[sys.argv.index("--salida") + 1] if "--salida" in sys.argv else os.path.join(CARPETA_CAPTURAS, "personajes-mundo4-siluetas.png")
    renderizar_siluetas_m4(salida)
