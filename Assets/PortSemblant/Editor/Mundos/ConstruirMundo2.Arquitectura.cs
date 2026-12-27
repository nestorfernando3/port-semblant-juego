using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Arquitectura portuaria vestida (portones corredizos con carriles, números de muelle, poleas,
    /// ventanas altas con lucernario de luz sobre la nave del café, estibas de sacos y cajas, tuberías
    /// del callejón frigorífico, habitantes de ambiente, cartel de Mercancía, pizarra de inspección
    /// y la silueta de vidrio y hierro de El Pasaje al otro lado de la salida).
    /// </summary>
    public sealed partial class ConstruirMundo2
    {
        static void ConstruirArquitecturaYAmbiente(Transform raiz, MaterialesBase m)
        {
            Material piedra = MaterialM2("piedra") ?? m.Medio;
            Material piedraClara = MaterialM2("piedra_clara") ?? m.Claro;
            Material hierro = MaterialM2("hierro") ?? m.Tinta;
            Material madera = MaterialM2("madera") ?? m.Mostrador;
            Material maderaOsc = MaterialM2("madera_oscura") ?? m.Oscuro;
            Material vidrio = MaterialM2("vidrio") ?? m.Papel;
            Material saco = MaterialM2("saco") ?? m.Mostrador;
            Material laton = MaterialM2("laton") ?? m.Claro;

            Transform geo = MaterialesBase.Contenedor("Arquitectura y suelo", raiz);

            // 1. Mar / canal de carga y suelo transitable continuo (y = 0 exacto).
            //    Los nombres con «madera» activan pasos de madera en PasosFigura; el resto suena a piedra.
            MaterialesBase.Caja("Mar del canal", geo, 42f, -2.6f, 18f, 360f, 1f, 260f, m.Mar, false);
            MaterialesBase.Caja("Explanada de llegada", geo, 0f, -1.5f, 17.0f, 22f, 3f, 20f, m.Claro);
            MaterialesBase.Caja("Muelle de carga (madera)", geo, 21f, -1.5f, 29f, 62f, 3f, 16f, m.Papel);
            MaterialesBase.Caja("Paso entre naves", geo, 45f, -1.5f, 48.5f, 16f, 3f, 25f, m.Papel);
            MaterialesBase.Caja("Callejón frigorífico", geo, 20f, -1.5f, 58.5f, 44f, 3f, 17f, m.Claro);
            MaterialesBase.Caja("Suelo nave madera", geo, 47f, -1.5f, 67.5f, 28f, 3f, 22f, m.Papel);
            // La terraza continúa bajo la galería de El Pasaje (X = 58..102) para no cortarse sobre vacío blanco.
            MaterialesBase.Caja("Terraza de salida", geo, 80f, -1.5f, 68.5f, 44f, 3f, 19f, m.Claro);

            // Cantil de madera, juntas de tablones en la explanada y pilotes en el canal.
            MaterialesBase.Caja("Cantil madera canal", geo, 31f, -0.06f, 21.25f, 42f, 0.24f, 0.48f, maderaOsc, false);
            MaterialesBase.Caja("Cantil madera oeste", geo, -10.8f, -0.06f, 23.0f, 0.48f, 0.24f, 26.5f, maderaOsc, false);
            // Traviesas sutiles de muelle en el suelo de llegada para romper la explanada lisa.
            for (int i = 0; i < 4; i++)
                MaterialesBase.Caja("JuntaMuelle_" + i, geo, 0f, 0.005f, 13.8f + i * 3.4f, 19.6f, 0.012f, 0.16f, piedra, false);
            for (int i = 0; i < 8; i++)
                FabricaDeModelos.Pilote(geo, new Vector3(11.5f + i * 5.6f, -2.65f, 20.6f), i * 31f, conColision: false);
            for (int i = 0; i < 5; i++)
                FabricaDeModelos.Pilote(geo, new Vector3(-11.4f, -2.65f, 12.0f + i * 5.6f), -i * 27f, conColision: false);

            // Barandilla baja de hierro y madera en el borde este de la explanada de llegada (primer término).
            Transform baranda = MaterialesBase.Contenedor("Baranda canal llegada", geo);
            for (int i = 0; i < 4; i++)
                MaterialesBase.Caja("PosteBaranda_" + i, baranda, 9.85f, 0.56f, 12.4f + i * 2.7f, 0.11f, 1.12f, 0.11f, hierro, false);
            MaterialesBase.Caja("PasamanosBaranda", baranda, 9.85f, 1.06f, 16.45f, 0.12f, 0.09f, 8.6f, maderaOsc, false);
            MaterialesBase.Caja("TravesanoBaranda", baranda, 9.85f, 0.56f, 16.45f, 0.07f, 0.07f, 8.6f, hierro, false);

            // 2. Límites invisibles cerrando todo el perímetro caminable sin bloquear rayos de cámara.
            Transform limites = MaterialesBase.Contenedor("Límites", raiz);
            MaterialesBase.Limite("Límite llegada sur izq.", limites, -7.25f, 10.2f, 7.5f, 0.4f);
            MaterialesBase.Limite("Límite llegada sur der.", limites, 7.25f, 10.2f, 7.5f, 0.4f);
            MaterialesBase.Limite("Límite regreso sur izq.", limites, -3.7f, 9.1f, 0.4f, 2.6f);
            MaterialesBase.Limite("Límite regreso sur der.", limites, 3.7f, 9.1f, 0.4f, 2.6f);
            MaterialesBase.Limite("Límite llegada fondo sur", limites, 0f, 8.0f, 8.4f, 0.4f);
            MaterialesBase.Limite("Límite oeste llegada y muelle", limites, -10.2f, 23.0f, 0.4f, 26.5f);
            MaterialesBase.Limite("Límite este llegada", limites, 10.2f, 16.0f, 0.4f, 12.0f);
            MaterialesBase.Limite("Límite canal sur", limites, 31.0f, 21.6f, 42.5f, 0.4f);
            MaterialesBase.Limite("Límite este muelle y paso", limites, 52.2f, 39.8f, 0.4f, 37.0f);
            MaterialesBase.Limite("Límite norte muelle", limites, 13.8f, 35.2f, 48.4f, 0.4f);
            MaterialesBase.Limite("Límite oeste paso norte", limites, 37.8f, 42.7f, 0.4f, 15.4f);
            MaterialesBase.Limite("Límite sur callejón frío", limites, 18.0f, 50.2f, 40.0f, 0.4f);
            MaterialesBase.Limite("Límite oeste callejón frío", limites, -1.8f, 58.2f, 0.4f, 16.4f);
            MaterialesBase.Limite("Límite norte callejón frío", limites, 16.35f, 65.8f, 36.7f, 0.4f);
            MaterialesBase.Limite("Límite oeste nave café", limites, 34.2f, 70.5f, 0.4f, 12.0f);
            MaterialesBase.Limite("Límite norte nave y terraza", limites, 61.5f, 75.6f, 54.6f, 0.4f);
            MaterialesBase.Limite("Límite sur terraza salida", limites, 70.2f, 58.8f, 36.4f, 0.4f);
            MaterialesBase.Limite("Límite salida flanco sur", limites, 72.0f, 62.2f, 0.6f, 6.4f);
            MaterialesBase.Limite("Límite salida flanco norte", limites, 72.0f, 74.0f, 0.6f, 4.2f);
            MaterialesBase.Limite("Límite fondo este pasaje", limites, 88.0f, 67.2f, 0.4f, 17.6f);

            // 3. Nave Sur de Almacenes (fachada rica con portones corredizos, carriles, números, poleas y ventanas altas).
            Transform naveSur = MaterialesBase.Contenedor("Nave Sur de Estiba", geo);
            MaterialesBase.Caja("MuroSurAlmacen", naveSur, 13.5f, 4.5f, 36.2f, 48.0f, 9.0f, 1.0f, piedraClara);
            MaterialesBase.Caja("ZocaloSurAlmacen", naveSur, 13.5f, 0.55f, 35.65f, 48.2f, 1.1f, 0.35f, piedra, false);
            MaterialesBase.Caja("DefensaMaderaMuelle", naveSur, 13.5f, 1.08f, 35.46f, 47.6f, 0.18f, 0.16f, maderaOsc, false);
            MaterialesBase.Caja("CornisaSurAlmacen", naveSur, 13.5f, 9.05f, 35.60f, 48.6f, 0.35f, 0.65f, piedra, false);
            MaterialesBase.Caja("MuroNorteAlmacenSur", naveSur, 13.5f, 4.5f, 49.4f, 48.0f, 9.0f, 1.0f, piedraClara);
            MaterialesBase.Caja("MuroEsteAlmacenSur", naveSur, 37.1f, 4.5f, 42.8f, 1.0f, 9.0f, 14.2f, piedra);
            MaterialesBase.Caja("MuroOesteAlmacenSur", naveSur, -10.1f, 4.5f, 42.8f, 1.0f, 9.0f, 14.2f, piedra);

            // Cubierta a dos aguas alta sobre la Nave Sur (cumbrera a 12,4 m).
            Transform faldonS = MaterialesBase.Caja("TejadoSurA", naveSur, 13.5f, 10.6f, 39.4f, 49.0f, 0.35f, 8.2f, hierro, false);
            faldonS.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            Transform faldonN = MaterialesBase.Caja("TejadoSurB", naveSur, 13.5f, 10.6f, 46.2f, 49.0f, 0.35f, 8.2f, hierro, false);
            faldonN.localRotation = Quaternion.Euler(22f, 0f, 0f);
            MaterialesBase.Caja("CumbreraNaveSur", naveSur, 13.5f, 12.35f, 42.8f, 49.2f, 0.45f, 0.55f, hierro, false);

            // Contrafuertes, bajantes de hierro, portones corredizos sobre carril y ventanales altos con polea.
            for (int i = 0; i < 6; i++)
            {
                float bx = -8.6f + i * 8.8f;
                MaterialesBase.Caja("PilastraSur_" + i, naveSur, bx, 4.5f, 35.62f, 0.72f, 9.0f, 0.36f, piedra, false);
                MaterialesBase.Caja("BajanteSur_" + i, naveSur, bx + 0.44f, 4.4f, 35.56f, 0.10f, 8.8f, 0.10f, hierro, false);
            }
            // Portones corredizos con carril y número de muelle (entre signos y detrás de pasillos despejados).
            float[] xsPortonSur = { -4.2f, 13.6f, 22.4f, 33.4f };
            for (int i = 0; i < xsPortonSur.Length; i++)
                InstanciarM2("Almacen_PortonCarril", naveSur, new Vector3(xsPortonSur[i], 0f, 35.62f), 180f, $"PortonNaveSur_{i}", conColision: false);

            // Cinco ventanales altos con parteluces, viga de izado y poleas con gancho a lo largo de toda la fachada.
            float[] xsVentSur = { -4.2f, 4.4f, 13.6f, 22.4f, 32.0f };
            for (int i = 0; i < xsVentSur.Length; i++)
                InstanciarM2("Almacen_VentanaAlta", naveSur, new Vector3(xsVentSur[i], 5.65f, 35.64f), 180f, $"VentanaPoleaSur_{i}", conColision: false);

            // Fachada este del paso entre naves (con portones corredizos y ventanales con polea mirando al oeste).
            MaterialesBase.Caja("MuroEstePaso", geo, 53.0f, 3.8f, 47.0f, 1.0f, 7.6f, 24.0f, piedraClara);
            MaterialesBase.Caja("ZocaloEstePaso", geo, 52.45f, 0.45f, 47.0f, 0.25f, 0.9f, 24.0f, piedra, false);
            InstanciarM2("Almacen_PortonCarril", geo, new Vector3(52.44f, 0f, 40.8f), -90f, "PortonPaso_A", conColision: false);
            InstanciarM2("Almacen_PortonCarril", geo, new Vector3(52.44f, 0f, 52.4f), -90f, "PortonPaso_B", conColision: false);
            InstanciarM2("Almacen_VentanaAlta", geo, new Vector3(52.44f, 5.15f, 46.6f), -90f, "VentanaPaso_A", conColision: false);

            // Callejón frigorífico vestido (tuberías de salmuera con válvulas, portón frío y ventanales altos).
            Transform callejon = MaterialesBase.Contenedor("Fachada Callejón Frigorífico", geo);
            MaterialesBase.Caja("MuroNorteCallejon", callejon, 15.8f, 3.6f, 66.5f, 37.5f, 7.2f, 1.0f, piedraClara);
            MaterialesBase.Caja("ZocaloNorteCallejon", callejon, 15.8f, 0.50f, 65.96f, 37.5f, 1.0f, 0.28f, piedra, false);
            MaterialesBase.Caja("MuroOesteCallejon", callejon, -2.5f, 3.6f, 58.2f, 1.0f, 7.2f, 17.5f, piedra);
            // Tuberías de refrigeración con bridas y volantes de válvula sobre el muro norte del callejón.
            for (int t = 0; t < 2; t++)
            {
                float ty = 3.25f + t * 0.58f;
                MaterialesBase.Caja("TuberiaFrio_" + t, callejon, 14.5f, ty, 65.82f, 31.0f, 0.16f, 0.16f, hierro, false);
                for (int b = 0; b < 7; b++)
                    MaterialesBase.Caja($"BridaFrio_{t}_{b}", callejon, 1.5f + b * 4.5f, ty, 65.80f, 0.14f, 0.28f, 0.26f, laton, false);
            }
            InstanciarM2("Almacen_PortonCarril", callejon, new Vector3(26.2f, 0f, 65.94f), 180f, "PortonCallejonFrio", conColision: false);
            InstanciarM2("Almacen_VentanaAlta", callejon, new Vector3(7.6f, 4.55f, 65.94f), 180f, "VentanaCallejon_A", conColision: false);
            InstanciarM2("Almacen_VentanaAlta", callejon, new Vector3(17.8f, 4.55f, 65.94f), 180f, "VentanaCallejon_B", conColision: false);

            // 4. Gran Nave Alta del Café (tres pórticos modulares de 13,5 m con vanos de 13,5 m centrados en Z = 69,5).
            //    Pilastras en Z = 63,5 y Z = 75,5: el saco de café monumental queda en el CENTRO exacto de la nave (Z = 69,3)
            //    bañado de lleno por la luz de media mañana a través del vano abierto y el lucernario calado.
            Transform naveCafe = MaterialesBase.Contenedor("Nave Alta del Café", geo);
            float[] xsPortico = { 34.5f, 48.0f, 61.5f };
            for (int i = 0; i < xsPortico.Length; i++)
                InstanciarM2("Almacen_PorticoNave", naveCafe, new Vector3(xsPortico[i], 0f, 69.5f), 90f, $"PorticoNaveCafe_{i}");

            // Muro norte vestido de la Nave del Café (portones corredizos, ventanales altos con polea y zócalo).
            MaterialesBase.Caja("MuroNorteCafe", naveCafe, 48.0f, 4.5f, 76.2f, 28.6f, 9.0f, 0.9f, piedraClara);
            MaterialesBase.Caja("ZocaloNorteCafe", naveCafe, 48.0f, 0.55f, 75.65f, 28.6f, 1.1f, 0.30f, piedra, false);
            InstanciarM2("Almacen_PortonCarril", naveCafe, new Vector3(41.2f, 0f, 75.68f), 180f, "PortonNaveCafe_A", conColision: false);
            InstanciarM2("Almacen_PortonCarril", naveCafe, new Vector3(54.8f, 0f, 75.68f), 180f, "PortonNaveCafe_B", conColision: false);
            InstanciarM2("Almacen_VentanaAlta", naveCafe, new Vector3(39.0f, 5.65f, 75.68f), 180f, "VentanaCafe_A", conColision: false);
            InstanciarM2("Almacen_VentanaAlta", naveCafe, new Vector3(48.0f, 5.65f, 75.68f), 180f, "VentanaCafe_B", conColision: false);
            InstanciarM2("Almacen_VentanaAlta", naveCafe, new Vector3(57.0f, 5.65f, 75.68f), 180f, "VentanaCafe_C", conColision: false);

            // Correas longitudinales y cubierta con LUCERNARIO ABIERTO sobre el vano del saco de café
            // para que la luz de media mañana (36°, -38°) caiga en franjas limpias sobre el saco y el polvo del suelo.
            for (int k = 0; k < 4; k++)
            {
                float dz = -4.2f + k * 2.8f;
                float dy = 11.4f - Mathf.Abs(dz) * 0.48f;
                MaterialesBase.Caja("CorreaCafe_" + k, naveCafe, 48.0f, dy, 69.5f + dz, 27.6f, 0.24f, 0.26f, maderaOsc, false);
            }
            Transform cubCafeN = MaterialesBase.Caja("CubiertaCafeNorte", naveCafe, 48.0f, 10.65f, 73.1f, 28.0f, 0.20f, 6.2f, hierro, false);
            cubCafeN.localRotation = Quaternion.Euler(26f, 0f, 0f);
            // Faldón sur dividido en tres tramos: extremos opacos y gran lucernario central acristalado sin sombra.
            Transform cubSurO = MaterialesBase.Caja("CubiertaCafeSurOeste", naveCafe, 37.2f, 10.65f, 65.9f, 6.2f, 0.20f, 6.2f, hierro, false);
            cubSurO.localRotation = Quaternion.Euler(-26f, 0f, 0f);
            Transform cubSurLuc = MaterialesBase.Caja("LucernarioCafeCentro", naveCafe, 47.0f, 10.65f, 65.9f, 13.4f, 0.12f, 6.0f, vidrio, false);
            cubSurLuc.localRotation = Quaternion.Euler(-26f, 0f, 0f);
            cubSurLuc.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Transform cubSurE = MaterialesBase.Caja("CubiertaCafeSurEste", naveCafe, 57.6f, 10.65f, 65.9f, 8.2f, 0.20f, 6.2f, hierro, false);
            cubSurE.localRotation = Quaternion.Euler(-26f, 0f, 0f);
            // Listones de celosía sobre el lucernario que recortan haces claros en el polvo del suelo.
            for (int r = 0; r < 5; r++)
            {
                Transform liston = MaterialesBase.Caja("CabrioLucernario_" + r, naveCafe, 41.2f + r * 2.9f, 10.72f, 65.9f, 0.16f, 0.22f, 6.2f, hierro, false);
                liston.localRotation = Quaternion.Euler(-26f, 0f, 0f);
            }
            MaterialesBase.Caja("LinternonCumbreraCafe", naveCafe, 48.0f, 13.35f, 69.5f, 27.6f, 0.28f, 2.4f, hierro, false);

            // 5. Módulos de muelle de carga en voladizo (entre los signos para nunca tapar encuadres).
            Transform muelles = MaterialesBase.Contenedor("Muelles de carga", geo);
            InstanciarM2("Almacen_MuelleCarga", muelles, new Vector3(17.5f, 0f, 22.8f), 180f, "MuelleCarga_Oeste");
            InstanciarM2("Almacen_MuelleCarga", muelles, new Vector3(45.5f, 0f, 22.8f), 180f, "MuelleCarga_Este");

            // 6. Grúas portuarias en el horizonte (una visible por encima de la Nave Sur al llegar, otra junto a El Pasaje),
            //    barcos en el canal, almacenes vecinos y colinas del cuerpo tendido al fondo.
            Transform horizonte = MaterialesBase.Contenedor("Horizonte portuario", raiz);
            InstanciarM2("Almacen_GruaPuerto", horizonte, new Vector3(18.0f, 0f, 55.0f), -146f, "GruaPortuaria_Llegada", conColision: false);
            InstanciarM2("Almacen_GruaPuerto", horizonte, new Vector3(83.0f, 0f, 83.0f), -128f, "GruaPortuaria_Salida", conColision: false);
            InstanciarM2("Almacen_GruaPuerto", horizonte, new Vector3(64.0f, 0f, 10.5f), 148f, "GruaPortuaria_Canal", conColision: false, proyectarSombra: false);

            FabricaDeModelos.Barco(horizonte, new Vector3(24.0f, -2.85f, 11.0f), 6f);
            FabricaDeModelos.Barco(horizonte, new Vector3(-28.0f, -2.85f, 24.0f), 82f, proyectarSombra: false);
            FabricaDeModelos.Almacen(horizonte, new Vector3(-24.0f, 0f, 52.0f), 90f);
            FabricaDeModelos.Almacen(horizonte, new Vector3(66.0f, 0f, 44.0f), -90f);
            MaterialesBase.Caja("TerrenoLejano", horizonte, 46f, -1.6f, 178f, 480f, 3f, 220f, m.Claro, false);
            FabricaDeModelos.ColinasDeFondo(horizonte, new Vector3(42f, 0f, 286f));

            // 7. Estibas de sacos y cajas, polvo, sal y mesa de cambio de origen (primer término, medio y fondo).
            Transform ambiente = MaterialesBase.Contenedor("Polvo sal y estiba", raiz);
            // Primer término de la llegada (en los flancos visibles del encuadre, fuera del eje de paso).
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(-7.4f, 0f, 23.4f), 26f, "EstibaLlegada_Oeste");
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(7.6f, 0f, 23.2f), -32f, "EstibaLlegada_Este");
            // Estibas junto a las fachadas de las naves y en la nave del café.
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(-8.2f, 0f, 33.8f), 168f, "EstibaMuelle_Oeste");
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(19.0f, 0f, 34.0f), 184f, "EstibaMuelle_Centro");
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(50.6f, 0f, 46.8f), -84f, "EstibaPaso");
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(29.8f, 0f, 64.2f), 174f, "EstibaCallejon");
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(36.4f, 0f, 74.0f), 158f, "EstibaCafe_Oeste");
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(59.0f, 0f, 73.8f), -162f, "EstibaCafe_Este");
            // Primer término de la terraza de salida (en los flancos visibles del encuadre para enmarcar la puerta y El Pasaje sin tapar).
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(68.2f, 0f, 64.4f), 18f, "EstibaSalida_Sur");
            InstanciarM2("Almacen_EstibaSacos", ambiente, new Vector3(68.2f, 0f, 72.8f), -152f, "EstibaSalida_Norte");

            InstanciarM2("Almacen_MonticuloSal", ambiente, new Vector3(15.8f, 0f, 33.8f), 18f, "MonticuloSal_Muelle");
            InstanciarM2("Almacen_MonticuloSal", ambiente, new Vector3(49.2f, 0f, 41.5f), -74f, "MonticuloSal_PasoA");
            InstanciarM2("Almacen_MonticuloSal", ambiente, new Vector3(49.0f, 0f, 54.0f), -110f, "MonticuloSal_PasoB");
            InstanciarM2("Almacen_MonticuloSal", ambiente, new Vector3(26.8f, 0f, 52.0f), 32f, "MonticuloSal_Callejon");
            InstanciarM2("Almacen_MonticuloSal", ambiente, new Vector3(68.2f, 0f, 74.2f), 165f, "MonticuloSal_Terraza");

            // Mesa de cambio de origen (sacos rasgados + pila de etiquetas impresas de tarifa alta) en la Nave del Café.
            Transform mesaFalsif = MaterialesBase.Contenedor("Mesa de cambio de origen", ambiente);
            mesaFalsif.SetPositionAndRotation(new Vector3(57.2f, 0f, 69.2f), Quaternion.Euler(0f, 180f, 0f));
            MaterialesBase.Caja("TableroReensacado", mesaFalsif, 0f, 0.86f, 0f, 2.8f, 0.12f, 1.15f, madera);
            MaterialesBase.Caja("PataReensacadoIzq", mesaFalsif, -1.25f, 0.42f, 0f, 0.14f, 0.84f, 1.0f, maderaOsc, false);
            MaterialesBase.Caja("PataReensacadoDer", mesaFalsif, 1.25f, 0.42f, 0f, 0.14f, 0.84f, 1.0f, maderaOsc, false);
            MaterialesBase.Caja("SacosVaciosA", mesaFalsif, -0.75f, 0.98f, 0.05f, 0.72f, 0.14f, 0.54f, saco, false).localRotation = Quaternion.Euler(0f, 12f, 0f);
            MaterialesBase.Caja("SacosVaciosB", mesaFalsif, -0.68f, 1.09f, -0.04f, 0.62f, 0.10f, 0.46f, saco, false).localRotation = Quaternion.Euler(0f, -18f, 0f);
            MaterialesBase.Caja("PilaEtiquetasFalsas", mesaFalsif, 0.62f, 1.02f, 0.02f, 0.68f, 0.18f, 0.44f, m.ImpresoBlanco, false);
            MaterialesBase.Caja("TapaEtiquetaFalsa", mesaFalsif, 0.62f, 1.12f, 0.02f, 0.68f, 0.03f, 0.44f, m.Impreso, false);
            MaterialesBase.Caja("SelloTarifaAlta", mesaFalsif, 0.62f, 1.145f, 0.02f, 0.36f, 0.02f, 0.16f, m.ImpresoClaro, false);

            // Bolardos, faroles (con luz puntual cálida discreta), sogas y cajas agrupadas en orillas despejadas.
            float[] xsBolardo = { 12.5f, 22.5f, 34.0f, 43.0f, 50.5f };
            for (int i = 0; i < xsBolardo.Length; i++)
                FabricaDeModelos.Bolardo(ambiente, new Vector3(xsBolardo[i], 0f, 22.1f), i * 24f);
            FabricaDeModelos.Bolardo(ambiente, new Vector3(-3.4f, 0f, 17.8f), 20f);
            FabricaDeModelos.Bolardo(ambiente, new Vector3(3.8f, 0f, 17.6f), -18f);
            FabricaDeModelos.Bolardo(ambiente, new Vector3(-9.5f, 0f, 26.0f), -20f);
            FabricaDeModelos.Bolardo(ambiente, new Vector3(68.6f, 0f, 66.0f), 15f);

            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(-2.7f, 0f, 18.2f), 16f, m);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(3.1f, 0f, 18.0f), -24f, m);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(13.8f, 0f, 23.0f), 22f, m);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(41.0f, 0f, 23.2f), -18f, m);
            FabricaDeModelos.RolloDeSoga(ambiente, new Vector3(68.0f, 0f, 66.2f), -30f, m);

            CrearFarolConLuz(ambiente, new Vector3(-9.2f, 0f, 12.2f), 30f, conLuz: true);
            CrearFarolConLuz(ambiente, new Vector3(9.2f, 0f, 12.2f), -30f, conLuz: false);
            CrearFarolConLuz(ambiente, new Vector3(20.5f, 0f, 33.8f), 180f, conLuz: false);
            CrearFarolConLuz(ambiente, new Vector3(40.2f, 0f, 45.0f), 90f, conLuz: true);
            CrearFarolConLuz(ambiente, new Vector3(63.4f, 0f, 60.4f), 0f, conLuz: true);

            FabricaDeModelos.PilaDeHielo(ambiente, new Vector3(2.0f, 0f, 64.2f), 20f, m);
            FabricaDeModelos.Cajas(ambiente, new Vector3(63.2f, 0f, 60.6f), -14f);

            // Habitantes de ambiente en oficios y gestos variados (todos con MontarPersonajes.CrearHabitante).
            Transform habAmb = MaterialesBase.Contenedor("Habitantes del muelle", raiz);
            HabitanteEnEscena hCanal = MontarPersonajes.CrearHabitante(
                habAmb, "Estibador mirando el canal", "amb-canal",
                new Vector3(14.0f, 0f, 23.8f), 152f,
                new Vector3(14.2f, 0f, 23.6f), 135f, m);
            hCanal.transform.localScale = new Vector3(0.96f, 0.94f, 0.96f);

            HabitanteEnEscena hMuelle = MontarPersonajes.CrearHabitante(
                habAmb, "Cargador junto al voladizo", "amb-muelle-este",
                new Vector3(43.8f, 0f, 24.4f), -64f,
                new Vector3(43.6f, 0f, 24.6f), -48f, m);
            hMuelle.transform.localScale = new Vector3(1.04f, 1.02f, 1.04f);

            HabitanteEnEscena hMesa = MontarPersonajes.CrearHabitante(
                habAmb, "Operario junto a la mesa de origen", "amb-mesa-origen",
                new Vector3(57.2f, 0f, 70.6f), -162f,
                new Vector3(56.8f, 0f, 70.8f), -142f, m);
            hMesa.transform.localScale = new Vector3(0.94f, 0.91f, 0.94f);
        }

        static void CrearFarolConLuz(Transform padre, Vector3 pos, float giroY, bool conLuz)
        {
            Transform f = FabricaDeModelos.Farol(padre, pos, giroY);
            if (!conLuz) return;
            var luz = new GameObject("LuzFarol").AddComponent<Light>();
            luz.transform.SetParent(f, false);
            luz.transform.localPosition = new Vector3(0f, 2.85f, 0.35f);
            luz.type = LightType.Point;
            luz.intensity = 2.0f;
            luz.range = 7.5f;
            luz.color = new Color(1.0f, 0.93f, 0.80f, 1f);
            luz.shadows = LightShadows.None;
        }

        static void ConstruirCartelMercanciaYPizarraInspeccion(Transform raiz, MaterialesBase m)
        {
            Material piedra = MaterialM2("piedra") ?? m.Oscuro;
            Material hierro = MaterialM2("hierro") ?? m.Tinta;
            Material madera = MaterialM2("madera") ?? m.Mostrador;
            Material maderaOsc = MaterialM2("madera_oscura") ?? m.Oscuro;

            // 1. Cartel impreso de Le Catalogue: silueta de la figura con CÍRCULO CERRADO en pose de MERCANCÍA
            //    colgado sobre muro de muelle con marco de hierro y tejadillo.
            Transform cartelRaiz = MaterialesBase.Contenedor("Cartel: Figura de círculo cerrado (Mercancía)", raiz);
            cartelRaiz.SetPositionAndRotation(new Vector3(-5.4f, 0f, 21.0f), Quaternion.Euler(0f, -42f, 0f));

            MaterialesBase.Caja("MuroCartel", cartelRaiz, 0f, 1.85f, 0.24f, 3.0f, 3.7f, 0.34f, piedra);
            MaterialesBase.Caja("MarcoCartelIzq", cartelRaiz, -1.55f, 1.85f, 0.20f, 0.16f, 3.85f, 0.42f, hierro, false);
            MaterialesBase.Caja("MarcoCartelDer", cartelRaiz, 1.55f, 1.85f, 0.20f, 0.16f, 3.85f, 0.42f, hierro, false);
            MaterialesBase.Caja("TejadilloCartel", cartelRaiz, 0f, 3.78f, -0.05f, 3.35f, 0.16f, 0.92f, hierro, false);

            Transform cartel = MaterialesBase.Contenedor("CartelImpresoMercancia", cartelRaiz);
            cartel.localPosition = new Vector3(0f, 1.92f, 0.03f);
            MaterialesBase.Lamina(MaterialesBase.Caja("BordeCartel", cartel, 0f, 0f, 0f, 2.02f, 2.74f, 0.04f, m.Impreso, false), "cartel_marchandise", haciaAtras: true);

            // 2. Cómo la nombran los habitantes («la que inspecciona»): caballete con hoja pintada en grisalla
            //    y un habitante de inventario de perfil inclinado sobre su atril anotando el dibujo.
            Transform pizarraRaiz = MaterialesBase.Contenedor("Dibujo de habitantes: La que inspecciona", raiz);
            pizarraRaiz.SetPositionAndRotation(new Vector3(5.4f, 0f, 21.0f), Quaternion.Euler(0f, 42f, 0f));

            MaterialesBase.Caja("PostePizarraIzq", pizarraRaiz, -1.05f, 1.35f, 0.10f, 0.12f, 2.70f, 0.12f, maderaOsc);
            MaterialesBase.Caja("PostePizarraDer", pizarraRaiz, 1.05f, 1.35f, 0.10f, 0.12f, 2.70f, 0.12f, maderaOsc);
            MaterialesBase.Caja("TableroPizarra", pizarraRaiz, 0f, 1.75f, 0.06f, 2.25f, 1.75f, 0.09f, madera);
            MaterialesBase.Caja("PapelDibujo", pizarraRaiz, 0f, 1.75f, -0.005f, 1.92f, 1.44f, 0.03f, m.Papel, false);

            Transform dibujo = MaterialesBase.Contenedor("TintaInspeccion", pizarraRaiz);
            dibujo.localPosition = new Vector3(0f, 1.75f, -0.035f);
            MaterialesBase.Caja("TrazoCuerpoFig", dibujo, -0.36f, -0.14f, 0f, 0.24f, 0.62f, 0.02f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, -10f);
            for (int i = 0; i < 11; i++)
            {
                float ang = (i * 22f + 55f) * Mathf.Deg2Rad;
                float cx = -0.30f + Mathf.Cos(ang) * 0.16f;
                float cy = 0.34f + Mathf.Sin(ang) * 0.16f;
                MaterialesBase.Caja("AroAbiertoDibujo_" + i, dibujo, cx, cy, 0f, 0.08f, 0.042f, 0.018f, m.Tinta, false)
                    .localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
            }
            MaterialesBase.Caja("TrazoBrazoLupa", dibujo, -0.02f, 0.04f, 0f, 0.44f, 0.055f, 0.018f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, -12f);
            for (int i = 0; i < 10; i++)
            {
                float ang = i * 36f * Mathf.Deg2Rad;
                MaterialesBase.Caja("AroLupa_" + i, dibujo, 0.26f + Mathf.Cos(ang) * 0.13f, -0.02f + Mathf.Sin(ang) * 0.13f, 0f,
                    0.075f, 0.038f, 0.018f, m.Tinta, false).localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
            }
            MaterialesBase.Caja("CajaDibujoSup", dibujo, 0.44f, -0.22f, 0f, 0.42f, 0.045f, 0.018f, m.Oscuro, false);
            MaterialesBase.Caja("CajaDibujoInf", dibujo, 0.44f, -0.52f, 0f, 0.42f, 0.045f, 0.018f, m.Oscuro, false);
            MaterialesBase.Caja("CajaDibujoIzq", dibujo, 0.24f, -0.37f, 0f, 0.045f, 0.32f, 0.018f, m.Oscuro, false);
            MaterialesBase.Caja("CajaDibujoDer", dibujo, 0.64f, -0.37f, 0f, 0.045f, 0.32f, 0.018f, m.Oscuro, false);
            for (int k = 0; k < 3; k++)
                MaterialesBase.Caja("RayaConteo_" + k, dibujo, -0.76f + k * 0.09f, -0.44f, 0f, 0.032f, 0.22f, 0.015f, m.Oscuro, false);

            // Habitante de inventario de perfil hacia la pizarra, apoyado sobre el atril (no mirando rígido de frente).
            HabitanteEnEscena hInv = MontarPersonajes.CrearHabitante(
                pizarraRaiz, "Habitante de inventario", "habitante-inventario",
                new Vector3(1.58f, 0f, -0.52f), -98f,
                new Vector3(1.38f, 0f, -0.44f), -120f, m);
            hInv.transform.localScale = new Vector3(0.95f, 0.92f, 0.95f);
            MaterialesBase.Caja("AtrilInventario", pizarraRaiz, 1.32f, 0.55f, -0.82f, 0.65f, 1.10f, 0.52f, maderaOsc, false);
        }

        static void ConstruirRegresoMercado(Transform raiz, MaterialesBase m)
        {
            Material hierro = MaterialM2("hierro") ?? m.Tinta;
            Material piedra = MaterialM2("piedra") ?? m.Oscuro;

            Transform regreso = MaterialesBase.Contenedor("Regreso: Hacia el Mercado", raiz);
            regreso.SetPositionAndRotation(new Vector3(0f, 0f, 10.6f), Quaternion.Euler(0f, 180f, 0f));

            MaterialesBase.Caja("PilarRegresoIzq", regreso, -3.4f, 2.7f, 0f, 0.46f, 5.4f, 0.46f, piedra);
            MaterialesBase.Caja("PilarRegresoDer", regreso, 3.4f, 2.7f, 0f, 0.46f, 5.4f, 0.46f, piedra);
            MaterialesBase.Caja("DintelRegreso", regreso, 0f, 5.4f, 0f, 7.6f, 0.68f, 0.52f, hierro);

            var sal = regreso.gameObject.AddComponent<SalidaDeMundo>();
            sal.Preparar(IdMundo, null, null, null, null, System.Array.Empty<MedallonDeSalida>(), 0f);
            sal.ConfigurarDestino("Mercado", enDireccionLocal: true, distLocal: 1.4f, anchoLocal: 3.6f, abiertaSiempre: true);
        }

        static void ConstruirSalidaPasaje(Transform raiz, MaterialesBase m)
        {
            Material hierro = MaterialM2("hierro") ?? m.Tinta;
            Material piedra = MaterialM2("piedra") ?? m.Oscuro;
            Material saco = MaterialM2("saco_acento") ?? m.Mostrador;

            Transform salida = MaterialesBase.Contenedor("Salida: Hacia El Pasaje", raiz);
            salida.SetPositionAndRotation(PosicionSalidaPasaje, Quaternion.Euler(0f, 90f, 0f));

            // Pilares de piedra con basas y dintel de hierro forjado (local +Z apunta hacia +X mundo, dirección a El Pasaje).
            MaterialesBase.Caja("PilarSalidaIzq", salida, -3.6f, 3.0f, 0f, 0.58f, 6.0f, 0.58f, piedra);
            MaterialesBase.Caja("BasaSalidaIzq", salida, -3.6f, 0.35f, 0f, 0.82f, 0.70f, 0.82f, piedra, false);
            MaterialesBase.Caja("PilarSalidaDer", salida, 3.6f, 3.0f, 0f, 0.58f, 6.0f, 0.58f, piedra);
            MaterialesBase.Caja("BasaSalidaDer", salida, 3.6f, 0.35f, 0f, 0.82f, 0.70f, 0.82f, piedra, false);
            MaterialesBase.Caja("DintelSalida", salida, 0f, 5.9f, 0f, 8.2f, 0.88f, 0.62f, hierro);
            MaterialesBase.Caja("BiselMedallon_umbral", salida, -1.05f, 5.90f, -0.32f, 1.12f, 0.78f, 0.06f, hierro, false);
            MaterialesBase.Caja("BiselMedallon", salida, 1.05f, 5.90f, -0.32f, 1.12f, 0.78f, 0.06f, hierro, false);

            Transform hojaIzq = MaterialesBase.Contenedor("HojaIzquierda", salida);
            hojaIzq.localPosition = new Vector3(-3.25f, 0f, 0f);
            ConstruirHojaRejaM2(hojaIzq, 1f, hierro);

            Transform hojaDer = MaterialesBase.Contenedor("HojaDerecha", salida);
            hojaDer.localPosition = new Vector3(3.25f, 0f, 0f);
            ConstruirHojaRejaM2(hojaDer, -1f, hierro);

            var bloqueoGo = new GameObject("BloqueoSalida");
            bloqueoGo.layer = OclusionCamara.CapaIgnorarRayos;
            bloqueoGo.transform.SetParent(salida, false);
            bloqueoGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var bloqueoCol = bloqueoGo.AddComponent<BoxCollider>();
            bloqueoCol.size = new Vector3(6.8f, 4.4f, 0.45f);

            // Cinta impresa de Le Catalogue cruzando la reja mientras falte el umbral o el saco de café.
            Transform cinta = MaterialesBase.Contenedor("CintaImpresaSalida", salida);
            MaterialesBase.Lamina(MaterialesBase.Caja("BandaCierre", cinta, 0f, 1.90f, -0.22f, 6.4f, 0.48f, 0.05f, m.Impreso, false), "cinta", haciaAtras: true);

            // Dos medallones en el dintel: umbral («umbral-huellas») a la izquierda y signo clave («clave-saco-cafe») a la derecha.
            GameObject medUmbralImp = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_umbral-huellas", salida, -1.05f, 5.90f, -0.37f, 0.92f, 0.62f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            Transform medUmbralPint = MaterialesBase.Contenedor("MedallonPintado_umbral-huellas", salida);
            medUmbralPint.localPosition = new Vector3(-1.05f, 5.90f, -0.37f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonBaseHuellas", medUmbralPint, Vector3.zero, new Vector3(0.86f, 0.62f, 0.16f), m.Papel, false);
            MaterialesBase.Caja("MedallonHuellaA", medUmbralPint, -0.16f, -0.06f, -0.09f, 0.16f, 0.24f, 0.04f, m.Tinta, false);
            MaterialesBase.Caja("MedallonHuellaB", medUmbralPint, 0.16f, 0.08f, -0.09f, 0.16f, 0.24f, 0.04f, m.Tinta, false);
            medUmbralPint.gameObject.SetActive(false);

            GameObject medImp = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_cafe", salida, 1.05f, 5.90f, -0.37f, 0.92f, 0.62f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            Transform medPint = MaterialesBase.Contenedor("MedallonPintado_cafe", salida);
            medPint.localPosition = new Vector3(1.05f, 5.90f, -0.37f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonSaco", medPint, Vector3.zero, new Vector3(0.84f, 0.66f, 0.18f), saco, false);
            MaterialesBase.Caja("MedallonAtadura", medPint, 0f, 0.26f, -0.05f, 0.34f, 0.08f, 0.10f, m.Papel, false);
            medPint.gameObject.SetActive(false);

            var medallones = new[]
            {
                new MedallonDeSalida { idSigno = "umbral-huellas", impreso = medUmbralImp, pintado = medUmbralPint.gameObject },
                new MedallonDeSalida { idSigno = "clave-saco-cafe", impreso = medImp, pintado = medPint.gameObject },
            };

            // Silueta de vidrio y hierro de El Pasaje inmediatamente al otro lado de la puerta (+Z local = +X mundo):
            // galería abovedada de 3 vanos con arcos de hierro, escaparates acristalados, marquesinas y faroles colgantes.
            InstanciarM2("Almacen_PasajeSilueta", salida, new Vector3(0f, 0f, 2.2f), 0f, "Silueta de El Pasaje", conColision: false);

            var compSalida = salida.gameObject.AddComponent<SalidaDeMundo>();
            compSalida.Preparar(IdMundo, hojaIzq, hojaDer, bloqueoCol, cinta.gameObject, medallones, 0f);
            compSalida.ConfigurarDestino("Pasaje", enDireccionLocal: true, distLocal: 1.4f, anchoLocal: 4.0f, abiertaSiempre: false);
        }

        static void ConstruirHojaRejaM2(Transform pivote, float direccion, Material hierro)
        {
            const float ancho = 3.15f;
            MaterialesBase.Caja("BarraSup", pivote, direccion * ancho * 0.5f, 3.7f, 0f, ancho, 0.14f, 0.12f, hierro, false);
            MaterialesBase.Caja("BarraMed", pivote, direccion * ancho * 0.5f, 1.95f, 0f, ancho, 0.12f, 0.12f, hierro, false);
            MaterialesBase.Caja("BarraInf", pivote, direccion * ancho * 0.5f, 0.25f, 0f, ancho, 0.14f, 0.12f, hierro, false);
            for (int i = 0; i <= 5; i++)
                MaterialesBase.Caja("Barrote_" + i, pivote, direccion * (0.22f + i * 0.55f), 2.0f, 0f, 0.08f, 3.6f, 0.08f, hierro, false);
        }
    }
}
