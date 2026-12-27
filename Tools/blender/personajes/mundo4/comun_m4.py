"""Utilidades compartidas para los 17 habitantes del Mundo 4 (Ciudad Alta)."""

import math
import os
import sys
import bpy
from mathutils import Vector, Matrix, Euler

DIR_MUNDO4 = os.path.dirname(os.path.abspath(__file__))
DIR_PERSONAJES = os.path.abspath(os.path.join(DIR_MUNDO4, ".."))
RAIZ_PROYECTO = os.path.abspath(os.path.join(DIR_MUNDO4, "..", "..", "..", ".."))
CARPETA_FBX_M4 = os.path.join(RAIZ_PROYECTO, "Assets", "PortSemblant", "Personajes", "Mundo4")
CARPETA_CAPTURAS = os.path.join(RAIZ_PROYECTO, "Capturas")

if DIR_PERSONAJES not in sys.path:
    sys.path.insert(0, DIR_PERSONAJES)
if DIR_MUNDO4 not in sys.path:
    sys.path.insert(0, DIR_MUNDO4)

import comun
from comun import (
    ConstructorMalla,
    limpiar_escena,
    crear_armadura_canonica,
    vincular_armadura as _vincular_armadura_base,
    exportar_fbx,
    contar_triangulos,
    MAT_PRENDA,
    MAT_SECUNDARIA,
    MAT_CUERPO,
    MAT_OSCURO,
    MAT_TINTA,
    MAT_OBJETO,
)


def crear_armadura_m4(nombre, medidas, centro_cabeza, radios_cabeza, extra_huesos=None):
    """
    Crea la armadura canónica, añade ApoyoMascara bajo Cabeza en la frente mirando al frente
    y sitúa el pivote de Objeto.D / Objeto.I exactamente en el centro de la palma (agarre).
    """
    c = Vector(centro_cabeza)
    rx, ry, rz = radios_cabeza
    frente = Vector((c.x, c.y - ry - 0.012, c.z + rz * 0.14))
    huesos = [("ApoyoMascara", "Cabeza", frente, frente + Vector((0.0, 0.0, 0.08)))]
    if extra_huesos:
        huesos.extend(extra_huesos)
    arm, j = crear_armadura_canonica(nombre, medidas, extra_huesos=huesos)

    # Centro real de agarre en la palma de la mano orgánica (evita que objetos pivoteados floten).
    j["agarre_d"] = j["muneca_d"].lerp(j["dedos_d"], 0.62)
    j["agarre_i"] = j["muneca_i"].lerp(j["dedos_i"], 0.62)

    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm.data.edit_bones
    if "Objeto.D" in eb:
        eb["Objeto.D"].head = j["agarre_d"].copy()
        eb["Objeto.D"].tail = j["agarre_d"] + Vector((0.0, 0.0, -0.18))
    if "Objeto.I" in eb:
        eb["Objeto.I"].head = j["agarre_i"].copy()
        eb["Objeto.I"].tail = j["agarre_i"] + Vector((0.0, 0.0, -0.18))
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm, j


def vincular_armadura(malla_obj, arm_obj):
    """Asienta los pies exactamente sobre z = 0 (nunca por debajo) y vincula la armadura."""
    z_min = min((v.co.z for v in malla_obj.data.vertices), default=0.0)
    if z_min < 0.002:
        dz = 0.002 - z_min
        for v in malla_obj.data.vertices:
            v.co.z += dz
        malla_obj.data.update()
        bpy.context.view_layer.objects.active = arm_obj
        bpy.ops.object.mode_set(mode="EDIT")
        for b in arm_obj.data.edit_bones:
            b.head.z += dz
            b.tail.z += dz
        bpy.ops.object.mode_set(mode="OBJECT")
    _vincular_armadura_base(malla_obj, arm_obj)


def matriz_unity_a_blender(euler_grados):
    """
    Convierte una rotación incremental de Unity PoseArticulada (grados, orden ZXY, +X der, +Y arriba, +Z frente)
    a su matriz exacta 3x3 en espacio de armadura de Blender (-X der, +Z arriba, -Y frente).
    """
    rx = math.radians(euler_grados[0])
    ry = math.radians(euler_grados[1])
    rz = math.radians(euler_grados[2])
    return (
        Matrix.Rotation(-ry, 3, "Z")
        @ Matrix.Rotation(rx, 3, "X")
        @ Matrix.Rotation(rz, 3, "Y")
    )


