using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace PortSemblant.Marco
{
    [Serializable]
    public sealed class MedidaDePunto
    {
        public string idMundo;
        public string escena;
        public string punto;
        public double mediaMs;
        public double mediaVentanasMs;
        public double medianaMs;
        public double p95Ms;
        public double maximoMs;
        public string captura;
    }

    [Serializable]
    public sealed class InformeDeMedidas
    {
        public int anchoSolicitado = 2560;
        public int altoSolicitado = 1440;
        public int anchoReal;
        public int altoReal;
        public int vsync;
        public int fotogramasPorPunto = 300;
        public int fotogramasPorVentana = 10;
        public string fechaUtc;
        public string dispositivoGrafico;
        public string procesador;
        public List<MedidaDePunto> puntos = new();
    }

    /// <summary>
    /// Medidor automático para la aplicación compilada.
    /// Solo se activa cuando el proceso recibe el argumento <c>-ps-medir &lt;carpeta&gt;</c>:
    /// recorre los cinco mundos y el regreso a 2560 x 1440 sin sincronía vertical, mide 300 fotogramas
    /// en la llegada y en el signo clave ya con color, guarda <c>medidas.json</c> y una captura por punto, y sale.
    /// Sin ese argumento no altera nada del juego ni toca la partida guardada del jugador.
    /// </summary>
    public sealed class MedirAplicacion : MonoBehaviour
    {
        public const string Argumento = "-ps-medir";
        public const int AnchoObjetivo = 2560;
        public const int AltoObjetivo = 1440;
        public const int FotogramasEstabilizacion = 120;
        public const int FotogramasMedidos = 300;
        public const int TamanoVentana = 10;

        static bool activo;

        string carpetaSalida;

        public static bool EstaActivo => activo;

        /// <summary>
        /// Si los argumentos incluyen <c>-ps-medir</c>, fija de inmediato una carpeta temporal aislada
        /// para progreso, primer cuadro y opciones antes de cargar escenas ni arrancar el gestor.
        /// </summary>
        public static bool ActivarAislamientoSiProcede(string[] argumentos, out string carpeta)
        {
            if (!IntentarLeerCarpeta(argumentos, out carpeta))
                return false;

            AlmacenamientoDelJuego.ActivarCarpetaTemporal("ps-medir");
            OpcionesDelJuego.Almacen.RutaPersonalizada = null;
            OpcionesDelJuego.AplicarPantallaAlSistema = false;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ComprobarAlArrancar()
        {
            if (Application.isEditor) return;
            if (!ActivarAislamientoSiProcede(Environment.GetCommandLineArgs(), out string carpeta)) return;

            activo = true;
            var go = new GameObject("MedirAplicacion");
            DontDestroyOnLoad(go);
            var medidor = go.AddComponent<MedirAplicacion>();
            medidor.carpetaSalida = carpeta;
        }

        /// <summary>Extrae la carpeta destino de <c>-ps-medir &lt;carpeta&gt;</c> o <c>-ps-medir=&lt;carpeta&gt;</c>.</summary>
        public static bool IntentarLeerCarpeta(string[] argumentos, out string carpeta)
        {
            carpeta = null;
            if (argumentos == null) return false;

            string prefijoIgual = Argumento + "=";
            for (int i = 0; i < argumentos.Length; i++)
            {
                string arg = argumentos[i];
                if (string.IsNullOrWhiteSpace(arg)) continue;

                if (string.Equals(arg, Argumento, StringComparison.Ordinal))
                {
                    if (i + 1 < argumentos.Length && !string.IsNullOrWhiteSpace(argumentos[i + 1]) && !argumentos[i + 1].StartsWith("-", StringComparison.Ordinal))
                    {
                        carpeta = argumentos[i + 1].Trim();
                        return true;
                    }
                    return false;
                }

                if (arg.StartsWith(prefijoIgual, StringComparison.Ordinal))
                {
                    string valor = arg.Substring(prefijoIgual.Length).Trim();
                    if (!string.IsNullOrWhiteSpace(valor))
                    {
                        carpeta = valor;
                        return true;
                    }
                    return false;
                }
            }
            return false;
        }

        /// <summary>Calcula mediana, percentil 95, máximo y media en milisegundos.</summary>
        public static void CalcularEstadisticas(
            double[] muestras, out double mediana, out double p95, out double maximo, out double media)
        {
            if (muestras == null || muestras.Length == 0)
            {
                mediana = p95 = maximo = media = 0.0;
                return;
            }

            var ordenadas = new double[muestras.Length];
            double suma = 0.0;
            for (int i = 0; i < muestras.Length; i++)
            {
                ordenadas[i] = muestras[i];
                suma += muestras[i];
            }
            Array.Sort(ordenadas);

            int n = ordenadas.Length;
            mediana = (n & 1) == 1
                ? ordenadas[n / 2]
                : (ordenadas[n / 2 - 1] + ordenadas[n / 2]) * 0.5;
            int idx95 = Mathf.Clamp((int)Math.Ceiling(0.95 * n) - 1, 0, n - 1);
            p95 = ordenadas[idx95];
            maximo = ordenadas[n - 1];
            media = suma / n;
        }

        /// <summary>
        /// Agrupa fotogramas consecutivos en ventanas de <paramref name="tamanoVentana"/> para amortiguar
        /// ráfagas sin sincronía vertical y calcula media total y media, mediana, p95 y máximo por ventana.
        /// </summary>
        public static void CalcularEstadisticasPorVentanas(
            double[] muestras, int tamanoVentana,
            out double mediaTotal, out double mediaVentanas, out double medianaVentanas,
            out double p95Ventanas, out double maximoVentanas)
        {
            if (muestras == null || muestras.Length == 0)
            {
                mediaTotal = mediaVentanas = medianaVentanas = p95Ventanas = maximoVentanas = 0.0;
                return;
            }

            double sumaTotal = 0.0;
            for (int i = 0; i < muestras.Length; i++) sumaTotal += muestras[i];
            mediaTotal = sumaTotal / muestras.Length;

            int tam = Math.Max(1, tamanoVentana);
            int numVentanas = muestras.Length / tam;
            if (numVentanas <= 0)
            {
                CalcularEstadisticas(muestras, out medianaVentanas, out p95Ventanas, out maximoVentanas, out mediaVentanas);
                return;
            }

            var ventanas = new double[numVentanas];
            for (int v = 0; v < numVentanas; v++)
            {
                double suma = 0.0;
                int inicio = v * tam;
                for (int k = 0; k < tam; k++) suma += muestras[inicio + k];
                ventanas[v] = suma / tam;
            }

            CalcularEstadisticas(ventanas, out medianaVentanas, out p95Ventanas, out maximoVentanas, out mediaVentanas);
        }

        /// <summary>
        /// Conduce el recorrido paso a paso: C# no admite «yield» dentro de un try con catch, y una excepción
        /// suelta en una corrutina dejaría la aplicación abierta para siempre.
        /// </summary>
        IEnumerator Start()
        {
            int codigoSalida = 0;
            var pila = new Stack<IEnumerator>();
            pila.Push(Recorrer());
            while (pila.Count > 0)
            {
                bool sigue;
                try
                {
                    sigue = pila.Peek().MoveNext();
                }
                catch (Exception e)
                {
                    codigoSalida = 1;
                    Debug.LogError("[Port-Semblant] Error en -ps-medir: " + e);
                    break;
                }

                if (!sigue) pila.Pop();
                else if (pila.Peek().Current is IEnumerator interior) pila.Push(interior);
                else yield return pila.Peek().Current;
            }

            AlmacenamientoDelJuego.Restablecer(borrarTemporal: true);
            OpcionesDelJuego.AplicarPantallaAlSistema = true;
            activo = false;
            Application.Quit(codigoSalida);
        }

        IEnumerator Recorrer()
        {
            if (!AlmacenamientoDelJuego.EstaAislado)
                AlmacenamientoDelJuego.ActivarCarpetaTemporal("ps-medir");

            Directory.CreateDirectory(carpetaSalida);

            OpcionesDelJuego.Almacen.RutaPersonalizada = null;
            OpcionesDelJuego.AplicarPantallaAlSistema = false;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(AnchoObjetivo, AltoObjetivo, FullScreenMode.Windowed);

            for (int i = 0; i < 6; i++) yield return null;

            GestorDeMundo gestor = null;
            float espera = 0f;
            while (espera < 20f)
            {
                gestor = FindAnyObjectByType<GestorDeMundo>();
                if (gestor && gestor.Listo) break;
                espera += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!gestor || !gestor.Listo)
                throw new InvalidOperationException("No se inicializó GestorDeMundo durante -ps-medir.");

            // Progreso, primer cuadro y opciones ya nacieron aislados en AlmacenamientoDelJuego antes de cargar la escena.
            gestor.Progreso.RutaPersonalizada = null;
            gestor.Menu?.Cerrar();
            if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;

            var informe = new InformeDeMedidas
            {
                anchoSolicitado = AnchoObjetivo,
                altoSolicitado = AltoObjetivo,
                anchoReal = Screen.width,
                altoReal = Screen.height,
                vsync = QualitySettings.vSyncCount,
                fotogramasPorPunto = FotogramasMedidos,
                fotogramasPorVentana = TamanoVentana,
                fechaUtc = DateTime.UtcNow.ToString("O"),
                dispositivoGrafico = SystemInfo.graphicsDeviceName,
                procesador = SystemInfo.processorType,
            };

            List<DatosDeMundo> ordenados = gestor.Mundos
                .Where(m => m != null)
                .OrderBy(m => m.orden)
                .ToList();

            for (int i = 0; i < ordenados.Count; i++)
            {
                DatosDeMundo mundo = ordenados[i];
                if (mundo.orden == 6)
                {
                    gestor.Progreso.Guardar(gestor.EstadoPartida);
                    yield return gestor.IrAMundo(mundo.nombreEscena);
                    gestor.Menu?.Cerrar();
                    if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;

                    yield return MedirRegreso(gestor, mundo, informe);
                }
                else if (mundo.orden >= 1 && mundo.orden <= 5)
                {
                    if (gestor.MundoActivo != mundo)
                        yield return gestor.IrAMundo(mundo.nombreEscena);

                    gestor.Menu?.Cerrar();
                    if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;

                    yield return MedirMundo(gestor, mundo, informe);
                }
            }

            informe.anchoReal = Screen.width;
            informe.altoReal = Screen.height;
            string rutaJson = Path.Combine(carpetaSalida, "medidas.json");
            File.WriteAllText(rutaJson, JsonUtility.ToJson(informe, prettyPrint: true));
            Debug.Log($"[Port-Semblant] Medida completada ({informe.puntos.Count} puntos) en {rutaJson}.");
        }

        IEnumerator MedirMundo(GestorDeMundo gestor, DatosDeMundo mundo, InformeDeMedidas informe)
        {
            // 1. Llegada al mundo.
            Vector3 llegada = mundo.orden == 1 ? new Vector3(0f, 0.05f, -56f) : mundo.posicionEntrada;
            MoverFigura(gestor, llegada, Quaternion.identity);
            gestor.Camara?.SalirDeSigno(inmediato: true);
            gestor.Camara?.Actualizar(0f, inmediato: true);
            if (gestor.Figura && gestor.HoraDelDia) gestor.HoraDelDia.AplicarParaZ(gestor.Figura.transform.position.z);

            MedidaDePunto medidaLlegada = null;
            yield return MedirPunto(mundo.idMundo, mundo.nombreEscena, "llegada", m => medidaLlegada = m);
            informe.puntos.Add(medidaLlegada);

            // 2. Signo clave ya con color.
            DatosDeSigno claveDatos = mundo.signos != null ? mundo.signos.FirstOrDefault(s => s && s.esSignoClave) : null;
            SignoEnEscena clave = claveDatos ? gestor.BuscarSignoEnEscena(claveDatos.idSigno) : null;
            if (clave && claveDatos.usos is { Length: > 0 } && claveDatos.formas is { Length: > 0 })
            {
                UsoDato uso = claveDatos.usos[0];
                string forma = claveDatos.formas[0].id;
                clave.AplicarRehecho(forma, uso.idPersona, uso.idPaleta,
                    Array.Empty<(string Primero, string Segundo)>(), inmediato: true);

                // Registra en la gramática activa y guarda tras cada registro, igual que en una partida normal,
                // para que los signos persistan al cambiar de mundo y el Regreso muestre los cinco con color.
                bool restaurado = false;
                if (gestor.Gramatica != null && gestor.TryObtenerSignoGramatica(claveDatos.idSigno, out Signo signoGram))
                {
                    Cosa cosa = null;
                    if (!string.IsNullOrWhiteSpace(uso.idCosa) &&
                        gestor.TryObtenerElemento(uso.idCosa, out ElementoDelCuadro ec) && ec is Cosa c)
                        cosa = c;
                    if (gestor.TryObtenerElemento(uso.idPersona, out ElementoDelCuadro ep) && ep is Persona persona)
                        restaurado = gestor.Gramatica.RestaurarRehecho(signoGram, forma, cosa, persona);
                }

                gestor.EstadoPartida.RegistrarManchaDeMundo(mundo.idMundo, mundo.orden, uso.pigmentoFigura);
                if (restaurado)
                {
                    gestor.GuardarProgreso();
                }
                else
                {
                    gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
                    {
                        idMundo = mundo.idMundo,
                        idSigno = claveDatos.idSigno,
                        forma = forma,
                        idCosa = uso.idCosa,
                        idPersona = uso.idPersona,
                        paleta = uso.idPaleta,
                        esSignoClave = true,
                        paletaColores = uso.paleta,
                    });
                    gestor.Progreso.Guardar(gestor.EstadoPartida);
                }

                if (clave.Encuadrable)
                {
                    MoverFigura(gestor, clave.Encuadrable.CentroActivacionMundo, Quaternion.identity);
                    gestor.Camara?.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
                }
                gestor.Camara?.Actualizar(0f, inmediato: true);
            }

            MedidaDePunto medidaClave = null;
            yield return MedirPunto(mundo.idMundo, mundo.nombreEscena, "clave", m => medidaClave = m);
            informe.puntos.Add(medidaClave);

            gestor.Camara?.SalirDeSigno(inmediato: true);
            if (gestor.Movimiento) gestor.Movimiento.Bloqueado = true;
        }

        IEnumerator MedirRegreso(GestorDeMundo gestor, DatosDeMundo mundo, InformeDeMedidas informe)
        {
            // 1. Llegada al Regreso.
            MoverFigura(gestor, mundo.posicionEntrada, Quaternion.Euler(0f, 180f, 0f));
            gestor.Camara?.SalirDeSigno(inmediato: true);
            gestor.Camara?.Actualizar(0f, inmediato: true);

            MedidaDePunto medidaLlegada = null;
            yield return MedirPunto(mundo.idMundo, mundo.nombreEscena, "llegada", m => medidaLlegada = m);
            informe.puntos.Add(medidaLlegada);

            // 2. Tramo con signos clave ya con color en el paseo del Regreso.
            MoverFigura(gestor, new Vector3(0f, 0.05f, 6f), Quaternion.Euler(0f, 180f, 0f));
            gestor.Camara?.Actualizar(0f, inmediato: true);

            MedidaDePunto medidaClave = null;
            yield return MedirPunto(mundo.idMundo, mundo.nombreEscena, "clave", m => medidaClave = m);
            informe.puntos.Add(medidaClave);
        }

        IEnumerator MedirPunto(string idMundo, string escena, string punto, Action<MedidaDePunto> alTerminar)
        {
            for (int i = 0; i < FotogramasEstabilizacion; i++)
                yield return new WaitForEndOfFrame();

            var muestras = new double[FotogramasMedidos];
            var reloj = Stopwatch.StartNew();
            for (int i = 0; i < FotogramasMedidos; i++)
            {
                yield return new WaitForEndOfFrame();
                muestras[i] = reloj.Elapsed.TotalMilliseconds;
                reloj.Restart();
            }

            CalcularEstadisticasPorVentanas(
                muestras, TamanoVentana,
                out double mediaTotal, out double mediaVentanas, out double medianaVentanas,
                out double p95Ventanas, out double maximoVentanas);

            string nombreCaptura = $"{idMundo}_{punto}.png";
            yield return CapturarPantalla(Path.Combine(carpetaSalida, nombreCaptura));

            alTerminar?.Invoke(new MedidaDePunto
            {
                idMundo = idMundo,
                escena = escena,
                punto = punto,
                mediaMs = Math.Round(mediaTotal, 3),
                mediaVentanasMs = Math.Round(mediaVentanas, 3),
                medianaMs = Math.Round(medianaVentanas, 3),
                p95Ms = Math.Round(p95Ventanas, 3),
                maximoMs = Math.Round(maximoVentanas, 3),
                captura = nombreCaptura,
            });
        }

        static IEnumerator CapturarPantalla(string rutaPng)
        {
            yield return new WaitForEndOfFrame();
            int ancho = Mathf.Max(1, Screen.width);
            int alto = Mathf.Max(1, Screen.height);
            var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, mipChain: false);
            try
            {
                tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
                tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                byte[] png = ImageConversion.EncodeToPNG(tex);
                File.WriteAllBytes(rutaPng, png);
            }
            finally
            {
                Destroy(tex);
            }
        }

        static void MoverFigura(GestorDeMundo gestor, Vector3 posicion, Quaternion rotacion)
        {
            if (!gestor || !gestor.Figura) return;
            var cc = gestor.Figura.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            gestor.Figura.transform.SetPositionAndRotation(posicion, rotacion);
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
