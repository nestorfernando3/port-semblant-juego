using System;
using System.Collections.Generic;
using System.IO;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Marco
{
    public enum TamanoLetra
    {
        Normal = 0,
        Grande = 1,
        MuyGrande = 2,
    }

    public enum ContrasteDeTinta
    {
        Normal = 0,
        Alto = 1,
    }

    [Serializable]
    public sealed class DatosDeOpciones
    {
        public int version = 1;
        public string idioma = "es";
        public bool alternarTrazado;
        public bool reducirMovimiento;
        public float volumenGeneral = 1f;
        public float volumenAmbiente = 1f;
        public float volumenVoces = 1f;
        public float volumenSimulacro = 1f;
        public float volumenMusica = 1f;
        public bool avisoVisualSimulacro;
        public bool guia = true;
        public int guiaAprendido;
        public int tamanoLetra;
        public int contrasteDeTinta;
        public bool pantallaCompleta;
        public int anchoResolucion = 1600;
        public int altoResolucion = 900;
        public List<AsignacionControl> controles = new();

        public void Normalizar()
        {
            if (string.IsNullOrWhiteSpace(idioma)) idioma = "es";
            volumenGeneral = Mathf.Clamp01(volumenGeneral);
            volumenAmbiente = Mathf.Clamp01(volumenAmbiente);
            volumenVoces = Mathf.Clamp01(volumenVoces);
            volumenSimulacro = Mathf.Clamp01(volumenSimulacro);
            volumenMusica = Mathf.Clamp01(volumenMusica);
            tamanoLetra = Mathf.Clamp(tamanoLetra, 0, 2);
            contrasteDeTinta = Mathf.Clamp(contrasteDeTinta, 0, 1);
            if (anchoResolucion < 800) anchoResolucion = 1600;
            if (altoResolucion < 600) altoResolucion = 900;
            controles ??= new List<AsignacionControl>();
        }
    }

    /// <summary>
    /// Multiplicadores por canal leídos por los componentes de sonido en tiempo real.
    /// Con valores por defecto en 1, conserva intacto el balance del juego.
    /// </summary>
    public static class MezcladorDeVolumen
    {
        public static float General { get; private set; } = 1f;
        public static float Ambiente { get; private set; } = 1f;
        public static float Voces { get; private set; } = 1f;
        public static float Simulacro { get; private set; } = 1f;
        public static float Musica { get; private set; } = 1f;

        public static event Action AlCambiarVolumenes;

        public static void Aplicar(float general, float ambiente, float voces, float simulacro, float musica)
        {
            General = Mathf.Clamp01(general);
            Ambiente = Mathf.Clamp01(ambiente);
            Voces = Mathf.Clamp01(voces);
            Simulacro = Mathf.Clamp01(simulacro);
            Musica = Mathf.Clamp01(musica);
            AudioListener.volume = General;
            AlCambiarVolumenes?.Invoke();
        }

        public static void Restablecer() => Aplicar(1f, 1f, 1f, 1f, 1f);
    }

    /// <summary>
    /// Almacén independiente de opciones en <c>opciones-port-semblant.json</c>.
    /// Nunca se borra al empezar una partida nueva.
    /// </summary>
    public sealed class AlmacenDeOpciones
    {
        const string NombreArchivo = "opciones-port-semblant.json";

        public string RutaPersonalizada { get; set; }

        public string RutaArchivo => string.IsNullOrWhiteSpace(RutaPersonalizada)
            ? Path.Combine(AlmacenamientoDelJuego.CarpetaActiva, NombreArchivo)
            : RutaPersonalizada;

        public bool ExisteArchivo => File.Exists(RutaArchivo);

        public void Guardar(DatosDeOpciones datos)
        {
            if (datos == null) return;
            datos.Normalizar();
            string ruta = RutaArchivo;
            string carpeta = Path.GetDirectoryName(ruta);
            if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);

            string json = JsonUtility.ToJson(datos, prettyPrint: true);
            string temporal = ruta + ".tmp";
            File.WriteAllText(temporal, json);
            if (File.Exists(ruta)) File.Delete(ruta);
            File.Move(temporal, ruta);
        }

        public bool IntentarCargar(out DatosDeOpciones datos)
        {
            datos = null;
            string ruta = RutaArchivo;
            if (!File.Exists(ruta)) return false;

            try
            {
                string json = File.ReadAllText(ruta);
                if (string.IsNullOrWhiteSpace(json)) return false;
                datos = JsonUtility.FromJson<DatosDeOpciones>(json);
                if (datos == null) return false;
                datos.Normalizar();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Port-Semblant] No se pudo leer el archivo de opciones: " + e.Message);
                return false;
            }
        }

        public void Borrar()
        {
            string ruta = RutaArchivo;
            if (File.Exists(ruta)) File.Delete(ruta);
        }
    }

    /// <summary>
    /// Estado vivo de todas las opciones de accesibilidad, idioma, sonido, pantalla y controles.
    /// Se aplica de inmediato a shaders, audio, cámara, interfaz y entradas, y se guarda aparte de la partida.
    /// </summary>
    public static class OpcionesDelJuego
    {
        static readonly int IdReducirMovimiento = Shader.PropertyToID("_PSReducirMovimiento");
        static readonly int IdPapel = Shader.PropertyToID("_PSPapel");
        static readonly int IdTinta = Shader.PropertyToID("_PSTinta");
        static readonly int IdLinea = Shader.PropertyToID("_PSLinea");
        static readonly int IdLinea2 = Shader.PropertyToID("_PSLinea2");

        static readonly (int ancho, int alto)[] ResolucionesBase =
        {
            (1280, 720),
            (1440, 900),
            (1600, 900),
            (1920, 1080),
            (1920, 1200),
            (2560, 1440),
            (2560, 1600),
        };

        static readonly AlmacenDeOpciones almacen = new();
        static readonly MapaDeControles controles = new();
        static DatosDeOpciones actuales = new();
        static bool inicializado;

        static OpcionesDelJuego()
        {
            AlmacenamientoDelJuego.AlCambiarCarpeta += AlCambiarCarpetaDeAlmacenamiento;
        }

        static void AlCambiarCarpetaDeAlmacenamiento()
        {
            inicializado = false;
        }

        public static event Action AlCambiar;
        public static event Action AlCambiarControles;

        public static AlmacenDeOpciones Almacen => almacen;
        public static MapaDeControles Controles => controles;
        public static DatosDeOpciones Datos => actuales;
        /// <summary>Las pruebas pueden desactivar llamadas al sistema de ventana para no alterar el modo por lotes.</summary>
        public static bool AplicarPantallaAlSistema { get; set; } = true;

        public static IdiomaJuego Idioma => TextosDelJuego.DesdeCodigo(actuales.idioma);
        public static bool AlternarTrazado => actuales.alternarTrazado;
        public static bool ReducirMovimiento => actuales.reducirMovimiento;
        public static float VolumenGeneral => actuales.volumenGeneral;
        public static float VolumenAmbiente => actuales.volumenAmbiente;
        public static float VolumenVoces => actuales.volumenVoces;
        public static float VolumenSimulacro => actuales.volumenSimulacro;
        public static float VolumenMusica => actuales.volumenMusica;
        public static bool AvisoVisualSimulacro => actuales.avisoVisualSimulacro;
        public static bool Guia => actuales.guia;
        public static int GuiaAprendido => actuales.guiaAprendido;
        public static TamanoLetra TamanoDeLetra => (TamanoLetra)Mathf.Clamp(actuales.tamanoLetra, 0, 2);
        public static ContrasteDeTinta Contraste => (ContrasteDeTinta)Mathf.Clamp(actuales.contrasteDeTinta, 0, 1);
        public static bool PantallaCompleta => actuales.pantallaCompleta;
        public static int AnchoResolucion => actuales.anchoResolucion;
        public static int AltoResolucion => actuales.altoResolucion;

        public static float EscalaTexto => TamanoDeLetra switch
        {
            TamanoLetra.Grande => 1.15f,
            TamanoLetra.MuyGrande => 1.30f,
            _ => 1.0f,
        };

        public static void AsegurarInicializado()
        {
            if (inicializado) return;
            CargarDesdeDisco();
        }

        public static bool CargarDesdeDisco()
        {
            inicializado = true;
            bool cargo = almacen.IntentarCargar(out DatosDeOpciones leidas);
            actuales = cargo ? leidas : new DatosDeOpciones();
            actuales.Normalizar();
            controles.Importar(actuales.controles);
            AplicarTodo(aplicarPantalla: cargo);
            return cargo;
        }

        public static void RestablecerTodoEnMemoria(bool guardar = false)
        {
            inicializado = true;
            actuales = new DatosDeOpciones();
            controles.RestablecerPorDefecto();
            actuales.controles = controles.Exportar();
            AplicarTodo(aplicarPantalla: false);
            if (guardar) Guardar();
        }

        public static void Guardar()
        {
            actuales.controles = controles.Exportar();
            almacen.Guardar(actuales);
        }

        public static void FijarIdioma(IdiomaJuego idioma, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.idioma = TextosDelJuego.Codigo(idioma);
            TextosDelJuego.IdiomaActual = idioma;
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        /// <summary>Activa o quita la guía de la partida. Al activarla vuelve a empezar.</summary>
        public static void FijarGuia(bool activa, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.guia = activa;
            if (activa) actuales.guiaAprendido = 0;
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static void FijarGuiaAprendido(int mascara, bool guardar = true)
        {
            AsegurarInicializado();
            if (actuales.guiaAprendido == mascara) return;
            actuales.guiaAprendido = mascara;
            if (guardar) Guardar();
        }

        public static void FijarAlternarTrazado(bool alternar, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.alternarTrazado = alternar;
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static void FijarReducirMovimiento(bool reducir, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.reducirMovimiento = reducir;
            AplicarAjustesVisualesDeShader();
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static void FijarVolumenMusica(float musica, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.volumenMusica = Mathf.Clamp01(musica);
            MezcladorDeVolumen.Aplicar(actuales.volumenGeneral, actuales.volumenAmbiente, actuales.volumenVoces, actuales.volumenSimulacro, actuales.volumenMusica);
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static void FijarVolumenes(float general, float ambiente, float voces, float simulacro, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.volumenGeneral = Mathf.Clamp01(general);
            actuales.volumenAmbiente = Mathf.Clamp01(ambiente);
            actuales.volumenVoces = Mathf.Clamp01(voces);
            actuales.volumenSimulacro = Mathf.Clamp01(simulacro);
            MezcladorDeVolumen.Aplicar(actuales.volumenGeneral, actuales.volumenAmbiente, actuales.volumenVoces, actuales.volumenSimulacro, actuales.volumenMusica);
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static void FijarAvisoVisualSimulacro(bool activo, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.avisoVisualSimulacro = activo;
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static void FijarTamanoLetra(TamanoLetra tamano, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.tamanoLetra = Mathf.Clamp((int)tamano, 0, 2);
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static void FijarContrasteDeTinta(ContrasteDeTinta contraste, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.contrasteDeTinta = Mathf.Clamp((int)contraste, 0, 1);
            AplicarAjustesVisualesDeShader();
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static void FijarPantalla(bool completa, int ancho, int alto, bool guardar = true)
        {
            AsegurarInicializado();
            actuales.pantallaCompleta = completa;
            actuales.anchoResolucion = Mathf.Max(800, ancho);
            actuales.altoResolucion = Mathf.Max(600, alto);
            AplicarPantalla();
            if (guardar) Guardar();
            AlCambiar?.Invoke();
        }

        public static ResultadoReasignacion ReasignarControl(
            AccionControl accion, DispositivoControl dispositivo, string ruta, bool guardar = true)
        {
            AsegurarInicializado();
            ResultadoReasignacion res = controles.Asignar(accion, dispositivo, ruta);
            actuales.controles = controles.Exportar();
            if (guardar) Guardar();
            AlCambiarControles?.Invoke();
            AlCambiar?.Invoke();
            return res;
        }

        public static void RestablecerControles(bool guardar = true)
        {
            AsegurarInicializado();
            controles.RestablecerPorDefecto();
            actuales.controles = controles.Exportar();
            if (guardar) Guardar();
            AlCambiarControles?.Invoke();
            AlCambiar?.Invoke();
        }

        public static List<(int ancho, int alto)> ResolucionesDisponibles()
        {
            var lista = new List<(int ancho, int alto)>();
            var vistos = new HashSet<(int, int)>();

            Resolution[] sistema = Screen.resolutions;
            if (sistema != null)
            {
                for (int i = 0; i < sistema.Length; i++)
                {
                    int w = sistema[i].width;
                    int h = sistema[i].height;
                    if (w < 1280 || h < 720) continue;
                    if (vistos.Add((w, h))) lista.Add((w, h));
                }
            }

            for (int i = 0; i < ResolucionesBase.Length; i++)
                if (vistos.Add(ResolucionesBase[i]))
                    lista.Add(ResolucionesBase[i]);

            lista.Sort((a, b) =>
            {
                int cmp = a.ancho.CompareTo(b.ancho);
                return cmp != 0 ? cmp : a.alto.CompareTo(b.alto);
            });
            return lista;
        }

        public static void AplicarTodo(bool aplicarPantalla = true)
        {
            TextosDelJuego.IdiomaActual = Idioma;
            MezcladorDeVolumen.Aplicar(actuales.volumenGeneral, actuales.volumenAmbiente, actuales.volumenVoces, actuales.volumenSimulacro, actuales.volumenMusica);
            AplicarAjustesVisualesDeShader();
            if (aplicarPantalla) AplicarPantalla();
            AlCambiarControles?.Invoke();
            AlCambiar?.Invoke();
        }

        /// <summary>
        /// Reaplica los parámetros globales de tinta y reducción de movimiento sobre el estilo activo de grisalla.
        /// </summary>
        public static void AplicarAjustesVisualesDeShader()
        {
            Shader.SetGlobalFloat(IdReducirMovimiento, actuales.reducirMovimiento ? 1f : 0f);

            EstiloGrisalla estilo = BuscarEstiloActivo();
            float grosor = estilo ? estilo.grosor : 1.5f;
            float desvio = estilo ? estilo.desvio : 3.2f;
            float rotura = estilo ? estilo.rotura : 0.40f;
            float opacidad = estilo ? estilo.opacidad : 0.92f;
            float redibujos = estilo ? estilo.redibujos : 4f;
            float desfase = estilo ? estilo.desfase : 0f;
            Color papel = estilo ? estilo.papel : new Color(0.95f, 0.94f, 0.915f);
            Color tinta = estilo ? estilo.tinta : new Color(0.05f, 0.05f, 0.065f);

            if (actuales.reducirMovimiento)
            {
                redibujos = 0f;
                desvio *= 0.35f;
            }

            if (Contraste == ContrasteDeTinta.Alto)
            {
                grosor *= 1.25f;
                rotura *= 0.65f;
                opacidad = 1f;
                papel = new Color(0.985f, 0.98f, 0.96f);
                tinta = new Color(0.01f, 0.01f, 0.015f);
            }

            Shader.SetGlobalVector(IdPapel, papel);
            Shader.SetGlobalVector(IdTinta, tinta);
            Shader.SetGlobalVector(IdLinea, new Vector4(grosor, desvio, rotura, opacidad));
            Shader.SetGlobalVector(IdLinea2, new Vector4(redibujos, desfase, 260f, 0f));
        }

        static EstiloGrisalla BuscarEstiloActivo()
        {
            var g = UnityEngine.Object.FindAnyObjectByType<Grisalla>();
            if (g && g.Variantes is { Length: > 0 })
                return g.Variantes[Mathf.Clamp(g.Actual, 0, g.Variantes.Length - 1)];
            return null;
        }

        static void AplicarPantalla()
        {
            if (!AplicarPantallaAlSistema || Application.isBatchMode || Application.isEditor) return;
            FullScreenMode modo = actuales.pantallaCompleta ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.SetResolution(actuales.anchoResolucion, actuales.altoResolucion, modo);
        }
    }
}
