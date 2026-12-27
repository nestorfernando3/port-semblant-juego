"""
Poses revisadas (iteración 2) de los 10 habitantes del Mundo 5 (Barrio Viejo):
- Pose cooptada del cartel del mundo 5 (FACHADA): cuerpo frontal plano de pared pintada,
  brazo derecho en ángulo rígido de toldo (horizontal corta desde codo abajo) y brazo izquierdo
  firme abajo-separado del muslo para que farol (#1), atillo (#8) y llaves (#10) nunca se peguen
  al brazo derecho ni al torso.
- 10 gestos propios sin duplicaciones: #5 sacado de la sentadilla a paso vivo en torsión,
  #9 con el marco hueco abierto de frente decidiendo su encuadre, #2 con cinta frontal en S,
  #1 alzando el farol calado, #8 y #10 con siluetas y gestos completamente distintos.
Sincronizado 1:1 con GestosMundo5.cs.
"""

# Pose cooptada común del Mundo 5: FACHADA (en espacio raíz Unity: +X der, +Y arriba, +Z frente).
POSE_CARTEL_MUNDO5 = {
    "DesplazamientoCadera": (0.0, 0.0, 0.0),
    "Cadera": (0.0, 0.0, 0.0),
    "Columna": (0.0, 0.0, 0.0),
    "Pecho": (0.0, 0.0, 0.0),
    "Cuello": (0.0, 0.0, 0.0),
    "Cabeza": (0.0, 0.0, 0.0),
    # Brazo derecho: codo pegado y antebrazo plano hacia fuera a 90° (toldo de CartelImpresoFachada).
    "HombroD": (0.0, 0.0, -4.0),
    "BrazoD": (0.0, 0.0, -14.0),
    "AntebrazoD": (0.0, 0.0, 74.0),
    "ManoD": (0.0, 0.0, -4.0),
    # Brazo izquierdo recto abajo ligeramente separado (10 cm de aire: deja respirar farol, atillo y llaves!).
    "HombroI": (0.0, 0.0, 4.0),
    "BrazoI": (0.0, 0.0, 12.0),
    "AntebrazoI": (-4.0, 0.0, -6.0),
    "ManoI": (0.0, 0.0, 0.0),
    # Pies paralelos en dintel.
    "MusloD": (0.0, 0.0, 0.0),
    "PiernaD": (0.0, 0.0, 0.0),
    "PieD": (0.0, 0.0, 0.0),
    "MusloI": (0.0, 0.0, 0.0),
    "PiernaI": (0.0, 0.0, 0.0),
    "PieI": (0.0, 0.0, 0.0),
    "ObjetoD": (0.0, 0.0, 0.0),
    "ObjetoI": (0.0, 0.0, 0.0),
    "Pelo": (0.0, 0.0, 0.0),
    "Faldilla": (0.0, 0.0, 0.0),
}

