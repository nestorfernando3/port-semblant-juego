using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo4
    {
        // Paletas de respaldo de los cinco mundos para la vista panorámica del Balcón sobre la ciudad tendida.
        static readonly Color[] PaletaMiniMundo1 =
        {
            new(0.87f, 0.25f, 0.17f), new(0.95f, 0.68f, 0.20f), new(0.05f, 0.50f, 0.54f), new(0.90f, 0.72f, 0.50f),
        };
        static readonly Color[] PaletaMiniMundo2 =
        {
            new(0.76f, 0.28f, 0.16f), new(0.22f, 0.50f, 0.58f), new(0.92f, 0.66f, 0.20f), new(0.88f, 0.80f, 0.68f),
        };
        static readonly Color[] PaletaMiniMundo3 =
        {
            new(0.84f, 0.16f, 0.34f), new(0.18f, 0.58f, 0.72f), new(0.96f, 0.72f, 0.18f), new(0.92f, 0.86f, 0.76f),
        };
        static readonly Color[] PaletaMiniMundo5 =
        {
            new(0.90f, 0.54f, 0.14f), new(0.18f, 0.34f, 0.72f), new(0.84f, 0.20f, 0.24f), new(0.90f, 0.82f, 0.66f),
        };

        // ---- CARTEL DE LA FIGURA DE CÍRCULO CERRADO (POSE: ESTATUA) Y GESTO/DIBUJO «LA QUE MANDA» ----

        static void ConstruirCartelEstatuaYLaQueManda(Transform raiz, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;

            // Colocado en el flanco este de la Terraza de la Grúa, mirando hacia -X (quien sube por la escalinata).
            Transform grupo = MaterialesBase.Contenedor("Cartel: Figura estatua", raiz);
            grupo.SetPositionAndRotation(new Vector3(11.6f, YTerrazaGrua, 75.5f), Quaternion.Euler(0f, -90f, 0f));

            // Pedestal monumental de piedra con marco de hierro fundido.
            MaterialesBase.Caja("PedestalCartelBase", grupo, 0f, 0.35f, 0f, 2.80f, 0.70f, 1.15f, piedra);
            MaterialesBase.Caja("MuroSoporteCartel", grupo, 0f, 2.40f, -0.18f, 2.55f, 3.60f, 0.32f, piedraClara);
            MaterialesBase.Caja("MarcoCartelIzq", grupo, -1.32f, 2.40f, -0.14f, 0.16f, 3.76f, 0.42f, hierro, false);
            MaterialesBase.Caja("MarcoCartelDer", grupo, 1.32f, 2.40f, -0.14f, 0.16f, 3.76f, 0.42f, hierro, false);
            MaterialesBase.Caja("CornisaCartel", grupo, 0f, 4.28f, -0.02f, 2.95f, 0.20f, 0.78f, hierro, false);

            // Cartel impreso legible de Le Catalogue: figura rígida en pose de estatua con círculo CERRADO.
            Transform cartel = MaterialesBase.Contenedor("CartelImpresoEstatua", grupo);
            cartel.localPosition = new Vector3(0f, 2.42f, 0.04f);
            PlacaImpresaLegible(cartel, "M4_Imp_CartelEstatua", 2.04f, 2.92f, hierro);

            // Dibujo callejero trazado a tinta directamente sobre la piedra del murete vecino (sin cajas ni texto).
            Transform dibujo = MaterialesBase.Contenedor("Dibujo: La que manda", raiz);
            dibujo.SetPositionAndRotation(new Vector3(13.52f, YTerrazaGrua + 1.50f, 70.6f), Quaternion.Euler(0f, -90f, 0f));
            QuadroPintado(dibujo, "TrazoCallejeroLaQueManda", new Vector3(0f, 0f, 0.03f), Quaternion.Euler(0f, 180f, 0f),
                2.25f, 1.70f, "M4_Pint_LaQueManda");

            // Dos habitantes en ángulos y profundidades distintas comentando el cartel y el dibujo callejero.
            CrearHabitanteConEscala(
                raiz, "Habitante: Gesto la que manda A", "ambiente-manda-a",
                new Vector3(10.8f, YTerrazaGrua, 72.1f), 42f,
                new Vector3(10.6f, YTerrazaGrua, 71.8f), 28f,
                new Vector3(0.95f, 0.95f, 0.95f), m);
            CrearHabitanteConEscala(
                raiz, "Habitante: Gesto la que manda B", "ambiente-manda-b",
                new Vector3(11.6f, YTerrazaGrua, 68.9f), 118f,
                new Vector3(11.4f, YTerrazaGrua, 69.2f), 96f,
                new Vector3(1.04f, 1.06f, 1.04f), m);
        }

        // ---- BIBLIOTECA DE HIERRO, QUIOSCO DE MÚSICA Y AMBIENTACIÓN DE LA PLAZA ----

        static void ConstruirBibliotecaYPlaza(Transform raiz, MaterialesBase m)
        {
            Transform plaza = MaterialesBase.Contenedor("Biblioteca de Hierro y Plaza", raiz);

            // Biblioteca de Hierro al oeste de la Plaza Alta, abriendo su pórtico y ventanales hacia el este (+X).
            InstanciarPrefabMundo4("Biblioteca_Hierro", plaza, new Vector3(-17.8f, YPlazaAlta, 110.5f), 90f, "Biblioteca de Hierro");

            // Quiosco octogonal de música en el corazón oriental de la Plaza en Terrazas.
            InstanciarPrefabMundo4("Quiosco_Musica", plaza, new Vector3(13.8f, YPlazaAlta, 115.2f), -22f, "Quiosco de Música");

            // Dos atriles de lectura frente al pórtico y bancos de descanso en el perímetro de la plaza.
            InstanciarPrefabMundo4("Atril_Biblioteca", plaza, new Vector3(-10.4f, YPlazaAlta, 106.5f), 78f, "AtrilPorticoSur");
            InstanciarPrefabMundo4("Atril_Biblioteca", plaza, new Vector3(-10.4f, YPlazaAlta, 114.5f), 102f, "AtrilPorticoNorte");
            InstanciarPrefabMundo4("Banco_Terraza", plaza, new Vector3(9.5f, YPlazaAlta, 102.2f), 0f, "BancoPlazaSur");

            // Dos habitantes conversando junto al pórtico de la biblioteca y el quiosco (profundidades y perfiles reales).
            CrearHabitanteConEscala(
                plaza, "Lector del pórtico", "ambiente-lector-bib",
                new Vector3(-9.4f, YPlazaAlta, 107.6f), -68f,
                new Vector3(-9.4f, YPlazaAlta, 107.6f), -52f,
                new Vector3(0.96f, 0.98f, 0.96f), m);
            CrearHabitanteConEscala(
                plaza, "Vecino del quiosco", "ambiente-vecino-quiosco",
                new Vector3(11.4f, YPlazaAlta, 111.2f), 34f,
                new Vector3(11.4f, YPlazaAlta, 111.2f), 18f,
                new Vector3(1.03f, 1.04f, 1.03f), m);

            // Faroles altos enmarcando la plaza sin interponerse en el encuadre del signo clave.
            FabricaDeModelos.Farol(plaza, new Vector3(-8.8f, YPlazaAlta, 99.0f), 45f);
            FabricaDeModelos.Farol(plaza, new Vector3(16.2f, YPlazaAlta, 99.0f), -45f);
            FabricaDeModelos.Farol(plaza, new Vector3(-8.8f, YPlazaAlta, 121.8f), 135f);
            FabricaDeModelos.Farol(plaza, new Vector3(18.6f, YPlazaAlta, 121.8f), -135f);

            // Carga portuaria junto al mirador este de relectura.
            FabricaDeModelos.Cajas(plaza, new Vector3(30.6f, YPlazaAlta, 116.8f), -18f);
            FabricaDeModelos.RolloDeSoga(plaza, new Vector3(29.2f, YPlazaAlta, 114.6f), 25f, m);
        }

        // ---- EL GIRO: OFICINA VACÍA DE LE CATALOGUE ----

        static void ConstruirOficinaVaciaGiro(Transform raiz, MaterialesBase m)
        {
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;

            Transform oficina = MaterialesBase.Contenedor("Oficina vacía de Le Catalogue", raiz);
            oficina.localPosition = new Vector3(4.5f, YCumbre, 148.5f);

            // Pabellón de hierro y vidrio abierto al sur y al este, con archivadores, urnas selladas y sillas vacías con polvo.
            InstanciarPrefabMundo4("Oficina_Pabellon", oficina, new Vector3(-0.5f, 0f, 0f), 0f, "PabellonOficina");

            // Escritorio principal vacío con silla girada cubierta de polvo, lámpara, catálogo abierto y caballete.
            InstanciarPrefabMundo4("Escritorio_Catalogo", oficina, new Vector3(0.85f, 0f, 0.85f), 0f, "EscritorioCatalogo");

            // 1. PÁGINAS IMPRESAS DEL CATÁLOGO ABIERTO: muestra ESA MISMA OFICINA VACÍA (el giro) y el primer cuadro.
            Transform paginas = MaterialesBase.Contenedor("CatalogoAbiertoOficina", oficina);
            paginas.localPosition = new Vector3(0.85f, 1.11f, 0.83f);
            QuadroConMaterial(paginas, "DoblePaginaCatalogo", Vector3.zero, Quaternion.Euler(74f, 0f, 0f),
                1.24f, 0.72f, ObtenerMaterialTexturaMundo4("M4_Imp_CatalogoAbierto"));

            // 2. CABALLETE DE VENTA: EL PRIMER CUADRO QUE ENCUADRÓ EL JUGADOR, IMPRESO Y A LA VENTA (480 F).
            Transform cuadro = MaterialesBase.Contenedor("PrimerCuadroEnVenta", oficina);
            cuadro.localPosition = new Vector3(3.23f, 1.54f, 0.75f);
            cuadro.localRotation = Quaternion.Euler(10f, 0f, 0f);
            MaterialesBase.Caja("SoporteCuadroVenta", cuadro, 0f, 0f, 0.025f, 1.58f, 1.14f, 0.04f, hierro, false);
            Transform lienzoCuadro = QuadroConMaterial(cuadro, "LienzoCuadroVenta", new Vector3(0f, 0f, -0.005f), Quaternion.identity,
                1.54f, 1.10f, ObtenerMaterialTexturaMundo4("M4_Imp_PrimerCuadro"));
            var visorCuadro = cuadro.gameObject.AddComponent<CuadroDelJugadorEnVenta>();
            visorCuadro.Preparar(lienzoCuadro.GetComponent<Renderer>(), new Vector3(0f, 0.086f, -0.009f), new Vector2(1.344f, 0.756f));

            // 3. MÁQUINA QUE IMPRIME SOLA + EL MOLDE DEL CARTEL DEL PRÓLOGO (evidencia física de que nadie trabaja aquí).
            Transform prensa = MaterialesBase.Contenedor("PrensaAutomaticaCatalogo", oficina);
            prensa.localPosition = new Vector3(-3.35f, 0f, 0.65f);
            prensa.localRotation = Quaternion.Euler(0f, 22f, 0f);
            InstanciarPrefabMundo4("Prensa_Catalogo", prensa, Vector3.zero, 0f, "PrensaMalla");

            // Rodillos giratorios y volante animados de forma autónoma por PrensaCatalogoAnimada.
            Transform rodSup = MaterialesBase.Pieza(PrimitiveType.Cylinder, "RodilloImpresionSup", prensa,
                new Vector3(0f, 1.24f, 0.02f), new Vector3(0.30f, 0.70f, 0.30f), hierro, false);
            rodSup.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Transform rodInf = MaterialesBase.Pieza(PrimitiveType.Cylinder, "RodilloImpresionInf", prensa,
                new Vector3(0f, 0.92f, 0.02f), new Vector3(0.28f, 0.70f, 0.28f), m.Oscuro, false);
            rodInf.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Transform volante = MaterialesBase.Pieza(PrimitiveType.Cylinder, "VolanteMotorizado", prensa,
                new Vector3(0.92f, 1.08f, 0.04f), new Vector3(0.54f, 0.06f, 0.54f), hierro, false);
            volante.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Tres placas «Port-Semblant» recién salidas deslizando solas por la rampa hacia la bandeja.
            var placasEnRampa = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                Transform pl = MaterialesBase.Contenedor("PlacaImpresaSola_" + i, prensa);
                pl.localRotation = Quaternion.Euler(68f, 0f, 0f);
                QuadroConMaterial(pl, "CaraPlacaPrensa_" + i, Vector3.zero, Quaternion.identity,
                    0.52f, 0.24f, ObtenerMaterialTexturaMundo4("M4_Imp_PortSemblant"));
                placasEnRampa[i] = pl;
            }
            var animPrensa = prensa.gameObject.AddComponent<PrensaCatalogoAnimada>();
            animPrensa.Preparar(rodSup, rodInf, volante, placasEnRampa,
                new Vector3(0f, 1.04f, -0.34f), new Vector3(0f, 0.66f, -1.24f));

            // El molde grabado del cartel del prólogo descansando inclinado en la mesa lateral de la prensa.
            Transform molde = MaterialesBase.Contenedor("MoldeCartelPrologo", prensa);
            molde.localPosition = new Vector3(1.62f, 1.16f, -0.21f);
            molde.localRotation = Quaternion.Euler(26f, 0f, 0f);
            QuadroConMaterial(molde, "PlanchaMoldePrologo", new Vector3(0f, 0f, -0.046f), Quaternion.identity,
                0.86f, 0.78f, ObtenerMaterialTexturaMundo4("M4_Imp_MoldePrologo"));

            // 4. PILA DE PLACAS SIN COLOCAR JUNTO A LAS URNAS SELLADAS.
            Transform pila = MaterialesBase.Contenedor("PilaDePlacasSinColocar", oficina);
            pila.localPosition = new Vector3(-2.15f, 0f, -2.45f);
            MaterialesBase.Caja("CajonPlacas", pila, 0f, 0.32f, 0f, 1.40f, 0.64f, 0.96f, m.Mostrador);
            for (int i = 0; i < 4; i++)
            {
                Transform pl = MaterialesBase.Contenedor("PlacaSinInstalar_" + i, pila);
                pl.localPosition = new Vector3(-0.32f + i * 0.22f, 0.84f, 0.04f - (i % 2) * 0.05f);
                pl.localRotation = Quaternion.Euler(10f, 180f + (12f - i * 5f), 0f);
                PlacaImpresaLegible(pl, "M4_Imp_PortSemblant", 0.72f, 0.32f, hierro);
            }

            // 5. POLVO EN EL SUELO Y UN ÚNICO CAMINO DE PISADAS entrando del sur, rodeando la prensa y saliendo al balcón.
            Transform rastro = MaterialesBase.Contenedor("CaminoDePisadasOficina", oficina);
            MaterialesBase.Caja("MantoPolvoSuelo", rastro, 0.0f, 0.008f, 0.10f, 10.2f, 0.012f, 6.6f, matPolvoOficina, false);

            Vector2[] puntosCamino =
            {
                new(0.2f, -3.2f), new(0.1f, -2.5f), new(-0.2f, -1.8f), new(-0.5f, -1.2f),
                new(-0.2f, -0.6f), new(0.4f, -0.4f), new(1.1f, -0.5f), new(1.9f, -0.7f),
                new(2.7f, -0.9f), new(3.5f, -0.8f), new(4.3f, -0.6f), new(5.1f, -0.4f),
                new(5.9f, -0.2f), new(6.7f, 0.0f),
            };
            for (int i = 0; i < puntosCamino.Length; i++)
            {
                Vector2 p = puntosCamino[i];
                Vector2 dir = i < puntosCamino.Length - 1 ? (puntosCamino[i + 1] - p) : (p - puntosCamino[i - 1]);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                Vector2 perp = new Vector2(-dir.y, dir.x).normalized;
                float lado = (i % 2 == 0) ? -0.15f : 0.15f;
                Vector2 posP = p + perp * lado;
                Transform huella = MaterialesBase.Caja("PisadaPolvo_" + i, rastro,
                    posP.x, 0.017f, posP.y, 0.14f, 0.01f, 0.28f, m.Oscuro, false);
                huella.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        // ---- EL BALCÓN SOBRE LA CIUDAD TENDIDA (TODO EL JUEGO CON INSTANCIAS Y MANCHAS POR MUNDO) ----

        static void ConstruirBalconYCiudadTendida(Transform raiz, MaterialesBase m)
        {
            Transform balcon = MaterialesBase.Contenedor("Balcón sobre la ciudad tendida", raiz);

            // Cuatro tramos de barandilla forjada a lo largo del mirador norte (z = 155,6, y = 10,5).
            for (int i = 0; i < 4; i++)
                InstanciarPrefabMundo4("Balcon_Barandilla", balcon, new Vector3(16.0f + i * 6.0f, YCumbre, 155.55f), 0f, "BarandillaBalcon_" + i);

            FabricaDeModelos.Farol(balcon, new Vector3(12.6f, YCumbre, 154.6f), 160f);
            FabricaDeModelos.Farol(balcon, new Vector3(38.4f, YCumbre, 154.6f), -160f);
            InstanciarPrefabMundo4("Banco_Terraza", balcon, new Vector3(24.5f, YCumbre, 141.0f), 0f, "BancoBalcon");

            // Mar lejano y el cuerpo tendido de la ciudad (visible por primera vez desde esta altura).
            Transform vista = MaterialesBase.Contenedor("Ciudad: Cuerpo tendido", raiz);
            vista.localPosition = new Vector3(26f, -18.8f, 242f);

            MaterialesBase.Caja("MarHorizonte", vista, 0f, 0.2f, 18f, 640f, 1.2f, 420f, m.Mar, colision: false);
            InstanciarPrefabMundo4("Ciudad_Cuerpo_Tendido", vista, Vector3.zero, 0f,
                "PeninsulaCuerpoTendido", conColision: false, proyectarSombra: false);

            // Hitos reconocibles de los cinco mundos asentados sobre el cuerpo tendido:
            // Mundo 1 (Muelle + Nave del Mercado en la cintura/brazo), Mundo 2 (Almacenes en la cadera),
            // Mundo 3 (Galería del Pasaje en la ladera), Mundo 4 (Cúpula de la Biblioteca en el hombro) y Mundo 5 (Barrio Viejo en la cabeza).
            float yM1 = AlturaCuerpoTendido(4f, -6f);
            InstanciarPrefabMundo4("Mini_Mercado_Muelle", vista, new Vector3(4f, yM1 - 1.2f, -6f), 14f,
                "HitoMini_Mundo1_MercadoMuelle", conColision: false, proyectarSombra: false);

            float yM2 = AlturaCuerpoTendido(-34f, -6f);
            InstanciarPrefabMundo4("Mini_Almacenes_Puerto", vista, new Vector3(-34f, yM2 - 1.4f, -6f), 12f,
                "HitoMini_Mundo2_Almacenes", conColision: false, proyectarSombra: false);

            float yM3 = AlturaCuerpoTendido(18f, 14f);
            InstanciarPrefabMundo4("Mini_Galeria_Pasaje", vista, new Vector3(18f, yM3 - 1.5f, 14f), -18f,
                "HitoMini_Mundo3_GaleriaPasaje", conColision: false, proyectarSombra: false);

            float yM5 = AlturaCuerpoTendido(84f, 36f);
            InstanciarPrefabMundo4("Mini_Barrio_Viejo", vista, new Vector3(84f, yM5 - 1.6f, 36f), -22f,
                "HitoMini_Mundo5_BarrioViejo", conColision: false, proyectarSombra: false);

            // Una instancia real de referencia de Mini_Casa_Ciudad en la ladera + ~360 casas instanciadas en GPU por VistaCiudadTendida.
            float yRef = AlturaCuerpoTendido(28f, 8f);
            InstanciarPrefabMundo4("Mini_Casa_Ciudad", vista, new Vector3(28f, yRef - 0.6f, 8f), 12f,
                "CasaMiniReferencia", conColision: false, proyectarSombra: false);

            // Cinco zonas de color secas controladas en vivo por VistaCiudadTendida según gestor.EstaSignoRehechoEnPartida.
            Transform zonasVista = MaterialesBase.Contenedor("ZonasDeColorCiudadTendida", vista);
            var distritos = new[]
            {
                CrearDistritoVista(zonasVista, "mundo-1", new[] { "seco", "vivo", "frito", "hielo" },
                    new Vector3(0f, yM1 + 2f, -14f), 26f, TecnicaDeColor.Acuarela, PaletaMiniMundo1),
                CrearDistritoVista(zonasVista, "mundo-2", new[] { "clave-saco-cafe" },
                    new Vector3(-36f, yM2 + 2f, -4f), 28f, TecnicaDeColor.AcuarelaConTintaCorrida, PaletaMiniMundo2),
                CrearDistritoVista(zonasVista, "mundo-3", new[] { "postal-vendedora" },
                    new Vector3(18f, yM3 + 2f, 14f), 20f, TecnicaDeColor.Acrilico, PaletaMiniMundo3),
                CrearDistritoVista(zonasVista, "mundo-4", new[] { "nombre-ciudad" },
                    new Vector3(38f, AlturaCuerpoTendido(38f, 22f) + 2f, 22f), 24f, TecnicaDeColor.AcrilicoDenso, PaletaBiblioteca),
                CrearDistritoVista(zonasVista, "mundo-5", new[] { "casa-postal" },
                    new Vector3(84f, yM5 + 2f, 36f), 28f, TecnicaDeColor.Oleo, PaletaMiniMundo5),
            };

            // Cientos de casas miniatura dispuestas siguiendo las colinas y calles de los cinco barrios.
            GenerarCasasEnColinas(out Vector4[] posCasas, out Vector3[] escCasas);
            Mesh mallaCasa = ObtenerMallaPrefabMundo4("Mini_Casa_Ciudad");
            var vistaComp = vista.gameObject.AddComponent<VistaCiudadTendida>();
            vistaComp.Preparar(
                mallaCasa,
                new[] { matMiniCasaMuro, matMiniCasaTecho, matMiniCasaPiedra },
                posCasas, escCasas, distritos);

            // Dos zepelines de Le Catalogue sobre el cielo de atardecer: llevan PortSemblant/Impreso para no teñirse nunca.
            Transform cielo = MaterialesBase.Contenedor("ZepelinesAtardecer", raiz);
            CrearZepelinImpreso(cielo, new Vector3(-14f, 33f, 228f), -16f, "ZepelinAtardecer_0", m);
            CrearZepelinImpreso(cielo, new Vector3(92f, 58f, 345f), 18f, "ZepelinAtardecer_1", m);
        }

        /// <summary>
        /// Instancia el modelo <c>Zepelin_Ciudad</c> con los materiales impresos de Le Catalogue
        /// (silueta negra, barquilla magenta), sin colisión ni sombra. Compartido con el Muelle.
        /// </summary>
        public static Transform CrearZepelinImpreso(
            Transform padre, Vector3 posLocal, float giroY, string nombre, MaterialesBase m, float inclinacionZ = 0f)
        {
            Transform zepelin = InstanciarPrefabMundo4(
                "Zepelin_Ciudad", padre, posLocal, giroY, nombre, conColision: false, proyectarSombra: false);
            if (Mathf.Abs(inclinacionZ) > 0.001f)
                zepelin.localRotation = Quaternion.Euler(0f, giroY, inclinacionZ);
            AplicarMaterialesCatalogoAZepelin(zepelin, m);
            return zepelin;
        }

        static void AplicarMaterialesCatalogoAZepelin(Transform zepelin, MaterialesBase m)
        {
            if (!zepelin) return;
            foreach (Renderer r in zepelin.GetComponentsInChildren<Renderer>(true))
            {
                Material[] originales = r.sharedMaterials;
                var impresos = new Material[originales.Length];
                for (int i = 0; i < originales.Length; i++)
                {
                    string nombre = originales[i] ? originales[i].name : string.Empty;
                    // Silueta negra y barquilla magenta: se reconoce como impreso sin robarle la vista a la ciudad.
                    impresos[i] = nombre.IndexOf("Madera", StringComparison.OrdinalIgnoreCase) >= 0
                        ? m.Impreso : m.ImpresoNegro;
                }
                r.sharedMaterials = impresos;
            }
        }

        static DistritoCiudadTendida CrearDistritoVista(
            Transform padre, string idMundo, string[] signosClave,
            Vector3 posLocal, float alcance, TecnicaDeColor tecnica, Color[] paletaDefecto)
        {
            ZonaDeColor z = MaterialesBase.Zona(padre, "Vista " + idMundo, posLocal, alcance, null, Array.Empty<Renderer>(), paletaDefecto);
            z.Tecnica = tecnica;
            z.ConfigurarTiempos(0.01f, 0f);
            return new DistritoCiudadTendida
            {
                idMundo = idMundo,
                signosClave = signosClave,
                zona = z,
                tecnica = tecnica,
                paletaPorDefecto = paletaDefecto,
            };
        }

        static void GenerarCasasEnColinas(out Vector4[] posiciones, out Vector3[] escalas)
        {
            var listaPos = new List<Vector4>(380);
            var listaEsc = new List<Vector3>(380);
            var azar = new System.Random(404);

            // Bandas densas de casas a lo largo de piernas, cadera, ladera del Pasaje, hombro (Ciudad Alta),
            // cabeza (Barrio Viejo) y el brazo costero, respetando las plazas de los hitos principales.
            for (float gx = -94f; gx <= 104f; gx += 5.4f)
            {
                for (float gz = -56f; gz <= 56f; gz += 5.0f)
                {
                    float x = gx + (float)(azar.NextDouble() - 0.5) * 2.6f;
                    float z = gz + (float)(azar.NextDouble() - 0.5) * 2.4f;
                    float y = AlturaCuerpoTendido(x, z);
                    if (y < 2.6f) continue;

                    // Despeja los huellas exactas de los grandes hitos para que sus siluetas respiren limpias.
                    if (Vector2.Distance(new(x, z), new(4f, -6f)) < 11.5f) continue;
                    if (Vector2.Distance(new(x, z), new(-34f, -6f)) < 12.5f) continue;
                    if (Vector2.Distance(new(x, z), new(18f, 14f)) < 9.5f) continue;
                    if (Vector2.Distance(new(x, z), new(38f, 22f)) < 7.2f) continue;
                    if (Vector2.Distance(new(x, z), new(84f, 36f)) < 10.5f) continue;

                    // Densidad mayor en colinas habitadas y laderas.
                    if (azar.NextDouble() > 0.72) continue;

                    float yaw = Mathf.Atan2(z * 0.25f, x * 0.25f + 40f) * Mathf.Rad2Deg + (float)(azar.NextDouble() - 0.5) * 34f;
                    float sx = 0.78f + (float)azar.NextDouble() * 0.62f;
                    float sy = 0.75f + (float)azar.NextDouble() * 0.75f;
                    float sz = 0.78f + (float)azar.NextDouble() * 0.58f;

                    listaPos.Add(new Vector4(x, y - 0.75f, z, yaw));
                    listaEsc.Add(new Vector3(sx, sy, sz));
                }
            }

            posiciones = listaPos.ToArray();
            escalas = listaEsc.ToArray();
        }

        // Réplica exacta de altura_cuerpo_tendido() en Tools/blender/mundo4/ciudad_tendida.py.
        static float AlturaCuerpoTendido(float x, float z)
        {
            static float Gauss(float px, float pz, float cx, float cz, float rx, float ry)
            {
                float dx = (px - cx) / rx, dy = (pz - cz) / ry;
                return Mathf.Exp(-(dx * dx + dy * dy));
            }
            static (float d, float t) DistSeg(float px, float pz, float ax, float az, float bx, float bz)
            {
                float vx = bx - ax, vz = bz - az;
                float l2 = vx * vx + vz * vz;
                if (l2 < 1e-6f) return (Mathf.Sqrt((px - ax) * (px - ax) + (pz - az) * (pz - az)), 0f);
                float t = Mathf.Clamp01(((px - ax) * vx + (pz - az) * vz) / l2);
                float qx = ax + vx * t, qz = az + vz * t;
                return (Mathf.Sqrt((px - qx) * (px - qx) + (pz - qz) * (pz - qz)), t);
            }

            float h = 0f;
            h += 13.5f * Gauss(x, z, -84f, -16f, 30f, 15f);
            h += 21.5f * Gauss(x, z, -52f, -7f, 29f, 18f);
            h += 27.5f * Gauss(x, z, -22f, 5f, 25f, 21f);
            h += 16.0f * Gauss(x, z, 8f, 14f, 20f, 15f);
            h -= 6.0f * Gauss(x, z, 4f, -8f, 18f, 14f);
            h += 36.5f * Gauss(x, z, 38f, 22f, 30f, 23f);
            h += 15.5f * Gauss(x, z, 54f, 14f, 18f, 16f);
            h += 12.0f * Gauss(x, z, 72f, 32f, 14f, 12f);
            h += 25.0f * Gauss(x, z, 90f, 40f, 18f, 15f);

            var tramos = new (float ax, float az, float bx, float bz, float hm, float rad)[]
            {
                (32f, 15f, 20f, -14f, 15.5f, 11.0f),
                (20f, -14f, 2f, -40f, 12.2f, 8.8f),
                (2f, -40f, -22f, -56f, 9.4f, 6.8f),
                (-22f, -56f, -40f, -64f, 6.8f, 4.6f),
            };
            float hBrazo = 0f;
            for (int i = 0; i < tramos.Length; i++)
            {
                var tr = tramos[i];
                var (d, t) = DistSeg(x, z, tr.ax, tr.az, tr.bx, tr.bz);
                float hs = tr.hm * Mathf.Exp(-Mathf.Pow(d / tr.rad, 2.1f)) * (1f - 0.12f * t);
                if (hs > hBrazo) hBrazo = hs;
            }
            h = Mathf.Max(h, hBrazo);

            float ond = (Mathf.Sin(x * 0.052f + z * 0.040f) * 0.55f + Mathf.Cos(x * 0.030f - z * 0.062f) * 0.45f) * 1.0f;
            if (h > 2.2f) h += ond * Mathf.Min(1f, (h - 2.2f) / 9.0f);
            return h <= 0.4f ? 0f : Mathf.Max(0f, h - 0.4f);
        }

        // ---- SALIDA HACIA BARRIO VIEJO (MUNDO 5) ----

        static void ConstruirSalidaBarrioViejo(Transform raiz, MaterialesBase m)
        {
            Material piedra = FabricaDeModelos.MaterialModelo("Modelo_Piedra") ?? m.Medio;
            Material piedraClara = FabricaDeModelos.MaterialModelo("Modelo_Piedra_Clara") ?? m.Claro;
            Material hierro = FabricaDeModelos.MaterialModelo("Modelo_Hierro") ?? m.Tinta;

            // Orientada mirando al este (+X, giro Y de 90°), en el borde oriental del balcón.
            Transform salida = MaterialesBase.Contenedor("Salida: Hacia Barrio Viejo", raiz);
            salida.SetPositionAndRotation(new Vector3(41.0f, YCumbre, 146.5f), Quaternion.Euler(0f, 90f, 0f));

            // Primer término antes del arco: pilastras bajas de piedra y faroles enmarcando el encuadre de salida.
            MaterialesBase.Caja("PilastraSalidaPrevIzq", salida, -4.6f, 0.72f, -6.2f, 0.56f, 1.44f, 0.56f, piedra, false);
            MaterialesBase.Caja("PilastraSalidaPrevDer", salida, 4.6f, 0.72f, -6.2f, 0.56f, 1.44f, 0.56f, piedra, false);
            FabricaDeModelos.Farol(salida, new Vector3(-4.6f, 0f, -5.0f), 25f, conColision: false);
            FabricaDeModelos.Farol(salida, new Vector3(4.6f, 0f, -5.0f), -25f, conColision: false);

            // Término medio: arco monumental de piedra y hierro con reja abatible hacia Barrio Viejo.
            MaterialesBase.Caja("PilarSalidaIzq", salida, -3.4f, 2.8f, 0f, 0.58f, 5.6f, 0.58f, piedra);
            MaterialesBase.Caja("PilarSalidaDer", salida, 3.4f, 2.8f, 0f, 0.58f, 5.6f, 0.58f, piedra);
            MaterialesBase.Caja("CornisaSalida", salida, 0f, 5.98f, 0f, 8.2f, 0.24f, 0.76f, piedraClara, false);
            MaterialesBase.Caja("DintelSalida", salida, 0f, 5.5f, 0f, 7.6f, 0.78f, 0.52f, hierro);

            Transform hojaIzq = MaterialesBase.Contenedor("HojaIzquierda", salida);
            hojaIzq.localPosition = new Vector3(-3.15f, 0f, 0f);
            ConstruirHojaRejaSalida(hojaIzq, 1f, hierro);

            Transform hojaDer = MaterialesBase.Contenedor("HojaDerecha", salida);
            hojaDer.localPosition = new Vector3(3.15f, 0f, 0f);
            ConstruirHojaRejaSalida(hojaDer, -1f, hierro);

            var bloqueoGo = new GameObject("BloqueoSalida");
            bloqueoGo.layer = OclusionCamara.CapaIgnorarRayos;
            bloqueoGo.transform.SetParent(salida, false);
            bloqueoGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var bloqueoCol = bloqueoGo.AddComponent<BoxCollider>();
            bloqueoCol.size = new Vector3(6.6f, 4.4f, 0.45f);

            // Cinta impresa de Le Catalogue cruzando la reja cerrada hasta rehacer «nombre-ciudad».
            Transform cinta = MaterialesBase.Contenedor("CintaImpresaSalida", salida);
            MaterialesBase.Lamina(MaterialesBase.Caja("BandaCierre", cinta, 0f, 1.85f, -0.20f, 6.2f, 0.46f, 0.05f, m.Impreso, false), "cinta", haciaAtras: true);

            // Dos medallones en el dintel: umbral («umbral-banco») a la izquierda y signo clave («nombre-ciudad») a la derecha.
            GameObject impUmbral = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_umbral-banco", salida, -1.15f, 5.5f, -0.28f, 0.86f, 0.59f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            Transform pintUmbral = MaterialesBase.Contenedor("MedallonPintado_umbral-banco", salida);
            pintUmbral.localPosition = new Vector3(-1.15f, 5.5f, -0.28f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonFondoBanco", pintUmbral, Vector3.zero, new Vector3(1.18f, 0.60f, 0.14f), m.Papel, false);
            MaterialesBase.Caja("MedallonPlacaBancoI", pintUmbral, -0.22f, 0f, -0.08f, 0.30f, 0.20f, 0.03f, m.Tinta, false);
            MaterialesBase.Caja("MedallonPlacaBancoD", pintUmbral, 0.22f, 0f, -0.08f, 0.30f, 0.20f, 0.03f, m.Tinta, false);
            pintUmbral.gameObject.SetActive(false);

            GameObject imp = MaterialesBase.Lamina(MaterialesBase.Caja("MedallonImpreso_nombre-ciudad", salida, 1.15f, 5.5f, -0.28f, 0.86f, 0.59f, 0.06f, m.Impreso, false), "medallon", haciaAtras: true).gameObject;
            // Los dos nombres de la ciudad, uno sobre otro y ninguno tachado.
            Transform pintClave = MaterialesBase.Contenedor("MedallonPintado_nombre-ciudad", salida);
            pintClave.localPosition = new Vector3(1.15f, 5.5f, -0.28f);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "MedallonFondoCiudad", pintClave, Vector3.zero, new Vector3(1.25f, 0.62f, 0.16f), m.Papel, false);
            MaterialesBase.Caja("MedallonNombreA", pintClave, -0.06f, 0.10f, -0.09f, 0.62f, 0.09f, 0.03f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, 5f);
            MaterialesBase.Caja("MedallonNombreB", pintClave, 0.06f, -0.10f, -0.09f, 0.62f, 0.09f, 0.03f, m.Tinta, false)
                .localRotation = Quaternion.Euler(0f, 0f, -5f);
            GameObject pint = pintClave.gameObject;
            pint.SetActive(false);

            var medallones = new[]
            {
                new MedallonDeSalida { idSigno = "umbral-banco", impreso = impUmbral, pintado = pintUmbral.gameObject },
                new MedallonDeSalida { idSigno = "nombre-ciudad", impreso = imp, pintado = pint },
            };

            // Fondo: callejón escalonado de Barrio Viejo flanqueado por fachadas reales con balcones, toldos y faroles.
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", salida, new Vector3(-6.2f, -0.35f, 8.2f), 90f, "FachadaSalidaIzq", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", salida, new Vector3(6.2f, -0.35f, 8.6f), -90f, "FachadaSalidaDer", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", salida, new Vector3(-5.8f, -1.6f, 16.5f), 82f, "FachadaFondoBarrioIzq", conColision: false);
            InstanciarPrefabMundo4("Fachada_Ciudad_Alta", salida, new Vector3(5.8f, -1.6f, 16.8f), -82f, "FachadaFondoBarrioDer", conColision: false);
            InstanciarPrefabMundo4("Escalinata_Tramo", salida, new Vector3(0f, -1.5f, 12.6f), 180f, "BajadaBarrioViejo", conColision: false);
            FabricaDeModelos.Farol(salida, new Vector3(-3.6f, 0f, 4.2f), 110f, conColision: false);
            FabricaDeModelos.Farol(salida, new Vector3(3.6f, 0f, 4.4f), -110f, conColision: false);

            var compSalida = salida.gameObject.AddComponent<SalidaDeMundo>();
            compSalida.Preparar(IdMundo4, hojaIzq, hojaDer, bloqueoCol, cinta.gameObject, medallones);
            compSalida.ConfigurarDestino("BarrioViejo", enDireccionLocal: true, distLocal: 1.4f, anchoLocal: 4.0f);
        }

        static void ConstruirHojaRejaSalida(Transform pivote, float direccion, Material hierro)
        {
            const float ancho = 3.05f;
            MaterialesBase.Caja("BarraSup", pivote, direccion * ancho * 0.5f, 3.6f, 0f, ancho, 0.12f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraMed", pivote, direccion * ancho * 0.5f, 1.9f, 0f, ancho, 0.10f, 0.10f, hierro, false);
            MaterialesBase.Caja("BarraInf", pivote, direccion * ancho * 0.5f, 0.25f, 0f, ancho, 0.12f, 0.10f, hierro, false);
            for (int i = 0; i <= 5; i++)
                MaterialesBase.Caja("Barrote_" + i, pivote, direccion * (0.2f + i * 0.53f), 1.95f, 0f, 0.08f, 3.6f, 0.08f, hierro, false);
        }
    }
}
