using System;
using System.Collections.Generic;
using System.Linq;
using PortSemblant.Datos;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Juego;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Orquesta la construcción de la escena base, el muelle y todos los mundos registrados en <c>Editor/Mundos/</c>.
    /// No contiene geometría ni datos propios de ningún mundo: solo descubre e invoca cada <see cref="IConstructorDeMundo"/>.
    /// </summary>
    public static class ConstruirEscenas
    {
        public const string Carpeta = MaterialesBase.CarpetaEscenas;
        public const float InicioMercado = ConstruirMundo1.InicioMercado;
        public const float FinMercado = ConstruirMundo1.FinMercado;
        public static readonly Vector3 Llegada = new(0f, 0.05f, -56f);

        [MenuItem("Port-Semblant/2. Reconstruir escenas de prueba")]
        public static void Ejecutar()
        {
            Compilar.IncluirShadersBuscadosPorNombre();
            var materiales = new MaterialesBase();
            FabricaDeModelos.PrepararMaterialesCompartidos();

            ConstruirMuelle.Ejecutar(materiales);
            // Escena de prueba del banco de verbos: se mantiene fuera de Build Settings y de CargadorDeZonas.
            ConstruirBancoDeVerbos.Ejecutar(materiales);

            var constructores = DescubrirConstructoresDeMundos();
            var datosDeMundos = new List<DatosDeMundo>(constructores.Count);
            var escenasMundos = new List<string>(constructores.Count);

            foreach (IConstructorDeMundo constructor in constructores)
            {
                DatosDeMundo datos = constructor.Construir(materiales);
                if (datos) datosDeMundos.Add(datos);
                if (!string.IsNullOrWhiteSpace(constructor.NombreEscena))
                    escenasMundos.Add(constructor.NombreEscena);
            }

            // Al arrancar solo se cargan el muelle y el primer mundo; los siguientes se cargan en cadena al cruzar su salida.
            var escenasIniciales = new List<string> { "Muelle" };
            if (escenasMundos.Count > 0) escenasIniciales.Add(escenasMundos[0]);

            Base(datosDeMundos.ToArray(), escenasIniciales.ToArray());
            MontarYGuardarSonido(escenasIniciales, escenasMundos);

            var escenasBuild = new List<EditorBuildSettingsScene>
            {
                new(Carpeta + "Base.unity", true),
                new(Carpeta + "Muelle.unity", true),
            };
            foreach (string nombre in escenasMundos)
                escenasBuild.Add(new EditorBuildSettingsScene(Carpeta + nombre + ".unity", true));

            EditorBuildSettings.scenes = escenasBuild.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Port-Semblant] Escenas reconstruidas ({datosDeMundos.Count} mundo(s)) con sonido montado.");
        }

        static void MontarYGuardarSonido(List<string> escenasAditivas, List<string> escenasMundos)
        {
            ConstruirSonido.ConfigurarImportacion();
            ConstruirSonidoMundos.ConfigurarImportacion();
            ConstruirMusica.ConfigurarImportacion();
            ConstruirSonidoMundos.CrearOActualizarDatos();

            foreach (string nombre in escenasMundos)
            {
                if (!ConstruirSonidoMundos.EsEscenaDeMundoExtendido(nombre)) continue;
                Scene escenaMundo = EditorSceneManager.OpenScene(Carpeta + nombre + ".unity", OpenSceneMode.Single);
                ConstruirSonidoMundos.MontarMundoEnEscena(escenaMundo);
                EditorSceneManager.SaveScene(escenaMundo);
            }

            if (escenasMundos.Contains("Regreso"))
            {
                Scene escenaRegreso = EditorSceneManager.OpenScene(Carpeta + "Regreso.unity", OpenSceneMode.Single);
                ConstruirSonidoMundos.MontarRegresoEnEscena(escenaRegreso);
                EditorSceneManager.SaveScene(escenaRegreso);
            }

            Scene baseEscena = EditorSceneManager.OpenScene(Carpeta + "Base.unity", OpenSceneMode.Single);
            var abiertas = new List<Scene> { baseEscena };
            foreach (string nombre in escenasAditivas)
                abiertas.Add(EditorSceneManager.OpenScene(Carpeta + nombre + ".unity", OpenSceneMode.Additive));

            ConstruirSonido.MontarSonido();
            ConstruirSonidoMundos.MontarBase(baseEscena);
            ConstruirMusica.MontarBase(baseEscena);

            foreach (Scene s in abiertas)
            {
                if (s.name == "Mercado")
                    ConstruirSonidoMundos.MontarMercadoSeleccion(s);
                if (s.name == "Base" || s.name == "Muelle" || s.name == "Mercado")
                    EditorSceneManager.SaveScene(s);
            }
        }

        static List<IConstructorDeMundo> DescubrirConstructoresDeMundos()
        {
            return TypeCache.GetTypesDerivedFrom<IConstructorDeMundo>()
                .Where(t => !t.IsAbstract && !t.IsInterface)
                .Select(t => (IConstructorDeMundo)Activator.CreateInstance(t))
                .OrderBy(c => c.Orden)
                .ToList();
        }

        static void Base(DatosDeMundo[] mundos, string[] escenasAditivas)
        {
            Scene escena = MaterialesBase.NuevaEscena();

            var sol = new GameObject("Luz del amanecer").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.48f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.Euler(10f, -72f, 0f);
            Ambiente();

            var figura = (GameObject)PrefabUtility.InstantiatePrefab(ConstruirFigura.Ejecutar(), escena);
            figura.transform.position = Llegada;

            sol.gameObject.AddComponent<HoraDelDia>().Preparar(sol, figura.transform);

            var camara = new GameObject("Cámara") { tag = "MainCamera" };
            var cam = camara.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.farClipPlane = 560f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camara.AddComponent<AudioListener>();
            camara.transform.position = Llegada + new Vector3(0f, 3.4f, -7.5f);

            var movimiento = figura.GetComponent<MovimientoFigura>();
            var eterea = figura.GetComponent<FiguraEterea>();
            var camCompuesta = camara.AddComponent<CamaraCompuesta>();
            camCompuesta.Preparar(figura.transform, movimiento, ModoCamara.ConMargen);
            movimiento.Camara = camara.transform;

            new GameObject("Grisalla").AddComponent<Grisalla>().Variantes = ConstruirGrisalla.Ejecutar();

            var zonas = new GameObject("Zonas");
            var cargador = zonas.AddComponent<CargadorDeZonas>();
            cargador.Zonas = escenasAditivas;
            zonas.AddComponent<EsperaDeZonas>().Preparar(cargador, movimiento);

            var gestor = new GameObject("Gestor de mundo").AddComponent<GestorDeMundo>();
            gestor.Preparar(mundos, cargador, camCompuesta, eterea, movimiento, Llegada);

            MaterialesBase.GuardarEscena(escena, "Base");
        }

        static void Ambiente()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.42f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.74f, 0.74f);
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 460f;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.skybox = MaterialesBase.Cargar("Cielo", "PortSemblant/CieloGrisalla");
        }
    }
}
