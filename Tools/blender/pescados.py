"""Generación procedural de los cuatro modelos de pescados de Port-Semblant.

Exporta cuatro FBX en Assets/PortSemblant/Modelos/Pescados/:
  1. pez_colgado.fbx     (colgado / secándose, vertical con lazo, nudo y ojos pintados)
  2. pez_vivo.fbx        (vivo, salto arqueado limpio en C, dorsal proporcionada y cola plena)
  3. pez_frito.fbx       (pescado frito caribeño servido en bandeja de madera con 3 tajadas a ~40° y limón)
  4. pez_sobre_hielo.fbx (pescado fresco erguido sobre cama baja de 10 esquirlas cristalinas de hielo picado)

Referencias de mano y silueta:
  - color-lamina.png (letreros rehechos): cuerpo regordete ahusado, pedúnculo estrecho, cola ahorquillada potente y ojos expresivos (`ojo` + `pupila`).
  - ig-baile.png: arco alegre y fluido del salto y aletas desplegadas en el aire.
  - ig-is-it-gone.png: volúmenes ovoides asimétricos, boca pequeña expresiva y pulso de mano dibujada.
  - ig-girasol.png: siluetas audaces e irregulares en aletas, bordes de plato y esquirlas angulosas de hielo.

Uso:
  /Applications/Blender.app/Contents/MacOS/Blender --factory-startup -b -P Tools/blender/pescados.py
"""

import math
import os
import sys

import bpy
import bmesh
from mathutils import Euler, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comun


