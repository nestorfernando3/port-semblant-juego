using System;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion
{
    /// <summary>Configura la importación de la partitura y la monta en Base. Las piezas que comparten lugar se turnan.</summary>
    public static class ConstruirMusica
    {
        public const string Carpeta = "Assets/PortSemblant/Musica/";

        public static readonly (int Lugar, string Nombre, float Volumen)[] Piezas =
        {
            (0, "musica_0_muelle", 0.55f),
            (1, "musica_1_mercado", 0.50f),
            (1, "musica_1_mercado_b_millo", 0.50f),
            (2, "musica_2_almacenes", 0.50f),
            (3, "musica_3_pasaje", 0.50f),
            (4, "musica_4_ciudad_alta", 0.50f),
            (5, "musica_5_barrio_viejo", 0.50f),
            (5, "musica_5_barrio_viejo_b_banda", 0.50f),
            (6, "musica_6_regreso", 0.55f),
        };

        /// <summary>Vuelve a montar solo la música, sin regenerar las escenas.</summary>
        public static void Ejecutar()
        {
            AssetDatabase.Refresh();
            ConfigurarImportacion();
            Scene escena = EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            MontarBase(escena);
            if (!EditorSceneManager.SaveScene(escena)) throw new InvalidOperationException("No se pudo guardar Base.");
        }

        public static void ConfigurarImportacion()
        {
            foreach ((int _, string nombre, float _) in Piezas)
            {
                var imp = AssetImporter.GetAtPath(Ruta(nombre)) as AudioImporter;
                if (!imp) throw new InvalidOperationException($"Falta la pieza de música: {Ruta(nombre)}");

                AudioImporterSampleSettings a = imp.defaultSampleSettings;
                if (!imp.forceToMono && a.loadType == AudioClipLoadType.Streaming
                    && a.compressionFormat == AudioCompressionFormat.Vorbis && Mathf.Approximately(a.quality, 0.8f))
                    continue;

                imp.forceToMono = false;
                a.loadType = AudioClipLoadType.Streaming;
                a.compressionFormat = AudioCompressionFormat.Vorbis;
                a.quality = 0.8f;
                imp.defaultSampleSettings = a;
                imp.SaveAndReimport();
            }
        }

        public static void MontarBase(Scene escena)
        {
            GameObject ciudad = null;
            Transform figura = null;
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                if (raiz.name == "Sonido · Ciudad") ciudad = raiz;
                var mov = raiz.GetComponentInChildren<MovimientoFigura>(true);
                if (mov) figura = mov.transform;
            }
            if (!ciudad) throw new InvalidOperationException("Monta antes el sonido de la ciudad en Base.");

            Transform previo = ciudad.transform.Find("Música · Ciudad");
            GameObject nodo = previo ? previo.gameObject : new GameObject("Música · Ciudad");
            nodo.transform.SetParent(ciudad.transform, false);
            if (!nodo.TryGetComponent(out MusicaDeLaCiudad musica)) musica = nodo.AddComponent<MusicaDeLaCiudad>();

            var piezas = new MusicaDeLaCiudad.PiezaDeLugar[Piezas.Length];
            for (int i = 0; i < Piezas.Length; i++)
            {
                piezas[i] = new MusicaDeLaCiudad.PiezaDeLugar
                {
                    lugar = Piezas[i].Lugar,
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Ruta(Piezas[i].Nombre)),
                    volumen = Piezas[i].Volumen,
                };
            }
            musica.Preparar(piezas, figura);
            EditorUtility.SetDirty(musica);
        }

        static string Ruta(string nombre) => Carpeta + nombre + ".ogg";
    }
}
