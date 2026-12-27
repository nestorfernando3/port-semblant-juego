"""
Renderiza la lámina de estudio del Mundo 2 (Almacenes del muelle) desde los 9 FBX finales:
- Fila superior: Grisalla en pose copiada del cartel («Mercancía»).
- Fila central:  Grisalla en gesto propio de oficio.
- Fila inferior: Color pintado con las paletas reales del Mundo 2 (sin color de piel) en gesto propio.

Salida por defecto: Capturas/personajes-mundo2-lamina.png
"""

import math
import os
import sys
import bpy

DIR_M2 = os.path.dirname(os.path.abspath(__file__))
if DIR_M2 not in sys.path:
    sys.path.insert(0, DIR_M2)

from comun_m2 import (
    limpiar_escena,
    aplicar_pose_armadura,
    CARPETA_FBX_M2,
    CARPETA_CAPTURAS,
)
from poses_m2 import CATALOGO_M2, pose_copiada_m2

# Paletas exactas de ConstruirMundo2.Datos.cs (4 pigmentos por zona).
PALETAS_M2 = [
    [(0.18, 0.46, 0.24), (0.72, 0.27, 0.17), (0.38, 0.62, 0.22), (0.84, 0.72, 0.56)],  # quien-cultiva
    [(0.14, 0.24, 0.56), (0.86, 0.81, 0.70), (0.72, 0.30, 0.15), (0.48, 0.54, 0.66)],  # quien-carga
    [(0.20, 0.44, 0.50), (0.76, 0.56, 0.28), (0.74, 0.30, 0.20), (0.86, 0.82, 0.72)],  # quien-repinta
    [(0.36, 0.62, 0.64), (0.58, 0.28, 0.16), (0.78, 0.30, 0.18), (0.86, 0.79, 0.66)],  # quien-estiba-cajas
    [(0.42, 0.72, 0.82), (0.24, 0.42, 0.64), (0.16, 0.34, 0.62), (0.84, 0.90, 0.94)],  # quien-cuida-frigorifico
    [(0.20, 0.44, 0.50), (0.76, 0.56, 0.28), (0.74, 0.30, 0.20), (0.86, 0.82, 0.72)],  # habitante-inventario
    [(0.14, 0.24, 0.56), (0.86, 0.81, 0.70), (0.72, 0.30, 0.15), (0.48, 0.54, 0.66)],  # amb-canal
    [(0.36, 0.62, 0.64), (0.58, 0.28, 0.16), (0.78, 0.30, 0.18), (0.86, 0.79, 0.66)],  # amb-muelle-este
    [(0.18, 0.46, 0.24), (0.72, 0.27, 0.17), (0.38, 0.62, 0.22), (0.84, 0.72, 0.56)],  # amb-mesa-origen
]

# Mismos pares (valor, pigmento) que ConstruirPersonajesMundo2.cs para las 6 ranuras.
# Ranura 2 (Cuerpo = cara, cuello, manos): valores medios variados en grisalla (0,42 a 0,60) y
# pigmento cromático real de la paleta distinto del de la ropa contigua (nunca blanco papel).
ACABADOS_M2 = [
    [(0.48, 0), (0.62, 3), (0.46, 1), (0.16, 0), (0.04, 3), (0.66, 2)],
    [(0.62, 1), (0.32, 0), (0.42, 2), (0.15, 0), (0.04, 3), (0.54, 3)],
    [(0.42, 0), (0.72, 3), (0.56, 1), (0.16, 0), (0.04, 3), (0.58, 2)],
    [(0.50, 2), (0.68, 3), (0.44, 0), (0.15, 1), (0.04, 3), (0.38, 1)],
    [(0.36, 1), (0.68, 3), (0.58, 0), (0.16, 2), (0.04, 3), (0.72, 3)],
    [(0.70, 3), (0.36, 0), (0.48, 2), (0.16, 0), (0.04, 3), (0.62, 1)],
    [(0.36, 0), (0.58, 2), (0.54, 3), (0.15, 0), (0.04, 3), (0.72, 1)],
    [(0.54, 0), (0.66, 3), (0.42, 1), (0.15, 1), (0.04, 3), (0.52, 2)],
    [(0.46, 1), (0.68, 3), (0.60, 2), (0.15, 0), (0.04, 3), (0.44, 0)],
]