# Poses base de gesto propio (instante característico t=0, sincronizado con GestosMundo5.cs).
GESTOS_MUNDO5 = {
    # ---- SIGNO CLAVE (casa-postal) ----
    "quienes-habitan": {
        # Alumbra el umbral: codo izquierdo doblado ALZANDO el farol calado a la altura del hombro;
        # mano derecha recogida cálidamente hacia el pecho invitando a pasar; paso asimétrico real.
        "DesplazamientoCadera": (0.02, 0.010, 0.0),
        "Cadera": (4.0, -12.0, -6.0),
        "Columna": (6.0, 8.0, -5.0),
        "Pecho": (4.0, 10.0, -4.0),
        "Cuello": (4.0, -8.0, -10.0),
        "Cabeza": (6.0, -14.0, -12.0),
        # Mano derecha cálida plegada sobre el pecho/cintura (AntebrazoD -Z pliega hacia dentro!).
        "HombroD": (2.0, -4.0, 4.0),
        "BrazoD": (-20.0, -8.0, 14.0),
        "AntebrazoD": (-46.0, 20.0, -90.0),
        "ManoD": (-12.0, 12.0, 14.0),
        # Brazo izquierdo doblado arriba alzando el farol calado para alumbrar la calle nocturna.
        "HombroI": (-4.0, 4.0, -10.0),
        "BrazoI": (-26.0, 10.0, -14.0),
        "AntebrazoI": (-34.0, -14.0, -84.0),
        "ManoI": (12.0, -8.0, 12.0),
        "MusloD": (-18.0, 12.0, 8.0),
        "PiernaD": (24.0, 0.0, 0.0),
        "PieD": (-6.0, 14.0, 0.0),
        "MusloI": (8.0, -10.0, -7.0),
        "PiernaI": (8.0, 0.0, 0.0),
        "PieI": (-4.0, -10.0, 0.0),
        "ObjetoI": (4.0, 6.0, 4.0),
        "Faldilla": (8.0, 0.0, 6.0),
    },
    "fiesta-calle": {
        # Altísima y zancuda en paso improvisado (Baile): brazo derecho alzado trazando la cinta ancha
        # en S vista DE FRENTE, brazo izquierdo en curva blanda atrás-abajo (no barra recta).
        "DesplazamientoCadera": (-0.03, -0.080, 0.02),
        "Cadera": (8.0, 16.0, 8.0),
        "Columna": (-4.0, -14.0, 10.0),
        "Pecho": (-6.0, -16.0, 8.0),
        "Cuello": (4.0, 10.0, -8.0),
        "Cabeza": (6.0, 14.0, -12.0),
        "HombroD": (-10.0, 4.0, 16.0),
        "BrazoD": (-22.0, -10.0, 86.0),
        "AntebrazoD": (-18.0, 12.0, 26.0),
        "ManoD": (-12.0, 20.0, -18.0),
        "HombroI": (4.0, -6.0, -8.0),
        "BrazoI": (16.0, 10.0, -28.0),
        "AntebrazoI": (-46.0, -18.0, 46.0),
        "ManoI": (12.0, -14.0, 16.0),
        "MusloD": (-28.0, 14.0, 16.0),
        "PiernaD": (34.0, 0.0, 0.0),
        "PieD": (-6.0, 14.0, 0.0),
        "MusloI": (14.0, -14.0, -14.0),
        "PiernaI": (18.0, 0.0, 0.0),
        "PieI": (-6.0, -14.0, 0.0),
        # Gravedad mantiene la cinta colgando en gran S frontal desde la vara alzada!
        "ObjetoD": (0.0, 6.0, -10.0),
        "Faldilla": (12.0, 0.0, -10.0),
    },
    "habitante-vecino": {
        # Vecino mayor asomado al balcón: hombros caídos, codo izquierdo apoyado adelante en baranda imaginaria,
        # mano derecha doblada acercando la taza grande con plato hacia el rostro.
        "DesplazamientoCadera": (0.01, 0.013, 0.03),
        "Cadera": (10.0, -10.0, -4.0),
        "Columna": (18.0, 6.0, -5.0),
        "Pecho": (16.0, 8.0, -4.0),
        "Cuello": (-8.0, -6.0, -8.0),
        "Cabeza": (-12.0, -12.0, -10.0),
        "HombroD": (2.0, -4.0, -6.0),
        "BrazoD": (-26.0, -10.0, -10.0),
        "AntebrazoD": (-54.0, 18.0, 84.0),
        "ManoD": (-12.0, 12.0, -16.0),
        "HombroI": (4.0, 4.0, 4.0),
        "BrazoI": (-34.0, 12.0, 4.0),
        "AntebrazoI": (-38.0, -18.0, 74.0),
        "ManoI": (-8.0, -10.0, 10.0),
        "MusloD": (-18.0, 10.0, 7.0),
        "PiernaD": (24.0, 0.0, 0.0),
        "PieD": (-6.0, 10.0, 0.0),
        "MusloI": (-8.0, -10.0, -7.0),
        "PiernaI": (14.0, 0.0, 0.0),
        "PieI": (-5.0, -10.0, 0.0),
        "ObjetoD": (8.0, -8.0, -4.0),
    },
    "fiesta-vecino": {
        # Percusionista macizo junto al tambor (sin aire gorilesco, pecho más alto y dos baquetas grandes en contraste!).
        "DesplazamientoCadera": (-0.02, -0.003, 0.02),
        "Cadera": (12.0, 14.0, 6.0),
        "Columna": (10.0, -10.0, 6.0),
        "Pecho": (6.0, -14.0, 5.0),
        "Cuello": (-6.0, 8.0, -8.0),
        "Cabeza": (-8.0, 14.0, -10.0),
        # Mano derecha alzada en impulso con baqueta larga de madera.
        "HombroD": (-4.0, -4.0, 10.0),
        "BrazoD": (-28.0, -12.0, 20.0),
        "AntebrazoD": (-36.0, 16.0, 74.0),
        "ManoD": (14.0, 14.0, -18.0),
        # Mano izquierda doblada abajo-delante con la segunda baqueta en ángulo opuesto (cero brazo muerto!).
        "HombroI": (2.0, 6.0, 4.0),
        "BrazoI": (-32.0, 14.0, 6.0),
        "AntebrazoI": (-46.0, -20.0, 52.0),
        "ManoI": (12.0, -14.0, 14.0),
        "MusloD": (-32.0, 16.0, 16.0),
        "PiernaD": (42.0, 0.0, 0.0),
        "PieD": (-10.0, 16.0, 0.0),
        "MusloI": (-20.0, -16.0, -14.0),
        "PiernaI": (28.0, 0.0, 0.0),
        "PieI": (-8.0, -16.0, 0.0),
        "ObjetoD": (-10.0, 14.0, -14.0),
        "ObjetoI": (8.0, -14.0, 12.0),
    },

    # ---- DESARROLLO CARNAVAL (desarrollo-carnaval) ----
    "comparsa-improvisa": {
        # TOTALMENTE SACADO DE LA SENTADILLA (opuesto a M5 #4!):
        # Paso lateral vivo en torsión erguida de Baile, rodilla derecha adelantada en impulso,
        # brazo derecho cruzado doblado al pecho y brazo izquierdo lanzado atrás-arriba en libertad!
        "DesplazamientoCadera": (0.03, -0.004, 0.02),
        "Cadera": (8.0, -22.0, -8.0),
        "Columna": (4.0, 16.0, -10.0),
        "Pecho": (-4.0, 20.0, -8.0),
        "Cuello": (4.0, -14.0, 10.0),
        "Cabeza": (6.0, -20.0, 14.0),
        # Brazo derecho doblado ágil cruzando hacia el pecho en contratiempo (AntebrazoD -Z!).
        "HombroD": (2.0, -6.0, 6.0),
        "BrazoD": (-28.0, -10.0, 22.0),
        "AntebrazoD": (-48.0, 22.0, -94.0),
        "ManoD": (-14.0, 14.0, 16.0),
        # Brazo izquierdo lanzado alto-atrás abriendo espacio negativo dramático.
        "HombroI": (-8.0, 8.0, -16.0),
        "BrazoI": (18.0, 16.0, -78.0),
        "AntebrazoI": (-34.0, -18.0, -28.0),
        "ManoI": (-14.0, -16.0, 18.0),
        # Zancada viva asimétrica (una pierna larga atrás, otra flexionada adelante!).
        "MusloD": (-32.0, 16.0, 12.0),
        "PiernaD": (38.0, 0.0, 0.0),
        "PieD": (-8.0, 14.0, 0.0),
        "MusloI": (22.0, -12.0, -12.0),
        "PiernaI": (18.0, 0.0, 0.0),
        "PieI": (-6.0, -12.0, 0.0),
        "Faldilla": (12.0, 0.0, -14.0),
    },
    "comparsa-vecino-b": {
        # Uno de los más logrados: manto largo diagonal y brazo derecho alto solemne (pulido fino de mano y hombros).
        "DesplazamientoCadera": (-0.03, -0.020, 0.0),
        "Cadera": (6.0, -16.0, 8.0),
        "Columna": (6.0, 12.0, 10.0),
        "Pecho": (4.0, 14.0, 8.0),
        "Cuello": (-4.0, -10.0, -10.0),
        "Cabeza": (-6.0, -16.0, -12.0),
        "HombroD": (-6.0, -4.0, 14.0),
        "BrazoD": (-22.0, -12.0, 62.0),
        "AntebrazoD": (-26.0, 14.0, 28.0),
        "ManoD": (-14.0, 16.0, -18.0),
        "HombroI": (6.0, 6.0, -8.0),
        "BrazoI": (14.0, 12.0, -26.0),
        "AntebrazoI": (-38.0, -14.0, 42.0),
        "ManoI": (10.0, -12.0, 14.0),
        "MusloD": (-24.0, 14.0, 14.0),
        "PiernaD": (30.0, 0.0, 0.0),
        "PieD": (-6.0, 14.0, 0.0),
        "MusloI": (10.0, -14.0, -14.0),
        "PiernaI": (14.0, 0.0, 0.0),
        "PieI": (-6.0, -14.0, 0.0),
        "Faldilla": (10.0, 0.0, 12.0),
    },
    "comparsa-vecino-c": {
        # Uno de los más logrados (heredera directa de ig-baile.png): añadimos desfase en profundidad X
        # entre brazo derecho (adelante) e izquierdo (atrás) para que también se separen en perfil!
        "DesplazamientoCadera": (0.02, -0.001, 0.02),
        "Cadera": (8.0, 18.0, -7.0),
        "Columna": (6.0, -14.0, -8.0),
        "Pecho": (2.0, -18.0, -6.0),
        "Cuello": (-4.0, 12.0, 8.0),
        "Cabeza": (-8.0, 18.0, 12.0),
        "HombroD": (-6.0, -6.0, 14.0),
        "BrazoD": (-46.0, -12.0, 56.0),
        "AntebrazoD": (-36.0, 18.0, 32.0),
        "ManoD": (-16.0, 16.0, -18.0),
        "HombroI": (-6.0, 6.0, -14.0),
        "BrazoI": (18.0, 16.0, -74.0),
        "AntebrazoI": (-26.0, -16.0, -22.0),
        "ManoI": (-14.0, -18.0, 18.0),
        "MusloD": (-24.0, 14.0, 14.0),
        "PiernaD": (32.0, 0.0, 0.0),
        "PieD": (-8.0, 14.0, 0.0),
        "MusloI": (16.0, -14.0, -12.0),
        "PiernaI": (24.0, 0.0, 0.0),
        "PieI": (-8.0, -14.0, 0.0),
        "Faldilla": (14.0, 0.0, -12.0),
    },

    # ---- UMBRAL (umbral-fachada) ----
    "vecina-fachada": {
        # Totalmente separada de #1: cuerpo inclinado en tres cuartos espiando tras el decorado,
        # atillo anudado recogido sobre el antebrazo izquierdo doblado, mano derecha inclinada mirando.
        "DesplazamientoCadera": (0.02, 0.009, 0.02),
        "Cadera": (8.0, -18.0, -6.0),
        "Columna": (12.0, 14.0, -8.0),
        "Pecho": (12.0, 16.0, -6.0),
        "Cuello": (4.0, -12.0, -14.0),
        "Cabeza": (6.0, -20.0, -18.0),
        # Mano derecha doblada con suavidad señalando hacia abajo-delante (puntales del muro falso).
        "HombroD": (2.0, -4.0, -6.0),
        "BrazoD": (-36.0, -12.0, -4.0),
        "AntebrazoD": (-26.0, 14.0, 26.0),
        "ManoD": (-12.0, 12.0, -10.0),
        # Brazo izquierdo doblado sosteniendo el atillo anudado a la altura de la cadera.
        "HombroI": (4.0, 4.0, 4.0),
        "BrazoI": (-10.0, 8.0, -6.0),
        "AntebrazoI": (-44.0, -12.0, 52.0),
        "ManoI": (12.0, -8.0, 10.0),
        "MusloD": (-22.0, 12.0, 8.0),
        "PiernaD": (28.0, 0.0, 0.0),
        "PieD": (-6.0, 12.0, 0.0),
        "MusloI": (8.0, -12.0, -8.0),
        "PiernaI": (10.0, 0.0, 0.0),
        "PieI": (-4.0, -12.0, 0.0),
        "ObjetoI": (4.0, 8.0, 4.0),
        "Faldilla": (10.0, 0.0, 8.0),
        "Pelo": (8.0, -8.0, -8.0),
    },

    # ---- RELECTURA (relectura-postal: LA VENDEDORA DE LA POSTAL) ----
    "vendedora-barrio": {
        # Trabajando y decidiendo: alza el BASTIDOR HUECO DE MADERA con el plano ABIERTO DE FRENTE
        # a la altura del rostro/hombro derecho (se ve la ventana hueca a 15 m!), mientras su mano
        # izquierda se apoya decidida en la mesa/cintura eligiendo láminas.
        "DesplazamientoCadera": (-0.02, 0.002, 0.01),
        "Cadera": (6.0, 14.0, 5.0),
        "Columna": (8.0, -8.0, 5.0),
        "Pecho": (6.0, -12.0, 4.0),
        "Cuello": (-2.0, 8.0, -6.0),
        "Cabeza": (-4.0, 14.0, -8.0),
        # Brazo derecho doblado en escuadra elegante sosteniendo el marco hueco alto-afuera DE FRENTE!
        "HombroD": (-2.0, -4.0, 6.0),
        "BrazoD": (-20.0, -8.0, 12.0),
        "AntebrazoD": (-36.0, 14.0, 88.0),
        "ManoD": (-10.0, -18.0, -14.0),
        # Brazo izquierdo doblado en gesto decidido sobre la cadera/mesa de trabajo (triángulo limpio!).
        "HombroI": (2.0, 4.0, -8.0),
        "BrazoI": (-14.0, 10.0, -14.0),
        "AntebrazoI": (-44.0, -16.0, 74.0),
        "ManoI": (-10.0, -12.0, 14.0),
        "MusloD": (-20.0, 14.0, 10.0),
        "PiernaD": (26.0, 0.0, 0.0),
        "PieD": (-6.0, 14.0, 0.0),
        "MusloI": (8.0, -12.0, -9.0),
        "PiernaI": (10.0, 0.0, 0.0),
        "PieI": (-5.0, -12.0, 0.0),
        # Rota el marco hueco para quedar completamente plano-frontal mirando a cámara (ayudado por gravedad a plomo)!
        "ObjetoD": (4.0, -8.0, -6.0),
    },

    # ---- AMBIENTE (vecina-ya-vivia-aqui) ----
    "vecina-ya-vivia-aqui": {
        # Diagonal OPUESTA a #1: mano derecha alzada en saludo sereno cerca de la cabeza,
        # brazo izquierdo relajado abajo-afuera mostrando el gran aro con las tres llaves en abanico!
        "DesplazamientoCadera": (-0.02, 0.017, 0.0),
        "Cadera": (5.0, 10.0, 6.0),
        "Columna": (6.0, -8.0, 6.0),
        "Pecho": (4.0, -10.0, 5.0),
        "Cuello": (4.0, 8.0, -10.0),
        "Cabeza": (6.0, 14.0, -14.0),
        # Mano derecha alzada cálidamente saludando (codo suave, opuesta a #1!).
        "HombroD": (-4.0, -4.0, 10.0),
        "BrazoD": (-24.0, -10.0, 38.0),
        "AntebrazoD": (-32.0, 14.0, 64.0),
        "ManoD": (-12.0, 14.0, -14.0),
        # Brazo izquierdo relajado abajo-afuera sosteniendo limpiamente el gran manojo de llaves!
        "HombroI": (4.0, 4.0, 6.0),
        "BrazoI": (-10.0, 6.0, 12.0),
        "AntebrazoI": (-20.0, -10.0, -18.0),
        "ManoI": (8.0, -8.0, 8.0),
        "MusloD": (-16.0, 12.0, 8.0),
        "PiernaD": (22.0, 0.0, 0.0),
        "PieD": (-6.0, 12.0, 0.0),
        "MusloI": (8.0, -10.0, -7.0),
        "PiernaI": (8.0, 0.0, 0.0),
        "PieI": (-4.0, -10.0, 0.0),
        "ObjetoI": (4.0, 6.0, 4.0),
    },
}

# Fuerza de gravedad en objetos colgantes o mantenidos a plomo (sincronizado con GestosMundo5.cs).
GRAVEDAD_M5 = {
    "quienes-habitan": (0.0, 0.92),
    "fiesta-calle": (0.86, 0.0),
    "vecina-fachada": (0.0, 0.88),
    "vendedora-barrio": (0.90, 0.0),
    "vecina-ya-vivia-aqui": (0.0, 0.90),
}
