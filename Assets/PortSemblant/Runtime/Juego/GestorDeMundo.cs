using System;
using System.Collections;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Coordina hasta cinco mundos en cadena, la instancia única de <see cref="GramaticaDelSigno"/> del mundo activo,
    /// la resolución de elementos entre mundos, el progreso automático en disco, la definición y manchas de la figura
    /// y la carga y descarga de escenas aditivas al cruzar salidas o volver a mundos visitados.
    /// </summary>
    public sealed class GestorDeMundo : MonoBehaviour
    {
        [SerializeField] DatosDeMundo[] mundos = Array.Empty<DatosDeMundo>();
        [SerializeField] CargadorDeZonas cargador;
        [SerializeField] CamaraCompuesta camara;
        [SerializeField] FiguraEterea figura;
        [SerializeField] MovimientoFigura movimiento;
        [SerializeField] Vector3 posicionInicial = new(0f, 0.05f, -56f);

        readonly Dictionary<string, ElementoDelCuadro> indiceElementos = new(StringComparer.Ordinal);
        readonly Dictionary<string, SignoEnEscena> signosPorId = new(StringComparer.Ordinal);
        readonly List<SalidaDeMundo> salidasDelMundo = new();

        DatosDeMundo mundoActivo;
        int indiceMundoActivo;
        GramaticaDelSigno gramatica;
        SalidaDeMundo salidaActiva;
        ControladorDeGramatica controlador;
        MenuDePartida menu;
        GuiaInicial guia;
        AvisoSimulacro avisoSimulacro;
        AvisoVisualSimulacro avisoVisual;
        FundidoDePapel fundido;
        HoraDelDia horaDelDia;
        ControladorDeRegreso controladorDeRegreso;
        CapturadorPrimerCuadro capturadorPrimerCuadro;

        readonly ProgresoDePartida progreso = new();
        DatosDeProgreso estadoPartida = new();

        public event Action<SignoEnEscena, ResultadoDeSoltar> AlSignoRehecho;
        public event Action AlAbrirSalida;
        public event Action AlCompletarMundo;
        public event Action<DatosDeMundo> AlCambiarDeMundo;

        public bool Listo { get; private set; }
        public bool EnTransicionDeMundo { get; private set; }
        public DatosDeMundo MundoActivo => mundoActivo;
        public int IndiceMundoActivo => indiceMundoActivo;
        public IReadOnlyList<DatosDeMundo> Mundos => mundos;
        public GramaticaDelSigno Gramatica => gramatica;
        public ControladorDeGramatica Controlador => controlador;
        public MenuDePartida Menu => menu;
        public GuiaInicial Guia => guia;
        public SalidaDeMundo SalidaActiva => salidaActiva;
        public AvisoSimulacro AvisoSimulacro => avisoSimulacro;
        public AvisoVisualSimulacro AvisoVisual => avisoVisual;
        public FundidoDePapel Fundido => fundido;
        public ControladorDeRegreso RegresoActivo => controladorDeRegreso;
        public CapturadorPrimerCuadro CapturadorPrimerCuadro => capturadorPrimerCuadro;
        public HoraDelDia HoraDelDia => horaDelDia;
        public float DebilidadDelVinculo => controlador ? controlador.DebilidadDelVinculo : 0f;
        public ProgresoDePartida Progreso => progreso;
        public DatosDeProgreso EstadoPartida => estadoPartida;
        public CamaraCompuesta Camara => camara;
        public FiguraEterea Figura => figura;
        public MovimientoFigura Movimiento => movimiento;
        public IReadOnlyDictionary<string, SignoEnEscena> SignosEnEscena => signosPorId;

        public void Preparar(
            DatosDeMundo[] datosMundos, CargadorDeZonas c, CamaraCompuesta cam,
            FiguraEterea fig, MovimientoFigura mov, Vector3 llegada)
        {
            mundos = datosMundos ?? Array.Empty<DatosDeMundo>();
            cargador = c;
            camara = cam;
            figura = fig;
            movimiento = mov;
            posicionInicial = llegada;
        }

        IEnumerator Start()
        {
            OpcionesDelJuego.AsegurarInicializado();
            PantallaDeCarga carga = MenuDePartida.EsEjecucionDePruebasAutomatizadas() || MedirAplicacion.EstaActivo
                ? null
                : PantallaDeCarga.Mostrar(transform);
            if (cargador) yield return new WaitUntil(() => cargador.Listo);

            if (!camara) camara = FindAnyObjectByType<CamaraCompuesta>();
            if (!figura) figura = FindAnyObjectByType<FiguraEterea>();
            if (!movimiento && figura) movimiento = figura.GetComponent<MovimientoFigura>();
            avisoSimulacro = FindAnyObjectByType<AvisoSimulacro>();
            horaDelDia = FindAnyObjectByType<HoraDelDia>();
            fundido = FundidoDePapel.Asegurar(transform);

            InicializarMundo(0);

            controlador = GetComponent<ControladorDeGramatica>() ?? gameObject.AddComponent<ControladorDeGramatica>();
            HiloDeTinta hilo = figura ? figura.GetComponentInChildren<HiloDeTinta>() : null;
            controlador.Preparar(this, camara, hilo);
            controlador.AlternarTrazado = OpcionesDelJuego.AlternarTrazado;
            controlador.AlCambiarDebilidad -= AlCambiarDebilidadVinculo;
            controlador.AlCambiarDebilidad += AlCambiarDebilidadVinculo;
            AlCambiarDebilidadVinculo(0f);

            avisoVisual = GetComponent<AvisoVisualSimulacro>() ?? gameObject.AddComponent<AvisoVisualSimulacro>();
            avisoVisual.Preparar(this);

            if (!TryGetComponent(out capturadorPrimerCuadro)) capturadorPrimerCuadro = gameObject.AddComponent<CapturadorPrimerCuadro>();
            capturadorPrimerCuadro.Preparar(this);

            menu = GetComponent<MenuDePartida>() ?? gameObject.AddComponent<MenuDePartida>();
            menu.Preparar(this);

            guia = GetComponent<GuiaInicial>() ?? gameObject.AddComponent<GuiaInicial>();
            guia.Preparar(this);
            if (carga) carga.Retirar();

            Listo = true;
        }

        void OnDestroy()
        {
            if (controlador) controlador.AlCambiarDebilidad -= AlCambiarDebilidadVinculo;
            DesconectarSalidas();
        }

        void AlCambiarDebilidadVinculo(float valor)
        {
            if (!avisoSimulacro) avisoSimulacro = FindAnyObjectByType<AvisoSimulacro>();
            if (avisoSimulacro) avisoSimulacro.Valor = valor;
        }

        void Update()
        {
            if (!Listo || EnTransicionDeMundo || !figura) return;
            for (int i = 0; i < salidasDelMundo.Count; i++)
            {
                if (salidasDelMundo[i])
                    salidasDelMundo[i].ComprobarCruce(figura.transform);
            }
        }

        public void InicializarMundo(int indiceMundo)
        {
            DesconectarSalidas();
            signosPorId.Clear();
            indiceElementos.Clear();
            salidasDelMundo.Clear();
            salidaActiva = null;

            if (mundos == null || mundos.Length == 0) return;
            indiceMundoActivo = Mathf.Clamp(indiceMundo, 0, mundos.Length - 1);
            mundoActivo = mundos[indiceMundoActivo];
            estadoPartida.mundoActual = mundoActivo.idMundo;
            estadoPartida.RegistrarMundoVisitado(mundoActivo.idMundo);

            if (horaDelDia) horaDelDia.FijarMundo(mundoActivo.luz);

            gramatica = mundoActivo.ConstruirGramatica(out Dictionary<string, ElementoDelCuadro> mapa);
            foreach (var par in mapa) indiceElementos[par.Key] = par.Value;

            foreach (SignoEnEscena s in FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None))
                if (s.Datos && !string.IsNullOrEmpty(s.Datos.idSigno))
                    signosPorId[s.Datos.idSigno] = s;

            foreach (SalidaDeMundo sal in FindObjectsByType<SalidaDeMundo>(FindObjectsSortMode.None))
            {
                if (sal.IdMundo != mundoActivo.idMundo) continue;
                sal.AlCruzarConSalida -= NotificarSalidaCruzada;
                sal.AlCruzarConSalida += NotificarSalidaCruzada;
                salidasDelMundo.Add(sal);
                if (salidaActiva == null || !sal.SiempreAbierta)
                    salidaActiva = sal;
            }

            RestaurarSignosDelMundoActivoDesde(estadoPartida);
            ResolverElementosDeOtrosMundos();
            ActualizarSalida(inmediato: true);
            ActualizarCuadroDelJugadorEnOficina();

            controladorDeRegreso = FindAnyObjectByType<ControladorDeRegreso>();
            if (controladorDeRegreso)
                controladorDeRegreso.InicializarConGestor(this);
            else if (horaDelDia)
                horaDelDia.FraccionFija = null;
        }

        public bool TryObtenerElemento(string id, out ElementoDelCuadro elemento) =>
            indiceElementos.TryGetValue(id, out elemento);

        public bool TryObtenerSignoGramatica(string id, out Signo signo)
        {
            if (indiceElementos.TryGetValue(id, out ElementoDelCuadro elem) && elem is Signo s)
            {
                signo = s;
                return true;
            }
            signo = null;
            return false;
        }

        public SignoEnEscena BuscarSignoEnEscena(string idSigno) =>
            signosPorId.TryGetValue(idSigno, out SignoEnEscena s) ? s : null;

        public DatosDeMundo BuscarDatosDeMundoPorId(string idMundo)
        {
            if (mundos == null || string.IsNullOrWhiteSpace(idMundo)) return null;
            for (int i = 0; i < mundos.Length; i++)
                if (mundos[i] && string.Equals(mundos[i].idMundo, idMundo, StringComparison.Ordinal))
                    return mundos[i];
            return null;
        }

        /// <summary>
        /// Devuelve el estado guardado real de un signo rehecho en cualquier mundo (memoria, gramática activa o disco),
        /// incluyendo la persona elegida, la forma y la paleta exacta.
        /// </summary>
        public SignoGuardado BuscarSignoGuardadoEnPartida(string idMundo, string idSigno)
        {
            if (string.IsNullOrWhiteSpace(idSigno)) return null;

            if (mundoActivo != null && (string.IsNullOrEmpty(idMundo) || idMundo == mundoActivo.idMundo) &&
                TryObtenerSignoGramatica(idSigno, out Signo vivo) && gramatica != null &&
                gramatica.SignosRehechos.TryGetValue(vivo, out ResultadoDeSoltar res))
            {
                DatosDeSigno ds = mundoActivo.BuscarSigno(idSigno);
                UsoDato uso = ds ? ds.BuscarUso(res.Propuesta.QuienLaUsa?.Id) : null;
                Color[] paletaColores = null;
                if (uso != null && uso.paleta is { Length: >= 4 })
                {
                    paletaColores = new Color[4];
                    for (int c = 0; c < 4; c++) paletaColores[c] = uso.paleta[c];
                }
                return new SignoGuardado
                {
                    idMundo = mundoActivo.idMundo,
                    idSigno = idSigno,
                    forma = res.Propuesta.Forma,
                    idCosa = res.Propuesta.Cosa?.Id,
                    idPersona = res.Propuesta.QuienLaUsa?.Id,
                    paleta = res.Paleta,
                    esSignoClave = ds != null && (ds.esSignoClave || ds.idSigno == mundoActivo.idSignoPigmento),
                    paletaColores = paletaColores,
                    conExtremoAbierto = res.ConExtremoAbierto,
                };
            }

            SignoGuardado enMemoria = estadoPartida?.BuscarSignoRehecho(idMundo, idSigno);
            if (enMemoria != null) return enMemoria;

            if (progreso.IntentarCargar(out DatosDeProgreso enDisco))
                return enDisco.BuscarSignoRehecho(idMundo, idSigno);

            return null;
        }

        public bool EstaSignoRehechoEnPartida(string idMundo, string idSigno) =>
            BuscarSignoGuardadoEnPartida(idMundo, idSigno) != null;

        /// <summary>
        /// Actualiza el aspecto (color, uso y paleta real, o grisalla) de todo elemento que proviene de otro mundo.
        /// Aunque el origen siga sin rehacer, el elemento sirve igual en la gramática.
        /// </summary>
        public void ResolverElementosDeOtrosMundos()
        {
            foreach (SignoEnEscena signo in signosPorId.Values)
            {
                if (!signo) continue;
                for (int i = 0; i < signo.Puntos.Count; i++)
                {
                    PuntoDeElemento p = signo.Puntos[i];
                    if (!p || !p.VieneDeOtroMundo) continue;
                    SignoGuardado guardado = BuscarSignoGuardadoEnPartida(p.IdMundoOrigen, p.IdSignoOrigen);
                    DatosDeMundo datosOrigen = BuscarDatosDeMundoPorId(p.IdMundoOrigen);
                    p.AplicarEstadoOtroMundo(guardado != null, guardado, datosOrigen);
                }
            }
        }

        public void AlRehacerSigno(SignoEnEscena signoEnEscena, ResultadoDeSoltar resultado)
        {
            if (!signoEnEscena || resultado == null || !resultado.Resiste) return;

            var pares = new List<(string, string)>(resultado.Vinculos.Count);
            for (int i = 0; i < resultado.Vinculos.Count; i++)
                pares.Add((resultado.Vinculos[i].Primero.Id, resultado.Vinculos[i].Segundo.Id));

            var partesIds = new List<string>(resultado.PartesUnidas.Count);
            for (int i = 0; i < resultado.PartesUnidas.Count; i++)
                partesIds.Add(resultado.PartesUnidas[i].Id);

            var nombresIds = new List<string>(resultado.NombresRespaldados.Count);
            for (int i = 0; i < resultado.NombresRespaldados.Count; i++)
                nombresIds.Add(resultado.NombresRespaldados[i].Id);

            signoEnEscena.AplicarRehecho(
                resultado.Propuesta.Forma,
                resultado.Propuesta.QuienLaUsa.Id,
                resultado.Paleta,
                pares,
                inmediato: false,
                partesUnidas: partesIds,
                nombresRespaldados: nombresIds);

            // Corta al instante cualquier resto del aviso de vínculo débil al rehacer el signo.
            if (!avisoSimulacro) avisoSimulacro = FindAnyObjectByType<AvisoSimulacro>();
            if (avisoSimulacro) avisoSimulacro.FijarInmediato(0f);

            AplicarEfectoEnFigura(signoEnEscena.Datos, resultado.Propuesta.QuienLaUsa.Id);

            bool estabaAbierta = salidaActiva && salidaActiva.EstaAbierta;
            ActualizarSalida(inmediato: false);
            if (!estabaAbierta && salidaActiva && salidaActiva.EstaAbierta)
                AlAbrirSalida?.Invoke();

            GuardarProgreso();
            ResolverElementosDeOtrosMundos();
            AlSignoRehecho?.Invoke(signoEnEscena, resultado);
        }

        public void NotificarPrimerEncuadreDeSigno(SignoEnEscena signo)
        {
            if (!signo || signo.EstaRehecho) return;
            if (!capturadorPrimerCuadro)
            {
                if (!TryGetComponent(out capturadorPrimerCuadro)) capturadorPrimerCuadro = gameObject.AddComponent<CapturadorPrimerCuadro>();
                capturadorPrimerCuadro.Preparar(this);
            }
            capturadorPrimerCuadro.IntentarCapturar(signo);
        }

        public void GuardarProgreso()
        {
            if (mundoActivo == null || gramatica == null) return;

            capturadorPrimerCuadro?.CompletarPendiente();
            SincronizarEstadoEnMemoriaConMundoActivo();
            progreso.Guardar(estadoPartida);
        }

        public bool Continuar()
        {
            if (!progreso.IntentarCargar(out DatosDeProgreso datos)) return false;

            estadoPartida = datos.Clonar();
            MigrarSalidasHeredadasSiEsNecesario(estadoPartida);
            int indiceDestino = BuscarIndiceMundo(estadoPartida.mundoActual);
            if (indiceDestino < 0) indiceDestino = indiceMundoActivo;

            DatosDeMundo destino = mundos != null && indiceDestino < mundos.Length ? mundos[indiceDestino] : null;
            if (destino != null && destino != mundoActivo && PuedeCargarEscena(destino.nombreEscena))
            {
                StartCoroutine(TransicionarAMundo(indiceDestino, porSalidaCompletada: false, usarPosicionGuardada: true, conservarAnterior: false));
                return true;
            }

            AplicarEstadoCargadoEnMundoActual(usarPosicionGuardada: true);
            return true;
        }

        public IEnumerator ContinuarYEsperar()
        {
            if (!progreso.IntentarCargar(out DatosDeProgreso datos)) yield break;

            estadoPartida = datos.Clonar();
            MigrarSalidasHeredadasSiEsNecesario(estadoPartida);
            int indiceDestino = BuscarIndiceMundo(estadoPartida.mundoActual);
            if (indiceDestino < 0) indiceDestino = indiceMundoActivo;

            DatosDeMundo destino = mundos != null && indiceDestino < mundos.Length ? mundos[indiceDestino] : null;
            if (destino != null && destino != mundoActivo && PuedeCargarEscena(destino.nombreEscena))
                yield return TransicionarAMundo(indiceDestino, porSalidaCompletada: false, usarPosicionGuardada: true, conservarAnterior: false);
            else
                AplicarEstadoCargadoEnMundoActual(usarPosicionGuardada: true);
        }

        IEnumerator EmpezarAlTerminarElViaje()
        {
            yield return new WaitUntil(() => !EnTransicionDeMundo);
            EmpezarDeNuevo();
        }

        /// <summary>Borra la partida y vuelve siempre al muelle del primer mundo, se esté donde se esté.</summary>
        public void EmpezarDeNuevo()
        {
            if (EnTransicionDeMundo) { StartCoroutine(EmpezarAlTerminarElViaje()); return; }
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            camara?.CancelarCelebracion();
            controlador?.CancelarEsperaDudar();
            avisoSimulacro?.FijarInmediato(0f);
            capturadorPrimerCuadro?.CancelarCaptura();
            progreso.Borrar();
            DatosDeMundo primero = mundos is { Length: > 0 } ? mundos[0] : null;
            estadoPartida = new DatosDeProgreso { mundoActual = primero ? primero.idMundo : "mundo-1" };
            RestablecerEstadoEnMemoria();
            ActualizarCuadroDelJugadorEnOficina();
            if (figura)
            {
                figura.Definicion = 0f;
                figura.LimpiarMancha();
            }

            if (primero && primero != mundoActivo)
            {
                if (PuedeCargarEscena(primero.nombreEscena))
                {
                    StartCoroutine(TransicionarAMundo(0, porSalidaCompletada: false, usarPosicionGuardada: false, llegada: posicionInicial, conservarAnterior: false, guardarAlLlegar: false));
                    return;
                }
                InicializarMundo(0);
            }
            if (primero) estadoPartida.RegistrarMundoVisitado(primero.idMundo);
            ResolverElementosDeOtrosMundos();

            if (figura)
            {
                MoverFiguraA(posicionInicial);
                if (horaDelDia) horaDelDia.AplicarParaZ(figura.transform.position.z);
            }

            ActualizarSalida(inmediato: true);
            if (camara) camara.Actualizar(0f, inmediato: true);
        }

        public void VolverAlTitulo()
        {
            StartCoroutine(VolverAlTituloYEsperar());
        }

        public IEnumerator VolverAlTituloYEsperar()
        {
            if (EnTransicionDeMundo) yield return new WaitUntil(() => !EnTransicionDeMundo);
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            camara?.CancelarCelebracion();
            controlador?.CancelarEsperaDudar();
            avisoSimulacro?.FijarInmediato(0f);
            if (menu) menu.EnSecuenciaFinal = false;

            DatosDeMundo primero = mundos is { Length: > 0 } ? mundos[0] : null;
            if (primero && primero != mundoActivo && PuedeCargarEscena(primero.nombreEscena))
            {
                yield return TransicionarAMundo(0, porSalidaCompletada: false, usarPosicionGuardada: false, llegada: posicionInicial, conservarAnterior: false, guardarAlLlegar: false);
            }
            else
            {
                if (horaDelDia) horaDelDia.FraccionFija = null;
                if (figura)
                {
                    MoverFiguraA(posicionInicial);
                    if (horaDelDia) horaDelDia.AplicarParaZ(posicionInicial.z);
                }
                if (camara) camara.Actualizar(0f, inmediato: true);
            }

            if (fundido) fundido.FijarInmediato(0f);
            if (menu) menu.MostrarTitulo();
        }

        public void EntrarEnMundoVisitado(string idONombreMundo, bool desdeTitulo = false)
        {
            if (EnTransicionDeMundo) return;
            if (progreso.IntentarCargar(out DatosDeProgreso enDisco) &&
                (desdeTitulo || enDisco.signosRehechos.Count >= estadoPartida.signosRehechos.Count))
            {
                estadoPartida = enDisco.Clonar();
                MigrarSalidasHeredadasSiEsNecesario(estadoPartida);
            }
            int indice = BuscarIndiceMundo(idONombreMundo);
            if (indice < 0) return;
            if (mundos[indice] == mundoActivo)
            {
                AplicarEstadoCargadoEnMundoActual(usarPosicionGuardada: false);
                return;
            }
            StartCoroutine(TransicionarAMundo(indice, porSalidaCompletada: false, usarPosicionGuardada: false, conservarAnterior: !desdeTitulo));
        }

        public void AbrirCreditosDesdeFinal()
        {
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            if (fundido) fundido.FijarInmediato(0f);
            if (menu)
            {
                menu.EnSecuenciaFinal = false;
                menu.AbrirCreditos();
            }
        }

        public IEnumerator IrAMundo(string idONombreMundo)
        {
            int indice = BuscarIndiceMundo(idONombreMundo);
            if (indice < 0) yield break;
            yield return TransicionarAMundo(indice, porSalidaCompletada: false, usarPosicionGuardada: false);
        }

        public IEnumerator IrAMundo(int indiceMundo)
        {
            if (mundos == null || indiceMundo < 0 || indiceMundo >= mundos.Length) yield break;
            yield return TransicionarAMundo(indiceMundo, porSalidaCompletada: false, usarPosicionGuardada: false);
        }

        /// <summary>
        /// Cambia al mundo indicado dentro de la misma escena (sin descargar ni cargar escenas de disco),
        /// útil en pruebas de la cadena de cinco mundos. Conserva lo rehecho al volver a un mundo visitado.
        /// </summary>
        public bool CambiarMundoEnMemoria(int indiceDestino, bool marcarAnteriorCompletado = false)
        {
            if (mundos == null || indiceDestino < 0 || indiceDestino >= mundos.Length) return false;
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            camara?.CancelarCelebracion();
            controlador?.CancelarEsperaDudar();
            avisoSimulacro?.FijarInmediato(0f);

            if (mundoActivo != null)
            {
                SincronizarEstadoEnMemoriaConMundoActivo();
                if (marcarAnteriorCompletado)
                    RegistrarMundoCompletadoYDefinicion(mundoActivo);
            }

            RestablecerEstadoEnMemoria();
            InicializarMundo(indiceDestino);
            AplicarFiguraDesdeEstado(mundoActivo.posicionEntrada, respetarPosicionGuardada: false);
            GuardarProgreso();
            AlCambiarDeMundo?.Invoke(mundoActivo);
            return true;
        }

        public bool TodosLosUmbralesRehechos()
        {
            if (mundoActivo == null || gramatica == null) return false;
            if (mundoActivo.signos == null) return true;

            for (int i = 0; i < mundoActivo.signos.Length; i++)
            {
                DatosDeSigno ds = mundoActivo.signos[i];
                if (!ds || !ds.esUmbral || string.IsNullOrWhiteSpace(ds.idSigno)) continue;
                if (!TryObtenerSignoGramatica(ds.idSigno, out Signo s) || !gramatica.SignosRehechos.ContainsKey(s))
                    return false;
            }
            return true;
        }

        public bool TodosLosSignosClaveRehechos()
        {
            if (mundoActivo == null || gramatica == null) return false;
            if (mundoActivo.signosClaveRequeridos == null || mundoActivo.signosClaveRequeridos.Length == 0)
                return false;

            for (int i = 0; i < mundoActivo.signosClaveRequeridos.Length; i++)
            {
                string id = mundoActivo.signosClaveRequeridos[i];
                if (!TryObtenerSignoGramatica(id, out Signo s) || !gramatica.SignosRehechos.ContainsKey(s))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// La salida exige el umbral y los signos clave del mundo.
        /// Al volver a un mundo ya terminado o al cargar una partida guardada antes del cambio, permanece abierta.
        /// </summary>
        public bool PuedeAbrirSalida()
        {
            if (mundoActivo == null || gramatica == null) return false;
            if (estadoPartida != null &&
                (estadoPartida.EstaMundoCompletado(mundoActivo.idMundo) ||
                 estadoPartida.TieneSalidaHeredada(mundoActivo.idMundo)))
            {
                return true;
            }
            return TodosLosUmbralesRehechos() && TodosLosSignosClaveRehechos();
        }

        IEnumerator TransicionarAMundo(int indiceDestino, bool porSalidaCompletada, bool usarPosicionGuardada, Vector3? llegada = null,
            bool conservarAnterior = true, bool guardarAlLlegar = true)
        {
            if (EnTransicionDeMundo || mundos == null || indiceDestino < 0 || indiceDestino >= mundos.Length)
                yield break;

            DatosDeMundo destino = mundos[indiceDestino];
            if (!destino) yield break;

            EnTransicionDeMundo = true;
            capturadorPrimerCuadro?.CompletarPendiente();
            if (movimiento) movimiento.Bloqueado = true;
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            camara?.CancelarCelebracion();
            controlador?.CancelarEsperaDudar();
            avisoSimulacro?.FijarInmediato(0f);

            bool usarFundido = fundido && OpcionesDelJuego.ReducirMovimiento;
            if (usarFundido) yield return fundido.FundirAPapel(0.22f);

            DatosDeMundo anterior = mundoActivo;
            // Al continuar o empezar de nuevo, el mundo cargado no pertenece a la partida: guardarlo borraría su progreso.
            if (anterior != null && conservarAnterior)
            {
                SincronizarEstadoEnMemoriaConMundoActivo();
                if (porSalidaCompletada)
                    RegistrarMundoCompletadoYDefinicion(anterior);
            }

            // Descarga la escena del mundo anterior (y el Muelle al salir del mundo 1 hacia otro).
            if (anterior != null && anterior != destino && !string.IsNullOrWhiteSpace(anterior.nombreEscena))
            {
                Scene escenaAnterior = SceneManager.GetSceneByName(anterior.nombreEscena);
                if (escenaAnterior.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(escenaAnterior);

                if (anterior.orden == 1 && destino.orden != 1)
                {
                    Scene muelle = SceneManager.GetSceneByName("Muelle");
                    if (muelle.isLoaded)
                        yield return SceneManager.UnloadSceneAsync(muelle);
                }
            }

            // Al volver al mundo 1, recarga también el Muelle si se había descargado.
            if (destino.orden == 1 && PuedeCargarEscena("Muelle") && !SceneManager.GetSceneByName("Muelle").isLoaded)
                yield return SceneManager.LoadSceneAsync("Muelle", LoadSceneMode.Additive);

            if (!string.IsNullOrWhiteSpace(destino.nombreEscena) && !SceneManager.GetSceneByName(destino.nombreEscena).isLoaded)
                yield return SceneManager.LoadSceneAsync(destino.nombreEscena, LoadSceneMode.Additive);

            InicializarMundo(indiceDestino);
            Vector3 entrada = usarPosicionGuardada && estadoPartida.tienePosicionFigura
                ? estadoPartida.posicionFigura
                : llegada ?? destino.posicionEntrada;
            if (!controladorDeRegreso)
                AplicarFiguraDesdeEstado(entrada, usarPosicionGuardada);
            else
                MoverFiguraA(entrada, Quaternion.Euler(0f, 180f, 0f));

            if (controlador) controlador.AlternarTrazado = ResolverAlternarTrazadoEfectivo();
            if (figura && horaDelDia) horaDelDia.AplicarParaZ(figura.transform.position.z);
            if (camara) camara.Actualizar(0f, inmediato: true);

            if (guardarAlLlegar) GuardarProgreso();
            if (usarFundido) yield return fundido.VolverDelPapel(0.26f);
            if (movimiento && (!menu || (!menu.Abierto && !menu.EnSecuenciaFinal)))
                movimiento.Bloqueado = false;
            EnTransicionDeMundo = false;
            AlCambiarDeMundo?.Invoke(mundoActivo);
        }

        void AplicarEstadoCargadoEnMundoActual(bool usarPosicionGuardada)
        {
            if (camara && camara.EstaEncuadrando) camara.SalirDeSigno(inmediato: true);
            camara?.CancelarCelebracion();
            controlador?.CancelarEsperaDudar();
            avisoSimulacro?.FijarInmediato(0f);
            RestablecerEstadoEnMemoria();

            if (controlador) controlador.AlternarTrazado = ResolverAlternarTrazadoEfectivo();

            RestaurarSignosDelMundoActivoDesde(estadoPartida);
            ResolverElementosDeOtrosMundos();

            Vector3 destinoPos = usarPosicionGuardada && estadoPartida.tienePosicionFigura
                ? estadoPartida.posicionFigura
                : (mundoActivo ? mundoActivo.posicionEntrada : posicionInicial);
            AplicarFiguraDesdeEstado(destinoPos, usarPosicionGuardada);

            ActualizarSalida(inmediato: true);
            ActualizarCuadroDelJugadorEnOficina();
            if (figura && horaDelDia) horaDelDia.AplicarParaZ(figura.transform.position.z);
            if (camara) camara.Actualizar(0f, inmediato: true);
        }

        void AplicarFiguraDesdeEstado(Vector3 posicionDestino, bool respetarPosicionGuardada)
        {
            if (!figura) return;
            figura.Definicion = Mathf.Clamp01(Mathf.Max(estadoPartida.definicionFigura, estadoPartida.ContarMundosConAvance() * 0.2f));
            figura.LimpiarMancha();

            if (estadoPartida.manchasPorMundo is { Count: > 0 })
            {
                for (int i = 0; i < estadoPartida.manchasPorMundo.Count; i++)
                {
                    ManchaDeMundoGuardada m = estadoPartida.manchasPorMundo[i];
                    if (m != null) figura.FijarManchaDeMundo(m.idMundo, m.ordenMundo, m.pigmento);
                }
            }
            else if (estadoPartida.tienePigmentoFigura)
            {
                figura.FijarMancha(estadoPartida.pigmentoFigura);
            }

            if (!respetarPosicionGuardada || estadoPartida.tienePosicionFigura)
                MoverFiguraA(posicionDestino);
        }

        void RestaurarSignosDelMundoActivoDesde(DatosDeProgreso datos)
        {
            if (datos == null || mundoActivo == null || gramatica == null) return;
            datos.NormalizarListas();

            foreach (SignoGuardado sg in datos.signosRehechos)
            {
                if (sg == null || sg.idMundo != mundoActivo.idMundo) continue;
                if (!TryObtenerSignoGramatica(sg.idSigno, out Signo s)) continue;

                Cosa cosa = null;
                if (!string.IsNullOrWhiteSpace(sg.idCosa) && TryObtenerElemento(sg.idCosa, out ElementoDelCuadro ec) && ec is Cosa c)
                    cosa = c;
                if (!TryObtenerElemento(sg.idPersona, out ElementoDelCuadro ep) || ep is not Persona persona) continue;

                var vinculosElem = new List<(ElementoDelCuadro, ElementoDelCuadro)>();
                var vinculosIds = new List<(string, string)>();
                if (sg.vinculos != null)
                {
                    foreach (ParVinculoGuardado v in sg.vinculos)
                    {
                        if (v == null) continue;
                        if (TryObtenerElemento(v.primero, out ElementoDelCuadro a) &&
                            TryObtenerElemento(v.segundo, out ElementoDelCuadro b))
                        {
                            vinculosElem.Add((a, b));
                            vinculosIds.Add((v.primero, v.segundo));
                        }
                    }
                }

                if (!gramatica.RestaurarRehecho(s, sg.forma, cosa, persona, vinculosElem)) continue;
                if (signosPorId.TryGetValue(sg.idSigno, out SignoEnEscena enEscena))
                {
                    enEscena.AplicarRehecho(
                        sg.forma, sg.idPersona, sg.paleta, vinculosIds, inmediato: true,
                        partesUnidas: sg.partesUnidas,
                        nombresRespaldados: sg.nombresRespaldados);
                }
            }
        }

        void SincronizarEstadoEnMemoriaConMundoActivo()
        {
            if (mundoActivo == null || gramatica == null) return;
            estadoPartida.NormalizarListas();
            estadoPartida.version = DatosDeProgreso.VersionActual;
            estadoPartida.mundoActual = mundoActivo.idMundo;
            estadoPartida.RegistrarMundoVisitado(mundoActivo.idMundo);
            estadoPartida.definicionFigura = figura ? figura.Definicion : estadoPartida.definicionFigura;
            estadoPartida.tienePigmentoFigura = figura && figura.TieneMancha;
            if (figura && figura.TieneMancha) estadoPartida.pigmentoFigura = figura.PigmentoMancha;
            estadoPartida.alternarTrazado = controlador && controlador.AlternarTrazado;
            estadoPartida.salidaAbierta = salidaActiva && salidaActiva.EstaAbierta;
            if (figura)
            {
                estadoPartida.posicionFigura = figura.transform.position;
                estadoPartida.tienePosicionFigura = true;
            }

            // Sustituye solo los signos rehechos del mundo activo, conservando intactos los de otros mundos.
            estadoPartida.signosRehechos.RemoveAll(s => s == null || s.idMundo == mundoActivo.idMundo);
            foreach (var par in gramatica.SignosRehechos)
            {
                ResultadoDeSoltar r = par.Value;
                DatosDeSigno datoSigno = mundoActivo.BuscarSigno(par.Key.Id);
                UsoDato usoDato = datoSigno ? datoSigno.BuscarUso(r.Propuesta.QuienLaUsa?.Id) : null;
                Color[] paletaGuardada = null;
                if (usoDato != null && usoDato.paleta is { Length: >= 4 })
                {
                    paletaGuardada = new Color[4];
                    for (int c = 0; c < 4; c++) paletaGuardada[c] = usoDato.paleta[c];
                }

                var guardado = new SignoGuardado
                {
                    idMundo = mundoActivo.idMundo,
                    idSigno = par.Key.Id,
                    forma = r.Propuesta.Forma,
                    idCosa = r.Propuesta.Cosa?.Id,
                    idPersona = r.Propuesta.QuienLaUsa?.Id,
                    paleta = r.Paleta,
                    esSignoClave = datoSigno != null && (datoSigno.esSignoClave || datoSigno.idSigno == mundoActivo.idSignoPigmento),
                    paletaColores = paletaGuardada,
                    conExtremoAbierto = r.ConExtremoAbierto,
                };
                for (int i = 0; i < r.Vinculos.Count; i++)
                {
                    guardado.vinculos.Add(new ParVinculoGuardado
                    {
                        primero = r.Vinculos[i].Primero.Id,
                        segundo = r.Vinculos[i].Segundo.Id,
                    });
                }
                for (int i = 0; i < r.PartesUnidas.Count; i++)
                    guardado.partesUnidas.Add(r.PartesUnidas[i].Id);
                for (int i = 0; i < r.NombresRespaldados.Count; i++)
                    guardado.nombresRespaldados.Add(r.NombresRespaldados[i].Id);

                estadoPartida.RegistrarSignoRehecho(guardado);
            }
        }

        void RestablecerEstadoEnMemoria()
        {
            gramatica?.Reiniciar();
            foreach (SignoEnEscena s in signosPorId.Values)
                s.RetirarRehecho();
        }

        void AplicarEfectoEnFigura(DatosDeSigno datosSigno, string idPersona)
        {
            if (!datosSigno || mundoActivo == null) return;
            if (datosSigno.idSigno != mundoActivo.idSignoPigmento && !datosSigno.esSignoClave) return;

            UsoDato uso = datosSigno.BuscarUso(idPersona);
            if (uso != null)
            {
                estadoPartida.RegistrarManchaDeMundo(mundoActivo.idMundo, mundoActivo.orden, uso.pigmentoFigura);
                if (figura) figura.FijarManchaDeMundo(mundoActivo.idMundo, mundoActivo.orden, uso.pigmentoFigura);
            }

            ActualizarDefinicionFigura();
        }

        void RegistrarMundoCompletadoYDefinicion(DatosDeMundo completado)
        {
            if (!completado) return;
            estadoPartida.RegistrarMundoCompletado(completado.idMundo);
            ActualizarDefinicionFigura();
        }

        void ActualizarDefinicionFigura()
        {
            float objetivoDefinicion = Mathf.Clamp01(estadoPartida.ContarMundosConAvance() * 0.2f);
            if (estadoPartida.definicionFigura < objetivoDefinicion)
                estadoPartida.definicionFigura = objetivoDefinicion;
            if (figura && figura.Definicion < estadoPartida.definicionFigura)
                figura.Definicion = estadoPartida.definicionFigura;
        }

        void ActualizarSalida(bool inmediato)
        {
            if (gramatica == null) return;
            bool abrir = PuedeAbrirSalida();
            for (int i = 0; i < salidasDelMundo.Count; i++)
            {
                SalidaDeMundo sal = salidasDelMundo[i];
                if (!sal) continue;
                sal.ActualizarProgreso(
                    id => TryObtenerSignoGramatica(id, out Signo s) && gramatica.SignosRehechos.ContainsKey(s),
                    abrir,
                    inmediato);
            }
        }

        void MigrarSalidasHeredadasSiEsNecesario(DatosDeProgreso datos)
        {
            if (datos == null || datos.version >= DatosDeProgreso.VersionActual || mundos == null) return;
            datos.NormalizarListas();

            int mayorOrden = 0;
            for (int i = 0; i < mundos.Length; i++)
            {
                DatosDeMundo dm = mundos[i];
                if (!dm) continue;
                if (string.Equals(datos.mundoActual, dm.idMundo, StringComparison.Ordinal) ||
                    datos.EstaMundoVisitado(dm.idMundo) ||
                    datos.EstaMundoCompletado(dm.idMundo))
                {
                    if (dm.orden > mayorOrden) mayorOrden = dm.orden;
                }
            }

            for (int i = 0; i < mundos.Length; i++)
            {
                DatosDeMundo dm = mundos[i];
                if (!dm || dm.orden >= 6) continue;

                bool clavesHechas = dm.signosClaveRequeridos != null && dm.signosClaveRequeridos.Length > 0;
                if (clavesHechas)
                {
                    for (int k = 0; k < dm.signosClaveRequeridos.Length; k++)
                    {
                        if (!datos.SignoEstaRehecho(dm.idMundo, dm.signosClaveRequeridos[k]))
                        {
                            clavesHechas = false;
                            break;
                        }
                    }
                }

                bool actualAbierta = datos.salidaAbierta && string.Equals(datos.mundoActual, dm.idMundo, StringComparison.Ordinal);
                bool mundoSuperado = dm.orden > 0 && dm.orden < mayorOrden;

                if (datos.EstaMundoCompletado(dm.idMundo) || clavesHechas || actualAbierta || mundoSuperado)
                    datos.RegistrarSalidaHeredada(dm.idMundo);
            }
        }

        void ActualizarCuadroDelJugadorEnOficina()
        {
            CuadroDelJugadorEnVenta visor = FindAnyObjectByType<CuadroDelJugadorEnVenta>();
            if (!visor && mundoActivo && string.Equals(mundoActivo.idMundo, "mundo-4", StringComparison.Ordinal))
            {
                GameObject cuadroGo = GameObject.Find("PrimerCuadroEnVenta");
                if (cuadroGo)
                {
                    visor = cuadroGo.AddComponent<CuadroDelJugadorEnVenta>();
                    Transform lienzo = cuadroGo.transform.Find("LienzoCuadroVenta");
                    visor.Preparar(lienzo ? lienzo.GetComponent<Renderer>() : null,
                        new Vector3(0f, 0.086f, -0.009f), new Vector2(1.344f, 0.756f));
                }
            }
            if (visor) visor.ActualizarDesde(progreso);
        }

        void MoverFiguraA(Vector3 destino, Quaternion? rotacion = null)
        {
            if (!figura) return;
            var cc = figura.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            figura.transform.SetPositionAndRotation(destino, rotacion ?? Quaternion.identity);
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
            HiloDeTinta hilo = figura.GetComponentInChildren<HiloDeTinta>();
            if (hilo) hilo.Reiniciar();
        }

        void NotificarSalidaCruzada(SalidaDeMundo salida)
        {
            bool esSalidaPrincipal = salida == null || !salida.SiempreAbierta;
            if (esSalidaPrincipal && mundoActivo != null)
                RegistrarMundoCompletadoYDefinicion(mundoActivo);

            GuardarProgreso();
            AlCompletarMundo?.Invoke();

            int indiceDestino = ResolverIndiceDestino(salida);
            if (indiceDestino >= 0 && indiceDestino != indiceMundoActivo &&
                PuedeCargarEscena(mundos[indiceDestino].nombreEscena))
            {
                StartCoroutine(TransicionarAMundo(indiceDestino, porSalidaCompletada: esSalidaPrincipal, usarPosicionGuardada: false));
            }
        }

        int ResolverIndiceDestino(SalidaDeMundo salida)
        {
            if (mundos == null || mundos.Length == 0) return -1;
            if (salida && !string.IsNullOrWhiteSpace(salida.IdMundoDestino))
            {
                int porSalida = BuscarIndiceMundo(salida.IdMundoDestino);
                if (porSalida >= 0) return porSalida;
            }
            if (mundoActivo && !string.IsNullOrWhiteSpace(mundoActivo.nombreSiguienteMundo))
            {
                // Un destino con nombre que aún no existe deja la salida sin viaje; nunca salta a otro mundo.
                return BuscarIndiceMundo(mundoActivo.nombreSiguienteMundo);
            }
            // Solo cae al siguiente en lista si su orden es consecutivo (evita saltar de Mundo 1 a Regreso si faltan 2..5).
            if (indiceMundoActivo + 1 < mundos.Length && mundoActivo && mundos[indiceMundoActivo + 1] &&
                mundos[indiceMundoActivo + 1].orden == mundoActivo.orden + 1)
            {
                return indiceMundoActivo + 1;
            }
            return -1;
        }

        int BuscarIndiceMundo(string idONombre)
        {
            if (mundos == null || string.IsNullOrWhiteSpace(idONombre)) return -1;
            for (int i = 0; i < mundos.Length; i++)
            {
                if (!mundos[i]) continue;
                if (string.Equals(mundos[i].idMundo, idONombre, StringComparison.Ordinal) ||
                    string.Equals(mundos[i].nombreEscena, idONombre, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        static bool PuedeCargarEscena(string nombreEscena) =>
            !string.IsNullOrWhiteSpace(nombreEscena) && Application.CanStreamedLevelBeLoaded(nombreEscena);

        bool ResolverAlternarTrazadoEfectivo() =>
            OpcionesDelJuego.Almacen.ExisteArchivo
                ? OpcionesDelJuego.AlternarTrazado
                : (estadoPartida.alternarTrazado || OpcionesDelJuego.AlternarTrazado);

        void DesconectarSalidas()
        {
            for (int i = 0; i < salidasDelMundo.Count; i++)
                if (salidasDelMundo[i]) salidasDelMundo[i].AlCruzarConSalida -= NotificarSalidaCruzada;
        }
    }
}