def srgb_a_lineal(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def crear_material_aguada(nombre, rgb_srgb, es_tinta=False):
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    nodos = mat.node_tree.nodes
    enlaces = mat.node_tree.links
    nodos.clear()

    out = nodos.new("ShaderNodeOutputMaterial")
    r, g, b = (srgb_a_lineal(x) for x in rgb_srgb)

    if es_tinta:
        em = nodos.new("ShaderNodeEmission")
        em.inputs["Color"].default_value = (0.012, 0.012, 0.016, 1.0)
        em.inputs["Strength"].default_value = 1.0
        enlaces.new(em.outputs["Emission"], out.inputs["Surface"])
        return mat

    # Base mate de acuarela con borde suave de tinta en silueta (LayerWeight -> Mix).
    dif = nodos.new("ShaderNodeBsdfDiffuse")
    dif.inputs["Color"].default_value = (r, g, b, 1.0)
    dif.inputs["Roughness"].default_value = 0.92

    tinta = nodos.new("ShaderNodeBsdfDiffuse")
    tinta.inputs["Color"].default_value = (0.025, 0.024, 0.028, 1.0)
    tinta.inputs["Roughness"].default_value = 1.0

    lw = nodos.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.24
    ramp = nodos.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.56
    ramp.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1.0)
    ramp.color_ramp.elements[1].position = 0.78
    ramp.color_ramp.elements[1].color = (0.72, 0.72, 0.72, 1.0)

    mix = nodos.new("ShaderNodeMixShader")
    enlaces.new(lw.outputs["Facing"], ramp.inputs["Fac"])
    enlaces.new(ramp.outputs["Color"], mix.inputs["Fac"])
    enlaces.new(dif.outputs["BSDF"], mix.inputs[1])
    enlaces.new(tinta.outputs["BSDF"], mix.inputs[2])
    enlaces.new(mix.outputs["Shader"], out.inputs["Surface"])
    return mat


def asignar_materiales_personaje(malla, idx, con_color):
    acabado = ACABADOS_M2[idx]
    paleta = PALETAS_M2[idx]
    nuevos = []
    for ranura_i, (valor, pig) in enumerate(acabado):
        es_tinta = ranura_i == 4
        if con_color and not es_tinta:
            pr, pg, pb = paleta[pig]
            # Mezcla el pigmento con el valor tonal igual que Grisalla.shader (sin saturar oscuros).
            lum_p = 0.299 * pr + 0.587 * pg + 0.114 * pb
            escala = max(0.25, min(1.55, valor / max(lum_p, 0.18)))
            mezcla = 0.78 if valor > 0.22 else 0.45
            rgb = (
                min(0.95, valor * (1.0 - mezcla) + pr * escala * mezcla),
                min(0.95, valor * (1.0 - mezcla) + pg * escala * mezcla),
                min(0.95, valor * (1.0 - mezcla) + pb * escala * mezcla),
            )
        else:
            # Grisalla cálida de papel-aguada.
            rgb = (min(0.95, valor * 1.03), min(0.94, valor * 1.01), min(0.92, valor * 0.97))
        nuevos.append(crear_material_aguada(f"M2_{idx}_{ranura_i}_{int(con_color)}", rgb, es_tinta=es_tinta))

    # Reemplaza IN PLACE (nunca .clear(), que reinicia material_index de las caras a 0 en Blender 4.2!).
    for i in range(len(malla.data.materials)):
        m = malla.data.materials[i]
        n = m.name if m else ""
        if "PrendaPrincipal" in n:
            malla.data.materials[i] = nuevos[0]
        elif "PrendaSecundaria" in n:
            malla.data.materials[i] = nuevos[1]
        elif "Cuerpo" in n:
            malla.data.materials[i] = nuevos[2]
        elif "Oscuro" in n:
            malla.data.materials[i] = nuevos[3]
        elif "Tinta" in n:
            malla.data.materials[i] = nuevos[4]
        elif "Objeto" in n:
            malla.data.materials[i] = nuevos[5]
        else:
            malla.data.materials[i] = nuevos[min(i, 5)]


def cargar_fbx(idx):
    ruta = os.path.join(CARPETA_FBX_M2, CATALOGO_M2[idx]["archivo"] + ".fbx")
    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=ruta)
    nuevos = [o for o in bpy.data.objects if o not in antes]
    arm = next(o for o in nuevos if o.type == "ARMATURE")
    malla = next(o for o in nuevos if o.type == "MESH")
    return arm, malla


