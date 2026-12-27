using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PortSemblant.Juego
{
    [Serializable]
    public sealed class ParVinculoGuardado
    {
        public string primero;
        public string segundo;
    }

    [Serializable]
    public sealed class SignoGuardado
    {
        public string idMundo;
        public string idSigno;
        public string forma;
        public string idCosa;
        public string idPersona;
        public string paleta;
        public bool esSignoClave;
        public Color[] paletaColores;
        public List<ParVinculoGuardado> vinculos = new();
        public List<string> partesUnidas = new();
        public List<string> nombresRespaldados = new();
        public bool conExtremoAbierto;
    }

    [Serializable]
    public sealed class ManchaDeMundoGuardada
    {
        public string idMundo;
        public int ordenMundo;
        public Color pigmento;
    }

    [Serializable]
    public sealed class DatosDeProgreso
    {
        public const int VersionActual = 3;

        public int version = VersionActual;
        public string mundoActual = "mundo-1";
        public float definicionFigura;
        public bool tienePigmentoFigura;
        public Color pigmentoFigura;
        public bool alternarTrazado;
        public bool salidaAbierta;
        public Vector3 posicionFigura;
        public bool tienePosicionFigura;
        public List<SignoGuardado> signosRehechos = new();
        public List<string> mundosVisitados = new();
        public List<string> mundosCompletados = new();
        public List<ManchaDeMundoGuardada> manchasPorMundo = new();
        public List<string> salidasHeredadasAbiertas = new();

        public void NormalizarListas()
        {
            signosRehechos ??= new List<SignoGuardado>();
            mundosVisitados ??= new List<string>();
            mundosCompletados ??= new List<string>();
            manchasPorMundo ??= new List<ManchaDeMundoGuardada>();
            salidasHeredadasAbiertas ??= new List<string>();
        }

        public SignoGuardado BuscarSignoRehecho(string idMundo, string idSigno)
        {
            NormalizarListas();
            if (string.IsNullOrWhiteSpace(idSigno)) return null;
            for (int i = 0; i < signosRehechos.Count; i++)
            {
                SignoGuardado s = signosRehechos[i];
                if (s == null || s.idSigno != idSigno) continue;
                if (string.IsNullOrWhiteSpace(idMundo) || s.idMundo == idMundo)
                    return s;
            }
            return null;
        }

        public bool SignoEstaRehecho(string idMundo, string idSigno) =>
            BuscarSignoRehecho(idMundo, idSigno) != null;

        public void RegistrarSignoRehecho(SignoGuardado guardado)
        {
            NormalizarListas();
            if (guardado == null || string.IsNullOrWhiteSpace(guardado.idSigno)) return;
            for (int i = 0; i < signosRehechos.Count; i++)
            {
                SignoGuardado existente = signosRehechos[i];
                if (existente != null && existente.idMundo == guardado.idMundo && existente.idSigno == guardado.idSigno)
                {
                    signosRehechos[i] = guardado;
                    return;
                }
            }
            signosRehechos.Add(guardado);
        }

        public void RegistrarManchaDeMundo(string idMundo, int ordenMundo, Color pigmento)
        {
            NormalizarListas();
            if (string.IsNullOrWhiteSpace(idMundo)) return;
            tienePigmentoFigura = true;
            pigmentoFigura = pigmento;

            for (int i = 0; i < manchasPorMundo.Count; i++)
            {
                ManchaDeMundoGuardada m = manchasPorMundo[i];
                if (m != null && m.idMundo == idMundo)
                {
                    m.ordenMundo = ordenMundo;
                    m.pigmento = pigmento;
                    return;
                }
            }
            manchasPorMundo.Add(new ManchaDeMundoGuardada
            {
                idMundo = idMundo,
                ordenMundo = ordenMundo,
                pigmento = pigmento,
            });
        }

        public bool BuscarManchaDeMundo(string idMundo, out Color pigmento)
        {
            NormalizarListas();
            for (int i = 0; i < manchasPorMundo.Count; i++)
            {
                if (manchasPorMundo[i] != null && manchasPorMundo[i].idMundo == idMundo)
                {
                    pigmento = manchasPorMundo[i].pigmento;
                    return true;
                }
            }
            pigmento = Color.clear;
            return false;
        }

        public bool RegistrarMundoVisitado(string idMundo)
        {
            NormalizarListas();
            if (string.IsNullOrWhiteSpace(idMundo) || mundosVisitados.Contains(idMundo)) return false;
            mundosVisitados.Add(idMundo);
            return true;
        }

        public bool EstaMundoVisitado(string idMundo)
        {
            NormalizarListas();
            return !string.IsNullOrWhiteSpace(idMundo) && mundosVisitados.Contains(idMundo);
        }

        public bool RegistrarMundoCompletado(string idMundo)
        {
            NormalizarListas();
            if (string.IsNullOrWhiteSpace(idMundo) || mundosCompletados.Contains(idMundo)) return false;
            mundosCompletados.Add(idMundo);
            RegistrarMundoVisitado(idMundo);
            return true;
        }

        public bool EstaMundoCompletado(string idMundo)
        {
            NormalizarListas();
            return !string.IsNullOrWhiteSpace(idMundo) && mundosCompletados.Contains(idMundo);
        }

        public bool RegistrarSalidaHeredada(string idMundo)
        {
            NormalizarListas();
            if (string.IsNullOrWhiteSpace(idMundo) || salidasHeredadasAbiertas.Contains(idMundo)) return false;
            salidasHeredadasAbiertas.Add(idMundo);
            return true;
        }

        public bool TieneSalidaHeredada(string idMundo)
        {
            NormalizarListas();
            return !string.IsNullOrWhiteSpace(idMundo) && salidasHeredadasAbiertas.Contains(idMundo);
        }

        /// <summary>Cuenta cuántos mundos distintos han aportado ya su 0,2 de definición (por clave o por salida).</summary>
        public int ContarMundosConAvance()
        {
            NormalizarListas();
            var unicos = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < mundosCompletados.Count; i++)
                if (!string.IsNullOrWhiteSpace(mundosCompletados[i])) unicos.Add(mundosCompletados[i]);
            for (int i = 0; i < manchasPorMundo.Count; i++)
                if (manchasPorMundo[i] != null && !string.IsNullOrWhiteSpace(manchasPorMundo[i].idMundo))
                    unicos.Add(manchasPorMundo[i].idMundo);
            return unicos.Count;
        }

        public DatosDeProgreso Clonar()
        {
            NormalizarListas();
            string json = JsonUtility.ToJson(this);
            DatosDeProgreso copia = JsonUtility.FromJson<DatosDeProgreso>(json);
            copia.NormalizarListas();
            return copia;
        }
    }

    /// <summary>
    /// Guardado automático en <see cref="AlmacenamientoDelJuego.CarpetaActiva"/> (la carpeta real en la aplicación normal,
    /// o una carpeta temporal durante pruebas, películas y <c>-ps-medir</c>), con soporte para cinco mundos en cadena,
    /// manchas por mundo, elementos entre mundos, continuar y empezar de nuevo.
    /// Las pruebas pueden asignar <see cref="RutaPersonalizada"/> para casos concretos.
    /// </summary>
    public sealed class ProgresoDePartida
    {
        const string NombreArchivo = "progreso-port-semblant.json";
        const string NombreArchivoPrimerCuadro = "primer-cuadro-port-semblant.jpg";

        public string RutaPersonalizada { get; set; }

        public string RutaArchivo => string.IsNullOrWhiteSpace(RutaPersonalizada)
            ? Path.Combine(AlmacenamientoDelJuego.CarpetaActiva, NombreArchivo)
            : RutaPersonalizada;

        public string RutaPrimerCuadro
        {
            get
            {
                if (string.IsNullOrWhiteSpace(RutaPersonalizada))
                    return Path.Combine(AlmacenamientoDelJuego.CarpetaActiva, NombreArchivoPrimerCuadro);

                string carpeta = Path.GetDirectoryName(RutaPersonalizada) ?? string.Empty;
                string baseNombre = Path.GetFileNameWithoutExtension(RutaPersonalizada);
                if (string.IsNullOrWhiteSpace(baseNombre)) baseNombre = "progreso";
                return Path.Combine(carpeta, baseNombre + "-primer-cuadro.jpg");
            }
        }

        public bool ExisteGuardado => File.Exists(RutaArchivo);
        public bool ExistePrimerCuadro => File.Exists(RutaPrimerCuadro);
        public int GeneracionReinicio { get; private set; }

        public void Guardar(DatosDeProgreso datos)
        {
            if (datos == null) return;
            datos.NormalizarListas();
            string ruta = RutaArchivo;
            string carpeta = Path.GetDirectoryName(ruta);
            if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);

            string json = JsonUtility.ToJson(datos, prettyPrint: true);
            string temporal = ruta + ".tmp";
            File.WriteAllText(temporal, json);
            if (File.Exists(ruta)) File.Delete(ruta);
            File.Move(temporal, ruta);
        }

        public bool IntentarCargar(out DatosDeProgreso datos)
        {
            datos = null;
            string ruta = RutaArchivo;
            if (!File.Exists(ruta)) return false;

            try
            {
                string json = File.ReadAllText(ruta);
                if (string.IsNullOrWhiteSpace(json)) return false;
                datos = JsonUtility.FromJson<DatosDeProgreso>(json);
                if (datos == null) return false;
                if (json.IndexOf("\"version\"", StringComparison.Ordinal) < 0)
                    datos.version = 1;
                datos.NormalizarListas();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo leer el archivo de progreso: " + e.Message);
                return false;
            }
        }

        public bool GuardarPrimerCuadro(byte[] bytesImagen, int? generacionEsperada = null)
        {
            if (bytesImagen == null || bytesImagen.Length < 128) return false;
            if (generacionEsperada.HasValue && generacionEsperada.Value != GeneracionReinicio) return false;

            try
            {
                string ruta = RutaPrimerCuadro;
                string carpeta = Path.GetDirectoryName(ruta);
                if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);

                string temporal = ruta + ".tmp";
                File.WriteAllBytes(temporal, bytesImagen);
                if (File.Exists(ruta)) File.Delete(ruta);
                File.Move(temporal, ruta);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo guardar el primer cuadro: " + e.Message);
                return false;
            }
        }

        public bool IntentarCargarPrimerCuadro(out Texture2D textura)
        {
            textura = null;
            string ruta = RutaPrimerCuadro;
            if (!File.Exists(ruta)) return false;

            try
            {
                byte[] bytes = File.ReadAllBytes(ruta);
                if (!TieneCabeceraImagenValida(bytes)) return false;

                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
                {
                    name = "PrimerCuadroJugador",
                    hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };

                if (!ImageConversion.LoadImage(tex, bytes, markNonReadable: true) ||
                    tex.width < 32 || tex.height < 32)
                {
                    DestruirTextura(tex);
                    return false;
                }

                textura = tex;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo cargar el primer cuadro, se usará la lámina fija: " + e.Message);
                return false;
            }
        }

        public void BorrarPrimerCuadro()
        {
            string ruta = RutaPrimerCuadro;
            if (File.Exists(ruta)) File.Delete(ruta);
            string temporal = ruta + ".tmp";
            if (File.Exists(temporal)) File.Delete(temporal);
        }

        public bool SignoEstaRehechoEnDisco(string idMundo, string idSigno) =>
            IntentarCargar(out DatosDeProgreso datos) && datos.SignoEstaRehecho(idMundo, idSigno);

        public void Borrar()
        {
            GeneracionReinicio++;
            string ruta = RutaArchivo;
            if (File.Exists(ruta)) File.Delete(ruta);
            string temporal = ruta + ".tmp";
            if (File.Exists(temporal)) File.Delete(temporal);
            BorrarPrimerCuadro();
        }

        static bool TieneCabeceraImagenValida(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 128) return false;
            // JPEG (FF D8 FF) o PNG (89 50 4E 47 0D 0A 1A 0A).
            bool esJpg = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            bool esPng = bytes.Length >= 8 &&
                         bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                         bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;
            return esJpg || esPng;
        }

        static void DestruirTextura(Texture2D tex)
        {
            if (!tex) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(tex);
            else UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