def aplicar_pose_armadura(arm_obj, pose, grav_d=0.0, grav_i=0.0):
    """Aplica un diccionario PoseArticulada a la armadura exactamente igual que EsqueletoPersonaje.cs."""
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")

    for pb in arm_obj.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.location = (0.0, 0.0, 0.0)
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)

    desp = pose.get("DesplazamientoCadera", (0.0, 0.0, 0.0))
    if "Cadera" in arm_obj.pose.bones:
        pb_cad = arm_obj.pose.bones["Cadera"]
        r_cad = pb_cad.bone.matrix_local.to_3x3()
        d_arm = Vector((-desp[0], -desp[2], desp[1]))
        pb_cad.location = r_cad.transposed() @ d_arm

    mapa_huesos = [
        ("Cadera", "Cadera"),
        ("Columna", "Columna"),
        ("Pecho", "Pecho"),
        ("Cuello", "Cuello"),
        ("Cabeza", "Cabeza"),
        ("Hombro.D", "HombroD"),
        ("Brazo.D", "BrazoD"),
        ("Antebrazo.D", "AntebrazoD"),
        ("Mano.D", "ManoD"),
        ("Hombro.I", "HombroI"),
        ("Brazo.I", "BrazoI"),
        ("Antebrazo.I", "AntebrazoI"),
        ("Mano.I", "ManoI"),
        ("Muslo.D", "MusloD"),
        ("Pierna.D", "PiernaD"),
        ("Pie.D", "PieD"),
        ("Muslo.I", "MusloI"),
        ("Pierna.I", "PiernaI"),
        ("Pie.I", "PieI"),
        ("Pelo", "Pelo"),
        ("Faldilla", "Faldilla"),
        ("Objeto.D", "ObjetoD"),
        ("Objeto.I", "ObjetoI"),
    ]

    for nombre_hueso, clave in mapa_huesos:
        if nombre_hueso not in arm_obj.pose.bones:
            continue
        ang = pose.get(clave, (0.0, 0.0, 0.0))
        if ang[0] == 0.0 and ang[1] == 0.0 and ang[2] == 0.0:
            continue
        pb = arm_obj.pose.bones[nombre_hueso]
        r_rest = pb.bone.matrix_local.to_3x3()
        m_delta = matriz_unity_a_blender(ang)
        m_local = r_rest.transposed() @ m_delta @ r_rest
        pb.rotation_quaternion = m_local.to_quaternion()

    bpy.context.view_layer.update()

    # Gravedad vertical en objetos colgantes o apoyados a plomo, igual que EsqueletoPersonaje.AplicarObjeto.
    for nombre_hueso, clave, fuerza in (("Objeto.D", "ObjetoD", grav_d), ("Objeto.I", "ObjetoI", grav_i)):
        if fuerza <= 0.001 or nombre_hueso not in arm_obj.pose.bones:
            continue
        pb = arm_obj.pose.bones[nombre_hueso]
        r_rest = pb.bone.matrix_local.to_3x3()
        ang = pose.get(clave, (0.0, 0.0, 0.0))
        q_actual = pb.matrix.to_3x3().to_quaternion()
        q_objetivo = (matriz_unity_a_blender(ang) @ r_rest).to_quaternion()
        q_final = q_actual.slerp(q_objetivo, min(1.0, max(0.0, fuerza)))
        # Convierte rotación deseada en espacio de armadura a rotación local del hueso de pose.
        m_padre = pb.parent.matrix.to_3x3() if pb.parent else Matrix.Identity(3)
        r_padre_rest = pb.parent.bone.matrix_local.to_3x3() if pb.parent else Matrix.Identity(3)
        m_rest_rel = r_padre_rest.transposed() @ r_rest
        m_pose = m_rest_rel.transposed() @ m_padre.transposed() @ q_final.to_matrix()
        pb.rotation_quaternion = m_pose.to_quaternion()

    bpy.ops.object.mode_set(mode="OBJECT")
    bpy.context.view_layer.update()


