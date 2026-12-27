using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using PortSemblant.Edicion;
using PortSemblant.Marco;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de cierre de la versión candidata: integridad de ASSETS.csv (sin rutas inexistentes ni recursos
    /// sin registrar), configuración de aplicación (nombre, versión 1.0.0 e icono de círculo abierto),
    /// y coherencia de créditos y textos en los tres idiomas.
    /// </summary>
    public sealed class PruebasCierre
    {
        static readonly string[] CarpetasDeRecursos = { "Assets", "Referencias", "Estudios", "Tools" };

        [Test]
        public void AssetsCsvCompletoSinRutasInexistentesNiRecursosSinRegistrar()
        {
            string raiz = Directory.GetCurrentDirectory();
            string rutaCsv = Path.Combine(raiz, "ASSETS.csv");
            Assert.That(File.Exists(rutaCsv), Is.True, "Falta ASSETS.csv en la raíz del proyecto.");

            string[] lineas = File.ReadAllLines(rutaCsv, Encoding.UTF8);
            Assert.That(lineas.Length, Is.GreaterThan(1), "ASSETS.csv no puede estar vacío.");

            string[] cabecera = DividirFilaCsv(lineas[0]);
            Assert.That(cabecera, Is.EqualTo(new[]
            {
                "archivo", "autor", "herramienta", "ia_generativa", "licencia", "cambios_manuales", "fecha",
            }));

            var rutasRegistradas = new HashSet<string>(StringComparer.Ordinal);
            var cubiertos = new HashSet<string>(StringComparer.Ordinal);
            var patronesSinCoincidencia = new List<string>();

            for (int i = 1; i < lineas.Length; i++)
            {
                string linea = lineas[i];
                Assert.That(string.IsNullOrWhiteSpace(linea), Is.False, $"Línea en blanco en ASSETS.csv:{i + 1}.");

                string[] cols = DividirFilaCsv(linea);
                Assert.That(cols.Length, Is.EqualTo(cabecera.Length),
                    $"Número incorrecto de columnas en ASSETS.csv:{i + 1} ({cols.Length} en vez de {cabecera.Length}).");

                for (int c = 0; c < cols.Length; c++)
                    Assert.That(string.IsNullOrWhiteSpace(cols[c]), Is.False,
                        $"Campo vacío '{cabecera[c]}' en ASSETS.csv:{i + 1}.");

                string patron = cols[0].Trim().Replace('\\', '/');
                Assert.That(rutasRegistradas.Add(patron), Is.True,
                    $"Entrada duplicada '{patron}' en ASSETS.csv:{i + 1}.");

                List<string> coincidencias = ResolverPatron(raiz, patron);
                if (coincidencias.Count == 0)
                    patronesSinCoincidencia.Add($"{patron} (línea {i + 1})");
                else
                    for (int k = 0; k < coincidencias.Count; k++)
                        cubiertos.Add(coincidencias[k]);
            }

            Assert.That(patronesSinCoincidencia, Is.Empty,
                "ASSETS.csv contiene rutas inexistentes o sin archivos: " + string.Join(", ", patronesSinCoincidencia));

            var sinRegistrar = new List<string>();
            for (int i = 0; i < CarpetasDeRecursos.Length; i++)
            {
                string carpeta = Path.Combine(raiz, CarpetasDeRecursos[i]);
                if (!Directory.Exists(carpeta)) continue;

                foreach (string archivo in Directory.EnumerateFiles(carpeta, "*", SearchOption.AllDirectories))
                {
                    if (DebeIgnorarArchivo(archivo)) continue;
                    string relativo = NormalizarRelativo(raiz, archivo);
                    if (!cubiertos.Contains(relativo))
                        sinRegistrar.Add(relativo);
                }
            }

            sinRegistrar.Sort(StringComparer.Ordinal);
            Assert.That(sinRegistrar, Is.Empty,
                $"Hay {sinRegistrar.Count} recurso(s) sin registrar en ASSETS.csv (primeros 20): " +
                string.Join(", ", sinRegistrar.Take(20)));
        }

        [Test]
        public void AplicacionTieneNombreVersion100EIconoDeCirculoAbierto()
        {
            Assert.That(PlayerSettings.productName, Is.EqualTo(ConstruirIcono.NombreAplicacion));
            Assert.That(PlayerSettings.bundleVersion, Is.EqualTo(ConstruirIcono.VersionAplicacion));
            Assert.That(File.Exists(ConstruirIcono.RutaIcono), Is.True,
                "Debe existir el icono generado en " + ConstruirIcono.RutaIcono);

            Texture2D tex = ConstruirIcono.GenerarTextura(256);
            try
            {
                Assert.That(tex.width, Is.EqualTo(256));
                Assert.That(tex.height, Is.EqualTo(256));

                // Comprueba que el círculo de la cabeza tiene tinta oscura arriba, izquierda y derecha,
                // y permanece abierto (papel claro) en la parte inferior.
                float lumArriba = LuminanciaEnAngulo(tex, 90f);
                float lumIzq = LuminanciaEnAngulo(tex, 180f);
                float lumDer = LuminanciaEnAngulo(tex, 0f);
                float lumApertura = LuminanciaEnAngulo(tex, ConstruirIcono.AnguloAperturaGrados);
                float lumInterior = LuminanciaEnUv(tex, ConstruirIcono.CentroCabezaUv);

                Assert.That(lumArriba, Is.LessThan(0.30f), "El arco superior del círculo debe llevar tinta oscura.");
                Assert.That(lumIzq, Is.LessThan(0.35f), "El arco izquierdo del círculo debe llevar tinta oscura.");
                Assert.That(lumDer, Is.LessThan(0.35f), "El arco derecho del círculo debe llevar tinta oscura.");
                Assert.That(lumApertura, Is.GreaterThan(0.75f), "La apertura inferior del círculo nunca debe cerrarse.");
                Assert.That(lumInterior, Is.GreaterThan(0.85f), "El interior de la cabeza debe conservar el papel claro.");
            }
            finally
            {
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void TextosDeCierreYCreditosCubrenRecursosEIaSinRestos()
        {
            TextosDelJuego.LimpiarCache();
            IdiomaJuego[] idiomas = { IdiomaJuego.Espanol, IdiomaJuego.Frances, IdiomaJuego.Ingles };

            foreach (IdiomaJuego idioma in idiomas)
            {
                IReadOnlyDictionary<string, string> tabla = TextosDelJuego.ObtenerTabla(idioma);
                Assert.That(tabla.ContainsKey("titulo.empezar"), Is.True, $"Falta titulo.empezar en {idioma}.");
                Assert.That(tabla.ContainsKey("titulo.empezar_nuevo"), Is.True, $"Falta titulo.empezar_nuevo en {idioma}.");
                Assert.That(tabla.ContainsKey("aviso.simulacro"), Is.False,
                    $"aviso.simulacro es un resto retirado y no debe figurar en {idioma}.");

                Assert.That(tabla["creditos.dibujo"], Does.Contain("Krita").And.Contain("Rebelle"));
                Assert.That(tabla["creditos.herramientas"], Does.Contain("Unity").And.Contain("Blender").And.Contain("Python").And.Contain("Lato"));
                Assert.That(tabla["creditos.ia_codigo"], Does.Contain("Antigravity").And.Contain("Claude").And.Contain("Codex"));
                Assert.That(tabla["creditos.ia_imagen"], Does.Contain("Nano Banana"));
            }

            Assert.That(TextosDelJuego.Obtener(IdiomaJuego.Espanol, "titulo.empezar"), Is.EqualTo("Empezar"));
            Assert.That(TextosDelJuego.Obtener(IdiomaJuego.Espanol, "controles.tecla.leftStick"), Does.Not.Contain("Stick"));
        }

        static float LuminanciaEnAngulo(Texture2D tex, float anguloGrados)
        {
            float rad = anguloGrados * Mathf.Deg2Rad;
            Vector2 uv = ConstruirIcono.CentroCabezaUv + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * ConstruirIcono.RadioCabezaUv;
            return LuminanciaEnUv(tex, uv);
        }

        static float LuminanciaEnUv(Texture2D tex, Vector2 uv)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(uv.x * (tex.width - 1)), 0, tex.width - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(uv.y * (tex.height - 1)), 0, tex.height - 1);
            Color c = tex.GetPixel(x, y);
            return c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
        }

        static List<string> ResolverPatron(string raiz, string patron)
        {
            var resultado = new List<string>();
            if (!patron.Contains('*') && !patron.Contains('?'))
            {
                string rutaAbs = Path.Combine(raiz, patron);
                if (File.Exists(rutaAbs) && !DebeIgnorarArchivo(rutaAbs))
                    resultado.Add(NormalizarRelativo(raiz, rutaAbs));
                else if (Directory.Exists(rutaAbs))
                    RecogerTodosEnDirectorio(raiz, rutaAbs, resultado);
                return resultado;
            }

            string dirRel = Path.GetDirectoryName(patron)?.Replace('\\', '/') ?? string.Empty;
            string mascara = Path.GetFileName(patron);
            string dirAbs = string.IsNullOrEmpty(dirRel) ? raiz : Path.Combine(raiz, dirRel);
            if (!Directory.Exists(dirAbs)) return resultado;

            foreach (string archivo in Directory.EnumerateFiles(dirAbs, mascara, SearchOption.TopDirectoryOnly))
            {
                if (!DebeIgnorarArchivo(archivo))
                    resultado.Add(NormalizarRelativo(raiz, archivo));
            }

            if (mascara == "*")
            {
                foreach (string subDir in Directory.EnumerateDirectories(dirAbs, "*", SearchOption.TopDirectoryOnly))
                {
                    string nombreSub = Path.GetFileName(subDir);
                    if (nombreSub == "__pycache__") continue;
                    RecogerTodosEnDirectorio(raiz, subDir, resultado);
                }
            }

            return resultado;
        }

        static void RecogerTodosEnDirectorio(string raiz, string dirAbs, List<string> destino)
        {
            foreach (string archivo in Directory.EnumerateFiles(dirAbs, "*", SearchOption.AllDirectories))
                if (!DebeIgnorarArchivo(archivo))
                    destino.Add(NormalizarRelativo(raiz, archivo));
        }

        static bool DebeIgnorarArchivo(string ruta)
        {
            string nombre = Path.GetFileName(ruta);
            if (nombre.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) return true;
            if (nombre == ".DS_Store" || nombre == ".gitkeep") return true;
            string norm = ruta.Replace('\\', '/');
            if (norm.Contains("/__pycache__/")) return true;
            return false;
        }

        static string NormalizarRelativo(string raiz, string rutaAbs) =>
            Path.GetRelativePath(raiz, rutaAbs).Replace('\\', '/');

        static string[] DividirFilaCsv(string linea)
        {
            var campos = new List<string>();
            var actual = new StringBuilder();
            bool enComillas = false;

            for (int i = 0; i < linea.Length; i++)
            {
                char ch = linea[i];
                if (enComillas)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < linea.Length && linea[i + 1] == '"')
                        {
                            actual.Append('"');
                            i++;
                        }
                        else
                        {
                            enComillas = false;
                        }
                    }
                    else
                    {
                        actual.Append(ch);
                    }
                }
                else
                {
                    if (ch == ',')
                    {
                        campos.Add(actual.ToString());
                        actual.Clear();
                    }
                    else if (ch == '"')
                    {
                        enComillas = true;
                    }
                    else
                    {
                        actual.Append(ch);
                    }
                }
            }

            campos.Add(actual.ToString());
            return campos.ToArray();
        }
    }
}