def renderizar_lamina(ruta_salida):
    limpiar_escena()
    escena = bpy.context.scene
    escena.render.engine = "CYCLES"
    escena.cycles.device = "CPU"
    escena.cycles.samples = 24
    escena.cycles.use_denoising = False
    escena.render.resolution_x = 2800
    escena.render.resolution_y = 1750
    escena.render.resolution_percentage = 100
    escena.render.image_settings.file_format = "PNG"
    escena.view_settings.view_transform = "Standard"

    # Papel cálido de aguada de fondo.
    mundo = bpy.data.worlds.new("PapelM2")
    escena.world = mundo
    mundo.use_nodes = True
    nw = mundo.node_tree.nodes
    ew = mundo.node_tree.links
    nw.clear()
    bg = nw.new("ShaderNodeBackground")
    bg.inputs["Color"].default_value = (srgb_a_lineal(0.94), srgb_a_lineal(0.92), srgb_a_lineal(0.87), 1.0)
    bg.inputs["Strength"].default_value = 0.85
    out_w = nw.new("ShaderNodeOutputWorld")
    ew.new(bg.outputs["Background"], out_w.inputs["Surface"])

    # Luz de media mañana (lateral alta cálida + contra suave).
    sol_d = bpy.data.lights.new("SolM2", type="SUN")
    sol_d.energy = 2.6
    sol_d.angle = math.radians(12.0)
    sol = bpy.data.objects.new("SolM2", sol_d)
    escena.collection.objects.link(sol)
    sol.rotation_euler = (math.radians(48.0), math.radians(-12.0), math.radians(-36.0))

    relleno_d = bpy.data.lights.new("RellenoM2", type="SUN")
    relleno_d.energy = 0.75
    relleno_d.angle = math.radians(35.0)
    relleno = bpy.data.objects.new("RellenoM2", relleno_d)
    escena.collection.objects.link(relleno)
    relleno.rotation_euler = (math.radians(65.0), 0.0, math.radians(145.0))

    pose_coop = pose_copiada_m2()
    paso_x = 2.25
    x0 = -paso_x * 4.0
    angulos_propia = [38.0, 22.0, -24.0, 32.0, 24.0, 28.0, 26.0, 24.0, 30.0]

    # Fila 1 (arriba): Grisalla · Pose copiada («Mercancía»).
    for idx, ficha in enumerate(CATALOGO_M2):
        arm, malla = cargar_fbx(idx)
        asignar_materiales_personaje(malla, idx, con_color=False)
        aplicar_pose_armadura(arm, pose_coop, grav_d=ficha["grav_d"] * 0.3, grav_i=ficha["grav_i"] * 0.3)
        arm.location = (x0 + idx * paso_x, 0.0, 3.85)
        arm.rotation_euler = (0.0, 0.0, math.radians(14.0))
        arm.scale = (0.94, 0.94, 0.94)

    # Fila 2 (centro): Grisalla · Gesto propio.
    for idx, ficha in enumerate(CATALOGO_M2):
        arm, malla = cargar_fbx(idx)
        asignar_materiales_personaje(malla, idx, con_color=False)
        aplicar_pose_armadura(arm, ficha["pose_propia"], grav_d=ficha["grav_d"], grav_i=ficha["grav_i"])
        arm.location = (x0 + idx * paso_x, 0.0, 0.65)
        arm.rotation_euler = (0.0, 0.0, math.radians(angulos_propia[idx]))

    # Fila 3 (abajo): Color pintado (paletas reales del Mundo 2) · Gesto propio.
    for idx, ficha in enumerate(CATALOGO_M2):
        arm, malla = cargar_fbx(idx)
        asignar_materiales_personaje(malla, idx, con_color=True)
        aplicar_pose_armadura(arm, ficha["pose_propia"], grav_d=ficha["grav_d"], grav_i=ficha["grav_i"])
        arm.location = (x0 + idx * paso_x, 0.0, -2.55)
        arm.rotation_euler = (0.0, 0.0, math.radians(angulos_propia[idx]))

    cam_data = bpy.data.cameras.new("CamaraLaminaM2")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 21.8
    cam_obj = bpy.data.objects.new("CamaraLaminaM2", cam_data)
    escena.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, -14.0, 1.80)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    escena.camera = cam_obj

    os.makedirs(os.path.dirname(os.path.abspath(ruta_salida)), exist_ok=True)
    escena.render.filepath = os.path.abspath(ruta_salida)
    bpy.ops.render.render(write_still=True)
    print(f"[Port-Semblant] Lámina Mundo 2 guardada en {ruta_salida}")


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ruta = os.path.join(CARPETA_CAPTURAS, "personajes-mundo2-lamina.png")
    if "--salida" in argv:
        ruta = argv[argv.index("--salida") + 1]
    renderizar_lamina(ruta)
