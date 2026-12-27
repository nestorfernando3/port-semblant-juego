using System;
using System.Collections.Generic;
using System.Linq;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Configura la importación de los WAV en Assets/PortSemblant/Sonido/ y monta el sonido
    /// sobre las escenas ya abiertas, sin guardarlas ni modificar ConstruirEscenas.
    /// </summary>
    public static class ConstruirSonido
    {
        public const string Carpeta = "Assets/PortSemblant/Sonido/";

        static readonly string[] NombresCandidatas =
        {
            "simulacro_a_vitrina",
            "simulacro_b_altavoz",
            "simulacro_c_espejo",
        };

        static readonly int[] FamiliasPuesto = { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2 };

        [MenuItem("Port-Semblant/4. Configurar importación de sonido")]
        public static void ConfigurarImportacion()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { Carpeta.TrimEnd('/') });
            int actualizados = 0;
            foreach (string guid in guids)
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(ruta) as AudioImporter;
                if (!imp) continue;

                // PCM sin compresión con pérdida evita artefactos de marco en cortes exactos de bucle.
                var ajustes = imp.defaultSampleSettings;
                bool cambia = !imp.forceToMono
                    || imp.loadInBackground
                    || ajustes.loadType != AudioClipLoadType.DecompressOnLoad
                    || ajustes.compressionFormat != AudioCompressionFormat.PCM
                    || ajustes.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate
                    || !ajustes.preloadAudioData;

                if (!cambia) continue;
                imp.forceToMono = true;
                imp.loadInBackground = false;
                ajustes.loadType = AudioClipLoadType.DecompressOnLoad;
                ajustes.compressionFormat = AudioCompressionFormat.PCM;
                ajustes.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                ajustes.preloadAudioData = true;
                imp.defaultSampleSettings = ajustes;
                imp.SaveAndReimport();
                actualizados++;
            }
            Debug.Log($"[Port-Semblant] Importación de sonido revisada ({guids.Length} clips, {actualizados} actualizados).");
        }

        /// <summary>
        /// Coloca todos los componentes de sonido sobre las escenas ya abiertas, sin guardarlas.
        /// Seguro de invocar varias veces: actualiza los objetos propios sin duplicarlos.
        /// </summary>
        [MenuItem("Port-Semblant/5. Montar sonido en escenas abiertas")]
        public static void MontarSonido()
        {
            AudioClip[] candidatas = NombresCandidatas.Select(Cargar).ToArray();
            AudioClip ambMuelle = Cargar("ambiente_muelle");
            AudioClip ambMercado = Cargar("ambiente_mercado");
            AudioClip[] pasosMadera = CargarSerie("paso_madera_", 4);
            AudioClip[] pasosPiedra = CargarSerie("paso_piedra_", 4);
            AudioClip ruptura = Cargar("trazo_ruptura");
            AudioClip trazo = Cargar("trazo_tinta_agua");
            AudioClip[] vivoSecador = CargarBanco("vivo_secador_", "cuerda", "viento", "madera");
            AudioClip[] vivoPescador = CargarBanco("vivo_pescador_", "agua", "red", "casco");

            int puestosMontados = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene escena = SceneManager.GetSceneAt(i);
                if (!escena.isLoaded) continue;

                if (escena.name == "Base")
                    MontarBase(escena, candidatas, ambMuelle, ambMercado, pasosMadera, pasosPiedra);
                else if (escena.name == "Mercado")
                    puestosMontados += MontarMercado(escena, candidatas, ruptura, trazo, vivoSecador, vivoPescador);
            }

            Debug.Log($"[Port-Semblant] Sonido montado sin guardar escenas ({puestosMontados} puestos).");
        }

        static void MontarBase(
            Scene escena,
            AudioClip[] candidatas,
            AudioClip ambMuelle,
            AudioClip ambMercado,
            AudioClip[] pasosMadera,
            AudioClip[] pasosPiedra)
        {
            Transform figura = BuscarFigura(escena);
            if (figura)
            {
                var pasos = ObtenerOAgregar<PasosFigura>(figura.gameObject);
                pasos.Preparar(pasosMadera, pasosPiedra);
            }

            GameObject ciudad = BuscarOCrearRaiz(escena, "Sonido · Ciudad");
            var ambiente = ObtenerOAgregar<AmbienteCiudad>(ciudad);
            ambiente.Preparar(ambMuelle, ambMercado, figura);

            GameObject avisoGo = BuscarOCrearHijo(ciudad.transform, "Aviso · Simulacro");
            var aviso = ObtenerOAgregar<AvisoSimulacro>(avisoGo);
            aviso.Preparar(candidatas, CandidataSimulacro.Altavoz);
        }

        static int MontarMercado(
            Scene escena,
            AudioClip[] candidatas,
            AudioClip ruptura,
            AudioClip trazo,
            AudioClip[] vivoSecador,
            AudioClip[] vivoPescador)
        {
            int total = 0;
            var puestos = new List<Transform>();
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Puesto: ", StringComparison.Ordinal))
                        puestos.Add(t);
            }

            foreach (Transform puesto in puestos)
            {
                GameObject nodo = BuscarOCrearHijo(puesto, "Sonido · Puesto");
                nodo.transform.localPosition = new Vector3(0f, 2.55f, 1.75f);

                var sim = ObtenerOAgregar<SonidoSimulacro>(nodo);
                sim.Preparar(candidatas, CandidataSimulacro.Altavoz);

                ZonaDeColor[] zonas = puesto.GetComponentsInChildren<ZonaDeColor>(true);
                if (zonas.Length > 0)
                {
                    var enlaces = new List<SonidoPuesto.EnlaceZona>();
                    for (int z = 0; z < zonas.Length; z++)
                    {
                        ZonaDeColor zona = zonas[z];
                        string nombreZona = zona.name.ToLowerInvariant();
                        bool esPescador = nombreZona.Contains("quien lo pesca")
                            || (!nombreZona.Contains("seca") && nombreZona.Contains("pesca"));
                        TipoPuestoVivo tipo = esPescador ? TipoPuestoVivo.Pescador : TipoPuestoVivo.Secador;
                        AudioClip[] banco = esPescador ? vivoPescador : vivoSecador;
                        int semilla = esPescador ? 202 : 101;

                        GameObject vivoGo = BuscarOCrearHijo(nodo.transform, esPescador ? "Vivo · Pescador" : "Vivo · Secador");
                        vivoGo.transform.position = zona.transform.position;
                        var vivo = ObtenerOAgregar<SonidoVivoPuesto>(vivoGo);
                        vivo.Preparar(tipo, banco, FamiliasPuesto, semilla);
                        enlaces.Add(new SonidoPuesto.EnlaceZona { Zona = zona, Vivo = vivo });
                    }

                    GameObject trazoGo = BuscarOCrearHijo(nodo.transform, "Trazo · Tinta y agua");
                    trazoGo.transform.localPosition = Vector3.zero;
                    var fuenteTrazo = ObtenerOAgregar<AudioSource>(trazoGo);
                    var gestor = ObtenerOAgregar<SonidoPuesto>(nodo);
                    gestor.Preparar(sim, fuenteTrazo, ruptura, trazo, enlaces.ToArray());
                }
                total++;
            }
            return total;
        }

        static Transform BuscarFigura(Scene escena)
        {
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                var mov = raiz.GetComponentInChildren<MovimientoFigura>(true);
                if (mov) return mov.transform;
                var et = raiz.GetComponentInChildren<FiguraEterea>(true);
                if (et) return et.transform;
            }
            return null;
        }

        static GameObject BuscarOCrearRaiz(Scene escena, string nombre)
        {
            foreach (GameObject raiz in escena.GetRootGameObjects())
                if (raiz.name == nombre) return raiz;
            var go = new GameObject(nombre);
            SceneManager.MoveGameObjectToScene(go, escena);
            return go;
        }

        static GameObject BuscarOCrearHijo(Transform padre, string nombre)
        {
            Transform previo = padre.Find(nombre);
            if (previo) return previo.gameObject;
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            return go;
        }

        static T ObtenerOAgregar<T>(GameObject go) where T : Component =>
            go.GetComponent<T>() ? go.GetComponent<T>() : go.AddComponent<T>();

        static AudioClip Cargar(string nombre)
        {
            string ruta = Carpeta + nombre + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
            if (!clip) throw new InvalidOperationException($"Falta el recurso de sonido: {ruta}");
            return clip;
        }

        static AudioClip[] CargarSerie(string prefijo, int cantidad)
        {
            var clips = new AudioClip[cantidad];
            for (int i = 0; i < cantidad; i++) clips[i] = Cargar($"{prefijo}{i + 1:00}");
            return clips;
        }

        static AudioClip[] CargarBanco(string prefijo, params string[] familias)
        {
            var lista = new List<AudioClip>(familias.Length * 4);
            foreach (string fam in familias)
                lista.AddRange(CargarSerie($"{prefijo}{fam}_", 4));
            return lista.ToArray();
        }
    }
}
