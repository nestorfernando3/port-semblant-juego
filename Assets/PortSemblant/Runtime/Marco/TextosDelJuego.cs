using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Marco
{
    public enum IdiomaJuego
    {
        Espanol = 0,
        Frances = 1,
        Ingles = 2,
    }

    [Serializable]
    public sealed class EntradaTexto
    {
        public string clave;
        public string valor;
    }

    [Serializable]
    public sealed class ArchivoDeIdioma
    {
        public string idioma;
        public string nombrePropio;
        // Nota sobre el estado de la traducción; nunca se muestra en pantalla.
        public string notaInterna;
        public EntradaTexto[] entradas = Array.Empty<EntradaTexto>();
    }

    /// <summary>
    /// Carga un único archivo JSON por idioma desde <c>Resources/Textos/</c>.
    /// Solo afecta a la interfaz y créditos; los letreros pintados e impresos de la ciudad nunca cambian.
    /// </summary>
    public static class TextosDelJuego
    {
        const string PrefijoRecursos = "Textos/";

        static readonly Dictionary<IdiomaJuego, Dictionary<string, string>> tablas = new();
        static readonly Dictionary<IdiomaJuego, ArchivoDeIdioma> archivos = new();

        static IdiomaJuego idiomaActual = IdiomaJuego.Espanol;

        public static event Action<IdiomaJuego> AlCambiarIdioma;

        public static IdiomaJuego IdiomaActual
        {
            get => idiomaActual;
            set
            {
                if (idiomaActual == value && tablas.ContainsKey(value)) return;
                idiomaActual = value;
                AsegurarCargado(value);
                AlCambiarIdioma?.Invoke(idiomaActual);
            }
        }

        public static string Codigo(IdiomaJuego idioma) => idioma switch
        {
            IdiomaJuego.Frances => "fr",
            IdiomaJuego.Ingles => "en",
            _ => "es",
        };

        public static IdiomaJuego DesdeCodigo(string codigo) => codigo switch
        {
            "fr" => IdiomaJuego.Frances,
            "en" => IdiomaJuego.Ingles,
            _ => IdiomaJuego.Espanol,
        };

        public static string Obtener(string clave) => Obtener(idiomaActual, clave);

        public static string Obtener(IdiomaJuego idioma, string clave)
        {
            if (string.IsNullOrEmpty(clave)) return string.Empty;
            Dictionary<string, string> tabla = AsegurarCargado(idioma);
            if (tabla.TryGetValue(clave, out string valor)) return valor;

            if (idioma != IdiomaJuego.Espanol)
            {
                Dictionary<string, string> respaldo = AsegurarCargado(IdiomaJuego.Espanol);
                if (respaldo.TryGetValue(clave, out string valorEs)) return valorEs;
            }
            return clave;
        }

        public static string Formatear(string clave, params object[] argumentos)
        {
            string plantilla = Obtener(clave);
            if (argumentos == null || argumentos.Length == 0) return plantilla;
            try
            {
                return string.Format(plantilla, argumentos);
            }
            catch (FormatException)
            {
                return plantilla;
            }
        }

        public static ArchivoDeIdioma CargarArchivo(IdiomaJuego idioma)
        {
            AsegurarCargado(idioma);
            return archivos.TryGetValue(idioma, out ArchivoDeIdioma a) ? a : null;
        }

        public static IReadOnlyDictionary<string, string> ObtenerTabla(IdiomaJuego idioma) =>
            AsegurarCargado(idioma);

        public static void LimpiarCache()
        {
            tablas.Clear();
            archivos.Clear();
        }

        static Dictionary<string, string> AsegurarCargado(IdiomaJuego idioma)
        {
            if (tablas.TryGetValue(idioma, out Dictionary<string, string> existente))
                return existente;

            var tabla = new Dictionary<string, string>(StringComparer.Ordinal);
            string ruta = PrefijoRecursos + Codigo(idioma);
            TextAsset recurso = Resources.Load<TextAsset>(ruta);
            if (recurso != null && !string.IsNullOrWhiteSpace(recurso.text))
            {
                ArchivoDeIdioma archivo = JsonUtility.FromJson<ArchivoDeIdioma>(recurso.text);
                if (archivo != null)
                {
                    archivos[idioma] = archivo;
                    if (archivo.entradas != null)
                    {
                        for (int i = 0; i < archivo.entradas.Length; i++)
                        {
                            EntradaTexto e = archivo.entradas[i];
                            if (e == null || string.IsNullOrWhiteSpace(e.clave)) continue;
                            tabla[e.clave] = e.valor ?? string.Empty;
                        }
                    }
                }
            }
            else
            {
                Debug.LogWarning("[Port-Semblant] Falta el archivo de idioma en Resources/" + ruta + ".json");
            }

            tablas[idioma] = tabla;
            return tabla;
        }
    }
}
