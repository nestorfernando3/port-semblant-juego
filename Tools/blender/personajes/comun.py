"""Utilidades compartidas para modelar, aparejar y exportar los personajes de Port-Semblant."""

import math
import os
import bpy
import bmesh
from mathutils import Vector, Euler


# Nombres unificados de huesos: garantizan pose cooptada idéntica y gestos claros desde Unity.
HUESOS_BASE = [
    "Cadera",
    "Columna",
    "Pecho",
    "Cuello",
    "Cabeza",
    "Hombro.I", "Brazo.I", "Antebrazo.I", "Mano.I",
    "Hombro.D", "Brazo.D", "Antebrazo.D", "Mano.D",
    "Muslo.I", "Pierna.I", "Pie.I",
    "Muslo.D", "Pierna.D", "Pie.D",
]

# Ángulo canónico de pose A para los brazos en reposo (34 grados desde la vertical hacia fuera).
ANGULO_BRAZO_REPOSO = math.radians(34.0)

# Ranuras de material con orden fijo para mapear PortSemblant/Grisalla en Unity (_Valor y _Pigmento por parte).
RANURAS_MATERIAL = [
    ("Mat_PrendaPrincipal", (0.45, 0.45, 0.45, 1.0)),
    ("Mat_PrendaSecundaria", (0.62, 0.62, 0.62, 1.0)),
    ("Mat_Cuerpo", (0.76, 0.76, 0.76, 1.0)),
    ("Mat_Oscuro", (0.18, 0.18, 0.18, 1.0)),
    ("Mat_Tinta", (0.04, 0.04, 0.04, 1.0)),
    ("Mat_Objeto", (0.34, 0.34, 0.34, 1.0)),
]

MAT_PRENDA = 0
MAT_SECUNDARIA = 1
MAT_CUERPO = 2
MAT_OSCURO = 3
MAT_TINTA = 4
MAT_OBJETO = 5


def limpiar_escena():
    """Deja la escena vacía para construir un personaje desde cero."""
    bpy.ops.wm.read_factory_settings(use_empty=True)


def asegurar_materiales(obj):
    """Adjunta las seis ranuras de material estándar en orden fijo."""
    obj.data.materials.clear()
    for nombre, color in RANURAS_MATERIAL:
        mat = bpy.data.materials.get(nombre)
        if mat is None:
            mat = bpy.data.materials.new(nombre)
            mat.use_nodes = False
            mat.diffuse_color = color
        obj.data.materials.append(mat)


def ruido_organico(x, y, z, semilla=0):
    """Pequeña irregularidad determinista para evitar superficies mecánicas."""
    s = semilla * 1.731
    a = math.sin(x * 7.3 + y * 5.1 + z * 6.7 + s)
    b = math.cos(x * 13.1 - y * 9.7 + z * 4.3 - s * 1.9)
    return a * 0.6 + b * 0.4


def marco_curva(tangente, referencia=Vector((0.0, -1.0, 0.0))):
    """Calcula un par ortonormal estable alrededor de una tangente."""
    t = tangente.normalized()
    if abs(t.dot(referencia)) > 0.94:
        referencia = Vector((1.0, 0.0, 0.0))
    ejex = referencia.cross(t).normalized()
    ejey = t.cross(ejex).normalized()
    return ejex, ejey


