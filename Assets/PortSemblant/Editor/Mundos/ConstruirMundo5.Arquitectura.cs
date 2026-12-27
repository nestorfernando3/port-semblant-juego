using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo5
    {
        static void ConstruirTerrenoYCallesCurvas(Transform raiz, MaterialesBase m)
        {
            Transform entorno = MaterialesBase.Contenedor("Arquitectura y calles curvas", raiz);
            Material piedraCalle = MaterialM5("piedra_calle");
            Material piedraClara = MaterialM5("piedra_clara");
            Material estucoNoche = MaterialM5("estuco_noche");
            Material madera = MaterialM5("madera");
            Material maderaOsc = MaterialM5("madera_oscura");
            Material luzFiesta = MaterialM5("luz_fiesta");

            // Suelo continuo del barrio nocturno (y = 0, z de -4 a 158) y mirador alto de llegada (y = 2,00) con bajada suave (8,13°).
            MaterialesBase.Caja("Suelo Barrio Viejo", entorno, 0f, -1.5f, 77f, 118f, 3f, 162f, piedraCalle);
            MaterialesBase.Caja("Mirador de llegada", entorno, 0f, 1.00f, 5.0f, 10.6f, 2.00f, 10.0f, piedraClara);

            // Pretiles bajos del mirador de llegada (abierto hacia el norte por la calle que baja).
            MaterialesBase.Caja("Pretil llegada sur", entorno, 0f, 2.45f, 0.25f, 10.6f, 0.90f, 0.45f, piedraCalle);
            MaterialesBase.Caja("Pretil llegada oeste", entorno, -5.1f, 2.45f, 5.0f, 0.45f, 0.90f, 10.0f, piedraCalle);
            MaterialesBase.Caja("Pretil llegada este", entorno, 5.1f, 2.45f, 5.0f, 0.45f, 0.90f, 10.0f, piedraCalle);
            MaterialesBase.Caja("Pretil bajada oeste", entorno, -4.45f, 2.45f, 9.8f, 1.75f, 0.90f, 0.45f, piedraCalle);
            MaterialesBase.Caja("Pretil bajada este", entorno, 4.45f, 2.45f, 9.8f, 1.75f, 0.90f, 0.45f, piedraCalle);

            // Rampa empedrada continua de z = 10 (y = 2,00) a z = 24 (y = 0,00), ancho 7,2 m, pendiente 8,13°.
            Transform rampa = MaterialesBase.Caja("Rampa mirador", entorno, 0f, 0.80f, 17.0f, 7.2f, 0.40f, 14.45f, piedraClara);
            rampa.localRotation = Quaternion.Euler(8.13f, 0f, 0f);
            // Bordillos escalonados a ambos lados de la bajada (encuadran la perspectiva hacia el barrio y el mar).
            MaterialesBase.Caja("Murete rampa oeste", entorno, -3.85f, 1.25f, 17.0f, 0.52f, 2.25f, 14.2f, piedraCalle);
            MaterialesBase.Caja("Murete rampa este", entorno, 3.85f, 1.25f, 17.0f, 0.52f, 2.25f, 14.2f, piedraCalle);
            MaterialesBase.Caja("Escalonado rampa oeste", entorno, -4.55f, 0.95f, 15.2f, 0.95f, 1.90f, 9.8f, estucoNoche, false);
            MaterialesBase.Caja("Escalonado rampa este", entorno, 4.55f, 0.95f, 15.2f, 0.95f, 1.90f, 9.8f, estucoNoche, false);

            // Calzada curva empedrada (sin colisión, guía visual del recorrido en S sobre el suelo continuo).
            Transform calzada = MaterialesBase.Contenedor("Calzada curva", entorno);
            Vector2[] puntosCurva =
            {
                new(0f, 24f), new(0f, 32f), new(-1.5f, 38f), new(-6.5f, 44f), new(-11.5f, 49f),
                new(-6.0f, 52f), new(-2.5f, 57f), new(5.5f, 64f), new(12.0f, 71f), new(11.0f, 76f),
                new(5.5f, 82f), new(-1.5f, 88f), new(-8.5f, 94f), new(-10.5f, 98f), new(-5.5f, 106f),
                new(2.0f, 114f), new(7.5f, 121f), new(2.5f, 130f), new(-3.5f, 137f), new(-4.0f, 148f),
            };
            for (int i = 0; i < puntosCurva.Length - 1; i++)
            {
                Vector2 a = puntosCurva[i], b = puntosCurva[i + 1];
                Vector2 mid = (a + b) * 0.5f;
                Vector2 diff = b - a;
                float largo = diff.magnitude + 1.5f;
                float ang = Mathf.Atan2(diff.x, diff.y) * Mathf.Rad2Deg;
                Transform tramo = MaterialesBase.Caja($"Adoquin_{i:00}", calzada, mid.x, 0.015f, mid.y, 6.8f, 0.03f, largo, piedraClara, colision: false);
                tramo.localRotation = Quaternion.Euler(0f, ang, 0f);
            }

            // Plazas empedradas en los cuatro signos y mirador de salida.
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "Plaza_Umbral", calzada, new Vector3(-11.0f, 0.01f, 49.5f), new Vector3(14.5f, 0.02f, 13.5f), piedraClara, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "Plaza_Carnaval", calzada, new Vector3(12.0f, 0.01f, 73.5f), new Vector3(15.5f, 0.02f, 14.5f), piedraClara, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "Plaza_Relectura", calzada, new Vector3(-11.0f, 0.01f, 97.5f), new Vector3(14.0f, 0.02f, 13.5f), piedraClara, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "Plaza_CasaPostal", calzada, new Vector3(6.0f, 0.01f, 121.0f), new Vector3(19.0f, 0.02f, 18.0f), piedraClara, false);
            MaterialesBase.Caja("Muelle_MiradorFinal", calzada, -4.0f, 0.015f, 150.5f, 18.0f, 0.03f, 13.0f, piedraClara, colision: false);

            // Mar nocturno al norte del barrio (visible desde la bajada de llegada y ancho desde el mirador de salida).
            MaterialesBase.Caja("Mar nocturno", entorno, 0f, -2.5f, 285f, 460f, 1f, 265f, m.Mar, colision: false);
            Transform horizonte = MaterialesBase.Contenedor("Horizonte nocturno", entorno);
            FabricaDeModelos.Barco(horizonte, new Vector3(-24f, -2.75f, 198f), 14f, proyectarSombra: false);
            FabricaDeModelos.Barco(horizonte, new Vector3(22f, -2.75f, 218f), -162f, proyectarSombra: false);
            // Espigón lejano con faros cálidos indicando el regreso al muelle al otro lado de la bahía.
            MaterialesBase.Caja("Espigon lejano", horizonte, -4f, -1.55f, 240f, 6.5f, 1.5f, 46f, piedraCalle, colision: false);
            for (int i = 0; i < 4; i++)
                MaterialesBase.Pieza(PrimitiveType.Sphere, $"LuzMuelleLejano_{i}", horizonte,
                    new Vector3(-4f, 1.35f, 222f + i * 12f), new Vector3(0.75f, 0.75f, 0.75f), luzFiesta, false);
            // Cabos costeros rodeando la bahía nocturna (silueta lejana sin tapar el cielo).
            MaterialesBase.Pieza(PrimitiveType.Sphere, "Cabo_Oeste", horizonte, new Vector3(-118f, -6f, 295f), new Vector3(135f, 38f, 76f), estucoNoche, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "Cabo_Este", horizonte, new Vector3(124f, -6f, 310f), new Vector3(145f, 44f, 82f), estucoNoche, false);

            // --- CALLES CURVAS DE FACHADAS COPIADAS, ESQUINAS Y TRAMOYAS ---
            Transform fachadas = MaterialesBase.Contenedor("Calles curvas de fachadas copiadas", entorno);

            // Tramo 0 (Llegada y calle que baja, z = 10..38):
            // Esquinas encendidas en primer plano + dos fachadas de tramoya giradas para que sus puntales traseros se lean sin estorbo al llegar.
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(-9.2f, 1.0f, 13.8f), 128f, "EsquinaLlegada_Oeste");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(9.2f, 1.0f, 14.0f), -128f, "EsquinaLlegada_Este");
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(-7.4f, 0f, 23.5f), -36f, "FachadaTramoyaLlegada_Oeste");
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(7.4f, 0f, 24.0f), 36f, "FachadaTramoyaLlegada_Este");
            // Arco que enmarca el final de la bajada y deja pasar la vista hacia el mar al fondo.
            InstanciarM5("M5_ArcoCallejon", fachadas, new Vector3(0.0f, 0f, 37.5f), 0f, "Arco_EntradaBarrio");

            // Tramo 1 (Curva hacia el Umbral, z = 38..62):
            // Costado oeste bien vestido; costado este del Umbral (-9..-2, z = 47..58) despejado para el callejón lateral de Dudar.
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(-16.2f, 0f, 40.4f), 126f, "FachadaCopiada_U1");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(-22.2f, 0f, 48.2f), 124f, "EsquinaCurva_UmbralOeste");
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(-20.4f, 0f, 57.6f), 166f, "FachadaCopiada_UmbralFondo");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(7.6f, 0f, 44.5f), -148f, "EsquinaCurva_Tramo1Este");

            // Tramo 2 (Cruce festivo y plaza recogida del Carnaval, z = 60..86):
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(5.6f, 0f, 59.5f), -162f, "FachadaCopiada_C1");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(24.6f, 0f, 70.5f), -132f, "EsquinaCurva_CarnavalEste");
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(21.6f, 0f, 83.2f), -168f, "FachadaCopiada_CarnavalNorte");
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(8.5f, 0f, 82.8f), 178f, "FachadaCopiada_CarnavalOeste");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(-6.8f, 0f, 70.0f), 132f, "EsquinaCurva_CentroOeste");

            // Tramo 3 (Arco y taller acogedor de la Relectura de la postal, z = 84..110):
            InstanciarM5("M5_ArcoCallejon", fachadas, new Vector3(-1.5f, 0f, 88.2f), -34f, "Arco_HaciaRelectura");
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(-21.6f, 0f, 95.8f), 136f, "FachadaCopiada_RelOeste");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(-19.2f, 0f, 108.4f), 152f, "EsquinaCurva_RelNorte");
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(-7.4f, 0f, 106.5f), -162f, "FachadaCopiada_RelEste");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(8.2f, 0f, 96.5f), -142f, "EsquinaCurva_Tramo3Este");

            // Tramo 4 (Gran plaza íntima de la Casa de la Postal, z = 110..136):
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(-6.2f, 0f, 117.5f), 124f, "FachadaCopiada_CasaO1");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(-6.8f, 0f, 127.8f), 140f, "EsquinaCurva_CasaO2");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(19.6f, 0f, 121.8f), -136f, "EsquinaCurva_CasaE1");
            InstanciarM5("M5_FachadaCopiada", fachadas, new Vector3(17.2f, 0f, 132.4f), -168f, "FachadaCopiada_CasaE2");
            // Arco de salida hacia el mirador del mar (detrás de la cámara final para cruzarlo al llegar).
            InstanciarM5("M5_ArcoCallejon", fachadas, new Vector3(-4.0f, 0f, 134.2f), 0f, "Arco_HaciaElMar");

            // Tramo 5 (Flancos del mirador final, primer término a ambos lados sin tapar la puerta ni la figura):
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(-13.8f, 0f, 141.2f), 132f, "EsquinaMirador_Oeste");
            InstanciarM5("M5_FachadaEsquinaCurva", fachadas, new Vector3(5.6f, 0f, 141.6f), -136f, "EsquinaMirador_Este");

            // Telón escalonado de azoteas lejanas en laderas oeste y este (profundidad sin bloquear el mar central).
            Transform telon = MaterialesBase.Contenedor("Azoteas escalonadas nocturnas", entorno);
            Vector3[] azoteas =
            {
                new(-24f, 2.2f, 26f), new(-32f, 2.8f, 58f), new(-31f, 2.5f, 94f), new(-26f, 2.2f, 130f),
                new(24f, 2.4f, 28f), new(32f, 2.8f, 64f), new(30f, 2.5f, 104f), new(27f, 2.2f, 134f),
            };
            for (int i = 0; i < azoteas.Length; i++)
            {
                float giro = azoteas[i].x < 0f ? 132f + i * 5f : -132f - i * 5f;
                InstanciarM5("M5_FachadaEsquinaCurva", telon, azoteas[i], giro, $"AzoteaLejana_{i}", conColision: false, proyectarSombra: false);
            }

            // --- ROPA TENDIDA Y GUIRNALDAS DE LUCES DE FIESTA ---
            Transform cuerdas = MaterialesBase.Contenedor("Ropa tendida y luces de fiesta", entorno);
            (Vector3 pos, float giro)[] tendederos =
            {
                (new Vector3(0.0f, 5.15f, 12.2f), 178f),
                (new Vector3(0.2f, 4.35f, 20.8f), 186f),
                (new Vector3(-11.2f, 4.75f, 46.2f), 154f),
                (new Vector3(-11.2f, 4.75f, 94.8f), 158f),
                (new Vector3(2.8f, 4.95f, 114.2f), 172f),
            };
            for (int i = 0; i < tendederos.Length; i++)
                InstanciarM5("M5_TendederoRopa", cuerdas, tendederos[i].pos, tendederos[i].giro,
                    $"TendederoRopa_{i:00}", conColision: false, proyectarSombra: false);

            (Vector3 pos, float giro)[] guirnaldas =
            {
                (new Vector3(0.0f, 5.55f, 15.8f), 4f),
                (new Vector3(0.0f, 4.65f, 28.2f), -6f),
                (new Vector3(-6.5f, 4.95f, 43.5f), 28f),
                (new Vector3(-2.5f, 5.05f, 58.2f), -34f),
                (new Vector3(9.5f, 5.10f, 68.0f), -26f),
                (new Vector3(13.8f, 5.15f, 74.2f), 206f),
                (new Vector3(4.0f, 5.00f, 83.2f), 32f),
                (new Vector3(-9.2f, 5.00f, 96.2f), 156f),
                (new Vector3(3.5f, 5.20f, 117.5f), -14f),
                (new Vector3(8.0f, 5.55f, 122.4f), 180f),
                (new Vector3(-4.0f, 5.05f, 143.4f), 4f),
            };
            for (int i = 0; i < guirnaldas.Length; i++)
                InstanciarM5("M5_GuirnaldaFiesta", cuerdas, guirnaldas[i].pos, guirnaldas[i].giro,
                    $"GuirnaldaFiesta_{i:00}", conColision: false, proyectarSombra: false);

            // Farolas nocturnas en las esquinas exteriores + luz puntual cálida y charco de luz en adoquines.
            (Vector3 pos, float giro, bool conCharco)[] faroles =
            {
                (new Vector3(-4.2f, 2.00f, 8.2f), 135f, false),
                (new Vector3(4.2f, 2.00f, 8.2f), -135f, false),
                (new Vector3(-5.0f, 0f, 26.8f), 135f, true),
                (new Vector3(5.0f, 0f, 27.2f), -135f, true),
                (new Vector3(-18.2f, 0f, 46.8f), 135f, true),
                (new Vector3(-13.8f, 0f, 56.2f), 28f, true),
                (new Vector3(6.8f, 0f, 64.5f), -150f, true),
                (new Vector3(20.6f, 0f, 69.5f), -135f, true),
                (new Vector3(7.6f, 0f, 79.2f), 155f, true),
                (new Vector3(-18.4f, 0f, 94.6f), 140f, true),
                (new Vector3(-7.6f, 0f, 103.5f), -150f, true),
                (new Vector3(-2.4f, 0f, 118.2f), 125f, true),
                (new Vector3(15.2f, 0f, 121.2f), -140f, true),
                (new Vector3(-8.4f, 0f, 142.2f), 145f, true),
                (new Vector3(0.4f, 0f, 142.0f), -145f, true),
            };
            Color ambarFarol = new(1.0f, 0.78f, 0.42f);
            for (int i = 0; i < faroles.Length; i++)
            {
                InstanciarM5("M5_FarolNoche", cuerdas, faroles[i].pos, faroles[i].giro, $"FarolNoche_{i:00}");
                AnadirLuzPuntualYCharco(cuerdas, $"Farol_{i:00}",
                    faroles[i].pos + new Vector3(0f, 3.25f, 0f), 10.5f, 2.2f, ambarFarol,
                    conCharcoSuelo: faroles[i].conCharco, radioCharco: 2.8f);
            }

            // Primer término físico del mirador de salida (cajas de madera y maceteros junto a los pilares del callejón).
            Transform adorno = MaterialesBase.Contenedor("Vegetación y primer término", entorno);
            Vector3[] maceteros =
            {
                new(-4.1f, 2.00f, 5.2f), new(4.1f, 2.00f, 5.2f),
                new(-5.2f, 0f, 21.8f), new(5.2f, 0f, 22.4f),
                new(-17.8f, 0f, 49.4f), new(-8.8f, 0f, 42.5f),
                new(19.8f, 0f, 72.8f), new(8.4f, 0f, 75.5f),
                new(-17.6f, 0f, 97.6f), new(-8.2f, 0f, 92.2f),
                new(-2.2f, 0f, 122.4f), new(14.8f, 0f, 124.2f),
                new(-7.4f, 0f, 141.2f), new(0.2f, 0f, 141.0f),
            };
            for (int i = 0; i < maceteros.Length; i++)
                InstanciarM5("M5_MaceteroNoche", adorno, maceteros[i], i * 47f, $"Macetero_{i:00}", conColision: false);

            // Cajas de madera en primer término derecho del mirador de salida (profundidad y ritmo hacia el puerto).
            Transform cajasSalida = MaterialesBase.Contenedor("CajasMiradorSalida", adorno);
            cajasSalida.localPosition = new Vector3(1.1f, 0f, 140.4f);
            MaterialesBase.Caja("CajaSalidaBase", cajasSalida, 0f, 0.36f, 0f, 0.96f, 0.72f, 0.74f, madera, false)
                .localRotation = Quaternion.Euler(0f, -18f, 0f);
            MaterialesBase.Caja("CajaSalidaAlta", cajasSalida, 0.14f, 0.96f, -0.05f, 0.64f, 0.48f, 0.54f, maderaOsc, false)
                .localRotation = Quaternion.Euler(0f, 12f, 0f);

            // Límites invisibles del barrio (en CapaIgnorarRayos para no estorbar nunca a la cámara).
            Transform limites = MaterialesBase.Contenedor("Límites del barrio", entorno);
            MaterialesBase.Limite("Limite Sur Mirador", limites, 0f, -0.1f, 57f, 0.4f);
            MaterialesBase.Limite("Limite Oeste General", limites, -28.0f, 78f, 0.5f, 156f);
            MaterialesBase.Limite("Limite Este General", limites, 28.0f, 78f, 0.5f, 156f);
            MaterialesBase.Limite("Limite Mirador Mar Norte", limites, -4.0f, 157.0f, 22f, 0.4f);
            MaterialesBase.Limite("Limite Mirador Mar Oeste", limites, -13.2f, 151.5f, 0.4f, 12f);
            MaterialesBase.Limite("Limite Mirador Mar Este", limites, 5.2f, 151.5f, 0.4f, 12f);
            // Cierres laterales a la altura de la salida para encauzar el paso por la puerta del mar (x en [-7.1, -0.9]).
            MaterialesBase.Limite("Limite Salida Oeste", limites, -22.2f, 148.0f, 30f, 0.6f);
            MaterialesBase.Limite("Limite Salida Este", limites, 14.2f, 148.0f, 30f, 0.6f);
        }

        /// <summary>
        /// Cartel impreso de la figura de círculo cerrado en pose de FACHADA
        /// y el gesto/mural con que los habitantes la nombran: «la que ya vivía aquí».
        /// </summary>
        static void ConstruirCartelFachadaYNombrar(Transform raiz, MaterialesBase m)
        {
            Material hierro = MaterialM5("hierro");
            Material piedra = MaterialM5("piedra_calle");
            Material estuco = MaterialM5("estuco_fachada");
            Material madera = MaterialM5("madera");
            Material maderaOsc = MaterialM5("madera_oscura");
            Material luz = MaterialM5("luz_fiesta");

            // 1. Cartel de la figura de círculo cerrado — Pose: FACHADA (lado oeste al pie de la bajada).
            Transform cartelRaiz = MaterialesBase.Contenedor("Cartel: Figura de círculo cerrado (fachada)", raiz);
            cartelRaiz.SetPositionAndRotation(new Vector3(-6.2f, 0f, 31.5f), Quaternion.Euler(0f, 148f, 0f));

            MaterialesBase.Caja("MuroSoporteCartel", cartelRaiz, 0f, 1.98f, -0.20f, 3.3f, 3.96f, 0.34f, piedra);
            MaterialesBase.Caja("TejadilloCartel", cartelRaiz, 0f, 4.02f, 0.08f, 3.6f, 0.16f, 0.98f, hierro, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "FocoCartel", cartelRaiz, new Vector3(0f, 3.78f, 0.40f), new Vector3(0.28f, 0.24f, 0.28f), luz, false);
            ColgarConTirantes(cartelRaiz, 0.92f, 3.44f, 0.02f, 3.96f, 0.18f, hierro);

            Transform placa = MaterialesBase.Contenedor("CartelImpresoFachada", cartelRaiz);
            placa.localPosition = new Vector3(0f, 2.02f, 0.02f);
            MaterialesBase.Lamina(MaterialesBase.Caja("BordeCartel", placa, 0f, 0f, 0f, 2.05f, 2.85f, 0.04f, m.Impreso, false), "cartel_facade");

            // 2. Cómo la nombran los habitantes: «la que ya vivía aquí» (puerta cálida abierta, dibujo pintado y vecina de perfil).
            Transform nombrar = MaterialesBase.Contenedor("Nombrar: La que ya vivía aquí", raiz);
            nombrar.SetPositionAndRotation(new Vector3(6.2f, 0f, 31.8f), Quaternion.Euler(0f, 210f, 0f));

            MaterialesBase.Caja("MuroUmbralVecina", nombrar, 0f, 1.92f, -0.25f, 3.8f, 3.84f, 0.35f, estuco);
            MaterialesBase.Caja("AleroUmbralVecina", nombrar, 0f, 3.88f, 0.06f, 4.0f, 0.16f, 0.84f, maderaOsc, false);
            MaterialesBase.Caja("PuertaAbiertaVecina", nombrar, -0.95f, 1.15f, -0.04f, 1.08f, 2.30f, 0.08f, maderaOsc, false);
            MaterialesBase.Caja("LuzInteriorVecina", nombrar, -0.95f, 1.24f, -0.01f, 0.80f, 1.94f, 0.04f, luz, false);
            AnadirLuzPuntualYCharco(nombrar, "UmbralVecina", new Vector3(-0.75f, 2.25f, 0.55f), 8.5f, 2.0f, new Color(1.0f, 0.82f, 0.48f), true, 2.4f);

            // Tabla pintada a mano y colgada bajo el alero (casita abierta a pincel, círculo abierto y llave).
            Transform dibujo = MaterialesBase.Contenedor("Dibujo: Ya vivía aquí", nombrar);
            dibujo.localPosition = new Vector3(0.72f, 1.92f, 0.04f);
            ColgarConTirantes(dibujo, 0.46f, 0.60f, 0.0f, 1.90f, 0.10f, hierro);
            MaterialesBase.Caja("TableroDibujo", dibujo, 0f, 0f, 0f, 1.38f, 1.24f, 0.045f, maderaOsc, false);
            PonerTrazoPintado("TrazoCasaNombrarTecho", dibujo, "umbral_techo", new Vector3(0.42f, 0.18f, 0.04f), m.Papel, 0f, 0.92f);
            PonerTrazoPintado("TrazoCasaNombrarMuro", dibujo, "umbral_muro", new Vector3(0.42f, 0.12f, 0.04f), m.Papel, 0f, 0.92f);
            for (int i = 0; i < 10; i++)
            {
                float ang = (i * 25f + 45f) * Mathf.Deg2Rad;
                Transform seg = MaterialesBase.Caja($"AroAbiertoMural_{i}", dibujo,
                    Mathf.Cos(ang) * 0.15f, 0.08f + Mathf.Sin(ang) * 0.15f, 0.04f, 0.08f, 0.045f, 0.02f, luz, false);
                seg.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
            }
            MaterialesBase.Caja("LlaveVara", dibujo, 0.04f, -0.34f, 0.04f, 0.42f, 0.055f, 0.02f, madera, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "LlaveAro", dibujo, new Vector3(-0.20f, -0.34f, 0.04f), new Vector3(0.16f, 0.16f, 0.03f), luz, false);
            MaterialesBase.Caja("LlaveDiente", dibujo, 0.20f, -0.41f, 0.04f, 0.06f, 0.11f, 0.02f, madera, false);

            // Vecina apoyada en el marco de su puerta, de perfil hacia quien llega (no de frente).
            HabitanteEnEscena vecinaAcoge = MontarPersonajes.CrearHabitante(
                nombrar, "Vecina que la reconoce", "vecina-ya-vivia-aqui",
                new Vector3(-0.32f, 0f, 0.56f), -54f,
                new Vector3(-0.24f, 0f, 0.66f), -26f, m);
            vecinaAcoge.transform.localScale = new Vector3(0.95f, 0.95f, 0.95f);
            vecinaAcoge.AplicarEstado(true, inmediato: true);
        }

        static void ConstruirSalidaRegreso(Transform raiz, MaterialesBase m)
        {
            Transform salida = MaterialesBase.Contenedor("Salida: Hacia el regreso al muelle", raiz);
            // Local +Z coincide con +Z mundo (hacia el mar nocturno y el muelle del regreso).
            salida.SetPositionAndRotation(new Vector3(-4.0f, 0f, 148.0f), Quaternion.identity);

            Material hierro = MaterialM5("hierro");
            Material piedraClara = MaterialM5("piedra_clara");

            InstanciarM5("M5_PuertaMiradorMar", salida, Vector3.zero, 0f, "PorticoMar");

            Transform hojaIzq = MaterialesBase.Contenedor("HojaIzquierda", salida);
            hojaIzq.localPosition = new Vector3(-3.05f, 0f, 0f);
            ConstruirHojaRejaM5(hojaIzq, 1f, hierro);

            Transform hojaDer = MaterialesBase.Contenedor("HojaDerecha", salida);
            hojaDer.localPosition = new Vector3(3.05f, 0f, 0f);
            ConstruirHojaRejaM5(hojaDer, -1f, hierro);

            var bloqueoGo = new GameObject("BloqueoSalida");
            bloqueoGo.layer = OclusionCamara.CapaIgnorarRayos;
            bloqueoGo.transform.SetParent(salida, false);
            bloqueoGo.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            var bloqueoCol = bloqueoGo.AddComponent<BoxCollider>();
            bloqueoCol.size = new Vector3(6.2f, 4.2f, 0.45f);

            Transform cinta = MaterialesBase.Contenedor("CintaImpresaSalida", salida);
            MaterialesBase.Lamina(MaterialesBase.Caja("BandaCierre", cinta, 0f, 1.85f, -0.22f, 5.9f, 0.44f, 0.05f, m.Impreso, false), "cinta", haciaAtras: true);

            // Dos medallones colgados bajo el arco: umbral («umbral-fachada») a la izquierda y signo clave («casa-postal») a la derecha.
            ColgarConTirantes(salida, 0.92f, 5.42f, -0.05f, 5.75f, -0.05f, hierro);
            MaterialesBase.Caja("SoporteMedallon", salida, 0f, 5.10f, -0.05f, 2.36f, 0.72f, 0.14f, piedraClara, false);

            GameObject impUmbral = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_umbral-fachada", salida, -0.56f, 5.10f, -0.15f, 0.84f, 0.52f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            Transform pintUmbral = MaterialesBase.Contenedor("MedallonPintado_umbral-fachada", salida);
            pintUmbral.localPosition = new Vector3(-0.56f, 5.10f, -0.15f);
            PonerTrazoPintado("MedallonUmbralMuro", pintUmbral, "umbral_muro", new Vector3(0.20f, 0.02f, -0.02f), MaterialM5("luz_fiesta"), 0f, 0.52f);
            PonerTrazoPintado("MedallonUmbralHilo", pintUmbral, "umbral_hilo", new Vector3(0.0f, -0.06f, -0.03f), MaterialM5("luz_fiesta"), 0f, 0.44f);
            pintUmbral.gameObject.SetActive(false);

            GameObject imp = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_casa-postal", salida, 0.56f, 5.10f, -0.15f, 0.84f, 0.52f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            Transform pintRaiz = MaterialesBase.Contenedor("MedallonPintado_casa-postal", salida);
            pintRaiz.localPosition = new Vector3(0.56f, 5.10f, -0.15f);
            PonerTrazoPintado("MedallonTrazoTecho", pintRaiz, "umbral_techo", new Vector3(0.24f, 0.04f, -0.02f), MaterialM5("luz_fiesta"), 0f, 0.56f);
            PonerTrazoPintado("MedallonTrazoHilo", pintRaiz, "umbral_hilo", new Vector3(0.0f, -0.06f, -0.03f), MaterialM5("luz_fiesta"), 0f, 0.48f);
            pintRaiz.gameObject.SetActive(false);

            var medallones = new[]
            {
                new MedallonDeSalida { idSigno = "umbral-fachada", impreso = impUmbral, pintado = pintUmbral.gameObject },
                new MedallonDeSalida { idSigno = "casa-postal", impreso = imp, pintado = pintRaiz.gameObject },
            };

            var compSalida = salida.gameObject.AddComponent<SalidaDeMundo>();
            compSalida.Preparar(IdMundo5, hojaIzq, hojaDer, bloqueoCol, cinta.gameObject, medallones, 149.4f);
            compSalida.ConfigurarDestino("Regreso", enDireccionLocal: true, distLocal: 1.4f, anchoLocal: 4.8f, abiertaSiempre: false);
        }

        static void ConstruirHojaRejaM5(Transform pivote, float direccion, Material hierro)
        {
            const float ancho = 3.0f;
            MaterialesBase.Caja("BarraSuperior", pivote, direccion * ancho * 0.5f, 3.4f, 0f, ancho, 0.11f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraMedia", pivote, direccion * ancho * 0.5f, 1.85f, 0f, ancho, 0.09f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraInferior", pivote, direccion * ancho * 0.5f, 0.28f, 0f, ancho, 0.11f, 0.10f, hierro, false);
            for (int i = 0; i <= 5; i++)
                MaterialesBase.Caja($"Barrote_{i}", pivote, direccion * (0.20f + i * 0.52f), 1.85f, 0f, 0.075f, 3.35f, 0.075f, hierro, false);
        }

        static void ConstruirEncuadresBarrio(Transform raiz)
        {
            Transform enc = MaterialesBase.Contenedor("Encuadres", raiz);

            // 0. Llegada: calle empedrada que baja, fachadas de tramoya con puntales desde atrás, ropa tendida, ventanas encendidas y mar al fondo.
            MaterialesBase.CrearEncuadre("Encuadre: Mirador de llegada", enc,
                new Vector3(0f, 3.2f, 5.8f), new Vector3(14f, 7f, 11.5f),
                new Vector3(0f, 2.0f, 6.0f),
                new Vector3(-1.45f, 4.25f, 0.85f),
                new Vector3(0.20f, 1.15f, 32.0f),
                50f, new Vector2(16f, 9f), 0);

            // 1. Bajada y entrada al barrio (muestra el cartel de fachada a la izquierda y el umbral cálido a la derecha).
            MaterialesBase.CrearEncuadre("Encuadre: Entrada y cartel de fachada", enc,
                new Vector3(0f, 3.0f, 24.5f), new Vector3(22f, 8f, 24f),
                new Vector3(0f, 0.2f, 26.0f),
                new Vector3(0.4f, 3.45f, 17.8f),
                new Vector3(0.0f, 1.85f, 34.0f),
                48f, new Vector2(16f, 9f), 1);

            // 2. Curva oeste hacia la plazuela del Umbral (cámara pasada la embocadura del arco para vista despejada).
            MaterialesBase.CrearEncuadre("Encuadre: Curva de fachadas copiadas", enc,
                new Vector3(-5.5f, 3.0f, 42.0f), new Vector3(18f, 8f, 12f),
                new Vector3(-5.5f, 0f, 42.0f),
                new Vector3(-0.6f, 3.15f, 39.2f),
                new Vector3(-14.0f, 2.0f, 52.0f),
                46f, new Vector2(16f, 9f), 2);

            // 3. Plazuela frontal del Umbral (prioridad 0).
            MaterialesBase.CrearEncuadre("Encuadre: Plazuela del umbral", enc,
                new Vector3(-13.5f, 3.0f, 49.5f), new Vector3(16f, 8f, 14f),
                new Vector3(-11.5f, 0f, 48.0f),
                new Vector3(-11.5f, 3.10f, 41.2f),
                new Vector3(-14.0f, 2.15f, 52.0f),
                46f, new Vector2(16f, 9f), 3);

            // 3b. Costado del decorado del Umbral (prioridad 1): al dar tres pasos al lado (hacia el este),
            // la cámara gira detrás del costado del muro y revela la fachada delgada con sus puntales de madera y lastre.
            var goCostado = new GameObject("Encuadre: Costado del decorado del umbral");
            goCostado.transform.SetParent(enc, false);
            goCostado.AddComponent<Encuadre>().Preparar(
                new Vector3(-5.8f, 2.8f, 50.5f), new Vector3(7.0f, 6.5f, 11.0f),
                new Vector3(-7.2f, 0f, 48.0f),
                new Vector3(-2.6f, 2.75f, 56.8f),
                new Vector3(-11.2f, 1.85f, 50.4f),
                52f, new Vector2(14f, 8f), 4, prioridadVolumen: 1);

            // 4. Tramo curvo central hacia la tarima del Carnaval.
            MaterialesBase.CrearEncuadre("Encuadre: Curva de luces de fiesta", enc,
                new Vector3(4.5f, 3.0f, 64.0f), new Vector3(20f, 8f, 13f),
                new Vector3(4.5f, 0f, 64.0f),
                new Vector3(-1.8f, 3.25f, 58.6f),
                new Vector3(15.2f, 2.15f, 75.5f),
                46f, new Vector2(16f, 9f), 5);

            // 5. Plazuela de la tarima del Carnaval.
            MaterialesBase.CrearEncuadre("Encuadre: Plazuela del carnaval", enc,
                new Vector3(13.0f, 3.0f, 74.5f), new Vector3(19f, 8f, 17f),
                new Vector3(12.0f, 0f, 73.5f),
                new Vector3(7.4f, 3.20f, 64.2f),
                new Vector3(16.0f, 2.15f, 76.0f),
                46f, new Vector2(16f, 9f), 6);

            // 6. Arco del callejón y taller nocturno de la Relectura (postal del Pasaje).
            MaterialesBase.CrearEncuadre("Encuadre: Arco y postal del Pasaje", enc,
                new Vector3(-7.0f, 3.0f, 94.5f), new Vector3(26f, 8f, 22f),
                new Vector3(-10.5f, 0f, 97.0f),
                new Vector3(-7.4f, 3.15f, 88.4f),
                new Vector3(-14.2f, 2.10f, 100.0f),
                46f, new Vector2(16f, 9f), 7);

            // 7. Plaza íntima de la Casa de la Postal (exterior iluminado al óleo).
            MaterialesBase.CrearEncuadre("Encuadre: Plaza de la Casa de la Postal", enc,
                new Vector3(6.5f, 3.0f, 118.5f), new Vector3(24f, 8f, 24f),
                new Vector3(6.5f, 0f, 120.5f),
                new Vector3(4.6f, 3.45f, 111.2f),
                new Vector3(8.0f, 2.55f, 126.2f),
                48f, new Vector2(16f, 9f), 8);

            // 8. Interior vivido de la Casa de la Postal (prioridad 2 para cortar al cruzar la puerta abierta).
            var goInt = new GameObject("Encuadre: Interior de la Casa de la Postal");
            goInt.transform.SetParent(enc, false);
            goInt.AddComponent<Encuadre>().Preparar(
                new Vector3(8.0f, 1.8f, 128.9f), new Vector3(7.4f, 3.6f, 4.8f),
                new Vector3(8.0f, 0f, 127.6f),
                new Vector3(4.7f, 2.30f, 126.8f),
                new Vector3(8.8f, 1.15f, 129.6f),
                52f, new Vector2(12f, 7f), 9, prioridadVolumen: 2);

            // 9. Mirador final hacia el mar nocturno: primer término (faroles, cajas, maceteros),
            // figura completa sin recortar y puerta del mar abierta hacia la bahía y el espigón lejano.
            MaterialesBase.CrearEncuadre("Encuadre: Mirador final hacia el mar", enc,
                new Vector3(-4.0f, 3.0f, 145.5f), new Vector3(22f, 8f, 22f),
                new Vector3(-4.0f, 0f, 145.0f),
                new Vector3(-2.1f, 2.65f, 136.8f),
                new Vector3(-4.0f, 1.25f, 160.0f),
                48f, new Vector2(18f, 10f), 10);
        }
    }
}