def _suave(a, b, x):
    """Smoothstep cúbico entre a y b."""
    if abs(b - a) < 1e-8:
        return 1.0 if x >= b else 0.0
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def _crear_obj_bm(nombre, bm, material):
    mesh = bpy.data.meshes.new(nombre)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(nombre, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(comun.mat(material))
    return obj


def _evaluar_marco(espina_fn, up_fn, roll_fn, s, ds=0.004):
    """Calcula un marco ortonormal suave (pos, T, U, R) en espacio Unity en la estación s."""
    s0 = max(0.0, s - ds)
    s1 = min(1.0, s + ds)
    p = Vector(espina_fn(s))
    tang = Vector(espina_fn(s1)) - Vector(espina_fn(s0))
    if tang.length < 1e-7:
        tang = Vector((1.0, 0.0, 0.0))
    else:
        tang.normalize()

    up_ref = Vector(up_fn(s))
    u_vec = up_ref - tang * up_ref.dot(tang)
    if u_vec.length < 1e-5:
        alt = Vector((0.0, 0.0, 1.0)) if abs(tang.z) < 0.9 else Vector((1.0, 0.0, 0.0))
        u_vec = alt - tang * alt.dot(tang)
    u_vec.normalize()
    r_vec = tang.cross(u_vec).normalized()
    u_vec = r_vec.cross(tang).normalized()

    roll = roll_fn(s)
    if abs(roll) > 1e-6:
        cr, sr = math.cos(roll), math.sin(roll)
        u_rot = u_vec * cr + r_vec * sr
        r_rot = -u_vec * sr + r_vec * cr
        u_vec, r_vec = u_rot.normalized(), r_rot.normalized()

    return p, tang, u_vec, r_vec


def _perfil_pez(
    s,
    alto_dorsal,
    alto_vientre,
    ancho_flanco,
    escala_cabeza=1.0,
    pedunculo=0.22,
    asimetria=0.032,
):
    """Perfil anatómico regordete y ahusado inspirado en los peces pintados de color-lamina.png.

    s = 0 en la punta del hocico, s = 1 en el final del pedúnculo caudal.
    Devuelve (h_dorsal, h_vientre, w_flanco).
    """
    s = max(0.0, min(1.0, s))
    if s < 0.86:
        u = s / 0.86
        sen_u = math.sin(u * math.pi)
        dorsal = alto_dorsal * (sen_u ** 0.72) * (1.0 + 0.12 * math.sin(u * math.pi * 1.15))
        vientre = alto_vientre * (sen_u ** 0.68) * (1.0 + 0.08 * math.sin(u * math.pi * 1.10))
        cabeza = 1.0 + (escala_cabeza - 1.0) * (1.0 - _suave(0.18, 0.42, s))
        dorsal *= cabeza
        vientre *= cabeza
    else:
        dorsal = 0.0
        vientre = 0.0

    # Hocico suavemente redondeado (evita tanto el tubo truncado como el pico de pájaro).
    t_hocico = _suave(0.0, 0.13, s)
    dorsal = dorsal * (0.34 + 0.66 * t_hocico) + alto_dorsal * 0.10 * (1.0 - t_hocico)
    vientre = vientre * (0.34 + 0.66 * t_hocico) + alto_vientre * 0.09 * (1.0 - t_hocico)

    # Pedúnculo caudal estrecho que realza la cola ahorquillada.
    t_ped = _suave(0.68, 0.96, s)
    dorsal = max(dorsal, alto_dorsal * (pedunculo + 0.03 * (1.0 - t_ped)))
    vientre = max(vientre, alto_vientre * (pedunculo * 0.95 + 0.03 * (1.0 - t_ped)))

    base_cola = _suave(0.90, 1.0, s)
    dorsal += alto_dorsal * 0.06 * base_cola
    vientre += alto_vientre * 0.06 * base_cola

    # Grosor lateral pleno en mejillas y hombros, afinado hacia hocico y cola.
    w_env = (math.sin(min(1.0, s / 0.93) * math.pi) ** 0.68) * (1.0 - 0.16 * s)
    w = ancho_flanco * max(0.20, 0.16 * (1.0 - _suave(0.0, 0.14, s)) + 0.96 * w_env)

    pulso = 1.0 + asimetria * math.sin(s * math.pi * 3.1 + 0.5)
    return dorsal * pulso, vientre * (2.0 - pulso), w


def construir_cuerpo_pez(
    nombre,
    espina_fn,
    up_fn,
    roll_fn,
    alto_dorsal,
    alto_vientre,
    ancho_flanco,
    anillos_s,
    seg_rad=12,
    material="pescado",
    boca_apertura=0.013,
    boca_corte=0.018,
    boca_prof=0.032,
    operculo_s=0.236,
    operculo_curva=0.076,
    operculo_relieve=0.14,
    operculo_surco=0.25,
    escala_cabeza=1.0,
    pedunculo=0.22,
    tajadas=None,
    aplastar_flanco_neg=0.0,
    asimetria=0.032,
):
    """Construye el cuerpo esculpido de un pez a lo largo de una espina 3D en coordenadas Unity.

    Incluye:
      - Hocico redondeado con boca entreabierta suave (sin pico puntiagudo).
      - Opérculo (agalla) curvo en media luna con escalón limpio para PasadaDeTinta.
      - Tajadas diagonales a ~40° opcionales con sesgo axial lineal real a lo largo del flanco superior.
    """
    bm = bmesh.new()
    anillos = []

    tajada_centros = []
    tajada_prof = 0.0
    tajada_ancho = 0.020
    tajada_sesgo = 0.0
    tajada_rango = (0.37, 0.70)
    if tajadas:
        tajada_centros = tajadas["centros"]
        tajada_prof = tajadas["profundidad"]
        tajada_ancho = tajadas["ancho"]
        tajada_sesgo = tajadas["sesgo"]
        tajada_rango = tajadas.get("rango", (0.37, 0.70))

    # Boca redondeada y expresiva (labios suaves sin puntas afiladas).
    p0, t0, u0, r0 = _evaluar_marco(espina_fn, up_fn, roll_fn, 0.0)

    def _punto_labio(theta, escala_boca=1.0, avance_extra=0.0, abrir=1.0):
        ct = math.cos(theta)
        st = math.sin(theta)
        abs_ct = abs(ct)
        av = avance_extra + boca_corte * ((1.0 - abs_ct) ** 1.35)
        if ct >= 0.0:
            y_loc = (0.0055 + boca_apertura * 0.48 * abrir) * (ct ** 0.85) * escala_boca
            av -= 0.002 * ct
        else:
            y_loc = -(0.0055 + boca_apertura * 0.68 * abrir) * ((-ct) ** 0.85) * escala_boca
            av += 0.005 * (-ct)
        z_loc = ancho_flanco * (0.22 + 0.14 * (1.0 - abs_ct)) * st * escala_boca
        p_u = p0 + t0 * av + u0 * y_loc + r0 * z_loc
        return comun.u(p_u.x, p_u.y, p_u.z)

    anillo_garganta = []
    anillo_labio_int = []
    anillo_labio_ext = []
    for k in range(seg_rad):
        theta = 2.0 * math.pi * k / seg_rad
        anillo_garganta.append(bm.verts.new(_punto_labio(theta, escala_boca=0.32, avance_extra=boca_prof, abrir=0.22)))
        anillo_labio_int.append(bm.verts.new(_punto_labio(theta, escala_boca=0.74, avance_extra=boca_prof * 0.22, abrir=0.78)))
        anillo_labio_ext.append(bm.verts.new(_punto_labio(theta, escala_boca=1.02, avance_extra=0.0, abrir=1.0)))

    centro_garganta = bm.verts.new(comun.u(*(p0 + t0 * (boca_prof * 1.15))))
    for k in range(seg_rad):
        nk = (k + 1) % seg_rad
        bm.faces.new((centro_garganta, anillo_garganta[nk], anillo_garganta[k]))
        bm.faces.new((anillo_garganta[k], anillo_garganta[nk], anillo_labio_int[nk], anillo_labio_int[k]))
        bm.faces.new((anillo_labio_int[k], anillo_labio_int[nk], anillo_labio_ext[nk], anillo_labio_ext[k]))

    anillos.append(anillo_labio_ext)

    for s_base in anillos_s:
        fila = []
        for k in range(seg_rad):
            theta = 2.0 * math.pi * k / seg_rad
            ct = math.cos(theta)
            st = math.sin(theta)
            abs_st = abs(st)

            # Curva en media luna del opérculo (arqueada hacia la cola en el centro del flanco).
            peso_op = _suave(operculo_s - 0.12, operculo_s - 0.032, s_base) * (
                1.0 - _suave(operculo_s + 0.025, operculo_s + 0.095, s_base)
            )
            ds_op = operculo_curva * (abs_st ** 1.50) * (1.0 - 0.26 * ct) * peso_op

            # Sesgo diagonal real (~40°) en la zona de tajadas sobre el flanco superior (st > 0):
            # w_top es 1.0 constante en todo el lomo superior para que cada corte sea una diagonal recta.
            ds_taj = 0.0
            dx_taj_m = 0.0
            if tajada_centros and st > 0.0:
                r0_t, r1_t = tajada_rango
                zona_taj = _suave(r0_t - 0.180, r0_t, s_base) * (1.0 - _suave(r1_t, r1_t + 0.195, s_base))
                w_top = _suave(0.02, 0.34, st)
                ct_lim = max(-0.80, min(0.80, ct))
                if "sesgo_m" in tajadas:
                    dx_taj_m = tajadas["sesgo_m"] * ct_lim * w_top * zona_taj
                else:
                    ds_taj = tajada_sesgo * ct_lim * w_top * zona_taj

            s_eff = max(0.015, min(1.0, s_base + ds_op + ds_taj))
            p, tang, u_vec, r_vec = _evaluar_marco(espina_fn, up_fn, roll_fn, s_eff)
            if abs(dx_taj_m) > 1e-6:
                p = p + tang * dx_taj_m
            hd, hv, wf = _perfil_pez(
                s_eff, alto_dorsal, alto_vientre, ancho_flanco, escala_cabeza, pedunculo, asimetria
            )

            if ct >= 0.0:
                y_r = hd * (ct ** 0.90)
                w_mod = 0.88 + 0.20 * (1.0 - ct)
            else:
                y_r = -hv * ((-ct) ** 0.94)
                w_mod = 0.92 + 0.16 * (1.0 + ct)

            z_r = wf * w_mod * (1.0 if st >= 0.0 else -1.0) * (abs_st ** 0.86)

            if aplastar_flanco_neg > 0.0 and st < 0.0:
                z_r *= 1.0 - aplastar_flanco_neg * ((-st) ** 1.15)

            # Escalón curvo y nítido del opérculo para PasadaDeTinta.
            mascara_flanco = _suave(0.20, 0.52, abs_st) * (1.0 - 0.68 * max(0.0, ct - 0.40))
            if mascara_flanco > 1e-4:
                borde_op = math.exp(-((s_base - (operculo_s - 0.012)) / 0.015) ** 2)
                surco_op = math.exp(-((s_base - (operculo_s + 0.009)) / 0.009) ** 2)
                z_r *= 1.0 + (operculo_relieve * borde_op - operculo_surco * surco_op) * mascara_flanco

            # Tajadas diagonales limpias sobre la zona carnosa del lomo superior (st > 0).
            if tajada_centros and st > 0.16:
                env_flanco = _suave(0.20, 0.48, st) * (1.0 - _suave(0.64, 0.90, abs(ct)))
                if env_flanco > 1e-4:
                    delta_taj = 0.0
                    for c_s in tajada_centros:
                        d = (s_base - c_s) / tajada_ancho
                        ad = abs(d)
                        if ad < 1.0:
                            delta_taj -= tajada_prof * (1.0 - ad)
                        elif ad < 2.2:
                            u_lab = (ad - 1.0) / 1.2
                            delta_taj += tajada_prof * 0.28 * math.sin(u_lab * math.pi)
                    z_r += delta_taj * env_flanco

            p_u = p + u_vec * y_r + r_vec * z_r
            fila.append(bm.verts.new(comun.u(p_u.x, p_u.y, p_u.z)))
        anillos.append(fila)

    for j in range(len(anillos) - 1):
        for k in range(seg_rad):
            nk = (k + 1) % seg_rad
            bm.faces.new((anillos[j][k], anillos[j][nk], anillos[j + 1][nk], anillos[j + 1][k]))

    p_fin, t_fin, _, _ = _evaluar_marco(espina_fn, up_fn, roll_fn, 1.0)
    v_fin = bm.verts.new(comun.u(*(p_fin + t_fin * 0.012)))
    ult = anillos[-1]
    for k in range(seg_rad):
        nk = (k + 1) % seg_rad
        bm.faces.new((ult[k], ult[nk], v_fin))

    return _crear_obj_bm(nombre, bm, material)


def construir_ojos_pez(
    prefijo,
    espina_fn,
    up_fn,
    roll_fn,
    alto_dorsal,
    alto_vientre,
    ancho_flanco,
    s_ojo=0.125,
    altura_rel=0.30,
    radio_ojo=0.016,
    radio_pupila=0.0074,
    desfase_pupila=(-0.22, 0.14),
    escala_cabeza=1.0,
    pedunculo=0.22,
    asimetria=0.032,
    lados_ojo=10,
    lados_pupila=8,
):
    """Construye un par de ojos pintados expresivos (`ojo` blanco papel + `pupila` oscura descentrada).

    Inspirados directamente en los peces de los letreros rehechos de color-lamina.png.
    Cada ojo es un casquete suavemente abombado incrustado en la mejilla con su pupila saliente.
    """
    p, tang, u_vec, r_vec = _evaluar_marco(espina_fn, up_fn, roll_fn, s_ojo)
    hd, _, wf = _perfil_pez(s_ojo, alto_dorsal, alto_vientre, ancho_flanco, escala_cabeza, pedunculo, asimetria)

    # Calcula la pendiente lateral de la cabeza entre s_ojo - 0.03 y s_ojo + 0.03 para alinear la normal al pómulo.
    _, _, wf_a = _perfil_pez(max(0.02, s_ojo - 0.03), alto_dorsal, alto_vientre, ancho_flanco, escala_cabeza, pedunculo, asimetria)
    _, _, wf_b = _perfil_pez(min(0.95, s_ojo + 0.03), alto_dorsal, alto_vientre, ancho_flanco, escala_cabeza, pedunculo, asimetria)
    inclin_t = (wf_b - wf_a) * 6.5

    piezas = []
    ct_ojo = max(-0.85, min(0.85, altura_rel))
    st_ojo = math.sqrt(max(0.15, 1.0 - ct_ojo * ct_ojo))
    y_superf = hd * (ct_ojo ** 0.90) if ct_ojo >= 0 else -alto_vientre * ((-ct_ojo) ** 0.94)
    w_mod = 0.88 + 0.20 * (1.0 - max(0.0, ct_ojo))
    z_superf = wf * w_mod * (st_ojo ** 0.86)

    for lado_idx, signo in enumerate((1.0, -1.0)):
        # Leve asimetría orgánica de mano pintada entre izquierda y derecha.
        r_o = radio_ojo * (1.03 if lado_idx == 0 else 0.97)
        r_p = radio_pupila * (1.04 if lado_idx == 0 else 0.96)
        centro = p + u_vec * y_superf + r_vec * (signo * (z_superf - 0.0032))

        # Base local del disco ocular orientada sobre la superficie de la mejilla.
        normal_o = (r_vec * signo - tang * inclin_t + u_vec * (0.20 * ct_ojo)).normalized()
        eje_t = (tang - normal_o * tang.dot(normal_o)).normalized()
        eje_u = normal_o.cross(eje_t).normalized()
        if eje_u.dot(u_vec) < 0.0:
            eje_u = -eje_u

        def _casquete(nombre_m, mat_name, centro_c, rad_c, altura_c, hundir_c, lados_c, ovalo=(1.04, 0.96)):
            bm = bmesh.new()
            a_base = []
            a_borde = []
            ox, oy = ovalo
            for k in range(lados_c):
                a = 2.0 * math.pi * k / lados_c
                ca, sa = math.cos(a), math.sin(a)
                dir_rad = eje_t * (ca * ox) + eje_u * (sa * oy)
                p_b = centro_c - normal_o * hundir_c + dir_rad * (rad_c * 0.96)
                p_m = centro_c + normal_o * (altura_c * 0.58) + dir_rad * rad_c
                a_base.append(bm.verts.new(comun.u(p_b.x, p_b.y, p_b.z)))
                a_borde.append(bm.verts.new(comun.u(p_m.x, p_m.y, p_m.z)))
            p_inf = centro_c - normal_o * hundir_c
            p_sup = centro_c + normal_o * altura_c
            v_inf = bm.verts.new(comun.u(p_inf.x, p_inf.y, p_inf.z))
            v_sup = bm.verts.new(comun.u(p_sup.x, p_sup.y, p_sup.z))
            for k in range(lados_c):
                nk = (k + 1) % lados_c
                bm.faces.new((v_inf, a_base[nk], a_base[k]))
                bm.faces.new((a_base[k], a_base[nk], a_borde[nk], a_borde[k]))
                bm.faces.new((v_sup, a_borde[k], a_borde[nk]))
            return _crear_obj_bm(nombre_m, bm, mat_name)

        alt_ojo = r_o * 0.44
        obj_ojo = _casquete(
            f"{prefijo}_ojo_{lado_idx}",
            "ojo",
            centro,
            r_o,
            alt_ojo,
            hundir_c=0.0045,
            lados_c=lados_ojo,
            ovalo=(1.05, 0.95),
        )

        # Pupila oscura ligeramente descentrada con intención viva (mirando hacia el frente o arriba).
        dt_p, du_p = desfase_pupila
        centro_p = (
            centro
            + normal_o * (alt_ojo * 0.82)
            + eje_t * (dt_p * r_o)
            + eje_u * (du_p * r_o)
        )
        obj_pup = _casquete(
            f"{prefijo}_pupila_{lado_idx}",
            "pupila",
            centro_p,
            r_p,
            r_p * 0.46,
            hundir_c=0.0030,
            lados_c=lados_pupila,
            ovalo=(0.98, 1.04),
        )
        piezas.extend([obj_ojo, obj_pup])

    return piezas


def construir_aleta_lamina(
    nombre,
    pts_raiz_u,
    pts_borde_u,
    grosor_raiz=0.014,
    grosor_borde=0.004,
    curvatura_lat=None,
    material="pescado",
    costillas=0.0,
):
    """Construye una aleta sólida con espesor ahusado entre una curva raíz y un borde exterior."""
    n = len(pts_raiz_u)
    assert n >= 2 and len(pts_borde_u) == n

    raiz = [Vector(p) for p in pts_raiz_u]
    borde = [Vector(p) for p in pts_borde_u]
    medio = []
    for i in range(n):
        m = raiz[i].lerp(borde[i], 0.52)
        if curvatura_lat is not None:
            desp = curvatura_lat[i] if isinstance(curvatura_lat, (list, tuple)) else curvatura_lat
            m = m + Vector(desp)
        medio.append(m)

    normales = []
    for i in range(n):
        t_lon = raiz[min(n - 1, i + 1)] - raiz[max(0, i - 1)]
        if t_lon.length < 1e-6:
            t_lon = borde[min(n - 1, i + 1)] - borde[max(0, i - 1)]
        t_rad = borde[i] - raiz[i]
        nn = t_lon.cross(t_rad)
        if nn.length < 1e-6:
            nn = Vector((0.0, 0.0, 1.0))
        else:
            nn.normalize()
        normales.append(nn)

    for i in range(1, n):
        if normales[i].dot(normales[i - 1]) < 0.0:
            normales[i] = -normales[i]

    bm = bmesh.new()
    filas_pos = [[], [], []]
    filas_neg = [[], [], []]
    grosores = (grosor_raiz, (grosor_raiz + grosor_borde) * 0.48, grosor_borde)
    curvas = (raiz, medio, borde)

    for j in range(3):
        for i in range(n):
            g = grosores[j] * 0.5
            if costillas > 0.0 and j == 1:
                g *= 1.0 + costillas * (1.0 if i % 2 == 0 else -0.45)
            p_pos = curvas[j][i] + normales[i] * g
            p_neg = curvas[j][i] - normales[i] * g
            filas_pos[j].append(bm.verts.new(comun.u(p_pos.x, p_pos.y, p_pos.z)))
            filas_neg[j].append(bm.verts.new(comun.u(p_neg.x, p_neg.y, p_neg.z)))

    for j in range(2):
        for i in range(n - 1):
            bm.faces.new((filas_pos[j][i], filas_pos[j][i + 1], filas_pos[j + 1][i + 1], filas_pos[j + 1][i]))
            bm.faces.new((filas_neg[j][i], filas_neg[j + 1][i], filas_neg[j + 1][i + 1], filas_neg[j][i + 1]))

    for i in range(n - 1):
        bm.faces.new((filas_neg[0][i], filas_neg[0][i + 1], filas_pos[0][i + 1], filas_pos[0][i]))
        bm.faces.new((filas_pos[2][i], filas_pos[2][i + 1], filas_neg[2][i + 1], filas_neg[2][i]))
    for j in range(2):
        bm.faces.new((filas_pos[j][0], filas_pos[j + 1][0], filas_neg[j + 1][0], filas_neg[j][0]))
        bm.faces.new((filas_neg[j][n - 1], filas_neg[j + 1][n - 1], filas_pos[j + 1][n - 1], filas_pos[j][n - 1]))

    return _crear_obj_bm(nombre, bm, material)


def construir_cola_ahorquillada(
    nombre,
    espina_fn,
    up_fn,
    roll_fn,
    largo,
    apertura_sup,
    apertura_inf,
    prof_horquilla=0.47,
    grosor_base=0.017,
    grosor_borde=0.004,
    giro_cola_rad=0.0,
    curva_lat=0.0,
    curva_arriba=0.0,
    material="pescado",
):
    """Construye una cola ahorquillada audaz y sólida empotrada en el pedúnculo caudal."""
    p_base, t_base, u_base, r_base = _evaluar_marco(espina_fn, up_fn, roll_fn, 0.985)
    if abs(giro_cola_rad) > 1e-6:
        cr, sr = math.cos(giro_cola_rad), math.sin(giro_cola_rad)
        u_rot = u_base * cr + r_base * sr
        r_rot = -u_base * sr + r_base * cr
        u_base, r_base = u_rot.normalized(), r_rot.normalized()

    estaciones = [
        (0.95, 1.00, 1.04, 0.00),
        (0.66, 0.78, 0.96, 0.10),
        (0.38, 0.48, 0.78, 0.08),
        (0.16, 0.18, 1.0 - prof_horquilla + 0.08, 0.02),
        (0.00, 0.00, 1.0 - prof_horquilla, 0.00),
        (-0.16, -0.18, 1.0 - prof_horquilla + 0.07, -0.02),
        (-0.38, -0.46, 0.74, -0.07),
        (-0.66, -0.76, 0.92, -0.09),
        (-0.95, -1.00, 0.98, 0.00),
    ]

    raiz_u = []
    borde_u = []
    curva_u = []
    semi_base_sup = apertura_sup * 0.24
    semi_base_inf = apertura_inf * 0.24

    for yr, yb, ln, lat_e in estaciones:
        ap_r = semi_base_sup if yr >= 0 else semi_base_inf
        ap_b = apertura_sup if yb >= 0 else apertura_inf
        pr = p_base - t_base * 0.018 + u_base * (yr * ap_r)
        pb = (
            p_base
            + t_base * (largo * ln)
            + u_base * (yb * ap_b + curva_arriba * (ln ** 1.4))
            + r_base * (curva_lat * (ln ** 1.3) + lat_e * 0.009)
        )
        cm = r_base * (curva_lat * 0.35 + lat_e * 0.005) + u_base * (curva_arriba * 0.30)
        raiz_u.append(pr)
        borde_u.append(pb)
        curva_u.append(cm)

    return construir_aleta_lamina(
        nombre,
        raiz_u,
        borde_u,
        grosor_raiz=grosor_base,
        grosor_borde=grosor_borde,
        curvatura_lat=curva_u,
        material=material,
        costillas=0.20,
    )


def construir_dorsal_espina(
    nombre,
    espina_fn,
    up_fn,
    roll_fn,
    s_inicio,
    s_fin,
    alturas,
    alto_dorsal,
    alto_vientre,
    ancho_flanco,
    escala_cabeza=1.0,
    pedunculo=0.22,
    inclinacion_atras=0.024,
    curva_lat=0.0,
    grosor_raiz=0.011,
    grosor_borde=0.0036,
    material="pescado",
    asimetria=0.032,
):
    """Aleta dorsal proporcionada, dentada o curva anclada a lo largo de la cresta superior del pez."""
    n = len(alturas)
    raiz_u = []
    borde_u = []
    curvas_u = []
    for i, h_aleta in enumerate(alturas):
        t = i / (n - 1)
        s = s_inicio + (s_fin - s_inicio) * t
        p, tang, u_vec, r_vec = _evaluar_marco(espina_fn, up_fn, roll_fn, s)
        hd, _, _ = _perfil_pez(s, alto_dorsal, alto_vientre, ancho_flanco, escala_cabeza, pedunculo, asimetria)
        pr = p + u_vec * (hd - 0.008)
        onda = math.sin(t * math.pi * 2.2) * curva_lat * 0.30
        pb = p + u_vec * (hd + h_aleta) + tang * (inclinacion_atras * (0.4 + 0.8 * t)) + r_vec * (curva_lat + onda)
        raiz_u.append(pr)
        borde_u.append(pb)
        curvas_u.append(r_vec * (curva_lat * 0.45 + onda * 0.45))

    return construir_aleta_lamina(
        nombre,
        raiz_u,
        borde_u,
        grosor_raiz=grosor_raiz,
        grosor_borde=grosor_borde,
        curvatura_lat=curvas_u,
        material=material,
        costillas=0.18,
    )


def construir_ventral_espina(
    nombre,
    espina_fn,
    up_fn,
    roll_fn,
    s_inicio,
    s_fin,
    alturas,
    alto_dorsal,
    alto_vientre,
    ancho_flanco,
    escala_cabeza=1.0,
    pedunculo=0.22,
    inclinacion_atras=0.020,
    curva_lat=0.0,
    grosor_raiz=0.0095,
    grosor_borde=0.0034,
    material="pescado",
    asimetria=0.032,
):
    """Aleta anal o pélvica anclada a lo largo de la quilla ventral del pez."""
    n = len(alturas)
    raiz_u = []
    borde_u = []
    curvas_u = []
    for i, h_aleta in enumerate(alturas):
        t = i / (n - 1)
        s = s_inicio + (s_fin - s_inicio) * t
        p, tang, u_vec, r_vec = _evaluar_marco(espina_fn, up_fn, roll_fn, s)
        _, hv, _ = _perfil_pez(s, alto_dorsal, alto_vientre, ancho_flanco, escala_cabeza, pedunculo, asimetria)
        pr = p - u_vec * (hv - 0.007)
        pb = p - u_vec * (hv + h_aleta) + tang * (inclinacion_atras * (0.4 + 0.8 * t)) + r_vec * curva_lat
        raiz_u.append(pr)
        borde_u.append(pb)
        curvas_u.append(r_vec * (curva_lat * 0.4))

    return construir_aleta_lamina(
        nombre,
        raiz_u,
        borde_u,
        grosor_raiz=grosor_raiz,
        grosor_borde=grosor_borde,
        curvatura_lat=curvas_u,
        material=material,
        costillas=0.14,
    )


def construir_pectoral(
    nombre,
    espina_fn,
    up_fn,
    roll_fn,
    lado_signo,
    s_base,
    largo,
    ancho,
    alto_dorsal,
    alto_vientre,
    ancho_flanco,
    dir_local,
    curva_vec=(0.0, 0.0, 0.0),
    altura_rel=-0.34,
    giro_pala_deg=0.0,
    escala_cabeza=1.0,
    pedunculo=0.22,
    grosor_raiz=0.010,
    grosor_borde=0.0034,
    material="pescado",
    asimetria=0.032,
):
    """Aleta pectoral en pala orgánica redondeada detrás del opérculo (lado_signo = +1 o -1)."""
    p, tang, u_vec, r_vec = _evaluar_marco(espina_fn, up_fn, roll_fn, s_base)
    _, hv, wf = _perfil_pez(s_base, alto_dorsal, alto_vientre, ancho_flanco, escala_cabeza, pedunculo, asimetria)

    origen = p + u_vec * (hv * altura_rel) + r_vec * (lado_signo * (wf * 0.78 - 0.007))
    dt, du, dr = dir_local
    eje_largo = (tang * dt + u_vec * du + r_vec * (lado_signo * dr)).normalized()
    eje_ancho = u_vec - eje_largo * u_vec.dot(eje_largo)
    if eje_ancho.length < 1e-5:
        eje_ancho = tang.cross(eje_largo)
    eje_ancho.normalize()

    if abs(giro_pala_deg) > 1e-4:
        eje_perp = eje_largo.cross(eje_ancho).normalized()
        cg = math.cos(math.radians(giro_pala_deg))
        sg = math.sin(math.radians(giro_pala_deg))
        eje_ancho = (eje_ancho * cg + eje_perp * sg).normalized()

    ct, cu, cr = curva_vec
    curva_world = tang * ct + u_vec * cu + r_vec * (lado_signo * cr)

    perfil = [
        (0.50, 0.76, 0.72),
        (0.25, 0.96, 1.02),
        (0.00, 1.00, 1.08),
        (-0.25, 0.88, 0.88),
        (-0.50, 0.60, 0.46),
    ]
    raiz_u = []
    borde_u = []
    curvas_u = []
    for v_a, l_f, w_b in perfil:
        pr = origen + eje_ancho * (v_a * ancho * 0.36) + tang * (v_a * 0.006)
        pb = origen + eje_largo * (largo * l_f) + eje_ancho * (v_a * ancho * w_b) + curva_world * l_f
        raiz_u.append(pr)
        borde_u.append(pb)
        curvas_u.append(curva_world * 0.45)

    return construir_aleta_lamina(
        nombre,
        raiz_u,
        borde_u,
        grosor_raiz=grosor_raiz,
        grosor_borde=grosor_borde,
        curvatura_lat=curvas_u,
        material=material,
        costillas=0.14,
    )


def construir_bandeja_ovalada(nombre, radio_x=0.27, radio_z=0.16, alto_borde=0.040, lados=16, material="madera_oscura"):
    """Bandeja/plato ovalado rústico de madera con fondo estable en y = 0 y borde levantado."""
    bm = bmesh.new()
    # Perfil en 5 anillos: pie exterior en y=0, borde exterior arriba, labio interior arriba,
    # fondo del pozo interior y centro inferior/superior.
    perfiles = [
        (0.82, 0.000),   # apoyo exterior en y = 0
        (1.00, alto_borde),       # canto exterior superior
        (0.92, alto_borde + 0.002),  # borde interior del labio
        (0.76, 0.014),   # borde del pozo interior donde reposa el pescado
    ]
    anillos = []
    for rf, y_h in perfiles:
        anillo = []
        for i in range(lados):
            a = 2.0 * math.pi * i / lados
            ca, sa = math.cos(a), math.sin(a)
            # Leve irregularidad artesanal de bandeja tallada a mano (ig-is-it-gone.png / ig-girasol.png).
            pulso = 1.0 + 0.022 * math.sin(a * 3.0 + 0.7) + 0.012 * math.cos(a * 5.0 - 0.4)
            x = ca * radio_x * rf * pulso
            z = sa * radio_z * rf * pulso
            y = y_h + (0.0025 * math.sin(a * 2.0 + 0.5) if y_h > 0.02 else 0.0)
            anillo.append(bm.verts.new(comun.u(x, y, z)))
        anillos.append(anillo)

    c_inf = bm.verts.new(comun.u(0.0, 0.000, 0.0))
    c_sup = bm.verts.new(comun.u(0.0, 0.013, 0.0))

    for i in range(lados):
        ni = (i + 1) % lados
        bm.faces.new((c_inf, anillos[0][ni], anillos[0][i]))
        for j in range(len(anillos) - 1):
            bm.faces.new((anillos[j][i], anillos[j][ni], anillos[j + 1][ni], anillos[j + 1][i]))
        bm.faces.new((c_sup, anillos[-1][i], anillos[-1][ni]))

    return _crear_obj_bm(nombre, bm, material)


def construir_gajo_limon(nombre, centro_u, largo=0.092, radio=0.040, rot_deg=(0.0, 0.0, 0.0), material="piedra_clara"):
    """Gajo de limón caribeño en media luna con cáscara curva y dos caras planas en arista viva."""
    bm = bmesh.new()
    rot_m = Euler([math.radians(a) for a in rot_deg], "XYZ").to_matrix()
    c_u = Vector(centro_u)

    def _pt(p_loc):
        p_w = c_u + (rot_m @ p_loc)
        return comun.u(p_w.x, p_w.y, p_w.z)

    # 5 estaciones a lo largo del eje del gajo (-largo/2 a +largo/2).
    # En cada estación interior, 4 vértices: arista superior (pulpa), flanco A, lomo curvo de cáscara, flanco B.
    n_seg = 6
    ang_gajo = math.radians(52.0)  # media apertura de la cuña de limón (~104° totales)
    ca_g, sa_g = math.cos(ang_gajo), math.sin(ang_gajo)

    punta_a = bm.verts.new(_pt(Vector((-largo * 0.50, 0.004, 0.0))))
    punta_b = bm.verts.new(_pt(Vector((largo * 0.50, 0.004, 0.0))))

    anillos = []
    for i in range(1, n_seg):
        u = i / n_seg
        ang_arco = math.pi * u
        x = -largo * 0.50 * math.cos(ang_arco)
        r_loc = radio * (math.sin(ang_arco) ** 0.78)
        # Vértice 0: arista central superior de la pulpa; 1 y 3: bordes de cáscara; 2: quilla curva de cáscara.
        v_cresta = Vector((x, r_loc * 0.58, 0.0))
        v_lado_a = Vector((x, -r_loc * 0.16, r_loc * sa_g))
        v_cascara = Vector((x, -r_loc * 0.52, 0.0))
        v_lado_b = Vector((x, -r_loc * 0.16, -r_loc * sa_g))
        anillos.append([
            bm.verts.new(_pt(v_cresta)),
            bm.verts.new(_pt(v_lado_a)),
            bm.verts.new(_pt(v_cascara)),
            bm.verts.new(_pt(v_lado_b)),
        ])

    # Conecta puntas y anillos del gajo.
    for k in range(4):
        nk = (k + 1) % 4
        bm.faces.new((punta_a, anillos[0][nk], anillos[0][k]))
        bm.faces.new((punta_b, anillos[-1][k], anillos[-1][nk]))
    for j in range(len(anillos) - 1):
        for k in range(4):
            nk = (k + 1) % 4
            bm.faces.new((anillos[j][k], anillos[j][nk], anillos[j + 1][nk], anillos[j + 1][k]))

    return _crear_obj_bm(nombre, bm, material)


def construir_esquirla_hielo(nombre, centro_u, radios_u, rot_deg=(0.0, 0.0, 0.0), semilla=1, caras=4):
    """Prisma afilado y anguloso de hielo picado/quebrado con facetas cristalinas vivas y base en y = 0."""
    bm = bmesh.new()
    rx, ry, rz = radios_u

    angulos = []
    for i in range(caras):
        jitter = 0.34 * math.sin(i * 2.9 + semilla * 2.1)
        angulos.append(2.0 * math.pi * (i + jitter * 0.38) / caras)
    angulos.sort()

    def _ruido(i, k):
        return 1.0 + 0.28 * math.sin(i * 3.3 + semilla * 2.7 + k * 1.9) + 0.14 * math.cos(i * 2.1 - semilla * 3.1 + k)

    rot_m = Euler([math.radians(a) for a in rot_deg], "XYZ").to_matrix()
    c_u = Vector(centro_u)

    def _a_blender(p_loc):
        p_w = c_u + (rot_m @ p_loc)
        if p_w.y < 0.0:
            p_w.y = 0.0
        return comun.u(p_w.x, p_w.y, p_w.z)

    # Prisma cristalino tallado de 1 tramo + pico cincelado inclinado: pocas caras, aristas muy vivas.
    inclin_x = 0.42 * math.sin(semilla * 1.9)
    inclin_z = 0.42 * math.cos(semilla * 2.3)

    anillo_inf = []
    anillo_sup = []
    for i, a in enumerate(angulos):
        ca, sa = math.cos(a), math.sin(a)
        r_i = _ruido(i, 0) * 0.92
        r_s = _ruido(i, 1) * 0.86
        p0 = Vector((ca * rx * r_i, -ry * 0.50, sa * rz * r_i))
        h_s = ry * (0.28 + inclin_x * ca + inclin_z * sa + 0.14 * math.cos(i * 2.3 + semilla))
        p1 = Vector((ca * rx * r_s + rx * 0.10 * math.sin(semilla), h_s, sa * rz * r_s))
        anillo_inf.append(bm.verts.new(_a_blender(p0)))
        anillo_sup.append(bm.verts.new(_a_blender(p1)))

    c_inf = bm.verts.new(_a_blender(Vector((0.0, -ry * 0.50, 0.0))))
    c_pico = bm.verts.new(
        _a_blender(
            Vector(
                (
                    rx * 0.22 * math.cos(semilla * 2.7),
                    ry * (0.58 + 0.14 * math.sin(semilla * 3.3)),
                    rz * 0.22 * math.sin(semilla * 1.7),
                )
            )
        )
    )

    for i in range(caras):
        ni = (i + 1) % caras
        bm.faces.new((c_inf, anillo_inf[ni], anillo_inf[i]))
        bm.faces.new((anillo_inf[i], anillo_inf[ni], anillo_sup[ni], anillo_sup[i]))
        bm.faces.new((c_pico, anillo_sup[i], anillo_sup[ni]))

    return _crear_obj_bm(nombre, bm, "hielo")


# =============================================================================
# 1. PEZ COLGADO (Secándose, vertical con lazo, nudo de cuerda y ojos pintados)
# =============================================================================
def construir_pez_colgado():
    comun.limpiar_escena()

    # Espina vertical en Unity: cabeza arriba (y ≈ 0.48), pedúnculo abajo (y ≈ 0.115),
    # cola ahorquillada llegando hasta y = 0.0 y lazo de cuerda subiendo hasta y ≈ 0.62.
    def espina(s):
        y = 0.484 - 0.370 * s
        x = 0.015 * math.sin(s * math.pi * 1.45 - 0.25) - 0.007 * s
        z = 0.016 * math.sin(s * math.pi * 1.15)
        return (x, y, z)

    def up(_s):
        return (-1.0, 0.0, 0.0)

    def roll(s):
        return math.radians(6.0 * math.sin(s * math.pi * 1.2))

    anillos_s = [
        0.048, 0.098, 0.155, 0.205, 0.227, 0.246, 0.285,
        0.37, 0.46, 0.56, 0.67, 0.78, 0.89, 0.96, 1.00,
    ]
    alto_d = 0.068
    alto_v = 0.070
    ancho_f = 0.044

    cuerpo = construir_cuerpo_pez(
        "cuerpo_colgado",
        espina,
        up,
        roll,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        anillos_s=anillos_s,
        seg_rad=12,
        material="pescado",
        boca_apertura=0.015,
        boca_corte=0.018,
        boca_prof=0.032,
        operculo_s=0.236,
        operculo_curva=0.080,
        operculo_relieve=0.15,
        operculo_surco=0.27,
        escala_cabeza=0.98,
        pedunculo=0.23,
        asimetria=0.038,
    )

    ojos = construir_ojos_pez(
        "colgado",
        espina,
        up,
        roll,
        alto_d,
        alto_v,
        ancho_f,
        s_ojo=0.130,
        altura_rel=0.26,
        radio_ojo=0.0155,
        radio_pupila=0.0074,
        desfase_pupila=(-0.10, 0.16),
        escala_cabeza=0.98,
        pedunculo=0.23,
        asimetria=0.038,
    )

    # Aleta dorsal dentada e irregular (eco de ig-girasol.png).
    dorsal = construir_dorsal_espina(
        "dorsal_colgado",
        espina,
        up,
        roll,
        s_inicio=0.30,
        s_fin=0.73,
        alturas=[0.006, 0.030, 0.022, 0.036, 0.028, 0.018, 0.029, 0.015, 0.005],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        escala_cabeza=0.98,
        pedunculo=0.23,
        inclinacion_atras=0.022,
        curva_lat=0.004,
        grosor_raiz=0.011,
        grosor_borde=0.0036,
        asimetria=0.038,
    )

    anal = construir_ventral_espina(
        "anal_colgado",
        espina,
        up,
        roll,
        s_inicio=0.61,
        s_fin=0.81,
        alturas=[0.006, 0.025, 0.021, 0.014, 0.005],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        escala_cabeza=0.98,
        pedunculo=0.23,
        inclinacion_atras=0.024,
        curva_lat=-0.003,
        grosor_raiz=0.0095,
        grosor_borde=0.0035,
        asimetria=0.038,
    )
    pelvica = construir_ventral_espina(
        "pelvica_colgado",
        espina,
        up,
        roll,
        s_inicio=0.41,
        s_fin=0.53,
        alturas=[0.005, 0.019, 0.015, 0.005],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        escala_cabeza=0.98,
        pedunculo=0.23,
        inclinacion_atras=0.020,
        curva_lat=0.003,
        grosor_raiz=0.009,
        grosor_borde=0.0035,
        asimetria=0.038,
    )

    pec_izq = construir_pectoral(
        "pec_izq_colgado",
        espina,
        up,
        roll,
        lado_signo=1.0,
        s_base=0.295,
        largo=0.068,
        ancho=0.036,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        dir_local=(0.88, -0.22, 0.34),
        curva_vec=(0.006, -0.004, -0.007),
        escala_cabeza=0.98,
        pedunculo=0.23,
        asimetria=0.038,
    )
    pec_der = construir_pectoral(
        "pec_der_colgado",
        espina,
        up,
        roll,
        lado_signo=-1.0,
        s_base=0.295,
        largo=0.066,
        ancho=0.035,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        dir_local=(0.90, -0.20, 0.32),
        curva_vec=(0.005, -0.004, -0.006),
        escala_cabeza=0.98,
        pedunculo=0.23,
        asimetria=0.038,
    )

    cola = construir_cola_ahorquillada(
        "cola_colgado",
        espina,
        up,
        roll,
        largo=0.114,
        apertura_sup=0.098,
        apertura_inf=0.090,
        prof_horquilla=0.48,
        grosor_base=0.015,
        grosor_borde=0.004,
        giro_cola_rad=math.radians(8.0),
        curva_lat=0.010,
        curva_arriba=0.005,
    )

    # Lazo de cuerda con nudo saliendo de la boca/agalla arriba (hasta y ≈ 0.62 m).
    p_boca = Vector(espina(0.0))
    pts_cuello = [
        comun.u(p_boca.x + 0.005, p_boca.y - 0.022, p_boca.z + 0.002),
        comun.u(p_boca.x + 0.003, p_boca.y + 0.002, p_boca.z + 0.003),
        comun.u(p_boca.x + 0.001, p_boca.y + 0.022, p_boca.z + 0.002),
    ]
    tramo_boca = comun.tubo_curvo("cuerda_boca", pts_cuello, [0.0062, 0.0068, 0.0072], lados=6, material="cuerda")

    cy_lazo = p_boca.y + 0.073
    rx_lazo = 0.032
    ry_lazo = 0.052
    pts_lazo = []
    n_lazo = 10
    for i in range(n_lazo):
        a = 2.0 * math.pi * i / n_lazo - math.pi * 0.5
        factor_x = 0.55 + 0.55 * (0.5 + 0.5 * math.sin(a))
        lx = p_boca.x + math.cos(a) * rx_lazo * factor_x
        ly = cy_lazo + math.sin(a) * ry_lazo
        lz = p_boca.z + math.cos(a) * 0.009
        pts_lazo.append(comun.u(lx, ly, lz))
    lazo = comun.tubo_curvo("cuerda_lazo", pts_lazo, 0.0070, lados=6, material="cuerda", cerrar=True)

    y_nudo = p_boca.y + 0.022
    pts_nudo = []
    for i in range(7):
        a = 2.0 * math.pi * i / 7.0
        nx = p_boca.x + math.cos(a) * 0.0135
        ny = y_nudo + math.sin(a) * 0.0055
        nz = p_boca.z + math.sin(a) * 0.0145
        pts_nudo.append(comun.u(nx, ny, nz))
    nudo = comun.tubo_curvo("cuerda_nudo", pts_nudo, 0.0090, lados=6, material="cuerda", cerrar=True)

    pts_cabo = [
        comun.u(p_boca.x + 0.008, y_nudo, p_boca.z + 0.005),
        comun.u(p_boca.x + 0.025, y_nudo - 0.006, p_boca.z + 0.010),
        comun.u(p_boca.x + 0.037, y_nudo - 0.018, p_boca.z + 0.012),
    ]
    cabo = comun.tubo_curvo("cuerda_cabo", pts_cabo, [0.0072, 0.0058, 0.0036], lados=5, material="cuerda")

    piezas_pez = [cuerpo, dorsal, anal, pelvica, pec_izq, pec_der, cola]
    comun.mano_de_dibujo(piezas_pez, amplitud=0.0028, frecuencia=7.5, semilla=11, proteger_suelo=False)
    piezas = piezas_pez + ojos + [tramo_boca, lazo, nudo, cabo]

    return comun.exportar_modelo(
        piezas,
        "Pescados/pez_colgado.fbx",
        max_tris=1500,
        angulo_arista=50.0,
        apoyar_suelo=True,
        centrar_xy=True,
    )


# =============================================================================
# 2. PEZ VIVO (Salto arqueado limpio en C, dorsal elegante y cola plena)
# =============================================================================
def construir_pez_vivo():
    comun.limpiar_escena()

    # Silueta limpia, regordeta, ágil y alegre inspirada en el pez que salta de color-lamina.png
    # y el salto fluido de ig-baile.png: arco en C gracioso en el plano lateral con leve coleo en Z
    # (sin tirabuzón ni torsión que aplaste la cabeza o ponga la cola de canto).
    def espina(s):
        x = -0.192 + 0.358 * s
        # Arco limpio en C suave de salto: hocico erguido entrando al arco, lomo alto, cola descendiendo alegre.
        y = 0.094 + 0.062 * math.sin(s * math.pi * 0.96 + 0.14) - 0.018 * s
        # Coleo sutil y natural en Z (nunca un retorcimiento extremo).
        z = 0.028 * math.sin(s * math.pi * 1.35 - 0.35)
        return (x, y, z)

    def up(_s):
        return (0.0, 1.0, 0.04)

    def roll(s):
        # Balanceo sutilísima de pez saltando (mantiene cabeza, ojos y cola ahorquillada en lectura plena).
        return math.radians(-4.0 + 10.0 * s)

    anillos_s = [
        0.048, 0.098, 0.155, 0.205, 0.227, 0.246, 0.295,
        0.38, 0.48, 0.58, 0.68, 0.78, 0.88, 0.95, 1.00,
    ]
    alto_d = 0.068
    alto_v = 0.064
    ancho_f = 0.050  # regordete, ágil y bien proporcionado

    cuerpo = construir_cuerpo_pez(
        "cuerpo_vivo",
        espina,
        up,
        roll,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        anillos_s=anillos_s,
        seg_rad=12,
        material="pescado",
        boca_apertura=0.016,
        boca_corte=0.018,
        boca_prof=0.032,
        operculo_s=0.236,
        operculo_curva=0.078,
        operculo_relieve=0.14,
        operculo_surco=0.26,
        escala_cabeza=1.02,
        pedunculo=0.21,
        asimetria=0.030,
    )

    ojos = construir_ojos_pez(
        "vivo",
        espina,
        up,
        roll,
        alto_d,
        alto_v,
        ancho_f,
        s_ojo=0.128,
        altura_rel=0.28,
        radio_ojo=0.0180,
        radio_pupila=0.0085,
        desfase_pupila=(-0.26, 0.14),  # mirada viva y alegre hacia delante-arriba
        escala_cabeza=1.02,
        pedunculo=0.21,
        asimetria=0.030,
    )

    # Aleta dorsal proporcionada, curva y elegante (~25 % de la altura del cuerpo, sin joroba ni vela).
    dorsal = construir_dorsal_espina(
        "dorsal_vivo",
        espina,
        up,
        roll,
        s_inicio=0.31,
        s_fin=0.71,
        alturas=[0.004, 0.022, 0.034, 0.032, 0.025, 0.028, 0.020, 0.011, 0.004],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        escala_cabeza=1.02,
        pedunculo=0.21,
        inclinacion_atras=0.028,
        curva_lat=-0.007,
        grosor_raiz=0.011,
        grosor_borde=0.0036,
        asimetria=0.030,
    )

    # Aletas pectorales desplegadas con agilidad hacia fuera y atrás (ig-baile.png).
    pec_izq = construir_pectoral(
        "pec_izq_vivo",
        espina,
        up,
        roll,
        lado_signo=1.0,
        s_base=0.295,
        largo=0.082,
        ancho=0.045,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        dir_local=(0.64, -0.26, 0.72),
        curva_vec=(0.012, 0.010, 0.008),
        altura_rel=-0.28,
        giro_pala_deg=28.0,
        escala_cabeza=1.02,
        pedunculo=0.21,
        grosor_raiz=0.010,
        grosor_borde=0.0035,
        asimetria=0.030,
    )
    pec_der = construir_pectoral(
        "pec_der_vivo",
        espina,
        up,
        roll,
        lado_signo=-1.0,
        s_base=0.295,
        largo=0.080,
        ancho=0.044,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        dir_local=(0.64, -0.26, 0.72),
        curva_vec=(0.012, 0.010, 0.008),
        altura_rel=-0.28,
        giro_pala_deg=-28.0,
        escala_cabeza=1.02,
        pedunculo=0.21,
        grosor_raiz=0.010,
        grosor_borde=0.0035,
        asimetria=0.030,
    )

    anal = construir_ventral_espina(
        "anal_vivo",
        espina,
        up,
        roll,
        s_inicio=0.61,
        s_fin=0.79,
        alturas=[0.005, 0.025, 0.022, 0.013, 0.004],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        escala_cabeza=1.02,
        pedunculo=0.21,
        inclinacion_atras=0.022,
        curva_lat=0.005,
        grosor_raiz=0.009,
        grosor_borde=0.0034,
        asimetria=0.030,
    )
    pelvica = construir_ventral_espina(
        "pelvica_vivo",
        espina,
        up,
        roll,
        s_inicio=0.40,
        s_fin=0.52,
        alturas=[0.005, 0.022, 0.018, 0.005],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        escala_cabeza=1.02,
        pedunculo=0.21,
        inclinacion_atras=0.020,
        curva_lat=-0.004,
        grosor_raiz=0.009,
        grosor_borde=0.0034,
        asimetria=0.030,
    )

    # Cola ahorquillada plena, abierta y vigorosa, alineada para lectura inmediata en silueta negra.
    cola = construir_cola_ahorquillada(
        "cola_vivo",
        espina,
        up,
        roll,
        largo=0.132,
        apertura_sup=0.106,
        apertura_inf=0.098,
        prof_horquilla=0.48,
        grosor_base=0.017,
        grosor_borde=0.004,
        giro_cola_rad=math.radians(7.0),
        curva_lat=-0.016,
        curva_arriba=0.010,
    )

    piezas_pez = [cuerpo, dorsal, pec_izq, pec_der, anal, pelvica, cola]
    comun.mano_de_dibujo(piezas_pez, amplitud=0.0024, frecuencia=6.8, semilla=23, proteger_suelo=False)
    piezas = piezas_pez + ojos

    return comun.exportar_modelo(
        piezas,
        "Pescados/pez_vivo.fbx",
        max_tris=1500,
        angulo_arista=50.0,
        apoyar_suelo=True,
        centrar_xy=True,
    )


# =============================================================================
# 3. PEZ FRITO (Pescado frito caribeño servido en bandeja de madera + gajo de limón)
# =============================================================================
def construir_pez_frito():
    comun.limpiar_escena()

    # 1) Bandeja/plato ovalado rústico de madera oscura apoyado en y = 0 (~0.54 × 0.04 × 0.32 m).
    bandeja = construir_bandeja_ovalada(
        "bandeja_frito",
        radio_x=0.270,
        radio_z=0.160,
        alto_borde=0.040,
        lados=16,
        material="madera_oscura",
    )

    # 2) Pescado entero frito tendido de lado sobre el fondo de la bandeja (y_fondo ≈ 0.014 m),
    # con leve diagonal natural (~7°), hocico y cola crujiente curvados hacia arriba por la fritura
    # y 3 tajadas limpias inclinadas a ~40° en diagonal natural.
    def espina(s):
        x = -0.192 + 0.352 * s
        z = -0.022 + 0.036 * s - 0.016 * math.sin(s * math.pi)
        # Descansa firmemente en el pozo de la bandeja; hocico y cola se encorvan arriba por el aceite.
        y = 0.048 + 0.032 * ((1.0 - min(1.0, s / 0.34)) ** 1.8) + 0.042 * ((max(0.0, (s - 0.62) / 0.38)) ** 1.7)
        return (x, y, z)

    # Lomo hacia -Z; así +R apunta arriba (+Y) con ligera inclinación hacia el espectador (+Z).
    def up(_s):
        return (0.04, 0.05, -1.0)

    def roll(s):
        return math.radians(7.0 - 2.0 * math.sin(s * math.pi))

    # Anillos en torno al opérculo y las 3 tajadas diagonales a ~38-40° (centros: 0.465, 0.560, 0.655).
    anillos_s = [
        0.048, 0.098, 0.155, 0.205, 0.227, 0.246, 0.295,
        0.425, 0.447, 0.465, 0.483,   # tajada 1
        0.512, 0.542, 0.560, 0.578,   # tajada 2
        0.608, 0.637, 0.655, 0.673,   # tajada 3
        0.745, 0.835, 0.905, 0.960, 1.00,
    ]
    alto_d = 0.088
    alto_v = 0.084
    ancho_f = 0.046

    cuerpo = construir_cuerpo_pez(
        "cuerpo_frito",
        espina,
        up,
        roll,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        anillos_s=anillos_s,
        seg_rad=12,
        material="pescado",
        boca_apertura=0.020,
        boca_corte=0.022,
        boca_prof=0.036,
        operculo_s=0.236,
        operculo_curva=0.076,
        operculo_relieve=0.16,
        operculo_surco=0.26,
        escala_cabeza=1.03,
        pedunculo=0.22,
        tajadas={
            "centros": [0.465, 0.560, 0.655],
            "profundidad": 0.022,
            "ancho": 0.018,
            "sesgo": 0.0,
            "sesgo_m": 0.064,  # cortes diagonales a ~39° limpios y sin tocar la aleta pectoral
            "rango": (0.420, 0.695),
        },
        aplastar_flanco_neg=0.38,
        asimetria=0.028,
    )

    ojos = construir_ojos_pez(
        "frito",
        espina,
        up,
        roll,
        alto_d,
        alto_v,
        ancho_f,
        s_ojo=0.130,
        altura_rel=0.28,
        radio_ojo=0.0185,
        radio_pupila=0.0082,
        desfase_pupila=(0.14, 0.24),  # mirada levemente ida/frita con encanto popular
        escala_cabeza=1.03,
        pedunculo=0.22,
        asimetria=0.028,
        lados_ojo=8,
        lados_pupila=6,
    )

    # Aletas ligeramente encrespadas y crujientes por la fritura.
    dorsal = construir_dorsal_espina(
        "dorsal_frito",
        espina,
        up,
        roll,
        s_inicio=0.30,
        s_fin=0.73,
        alturas=[0.005, 0.028, 0.020, 0.034, 0.026, 0.018, 0.028, 0.014, 0.005],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        escala_cabeza=1.03,
        pedunculo=0.22,
        inclinacion_atras=0.025,
        curva_lat=0.022,
        grosor_raiz=0.010,
        grosor_borde=0.0036,
        asimetria=0.028,
    )

    anal = construir_ventral_espina(
        "anal_frito",
        espina,
        up,
        roll,
        s_inicio=0.62,
        s_fin=0.80,
        alturas=[0.005, 0.024, 0.020, 0.012, 0.005],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        escala_cabeza=1.03,
        pedunculo=0.22,
        inclinacion_atras=0.020,
        curva_lat=0.016,
        grosor_raiz=0.009,
        grosor_borde=0.0034,
        asimetria=0.028,
    )

    pec_sup = construir_pectoral(
        "pec_sup_frito",
        espina,
        up,
        roll,
        lado_signo=1.0,
        s_base=0.275,
        largo=0.062,
        ancho=0.040,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        dir_local=(0.86, -0.38, 0.24),
        curva_vec=(0.006, -0.004, 0.010),
        altura_rel=-0.54,
        giro_pala_deg=50.0,
        escala_cabeza=1.03,
        pedunculo=0.22,
        grosor_raiz=0.0095,
        grosor_borde=0.0034,
        asimetria=0.028,
    )
    pec_inf = construir_pectoral(
        "pec_inf_frito",
        espina,
        up,
        roll,
        lado_signo=-1.0,
        s_base=0.285,
        largo=0.058,
        ancho=0.034,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        dir_local=(0.76, -0.58, 0.14),
        curva_vec=(0.004, -0.006, -0.006),
        altura_rel=-0.42,
        escala_cabeza=1.03,
        pedunculo=0.22,
        grosor_raiz=0.009,
        grosor_borde=0.0034,
        asimetria=0.028,
    )

    # Cola ahorquillada crujiente curvada claramente hacia arriba por el aceite caliente.
    cola = construir_cola_ahorquillada(
        "cola_frito",
        espina,
        up,
        roll,
        largo=0.114,
        apertura_sup=0.098,
        apertura_inf=0.090,
        prof_horquilla=0.46,
        grosor_base=0.014,
        grosor_borde=0.0038,
        giro_cola_rad=math.radians(8.0),
        curva_lat=0.042,
        curva_arriba=0.006,
    )

    # 3) Gajo de limón esculpido (`piedra_clara`) posado en la esquina delantera de la bandeja,
    # rompiendo limpiamente la silueta del plato con rasgo caribeño inconfundible.
    limon = construir_gajo_limon(
        "limon_frito",
        centro_u=(-0.152, 0.044, 0.088),
        largo=0.106,
        radio=0.046,
        rot_deg=(18.0, -28.0, 22.0),
        material="piedra_clara",
    )

    piezas_pez = [cuerpo, dorsal, anal, pec_sup, pec_inf, cola]
    comun.mano_de_dibujo(piezas_pez, amplitud=0.0018, frecuencia=6.8, semilla=37, proteger_suelo=False)
    piezas = [bandeja] + piezas_pez + ojos + [limon]

    return comun.exportar_modelo(
        piezas,
        "Pescados/pez_frito.fbx",
        max_tris=1500,
        angulo_arista=49.0,
        apoyar_suelo=True,
        centrar_xy=True,
    )


# =============================================================================
# 4. PEZ SOBRE HIELO (10 esquirlas cristalinas de hielo picado + pez fresco erguido con ojos)
# =============================================================================
def construir_pez_sobre_hielo():
    comun.limpiar_escena()

    # 1) Cama baja de 10 prismas pequeños, afilados y angulosos de hielo picado/quebrado (`hielo`),
    # apoyados en y = 0 para contrastar su perfil cristalino contra las curvas orgánicas del pez fresco.
    esquirlas_spec = [
        # (nombre, centro_u (X, Y, Z), radios_u (rx, ry, rz), rot_deg, semilla, caras)
        ("hielo_01", (-0.185, 0.038, -0.062), (0.072, 0.076, 0.072), (10.0, 18.0, -14.0), 41, 4),
        ("hielo_02", (-0.092, 0.042, -0.082), (0.080, 0.084, 0.074), (-8.0, -24.0, 10.0), 43, 5),
        ("hielo_03", (0.018, 0.040, -0.078), (0.078, 0.080, 0.074), (9.0, 28.0, -12.0), 47, 4),
        ("hielo_04", (0.120, 0.034, -0.054), (0.070, 0.068, 0.068), (-11.0, -16.0, 14.0), 53, 4),
        ("hielo_05", (-0.145, 0.032, 0.068), (0.076, 0.064, 0.074), (-12.0, 32.0, -9.0), 59, 4),
        ("hielo_06", (-0.030, 0.035, 0.082), (0.082, 0.070, 0.076), (8.0, -28.0, 11.0), 61, 5),
        ("hielo_07", (0.080, 0.031, 0.074), (0.074, 0.062, 0.070), (-9.0, 22.0, -13.0), 67, 4),
        ("hielo_08", (-0.232, 0.029, 0.016), (0.054, 0.058, 0.060), (16.0, 42.0, -18.0), 71, 4),
        ("hielo_09", (0.168, 0.026, 0.026), (0.056, 0.052, 0.058), (-14.0, -38.0, 16.0), 73, 4),
        ("hielo_10", (-0.056, 0.041, -0.004), (0.090, 0.082, 0.082), (5.0, 12.0, -6.0), 79, 5),
    ]
    piezas_hielo = [
        construir_esquirla_hielo(nom, cen, rad, rot, sem, car)
        for nom, cen, rad, rot, sem, car in esquirlas_spec
    ]

    # 2) Pescado entero fresco erguido con nitidez sobre la cama de hielo picado:
    # Cabeza levemente alzada a la izquierda, vientre anidado en los cristales centrales sin huecos,
    # dorsal proporcionada y cola ahorquillada saliendo con claridad sobre la arista derecha.
    def espina(s):
        x = -0.195 + 0.372 * s
        z = -0.038 + 0.082 * s - 0.014 * math.sin(s * math.pi)
        y = 0.146 - 0.024 * s - 0.010 * math.sin(s * math.pi * 0.85) - 0.010 * (max(0.0, (s - 0.65) / 0.35) ** 1.4)
        return (x, y, z)

    # Erguido con suave inclinación hacia el espectador (+Z) para que cabeza, ojo, dorsal y cola recorten limpio.
    def up(s):
        return (-0.06, 0.88 + 0.04 * math.sin(s * math.pi), -0.46)

    def roll(s):
        return math.radians(-6.0 + 8.0 * s)

    anillos_s = [
        0.048, 0.100, 0.156, 0.205, 0.227, 0.246, 0.295,
        0.39, 0.49, 0.60, 0.71, 0.82, 0.92, 1.00,
    ]
    alto_d = 0.072
    alto_v = 0.068
    ancho_f = 0.048

    cuerpo = construir_cuerpo_pez(
        "cuerpo_hielo",
        espina,
        up,
        roll,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        anillos_s=anillos_s,
        seg_rad=10,
        material="pescado",
        boca_apertura=0.015,
        boca_corte=0.018,
        boca_prof=0.032,
        operculo_s=0.236,
        operculo_curva=0.078,
        operculo_relieve=0.15,
        operculo_surco=0.26,
        escala_cabeza=1.0,
        pedunculo=0.22,
        aplastar_flanco_neg=0.12,
        asimetria=0.030,
    )

    ojos = construir_ojos_pez(
        "hielo",
        espina,
        up,
        roll,
        alto_d,
        alto_v,
        ancho_f,
        s_ojo=0.128,
        altura_rel=0.28,
        radio_ojo=0.0168,
        radio_pupila=0.0078,
        desfase_pupila=(-0.18, 0.10),
        escala_cabeza=1.0,
        pedunculo=0.22,
        asimetria=0.030,
    )

    # Aleta dorsal proporcionada (~26 % de la altura del cuerpo) recortándose con claridad sobre el hielo.
    dorsal = construir_dorsal_espina(
        "dorsal_hielo",
        espina,
        up,
        roll,
        s_inicio=0.30,
        s_fin=0.72,
        alturas=[0.005, 0.026, 0.038, 0.026, 0.036, 0.028, 0.016, 0.005],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        pedunculo=0.22,
        inclinacion_atras=0.024,
        curva_lat=0.008,
        grosor_raiz=0.010,
        grosor_borde=0.0035,
        asimetria=0.030,
    )

    pec_sup = construir_pectoral(
        "pec_sup_hielo",
        espina,
        up,
        roll,
        lado_signo=1.0,
        s_base=0.295,
        largo=0.078,
        ancho=0.046,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        dir_local=(0.82, -0.26, 0.42),
        curva_vec=(0.010, 0.006, 0.010),
        altura_rel=-0.30,
        giro_pala_deg=32.0,
        pedunculo=0.22,
        grosor_raiz=0.010,
        grosor_borde=0.0034,
        asimetria=0.030,
    )
    pec_inf = construir_pectoral(
        "pec_inf_hielo",
        espina,
        up,
        roll,
        lado_signo=-1.0,
        s_base=0.295,
        largo=0.062,
        ancho=0.034,
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        dir_local=(0.76, -0.48, 0.24),
        curva_vec=(0.004, -0.004, -0.008),
        pedunculo=0.22,
        grosor_raiz=0.009,
        grosor_borde=0.0034,
        asimetria=0.030,
    )

    anal = construir_ventral_espina(
        "anal_hielo",
        espina,
        up,
        roll,
        s_inicio=0.61,
        s_fin=0.79,
        alturas=[0.005, 0.024, 0.020, 0.012, 0.005],
        alto_dorsal=alto_d,
        alto_vientre=alto_v,
        ancho_flanco=ancho_f,
        pedunculo=0.22,
        inclinacion_atras=0.020,
        curva_lat=0.006,
        grosor_raiz=0.009,
        grosor_borde=0.0034,
        asimetria=0.030,
    )

    # Cola ahorquillada plena cayendo claramente por fuera de las esquirlas de hielo, sobre y = 0.015.
    cola = construir_cola_ahorquillada(
        "cola_hielo",
        espina,
        up,
        roll,
        largo=0.120,
        apertura_sup=0.098,
        apertura_inf=0.088,
        prof_horquilla=0.48,
        grosor_base=0.015,
        grosor_borde=0.0038,
        giro_cola_rad=math.radians(10.0),
        curva_lat=-0.014,
        curva_arriba=0.006,
    )

    piezas_pez = [cuerpo, dorsal, pec_sup, pec_inf, anal, cola]
    comun.mano_de_dibujo(piezas_pez, amplitud=0.0024, frecuencia=7.0, semilla=71, proteger_suelo=False)

    # Garantiza que el hielo picado sea siempre la base plana en y = 0.
    for v in cola.data.vertices:
        if v.co.z < 0.014:
            v.co.z = 0.014
    cola.data.update()

    piezas = piezas_pez + ojos + piezas_hielo

    return comun.exportar_modelo(
        piezas,
        "Pescados/pez_sobre_hielo.fbx",
        max_tris=1500,
        angulo_arista=50.0,
        apoyar_suelo=True,
        centrar_xy=True,
    )


def main():
    construir_pez_colgado()
    construir_pez_vivo()
    construir_pez_frito()
    construir_pez_sobre_hielo()


if __name__ == "__main__":
    main()