def hornear_malla_posada(arm_obj, malla_obj, nombre_copia):
    """Devuelve una copia estática de la malla con la deformación de la armadura aplicada."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    obj_eval = malla_obj.evaluated_get(depsgraph)
    mesh_copia = bpy.data.meshes.new_from_object(obj_eval)
    mesh_copia.name = nombre_copia + "_Mesh"
    obj_copia = bpy.data.objects.new(nombre_copia, mesh_copia)
    bpy.context.scene.collection.objects.link(obj_copia)
    return obj_copia


def exportar_personaje_m4(arm_obj, malla_obj, nombre_archivo):
    """Exporta un personaje del Mundo 4 comprobando el límite de 5000 triángulos."""
    ruta = os.path.join(CARPETA_FBX_M4, nombre_archivo + ".fbx")
    return exportar_fbx(arm_obj, malla_obj, ruta, limite_triangulos=5000)


def anadir_cabeza_estandar(c, centro, radios, estilo_rostro="arco", escala_rostro=1.0, deformar=None):
    """Cabeza escultórica con un único trazo de tinta continua para ceja y nariz."""
    c.anadir_ovoide(
        centro, radios, pesos=[("Cabeza", 1.0)], seg_u=12, seg_v=8,
        mat_idx=MAT_CUERPO, deformar=deformar,
    )
    c.anadir_rostro_trazo(centro, radios, estilo=estilo_rostro, escala=escala_rostro)


def anadir_cuello_estandar(c, z_base, z_top, r_base, r_top, y_base=-0.01, y_top=-0.03):
    """Cuello articulado con pesos suaves entre Pecho, Cuello y Cabeza."""
    z_mid = (z_base + z_top) * 0.5
    y_mid = (y_base + y_top) * 0.5
    c.anadir_tubo(
        [(0.0, y_base, z_base), (0.0, y_mid, z_mid), (0.0, y_top, z_top)],
        [r_base, (r_base + r_top) * 0.5, r_top],
        [
            [("Pecho", 0.35), ("Cuello", 0.65)],
            [("Cuello", 1.0)],
            [("Cuello", 0.35), ("Cabeza", 0.65)],
        ],
        segmentos=8, mat_idx=MAT_CUERPO,
    )


def anadir_mano_organica(c, muneca, dir_dedos, dir_pulgar, escala=1.0, hueso="Mano.D", mat_idx=MAT_CUERPO, curva=0.42):
    """
    Mano escultórica carnosa al estilo de Muerte y mano: pulgar e índice expresivos separados
    y resto de dedos agrupados en curva blanda (nunca paleta plana en rastrillo).
    """
    o = Vector(muneca)
    fwd = Vector(dir_dedos).normalized()
    lat = Vector(dir_pulgar).normalized()
    palma = fwd.cross(lat)
    if palma.length < 1e-5:
        palma = Vector((0.0, -1.0, 0.0))
    palma.normalize()
    lat = palma.cross(fwd).normalized()
    pesos = [(hueso, 1.0)]

    lp = 0.098 * escala
    ap = 0.050 * escala
    gp = 0.024 * escala
    pts_palma = [
        o,
        o + fwd * (lp * 0.50) + palma * (0.008 * escala),
        o + fwd * lp + palma * (0.016 * escala),
    ]
    c.anadir_tubo(
        pts_palma,
        [(ap * 0.66, gp * 0.88), (ap * 1.04, gp), (ap * 0.96, gp * 0.82)],
        [pesos] * 3, segmentos=7, mat_idx=mat_idx, referencia=palma,
    )

    # Pulgar carnoso bien diferenciado.
    bp = o + fwd * (lp * 0.34) + lat * (ap * 0.82) + palma * (0.012 * escala)
    dp1 = (fwd * 0.58 + lat * 0.78 + palma * 0.28).normalized()
    dp2 = (fwd * 0.78 + lat * 0.42 + palma * 0.46).normalized()
    c.anadir_tubo(
        [bp, bp + dp1 * (0.054 * escala), bp + dp1 * (0.054 * escala) + dp2 * (0.044 * escala)],
        [0.021 * escala, 0.017 * escala, 0.013 * escala], [pesos] * 3,
        segmentos=5, mat_idx=mat_idx, referencia=palma,
    )

    nud = pts_palma[-1]
    # Índice articulado ligeramente suelto (gesto de señalar/sostener de Muerte y mano).
    bi = nud + lat * (ap * 0.62)
    di1 = (fwd + palma * (curva * 0.36) + lat * 0.06).normalized()
    di2 = (fwd * (1.0 - curva * 0.24) + palma * (curva * 0.82)).normalized()
    c.anadir_tubo(
        [bi, bi + di1 * (0.052 * escala), bi + di1 * (0.052 * escala) + di2 * (0.044 * escala)],
        [0.0155 * escala, 0.0135 * escala, 0.0095 * escala], [pesos] * 3,
        segmentos=5, mat_idx=mat_idx, referencia=lat,
    )

    # Masa blanda agrupada de corazón, anular y meñique curvados juntos (silueta orgánica pintada).
    bm = nud - lat * (ap * 0.24)
    dm1 = (fwd + palma * (curva * 0.74) - lat * 0.05).normalized()
    dm2 = (fwd * (1.0 - curva * 0.55) + palma * (curva * 1.38)).normalized()
    c.anadir_tubo(
        [bm, bm + dm1 * (0.056 * escala), bm + dm1 * (0.056 * escala) + dm2 * (0.046 * escala)],
        [(ap * 0.68, 0.017 * escala), (ap * 0.58, 0.015 * escala), (ap * 0.38, 0.011 * escala)],
        [pesos] * 3, segmentos=6, mat_idx=mat_idx, referencia=palma,
    )


def anadir_brazo_organico(
    c, j, lado, r_hombro, r_codo, r_muneca,
    mat_manga=MAT_PRENDA, mat_antebrazo=MAT_CUERPO, mat_mano=MAT_CUERPO,
    manga_corta=False, escala_mano=1.28, curva_mano=0.45, puño_ancho=1.0,
):
    """Brazo articulado con hombro suave caído y mano orgánica de Muerte y mano."""
    suf = "." + lado
    key = lado.lower()
    p_hom = j["hombro_" + key]
    p_cod = j["codo_" + key]
    p_mun = j["muneca_" + key]
    d = j["dir_" + key]
    signo_x = -1.0 if lado == "D" else 1.0

    p_raiz = Vector((signo_x * abs(j["clav_" + key].x) * 0.42, 0.0, p_hom.z - 0.020))
    p_clav = j["clav_" + key].lerp(p_hom, 0.55) + Vector((0.0, 0.0, -0.012))
    p_mid1 = p_hom.lerp(p_cod, 0.50)
    p_mid2 = p_cod.lerp(p_mun, 0.48)
    p_cuff = p_cod.lerp(p_mun, 0.86)

    if manga_corta:
        c.anadir_tubo(
            [p_raiz, p_clav, p_hom, p_mid1, p_cod],
            [r_hombro * 0.68, r_hombro * 0.94, r_hombro * 1.06, r_hombro * 0.96, r_codo * 1.22 * puño_ancho],
            [
                [("Pecho", 0.85), ("Hombro" + suf, 0.15)],
                [("Pecho", 0.50), ("Hombro" + suf, 0.50)],
                [("Hombro" + suf, 0.40), ("Brazo" + suf, 0.60)],
                [("Brazo" + suf, 1.0)],
                [("Brazo" + suf, 0.65), ("Antebrazo" + suf, 0.35)],
            ],
            segmentos=10, mat_idx=mat_manga, cerrar_fin=True,
        )
        c.anadir_tubo(
            [p_hom.lerp(p_cod, 0.85), p_cod, p_mid2, p_mun],
            [r_codo * 0.86, r_codo * 0.84, r_codo * 0.72, r_muneca],
            [
                [("Brazo" + suf, 0.80), ("Antebrazo" + suf, 0.20)],
                [("Brazo" + suf, 0.45), ("Antebrazo" + suf, 0.55)],
                [("Antebrazo" + suf, 1.0)],
                [("Antebrazo" + suf, 0.45), ("Mano" + suf, 0.55)],
            ],
            segmentos=8, mat_idx=mat_antebrazo,
        )
    else:
        c.anadir_tubo(
            [p_raiz, p_clav, p_hom, p_mid1, p_cod, p_mid2, p_cuff],
            [r_hombro * 0.68, r_hombro * 0.92, r_hombro * 1.04, r_hombro * 0.90, r_codo * 1.00, r_codo * 0.90, r_muneca * 1.22 * puño_ancho],
            [
                [("Pecho", 0.85), ("Hombro" + suf, 0.15)],
                [("Pecho", 0.50), ("Hombro" + suf, 0.50)],
                [("Hombro" + suf, 0.40), ("Brazo" + suf, 0.60)],
                [("Brazo" + suf, 1.0)],
                [("Brazo" + suf, 0.50), ("Antebrazo" + suf, 0.50)],
                [("Antebrazo" + suf, 1.0)],
                [("Antebrazo" + suf, 0.82), ("Mano" + suf, 0.18)],
            ],
            segmentos=10, mat_idx=mat_manga,
        )
        c.anadir_tubo(
            [p_cuff, p_mun], [r_muneca * 0.94, r_muneca * 0.92],
            [[("Antebrazo" + suf, 0.65), ("Mano" + suf, 0.35)], [("Antebrazo" + suf, 0.35), ("Mano" + suf, 0.65)]],
            segmentos=7, mat_idx=mat_antebrazo,
        )

    dir_pulgar = Vector((-signo_x * 0.15, -0.98, 0.08)).normalized()
    anadir_mano_organica(c, p_mun, d, dir_pulgar, escala=escala_mano, hueso="Mano" + suf, mat_idx=mat_mano, curva=curva_mano)


def crear_material_silueta_negra():
    mat = bpy.data.materials.get("SiluetaNegra")
    if mat is None:
        mat = bpy.data.materials.new("SiluetaNegra")
    mat.use_nodes = True
    nodos = mat.node_tree.nodes
    enlaces = mat.node_tree.links
    nodos.clear()
    em = nodos.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (0.025, 0.024, 0.026, 1.0)
    em.inputs["Strength"].default_value = 1.0
    out = nodos.new("ShaderNodeOutputMaterial")
    enlaces.new(em.outputs["Emission"], out.inputs["Surface"])
    return mat


def crear_material_pintado_bandas(nombre, valor, color_pigmento=None, fuerza_color=0.0):
    """
    Material de previsualización en Blender Cycles con bandas pictóricas y contorno de tinta
    (equivalente aproximado a PortSemblant/Grisalla + Acrílico denso para las láminas de taller).
    """
    mat = bpy.data.materials.new(nombre)
    mat.use_nodes = True
    nodos = mat.node_tree.nodes
    enlaces = mat.node_tree.links
    nodos.clear()

    # Tinta de rostro siempre nítida y oscura sin blanquearse por bandas de luz.
    v = max(0.03, min(0.96, valor))
    if v <= 0.08:
        em = nodos.new("ShaderNodeEmission")
        em.inputs["Color"].default_value = (0.032, 0.028, 0.035, 1.0)
        em.inputs["Strength"].default_value = 1.0
        out = nodos.new("ShaderNodeOutputMaterial")
        enlaces.new(em.outputs["Emission"], out.inputs["Surface"])
        return mat

    base_gris = (v * 0.96, v * 0.94, v * 0.90)
    if color_pigmento is not None and fuerza_color > 0.01:
        # Acrílico denso: pigmento pleno de la paleta modulado por el valor de la superficie.
        pr, pg, pb = color_pigmento
        if v < 0.12:
            col = (base_gris[0] * 0.8 + pr * 0.08, base_gris[1] * 0.8 + pg * 0.08, base_gris[2] * 0.8 + pb * 0.08)
        else:
            mezcla = fuerza_color * (0.88 if v > 0.22 else 0.58)
            luma_factor = 0.36 + 0.72 * v
            col = (
                base_gris[0] * (1.0 - mezcla) + min(1.0, pr * luma_factor) * mezcla,
                base_gris[1] * (1.0 - mezcla) + min(1.0, pg * luma_factor) * mezcla,
                base_gris[2] * (1.0 - mezcla) + min(1.0, pb * luma_factor) * mezcla,
            )
    else:
        col = base_gris

    # Sombreado por 3 bandas constantes con borde de tinta Fresnel.
    bsdf = nodos.new("ShaderNodeBsdfDiffuse")
    bsdf.inputs["Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    # Cycles no tiene ShaderToRGB; usamos ángulo de normal contra la luz de atardecer para bandas nítidas.
    geom = nodos.new("ShaderNodeNewGeometry")
    luz_dir = nodos.new("ShaderNodeCombineXYZ")
    # Luz de atardecer baja rasante desde 3/4 derecha-arriba.
    luz_dir.inputs["X"].default_value = -0.58
    luz_dir.inputs["Y"].default_value = -0.68
    luz_dir.inputs["Z"].default_value = 0.45

    dot = nodos.new("ShaderNodeVectorMath")
    dot.operation = "DOT_PRODUCT"
    enlaces.new(geom.outputs["Normal"], dot.inputs[0])
    enlaces.new(luz_dir.outputs["Vector"], dot.inputs[1])

    # Grano sutil de papel en el corte de banda.
    ruido = nodos.new("ShaderNodeTexNoise")
    ruido.inputs["Scale"].default_value = 42.0
    ruido.inputs["Detail"].default_value = 4.0
    enlaces.new(geom.outputs["Position"], ruido.inputs["Vector"])

    r_escala = nodos.new("ShaderNodeMath")
    r_escala.operation = "MULTIPLY"
    r_escala.inputs[1].default_value = 0.08
    enlaces.new(ruido.outputs["Fac"], r_escala.inputs[0])

    suma_luz = nodos.new("ShaderNodeMath")
    suma_luz.operation = "ADD"
    enlaces.new(dot.outputs["Value"], suma_luz.inputs[0])
    enlaces.new(r_escala.outputs["Value"], suma_luz.inputs[1])

    ramp = nodos.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    e0 = ramp.color_ramp.elements[0]
    e0.position = 0.0
    e0.color = (col[0] * 0.44, col[1] * 0.43, col[2] * 0.47, 1.0)
    e1 = ramp.color_ramp.elements[1]
    e1.position = 0.14
    e1.color = (col[0] * 0.78, col[1] * 0.77, col[2] * 0.76, 1.0)
    e2 = ramp.color_ramp.elements.new(0.52)
    e2.color = (min(1.0, col[0] * 1.06), min(1.0, col[1] * 1.05), min(1.0, col[2] * 1.02), 1.0)
    enlaces.new(suma_luz.outputs["Value"], ramp.inputs["Fac"])

    # Contorno de tinta por ángulo rasante de cámara (Layer Weight).
    lw = nodos.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.28
    borde_ramp = nodos.new("ShaderNodeValToRGB")
    borde_ramp.color_ramp.interpolation = "CONSTANT"
    borde_ramp.color_ramp.elements[0].position = 0.0
    borde_ramp.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1.0)
    borde_ramp.color_ramp.elements[1].position = 0.72
    borde_ramp.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)
    enlaces.new(lw.outputs["Facing"], borde_ramp.inputs["Fac"])

    mix_tinta = nodos.new("ShaderNodeMix")
    mix_tinta.data_type = "RGBA"
    mix_tinta.inputs["B"].default_value = (0.055, 0.050, 0.055, 1.0)
    enlaces.new(borde_ramp.outputs["Color"], mix_tinta.inputs["Factor"])
    enlaces.new(ramp.outputs["Color"], mix_tinta.inputs["A"])

    em = nodos.new("ShaderNodeEmission")
    em.inputs["Strength"].default_value = 1.0
    enlaces.new(mix_tinta.outputs["Result"], em.inputs["Color"])

    out = nodos.new("ShaderNodeOutputMaterial")
    enlaces.new(em.outputs["Emission"], out.inputs["Surface"])
    return mat