def puntos_esqueleto(m):
    """
    Calcula las posiciones canónicas en pose A para cualquier proporción de personaje.
    En Blender: frente = -Y, arriba = +Z, izquierda del personaje = +X, derecha = -X.
    """
    sa = math.sin(ANGULO_BRAZO_REPOSO)
    ca = math.cos(ANGULO_BRAZO_REPOSO)
    dir_i = Vector((sa, 0.0, -ca))
    dir_d = Vector((-sa, 0.0, -ca))

    z_cad = m["z_cadera"]
    z_col = m["z_columna"]
    z_pec = m["z_pecho"]
    z_cue = m["z_cuello"]
    z_cab = m["z_cabeza"]
    z_cor = m["z_coronilla"]
    z_rod = m["z_rodilla"]
    z_tob = m["z_tobillo"]
    ax_cad = m["ancho_cadera"]
    ax_hom = m["ancho_hombro"]
    z_hom = m.get("z_hombro", z_pec + (z_cue - z_pec) * 0.68)
    l_br = m["largo_brazo"]
    l_ant = m["largo_antebrazo"]
    l_man = m["largo_mano"]

    hom_i = Vector((ax_hom, 0.0, z_hom))
    cod_i = hom_i + dir_i * l_br
    mun_i = cod_i + dir_i * l_ant
    ded_i = mun_i + dir_i * l_man

    hom_d = Vector((-ax_hom, 0.0, z_hom))
    cod_d = hom_d + dir_d * l_br
    mun_d = cod_d + dir_d * l_ant
    ded_d = mun_d + dir_d * l_man

    return {
        "cadera": Vector((0.0, 0.0, z_cad)),
        "columna": Vector((0.0, 0.0, z_col)),
        "pecho": Vector((0.0, 0.0, z_pec)),
        "cuello": Vector((0.0, 0.0, z_cue)),
        "cabeza": Vector((0.0, 0.0, z_cab)),
        "coronilla": Vector((0.0, 0.0, z_cor)),
        "clav_i": Vector((ax_hom * 0.35, 0.0, z_hom)),
        "clav_d": Vector((-ax_hom * 0.35, 0.0, z_hom)),
        "hombro_i": hom_i, "codo_i": cod_i, "muneca_i": mun_i, "dedos_i": ded_i, "dir_i": dir_i,
        "hombro_d": hom_d, "codo_d": cod_d, "muneca_d": mun_d, "dedos_d": ded_d, "dir_d": dir_d,
        "muslo_i": Vector((ax_cad, 0.0, z_cad - 0.03)),
        "rodilla_i": Vector((ax_cad, 0.0, z_rod)),
        "tobillo_i": Vector((ax_cad, 0.0, z_tob)),
        "punta_i": Vector((ax_cad, -0.17, 0.04)),
        "muslo_d": Vector((-ax_cad, 0.0, z_cad - 0.03)),
        "rodilla_d": Vector((-ax_cad, 0.0, z_rod)),
        "tobillo_d": Vector((-ax_cad, 0.0, z_tob)),
        "punta_d": Vector((-ax_cad, -0.17, 0.04)),
    }


