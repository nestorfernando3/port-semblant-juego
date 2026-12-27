using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Gestos de trabajo y paso propios de cada personaje: con peso, pausas, espacio negativo claro
    /// en frente, 3/4 y perfil, y variación orgánica sin bucle exacto.
    /// Recuerda: en pose A de reposo, Brazo.D apunta 34° hacia +X (derecha) y Brazo.I 34° hacia -X (izquierda).
    /// Rotar +Z levanta Brazo.D hacia arriba-fuera; rotar -Z levanta Brazo.I hacia arriba-fuera.
    /// </summary>
    public static class GestosPropios
    {
        const float Phi = 1.6180339f;
        const float Raiz5 = 2.2360679f;
        const float Raiz2 = 1.4142135f;

        public static PoseArticulada Evaluar(RolPersonaje rol, float tiempo, float semilla, float intensidadPaso = 0f)
        {
            float deriva = Mathf.PerlinNoise(semilla * 1.73f, tiempo * 0.21f) * 2f - 1f;
            float micro = Mathf.PerlinNoise(semilla * 3.11f + 19.4f, tiempo * 0.58f) * 2f - 1f;
            float pulsoPausa = Mathf.PerlinNoise(semilla * 5.37f + 7.1f, tiempo * 0.16f);
            float actividad = Mathf.SmoothStep(0.24f, 0.68f, pulsoPausa);
            float t = tiempo + semilla * 3.7f;

            return rol switch
            {
                RolPersonaje.SecaPescado => SecaPescado(t, deriva, micro, actividad),
                RolPersonaje.TraeVivo => TraeVivo(t, deriva, micro, actividad),
                RolPersonaje.FriePescado => FriePescado(t, deriva, micro, actividad),
                RolPersonaje.VendeHielo => VendeHielo(t, deriva, micro, actividad),
                RolPersonaje.TranseunteParaguas => TranseunteParaguas(t, deriva, micro, intensidadPaso),
                RolPersonaje.TranseunteMochila => TranseunteMochila(t, deriva, micro, intensidadPaso),
                _ => default,
            };
        }

        static float Onda(float t, float f1, float f2) =>
            Mathf.Sin(t * f1) * 0.62f + Mathf.Sin(t * f2 * Phi + 1.3f) * 0.38f;

        /// <summary>
        /// 1. Quien seca el pescado (Is it gone + Muerte y mano):
        /// hombros caídos asimétricos, cabeza muy ladeada, brazo derecho alzado en diagonal alta
        /// sosteniendo la vara con los dos pescados abiertos en espacio negativo, e izquierdo palpando.
        /// </summary>
        static PoseArticulada SecaPescado(float t, float deriva, float micro, float act)
        {
            float giro = Onda(t, 0.95f, 0.62f) * act;
            float inspeccion = Mathf.Sin(t * 0.72f * Raiz2 + deriva) * act;
            float respiro = Mathf.Sin(t * 1.15f) * 1.8f;

            return new PoseArticulada
            {
                // Postura inclinada sobre el mostrador para trabajar el pescado sin que el letrero tape la cabeza.
                DesplazamientoCadera = new Vector3(0.02f * deriva, -0.155f + 0.008f * Mathf.Sin(t * 1.1f), 0.06f),
                Cadera = new Vector3(7f, -7f + deriva * 4f, -4f),
                Columna = new Vector3(16f + respiro * 0.5f, 5f + deriva * 5f, -5f),
                Pecho = new Vector3(12f + respiro * 0.6f, 8f + giro * 6f, -4f + micro * 2f),
                Cuello = new Vector3(-2f, -5f + deriva * 6f, -10f - micro * 3f),
                Cabeza = new Vector3(-6f + inspeccion * 4f, -10f + deriva * 9f, -15f - deriva * 4f),

                // Brazo derecho en altura media-alta: cabeza, manos y pescados quedan íntegros bajo el letrero.
                HombroD = new Vector3(-4f, 6f, 10f),
                BrazoD = new Vector3(-34f - giro * 10f, -12f + deriva * 6f, 42f + giro * 10f),
                AntebrazoD = new Vector3(-24f - inspeccion * 10f, 10f, 24f + micro * 8f),
                ManoD = new Vector3(-12f + giro * 18f, 16f + micro * 16f, -14f + deriva * 10f),

                // Brazo izquierdo recogido en gesto sobrio de inspección/sal (más próximo a Is it gone, sin cruz teatral).
                HombroI = new Vector3(4f, -4f, -6f),
                BrazoI = new Vector3(-16f - inspeccion * 10f, 10f, -6f - deriva * 4f),
                AntebrazoI = new Vector3(-38f - giro * 14f, -18f, 32f + inspeccion * 10f),
                ManoI = new Vector3(-10f + micro * 22f, -18f + giro * 20f, 14f + deriva * 12f),

                // Rodillas flexionadas con apoyo asimétrico para inclinar el cuerpo sobre la faena.
                MusloD = new Vector3(-28f, 10f, 8f),
                PiernaD = new Vector3(42f, 0f, 0f),
                PieD = new Vector3(-10f, 12f, 0f),
                MusloI = new Vector3(-20f, -10f, -6f),
                PiernaI = new Vector3(34f, 0f, 0f),
                PieI = new Vector3(-10f, -12f, 0f),

                ObjetoD = new Vector3(6f + giro * 10f, 14f + deriva * 14f, -6f + micro * 8f),
                Faldilla = new Vector3(10f + giro * 4f, 0f, 6f - deriva * 3f),
            };
        }

        /// <summary>
        /// 2. Quien lo trae vivo (Baile + Muerte y mano):
        /// contrapeso físico real inclinando toda la columna hacia la izquierda al cargar el balde con agua
        /// y cola de pez, hombro libre alzado y brazo izquierdo abierto en equilibrio con tirones y pausas.
        /// </summary>
        static PoseArticulada TraeVivo(float t, float deriva, float micro, float act)
        {
            float tiron = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 1.15f + deriva * 1.6f), 2.0f) * act;
            float sacudida = Mathf.Sin(t * 2.4f * Raiz5) * (1f - act) * 0.45f + micro * 0.6f;

            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.04f, -0.058f - tiron * 0.025f, 0.01f),
                Cadera = new Vector3(8f, 6f + deriva * 4f, 9f),
                Columna = new Vector3(10f + tiron * 6f, -6f, 15f + tiron * 5f),
                Pecho = new Vector3(6f + tiron * 4f, -10f + deriva * 6f, 13f + tiron * 4f),
                Cuello = new Vector3(-4f, 6f, -10f),
                Cabeza = new Vector3(-6f + deriva * 5f, 12f + deriva * 9f, -14f - micro * 4f),

                // Brazo derecho en tensión cargando el asa del balde separado de la pierna.
                HombroD = new Vector3(6f, 0f, -14f - tiron * 6f),
                BrazoD = new Vector3(-16f - tiron * 12f, -6f, 10f + tiron * 8f),
                AntebrazoD = new Vector3(-12f - tiron * 18f, 6f, -6f),
                ManoD = new Vector3(12f + tiron * 18f, -10f + micro * 12f, -12f),

                // Brazo izquierdo alto y abierto en contrapeso real, despejado del suelo y la red.
                HombroI = new Vector3(-6f, 0f, -14f),
                BrazoI = new Vector3(-18f - deriva * 8f, 12f, -60f - tiron * 12f),
                AntebrazoI = new Vector3(-24f - sacudida * 14f, -12f, 16f + sacudida * 10f),
                ManoI = new Vector3(10f + sacudida * 26f, -14f + deriva * 16f, 18f + micro * 18f),

                // Postura ancha y pesada con botas bien plantadas.
                MusloD = new Vector3(-22f - tiron * 6f, 12f, 12f),
                PiernaD = new Vector3(30f + tiron * 8f, 0f, 0f),
                PieD = new Vector3(-8f, 14f, 0f),
                MusloI = new Vector3(-16f - tiron * 4f, -14f, -14f),
                PiernaI = new Vector3(24f + tiron * 5f, 0f, 0f),
                PieI = new Vector3(-8f, -16f, 0f),

                ObjetoD = new Vector3(4f * tiron, 10f + deriva * 12f, 6f * micro),
            };
        }

        /// <summary>
        /// 3. Quien lo fríe (Staring at the woods + Baile):
        /// torsión alejándose del aceite caliente, brazo derecho extendido en diagonal con la espumadera
        /// grande en espacio negativo, y mano izquierda libre alta abanicando el vapor.
        /// </summary>
        static PoseArticulada FriePescado(float t, float deriva, float micro, float act)
        {
            float golpe = Mathf.Sin(t * 1.65f + deriva * 2.1f) * act;
            float escurrir = Mathf.Sin(t * 3.8f * Raiz2) * Mathf.Clamp01(golpe) * 0.85f;
            float abanico = Mathf.Sin(t * 2.1f * Phi + 0.7f) * (0.45f + 0.55f * act);

            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f * deriva, -0.044f, 0f),
                Cadera = new Vector3(5f, 14f + deriva * 4f, -5f),
                Columna = new Vector3(4f, -12f - golpe * 6f, -10f),
                Pecho = new Vector3(-4f + deriva * 3f, -18f - golpe * 8f, -8f),
                Cuello = new Vector3(4f, 12f, 6f),
                Cabeza = new Vector3(8f + deriva * 4f, 18f + deriva * 8f, 10f + micro * 3f),

                // Brazo derecho extendido largo en diagonal 3/4 con la espumadera bien separada del cuerpo.
                HombroD = new Vector3(-6f, -8f, 14f),
                BrazoD = new Vector3(-34f - golpe * 14f, -14f + deriva * 6f, 44f + golpe * 10f),
                AntebrazoD = new Vector3(-16f - golpe * 10f, 10f, 16f),
                ManoD = new Vector3(12f + escurrir * 22f, 14f + micro * 16f, -14f + escurrir * 18f),

                // Brazo izquierdo bajo y recogido protegiéndose del aceite caliente (contraste total con el saludo cooptado).
                HombroI = new Vector3(4f, 6f, -4f),
                BrazoI = new Vector3(-22f - abanico * 8f, 14f, -14f - deriva * 6f),
                AntebrazoI = new Vector3(-36f - abanico * 10f, -24f, 44f + abanico * 12f),
                ManoI = new Vector3(-12f + abanico * 22f, -18f + micro * 16f, 18f + abanico * 14f),

                MusloD = new Vector3(-18f, 14f, 14f),
                PiernaD = new Vector3(26f, 0f, 0f),
                PieD = new Vector3(-8f, 16f, 0f),
                MusloI = new Vector3(-12f, -14f, -12f),
                PiernaI = new Vector3(18f, 0f, 0f),
                PieI = new Vector3(-6f, -16f, 0f),

                ObjetoD = new Vector3(-8f + escurrir * 14f, 16f + golpe * 12f, -10f),
                Pelo = new Vector3(6f + golpe * 5f, -6f * deriva, 5f + micro * 4f),
            };
        }

        /// <summary>
        /// 4. Quien vende hielo (Muerte y mano + Is it gone):
        /// columna curvada en diagonal cargando el bloque angular de hielo agarrado con tenazas gruesas,
        /// rodilla de carga flexionada y brazo izquierdo enguantado doblado en tensión de equilibrio.
        /// </summary>
        static PoseArticulada VendeHielo(float t, float deriva, float micro, float act)
        {
            float empuje = (0.5f + 0.5f * Onda(t, 0.85f, 0.54f)) * act;
            float ajuste = Mathf.Sin(t * 2.0f * Raiz2 + deriva) * 0.5f;

            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.03f, -0.056f - empuje * 0.022f, 0f),
                Cadera = new Vector3(6f, -8f + deriva * 5f, 8f),
                Columna = new Vector3(8f + empuje * 6f, 6f, 15f + empuje * 4f),
                Pecho = new Vector3(5f + empuje * 4f, 10f + deriva * 6f, 14f + empuje * 4f),
                Cuello = new Vector3(8f, -8f, -12f),
                Cabeza = new Vector3(8f + deriva * 4f, -12f + deriva * 8f, -12f + micro * 3f),

                // Brazo derecho en tensión diagonal hacia fuera-delante cargando tenazas y bloque de hielo.
                HombroD = new Vector3(6f, -4f, -12f),
                BrazoD = new Vector3(-22f - empuje * 14f, -10f, 14f + deriva * 5f),
                AntebrazoD = new Vector3(-14f - empuje * 14f, 6f, -6f),
                ManoD = new Vector3(12f + ajuste * 18f, -10f + micro * 14f, -10f + empuje * 12f),

                // Brazo izquierdo enguantado flexionado en codo de equilibrio firme (sin caer rígido).
                HombroI = new Vector3(-6f, 4f, -8f),
                BrazoI = new Vector3(-20f + deriva * 8f, 12f, -38f - empuje * 10f),
                AntebrazoI = new Vector3(-38f - ajuste * 12f, -22f, 26f + ajuste * 10f),
                ManoI = new Vector3(16f + micro * 20f, -12f + deriva * 16f, 14f),

                // Rodilla derecha flexionada soportando el bloque y piernas bien separadas (nunca tuberías rectas).
                MusloD = new Vector3(-28f - empuje * 6f, 12f, 12f),
                PiernaD = new Vector3(36f + empuje * 8f, 0f, 0f),
                PieD = new Vector3(-8f, 14f, 0f),
                MusloI = new Vector3(-8f, -14f, -14f),
                PiernaI = new Vector3(14f, 0f, 0f),
                PieI = new Vector3(-6f, -14f, 0f),

                ObjetoD = new Vector3(6f * empuje, 16f + deriva * 10f, 4f * micro),
            };
        }

        /// <summary>
        /// 5. Persona de paso 1 (Luna y paraguas):
        /// codo derecho abierto y muñeca alzada a la altura del hombro para que la cúpula del paraguas
        /// abrace la cabeza desde arriba; bolso separado y zancada clara.
        /// </summary>
        static PoseArticulada TranseunteParaguas(float t, float deriva, float micro, float paso)
        {
            float ciclo = Mathf.Sin(t * 3.1f) * paso;
            float doble = Mathf.Abs(Mathf.Sin(t * 3.1f)) * paso;
            float reposoPaso = (1f - paso) * 0.50f;

            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.024f + doble * 0.028f, 0f),
                Cadera = new Vector3(2f, ciclo * 6f, 2f * deriva),
                Columna = new Vector3(2f + paso * 2f, -ciclo * 4f, -2f),
                Pecho = new Vector3(2f, -ciclo * 5f + deriva * 4f, -2f),
                Cuello = new Vector3(3f, deriva * 5f, -3f),
                Cabeza = new Vector3(4f + micro * 3f, deriva * 10f, -4f),

                // Mano derecha delante del hombro, codo recogido: la copa cubre la cabeza y el mástil no cruza el rostro.
                HombroD = new Vector3(-4f, 2f, -2f),
                BrazoD = new Vector3(-26f - deriva * 3f, -6f, -2f),
                AntebrazoD = new Vector3(-84f + micro * 3f, 6f, 0f),
                ManoD = new Vector3(4f + deriva * 4f, -4f, -4f + micro * 3f),

                // Brazo izquierdo relajado hacia atrás-costado llevando la bolsa sin enredarse con el mango del paraguas.
                HombroI = new Vector3(2f, 0f, -4f),
                BrazoI = new Vector3(10f + ciclo * 12f, 4f, -12f),
                AntebrazoI = new Vector3(-8f - Mathf.Max(0f, -ciclo) * 6f, 0f, 8f),
                ManoI = new Vector3(6f + micro * 8f, 0f, 6f),

                // Zancada clara y separada incluso de frente.
                MusloD = new Vector3(-18f * (paso * ciclo + reposoPaso), 8f, 8f),
                PiernaD = new Vector3(18f * Mathf.Clamp01(0.45f + ciclo * 0.5f * paso + reposoPaso), 0f, 0f),
                PieD = new Vector3(-4f, 8f, 0f),
                MusloI = new Vector3(18f * (paso * ciclo + reposoPaso * 0.7f), -8f, -8f),
                PiernaI = new Vector3(18f * Mathf.Clamp01(0.45f - ciclo * 0.5f * paso + reposoPaso * 0.4f), 0f, 0f),
                PieI = new Vector3(-4f, -8f, 0f),

                // Mástil firme inclinado levemente hacia delante y hacia la cabeza: aire libre bajo la copa en frente, perfil y espalda.
                ObjetoD = new Vector3(-4f + deriva * 2f, 0f, 9f + micro * 2f),
                ObjetoI = new Vector3(-ciclo * 10f, 0f, 4f),
                Faldilla = new Vector3(10f + doble * 8f, 0f, ciclo * 4f),
            };
        }

        /// <summary>
        /// 6. Persona de paso 2 (Baile):
        /// joven menuda inclinada en diagonal viva, piernas bien abiertas en zancada ágil,
        /// brazos que acompañan el paso cerca del cuerpo, codo izquierdo algo más recogido.
        /// </summary>
        static PoseArticulada TranseunteMochila(float t, float deriva, float micro, float paso)
        {
            float ciclo = Mathf.Sin(t * 3.8f) * paso;
            float doble = Mathf.Abs(Mathf.Sin(t * 3.8f)) * paso;
            float baseZancada = 0.70f * (1f - paso);

            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0f, -0.048f + doble * 0.04f, 0.02f),
                Cadera = new Vector3(10f, -8f + ciclo * 10f, 4f * deriva),
                Columna = new Vector3(12f + paso * 6f, 6f - ciclo * 8f, -5f),
                Pecho = new Vector3(8f, 8f - ciclo * 10f + deriva * 8f, -5f + micro * 3f),
                Cuello = new Vector3(-6f, -6f + deriva * 8f, 4f),
                Cabeza = new Vector3(-10f + micro * 4f, -10f + deriva * 16f, 9f + micro * 5f),

                // Brazos junto al cuerpo con balanceo de marcha y codo elástico (nunca en cruz).
                HombroD = new Vector3(4f, -4f, 3f),
                BrazoD = new Vector3(22f - ciclo * 24f, -8f, 9f + deriva * 4f),
                AntebrazoD = new Vector3(-34f - micro * 8f, 8f, 5f),
                ManoD = new Vector3(10f + micro * 22f, 14f, -16f),

                HombroI = new Vector3(-4f, 5f, -3f),
                BrazoI = new Vector3(-26f + ciclo * 20f, 8f, -12f - deriva * 5f),
                AntebrazoI = new Vector3(-46f - deriva * 10f, -10f, -6f),
                ManoI = new Vector3(-14f + micro * 24f, -18f + deriva * 14f, 18f),

                // Piernas claramente separadas en V viva para que jamás se peguen en vista frontal.
                MusloD = new Vector3(-26f * (paso * ciclo + baseZancada), 12f, 14f),
                PiernaD = new Vector3(26f * Mathf.Clamp01(0.55f + ciclo * 0.6f * paso + baseZancada * 0.5f), 0f, 0f),
                PieD = new Vector3(-6f, 14f, 0f),
                MusloI = new Vector3(24f * (paso * ciclo + baseZancada * 0.85f), -12f, -14f),
                PiernaI = new Vector3(26f * Mathf.Clamp01(0.55f - ciclo * 0.6f * paso + baseZancada * 0.6f), 0f, 0f),
                PieI = new Vector3(-6f, -14f, 0f),
            };
        }
    }
}
