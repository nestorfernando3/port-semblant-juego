using PortSemblant.Datos;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Constructor del Mundo 4: Ciudad Alta (Disputar · Atardecer · Acrílico denso).
    /// Genera sus activos <see cref="DatosDeSigno"/> y <see cref="DatosDeMundo"/> en <c>Datos/Mundo4/</c>,
    /// importa y empaqueta sus modelos de Blender en <c>Modelos/Mundo4/</c>, pinta sus placas legibles
    /// por código y construye la escena aditiva <c>CiudadAlta.unity</c> (sin luz direccional propia ni
    /// componente <see cref="Grisalla"/>: la hora del atardecer entra por <see cref="DatosDeMundo.luz"/>).
    /// </summary>
    public sealed partial class ConstruirMundo4 : IConstructorDeMundo
    {
        public const string IdMundo4 = "mundo-4";
        public const string EscenaCiudadAlta = "CiudadAlta";
        public const string CarpetaDatos = "Assets/PortSemblant/Datos/Mundo4/";
        public const string CarpetaModelos = "Assets/PortSemblant/Modelos/Mundo4/";
        public const string CarpetaPrefabs = CarpetaModelos + "Prefabs/";
        public const string CarpetaMateriales = CarpetaModelos + "Materiales/";

        public static readonly Vector3 PosicionEntradaMundo4 = new(0f, 0.05f, 20f);

        // Elevaciones modulares de las terrazas de Ciudad Alta (cada tramo de escalinata salva 1,50 m exactos).
        public const float YLlegada = 0.0f;
        public const float YTerrazaBanco = 1.5f;
        public const float YTerrazaGrua = 4.5f;
        public const float YPlazaAlta = 7.5f;
        public const float YCumbre = 10.5f;

        public int Orden => 4;
        public string NombreEscena => EscenaCiudadAlta;

        public DatosDeMundo Construir(MaterialesBase m)
        {
            PrepararModelosYMaterialesMundo4(m);
            ConstruirPersonajesMundo4.Ejecutar();
            var datos = ConstruirDatos();

            Scene escena = MaterialesBase.NuevaEscena();
            Transform raiz = new GameObject("Ciudad Alta").transform;

            // Terrazas escalonadas, fachadas con balcones y toldos, escalinatas limpias y límites seguros.
            ConstruirTerrazasYEscalinatas(raiz, m);
            ConstruirArquitecturaUrbana(raiz, m);

            // 1. Umbral: la placa pequeña que nadie mira y el banco que todos llaman de otra manera.
            ConstruirUmbralBanco(raiz, datos.umbral, m);

            // 2. Desarrollo: la grúa con número de inventario y quienes trabajaron en ella.
            ConstruirDesarrolloGrua(raiz, datos.grua, m);

            // 3. Cartel de la figura de círculo cerrado en pose de estatua + gesto y dibujo «la que manda».
            ConstruirCartelEstatuaYLaQueManda(raiz, m);

            // 4. Biblioteca de Hierro, quiosco de música, plaza en terrazas y signo clave (el nombre de la ciudad).
            ConstruirBibliotecaYPlaza(raiz, m);
            ConstruirClaveNombreCiudad(raiz, datos.clave, m);

            // 5. Relectura opcional: el sello de una caja traída de los almacenes (mundo 2).
            ConstruirRelecturaCaja(raiz, datos.relectura, m);

            // 6. El Giro: la oficina vacía de Le Catalogue (máquina que imprime sola, sillas con polvo, pisadas, molde del prólogo).
            ConstruirOficinaVaciaGiro(raiz, m);

            // 7. El Balcón sobre la ciudad tendida (todo el juego con manchas por mundo) y salida hacia el Barrio Viejo.
            ConstruirBalconYCiudadTendida(raiz, m);
            ConstruirSalidaBarrioViejo(raiz, m);

            // 8. Encuadres compuestos a lo largo de la ascensión, la oficina y las vistas amplias.
            ConstruirEncuadres(raiz);

            // 9. Sustituye los volúmenes provisionales de los diecisiete habitantes por sus figuras articuladas.
            ConstruirPersonajesMundo4.MontarMundo4();

            MaterialesBase.GuardarEscena(escena, NombreEscena);
            return datos.mundo;
        }

        static void ConstruirTerrazasYEscalinatas(Transform raiz, MaterialesBase m)
        {
            Transform arq = MaterialesBase.Contenedor("Terrazas y escalinatas", raiz);
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;

            // Terraza 0 · Llegada (y = 0,0 m; x en [-10, +10], z en [16, 30]).
            MaterialesBase.Caja("SueloLlegada", arq, 0f, YLlegada - 1.5f, 23f, 20f, 3f, 14f, m.Papel);
            MaterialesBase.Caja("MureteLlegadaOeste", arq, -9.8f, 0.55f, 23f, 0.45f, 1.1f, 14f, piedra);
            MaterialesBase.Caja("MureteLlegadaEste", arq, 9.8f, 0.55f, 23f, 0.45f, 1.1f, 14f, piedra);
            MaterialesBase.Limite("LimiteLlegadaSur", arq, 0f, 16.4f, 20.4f, 0.4f);
            MaterialesBase.Limite("LimiteLlegadaOeste", arq, -9.6f, 23f, 0.4f, 14f);
            MaterialesBase.Limite("LimiteLlegadaEste", arq, 9.6f, 23f, 0.4f, 14f);
            MaterialesBase.Limite("LimiteLlegadaNorteIzq", arq, -6.5f, 29.8f, 7.0f, 0.4f);
            MaterialesBase.Limite("LimiteLlegadaNorteDer", arq, 6.5f, 29.8f, 7.0f, 0.4f);
            // Pilastras de primer término en la entrada de Ciudad Alta + faroles altos.
            MaterialesBase.Caja("PilastraLlegadaOeste", arq, -5.8f, 0.85f, 17.6f, 0.72f, 1.70f, 0.72f, piedra, false);
            MaterialesBase.Caja("PilastraLlegadaEste", arq, 5.8f, 0.85f, 17.6f, 0.72f, 1.70f, 0.72f, piedra, false);
            FabricaDeModelos.Farol(arq, new Vector3(-5.8f, YLlegada, 18.8f), 32f, conColision: false);
            FabricaDeModelos.Farol(arq, new Vector3(5.8f, YLlegada, 18.8f), -32f, conColision: false);
            FabricaDeModelos.Farol(arq, new Vector3(-4.2f, YLlegada, 29.2f), 20f);
            FabricaDeModelos.Farol(arq, new Vector3(4.2f, YLlegada, 29.2f), -20f);

            // Escalinata 1 (sube de y = 0,0 a y = 1,5 en z = 30,0..34,8).
            ColocarTramoEscalinata(arq, "Escalinata_1", new Vector3(0f, YLlegada, 32.4f), m);

            // Terraza 1 · Terraza del Banco / Umbral (y = 1,5 m; x en [-10, +18], z en [34,8, 52,0]).
            MaterialesBase.Caja("SueloTerrazaBanco", arq, 4f, YTerrazaBanco - 1.5f, 43.4f, 28f, 3f, 17.2f, m.Papel);
            MaterialesBase.Caja("MuroContencionBanco", arq, 4f, 0.75f, 34.7f, 28f, 1.5f, 0.35f, piedra, false);
            MaterialesBase.Caja("MureteBancoEste", arq, 17.8f, YTerrazaBanco + 0.55f, 43.4f, 0.45f, 1.1f, 17.2f, piedra);
            MaterialesBase.Caja("MureteBancoOeste", arq, -9.8f, YTerrazaBanco + 0.55f, 43.4f, 0.45f, 1.1f, 17.2f, piedra);
            LimiteElevado(arq, "LimiteBancoOeste", -9.6f, YTerrazaBanco, 43.4f, 0.4f, 17.4f);
            LimiteElevado(arq, "LimiteBancoEste", 17.5f, YTerrazaBanco, 43.4f, 0.4f, 17.4f);
            LimiteElevado(arq, "LimiteBancoSurIzq", -6.5f, YTerrazaBanco, 35.0f, 7.0f, 0.4f);
            LimiteElevado(arq, "LimiteBancoSurDer", 10.5f, YTerrazaBanco, 35.0f, 15.0f, 0.4f);
            LimiteElevado(arq, "LimiteBancoNorteIzq", -8.5f, YTerrazaBanco, 51.8f, 3.0f, 0.4f);
            LimiteElevado(arq, "LimiteBancoNorteDer", 8.5f, YTerrazaBanco, 51.8f, 19.0f, 0.4f);
            FabricaDeModelos.Farol(arq, new Vector3(14.5f, YTerrazaBanco, 36.4f), -135f);
            FabricaDeModelos.Farol(arq, new Vector3(-7.8f, YTerrazaBanco, 50.8f), 35f);

            // Escalinata 2 (dos tramos en x = -4,0: z = 52,0..56,8 y z = 60,4..65,2 con descansillo en y = 3,0).
            ColocarTramoEscalinata(arq, "Escalinata_2A", new Vector3(-4.0f, YTerrazaBanco, 54.4f), m);
            MaterialesBase.Caja("Descansillo_2", arq, -4.0f, 3.0f - 1.5f, 58.6f, 8.6f, 3f, 3.8f, piedraClara);
            LimiteElevado(arq, "LimiteDesc2Oeste", -7.2f, 3.0f, 58.6f, 0.4f, 4.0f);
            LimiteElevado(arq, "LimiteDesc2Este", -0.8f, 3.0f, 58.6f, 0.4f, 4.0f);
            ColocarTramoEscalinata(arq, "Escalinata_2B", new Vector3(-4.0f, 3.0f, 62.8f), m);

            // Terraza 2 · Terraza de la Grúa y Cartel Estatua (y = 4,5 m; x en [-20, +14], z en [65,2, 84,0]).
            MaterialesBase.Caja("SueloTerrazaGrua", arq, -3.0f, YTerrazaGrua - 1.5f, 74.6f, 34f, 3f, 18.8f, m.Papel);
            MaterialesBase.Caja("MuroContencionGrua", arq, -3.0f, 3.0f, 65.1f, 34f, 3.0f, 0.35f, piedra, false);
            MaterialesBase.Caja("MureteGruaEste", arq, 13.8f, YTerrazaGrua + 1.35f, 74.6f, 0.45f, 2.7f, 18.8f, piedraClara);
            MaterialesBase.Caja("CornisaGruaEste", arq, 13.8f, YTerrazaGrua + 2.76f, 74.6f, 0.56f, 0.14f, 19.0f, hierro, false);
            InstanciarPrefabMundo4("Balcon_Barandilla", arq, new Vector3(-19.6f, YTerrazaGrua, 69.0f), 90f, "BarandillaCantilA");
            InstanciarPrefabMundo4("Balcon_Barandilla", arq, new Vector3(-19.6f, YTerrazaGrua, 80.2f), 90f, "BarandillaCantilB");
            LimiteElevado(arq, "LimiteGruaOeste", -19.2f, YTerrazaGrua, 74.6f, 0.4f, 19.0f);
            LimiteElevado(arq, "LimiteGruaEste", 13.4f, YTerrazaGrua, 74.6f, 0.4f, 19.0f);
            LimiteElevado(arq, "LimiteGruaSurIzq", -13.5f, YTerrazaGrua, 65.4f, 13.0f, 0.4f);
            LimiteElevado(arq, "LimiteGruaSurDer", 6.5f, YTerrazaGrua, 65.4f, 15.0f, 0.4f);
            LimiteElevado(arq, "LimiteGruaNorteIzq", -10.5f, YTerrazaGrua, 83.8f, 19.0f, 0.4f);
            LimiteElevado(arq, "LimiteGruaNorteDer", 9.5f, YTerrazaGrua, 83.8f, 9.0f, 0.4f);

            // Escalinata 3 (dos tramos en x = 2,0: z = 84,0..88,8 y z = 92,4..97,2 con descansillo en y = 6,0).
            ColocarTramoEscalinata(arq, "Escalinata_3A", new Vector3(2.0f, YTerrazaGrua, 86.4f), m);
            MaterialesBase.Caja("Descansillo_3", arq, 2.0f, 6.0f - 1.5f, 90.6f, 8.6f, 3f, 3.8f, piedraClara);
            LimiteElevado(arq, "LimiteDesc3Oeste", -1.2f, 6.0f, 90.6f, 0.4f, 4.0f);
            LimiteElevado(arq, "LimiteDesc3Este", 5.2f, 6.0f, 90.6f, 0.4f, 4.0f);
            ColocarTramoEscalinata(arq, "Escalinata_3B", new Vector3(2.0f, 6.0f, 94.8f), m);

            // Terraza 3 · Plaza en Terrazas, Biblioteca de Hierro, Quiosco, Signo Clave y Relectura (y = 7,5 m).
            MaterialesBase.Caja("SueloPlazaAlta", arq, 4.0f, YPlazaAlta - 1.5f, 110.6f, 60f, 3f, 26.8f, m.Papel);
            MaterialesBase.Caja("MuroContencionPlaza", arq, 4.0f, 6.0f, 97.1f, 60f, 3.0f, 0.35f, piedra, false);
            MaterialesBase.Caja("GradaPlazaA", arq, 9.5f, YPlazaAlta + 0.14f, 102.2f, 9.4f, 0.28f, 1.35f, piedraClara, false);
            MaterialesBase.Caja("GradaPlazaB", arq, 9.5f, YPlazaAlta + 0.28f, 100.8f, 9.4f, 0.56f, 1.15f, piedra, false);
            InstanciarPrefabMundo4("Balcon_Barandilla", arq, new Vector3(33.4f, YPlazaAlta, 104.0f), 90f, "BarandillaEsteA");
            InstanciarPrefabMundo4("Balcon_Barandilla", arq, new Vector3(33.4f, YPlazaAlta, 110.2f), 90f, "BarandillaEsteB");
            InstanciarPrefabMundo4("Balcon_Barandilla", arq, new Vector3(33.4f, YPlazaAlta, 116.4f), 90f, "BarandillaEsteC");
            LimiteElevado(arq, "LimitePlazaOeste", -24.5f, YPlazaAlta, 110.6f, 0.4f, 27.0f);
            LimiteElevado(arq, "LimitePlazaEste", 33.0f, YPlazaAlta, 110.6f, 0.4f, 27.0f);
            LimiteElevado(arq, "LimitePlazaSurIzq", -13.5f, YPlazaAlta, 97.4f, 25.0f, 0.4f);
            LimiteElevado(arq, "LimitePlazaSurDer", 19.5f, YPlazaAlta, 97.4f, 29.0f, 0.4f);
            LimiteElevado(arq, "LimitePlazaNorteIzq", -9.5f, YPlazaAlta, 123.8f, 33.0f, 0.4f);
            LimiteElevado(arq, "LimitePlazaNorteDer", 23.5f, YPlazaAlta, 123.8f, 21.0f, 0.4f);

            // Escalinata 4 · Subida ceremonial hacia la Oficina vacía de Le Catalogue (x = 10,0; z = 124,0..137,2; y = 7,5..10,5).
            ColocarTramoEscalinata(arq, "Escalinata_4A", new Vector3(10.0f, YPlazaAlta, 126.4f), m);
            MaterialesBase.Caja("Descansillo_4", arq, 10.0f, 9.0f - 1.5f, 130.6f, 8.6f, 3f, 3.8f, piedraClara);
            LimiteElevado(arq, "LimiteDesc4Oeste", 6.8f, 9.0f, 130.6f, 0.4f, 4.0f);
            LimiteElevado(arq, "LimiteDesc4Este", 13.2f, 9.0f, 130.6f, 0.4f, 4.0f);
            ColocarTramoEscalinata(arq, "Escalinata_4B", new Vector3(10.0f, 9.0f, 134.8f), m);

            // Terraza 4 · Cumbre: Oficina vacía de Le Catalogue y Balcón sobre la ciudad tendida (y = 10,5 m).
            MaterialesBase.Caja("SueloCumbre", arq, 22.0f, YCumbre - 1.5f, 146.6f, 60f, 3f, 18.8f, m.Papel);
            MaterialesBase.Caja("MuroContencionCumbre", arq, 22.0f, 9.0f, 137.1f, 60f, 3.0f, 0.35f, piedra, false);
            LimiteElevado(arq, "LimiteCumbreOeste", -6.5f, YCumbre, 146.6f, 0.4f, 19.0f);
            LimiteElevado(arq, "LimiteCumbreNorte", 22.0f, YCumbre, 155.1f, 60.0f, 0.4f);
            LimiteElevado(arq, "LimiteCumbreSurIzq", -0.5f, YCumbre, 137.4f, 15.0f, 0.4f);
            LimiteElevado(arq, "LimiteCumbreSurDer", 32.5f, YCumbre, 137.4f, 39.0f, 0.4f);
            MaterialesBase.Caja("MuroFlancoSalidaSur", arq, 41.0f, YCumbre + 0.65f, 140.15f, 0.45f, 1.3f, 5.8f, piedra);
            MaterialesBase.Caja("MuroFlancoSalidaNorte", arq, 41.0f, YCumbre + 0.65f, 152.75f, 0.45f, 1.3f, 5.6f, piedra);
            LimiteElevado(arq, "LimiteFlancoSalidaSur", 41.0f, YCumbre, 140.15f, 0.55f, 5.9f);
            LimiteElevado(arq, "LimiteFlancoSalidaNorte", 41.0f, YCumbre, 152.75f, 0.55f, 5.7f);
            LimiteElevado(arq, "LimiteSalidaNorte", 46.0f, YCumbre, 151.6f, 11.0f, 0.4f);
            LimiteElevado(arq, "LimiteSalidaSur", 46.0f, YCumbre, 141.4f, 11.0f, 0.4f);
            LimiteElevado(arq, "LimiteSalidaFondo", 51.2f, YCumbre, 146.5f, 0.4f, 11.0f);
        }

        static void ConstruirArquitecturaUrbana(Transform raiz, MaterialesBase m)
        {
            // Casas en terrazas con fachadas, balcones de hierro, postigos y toldos a lo largo de la subida y la plaza.
            // Todas colocadas detrás de los muretes exteriores para vestir la ciudad sin obstruir nunca la cámara.
            Transform ciudad = MaterialesBase.Contenedor("Fachadas y Balcones de Ciudad Alta", raiz);

            // 1. Llegada y Escalinata 1: calle en pendiente entre fachadas con toldos y balcones en primer término y plano medio.
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(-11.8f, YLlegada, 22.8f), 90f, "FachadaLlegadaOeste", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(11.8f, YLlegada, 22.8f), -90f, "FachadaLlegadaEste", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(-12.2f, YTerrazaBanco, 39.2f), 90f, "FachadaTerraza1OesteA", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(-12.2f, YTerrazaBanco, 47.4f), 90f, "FachadaTerraza1OesteB", conColision: false);

            // Detrás del Umbral del Banco (x = 16,8) para que el muro del banco se integre en una calle viva con balcones arriba.
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(16.8f, YTerrazaBanco, 43.5f), -90f, "FachadaDetrasUmbral", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(16.8f, YTerrazaBanco, 35.6f), -90f, "FachadaTerraza1EsteSur", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(16.8f, YTerrazaBanco, 51.4f), -90f, "FachadaTerraza1EsteNorte", conColision: false);

            // 2. Escalinata 2 y Terraza 2 (flanco este tras el Cartel de la Estatua y flanco oeste del descansillo).
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(-11.4f, 3.0f, 58.6f), 90f, "FachadaEscalinata2Oeste", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(4.6f, 3.0f, 58.6f), -90f, "FachadaEscalinata2Este", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(16.2f, YTerrazaGrua, 70.5f), -90f, "FachadaTerraza2EsteSur", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(16.2f, YTerrazaGrua, 78.6f), -90f, "FachadaTerraza2EsteNorte", conColision: false);

            // 3. Escalinata 3 y corona urbana de la Plaza Alta (encuadra el telón detrás del signo clave y el quiosco).
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(-6.2f, 6.0f, 90.6f), 90f, "FachadaEscalinata3Oeste", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(10.8f, 6.0f, 90.6f), -90f, "FachadaEscalinata3Este", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(-11.2f, YPlazaAlta, 126.2f), 180f, "FachadaPlazaNorteOeste", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(20.8f, YPlazaAlta, 126.2f), 180f, "FachadaPlazaNorteEste", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", ciudad, new Vector3(28.6f, YPlazaAlta, 126.2f), 180f, "FachadaPlazaEsquinaEste", conColision: false);
        }

        static void ColocarTramoEscalinata(Transform padre, string nombre, Vector3 centroBase, MaterialesBase m)
        {
            Transform tramo = MaterialesBase.Contenedor(nombre, padre);
            tramo.localPosition = centroBase;

            InstanciarPrefabMundo4("Escalinata_Tramo", tramo, Vector3.zero, 0f, nombre + "_Malla", conColision: false);

            // Rampa inclinada continua (pendiente 17,35°, nombre con «Piedra» para los pasos sobre piedra).
            var rampa = new GameObject(nombre + "_RampaPiedra");
            rampa.layer = OclusionCamara.CapaIgnorarRayos;
            rampa.transform.SetParent(tramo, false);
            rampa.transform.localPosition = new Vector3(0f, 0.635f, 0f);
            rampa.transform.localRotation = Quaternion.Euler(-17.354f, 0f, 0f);
            var col = rampa.AddComponent<BoxCollider>();
            col.size = new Vector3(6.0f, 0.24f, 5.20f);

            LimiteElevado(tramo, nombre + "_BordeOeste", -3.12f, 0.75f, 0f, 0.3f, 5.1f);
            LimiteElevado(tramo, nombre + "_BordeEste", 3.12f, 0.75f, 0f, 0.3f, 5.1f);
        }

        static void LimiteElevado(Transform padre, string nombre, float x, float yBase, float z, float ancho, float fondo)
        {
            var go = new GameObject(nombre);
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(padre, false);
            go.transform.localPosition = new Vector3(x, yBase + 1.8f, z);
            go.AddComponent<BoxCollider>().size = new Vector3(ancho, 4.2f, fondo);
        }

        static void ConstruirEncuadres(Transform raiz)
        {
            Transform encuadres = MaterialesBase.Contenedor("Encuadres", raiz);

            // 1. Vista amplia al llegar: pilastras, fachadas con balcones y toldos en primer término,
            //    escalinata ascendente y quiosco en término medio, y cúpula de la Biblioteca con zepelines al fondo.
            MaterialesBase.CrearEncuadre("Encuadre: Llegada a Ciudad Alta", encuadres,
                new Vector3(0f, YLlegada + 3.2f, 23.0f), new Vector3(22f, 9f, 16.0f),
                new Vector3(0f, YLlegada, 20.0f),
                new Vector3(3.4f, YLlegada + 2.75f, 11.4f),
                new Vector3(-1.2f, YLlegada + 4.8f, 64.0f),
                50f, new Vector2(18f, 10f), 1);

            // 2. Terraza del banco (umbral).
            MaterialesBase.CrearEncuadre("Encuadre: Terraza del banco", encuadres,
                new Vector3(4.0f, YTerrazaBanco + 3.4f, 43.0f), new Vector3(30f, 9f, 20.5f),
                new Vector3(2.0f, YTerrazaBanco, 43.0f),
                new Vector3(-5.8f, YTerrazaBanco + 3.8f, 34.2f),
                new Vector3(7.0f, YTerrazaBanco + 1.6f, 44.0f),
                46f, new Vector2(16f, 9f), 2);

            // 3. Escalinata hacia la terraza de la grúa.
            MaterialesBase.CrearEncuadre("Encuadre: Escalinata a la grúa", encuadres,
                new Vector3(-4.0f, 3.0f + 3.4f, 58.6f), new Vector3(14f, 10f, 16.5f),
                new Vector3(-4.0f, 3.0f, 58.6f),
                new Vector3(3.4f, 3.0f + 3.6f, 49.4f),
                new Vector3(-5.5f, 3.0f + 2.4f, 69.0f),
                46f, new Vector2(16f, 9f), 3);

            // 4. Terraza de la grúa (mitad oeste) y cartel de la figura estatua (mitad este).
            MaterialesBase.CrearEncuadre("Encuadre: Terraza de la grúa", encuadres,
                new Vector3(-9.0f, YTerrazaGrua + 3.5f, 74.6f), new Vector3(24f, 9.5f, 20.5f),
                new Vector3(-7.0f, YTerrazaGrua, 74.6f),
                new Vector3(1.8f, YTerrazaGrua + 4.1f, 62.6f),
                new Vector3(-8.0f, YTerrazaGrua + 2.4f, 75.5f),
                48f, new Vector2(18f, 10f), 4);

            MaterialesBase.CrearEncuadre("Encuadre: Cartel de la estatua", encuadres,
                new Vector3(8.5f, YTerrazaGrua + 3.5f, 74.6f), new Vector3(13f, 9.5f, 20.5f),
                new Vector3(7.0f, YTerrazaGrua, 73.0f),
                new Vector3(2.8f, YTerrazaGrua + 2.8f, 66.2f),
                new Vector3(12.2f, YTerrazaGrua + 2.1f, 73.6f),
                46f, new Vector2(16f, 9f), 5);

            // 5. Subida a la Plaza Alta.
            MaterialesBase.CrearEncuadre("Encuadre: Subida a la plaza alta", encuadres,
                new Vector3(2.0f, 6.0f + 3.4f, 90.6f), new Vector3(14f, 10f, 16.5f),
                new Vector3(2.0f, 6.0f, 90.6f),
                new Vector3(8.6f, 6.0f + 3.6f, 82.0f),
                new Vector3(-1.5f, 6.0f + 3.4f, 107.0f),
                46f, new Vector2(16f, 9f), 6);

            // 6. Plaza en terrazas, Biblioteca de Hierro, quiosco de música y estela del nombre.
            MaterialesBase.CrearEncuadre("Encuadre: Plaza y Biblioteca de Hierro", encuadres,
                new Vector3(-2.0f, YPlazaAlta + 3.8f, 110.5f), new Vector3(38f, 10f, 28.5f),
                new Vector3(0.0f, YPlazaAlta, 110.0f),
                new Vector3(10.8f, YPlazaAlta + 4.6f, 98.4f),
                new Vector3(-4.8f, YPlazaAlta + 3.2f, 114.0f),
                48f, new Vector2(18f, 10f), 7);

            // 7. Mirador de carga este (relectura de la caja).
            MaterialesBase.CrearEncuadre("Encuadre: Mirador de relectura", encuadres,
                new Vector3(25.0f, YPlazaAlta + 3.6f, 108.5f), new Vector3(20f, 9.5f, 24.0f),
                new Vector3(22.0f, YPlazaAlta, 108.5f),
                new Vector3(13.2f, YPlazaAlta + 3.8f, 101.2f),
                new Vector3(26.0f, YPlazaAlta + 1.8f, 109.2f),
                46f, new Vector2(16f, 9f), 8);

            // 8. Escalinata ceremonial hacia la Oficina vacía de Le Catalogue.
            MaterialesBase.CrearEncuadre("Encuadre: Subida a la oficina", encuadres,
                new Vector3(10.0f, 9.0f + 3.4f, 130.6f), new Vector3(14f, 10f, 16.5f),
                new Vector3(10.0f, 9.0f, 130.6f),
                new Vector3(16.6f, 9.0f + 3.6f, 122.0f),
                new Vector3(7.5f, 9.0f + 2.8f, 145.0f),
                46f, new Vector2(16f, 9f), 9);

            // 9. El Giro: interior despejado de la Oficina vacía (prensa automática, molde, pisadas, catálogo y cuadro).
            MaterialesBase.CrearEncuadre("Encuadre: Oficina vacía de Le Catalogue", encuadres,
                new Vector3(4.5f, YCumbre + 3.2f, 146.5f), new Vector3(20f, 9f, 19.0f),
                new Vector3(4.5f, YCumbre, 145.5f),
                new Vector3(4.6f, YCumbre + 3.0f, 138.8f),
                new Vector3(4.6f, YCumbre + 1.25f, 149.4f),
                48f, new Vector2(14f, 8f), 10);

            // 10. Vista amplia final: El Balcón sobre la ciudad tendida (acotado hasta x = 35,0 para ceder al paso de salida).
            MaterialesBase.CrearEncuadre("Encuadre: Balcón sobre la ciudad tendida", encuadres,
                new Vector3(24.5f, YCumbre + 3.5f, 147.0f), new Vector3(21f, 9.5f, 19.5f),
                new Vector3(25.0f, YCumbre, 149.0f),
                new Vector3(22.0f, YCumbre + 4.3f, 138.8f),
                new Vector3(26.5f, YCumbre - 5.2f, 218.0f),
                50f, new Vector2(20f, 10f), 11);

            // 11. Paso y salida hacia el Barrio Viejo: prioridad 2 para cortar limpio al acercarse al arco (x >= 34,5),
            //     con primer término de pilastras y faroles, término medio del arco abierto y fondo de fachadas del Barrio Viejo.
            var goSalidaEnc = new GameObject("Encuadre: Paso a Barrio Viejo");
            goSalidaEnc.transform.SetParent(encuadres, false);
            goSalidaEnc.AddComponent<Encuadre>().Preparar(
                new Vector3(43.0f, YCumbre + 3.2f, 146.5f), new Vector3(17f, 9f, 17.0f),
                new Vector3(41.0f, YCumbre, 146.5f),
                new Vector3(31.8f, YCumbre + 3.1f, 143.6f),
                new Vector3(47.5f, YCumbre + 2.0f, 146.6f),
                46f, new Vector2(16f, 9f), 12, prioridadVolumen: 2);
        }
    }
}