def crear_armadura_canonica(nombre, m, extra_huesos=None):
    """
    Crea la armadura unificada en pose A canónica. Todos los huesos comparten orientaciones
    estándar para que PoseCooptada produzca la misma pose rígida en los cuatro vendedores.
    """
    j = puntos_esqueleto(m)
    definicion = [
        ("Cadera", None, j["cadera"], j["columna"]),
        ("Columna", "Cadera", j["columna"], j["pecho"]),
        ("Pecho", "Columna", j["pecho"], j["cuello"]),
        ("Cuello", "Pecho", j["cuello"], j["cabeza"]),
        ("Cabeza", "Cuello", j["cabeza"], j["coronilla"]),

        ("Hombro.I", "Pecho", j["clav_i"], j["hombro_i"]),
        ("Brazo.I", "Hombro.I", j["hombro_i"], j["codo_i"]),
        ("Antebrazo.I", "Brazo.I", j["codo_i"], j["muneca_i"]),
        ("Mano.I", "Antebrazo.I", j["muneca_i"], j["dedos_i"]),

        ("Hombro.D", "Pecho", j["clav_d"], j["hombro_d"]),
        ("Brazo.D", "Hombro.D", j["hombro_d"], j["codo_d"]),
        ("Antebrazo.D", "Brazo.D", j["codo_d"], j["muneca_d"]),
        ("Mano.D", "Antebrazo.D", j["muneca_d"], j["dedos_d"]),

        ("Muslo.I", "Cadera", j["muslo_i"], j["rodilla_i"]),
        ("Pierna.I", "Muslo.I", j["rodilla_i"], j["tobillo_i"]),
        ("Pie.I", "Pierna.I", j["tobillo_i"], j["punta_i"]),

        ("Muslo.D", "Cadera", j["muslo_d"], j["rodilla_d"]),
        ("Pierna.D", "Muslo.D", j["rodilla_d"], j["tobillo_d"]),
        ("Pie.D", "Pierna.D", j["tobillo_d"], j["punta_d"]),
    ]
    if m.get("con_objeto_d", False):
        definicion.append(("Objeto.D", "Mano.D", j["dedos_d"], j["dedos_d"] + Vector((0.0, 0.0, -0.18))))
    if m.get("con_objeto_i", False):
        definicion.append(("Objeto.I", "Mano.I", j["dedos_i"], j["dedos_i"] + Vector((0.0, 0.0, -0.18))))
    if m.get("con_pelo", False):
        definicion.append(("Pelo", "Cabeza", j["cabeza"] + Vector((0.0, 0.09, 0.05)), j["pecho"] + Vector((0.0, 0.14, -0.05))))
    if m.get("con_faldilla", False):
        definicion.append(("Faldilla", "Cadera", j["cadera"] + Vector((0.0, 0.02, -0.06)), Vector((0.0, 0.04, j["cadera"].z * 0.42))))
    if extra_huesos:
        definicion.extend(extra_huesos)

    arm_data = bpy.data.armatures.new(nombre + "_Arm")
    arm_obj = bpy.data.objects.new(nombre, arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    edit_bones = arm_data.edit_bones
    creados = {}
    for b_nombre, padre, cabeza, cola in definicion:
        eb = edit_bones.new(b_nombre)
        eb.head = Vector(cabeza)
        eb.tail = Vector(cola)
        if (eb.tail - eb.head).length < 0.02:
            eb.tail = eb.head + Vector((0.0, 0.0, 0.06))
        eb.roll = 0.0
        if padre and padre in creados:
            eb.parent = creados[padre]
            eb.use_connect = False
        creados[b_nombre] = eb

    bpy.ops.object.mode_set(mode="OBJECT")
    return arm_obj, j


class ConstructorMalla:
    """Acumula piezas escultóricas con ranuras de material y grupos de peso de huesos."""

    def __init__(self, nombre):
        self.nombre = nombre
        self.bm = bmesh.new()
        self.capa_deform = self.bm.verts.layers.deform.new()
        self.indice_grupo = {}
        self.nombres_grupos = []

    def grupo(self, nombre_hueso):
        if nombre_hueso not in self.indice_grupo:
            self.indice_grupo[nombre_hueso] = len(self.nombres_grupos)
            self.nombres_grupos.append(nombre_hueso)
        return self.indice_grupo[nombre_hueso]

    def _asignar_pesos(self, vert, pesos):
        dvert = vert[self.capa_deform]
        total = sum(w for _, w in pesos if w > 0.0)
        if total <= 1e-6:
            return
        for hueso, w in pesos:
            if w > 0.0:
                dvert[self.grupo(hueso)] = w / total

    def anadir_loft(
        self,
        anillos,
        segmentos=14,
        mat_idx=0,
        cerrar_abajo=True,
        cerrar_arriba=True,
        ruido=0.0,
        semilla=0,
    ):
        """Crea un volumen orgánico a partir de anillos con pesos por anillo."""
        malla_anillos = []
        for idx_r, ring in enumerate(anillos):
            c = Vector(ring["centro"])
            rx = ring["rx"]
            ry = ring.get("ry", rx)
            rot = Euler(ring.get("rot", (0.0, 0.0, 0.0)), "XYZ").to_matrix()
            pesos = ring.get("pesos", [("Cadera", 1.0)])
            pliegues = ring.get("pliegues", None)
            forma_fn = ring.get("forma", None)

            verts_ring = []
            for s in range(segmentos):
                ang = (2.0 * math.pi * s) / segmentos
                ca, sa = math.cos(ang), math.sin(ang)
                if forma_fn is not None:
                    lx, ly = forma_fn(ang, rx, ry)
                else:
                    escala = 1.0
                    if pliegues is not None:
                        n_p, amp_p, fase_p = pliegues
                        escala += math.sin(ang * n_p + fase_p) * amp_p
                    lx = ca * rx * escala
                    ly = sa * ry * escala

                p = c + rot @ Vector((lx, ly, 0.0))
                if ruido > 0.0:
                    radial = p - c
                    if radial.length > 1e-5:
                        p = p + radial.normalized() * (ruido_organico(p.x, p.y, p.z, semilla + idx_r * 0.37) * ruido)
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, pesos)
                verts_ring.append(v)
            malla_anillos.append(verts_ring)

        for r in range(len(malla_anillos) - 1):
            a, b = malla_anillos[r], malla_anillos[r + 1]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((a[s], a[sn], b[sn], b[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

        if cerrar_abajo and malla_anillos:
            ring0 = anillos[0]
            vc = self.bm.verts.new(Vector(ring0["centro"]))
            self._asignar_pesos(vc, ring0.get("pesos", [("Cadera", 1.0)]))
            a = malla_anillos[0]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((vc, a[sn], a[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

        if cerrar_arriba and malla_anillos:
            ringn = anillos[-1]
            vc = self.bm.verts.new(Vector(ringn["centro"]))
            self._asignar_pesos(vc, ringn.get("pesos", [("Cadera", 1.0)]))
            a = malla_anillos[-1]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((vc, a[s], a[sn]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

    def anadir_tubo(
        self,
        puntos,
        radios,
        pesos_por_punto,
        segmentos=10,
        mat_idx=0,
        aplastamiento=1.0,
        cerrar_inicio=True,
        cerrar_fin=True,
        ruido=0.0,
        semilla=0,
        referencia=Vector((0.0, -1.0, 0.0)),
    ):
        """Crea un tubo orgánico siguiendo una polilínea 3D."""
        pts = [Vector(p) for p in puntos]
        n = len(pts)
        anillos_verts = []
        ejex_prev = None

        for i in range(n):
            if i == 0:
                tang = pts[1] - pts[0]
            elif i == n - 1:
                tang = pts[-1] - pts[-2]
            else:
                tang = pts[i + 1] - pts[i - 1]
            if tang.length < 1e-6:
                tang = Vector((0.0, 0.0, 1.0))
            tang.normalize()

            if ejex_prev is None:
                ejex, ejey = marco_curva(tang, referencia)
            else:
                proy = ejex_prev - tang * ejex_prev.dot(tang)
                if proy.length < 1e-5:
                    ejex, ejey = marco_curva(tang, referencia)
                else:
                    ejex = proy.normalized()
                    ejey = tang.cross(ejex).normalized()
            ejex_prev = ejex

            rad = radios[i]
            rx, ry = (rad[0], rad[1]) if isinstance(rad, (tuple, list)) else (rad, rad * aplastamiento)
            pesos = pesos_por_punto[i]
            verts_ring = []
            for s in range(segmentos):
                ang = (2.0 * math.pi * s) / segmentos
                offset = ejex * (math.cos(ang) * rx) + ejey * (math.sin(ang) * ry)
                p = pts[i] + offset
                if ruido > 0.0 and offset.length > 1e-5:
                    p = p + offset.normalized() * (ruido_organico(p.x, p.y, p.z, semilla + i) * ruido)
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, pesos)
                verts_ring.append(v)
            anillos_verts.append(verts_ring)

        for i in range(n - 1):
            a, b = anillos_verts[i], anillos_verts[i + 1]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((a[s], a[sn], b[sn], b[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

        if cerrar_inicio:
            vc = self.bm.verts.new(pts[0])
            self._asignar_pesos(vc, pesos_por_punto[0])
            a = anillos_verts[0]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((vc, a[sn], a[s]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

        if cerrar_fin:
            vc = self.bm.verts.new(pts[-1])
            self._asignar_pesos(vc, pesos_por_punto[-1])
            a = anillos_verts[-1]
            for s in range(segmentos):
                sn = (s + 1) % segmentos
                try:
                    f = self.bm.faces.new((vc, a[s], a[sn]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass

    def anadir_ovoide(
        self,
        centro,
        radios,
        rot=(0.0, 0.0, 0.0),
        pesos=None,
        seg_u=14,
        seg_v=10,
        mat_idx=0,
        ruido=0.0,
        semilla=0,
        deformar=None,
    ):
        """Crea un volumen escultórico redondeado y asimétrico."""
        if pesos is None:
            pesos = [("Cabeza", 1.0)]
        c = Vector(centro)
        rx, ry, rz = radios
        m_rot = Euler(rot, "XYZ").to_matrix()
        anillos = []
        for j in range(1, seg_v):
            phi = math.pi * j / seg_v
            sp, cp = math.sin(phi), math.cos(phi)
            verts = []
            for i in range(seg_u):
                theta = 2.0 * math.pi * i / seg_u
                lx = math.cos(theta) * sp * rx
                ly = math.sin(theta) * sp * ry
                lz = -cp * rz
                if deformar is not None:
                    lx, ly, lz = deformar(lx, ly, lz, theta, phi)
                p = c + m_rot @ Vector((lx, ly, lz))
                if ruido > 0.0:
                    d = p - c
                    if d.length > 1e-5:
                        p = p + d.normalized() * (ruido_organico(p.x, p.y, p.z, semilla) * ruido)
                v = self.bm.verts.new(p)
                self._asignar_pesos(v, pesos)
                verts.append(v)
            anillos.append(verts)

        polo_abajo = Vector(deformar(0.0, 0.0, -rz, 0.0, 0.0)) if deformar else Vector((0.0, 0.0, -rz))
        polo_arriba = Vector(deformar(0.0, 0.0, rz, 0.0, math.pi)) if deformar else Vector((0.0, 0.0, rz))
        v_abajo = self.bm.verts.new(c + m_rot @ polo_abajo)
        v_arriba = self.bm.verts.new(c + m_rot @ polo_arriba)
        self._asignar_pesos(v_abajo, pesos)
        self._asignar_pesos(v_arriba, pesos)

        for i in range(seg_u):
            inext = (i + 1) % seg_u
            try:
                f = self.bm.faces.new((v_abajo, anillos[0][inext], anillos[0][i]))
                f.material_index = mat_idx
                f.smooth = True
            except ValueError:
                pass
        for j in range(len(anillos) - 1):
            a, b = anillos[j], anillos[j + 1]
            for i in range(seg_u):
                inext = (i + 1) % seg_u
                try:
                    f = self.bm.faces.new((a[i], a[inext], b[inext], b[i]))
                    f.material_index = mat_idx
                    f.smooth = True
                except ValueError:
                    pass
        ultimo = anillos[-1]
        for i in range(seg_u):
            inext = (i + 1) % seg_u
            try:
                f = self.bm.faces.new((v_arriba, ultimo[i], ultimo[inext]))
                f.material_index = mat_idx
                f.smooth = True
            except ValueError:
                pass

    def anadir_mano(
        self,
        muneca,
        dir_dedos,
        dir_pulgar,
        escala=1.0,
        hueso="Mano.D",
        mat_idx=MAT_CUERPO,
        curva=0.32,
        separar_indice=True,
    ):
        """Mano escultórica grande al estilo de «Muerte y mano»."""
        o = Vector(muneca)
        fwd = Vector(dir_dedos).normalized()
        lat = Vector(dir_pulgar).normalized()
        palma = fwd.cross(lat)
        if palma.length < 1e-5:
            palma = Vector((0.0, -1.0, 0.0))
        palma.normalize()
        lat = palma.cross(fwd).normalized()

        pesos = [(hueso, 1.0)]
        largo_palma = 0.105 * escala
        ancho_palma = 0.052 * escala
        grosor_palma = 0.023 * escala

        pts_palma = [
            o,
            o + fwd * (largo_palma * 0.48) + palma * (0.007 * escala),
            o + fwd * largo_palma + palma * (0.014 * escala),
        ]
        rads_palma = [
            (ancho_palma * 0.66, grosor_palma * 0.90),
            (ancho_palma * 1.04, grosor_palma),
            (ancho_palma * 1.00, grosor_palma * 0.78),
        ]
        # marco_curva da el eje X perpendicular a la referencia: con `palma`, el ancho cae hacia el pulgar y los nudillos.
        self.anadir_tubo(pts_palma, rads_palma, [pesos] * 3, segmentos=8, mat_idx=mat_idx, referencia=palma)

        base_pulgar = o + fwd * (largo_palma * 0.30) + lat * (ancho_palma * 0.62) + palma * (0.006 * escala)
        dir_p1 = (fwd * 0.62 + lat * 0.78 + palma * 0.22).normalized()
        dir_p2 = (fwd * 0.80 + lat * 0.45 + palma * 0.42).normalized()
        pts_pulgar = [
            base_pulgar,
            base_pulgar + dir_p1 * (0.056 * escala),
            base_pulgar + dir_p1 * (0.056 * escala) + dir_p2 * (0.048 * escala),
        ]
        self.anadir_tubo(
            pts_pulgar, [0.020 * escala, 0.016 * escala, 0.012 * escala], [pesos] * 3,
            segmentos=5, mat_idx=mat_idx, referencia=palma,
        )

        nudillos = pts_palma[-1]
        dedos_spec = [
            (0.68, 0.098, 0.0135, curva * (0.62 if separar_indice else 1.0)),
            (0.14, 0.106, 0.0152, curva * 1.04),
            (-0.42, 0.095, 0.0142, curva * 1.18),
            (-0.86, 0.076, 0.0115, curva * 1.30),
        ]
        for off_lat, largo, r_d, curv in dedos_spec:
            base = nudillos + lat * (ancho_palma * off_lat)
            d1 = (fwd + palma * (curv * 0.52) + lat * (off_lat * 0.09)).normalized()
            d2 = (fwd * (1.0 - curv * 0.32) + palma * (curv * 1.12)).normalized()
            pts_d = [
                base,
                base + d1 * (largo * 0.54 * escala),
                base + d1 * (largo * 0.54 * escala) + d2 * (largo * 0.48 * escala),
            ]
            self.anadir_tubo(
                pts_d, [r_d * escala, r_d * 0.84 * escala, r_d * 0.56 * escala], [pesos] * 3,
                segmentos=5, mat_idx=mat_idx, referencia=lat,
            )

    def anadir_brazo_canonico(
        self,
        j,
        lado,
        r_hombro,
        r_codo,
        r_muneca,
        mat_manga=MAT_PRENDA,
        mat_antebrazo=MAT_CUERPO,
        mat_mano=MAT_CUERPO,
        manga_corta=False,
        escala_mano=1.28,
        curva_mano=0.35,
        puño_ancho=1.0,
    ):
        """
        Construye brazo articulado en la dirección canónica de pose A, con pesos suaves entre
        Pecho, Hombro, Brazo, Antebrazo y Mano, y una mano expresiva al final.
        lado: 'D' (derecha, -X) o 'I' (izquierda, +X).
        """
        suf = "." + lado
        key = lado.lower()
        p_hom = j["hombro_" + key]
        p_cod = j["codo_" + key]
        p_mun = j["muneca_" + key]
        d = j["dir_" + key]
        signo_x = -1.0 if lado == "D" else 1.0

        # Inserta el nacimiento del hombro suavemente dentro del torso para evitar cortes planos en la tinta.
        p_raiz = Vector((signo_x * abs(j["clav_" + key].x) * 0.45, 0.0, p_hom.z - 0.015))
        p_clav = j["clav_" + key].lerp(p_hom, 0.55)
        p_mid1 = p_hom.lerp(p_cod, 0.50)
        p_mid2 = p_cod.lerp(p_mun, 0.48)
        p_cuff = p_cod.lerp(p_mun, 0.86)

        if manga_corta:
            # Manga ancha hasta el codo + antebrazo desnudo teñido con la paleta (sin color de piel).
            pts_m = [p_raiz, p_clav, p_hom, p_mid1, p_cod]
            rads_m = [r_hombro * 0.68, r_hombro * 0.96, r_hombro * 1.10, r_hombro * 0.98, r_codo * 1.24 * puño_ancho]
            pesos_m = [
                [("Pecho", 0.85), ("Hombro" + suf, 0.15)],
                [("Pecho", 0.50), ("Hombro" + suf, 0.50)],
                [("Hombro" + suf, 0.40), ("Brazo" + suf, 0.60)],
                [("Brazo" + suf, 1.0)],
                [("Brazo" + suf, 0.65), ("Antebrazo" + suf, 0.35)],
            ]
            self.anadir_tubo(pts_m, rads_m, pesos_m, segmentos=10, mat_idx=mat_manga, cerrar_fin=True)

            pts_a = [p_hom.lerp(p_cod, 0.85), p_cod, p_mid2, p_mun]
            rads_a = [r_codo * 0.88, r_codo * 0.86, r_codo * 0.72, r_muneca]
            pesos_a = [
                [("Brazo" + suf, 0.80), ("Antebrazo" + suf, 0.20)],
                [("Brazo" + suf, 0.45), ("Antebrazo" + suf, 0.55)],
                [("Antebrazo" + suf, 1.0)],
                [("Antebrazo" + suf, 0.45), ("Mano" + suf, 0.55)],
            ]
            self.anadir_tubo(pts_a, rads_a, pesos_a, segmentos=8, mat_idx=mat_antebrazo)
        else:
            # Manga larga hasta la muñeca con puño marcado y muñeca fina saliendo.
            pts_m = [p_raiz, p_clav, p_hom, p_mid1, p_cod, p_mid2, p_cuff]
            rads_m = [r_hombro * 0.68, r_hombro * 0.94, r_hombro * 1.08, r_hombro * 0.92, r_codo * 1.02, r_codo * 0.92, r_muneca * 1.24 * puño_ancho]
            pesos_m = [
                [("Pecho", 0.85), ("Hombro" + suf, 0.15)],
                [("Pecho", 0.50), ("Hombro" + suf, 0.50)],
                [("Hombro" + suf, 0.40), ("Brazo" + suf, 0.60)],
                [("Brazo" + suf, 1.0)],
                [("Brazo" + suf, 0.50), ("Antebrazo" + suf, 0.50)],
                [("Antebrazo" + suf, 1.0)],
                [("Antebrazo" + suf, 0.82), ("Mano" + suf, 0.18)],
            ]
            self.anadir_tubo(pts_m, rads_m, pesos_m, segmentos=10, mat_idx=mat_manga)
            self.anadir_tubo(
                [p_cuff, p_mun], [r_muneca * 0.94, r_muneca * 0.92],
                [[("Antebrazo" + suf, 0.65), ("Mano" + suf, 0.35)], [("Antebrazo" + suf, 0.35), ("Mano" + suf, 0.65)]],
                segmentos=7, mat_idx=mat_antebrazo,
            )

        # Pulgar apuntando hacia delante (-Y) para que la palma mire hacia el cuerpo en pose A.
        dir_pulgar = Vector((-signo_x * 0.15, -0.98, 0.08)).normalized()
        self.anadir_mano(
            p_mun, d, dir_pulgar, escala=escala_mano, hueso="Mano" + suf,
            mat_idx=mat_mano, curva=curva_mano, separar_indice=True,
        )

    def anadir_pierna_canonica(
        self,
        j,
        lado,
        r_muslo,
        r_rodilla,
        r_tobillo,
        mat_pantalon=MAT_SECUNDARIA,
        mat_bota=MAT_OSCURO,
        largo_pie=0.20,
        ancho_pie=0.068,
        altura_bota=0.14,
        bota_acampanada=False,
    ):
        """Pierna articulada con pantalón y bota direccional real (nunca pies de bolita)."""
        suf = "." + lado
        key = lado.lower()
        p_mus = j["muslo_" + key]
        p_rod = j["rodilla_" + key]
        p_tob = j["tobillo_" + key]

        # Pantalón desde cadera hasta inicio de bota.
        p_sup = p_mus + Vector((0.0, 0.0, 0.05))
        p_mid_m = p_mus.lerp(p_rod, 0.5)
        p_fin_pant = Vector((p_tob.x, p_tob.y, max(p_tob.z, altura_bota * 0.85)))
        p_mid_p = p_rod.lerp(p_fin_pant, 0.5)

        self.anadir_tubo(
            [p_sup, p_mus, p_mid_m, p_rod, p_mid_p, p_fin_pant],
            [r_muslo * 1.05, r_muslo, r_muslo * 0.92, r_rodilla, (r_rodilla + r_tobillo) * 0.52, r_tobillo],
            [
                [("Cadera", 0.65), ("Muslo" + suf, 0.35)],
                [("Cadera", 0.30), ("Muslo" + suf, 0.70)],
                [("Muslo" + suf, 1.0)],
                [("Muslo" + suf, 0.50), ("Pierna" + suf, 0.50)],
                [("Pierna" + suf, 1.0)],
                [("Pierna" + suf, 0.85), ("Pie" + suf, 0.15)],
            ],
            segmentos=9, mat_idx=mat_pantalon,
        )

        # Caña de bota (normal o alta acampanada de agua).
        z_suela = 0.045
        p_b0 = Vector((p_tob.x, p_tob.y, z_suela * 1.1))
        p_b1 = Vector((p_tob.x, p_tob.y, altura_bota))
        r_b_top = r_tobillo * (1.28 if bota_acampanada else 1.06)
        self.anadir_tubo(
            [p_b0, p_b0.lerp(p_b1, 0.65), p_b1],
            [ancho_pie * 0.92, r_tobillo * 1.06, r_b_top],
            [
                [("Pie" + suf, 0.75), ("Pierna" + suf, 0.25)],
                [("Pierna" + suf, 0.90), ("Pie" + suf, 0.10)],
                [("Pierna" + suf, 1.0)],
            ],
            segmentos=8, mat_idx=mat_bota,
        )

        # Pie y puntera direccional hacia delante (-Y), suela apoyada en Z=0.
        p_talon = Vector((p_tob.x, p_tob.y + largo_pie * 0.30, z_suela))
        p_empeine = Vector((p_tob.x, p_tob.y - largo_pie * 0.22, z_suela * 1.18))
        p_punta = Vector((p_tob.x, p_tob.y - largo_pie * 0.74, z_suela * 0.72))
        pesos_pie = [("Pie" + suf, 1.0)]
        self.anadir_tubo(
            [p_talon, p_empeine, p_punta],
            [(ancho_pie * 0.86, z_suela), (ancho_pie * 0.96, z_suela * 1.15), (ancho_pie * 0.62, z_suela * 0.68)],
            [pesos_pie] * 3, segmentos=8, mat_idx=mat_bota, referencia=Vector((1.0, 0.0, 0.0)),
        )

    def anadir_rostro_trazo(
        self,
        centro_cabeza,
        radios_cabeza,
        rot_cabeza=(0.0, 0.0, 0.0),
        hueso="Cabeza",
        estilo="arco",
        escala=1.0,
    ):
        """
        Una sola línea de tinta continua que dibuja ceja y nariz de un trazo.
        Sin ojos blancos ni labios marcados.
        """
        c = Vector(centro_cabeza)
        rx, ry, rz = radios_cabeza
        m_rot = Euler(rot_cabeza, "XYZ").to_matrix()
        pesos = [(hueso, 1.0)]

        if estilo == "largo":
            curva_rel = [
                (-0.48, -0.85, 0.22), (-0.22, -0.99, 0.30), (0.02, -1.04, 0.22),
                (0.03, -1.08, 0.02), (0.05, -1.13, -0.18), (-0.04, -1.04, -0.26),
            ]
            grosor = [0.0046, 0.0076, 0.0070, 0.0064, 0.0070, 0.0042]
        elif estilo == "ancho":
            curva_rel = [
                (-0.52, -0.83, 0.16), (-0.18, -1.00, 0.22), (0.04, -1.04, 0.16),
                (0.04, -1.07, -0.02), (0.07, -1.10, -0.16), (-0.07, -1.03, -0.20),
            ]
            grosor = [0.0056, 0.0086, 0.0076, 0.0068, 0.0076, 0.0050]
        elif estilo == "anguloso":
            curva_rel = [
                (-0.46, -0.85, 0.14), (-0.14, -1.01, 0.26), (0.04, -1.05, 0.20),
                (0.01, -1.08, 0.00), (0.05, -1.13, -0.20), (-0.03, -1.04, -0.26),
            ]
            grosor = [0.0048, 0.0076, 0.0066, 0.0060, 0.0068, 0.0040]
        else:
            curva_rel = [
                (-0.44, -0.86, 0.20), (-0.16, -1.01, 0.27), (0.03, -1.05, 0.20),
                (0.02, -1.07, 0.02), (0.04, -1.11, -0.15), (-0.05, -1.03, -0.22),
            ]
            grosor = [0.0048, 0.0075, 0.0068, 0.0062, 0.0068, 0.0042]

        pts = [c + m_rot @ Vector((u * rx, v * ry, w * rz)) for (u, v, w) in curva_rel]
        rads = [g * escala for g in grosor]
        self.anadir_tubo(
            pts, rads, [pesos] * len(pts),
            segmentos=5, mat_idx=MAT_TINTA, aplastamiento=0.65,
            referencia=Vector((0.0, -1.0, 0.0)),
        )

    def finalizar(self):
        """Convierte el bmesh en objeto Mesh de Blender conservando todas las ranuras de material y grupos de vértices."""
        bmesh.ops.recalc_face_normals(self.bm, faces=self.bm.faces)
        mesh = bpy.data.meshes.new(self.nombre)
        obj = bpy.data.objects.new(self.nombre, mesh)
        bpy.context.scene.collection.objects.link(obj)
        # Las ranuras de material deben existir en la malla ANTES de bm.to_mesh o Blender 4.2 las resetea a 0.
        asegurar_materiales(obj)
        self.bm.to_mesh(mesh)
        self.bm.free()

        for nombre_g in self.nombres_grupos:
            obj.vertex_groups.new(name=nombre_g)

        return obj


def contar_triangulos(obj):
    """Cuenta los triángulos exactos tras triangular caras poligonales."""
    return sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)


def vincular_armadura(obj_malla, arm_obj):
    """Emparenta la malla a la armadura y añade el modificador Armature."""
    obj_malla.parent = arm_obj
    mod = obj_malla.modifiers.new(name="Armature", type="ARMATURE")
    mod.object = arm_obj
    mod.use_vertex_groups = True


def exportar_fbx(arm_obj, obj_malla, ruta_fbx, limite_triangulos=5000):
    """Verifica presupuesto de triángulos y exporta la pareja armadura + malla a FBX para Unity."""
    tris = contar_triangulos(obj_malla)
    if tris > limite_triangulos:
        raise RuntimeError(f"{obj_malla.name} supera el presupuesto: {tris} > {limite_triangulos} triángulos")

    os.makedirs(os.path.dirname(os.path.abspath(ruta_fbx)), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    obj_malla.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    bpy.ops.export_scene.fbx(
        filepath=ruta_fbx,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=False,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        axis_forward="-Z",
        axis_up="Y",
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False,
        bake_anim=False,
    )
    print(f"[Port-Semblant] Exportado {ruta_fbx} ({tris} triángulos)")
    return tris
