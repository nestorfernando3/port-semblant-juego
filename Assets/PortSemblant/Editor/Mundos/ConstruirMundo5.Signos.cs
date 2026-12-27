using System;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo5
    {
        // ---- 1. UMBRAL: Fachada copiada de una postal (Dudar + Rastrear) ----

        static void ConstruirUmbralFachada(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform u = MaterialesBase.Contenedor("Umbral: Fachada copiada de postal", raiz);
            // Orientada al sur (180°): sol sur-suroeste a 18° esculpe el óleo con relieve (dot = +0,82) y deja el costado este abierto para ver los puntales.
            u.SetPositionAndRotation(new Vector3(-14.0f, 0f, 52.0f), Quaternion.Euler(0f, 180f, 0f));

            Material hierro = MaterialM5("hierro");
            InstanciarM5("M5_FachadaCopiada", u, new Vector3(0f, 0f, -0.42f), 0f, "FachadaCopiadaUmbral");

            // Luces cálidas: farol delantero al óleo y luz de callejón detrás de la tramoya para destacar los puntales al apartarse.
            AnadirLuzPuntualYCharco(u, "UmbralFrente", new Vector3(0.3f, 3.15f, 1.35f), 11.5f, 2.5f, new Color(1.0f, 0.76f, 0.42f), true, 3.4f);
            AnadirLuzPuntualYCharco(u, "UmbralPuntales", new Vector3(-2.6f, 2.35f, -2.55f), 8.5f, 2.1f, new Color(1.0f, 0.80f, 0.46f), false);

            // Tirantes de hierro forjado que cuelgan el letrero desde la losa del balcón (nada flota).
            Transform soporteColgante = MaterialesBase.Contenedor("SoporteColganteUmbral", u);
            ColgarConTirantes(soporteColgante, 1.04f, 2.50f, 0.58f, 2.96f, 0.35f, hierro);

            // Letrero impreso de Le Catalogue sobre la fachada copiada.
            Transform letrero = MaterialesBase.Contenedor("LetreroFachada", u);
            letrero.localPosition = new Vector3(0f, 2.15f, 0.58f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaImpresaFachada", letrero, 0f, 0f, 0f, 2.35f, 0.76f, 0.06f, m.Impreso, false), "facade");

            // Caballete 1 (huella 1, izquierda del cuadro = +X local): postal que copia la fachada.
            Transform cab1 = InstanciarM5("M5_CaballetePostal", u, new Vector3(2.55f, 0f, 1.15f), -22f, "CaballetePostal1", conColision: false);
            Transform h1 = MaterialesBase.Contenedor("Huella: Postal copia 1", u);
            h1.localPosition = new Vector3(2.55f, 1.52f, 1.25f);
            h1.localRotation = Quaternion.Euler(0f, -22f, 0f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PostalMarco1", h1, 0f, 0f, 0.04f, 1.14f, 0.84f, 0.03f, m.Impreso, false), "carte_maison");

            // Caballete 2 (huella 2, derecha del cuadro = -X local, aparece al seguir la primera).
            InstanciarM5("M5_CaballetePostal", u, new Vector3(-2.75f, 0f, 1.05f), 24f, "CaballetePostal2", conColision: false);
            Transform h2 = MaterialesBase.Contenedor("Huella: Postal copia 2", u);
            h2.localPosition = new Vector3(-2.75f, 1.52f, 1.15f);
            h2.localRotation = Quaternion.Euler(0f, 24f, 0f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PostalMarco2", h2, 0f, 0f, 0.04f, 1.14f, 0.84f, 0.03f, m.ImpresoClaro, false), "carte_maison");
            h2.gameObject.SetActive(false);

            // Cosa del rastro: esquina de muro real de ladrillo y puntal de madera asomando en el borde del decorado.
            Transform cosa = MaterialesBase.Contenedor("Muro real de fachada", u);
            cosa.localPosition = new Vector3(-1.72f, 0f, 0.62f);
            MaterialesBase.Caja("PilastraReal", cosa, 0f, 0.92f, 0f, 0.86f, 1.84f, 0.62f, MaterialM5("ladrillo_fresco"), false);
            MaterialesBase.Caja("PuntalVisible", cosa, -0.34f, 1.28f, -0.18f, 0.16f, 2.25f, 0.16f, MaterialM5("madera"), false)
                .localRotation = Quaternion.Euler(14f, 0f, 14f);

            // Vecina de perfil junto al primer caballete, observando el decorado desde otra profundidad.
            HabitanteEnEscena vecina = MontarPersonajes.CrearHabitante(
                u, "Vecina de la fachada", "vecina-fachada",
                new Vector3(1.28f, 0f, 2.02f), -108f,
                new Vector3(1.02f, 0f, 1.85f), -34f, m);
            vecina.transform.localScale = new Vector3(0.96f, 0.96f, 0.96f);

            // Visual rehecho al óleo (_SoloConColor = 1): tabla cortada a pulso y dibujo a pincel de casa abierta con hilo suelto.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: fachada umbral", u);
            PonerTrazoPintado("TablaOleoUmbral", rehecho, "tabla_umbral", new Vector3(0f, 2.15f, 0.59f), m.TablaS, -1.2f);
            PonerTrazoPintado("TrazoUmbralTecho", rehecho, "umbral_techo", new Vector3(0f, 2.17f, 0.635f), m.OlaS);
            PonerTrazoPintado("TrazoUmbralMuro", rehecho, "umbral_muro", new Vector3(0f, 2.15f, 0.630f), m.PezS);
            PonerTrazoPintado("TrazoUmbralHilo", rehecho, "umbral_hilo", new Vector3(0f, 2.15f, 0.642f), m.AcentoS);

            ZonaDeColor zona = MaterialesBase.Zona(u, "umbral-fachada", new Vector3(-0.2f, 1.4f, 0.9f), 6.2f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(letrero), PaletaUmbralFachada);
            zona.Tecnica = TecnicaDeColor.Oleo;

            Transform sopExtremo = MaterialesBase.Contenedor("SoporteExtremoAbierto", u);
            sopExtremo.localPosition = new Vector3(-0.20f, 1.55f, 1.78f);

            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", u);
            sopFormas.localPosition = new Vector3(0f, 3.25f, 1.05f);
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.60f, 0.95f, 0.40f), new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", u);
            sopAbs.localPosition = new Vector3(0f, 2.35f, 1.12f);

            PuntoDeElemento pSigno = AnadirPuntoM5(letrero.gameObject, "umbral-fachada", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.16f));
            PuntoDeElemento pH1 = AnadirPuntoM5(h1.gameObject, "postal-copia-1", TipoElementoSigno.Huella, new Vector3(0f, 0.10f, 0.18f));
            PuntoDeElemento pH2 = AnadirPuntoM5(h2.gameObject, "postal-copia-2", TipoElementoSigno.Huella, new Vector3(0f, 0.10f, 0.18f));
            PuntoDeElemento pCosa = AnadirPuntoM5(cosa.gameObject, "muro-de-fachada", TipoElementoSigno.Cosa, new Vector3(0f, 1.25f, 0.36f));
            PuntoDeElemento pPers = AnadirPuntoM5(vecina.gameObject, "vecina-fachada", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));

            // Centro de activación desplazado hacia el borde derecho abierto (-X local): la figura nunca tapa el cuadro
            // y al dar tres pasos al este entra de lleno en el callejón lateral que descubre los puntales traseros.
            var enc = u.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, cab1, cosa, vecina.transform, sopFormas },
                new Vector3(-3.35f, 0f, 4.45f), 6.4f, new Vector3(0f, -0.02f, 1f), 42f, 0.08f);

            var enEscena = u.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pH1, pH2, pCosa, pPers },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "vecina-fachada",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = vecina,
                    },
                },
                sopFormas, sopAbs, letrero: letrero);
            enEscena.PrepararRastrear(new[]
            {
                new HuellaEnEscena { idHuella = "postal-copia-1", visual = h1.gameObject, punto = pH1, objetivoCuadro = cab1 },
                new HuellaEnEscena { idHuella = "postal-copia-2", visual = h2.gameObject, punto = pH2, objetivoCuadro = h2 },
            });
            enEscena.PrepararDudar(sopExtremo, new[]
            {
                new CandidatoDudarEnEscena { idPersona = "vecina-fachada", lado = -1, habitante = vecina },
            });
        }

        // ---- 2. DESARROLLO: Folleto del carnaval (Dudar + Desmontar) ----

        static void ConstruirDesarrolloCarnaval(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform c = MaterialesBase.Contenedor("Desarrollo: Folleto del carnaval", raiz);
            // Orientada al sur (180°): el sol incide de lleno con ángulo rasante (dot = +0,82) dando relieve luminoso al óleo de la tarima.
            c.SetPositionAndRotation(new Vector3(16.0f, 0f, 76.0f), Quaternion.Euler(0f, 180f, 0f));

            Material hierro = MaterialM5("hierro");
            Material telaFiesta = MaterialM5("tela_fiesta");

            // Tarima de carnaval con banderines, faroles, banco con banda a medio poner, tambor y trompeta parados.
            InstanciarM5("M5_TarimaCarnaval", c, new Vector3(0f, 0f, -0.75f), 0f, "TarimaCarnaval");

            // Tres puntos de luz cálida bañando la tarima, el telón pintado y los adoquines de la pista.
            AnadirLuzPuntualYCharco(c, "CarnavalTarimaI", new Vector3(-2.6f, 3.65f, 0.95f), 11.5f, 2.7f, new Color(1.0f, 0.78f, 0.40f), true, 3.2f);
            AnadirLuzPuntualYCharco(c, "CarnavalTarimaD", new Vector3(2.6f, 3.65f, 0.95f), 11.5f, 2.7f, new Color(1.0f, 0.72f, 0.38f), true, 3.2f);
            AnadirLuzPuntualYCharco(c, "CarnavalPista", new Vector3(0.0f, 3.10f, 2.30f), 10.0f, 2.2f, new Color(1.0f, 0.84f, 0.50f), true, 2.8f);

            // Tirantes desde la viga frontal superior de la tarima (y=4,30, z=-0,57) hasta el tablero del folleto (nada flota).
            Transform soporteColgante = MaterialesBase.Contenedor("SoporteColganteCarnaval", c);
            ColgarConTirantes(soporteColgante, 0.86f, 2.98f, 0.38f, 4.30f, -0.57f, hierro);

            // Tablero del folleto del carnaval (Desmontar: el marco se ensancha sin borrar nunca el folleto original).
            Transform letrero = MaterialesBase.Contenedor("TableroFolleto", c);
            Transform marcoAmpliable = MaterialesBase.Caja("MarcoFolleto", letrero, 0f, 2.42f, 0.32f, 1.65f, 1.15f, 0.08f, MaterialM5("madera"), false);

            Transform imagenOriginal = MaterialesBase.Contenedor("FolletoOriginal", letrero);
            imagenOriginal.localPosition = new Vector3(0f, 2.42f, 0.40f);
            MaterialesBase.Lamina(MaterialesBase.Caja("FolletoImpreso", imagenOriginal, 0f, 0f, 0f, 1.38f, 0.92f, 0.04f, m.Impreso, false), "danse");

            // Dos alas pintadas a mano con trazos de pincel que brotan al desmontar el tambor y las máscaras.
            Transform trozoTambor = MaterialesBase.Contenedor("TrozoPintadoTambor", letrero);
            trozoTambor.localPosition = new Vector3(-1.36f, 2.42f, 0.34f);
            PonerTrazoPintado("AlaTamborTabla", trozoTambor, "ala_carnaval", Vector3.zero, telaFiesta, -1.8f);
            PonerTrazoPintado("AlaTamborTrazo", trozoTambor, "carnaval_ala_tambor", new Vector3(0f, 0f, 0.04f), MaterialM5("luz_fiesta"));
            trozoTambor.gameObject.SetActive(false);

            Transform trozoMascaras = MaterialesBase.Contenedor("TrozoPintadoMascaras", letrero);
            trozoMascaras.localPosition = new Vector3(1.36f, 2.42f, 0.34f);
            PonerTrazoPintado("AlaMascarasTabla", trozoMascaras, "ala_carnaval", Vector3.zero, MaterialM5("tela"), 1.6f);
            PonerTrazoPintado("AlaMascarasTrazo", trozoMascaras, "carnaval_ala_baile", new Vector3(0f, 0f, 0.04f), telaFiesta);
            trozoMascaras.gameObject.SetActive(false);

            // Partes omitidas por el folleto: tambor principal + segundo tambor ladeado en silencio, y perchero de máscaras inventadas.
            Transform parteTambor = InstanciarM5("M5_TamborCarnaval", c, new Vector3(-2.65f, 0f, 1.15f), 26f, "Parte: Tambor", conColision: false);
            InstanciarM5("M5_TamborCarnaval", c, new Vector3(-3.38f, 0f, 0.58f), -58f, "TamborSecundarioParado", conColision: false)
                .localScale = new Vector3(0.84f, 0.84f, 0.84f);

            Transform parteMascaras = InstanciarM5("M5_PercheroMascaras", c, new Vector3(2.58f, 0f, 1.05f), -18f, "Parte: Máscaras", conColision: false);
            ColocarMascaraEnSoporte(parteMascaras, new Vector3(-0.52f, 1.62f, 0.34f), 1);
            ColocarMascaraEnSoporte(parteMascaras, new Vector3(0.52f, 1.62f, 0.34f), 5);

            // Cosa: pista de baile empedrada con círculo pintado frente a la tarima.
            Transform pista = MaterialesBase.Contenedor("Pista de baile", c);
            pista.localPosition = new Vector3(0f, 0.04f, 1.85f);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "CirculoPista", pista, Vector3.zero, new Vector3(2.3f, 0.04f, 2.3f), MaterialM5("piedra_clara"), false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "CentroPista", pista, new Vector3(0f, 0.02f, 0f), new Vector3(1.15f, 0.04f, 1.15f), telaFiesta, false);
            pista.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(1.9f, 0.60f, 1.6f), new Vector3(0f, 0.28f, 0f));

            // Tres habitantes a medio vestir en gestos y alturas distintas (nunca fila mirando al frente).
            // 1. Tamborero agachado junto al tambor parado, de perfil, con banda cruzada y máscara inventada.
            HabitanteEnEscena danzantePrincipal = MontarPersonajes.CrearHabitante(
                c, "Tamborero agachado", "comparsa-improvisa",
                new Vector3(-1.72f, 0f, 1.58f), -74f,
                new Vector3(-1.42f, 0f, 1.98f), 36f, m);
            danzantePrincipal.transform.localScale = new Vector3(0.98f, 0.80f, 0.98f);
            ColocarMascaraEnHabitante(danzantePrincipal, 0);
            AnadirBandaMedioVestir(danzantePrincipal.transform, telaFiesta, 26f);

            // 2. Vecino subido al borde de la tarima (y = 0,40) leyendo el folleto a medio vestir con capa sobre un hombro.
            HabitanteEnEscena danzanteB = MontarPersonajes.CrearHabitante(
                c, "Vecino en la tarima", "comparsa-vecino-b",
                new Vector3(1.68f, 0.40f, 0.12f), -126f,
                new Vector3(1.42f, 0.40f, 0.24f), -24f, m);
            danzanteB.transform.localScale = new Vector3(1.04f, 1.06f, 1.04f);
            ColocarMascaraEnHabitante(danzanteB, 2);
            AnadirBandaMedioVestir(danzanteB.transform, MaterialM5("tela"), -24f);

            // 3. Participante de perfil al costado exterior del perchero, con aire limpio respecto a las máscaras colgadas.
            HabitanteEnEscena danzanteC = MontarPersonajes.CrearHabitante(
                c, "Participante junto al perchero", "comparsa-vecino-c",
                new Vector3(3.95f, 0f, 1.65f), -108f,
                new Vector3(3.78f, 0f, 1.55f), -42f, m);
            danzanteC.transform.localScale = new Vector3(0.91f, 0.91f, 0.91f);
            ColocarMascaraEnHabitante(danzanteC, 4);
            AnadirBandaMedioVestir(danzanteC.transform, telaFiesta, 18f);

            Renderer folletoManoB = MaterialesBase.Caja("FolletoManoB", danzanteB.transform, 0f, 1.24f, 0.42f, 0.34f, 0.44f, 0.03f, m.Impreso, false).GetComponent<Renderer>();
            Renderer folletoManoC = MaterialesBase.Caja("FolletoManoC", danzanteC.transform, 0f, 1.24f, 0.42f, 0.34f, 0.44f, 0.03f, m.Impreso, false).GetComponent<Renderer>();

            // Visual rehecho al óleo (_SoloConColor = 1): trazos de pincel de ondas de tambor y cintas rodeando el tablero (sin esferas).
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: carnaval libre", c);
            PonerTrazoPintado("OndaCarnavalSuperior", rehecho, "carnaval_onda_a", new Vector3(0f, 3.16f, 0.42f), m.AcentoS, 0f, 1.06f);
            PonerTrazoPintado("ArcoCarnavalSuperior", rehecho, "carnaval_arco_b", new Vector3(0f, 3.22f, 0.44f), m.OlaS, 0f, 1.08f);
            PonerTrazoPintado("OndaCarnavalInferior", rehecho, "carnaval_onda_a", new Vector3(0f, 1.66f, 0.42f), m.PezS, 180f, 0.92f);

            // En Desmontar no se incluye imagenOriginal en impresos para que jamás se borre al rehacer.
            ZonaDeColor zona = MaterialesBase.Zona(c, "desarrollo-carnaval", new Vector3(0f, 1.4f, 1.0f), 7.0f,
                rehecho.gameObject, Array.Empty<Renderer>(), PaletaCarnaval);
            zona.Tecnica = TecnicaDeColor.Oleo;

            Transform sopExtremo = MaterialesBase.Contenedor("SoporteExtremoAbierto", c);
            sopExtremo.localPosition = new Vector3(0.10f, 1.55f, 1.85f);

            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", c);
            sopFormas.localPosition = new Vector3(0f, 3.68f, 0.62f);
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.60f, 0.95f, 0.40f), new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", c);
            sopAbs.localPosition = new Vector3(0f, 2.52f, 0.72f);

            PuntoDeElemento pSigno = AnadirPuntoM5(letrero.gameObject, "desarrollo-carnaval", TipoElementoSigno.Signo, new Vector3(0f, 2.42f, 0.46f));
            PuntoDeElemento pTambor = AnadirPuntoM5(parteTambor.gameObject, "parte-tambor", TipoElementoSigno.Parte, new Vector3(0f, 0.95f, 0.22f));
            PuntoDeElemento pMascaras = AnadirPuntoM5(parteMascaras.gameObject, "parte-mascaras", TipoElementoSigno.Parte, new Vector3(0f, 1.55f, 0.22f));
            PuntoDeElemento pCosa = AnadirPuntoM5(pista.gameObject, "pista-carnaval", TipoElementoSigno.Cosa, new Vector3(0f, 0.45f, 0f));
            PuntoDeElemento pPers = AnadirPuntoM5(danzantePrincipal.gameObject, "comparsa-improvisa", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));

            // Centro de activación en el costado izquierdo abierto (+X local = oeste hacia la calle): sin tapar ningún elemento.
            var enc = c.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, parteTambor, parteMascaras, pista, danzantePrincipal.transform, danzanteB.transform, danzanteC.transform, sopFormas },
                new Vector3(3.75f, 0f, 5.15f), 6.6f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = c.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pTambor, pMascaras, pCosa, pPers },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "comparsa-improvisa",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = danzantePrincipal,
                    },
                },
                sopFormas, sopAbs,
                impVecinos: new[] { folletoManoB, folletoManoC },
                habVecinos: new[] { danzanteB, danzanteC },
                letrero: imagenOriginal);
            enEscena.PrepararDesmontar(marcoAmpliable, imagenOriginal, new[]
            {
                new ParteEnEscena { idParte = "parte-tambor", trozoPintado = trozoTambor.gameObject, ensancharMarco = new Vector3(0.85f, 0.12f, 0f) },
                new ParteEnEscena { idParte = "parte-mascaras", trozoPintado = trozoMascaras.gameObject, ensancharMarco = new Vector3(0.85f, 0.12f, 0f) },
            });
            enEscena.PrepararDudar(sopExtremo, new[]
            {
                new CandidatoDudarEnEscena { idPersona = "comparsa-improvisa", lado = -1, habitante = danzantePrincipal },
            });
        }

        // ---- 3. RELECTURA OPCIONAL: La postal del Pasaje (Dudar + origen mundo-3) ----

        static void ConstruirRelecturaPostal(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform r = MaterialesBase.Contenedor("Relectura: La postal del Pasaje", raiz);
            // Orientada al sur (180°): sol sur-suroeste baña de lleno el taller nocturno de postales (dot = +0,82).
            r.SetPositionAndRotation(new Vector3(-14.0f, 0f, 100.0f), Quaternion.Euler(0f, 180f, 0f));

            Material hierro = MaterialM5("hierro");
            Material madera = MaterialM5("madera");
            Material maderaOsc = MaterialM5("madera_oscura");

            // Taller nocturno con arco, tejadillo de teja, ventana encendida, estantes, mesa de oficio y farol colgado.
            InstanciarM5("M5_PuestoPostales", r, new Vector3(0f, 0f, -0.55f), 0f, "PuestoPostalesTaller");

            AnadirLuzPuntualYCharco(r, "RelecturaFarol", new Vector3(-0.35f, 3.15f, 1.05f), 10.5f, 2.5f, new Color(1.0f, 0.80f, 0.44f), true, 3.1f);
            AnadirLuzPuntualYCharco(r, "RelecturaMesa", new Vector3(1.55f, 2.35f, 0.20f), 8.0f, 2.0f, new Color(1.0f, 0.84f, 0.52f), false);

            // Tirantes de hierro desde el borde del tejadillo de teja (y=3,68, z=0,14) hasta el cartel impreso (nada flota).
            Transform soporteColgante = MaterialesBase.Contenedor("SoporteColganteRelectura", r);
            ColgarConTirantes(soporteColgante, 0.94f, 2.72f, 0.74f, 3.68f, 0.14f, hierro);

            Transform letrero = MaterialesBase.Contenedor("CartelPostalPasaje", r);
            letrero.localPosition = new Vector3(0f, 2.38f, 0.74f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaPostalPasaje", letrero, 0f, 0f, 0f, 2.20f, 0.72f, 0.06f, m.Impreso, false), "passage");

            // Caballete de trabajo en el costado derecho del cuadro (-X local), acompañado de banqueta y caja de láminas.
            Transform caballete = InstanciarM5("M5_CaballetePostal", r, new Vector3(-1.45f, 0f, 1.22f), 20f, "PostalDelPasaje", conColision: false);
            Transform visGris = MaterialesBase.Contenedor("PostalPasajeGrisalla", caballete);
            visGris.localPosition = new Vector3(0f, 1.54f, 0.16f);
            visGris.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            MaterialesBase.Caja("LaminaGris", visGris, 0f, 0f, 0f, 1.08f, 0.76f, 0.04f, m.Claro, false);
            MaterialesBase.Caja("TelonGris", visGris, 0f, 0.06f, 0.03f, 0.72f, 0.44f, 0.02f, m.Oscuro, false);
            MaterialesBase.Caja("HorizonteGris", visGris, 0f, -0.18f, 0.035f, 0.88f, 0.08f, 0.015f, MaterialM5("piedra_calle"), false);

            Transform visRehecha = MaterialesBase.Contenedor("PostalPasajeRehecha", caballete);
            visRehecha.localPosition = new Vector3(0f, 1.54f, 0.16f);
            visRehecha.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            MaterialesBase.Caja("LaminaAmpliada", visRehecha, 0f, 0f, 0f, 1.26f, 0.88f, 0.04f, MaterialM5("luz_fiesta"), false);
            PonerTrazoPintado("PostalTelonTrazo", visRehecha, "relectura_telon", new Vector3(0.06f, 0.02f, 0.04f), MaterialM5("tela_fiesta"), 0f, 0.62f);
            PonerTrazoPintado("PostalMarTrazo", visRehecha, "relectura_mar", new Vector3(0.08f, -0.06f, 0.045f), MaterialM5("estuco_fachada"), 0f, 0.62f);
            visRehecha.gameObject.SetActive(false);

            Transform visRehechaUsoB = MaterialesBase.Contenedor("PostalPasajeRehechaTaller", caballete);
            visRehechaUsoB.localPosition = new Vector3(0f, 1.54f, 0.16f);
            visRehechaUsoB.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            MaterialesBase.Caja("LaminaTaller", visRehechaUsoB, 0f, 0f, 0f, 1.32f, 0.90f, 0.04f, MaterialM5("estuco_fachada"), false);
            PonerTrazoPintado("PostalTallerMarco", visRehechaUsoB, "relectura_marco", new Vector3(0f, 0.02f, 0.04f), MaterialM5("tela_fiesta"), 4f, 0.64f);
            PonerTrazoPintado("PostalTallerFirma", visRehechaUsoB, "relectura_mar", new Vector3(0.04f, -0.08f, 0.048f), MaterialM5("luz_fiesta"), -3f, 0.58f);
            visRehechaUsoB.gameObject.SetActive(false);

            Color[] paletaOrigenPostal =
            {
                new(0.92f, 0.11f, 0.24f), new(0.06f, 0.58f, 0.38f), new(0.99f, 0.93f, 0.72f), new(0.95f, 0.78f, 0.64f),
            };
            ZonaDeColor zonaOrigenPostal = MaterialesBase.Zona(
                caballete, "origen-postal-mundo-3", new Vector3(0f, 1.54f, 0.16f), 0.95f,
                visRehecha.gameObject, Array.Empty<Renderer>(), paletaOrigenPostal);
            zonaOrigenPostal.Tecnica = TecnicaDeColor.Acrilico;

            // Banqueta y caja de madera con láminas junto al caballete (llena el rincón de taller vivo).
            Transform rincon = MaterialesBase.Contenedor("RinconCaballete", r);
            rincon.localPosition = new Vector3(-2.35f, 0f, 0.88f);
            MaterialesBase.Caja("CajaLaminas", rincon, 0f, 0.28f, 0f, 0.74f, 0.56f, 0.54f, maderaOsc, false)
                .localRotation = Quaternion.Euler(0f, 18f, 0f);
            MaterialesBase.Caja("FajoLaminas", rincon, 0.02f, 0.60f, 0f, 0.54f, 0.08f, 0.40f, MaterialM5("tela"), false)
                .localRotation = Quaternion.Euler(0f, 10f, 0f);
            MaterialesBase.Caja("TabureteTaller", rincon, 0.34f, 0.24f, 0.52f, 0.44f, 0.48f, 0.44f, madera, false);

            // Vendedora detrás de su mesa de oficio (z = -0,82 dentro del hueco libre del puesto, mirando sus láminas).
            HabitanteEnEscena vendedora = MontarPersonajes.CrearHabitante(
                r, "Vendedora de postales", "vendedora-barrio",
                new Vector3(1.45f, 0f, -0.82f), 26f,
                new Vector3(1.28f, 0f, -0.70f), -18f, m);
            vendedora.transform.localScale = new Vector3(0.95f, 0.95f, 0.95f);

            // Visual rehecho al óleo (_SoloConColor = 1): tabla pintada con marco abierto, telón corrido y olas a pincel.
            Transform rehecho = MaterialesBase.Contenedor("Rehecho: postal pasaje", r);
            PonerTrazoPintado("TablaOleoRelectura", rehecho, "tabla_relectura", new Vector3(0f, 2.38f, 0.75f), m.TablaS, 1.2f);
            PonerTrazoPintado("TrazoRelecturaMarco", rehecho, "relectura_marco", new Vector3(0f, 2.38f, 0.792f), m.PezS);
            PonerTrazoPintado("TrazoRelecturaTelon", rehecho, "relectura_telon", new Vector3(0f, 2.38f, 0.798f), m.AcentoS);
            PonerTrazoPintado("TrazoRelecturaMar", rehecho, "relectura_mar", new Vector3(0f, 2.38f, 0.802f), m.OlaS);

            ZonaDeColor zona = MaterialesBase.Zona(r, "relectura-postal", new Vector3(0f, 1.4f, 0.6f), 6.2f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(letrero), PaletaRelecturaPostal);
            zona.Tecnica = TecnicaDeColor.Oleo;

            Transform sopExtremo = MaterialesBase.Contenedor("SoporteExtremoAbierto", r);
            sopExtremo.localPosition = new Vector3(-0.15f, 1.55f, 1.55f);

            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", r);
            sopFormas.localPosition = new Vector3(0f, 3.42f, 0.92f);
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.60f, 0.95f, 0.40f), new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", r);
            sopAbs.localPosition = new Vector3(0f, 2.48f, 0.96f);

            PuntoDeElemento pSigno = AnadirPuntoM5(letrero.gameObject, "relectura-postal", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.16f));
            PuntoDeElemento pCosa = AnadirPuntoM5(caballete.gameObject, "postal-del-pasaje", TipoElementoSigno.Cosa, new Vector3(0f, 1.50f, 0.22f));
            pCosa.ConfigurarOrigenOtroMundo("mundo-3", "postal-vendedora", visRehecha.gameObject, visGris.gameObject, zonaOrigenPostal, visRehechaUsoB.gameObject);
            PuntoDeElemento pPers = AnadirPuntoM5(vendedora.gameObject, "vendedora-barrio", TipoElementoSigno.Persona, new Vector3(0f, 1.50f, 0f));

            // Centro de activación en el borde derecho abierto (-X local = calle este): figura fuera de la silueta del taller.
            var enc = r.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, caballete, vendedora.transform, sopFormas },
                new Vector3(-3.55f, 0f, 4.75f), 6.4f, new Vector3(0f, -0.02f, 1f), 42f, 0.08f);

            var enEscena = r.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pCosa, pPers },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "vendedora-barrio",
                        zona = zona,
                        visualRehecho = rehecho.gameObject,
                        habitante = vendedora,
                    },
                },
                sopFormas, sopAbs, letrero: letrero);
            enEscena.PrepararDudar(sopExtremo, new[]
            {
                new CandidatoDudarEnEscena { idPersona = "vendedora-barrio", lado = -1, habitante = vendedora },
            });
        }

        // ---- 4. SIGNO CLAVE: La casa de la postal por fuera y por dentro (Dudar, dos usos y dos paletas al óleo) ----

        struct NucleoCasaPostal
        {
            public Transform letrero;
            public HabitanteEnEscena quienesHabitan;
            public HabitanteEnEscena fiestaCalle;
            public GameObject raizHab;
            public GameObject formaHabCasa;
            public GameObject formaHabHilo;
            public GameObject formaHabCanto;
            public GameObject raizFiesta;
        }

        static NucleoCasaPostal ConstruirNucleoCasaPostal(Transform k, MaterialesBase m, bool conColisionCasa)
        {
            if (prefabsM5.Count == 0 || materialesM5.Count == 0)
                PrepararPrefabsMundo5();
            if (mallasDibujoM5.Count == 0)
                PrepararMallasDibujosM5();

            Material hierro = MaterialM5("hierro");
            Material telaFiesta = MaterialM5("tela_fiesta");

            // Casa de la postal por fuera (puerta abierta de 2,48 m, obra fresca) y por dentro (salón habitado con lámpara).
            InstanciarM5("M5_CasaPostalExterior", k, Vector3.zero, 0f, "Casa de la Postal (exterior)", conColision: conColisionCasa);
            InstanciarM5("M5_CasaPostalInterior", k, Vector3.zero, 0f, "Casa de la Postal (interior)", conColision: conColisionCasa);

            // Tirantes de hierro forjado colgando el letrero desde el pasamanos del balcón (nada flota).
            Transform soporteColgante = MaterialesBase.Contenedor("SoporteColganteCasa", k);
            ColgarConTirantes(soporteColgante, 1.38f, 3.45f, 1.48f, 4.35f, 1.10f, hierro);

            Transform letrero = MaterialesBase.Contenedor("LetreroCasaPostal", k);
            letrero.localPosition = new Vector3(0f, 3.05f, 1.48f);
            MaterialesBase.Lamina(MaterialesBase.Caja("PlacaImpresaCasa", letrero, 0f, 0f, 0f, 3.10f, 0.86f, 0.06f, m.Impreso, false), "maison");

            // Candidato Uso 1: quienes la habitan ahora, de perfil junto al portal.
            HabitanteEnEscena quienesHabitan = MontarPersonajes.CrearHabitante(
                k, "Quienes habitan la casa", "quienes-habitan",
                new Vector3(2.85f, 0f, 1.55f), -108f,
                new Vector3(2.42f, 0f, 1.78f), -28f, m);
            quienesHabitan.transform.localScale = new Vector3(0.98f, 0.98f, 0.98f);

            // Candidato Uso 2: la fiesta que la cruza, más adelantado y alto.
            HabitanteEnEscena fiestaCalle = MontarPersonajes.CrearHabitante(
                k, "La fiesta que la cruza", "fiesta-calle",
                new Vector3(-2.95f, 0f, 2.38f), 122f,
                new Vector3(-2.55f, 0f, 2.08f), 34f, m);
            fiestaCalle.transform.localScale = new Vector3(1.05f, 1.07f, 1.05f);
            ColocarMascaraEnHabitante(fiestaCalle, 3);
            AnadirBandaMedioVestir(fiestaCalle.transform, telaFiesta, 22f);

            // Visual rehecho Uso 1 (quienes la habitan): TRES dibujos a pincel distintos (cada forma con su GameObject propio).
            Transform raizHab = MaterialesBase.Contenedor("Rehecho: quienes la habitan", k);

            Transform formaHabCasa = MaterialesBase.Contenedor("Forma: casa abierta (habitantes)", raizHab);
            PonerTrazoPintado("TablaHabCasa", formaHabCasa, "tabla_clave", new Vector3(0f, 3.05f, 1.47f), m.TablaS, -1.2f);
            PonerTrazoPintado("TrazoHabTecho", formaHabCasa, "clave_hab_techo", new Vector3(0f, 3.08f, 1.515f), m.OlaS);
            PonerTrazoPintado("TrazoHabPuerta", formaHabCasa, "clave_hab_puerta", new Vector3(0f, 3.05f, 1.522f), m.AcentoS);
            PonerTrazoPintado("TrazoHabMesa", formaHabCasa, "clave_hab_mesa", new Vector3(0f, 3.04f, 1.526f), m.PezS);

            Transform formaHabHilo = MaterialesBase.Contenedor("Forma: hilo abierto (habitantes)", raizHab);
            PonerTrazoPintado("TablaHabHilo", formaHabHilo, "tabla_clave", new Vector3(0f, 3.05f, 1.47f), m.TablaS, 1.2f);
            PonerTrazoPintado("TrazoHabHiloLazo", formaHabHilo, "clave_hilo_lazo", new Vector3(0f, 3.07f, 1.518f), m.OlaS);
            PonerTrazoPintado("TrazoHabHiloEco", formaHabHilo, "clave_hilo_eco", new Vector3(0f, 3.03f, 1.524f), m.AcentoS);
            formaHabHilo.gameObject.SetActive(false);

            Transform formaHabCanto = MaterialesBase.Contenedor("Forma: plaza canto (habitantes)", raizHab);
            PonerTrazoPintado("TablaHabCanto", formaHabCanto, "tabla_clave", new Vector3(0f, 3.05f, 1.47f), m.TablaS, -0.8f);
            PonerTrazoPintado("TrazoHabCantoA", formaHabCanto, "clave_canto_a", new Vector3(0f, 3.07f, 1.518f), m.AcentoS);
            PonerTrazoPintado("TrazoHabCantoB", formaHabCanto, "clave_canto_b", new Vector3(0f, 3.05f, 1.524f), m.OlaS);
            formaHabCanto.gameObject.SetActive(false);

            // Visual rehecho Uso 2 (la fiesta que la cruza): dibujo caligráfico de guirnalda, llamas y cintas al óleo.
            Transform raizFiesta = MaterialesBase.Contenedor("Rehecho: la fiesta que la cruza", k);
            PonerTrazoPintado("TablaFiesta", raizFiesta, "tabla_clave", new Vector3(0f, 3.05f, 1.47f), m.TablaS, 1.5f);
            PonerTrazoPintado("TrazoFiestaGuirnalda", raizFiesta, "clave_fiesta_guirnalda", new Vector3(0f, 3.10f, 1.518f), m.OlaS);
            PonerTrazoPintado("TrazoFiestaLlamas", raizFiesta, "clave_fiesta_llama_a", new Vector3(0f, 3.06f, 1.524f), m.AcentoS);
            PonerTrazoPintado("TrazoFiestaCinta", raizFiesta, "clave_fiesta_cinta", new Vector3(0f, 3.01f, 1.528f), m.PezS);

            return new NucleoCasaPostal
            {
                letrero = letrero,
                quienesHabitan = quienesHabitan,
                fiestaCalle = fiestaCalle,
                raizHab = raizHab.gameObject,
                formaHabCasa = formaHabCasa.gameObject,
                formaHabHilo = formaHabHilo.gameObject,
                formaHabCanto = formaHabCanto.gameObject,
                raizFiesta = raizFiesta.gameObject,
            };
        }

        internal static ResultadoSignoDeRegreso ConstruirSignoClaveParaRegreso(Transform padre, MaterialesBase m)
        {
            NucleoCasaPostal n = ConstruirNucleoCasaPostal(padre, m, conColisionCasa: false);
            AnadirLuzPuntualYCharco(padre, "CasaRegresoUmbral", new Vector3(0.0f, 2.85f, 0.85f), 9.5f, 2.2f, new Color(1.0f, 0.86f, 0.54f), false);
            AnadirLuzPuntualYCharco(padre, "CasaRegresoInterior", new Vector3(0.15f, 2.65f, -2.85f), 9.5f, 2.8f, new Color(1.0f, 0.82f, 0.48f), false);

            return new ResultadoSignoDeRegreso
            {
                UsoA = n.raizHab,
                UsoB = n.raizFiesta,
                FormasUsoA = new[]
                {
                    new FormaVisualOpcional { idForma = "casa-abierta", visual = n.formaHabCasa },
                    new FormaVisualOpcional { idForma = "hilo-abierto", visual = n.formaHabHilo },
                    new FormaVisualOpcional { idForma = "plaza-canto", visual = n.formaHabCanto },
                },
                ImpresosBase = MaterialesBase.ImpresosDe(n.letrero),
                HabitantesUsoA = new[] { n.quienesHabitan },
                HabitantesUsoB = new[] { n.fiestaCalle },
                AlcanceZona = 5.2f,
                CentroZonaLocal = new Vector3(0.0f, 1.5f, -0.5f),
            };
        }

        static void ConstruirCasaPostalClave(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform k = MaterialesBase.Contenedor("Clave: La casa de la postal", raiz);
            // Orientada al sur (180°): sol sur-suroeste baña la fachada entera (dot = +0,82) y el interior queda alineado con los ejes mundo.
            k.SetPositionAndRotation(new Vector3(8.0f, 0f, 126.0f), Quaternion.Euler(0f, 180f, 0f));

            NucleoCasaPostal n = ConstruirNucleoCasaPostal(k, m, conColisionCasa: true);

            // Luces cálidas de fachada, portal, adoquines y lámpara interior sobre la mesa.
            AnadirLuzPuntualYCharco(k, "CasaFachadaO", new Vector3(2.8f, 3.25f, 2.15f), 12.5f, 2.8f, new Color(1.0f, 0.78f, 0.42f), true, 3.6f);
            AnadirLuzPuntualYCharco(k, "CasaFachadaE", new Vector3(-2.8f, 3.25f, 2.15f), 12.5f, 2.8f, new Color(1.0f, 0.76f, 0.44f), true, 3.6f);
            AnadirLuzPuntualYCharco(k, "CasaUmbral", new Vector3(0.0f, 2.85f, 0.85f), 9.5f, 2.4f, new Color(1.0f, 0.86f, 0.54f), true, 2.6f);
            AnadirLuzPuntualYCharco(k, "CasaInterior", new Vector3(0.15f, 2.65f, -2.85f), 10.0f, 3.2f, new Color(1.0f, 0.82f, 0.48f), false);

            // Caballete de obra junto al costado de ladrillo fresco con la postal-plano que sirvió para levantar la casa.
            Transform cabPlano = InstanciarM5("M5_CaballetePostal", k, new Vector3(5.25f, 0f, 0.85f), -28f, "CaballetePlanoPostal", conColision: false);
            MaterialesBase.Caja("PlanoPostalBase", cabPlano, 0f, 1.54f, 0.16f, 1.04f, 0.72f, 0.03f, m.Papel, false)
                .localRotation = Quaternion.Euler(-8f, 0f, 0f);
            MaterialesBase.Caja("PlanoPostalSilueta", cabPlano, 0f, 1.50f, 0.19f, 0.56f, 0.42f, 0.02f, MaterialM5("estuco_fachada"), false)
                .localRotation = Quaternion.Euler(-8f, 0f, 0f);

            // Cosa: la casa real habitada y su puerta abierta hacia la sala iluminada.
            Transform cosa = MaterialesBase.Contenedor("Casa habitada", k);
            cosa.localPosition = new Vector3(0f, 1.40f, 0.72f);
            cosa.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(2.60f, 2.40f, 1.10f), Vector3.zero);

            // Acompañante Uso 1: vecino apoyado en la baranda del balcón del segundo piso (y = 3,50, profundidad y altura propias).
            HabitanteEnEscena compHabitante = MontarPersonajes.CrearHabitante(
                k, "Vecino del balcón", "habitante-vecino",
                new Vector3(2.35f, 3.50f, 0.62f), -18f,
                new Vector3(2.15f, 3.50f, 0.68f), 16f, m);
            compHabitante.transform.localScale = new Vector3(0.92f, 0.92f, 0.92f);

            // Acompañante Uso 2: músico agachado junto a un tambor en la esquina este de la plaza.
            InstanciarM5("M5_TamborCarnaval", k, new Vector3(-4.72f, 0f, 1.92f), -35f, "TamborPlazaCasa", conColision: false);
            HabitanteEnEscena compFiesta = MontarPersonajes.CrearHabitante(
                k, "Músico junto al tambor", "fiesta-vecino",
                new Vector3(-4.10f, 0f, 1.45f), 66f,
                new Vector3(-3.75f, 0f, 1.65f), 24f, m);
            compFiesta.transform.localScale = new Vector3(0.96f, 0.80f, 0.96f);
            ColocarMascaraEnHabitante(compFiesta, 1);

            Renderer[] impresosCasa = MaterialesBase.ImpresosDe(n.letrero);
            ZonaDeColor zonaHab = MaterialesBase.Zona(k, "quienes la habitan", new Vector3(0.4f, 1.5f, -1.6f), 8.4f,
                n.raizHab, impresosCasa, PaletaHabitantes);
            zonaHab.Tecnica = TecnicaDeColor.Oleo;

            ZonaDeColor zonaFiesta = MaterialesBase.Zona(k, "la fiesta que la cruza", new Vector3(-0.4f, 1.5f, -1.2f), 8.6f,
                n.raizFiesta, impresosCasa, PaletaFiesta);
            zonaFiesta.Tecnica = TecnicaDeColor.Oleo;

            Transform sopExtremo = MaterialesBase.Contenedor("SoporteExtremoAbierto", k);
            sopExtremo.localPosition = new Vector3(0f, 2.25f, 2.30f);

            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", k);
            sopFormas.localPosition = new Vector3(0f, 4.44f, 1.68f);
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(new Vector3(3.35f, 0.95f, 0.45f), new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", k);
            sopAbs.localPosition = new Vector3(0f, 3.18f, 1.74f);

            PuntoDeElemento pSigno = AnadirPuntoM5(n.letrero.gameObject, "casa-postal", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.18f));
            PuntoDeElemento pCosa = AnadirPuntoM5(cosa.gameObject, "casa-habitada", TipoElementoSigno.Cosa, new Vector3(0f, 0.10f, 0.35f));
            PuntoDeElemento pHab = AnadirPuntoM5(n.quienesHabitan.gameObject, "quienes-habitan", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));
            PuntoDeElemento pFiesta = AnadirPuntoM5(n.fiestaCalle.gameObject, "fiesta-calle", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));

            // Centro de activación desplazado al borde oeste abierto (+X local = x mundo 3,75): figura fuera de toda silueta
            // y con espacio libre para apartarse tanto hacia el oeste (quienes-habitan) como hacia el este (fiesta-calle).
            var enc = k.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { n.letrero, cosa, n.quienesHabitan.transform, n.fiestaCalle.transform, sopFormas },
                new Vector3(4.25f, 0f, 5.45f), 6.8f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = k.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(
                datos,
                new[] { pSigno, pCosa, pHab, pFiesta },
                new[]
                {
                    new VarianteVisualDeUso
                    {
                        idPersona = "quienes-habitan",
                        zona = zonaHab,
                        visualRehecho = n.raizHab,
                        habitante = n.quienesHabitan,
                        formasOpcionales = new[]
                        {
                            new FormaVisualOpcional { idForma = "casa-abierta", visual = n.formaHabCasa },
                            new FormaVisualOpcional { idForma = "hilo-abierto", visual = n.formaHabHilo },
                            new FormaVisualOpcional { idForma = "plaza-canto", visual = n.formaHabCanto },
                        },
                    },
                    new VarianteVisualDeUso
                    {
                        idPersona = "fiesta-calle",
                        zona = zonaFiesta,
                        visualRehecho = n.raizFiesta,
                        habitante = n.fiestaCalle,
                    },
                },
                sopFormas, sopAbs,
                habVecinos: new[] { compHabitante, compFiesta },
                letrero: n.letrero);
            enEscena.PrepararDudar(sopExtremo, new[]
            {
                new CandidatoDudarEnEscena { idPersona = "quienes-habitan", lado = -1, habitante = n.quienesHabitan },
                new CandidatoDudarEnEscena { idPersona = "fiesta-calle", lado = 1, habitante = n.fiestaCalle },
            });
        }

        // ---- Utilidades de puntos, máscaras y detalles de vestuario ----

        static PuntoDeElemento AnadirPuntoM5(GameObject go, string id, TipoElementoSigno tipo, Vector3 anclaLocal, float escala = 0.18f)
        {
            var p = go.AddComponent<PuntoDeElemento>();
            p.Preparar(id, tipo, anclaLocal, escala);
            return p;
        }

        static void ColocarMascaraEnHabitante(HabitanteEnEscena habitante, int indiceMascara)
        {
            if (!habitante) return;
            Transform soporte = MaterialesBase.Contenedor("SoporteMascara", habitante.transform);
            soporte.localPosition = new Vector3(0f, 1.94f, 0.20f);
            soporte.localRotation = Quaternion.identity;
            soporte.localScale = Vector3.one * 1.15f;
            ConstruirMascaras.Poner(soporte, indiceMascara);
        }

        static void ColocarMascaraEnSoporte(Transform padre, Vector3 posLocal, int indiceMascara)
        {
            Transform soporte = MaterialesBase.Contenedor($"MascaraColgada_{indiceMascara}", padre);
            soporte.localPosition = posLocal;
            soporte.localRotation = Quaternion.identity;
            soporte.localScale = Vector3.one;
            ConstruirMascaras.Poner(soporte, indiceMascara);
        }

        static void AnadirBandaMedioVestir(Transform habitante, Material tela, float inclinacionZ)
        {
            if (!habitante || !tela) return;
            Transform banda = MaterialesBase.Caja("BandaMedioVestir", habitante, 0f, 1.12f, 0.24f, 0.54f, 0.14f, 0.08f, tela, false);
            banda.localRotation = Quaternion.Euler(0f, 0f, inclinacionZ);
            MaterialesBase.Caja("CaboSuelto", habitante, inclinacionZ > 0f ? 0.24f : -0.24f, 0.86f, 0.22f, 0.12f, 0.42f, 0.06f, tela, false)
                .localRotation = Quaternion.Euler(0f, 0f, -inclinacionZ * 0.4f);
        }
    }
}
