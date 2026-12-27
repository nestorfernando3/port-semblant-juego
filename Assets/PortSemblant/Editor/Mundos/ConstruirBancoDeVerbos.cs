using System.IO;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Construye la escena de prueba <c>BancoDeVerbos.unity</c>, fuera de la compilación,
    /// con un signo mínimo por cada uno de los cinco verbos hecho de volúmenes pintados.
    /// No implementa <see cref="IConstructorDeMundo"/> para mantenerse fuera de Build Settings.
    /// </summary>
    public static class ConstruirBancoDeVerbos
    {
        public const string NombreEscena = "BancoDeVerbos";
        public const string RutaEscena = MaterialesBase.CarpetaEscenas + NombreEscena + ".unity";
        const string CarpetaDatos = "Assets/PortSemblant/Datos/BancoDeVerbos/";

        static readonly Color[] PaletaDistinguir =
        {
            new(0.87f, 0.25f, 0.17f), new(0.95f, 0.68f, 0.20f), new(0.05f, 0.50f, 0.54f), new(0.90f, 0.72f, 0.50f),
        };
        static readonly Color[] PaletaRastrearA =
        {
            new(0.68f, 0.26f, 0.18f), new(0.24f, 0.46f, 0.25f), new(0.44f, 0.62f, 0.24f), new(0.80f, 0.66f, 0.52f),
        };
        static readonly Color[] PaletaRastrearB =
        {
            new(0.16f, 0.24f, 0.52f), new(0.68f, 0.31f, 0.16f), new(0.86f, 0.81f, 0.70f), new(0.48f, 0.54f, 0.64f),
        };
        static readonly Color[] PaletaDesmontarA =
        {
            new(0.74f, 0.14f, 0.24f), new(0.11f, 0.38f, 0.29f), new(0.94f, 0.89f, 0.76f), new(0.86f, 0.76f, 0.68f),
        };
        static readonly Color[] PaletaDesmontarB =
        {
            new(0.40f, 0.21f, 0.58f), new(0.92f, 0.76f, 0.20f), new(0.36f, 0.48f, 0.60f), new(0.68f, 0.70f, 0.78f),
        };
        static readonly Color[] PaletaDisputarA =
        {
            new(0.48f, 0.12f, 0.18f), new(0.76f, 0.59f, 0.22f), new(0.13f, 0.20f, 0.38f), new(0.74f, 0.68f, 0.56f),
        };
        static readonly Color[] PaletaDisputarB =
        {
            new(0.90f, 0.41f, 0.14f), new(0.76f, 0.16f, 0.48f), new(0.18f, 0.68f, 0.60f), new(0.88f, 0.74f, 0.62f),
        };
        static readonly Color[] PaletaDudarA =
        {
            new(0.84f, 0.55f, 0.18f), new(0.12f, 0.34f, 0.42f), new(0.72f, 0.44f, 0.47f), new(0.68f, 0.56f, 0.42f),
        };
        static readonly Color[] PaletaDudarB =
        {
            new(0.78f, 0.16f, 0.16f), new(0.10f, 0.60f, 0.62f), new(0.95f, 0.91f, 0.82f), new(0.74f, 0.44f, 0.36f),
        };

        [MenuItem("Port-Semblant/Banco de verbos/Construir escena")]
        public static void Ejecutar() => Ejecutar(new MaterialesBase());

        public static DatosDeMundo Ejecutar(MaterialesBase m)
        {
            var datos = ConstruirDatos();

            Scene escena = MaterialesBase.NuevaEscena();

            var sol = new GameObject("Luz del banco").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.48f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(18f, -64f, 0f);
            ConfigurarAmbiente();

            Vector3 llegada = new(0f, 0.05f, -4f);
            var figura = (GameObject)PrefabUtility.InstantiatePrefab(ConstruirFigura.Ejecutar(), escena);
            figura.transform.position = llegada;

            var camara = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camara.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.farClipPlane = 420f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camara.AddComponent<AudioListener>();
            camara.transform.position = llegada + new Vector3(4.2f, 3.0f, -6.5f);

            var movimiento = figura.GetComponent<MovimientoFigura>();
            var eterea = figura.GetComponent<FiguraEterea>();
            var camCompuesta = camara.AddComponent<CamaraCompuesta>();
            camCompuesta.Preparar(figura.transform, movimiento, ModoCamara.ConMargen);
            movimiento.Camara = camara.transform;

            new GameObject("Grisalla").AddComponent<Grisalla>().Variantes = ConstruirGrisalla.Ejecutar();

            Transform raiz = new GameObject("Banco de verbos").transform;

            // Suelo amplio y limpio para las cinco estaciones (28 m entre estaciones, sin sangrado de color).
            MaterialesBase.Caja("SueloBanco", raiz, 0f, -1.5f, 58f, 44f, 3f, 152f, m.Papel);
            MaterialesBase.Limite("Límite oeste", raiz, -14f, 58f, 0.4f, 152f);
            MaterialesBase.Limite("Límite este", raiz, 14f, 58f, 0.4f, 152f);
            MaterialesBase.Limite("Límite sur", raiz, 0f, -14f, 28f, 0.4f);
            MaterialesBase.Limite("Límite norte", raiz, 0f, 130f, 28f, 0.4f);

            ConstruirEstacionDistinguir(raiz, datos.distinguir, m);
            ConstruirEstacionRastrear(raiz, datos.rastrear, m);
            ConstruirEstacionDesmontar(raiz, datos.desmontar, m);
            ConstruirEstacionDisputar(raiz, datos.disputar, m);
            ConstruirEstacionDudar(raiz, datos.dudar, m);

            Transform encuadres = MaterialesBase.Contenedor("Encuadres", raiz);
            float[] centrosZ = { 0f, 28f, 56f, 84f, 112f };
            for (int i = 0; i < centrosZ.Length; i++)
            {
                float cz = centrosZ[i];
                MaterialesBase.CrearEncuadre($"Encuadre: Estación {i + 1}", encuadres,
                    new Vector3(0f, 3f, cz), new Vector3(28f, 8f, 28f),
                    new Vector3(0f, 0f, cz),
                    new Vector3(6.2f, 3.0f, cz - 7.8f),
                    new Vector3(-3.0f, 1.8f, cz + 1.0f),
                    44f, new Vector2(14f, 8f), i + 1);
            }

            var gestor = new GameObject("Gestor de mundo").AddComponent<GestorDeMundo>();
            gestor.Preparar(new[] { datos.mundo }, null, camCompuesta, eterea, movimiento, llegada);

            if (!EditorSceneManager.SaveScene(escena, RutaEscena))
                throw new IOException("No se pudo guardar " + RutaEscena);
            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Escena BancoDeVerbos reconstruida (fuera de compilación).");
            return datos.mundo;
        }

        static (DatosDeMundo mundo, DatosDeSigno distinguir, DatosDeSigno rastrear, DatosDeSigno desmontar, DatosDeSigno disputar, DatosDeSigno dudar) ConstruirDatos()
        {
            var distinguir = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Banco_Distinguir.asset", d =>
            {
                d.idSigno = "banco-distinguir";
                d.familia = "banco-etiqueta";
                d.rasgo = "Caja con señal de mar";
                d.verbo = VerboDelSigno.Distinguir;
                d.esUmbral = true;
                d.permiteRelectura = true;
                d.tecnica = TecnicaDeColor.Acuarela;
                d.elementos = new[]
                {
                    new ElementoDato { id = "banco-distinguir-gemelo", tipo = TipoElementoSigno.Signo, familia = "banco-etiqueta", rasgo = "Caja vacía sin marca" },
                    new ElementoDato { id = "cosa-distinguir", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "persona-distinguir", tipo = TipoElementoSigno.Persona, idPaleta = "banco-distinguir" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "cosa-distinguir", idPersona = "persona-distinguir", idPaleta = "banco-distinguir",
                        idVarianteVisual = "persona-distinguir", alcanceZona = 4.2f, paleta = PaletaDistinguir,
                        pigmentoFigura = PaletaDistinguir[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "gaviota", icono = "gaviota" },
                    new FormaDato { id = "ola-cesta", icono = "ola-cesta" },
                };
                d.vecinosDistinguibles = new[] { "banco-distinguir-gemelo" };
            });

            var rastrear = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Banco_Rastrear.asset", d =>
            {
                d.idSigno = "banco-rastrear";
                d.verbo = VerboDelSigno.Rastrear;
                d.esSignoClave = false;
                d.permiteRelectura = true;
                d.tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;
                d.elementos = new[]
                {
                    new ElementoDato { id = "huella-1", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-2", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "huella-3", tipo = TipoElementoSigno.Huella },
                    new ElementoDato { id = "cosa-rastro", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "persona-rastro-a", tipo = TipoElementoSigno.Persona, idPaleta = "rastro-a" },
                    new ElementoDato { id = "persona-rastro-b", tipo = TipoElementoSigno.Persona, idPaleta = "rastro-b" },
                };
                d.ordenHuellas = new[] { "huella-1", "huella-2", "huella-3" };
                d.idCosaDelRastro = "cosa-rastro";
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "cosa-rastro", idPersona = "persona-rastro-a", idPaleta = "rastro-a",
                        idVarianteVisual = "persona-rastro-a", alcanceZona = 4.4f, paleta = PaletaRastrearA,
                        pigmentoFigura = PaletaRastrearA[0],
                    },
                    new UsoDato
                    {
                        idCosa = "cosa-rastro", idPersona = "persona-rastro-b", idPaleta = "rastro-b",
                        idVarianteVisual = "persona-rastro-b", alcanceZona = 4.4f, paleta = PaletaRastrearB,
                        pigmentoFigura = PaletaRastrearB[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "huella", icono = "huella" },
                    new FormaDato { id = "saco", icono = "saco" },
                };
            });

            var desmontar = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Banco_Desmontar.asset", d =>
            {
                d.idSigno = "banco-desmontar";
                d.verbo = VerboDelSigno.Desmontar;
                d.permiteRelectura = true;
                d.requiereCosa = false;
                d.tecnica = TecnicaDeColor.Acrilico;
                d.elementos = new[]
                {
                    new ElementoDato { id = "parte-izq", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "parte-fondo", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "parte-der", tipo = TipoElementoSigno.Parte },
                    new ElementoDato { id = "persona-desmontar-a", tipo = TipoElementoSigno.Persona, idPaleta = "desmontar-a" },
                    new ElementoDato { id = "persona-desmontar-b", tipo = TipoElementoSigno.Persona, idPaleta = "desmontar-b" },
                };
                d.partesOmitidas = new[] { "parte-izq", "parte-fondo", "parte-der" };
                d.minimoPartes = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = null, idPersona = "persona-desmontar-a", idPaleta = "desmontar-a",
                        idVarianteVisual = "persona-desmontar-a", alcanceZona = 4.4f, paleta = PaletaDesmontarA,
                        pigmentoFigura = PaletaDesmontarA[0],
                    },
                    new UsoDato
                    {
                        idCosa = null, idPersona = "persona-desmontar-b", idPaleta = "desmontar-b",
                        idVarianteVisual = "persona-desmontar-b", alcanceZona = 4.4f, paleta = PaletaDesmontarB,
                        pigmentoFigura = PaletaDesmontarB[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "marco-ampliado", icono = "marco-ampliado" },
                    new FormaDato { id = "telon", icono = "telon" },
                };
            });

            var disputar = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Banco_Disputar.asset", d =>
            {
                d.idSigno = "banco-disputar";
                d.verbo = VerboDelSigno.Disputar;
                d.permiteRelectura = true;
                d.requiereCosa = false;
                d.tecnica = TecnicaDeColor.AcrilicoDenso;
                d.elementos = new[]
                {
                    new ElementoDato { id = "nombre-a", tipo = TipoElementoSigno.Nombre, textoNombre = "Port-Semblant" },
                    new ElementoDato { id = "nombre-b", tipo = TipoElementoSigno.Nombre, textoNombre = "La Otra Orilla" },
                    new ElementoDato { id = "respaldo-a", tipo = TipoElementoSigno.Persona, idPaleta = "respaldo-a" },
                    new ElementoDato { id = "respaldo-b", tipo = TipoElementoSigno.Persona, idPaleta = "respaldo-b" },
                    new ElementoDato { id = "persona-disputar-a", tipo = TipoElementoSigno.Persona, idPaleta = "disputar-a" },
                    new ElementoDato { id = "persona-disputar-b", tipo = TipoElementoSigno.Persona, idPaleta = "disputar-b" },
                };
                d.nombresEnDisputa = new[] { "nombre-a", "nombre-b" };
                d.respaldos = new[]
                {
                    new RespaldoDato { idNombre = "nombre-a", idPersona = "respaldo-a" },
                    new RespaldoDato { idNombre = "nombre-b", idPersona = "respaldo-b" },
                };
                d.minimoNombresRespaldados = 2;
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = null, idPersona = "persona-disputar-a", idPaleta = "disputar-a",
                        idVarianteVisual = "persona-disputar-a", alcanceZona = 4.4f, paleta = PaletaDisputarA,
                        pigmentoFigura = PaletaDisputarA[0],
                    },
                    new UsoDato
                    {
                        idCosa = null, idPersona = "persona-disputar-b", idPaleta = "disputar-b",
                        idVarianteVisual = "persona-disputar-b", alcanceZona = 4.4f, paleta = PaletaDisputarB,
                        pigmentoFigura = PaletaDisputarB[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "dos-nombres", icono = "dos-nombres" },
                    new FormaDato { id = "plaza-canto", icono = "plaza-canto" },
                };
            });

            var dudar = MaterialesBase.GuardarDatos<DatosDeSigno>(CarpetaDatos + "Signo_Banco_Dudar.asset", d =>
            {
                d.idSigno = "banco-dudar";
                d.verbo = VerboDelSigno.Dudar;
                d.esSignoClave = true;
                d.permiteRelectura = true;
                d.tecnica = TecnicaDeColor.Oleo;
                d.distanciaApartarse = 3f;
                d.elementos = new[]
                {
                    new ElementoDato { id = "cosa-dudar", tipo = TipoElementoSigno.Cosa },
                    new ElementoDato { id = "persona-dudar-izq", tipo = TipoElementoSigno.Persona, idPaleta = "dudar-izq" },
                    new ElementoDato { id = "persona-dudar-der", tipo = TipoElementoSigno.Persona, idPaleta = "dudar-der" },
                };
                d.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = "cosa-dudar", idPersona = "persona-dudar-izq", idPaleta = "dudar-izq",
                        idVarianteVisual = "persona-dudar-izq", ladoApartarse = -1, alcanceZona = 4.5f, paleta = PaletaDudarA,
                        pigmentoFigura = PaletaDudarA[0],
                    },
                    new UsoDato
                    {
                        idCosa = "cosa-dudar", idPersona = "persona-dudar-der", idPaleta = "dudar-der",
                        idVarianteVisual = "persona-dudar-der", ladoApartarse = 1, alcanceZona = 4.5f, paleta = PaletaDudarB,
                        pigmentoFigura = PaletaDudarB[0],
                    },
                };
                d.formas = new[]
                {
                    new FormaDato { id = "casa-abierta", icono = "casa-abierta" },
                    new FormaDato { id = "hilo-abierto", icono = "hilo-abierto" },
                };
            });

            var mundo = MaterialesBase.GuardarDatos<DatosDeMundo>(CarpetaDatos + "Mundo_BancoDeVerbos.asset", dm =>
            {
                dm.idMundo = "banco-verbos";
                dm.nombreEscena = NombreEscena;
                dm.orden = 1;
                dm.tecnica = TecnicaDeColor.Acuarela;
                dm.signos = new[] { distinguir, rastrear, desmontar, disputar, dudar };
                dm.signosClaveRequeridos = new[] { "banco-distinguir", "banco-rastrear", "banco-desmontar", "banco-disputar", "banco-dudar" };
                dm.idSignoPigmento = "banco-dudar";
                dm.nombreSiguienteMundo = "";
                dm.posicionEntrada = new Vector3(0f, 0.05f, -4f);
            });

            return (mundo, distinguir, rastrear, desmontar, disputar, dudar);
        }

        // ---- Estación 1: Distinguir (z = 0) ----
        static void ConstruirEstacionDistinguir(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform st = Estacion(raiz, "Verbo 1: Distinguir", new Vector3(-6f, 0f, 0f), m);

            Transform letrero = MaterialesBase.Contenedor("Letrero", st);
            MaterialesBase.Caja("PlacaImpresa", letrero, 0f, 2.25f, 0.9f, 2.2f, 0.68f, 0.06f, m.Impreso, false);
            MaterialesBase.Caja("FranjaImpresa", letrero, 0f, 2.25f, 0.95f, 1.4f, 0.22f, 0.03f, m.ImpresoClaro, false);

            Transform gemela = MaterialesBase.Contenedor("PlacaGemela", st);
            gemela.localPosition = new Vector3(-2.15f, 2.05f, 0.9f);
            MaterialesBase.Caja("PlacaGemelaImp", gemela, 0f, 0f, 0f, 0.85f, 0.45f, 0.05f, m.Impreso, false);
            MaterialesBase.Caja("FranjaGemela", gemela, 0f, 0f, 0.04f, 0.52f, 0.16f, 0.02f, m.ImpresoClaro, false);

            Transform cosa = MaterialesBase.Contenedor("CajaConMarca", st);
            cosa.localPosition = new Vector3(-0.9f, 0f, 0.9f);
            MaterialesBase.Caja("VolumenCaja", cosa, 0f, 0.55f, 0f, 1.1f, 1.1f, 0.95f, m.Mostrador, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "SeñalMar", cosa, new Vector3(0f, 1.30f, 0f), new Vector3(0.55f, 0.34f, 0.36f), m.Pescado, false);

            HabitanteEnEscena persona = CrearHabitanteVolumen(st, "Persona distinguir", "persona-distinguir",
                new Vector3(1.45f, 0f, 0.5f), 0f, new Vector3(1.15f, 0f, 0.7f), -20f, m);

            Transform rehecho = MaterialesBase.Contenedor("Rehecho: distinguir", st);
            MaterialesBase.Caja("TablaPintada", rehecho, 0f, 2.25f, 0.92f, 2.4f, 0.78f, 0.05f, m.TablaS, false);
            MaterialesBase.Malla("OlaPintada", rehecho, m.MallaOla, new Vector3(0f, 2.20f, 0.98f), 0f, new Vector3(0.9f, 0.24f, 1f), m.OlaS);

            ZonaDeColor zona = MaterialesBase.Zona(st, "banco-distinguir", new Vector3(0f, 1.2f, 0.7f), 4.2f,
                rehecho.gameObject, MaterialesBase.ImpresosDe(letrero), PaletaDistinguir);
            zona.Tecnica = TecnicaDeColor.Acuarela;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes(st, new Vector3(0f, 3.05f, 1.0f), new Vector3(2.4f, 0.9f, 0.4f));

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, "banco-distinguir", TipoElementoSigno.Signo, new Vector3(0f, 2.25f, 1.02f));
            PuntoDeElemento pGemela = AnadirPunto(gemela.gameObject, "banco-distinguir-gemelo", TipoElementoSigno.Signo, Vector3.zero);
            PuntoDeElemento pCosa = AnadirPunto(cosa.gameObject, "cosa-distinguir", TipoElementoSigno.Cosa, new Vector3(0f, 1.25f, 0.2f));
            PuntoDeElemento pPers = AnadirPunto(persona.gameObject, "persona-distinguir", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));

            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, gemela, cosa, persona.transform, sopFormas },
                new Vector3(0f, 0f, 4.4f), 4.8f, new Vector3(0f, -0.02f, 1f), 40f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(datos, new[] { pSigno, pGemela, pCosa, pPers },
                new[] { new VarianteVisualDeUso { idPersona = "persona-distinguir", zona = zona, visualRehecho = rehecho.gameObject, habitante = persona } },
                sopFormas, sopAbs, gemela, letrero: letrero);
        }

        // ---- Estación 2: Rastrear (z = 28) — huellas 2 y 3 fuera del primer cuadro ----
        static void ConstruirEstacionRastrear(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform st = Estacion(raiz, "Verbo 2: Rastrear", new Vector3(-6f, 0f, 28f), m);

            Transform letrero = MaterialesBase.Contenedor("LetreroRastro", st);
            MaterialesBase.Caja("SelloFalso", letrero, 0f, 2.25f, 0.9f, 2.2f, 0.72f, 0.06f, m.Impreso, false);
            MaterialesBase.Caja("BandaSello", letrero, 0f, 2.25f, 0.95f, 1.5f, 0.20f, 0.03f, m.ImpresoClaro, false);

            // Huella 1 dentro del primer cuadro; Huellas 2 y 3 y Cosa fuera del primer cuadro (+X local = hacia -Z mundo).
            Transform h1 = CrearHuellaVolumen(st, "Huella 1", new Vector3(1.55f, 0.16f, 1.05f), m);
            Transform h2 = CrearHuellaVolumen(st, "Huella 2", new Vector3(4.80f, 0.16f, 1.05f), m);
            Transform h3 = CrearHuellaVolumen(st, "Huella 3", new Vector3(8.00f, 0.16f, 1.05f), m);
            h2.gameObject.SetActive(false);
            h3.gameObject.SetActive(false);

            Transform cosa = MaterialesBase.Contenedor("SacoDelRastro", st);
            cosa.localPosition = new Vector3(9.35f, 0f, 0.85f);
            MaterialesBase.Pieza(PrimitiveType.Capsule, "CuerpoSaco", cosa, new Vector3(0f, 0.72f, 0f), new Vector3(0.95f, 0.72f, 0.75f), m.Mostrador, false);
            MaterialesBase.Caja("MarcaSaco", cosa, 0f, 0.85f, 0.40f, 0.42f, 0.42f, 0.06f, m.Oscuro, false);

            HabitanteEnEscena persA = CrearHabitanteVolumen(st, "Persona rastro A", "persona-rastro-a",
                new Vector3(-1.55f, 0f, 0.65f), 12f, new Vector3(-1.25f, 0f, 0.85f), 26f, m);
            HabitanteEnEscena persB = CrearHabitanteVolumen(st, "Persona rastro B", "persona-rastro-b",
                new Vector3(-0.35f, 0f, -0.35f), -8f, new Vector3(-0.20f, 0f, -0.05f), -22f, m);

            Transform rehechoA = MaterialesBase.Contenedor("Rehecho: rastro A", st);
            MaterialesBase.Caja("TablaRastroA", rehechoA, 0f, 2.25f, 0.92f, 2.4f, 0.78f, 0.05f, m.TablaS, false);
            MaterialesBase.Caja("MarcaPintadaA", rehechoA, -0.35f, 2.25f, 0.98f, 0.62f, 0.42f, 0.03f, m.OlaS, false);
            MaterialesBase.Caja("MarcaPintadaA2", rehechoA, 0.45f, 2.25f, 0.98f, 0.48f, 0.36f, 0.03f, m.AcentoS, false);

            Transform rehechoB = MaterialesBase.Contenedor("Rehecho: rastro B", st);
            MaterialesBase.Caja("TablaRastroB", rehechoB, 0f, 2.25f, 0.92f, 2.4f, 0.78f, 0.05f, m.TablaS, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "SacoPintadoB", rehechoB, new Vector3(0f, 2.25f, 0.98f), new Vector3(0.95f, 0.55f, 0.08f), m.PezS, false);

            Renderer[] impresos = MaterialesBase.ImpresosDe(letrero);
            ZonaDeColor zonaA = MaterialesBase.Zona(st, "rastro-a", new Vector3(-0.4f, 1.2f, 0.7f), 4.4f, rehechoA.gameObject, impresos, PaletaRastrearA);
            zonaA.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;
            ZonaDeColor zonaB = MaterialesBase.Zona(st, "rastro-b", new Vector3(-0.4f, 1.2f, 0.7f), 4.4f, rehechoB.gameObject, impresos, PaletaRastrearB);
            zonaB.Tecnica = TecnicaDeColor.AcuarelaConTintaCorrida;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes(st, new Vector3(0f, 3.05f, 1.0f), new Vector3(2.4f, 0.9f, 0.4f));

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, "banco-rastrear", TipoElementoSigno.Signo, new Vector3(0f, 2.25f, 1.02f));
            PuntoDeElemento pH1 = AnadirPunto(h1.gameObject, "huella-1", TipoElementoSigno.Huella, new Vector3(0f, 0.32f, 0f));
            PuntoDeElemento pH2 = AnadirPunto(h2.gameObject, "huella-2", TipoElementoSigno.Huella, new Vector3(0f, 0.32f, 0f));
            PuntoDeElemento pH3 = AnadirPunto(h3.gameObject, "huella-3", TipoElementoSigno.Huella, new Vector3(0f, 0.32f, 0f));
            PuntoDeElemento pCosa = AnadirPunto(cosa.gameObject, "cosa-rastro", TipoElementoSigno.Cosa, new Vector3(0f, 1.15f, 0.1f));
            PuntoDeElemento pPA = AnadirPunto(persA.gameObject, "persona-rastro-a", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));
            PuntoDeElemento pPB = AnadirPunto(persB.gameObject, "persona-rastro-b", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));

            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            // El primer cuadro solo incluye el letrero, la primera huella, las personas y las formas; las demás huellas quedan fuera.
            enc.Preparar(new[] { letrero, h1, persA.transform, persB.transform, sopFormas },
                new Vector3(0f, 0f, 4.4f), 4.8f, new Vector3(0f, -0.02f, 1f), 40f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(datos, new[] { pSigno, pH1, pH2, pH3, pCosa, pPA, pPB },
                new[]
                {
                    new VarianteVisualDeUso { idPersona = "persona-rastro-a", zona = zonaA, visualRehecho = rehechoA.gameObject, habitante = persA },
                    new VarianteVisualDeUso { idPersona = "persona-rastro-b", zona = zonaB, visualRehecho = rehechoB.gameObject, habitante = persB },
                },
                sopFormas, sopAbs, letrero: letrero);
            enEscena.PrepararRastrear(new[]
            {
                new HuellaEnEscena { idHuella = "huella-1", visual = h1.gameObject, punto = pH1, objetivoCuadro = h1 },
                new HuellaEnEscena { idHuella = "huella-2", visual = h2.gameObject, punto = pH2, objetivoCuadro = h2 },
                new HuellaEnEscena { idHuella = "huella-3", visual = h3.gameObject, punto = pH3, objetivoCuadro = h3 },
            });
        }

        // ---- Estación 3: Desmontar (z = 56) — amplía el marco sin borrar la imagen original ----
        static void ConstruirEstacionDesmontar(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform st = Estacion(raiz, "Verbo 3: Desmontar", new Vector3(-6f, 0f, 56f), m);

            Transform letrero = MaterialesBase.Contenedor("PostalCentro", st);
            Transform marcoAmpliable = MaterialesBase.Caja("MarcoAmpliable", letrero, 0f, 2.05f, 0.86f, 1.35f, 1.05f, 0.06f, m.Mostrador, false);

            // Imagen impresa original al centro: nunca se borra, queda dentro de la ampliada.
            Transform imagenOriginal = MaterialesBase.Contenedor("ImagenOriginal", letrero);
            imagenOriginal.localPosition = new Vector3(0f, 2.05f, 0.92f);
            MaterialesBase.Caja("PostalImpresa", imagenOriginal, 0f, 0f, 0f, 1.15f, 0.85f, 0.04f, m.Impreso, false);
            MaterialesBase.Caja("DetallePostal", imagenOriginal, 0f, 0.05f, 0.03f, 0.65f, 0.34f, 0.02f, m.ImpresoClaro, false);

            // Tres trozos pintados que aparecen alrededor de la imagen original al unir cada parte omitida.
            Transform trozoIzq = MaterialesBase.Caja("TrozoPintadoIzq", letrero, -1.05f, 2.05f, 0.91f, 0.78f, 0.92f, 0.04f, m.Toldo, false);
            Transform trozoFondo = MaterialesBase.Caja("TrozoPintadoFondo", letrero, 0f, 2.72f, 0.90f, 1.65f, 0.44f, 0.04f, m.Pescado, false);
            Transform trozoDer = MaterialesBase.Caja("TrozoPintadoDer", letrero, 1.05f, 2.05f, 0.91f, 0.78f, 0.92f, 0.04f, m.Mostrador, false);
            trozoIzq.gameObject.SetActive(false);
            trozoFondo.gameObject.SetActive(false);
            trozoDer.gameObject.SetActive(false);

            // Volúmenes de las partes que la imagen dejó fuera (fotógrafo/cámara, telón, carga).
            Transform parteIzq = MaterialesBase.Caja("ParteIzquierda", st, -2.55f, 0.75f, 1.05f, 0.62f, 0.85f, 0.55f, m.Oscuro, false);
            Transform parteFondo = MaterialesBase.Caja("ParteTelon", st, 0f, 0.65f, 0.25f, 1.15f, 0.95f, 0.18f, m.Medio, false);
            Transform parteDer = MaterialesBase.Caja("ParteCarga", st, 2.55f, 0.75f, 1.05f, 0.75f, 0.75f, 0.65f, m.Claro, false);

            HabitanteEnEscena persA = CrearHabitanteVolumen(st, "Persona desmontar A", "persona-desmontar-a",
                new Vector3(-1.35f, 0f, -0.35f), 14f, new Vector3(-1.10f, 0f, -0.10f), 28f, m);
            HabitanteEnEscena persB = CrearHabitanteVolumen(st, "Persona desmontar B", "persona-desmontar-b",
                new Vector3(1.35f, 0f, -0.35f), -14f, new Vector3(1.10f, 0f, -0.10f), -28f, m);

            Transform rehechoA = MaterialesBase.Contenedor("Rehecho: desmontar A", st);
            MaterialesBase.Caja("BordeAmpliadoA", rehechoA, 0f, 2.05f, 0.82f, 3.15f, 1.35f, 0.04f, m.TablaS, false);
            Transform rehechoB = MaterialesBase.Contenedor("Rehecho: desmontar B", st);
            MaterialesBase.Caja("BordeAmpliadoB", rehechoB, 0f, 2.05f, 0.82f, 3.15f, 1.35f, 0.04f, m.OlaS, false);

            // No pasamos imagenOriginal a Impresos para que jamás se borre: queda dentro de la ampliada.
            ZonaDeColor zonaA = MaterialesBase.Zona(st, "desmontar-a", new Vector3(0f, 1.3f, 0.6f), 4.4f, rehechoA.gameObject, System.Array.Empty<Renderer>(), PaletaDesmontarA);
            zonaA.Tecnica = TecnicaDeColor.Acrilico;
            ZonaDeColor zonaB = MaterialesBase.Zona(st, "desmontar-b", new Vector3(0f, 1.3f, 0.6f), 4.4f, rehechoB.gameObject, System.Array.Empty<Renderer>(), PaletaDesmontarB);
            zonaB.Tecnica = TecnicaDeColor.Acrilico;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes(st, new Vector3(0f, 3.35f, 1.0f), new Vector3(2.4f, 0.9f, 0.4f));

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, "banco-desmontar", TipoElementoSigno.Signo, new Vector3(0f, 2.05f, 1.02f));
            PuntoDeElemento pPI = AnadirPunto(parteIzq.gameObject, "parte-izq", TipoElementoSigno.Parte, new Vector3(0f, 0.35f, 0.25f));
            PuntoDeElemento pPF = AnadirPunto(parteFondo.gameObject, "parte-fondo", TipoElementoSigno.Parte, new Vector3(0f, 0.20f, 0.20f));
            PuntoDeElemento pPD = AnadirPunto(parteDer.gameObject, "parte-der", TipoElementoSigno.Parte, new Vector3(0f, 0.35f, 0.25f));
            PuntoDeElemento pPA = AnadirPunto(persA.gameObject, "persona-desmontar-a", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));
            PuntoDeElemento pPB = AnadirPunto(persB.gameObject, "persona-desmontar-b", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));

            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, parteIzq, parteFondo, parteDer, persA.transform, persB.transform, sopFormas },
                new Vector3(0f, 0f, 4.8f), 5.0f, new Vector3(0f, -0.02f, 1f), 42f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(datos, new[] { pSigno, pPI, pPF, pPD, pPA, pPB },
                new[]
                {
                    new VarianteVisualDeUso { idPersona = "persona-desmontar-a", zona = zonaA, visualRehecho = rehechoA.gameObject, habitante = persA },
                    new VarianteVisualDeUso { idPersona = "persona-desmontar-b", zona = zonaB, visualRehecho = rehechoB.gameObject, habitante = persB },
                },
                sopFormas, sopAbs, letrero: imagenOriginal);
            enEscena.PrepararDesmontar(marcoAmpliable, imagenOriginal, new[]
            {
                new ParteEnEscena { idParte = "parte-izq", trozoPintado = trozoIzq.gameObject, ensancharMarco = new Vector3(0.75f, 0.12f, 0f) },
                new ParteEnEscena { idParte = "parte-fondo", trozoPintado = trozoFondo.gameObject, ensancharMarco = new Vector3(0.45f, 0.35f, 0f) },
                new ParteEnEscena { idParte = "parte-der", trozoPintado = trozoDer.gameObject, ensancharMarco = new Vector3(0.75f, 0.12f, 0f) },
            });
        }

        // ---- Estación 4: Disputar (z = 84) — dos nombres respaldados y el impreso intacto debajo ----
        static void ConstruirEstacionDisputar(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform st = Estacion(raiz, "Verbo 4: Disputar", new Vector3(-6f, 0f, 84f), m);

            // Placa impresa debajo: nunca se borra ni se tacha.
            Transform impresoBase = MaterialesBase.Contenedor("PlacaImpresaBase", st);
            impresoBase.localPosition = new Vector3(0f, 1.55f, 0.90f);
            MaterialesBase.Caja("PlacaOficial", impresoBase, 0f, 0f, 0f, 1.90f, 0.54f, 0.05f, m.Impreso, false);
            MaterialesBase.Caja("BandaOficial", impresoBase, 0f, 0f, 0.03f, 1.25f, 0.16f, 0.02f, m.ImpresoClaro, false);

            // Dos nombres en disputa encima.
            Transform nombreA = MaterialesBase.Contenedor("NombreA", st);
            nombreA.localPosition = new Vector3(-1.45f, 2.35f, 0.92f);
            MaterialesBase.Caja("SoporteNombreA", nombreA, 0f, 0f, 0f, 1.18f, 0.44f, 0.05f, m.Claro, false);
            Transform respVisA = MaterialesBase.Caja("RespaldoVisA", nombreA, 0f, 0.32f, 0.04f, 0.95f, 0.12f, 0.03f, m.Tinta, false);
            Transform rehVisA = MaterialesBase.Caja("NombreRehechoA", nombreA, 0f, 0f, 0.05f, 1.28f, 0.52f, 0.04f, m.TablaS, false);
            respVisA.gameObject.SetActive(false);
            rehVisA.gameObject.SetActive(false);

            Transform nombreB = MaterialesBase.Contenedor("NombreB", st);
            nombreB.localPosition = new Vector3(1.45f, 2.35f, 0.92f);
            MaterialesBase.Caja("SoporteNombreB", nombreB, 0f, 0f, 0f, 1.18f, 0.44f, 0.05f, m.Claro, false);
            Transform respVisB = MaterialesBase.Caja("RespaldoVisB", nombreB, 0f, 0.32f, 0.04f, 0.95f, 0.12f, 0.03f, m.Tinta, false);
            Transform rehVisB = MaterialesBase.Caja("NombreRehechoB", nombreB, 0f, 0f, 0.05f, 1.28f, 0.52f, 0.04f, m.OlaS, false);
            respVisB.gameObject.SetActive(false);
            rehVisB.gameObject.SetActive(false);

            // Dos personas que respaldan cada nombre y dos que usan ambos nombres juntos.
            HabitanteEnEscena respA = CrearHabitanteVolumen(st, "Respaldo A", "respaldo-a",
                new Vector3(-2.55f, 0f, 0.75f), 20f, new Vector3(-2.35f, 0f, 0.85f), 32f, m);
            HabitanteEnEscena respB = CrearHabitanteVolumen(st, "Respaldo B", "respaldo-b",
                new Vector3(2.55f, 0f, 0.75f), -20f, new Vector3(2.35f, 0f, 0.85f), -32f, m);
            HabitanteEnEscena usoA = CrearHabitanteVolumen(st, "Usa juntos A", "persona-disputar-a",
                new Vector3(-0.95f, 0f, -0.35f), 10f, new Vector3(-0.75f, 0f, -0.10f), 24f, m);
            HabitanteEnEscena usoB = CrearHabitanteVolumen(st, "Usa juntos B", "persona-disputar-b",
                new Vector3(0.95f, 0f, -0.35f), -10f, new Vector3(0.75f, 0f, -0.10f), -24f, m);

            Transform rehechoA = MaterialesBase.Contenedor("Rehecho: disputar A", st);
            MaterialesBase.Caja("EstandarteA", rehechoA, 0f, 2.78f, 0.88f, 3.1f, 0.24f, 0.04f, m.AcentoS, false);
            Transform rehechoB = MaterialesBase.Contenedor("Rehecho: disputar B", st);
            MaterialesBase.Caja("EstandarteB", rehechoB, 0f, 2.78f, 0.88f, 3.1f, 0.24f, 0.04f, m.PezS, false);

            // El impreso queda debajo sin borrarse ni tacharse.
            ZonaDeColor zonaA = MaterialesBase.Zona(st, "disputar-a", new Vector3(0f, 1.3f, 0.6f), 4.4f, rehechoA.gameObject, System.Array.Empty<Renderer>(), PaletaDisputarA);
            zonaA.Tecnica = TecnicaDeColor.AcrilicoDenso;
            ZonaDeColor zonaB = MaterialesBase.Zona(st, "disputar-b", new Vector3(0f, 1.3f, 0.6f), 4.4f, rehechoB.gameObject, System.Array.Empty<Renderer>(), PaletaDisputarB);
            zonaB.Tecnica = TecnicaDeColor.AcrilicoDenso;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes(st, new Vector3(0f, 3.45f, 1.0f), new Vector3(2.4f, 0.9f, 0.4f));

            PuntoDeElemento pSigno = AnadirPunto(impresoBase.gameObject, "banco-disputar", TipoElementoSigno.Signo, new Vector3(0f, 0f, 0.14f));
            PuntoDeElemento pNA = AnadirPunto(nombreA.gameObject, "nombre-a", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.14f));
            PuntoDeElemento pNB = AnadirPunto(nombreB.gameObject, "nombre-b", TipoElementoSigno.Nombre, new Vector3(0f, 0f, 0.14f));
            PuntoDeElemento pRA = AnadirPunto(respA.gameObject, "respaldo-a", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));
            PuntoDeElemento pRB = AnadirPunto(respB.gameObject, "respaldo-b", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));
            PuntoDeElemento pUA = AnadirPunto(usoA.gameObject, "persona-disputar-a", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));
            PuntoDeElemento pUB = AnadirPunto(usoB.gameObject, "persona-disputar-b", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));

            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { impresoBase, nombreA, nombreB, respA.transform, respB.transform, usoA.transform, usoB.transform, sopFormas },
                new Vector3(0f, 0f, 5.2f), 5.2f, new Vector3(0f, -0.02f, 1f), 44f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(datos, new[] { pSigno, pNA, pNB, pRA, pRB, pUA, pUB },
                new[]
                {
                    new VarianteVisualDeUso { idPersona = "persona-disputar-a", zona = zonaA, visualRehecho = rehechoA.gameObject, habitante = usoA },
                    new VarianteVisualDeUso { idPersona = "persona-disputar-b", zona = zonaB, visualRehecho = rehechoB.gameObject, habitante = usoB },
                },
                sopFormas, sopAbs, letrero: impresoBase);
            enEscena.PrepararDisputar(impresoBase, new[]
            {
                new NombreEnEscena { idNombre = "nombre-a", visualRespaldado = respVisA.gameObject, visualRehecho = rehVisA.gameObject },
                new NombreEnEscena { idNombre = "nombre-b", visualRespaldado = respVisB.gameObject, visualRehecho = rehVisB.gameObject },
            });
        }

        // ---- Estación 5: Dudar (z = 112) — extremo abierto ondeando y dos lados que miran ----
        static void ConstruirEstacionDudar(Transform raiz, DatosDeSigno datos, MaterialesBase m)
        {
            Transform st = Estacion(raiz, "Verbo 5: Dudar", new Vector3(-6f, 0f, 112f), m);

            Transform letrero = MaterialesBase.Contenedor("FachadaPostal", st);
            MaterialesBase.Caja("CartelSustituto", letrero, 0f, 2.40f, 0.90f, 2.2f, 0.72f, 0.06f, m.Impreso, false);
            MaterialesBase.Caja("BandaSustituto", letrero, 0f, 2.40f, 0.95f, 1.35f, 0.22f, 0.03f, m.ImpresoClaro, false);

            Transform cosa = MaterialesBase.Contenedor("CasaHabitada", st);
            cosa.localPosition = new Vector3(-0.75f, 0f, 0.35f);
            MaterialesBase.Caja("MuroCasa", cosa, 0f, 0.85f, 0f, 1.65f, 1.70f, 0.85f, m.Mostrador, false);
            MaterialesBase.Caja("VanoPuerta", cosa, 0f, 0.62f, 0.44f, 0.58f, 1.20f, 0.05f, m.Oscuro, false);

            // Espacio abierto central separado de la cosa y de las dos personas donde ondea el extremo libre.
            Transform sopExtremo = MaterialesBase.Contenedor("SoporteExtremoAbierto", st);
            sopExtremo.localPosition = new Vector3(0.75f, 1.55f, 1.65f);

            // Lado izquierdo de la cámara (+X local = -Z mundo) y lado derecho (-X local = +Z mundo).
            HabitanteEnEscena candIzq = CrearHabitanteVolumen(st, "Quien mira desde la izquierda", "persona-dudar-izq",
                new Vector3(2.55f, 0f, 0.85f), -35f, new Vector3(1.85f, 0f, 1.10f), -45f, m);
            HabitanteEnEscena candDer = CrearHabitanteVolumen(st, "Quien mira desde la derecha", "persona-dudar-der",
                new Vector3(-2.55f, 0f, 0.85f), 35f, new Vector3(-1.85f, 0f, 1.10f), 45f, m);

            Transform rehechoIzq = MaterialesBase.Contenedor("Rehecho: dudar izq", st);
            MaterialesBase.Caja("TablaDudarIzq", rehechoIzq, 0f, 2.40f, 0.92f, 2.4f, 0.78f, 0.05f, m.TablaS, false);
            MaterialesBase.Caja("TrazoLibreIzq", rehechoIzq, 0.25f, 2.40f, 0.98f, 1.1f, 0.16f, 0.03f, m.OlaS, false);

            Transform rehechoDer = MaterialesBase.Contenedor("Rehecho: dudar der", st);
            MaterialesBase.Caja("TablaDudarDer", rehechoDer, 0f, 2.40f, 0.92f, 2.4f, 0.78f, 0.05f, m.TablaS, false);
            MaterialesBase.Caja("TrazoLibreDer", rehechoDer, -0.25f, 2.40f, 0.98f, 1.1f, 0.16f, 0.03f, m.AcentoS, false);

            Renderer[] impresos = MaterialesBase.ImpresosDe(letrero);
            ZonaDeColor zonaIzq = MaterialesBase.Zona(st, "dudar-izq", new Vector3(1.1f, 1.3f, 0.8f), 4.5f, rehechoIzq.gameObject, impresos, PaletaDudarA);
            zonaIzq.Tecnica = TecnicaDeColor.Oleo;
            ZonaDeColor zonaDer = MaterialesBase.Zona(st, "dudar-der", new Vector3(-1.1f, 1.3f, 0.8f), 4.5f, rehechoDer.gameObject, impresos, PaletaDudarB);
            zonaDer.Tecnica = TecnicaDeColor.Oleo;

            (Transform sopFormas, Transform sopAbs) = CrearSoportes(st, new Vector3(0f, 3.25f, 1.0f), new Vector3(2.4f, 0.9f, 0.4f));

            PuntoDeElemento pSigno = AnadirPunto(letrero.gameObject, "banco-dudar", TipoElementoSigno.Signo, new Vector3(0f, 2.40f, 1.02f));
            PuntoDeElemento pCosa = AnadirPunto(cosa.gameObject, "cosa-dudar", TipoElementoSigno.Cosa, new Vector3(0f, 1.25f, 0.52f));
            PuntoDeElemento pIzq = AnadirPunto(candIzq.gameObject, "persona-dudar-izq", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));
            PuntoDeElemento pDer = AnadirPunto(candDer.gameObject, "persona-dudar-der", TipoElementoSigno.Persona, new Vector3(0f, 1.45f, 0f));

            var enc = st.gameObject.AddComponent<SignoEncuadrable>();
            enc.Preparar(new[] { letrero, cosa, candIzq.transform, candDer.transform, sopFormas },
                new Vector3(0f, 0f, 4.8f), 5.2f, new Vector3(0f, -0.02f, 1f), 42f, 0.08f);

            var enEscena = st.gameObject.AddComponent<SignoEnEscena>();
            enEscena.Preparar(datos, new[] { pSigno, pCosa, pIzq, pDer },
                new[]
                {
                    new VarianteVisualDeUso { idPersona = "persona-dudar-izq", zona = zonaIzq, visualRehecho = rehechoIzq.gameObject, habitante = candIzq },
                    new VarianteVisualDeUso { idPersona = "persona-dudar-der", zona = zonaDer, visualRehecho = rehechoDer.gameObject, habitante = candDer },
                },
                sopFormas, sopAbs, letrero: letrero);
            enEscena.PrepararDudar(sopExtremo, new[]
            {
                new CandidatoDudarEnEscena { idPersona = "persona-dudar-izq", lado = -1, habitante = candIzq },
                new CandidatoDudarEnEscena { idPersona = "persona-dudar-der", lado = 1, habitante = candDer },
            });
        }

        // ---- Utilidades de volumen ----

        static Transform Estacion(Transform raiz, string nombre, Vector3 posicion, MaterialesBase m)
        {
            Transform st = MaterialesBase.Contenedor(nombre, raiz);
            st.SetPositionAndRotation(posicion, Quaternion.Euler(0f, 90f, 0f));
            MaterialesBase.Caja("Zocalo", st, 0f, 0.08f, 0.5f, 6.2f, 0.16f, 3.0f, m.Claro, false);
            MaterialesBase.Caja("MuroTrasero", st, 0f, 1.75f, -0.95f, 5.6f, 3.5f, 0.25f, m.Medio, false);
            return st;
        }

        static Transform CrearHuellaVolumen(Transform padre, string nombre, Vector3 pos, MaterialesBase m)
        {
            Transform h = MaterialesBase.Contenedor(nombre, padre);
            h.localPosition = pos;
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "ManchaA", h, new Vector3(-0.12f, 0f, 0f), new Vector3(0.42f, 0.05f, 0.26f), m.Tinta, false);
            MaterialesBase.Pieza(PrimitiveType.Cylinder, "ManchaB", h, new Vector3(0.18f, 0f, 0.10f), new Vector3(0.28f, 0.05f, 0.20f), m.Oscuro, false);
            return h;
        }

        static HabitanteEnEscena CrearHabitanteVolumen(
            Transform padre, string nombre, string idPersona,
            Vector3 posPose, float giroPose, Vector3 posPropia, float giroPropio, MaterialesBase m)
        {
            // Silueta neutra de grisalla teñida con la paleta; nunca esfera oscura con ojos blancos.
            Transform h = MaterialesBase.Contenedor(nombre, padre);
            h.localPosition = posPose;
            h.localRotation = Quaternion.Euler(0f, giroPose, 0f);
            MaterialesBase.Pieza(PrimitiveType.Capsule, "Cuerpo", h, new Vector3(0f, 0.92f, 0f), new Vector3(0.54f, 0.84f, 0.48f), m.Ropa, false);
            MaterialesBase.Pieza(PrimitiveType.Sphere, "Cabeza", h, new Vector3(0f, 1.92f, 0f), new Vector3(0.40f, 0.46f, 0.40f), m.Piel, false);
            var comp = h.gameObject.AddComponent<HabitanteEnEscena>();
            comp.Preparar(idPersona, posPose, giroPose, posPropia, giroPropio);
            return comp;
        }

        static (Transform sopFormas, Transform sopAbs) CrearSoportes(Transform padre, Vector3 posFormas, Vector3 tamFormas)
        {
            Transform sopFormas = MaterialesBase.Contenedor("SoporteFormas", padre);
            sopFormas.localPosition = posFormas;
            sopFormas.gameObject.AddComponent<VolumenDeEncuadre>().Preparar(tamFormas, new Vector3(0f, 0f, 0.10f));
            Transform sopAbs = MaterialesBase.Contenedor("SoporteAbsorcion", padre);
            sopAbs.localPosition = posFormas + new Vector3(0f, -0.58f, 0.08f);
            return (sopFormas, sopAbs);
        }

        static PuntoDeElemento AnadirPunto(GameObject go, string id, TipoElementoSigno tipo, Vector3 anclaLocal, float escala = 0.18f)
        {
            var p = go.AddComponent<PuntoDeElemento>();
            p.Preparar(id, tipo, anclaLocal, escala);
            return p;
        }

        static void ConfigurarAmbiente()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.76f, 0.76f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 360f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.skybox = MaterialesBase.Cargar("Cielo", "PortSemblant/CieloGrisalla");
        }
    }
}
