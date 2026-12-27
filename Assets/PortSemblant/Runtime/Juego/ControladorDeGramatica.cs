using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Capa jugable de la gramática del signo: recorre elementos con ratón libre o mando y teclado,
    /// traza y borra vínculos desde el hilo de tinta, muestra formas pintadas sobre el letrero,
    /// sigue huellas fuera del primer cuadro en Rastrear, deja extremos abiertos en Dudar,
    /// avisa cuando la firmeza es débil, muestra el cartel de absorción y suelta al caminar fuera del cuadro.
    /// </summary>
    public sealed class ControladorDeGramatica : MonoBehaviour
    {
        public const string IdExtremoAbierto = "__extremo_abierto__";

        struct Candidato
        {
            public bool EsForma;
            public bool EsExtremoLibre;
            public string Id;
            public PuntoDeElemento Punto;
            public Vector3 PosicionMundo;
            public Vector2 PosicionPantalla;
        }

        [SerializeField] bool alternarTrazado;

        GestorDeMundo gestor;
        CamaraCompuesta camaraCompuesta;
        Camera cam;
        HiloDeTinta hiloFigura;
        TrazadorDeTinta trazador;
        SelectorDeFormasEnLetrero selectorFormas;
        CartelDeAbsorcion cartelAbsorcion;

        SignoEnEscena signoActivo;
        SignoEnEscena signoCercanoPrevio;
        SignoEnEscena signoEsperandoDudar;
        Vector3 origenApartarseDudar;
        Vector3 puntaExtremoAbiertoMundo;
        bool tienePuntaExtremoPersonalizada;
        int nivelSeguimientoRastro;

        PuntoDeElemento origenTrazo;
        bool trazando;
        bool trazoPorToques;
        float instantePulso;
        const float DuracionToque = 0.35f;
        bool modoRaton;
        string candidatoEnfocadoId;
        bool candidatoEnfocadoEsForma;
        Vector3 puntoMundoLibre;
        const float CicloAltavoz = 3.6f;

        Vector2 ultimaPosicionRaton;
        bool posicionRatonInicializada;
        int ignorarEntradaHastaFotograma = -1;
        float enfriamientoSalto;
        bool navegacionNeutral = true;
        float debilidadDelVinculo;

        readonly List<Candidato> candidatos = new();
        readonly List<(Vector3 a, Vector3 b)> segmentosBuffer = new();
        readonly List<Transform> ventanaRastroBuffer = new();

        InputAction accionTrazar;
        InputAction accionCancelarTrazo;
        InputAction accionPosicionRaton;
        InputAction accionDeltaRaton;
        InputAction accionNavegar;

        public event Action<ResultadoDeSoltar> AlSoltarResultado;
        public event Action<(string Encuadrado, string Otro)> AlDistinguir;
        public event Action<float> AlCambiarDebilidad;

        public bool AlternarTrazado
        {
            get => alternarTrazado;
            set => alternarTrazado = value;
        }

        public SignoEnEscena SignoActivo => signoActivo;
        public SignoEnEscena SignoEsperandoDudar => signoEsperandoDudar;
        public bool EstaTrazando => trazando;
        public bool EstaSiguiendoRastro => signoActivo && signoActivo.Encuadrable && signoActivo.Encuadrable.TieneCuadroDinamico;
        public bool EstaEsperandoApartarse => signoEsperandoDudar && gestor?.Gramatica != null && gestor.Gramatica.EstaEsperandoApartarse;
        public bool AvisoDebilActivo { get; private set; }
        /// <summary>Debilidad del vínculo actual en [0, 1]; enlaza directamente con <c>AvisoSimulacro.Valor</c>.</summary>
        public float DebilidadDelVinculo => debilidadDelVinculo;
        public bool AbsorcionVisible => cartelAbsorcion && cartelAbsorcion.Visible;
        public Falta UltimasFaltas => cartelAbsorcion ? cartelAbsorcion.UltimasFaltas : Falta.Ninguna;
        public bool FormasVisibles => selectorFormas && selectorFormas.Visible;
        public string CandidatoEnfocadoId => candidatoEnfocadoId;
        public bool CandidatoEnfocadoEsForma => candidatoEnfocadoEsForma;
        public Vector3 PuntoDeTintaMundo => puntoMundoLibre;

        public void Preparar(GestorDeMundo g, CamaraCompuesta camComp, HiloDeTinta hilo)
        {
            gestor = g;
            camaraCompuesta = camComp;
            cam = camComp ? camComp.GetComponent<Camera>() : Camera.main;
            hiloFigura = hilo;

            trazador = GetComponent<TrazadorDeTinta>() ?? gameObject.AddComponent<TrazadorDeTinta>();
            selectorFormas = GetComponent<SelectorDeFormasEnLetrero>() ?? gameObject.AddComponent<SelectorDeFormasEnLetrero>();
            cartelAbsorcion = GetComponent<CartelDeAbsorcion>() ?? gameObject.AddComponent<CartelDeAbsorcion>();

            if (camaraCompuesta)
            {
                camaraCompuesta.AlEntrarEnSigno -= AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno -= AlSalirDeSigno;
                camaraCompuesta.AlEntrarEnSigno += AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno += AlSalirDeSigno;
                camaraCompuesta.AlIntentarSalirCaminando = AlIntentarSalirCaminando;
                camaraCompuesta.AlIntentarCancelarSigno = AlIntentarCancelarSigno;
            }
        }

        void Awake()
        {
            ReconstruirAccionesReasignables();

            accionPosicionRaton = new InputAction("PosicionRaton", InputActionType.Value, "<Mouse>/position", expectedControlType: "Vector2");
            accionDeltaRaton = new InputAction("DeltaRaton", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");

            accionNavegar = new InputAction("NavegarCuadro", InputActionType.Value, expectedControlType: "Vector2");
            accionNavegar.AddBinding("<Gamepad>/dpad");
            accionNavegar.AddBinding("<Gamepad>/rightStick");
            accionNavegar.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccionesReasignables;
            OpcionesDelJuego.AlCambiar += SincronizarModoTrazadoDesdeOpciones;
            InputSystem.onDeviceChange += AlCambiarDispositivo;
            ReconstruirAccionesReasignables();
            accionTrazar?.Enable();
            accionCancelarTrazo?.Enable();
            accionPosicionRaton?.Enable();
            accionDeltaRaton?.Enable();
            accionNavegar?.Enable();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesReasignables;
            OpcionesDelJuego.AlCambiar -= SincronizarModoTrazadoDesdeOpciones;
            InputSystem.onDeviceChange -= AlCambiarDispositivo;
            accionTrazar?.Disable();
            accionCancelarTrazo?.Disable();
            accionPosicionRaton?.Disable();
            accionDeltaRaton?.Disable();
            accionNavegar?.Disable();
        }

        void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
        {
            if (dispositivo is not Gamepad) return;
            if (cambio != InputDeviceChange.Removed && cambio != InputDeviceChange.Disconnected) return;
            if (trazando)
            {
                trazando = false;
                origenTrazo = null;
            }
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesReasignables;
            OpcionesDelJuego.AlCambiar -= SincronizarModoTrazadoDesdeOpciones;
            if (camaraCompuesta)
            {
                camaraCompuesta.AlEntrarEnSigno -= AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno -= AlSalirDeSigno;
                camaraCompuesta.AlIntentarSalirCaminando = null;
                camaraCompuesta.AlIntentarCancelarSigno = null;
            }
            accionTrazar?.Dispose();
            accionCancelarTrazo?.Dispose();
            accionPosicionRaton?.Dispose();
            accionDeltaRaton?.Dispose();
            accionNavegar?.Dispose();
        }

        void SincronizarModoTrazadoDesdeOpciones() => alternarTrazado = OpcionesDelJuego.AlternarTrazado;

        void ReconstruirAccionesReasignables()
        {
            bool activar = isActiveAndEnabled || (accionTrazar != null && accionTrazar.enabled);
            accionTrazar?.Disable(); accionTrazar?.Dispose();
            accionCancelarTrazo?.Disable(); accionCancelarTrazo?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string trTec = mapa.ObtenerRuta(AccionControl.Trazar, DispositivoControl.Teclado);
            string trMan = mapa.ObtenerRuta(AccionControl.Trazar, DispositivoControl.Mando);
            string canTec = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Teclado);
            string canMan = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Mando);

            accionTrazar = new InputAction("TrazarVinculo", InputActionType.Button);
            accionTrazar.AddBinding("<Mouse>/leftButton");
            accionTrazar.AddBinding(string.IsNullOrEmpty(trMan) ? "<Gamepad>/buttonSouth" : trMan);
            if (string.Equals(trMan, "<Gamepad>/buttonSouth", StringComparison.OrdinalIgnoreCase))
                accionTrazar.AddBinding("<Gamepad>/rightTrigger");
            accionTrazar.AddBinding(string.IsNullOrEmpty(trTec) ? "<Keyboard>/space" : trTec);
            if (string.Equals(trTec, "<Keyboard>/space", StringComparison.OrdinalIgnoreCase))
                accionTrazar.AddBinding("<Keyboard>/enter");

            accionCancelarTrazo = new InputAction("CancelarTrazo", InputActionType.Button);
            accionCancelarTrazo.AddBinding("<Mouse>/rightButton");
            if (!string.IsNullOrEmpty(canTec)) accionCancelarTrazo.AddBinding(canTec);
            if (!string.IsNullOrEmpty(canMan)) accionCancelarTrazo.AddBinding(canMan);

            if (activar)
            {
                accionTrazar.Enable();
                accionCancelarTrazo.Enable();
            }
        }

        void Update()
        {
            if (!gestor || !camaraCompuesta) return;
            if (!cam) cam = camaraCompuesta.GetComponent<Camera>();

            if (!camaraCompuesta.EstaEncuadrando)
            {
                ActualizarEsperaDudar();
                ActualizarCercaniaFueraDeCuadro();
                return;
            }

            if (!signoActivo) return;

            ActualizarCandidatos();
            if (!camaraCompuesta.BloquearInteraccionExterna && Time.frameCount > ignorarEntradaHastaFotograma)
            {
                ProcesarNavegacion();
                ProcesarAccionTrazado();
            }
            ActualizarVisualesDeCuadro();
        }

        /// <summary>Devuelve la posición en pantalla de un elemento, forma o espacio abierto del cuadro actual.</summary>
        public bool ObtenerPosicionEnPantalla(string id, bool esForma, out Vector2 pantalla)
        {
            pantalla = Vector2.zero;
            if (!cam || !signoActivo) return false;
            ActualizarCandidatos();
            for (int i = 0; i < candidatos.Count; i++)
            {
                if (candidatos[i].Id == id && candidatos[i].EsForma == esForma)
                {
                    pantalla = candidatos[i].PosicionPantalla;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Ejecuta un vínculo directo entre dos identificadores del cuadro actual (ayuda para capturas deterministas).</summary>
        public bool TrazarPorId(string idA, string idB)
        {
            if (!signoActivo) return false;
            PuntoDeElemento a = signoActivo.BuscarPunto(idA);
            PuntoDeElemento b = signoActivo.BuscarPunto(idB);
            if (!a || !b) return false;
            return EjecutarVinculo(a, b);
        }

        /// <summary>En Dudar, suelta el último extremo abierto desde el elemento indicado sin tocar a ninguna persona.</summary>
        public bool DejarExtremoAbiertoPorId(string idOrigen)
        {
            if (!signoActivo) return false;
            PuntoDeElemento origen = signoActivo.BuscarPunto(idOrigen);
            if (!origen) return false;
            return EjecutarDejarExtremoAbierto(origen, signoActivo.PosicionExtremoAbiertoMundo);
        }

        /// <summary>En Rastrear, retrocede un paso en el rastro o vuelve al primer cuadro del signo.</summary>
        public bool VolverEnRastro()
        {
            if (!signoActivo || !signoActivo.Encuadrable || !signoActivo.Encuadrable.TieneCuadroDinamico)
                return false;

            if (nivelSeguimientoRastro > 1)
            {
                nivelSeguimientoRastro--;
                EnfocarVentanaDeRastro(nivelSeguimientoRastro);
            }
            else
            {
                nivelSeguimientoRastro = 0;
                signoActivo.Encuadrable.RestaurarCuadroBase();
            }
            return true;
        }

        /// <summary>En Rastrear, vuelve a enfocar la siguiente huella desbloqueada tras haber regresado al cuadro base.</summary>
        public bool SeguirRastroActual()
        {
            if (!signoActivo || !signoActivo.Datos || !signoActivo.Datos.PideVerbo(VerboDelSigno.Rastrear))
                return false;
            int alcanzadas = gestor?.Gramatica != null ? gestor.Gramatica.HuellasAlcanzadas : 0;
            if (alcanzadas <= 0 || alcanzadas >= signoActivo.Huellas.Count)
                return false;
            nivelSeguimientoRastro = alcanzadas;
            EnfocarVentanaDeRastro(alcanzadas);
            return true;
        }

        /// <summary>Cancela una espera abierta de Dudar al reiniciar, cargar o cambiar de mundo.</summary>
        public void CancelarEsperaDudar()
        {
            if (signoEsperandoDudar)
            {
                signoEsperandoDudar.OcultarExtremoAbierto();
                signoEsperandoDudar.ActualizarMiradaCandidatosDudar(false, Vector3.zero);
                signoEsperandoDudar = null;
            }
            tienePuntaExtremoPersonalizada = false;
        }

        /// <summary>Selecciona una forma pintada sobre el letrero actual.</summary>
        public bool ProponerFormaPorId(string idForma) => SeleccionarForma(idForma);

        /// <summary>Fuerza la actualización visual inmediata en edición o tras una transición en el mismo fotograma.</summary>
        public void RefrescarVisuales()
        {
            if (!signoActivo) return;
            ActualizarCandidatos();
            ActualizarVisualesDeCuadro();
        }

        void ActualizarEsperaDudar()
        {
            if (!signoEsperandoDudar || gestor?.Gramatica == null) return;
            GramaticaDelSigno gramatica = gestor.Gramatica;
            if (!gramatica.EstaEsperandoApartarse)
            {
                CancelarEsperaDudar();
                return;
            }

            Vector3 punta = tienePuntaExtremoPersonalizada ? puntaExtremoAbiertoMundo : signoEsperandoDudar.PosicionExtremoAbiertoMundo;
            Vector3 posFigura = gestor.Figura ? gestor.Figura.transform.position : origenApartarseDudar;
            Vector3 delta = posFigura - origenApartarseDudar;
            delta.y = 0f;
            float distancia = delta.magnitude;

            CandidatoDudarEnEscena candidato = signoEsperandoDudar.ElegirCandidatoPorApartarse(origenApartarseDudar, posFigura, out int lado);
            signoEsperandoDudar.ActualizarMiradaCandidatosDudar(true, punta, distancia > 0.35f ? candidato?.idPersona : null);

            float umbral = signoEsperandoDudar.Datos && signoEsperandoDudar.Datos.distanciaApartarse > 0.1f
                ? signoEsperandoDudar.Datos.distanciaApartarse
                : 3f;

            // Si el jugador se queda encima (< 3 m), el extremo ondea y no pasa nada, sin castigo.
            if (distancia < umbral) return;

            ResultadoDeSoltar resultado = null;
            bool completo = false;
            if (candidato != null && gestor.TryObtenerElemento(candidato.idPersona, out ElementoDelCuadro ep) && ep is Persona persona)
                completo = gramatica.RegistrarApartarse(distancia, persona, out resultado);
            else
                completo = gramatica.RegistrarApartarse(distancia, lado, out resultado);

            if (!completo || resultado == null || !resultado.Resiste) return;

            SignoEnEscena resuelto = signoEsperandoDudar;
            CancelarEsperaDudar();
            gestor.AlRehacerSigno(resuelto, resultado);
            camaraCompuesta.MantenerCuadroTrasRehacer(resuelto.Encuadrable);
            AlSoltarResultado?.Invoke(resultado);
        }

        void ActualizarCercaniaFueraDeCuadro()
        {
            SignoEnEscena cercano = camaraCompuesta.SignoCercano
                ? camaraCompuesta.SignoCercano.GetComponent<SignoEnEscena>()
                : null;

            if (signoCercanoPrevio && signoCercanoPrevio != cercano)
                signoCercanoPrevio.OcultarMarcasDeElementos();

            signoCercanoPrevio = cercano;

            if (cercano && (!cercano.EstaRehecho || cercano.PermiteRelectura) && cercano.Datos)
            {
                // Señal sutil sin texto: un aro abierto de tinta respira sobre el letrero y el hilo se inclina hacia él.
                PuntoDeElemento puntoSigno = cercano.BuscarPunto(cercano.Datos.idSigno);
                if (puntoSigno)
                {
                    float respira = 0.55f + 0.25f * Mathf.Sin(Time.time * 2.6f);
                    puntoSigno.FijarEstado(true, estado: 0, opacidad: respira);
                }

                // Permite encuadrar también haciendo clic directo con ratón sobre el letrero cercano.
                if (!camaraCompuesta.BloquearInteraccionExterna && Mouse.current != null &&
                    Mouse.current.leftButton.wasPressedThisFrame && puntoSigno && cam)
                {
                    Vector3 vp = cam.WorldToScreenPoint(puntoSigno.PosicionAnclaMundo);
                    Vector2 raton = Mouse.current.position.ReadValue();
                    if (vp.z > 0f && Vector2.Distance(new Vector2(vp.x, vp.y), raton) <= Screen.height * 0.20f)
                        camaraCompuesta.IntentarEncuadrarSigno(camaraCompuesta.SignoCercano);
                }
            }
            else if (cercano)
            {
                cercano.OcultarMarcasDeElementos();
            }

            if (hiloFigura) hiloFigura.AnclaExterna = null;
        }

        void AlEntrarEnSigno(SignoEncuadrable encuadrable)
        {
            LimpiarSoloInterfazDeCuadro();
            if (!encuadrable || !gestor || !gestor.Listo) return;

            SignoEnEscena enEscena = encuadrable.GetComponent<SignoEnEscena>();
            if (!enEscena || !enEscena.Datos) return;

            if (!gestor.TryObtenerSignoGramatica(enEscena.Datos.idSigno, out Signo signoGram))
                return;

            GramaticaDelSigno gramatica = gestor.Gramatica;

            // Si volvemos al mismo signo de Dudar mientras aún esperaba apartarse, retomamos sin perder el trazo.
            if (signoEsperandoDudar == enEscena && gramatica.EstaEsperandoApartarse && gramatica.SignoEncuadrado == signoGram)
            {
                signoEsperandoDudar = null;
                gramatica.RetirarPropuesta();
            }
            else
            {
                if (signoEsperandoDudar)
                {
                    CancelarEsperaDudar();
                    if (gramatica.Paso != PasoDelSigno.SinEncuadre)
                        gramatica.Abandonar();
                }

                if (enEscena.EstaRehecho)
                {
                    if (!enEscena.PermiteRelectura) return;
                    if (gramatica.Paso != PasoDelSigno.SinEncuadre) gramatica.Abandonar();
                    if (!gramatica.Releer(signoGram)) return;
                    gramatica.Vincular();
                }
                else
                {
                    if (gramatica.Paso != PasoDelSigno.SinEncuadre) gramatica.Abandonar();
                    if (!gramatica.Encuadrar(signoGram)) return;
                    gramatica.Vincular();
                }
                tienePuntaExtremoPersonalizada = false;
            }

            signoActivo = enEscena;
            nivelSeguimientoRastro = 0;
            signoActivo.Encuadrable?.RestaurarCuadroBase();
            ignorarEntradaHastaFotograma = Time.frameCount;
            enfriamientoSalto = 0f;
            navegacionNeutral = true;

            // Captura limpia (sin marcas ni trazos) del primer signo cooptado encuadrado en el Mundo 1.
            if (!enEscena.EstaRehecho)
                gestor.NotificarPrimerEncuadreDeSigno(enEscena);

            PuntoDeElemento pSigno = signoActivo.BuscarPunto(signoActivo.Datos.idSigno);
            candidatoEnfocadoId = pSigno ? pSigno.IdElemento : null;
            candidatoEnfocadoEsForma = false;
            puntoMundoLibre = pSigno ? pSigno.PosicionAnclaMundo : signoActivo.transform.position;

            ActualizarCandidatos();
            ActualizarVisualesDeCuadro();
        }

        void AlSalirDeSigno(SignoEncuadrable encuadrable)
        {
            // En Dudar, salir del cuadro para apartarse 3 m conserva la espera abierta sin abandonar.
            if (gestor?.Gramatica != null && gestor.Gramatica.EstaEsperandoApartarse && signoEsperandoDudar)
            {
                LimpiarSoloInterfazDeCuadro();
                return;
            }

            if (gestor?.Gramatica != null && gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre)
                gestor.Gramatica.Abandonar();
            LimpiarEstadoDeCuadro();
        }

        bool AlIntentarCancelarSigno()
        {
            if (trazando)
            {
                trazando = false;
                origenTrazo = null;
                return false;
            }
            if (VolverEnRastro())
                return false;
            if (cartelAbsorcion && cartelAbsorcion.Visible)
                cartelAbsorcion.Ocultar();

            if (gestor?.Gramatica != null && gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre)
                gestor.Gramatica.Abandonar();

            LimpiarEstadoDeCuadro();
            return true;
        }

        /// <summary>
        /// Soltar caminando fuera del cuadro (sin botón de confirmar).
        /// Si hay propuesta, la ciudad responde: resiste y vuelve el color, espera a apartarse en Dudar,
        /// o el simulacro absorbe el trazo.
        /// </summary>
        bool AlIntentarSalirCaminando()
        {
            if (!signoActivo || gestor?.Gramatica == null) return true;

            GramaticaDelSigno gramatica = gestor.Gramatica;
            if (gramatica.Paso != PasoDelSigno.Proponer)
            {
                gramatica.Abandonar();
                LimpiarEstadoDeCuadro();
                return true;
            }

            RecogerSegmentosActuales(segmentosBuffer);
            bool solto = gramatica.Soltar(out ResultadoDeSoltar resultado);

            // Dudar firme: el jugador sale del cuadro y camina unos 3 m hacia un lado para que alguien tome el extremo.
            if (!solto && gramatica.EstaEsperandoApartarse)
            {
                signoEsperandoDudar = signoActivo;
                origenApartarseDudar = gestor.Figura
                    ? gestor.Figura.transform.position
                    : signoActivo.Encuadrable.CentroActivacionMundo;
                Vector3 punta = tienePuntaExtremoPersonalizada
                    ? puntaExtremoAbiertoMundo
                    : signoEsperandoDudar.PosicionExtremoAbiertoMundo;
                PuntoDeElemento orig = gramatica.OrigenExtremoAbierto != null
                    ? signoEsperandoDudar.BuscarPunto(gramatica.OrigenExtremoAbierto.Id)
                    : signoEsperandoDudar.BuscarPunto(signoEsperandoDudar.Datos.idSigno);
                if (orig) signoEsperandoDudar.MostrarExtremoAbierto(orig.PosicionAnclaMundo, punta, false, 0f);
                signoEsperandoDudar.ActualizarMiradaCandidatosDudar(true, punta);
                LimpiarSoloInterfazDeCuadro();
                return true;
            }

            if (!solto) return true;

            if (resultado.Resiste)
            {
                SignoEnEscena resuelto = signoActivo;
                LimpiarEstadoDeCuadro();
                gestor.AlRehacerSigno(resuelto, resultado);
                // Mantiene el cuadro en el puesto mientras avanza el color y quien lo usa recupera su gesto.
                camaraCompuesta.MantenerCuadroTrasRehacer(resuelto.Encuadrable);
                AlSoltarResultado?.Invoke(resultado);
                return true;
            }

            // Absorción: cartel impreso con el trazo del jugador y un hueco vacío con la silueta de lo que faltó.
            trazando = false;
            origenTrazo = null;
            selectorFormas.Ocultar();
            signoActivo.Encuadrable?.RestaurarCuadroBase();
            nivelSeguimientoRastro = 0;
            cartelAbsorcion.Mostrar(signoActivo, resultado.Faltantes, segmentosBuffer);

            // Prepara el reintento inmediato manteniendo intactos los vínculos ya trazados.
            if (gramatica.Paso == PasoDelSigno.Encuadrar)
                gramatica.Vincular();

            ActualizarVisualesDeCuadro();
            AlSoltarResultado?.Invoke(resultado);
            return false;
        }

        void ActualizarCandidatos()
        {
            candidatos.Clear();
            if (!signoActivo || !cam || gestor?.Gramatica == null) return;
            GramaticaDelSigno gramatica = gestor.Gramatica;

            for (int i = 0; i < signoActivo.Puntos.Count; i++)
            {
                PuntoDeElemento p = signoActivo.Puntos[i];
                if (!p) continue;
                if (gestor.TryObtenerElemento(p.IdElemento, out ElementoDelCuadro elem) && !gramatica.EsElementoVisible(elem))
                    continue;

                Vector3 pos = p.PosicionAnclaMundo;
                Vector3 sp = cam.WorldToScreenPoint(pos);
                if (sp.z <= 0f) continue;
                candidatos.Add(new Candidato
                {
                    EsForma = false,
                    EsExtremoLibre = false,
                    Id = p.IdElemento,
                    Punto = p,
                    PosicionMundo = pos,
                    PosicionPantalla = new Vector2(sp.x, sp.y),
                });
            }

            // En Dudar, el espacio abierto en el centro permite soltar el extremo sin tocar a nadie con mando o ratón.
            if (signoActivo.Datos && signoActivo.Datos.PideVerbo(VerboDelSigno.Dudar))
            {
                Vector3 posAbierto = tienePuntaExtremoPersonalizada
                    ? puntaExtremoAbiertoMundo
                    : signoActivo.PosicionExtremoAbiertoMundo;
                Vector3 spAbierto = cam.WorldToScreenPoint(posAbierto);
                if (spAbierto.z > 0f)
                {
                    candidatos.Add(new Candidato
                    {
                        EsForma = false,
                        EsExtremoLibre = true,
                        Id = IdExtremoAbierto,
                        Punto = null,
                        PosicionMundo = posAbierto,
                        PosicionPantalla = new Vector2(spAbierto.x, spAbierto.y),
                    });
                }
            }

            if (selectorFormas && selectorFormas.Visible)
            {
                for (int i = 0; i < selectorFormas.Opciones.Count; i++)
                {
                    var op = selectorFormas.Opciones[i];
                    if (!op.Raiz) continue;
                    Vector3 pos = op.PosicionMundo;
                    Vector3 sp = cam.WorldToScreenPoint(pos);
                    if (sp.z <= 0f) continue;
                    candidatos.Add(new Candidato
                    {
                        EsForma = true,
                        EsExtremoLibre = false,
                        Id = op.IdForma,
                        Punto = null,
                        PosicionMundo = pos,
                        PosicionPantalla = new Vector2(sp.x, sp.y),
                    });
                }
            }
        }

        void ProcesarNavegacion()
        {
            if (candidatos.Count == 0 || !cam) return;

            Vector2 posRaton = accionPosicionRaton.ReadValue<Vector2>();
            Vector2 deltaRaton = accionDeltaRaton.ReadValue<Vector2>();
            bool movioPosicion = posicionRatonInicializada && (posRaton - ultimaPosicionRaton).sqrMagnitude > 0.25f;
            ultimaPosicionRaton = posRaton;
            posicionRatonInicializada = true;

            bool pulsoRaton = Mouse.current != null &&
                              (Mouse.current.leftButton.wasPressedThisFrame ||
                               Mouse.current.leftButton.isPressed ||
                               Mouse.current.leftButton.wasReleasedThisFrame);
            if (deltaRaton.sqrMagnitude > 0.25f || movioPosicion || pulsoRaton)
                modoRaton = true;

            Vector2 nav = accionNavegar.ReadValue<Vector2>();
            if (nav.sqrMagnitude > 0.20f)
            {
                OcultarAbsorcionSiActiva();
                modoRaton = false;
                enfriamientoSalto -= Time.deltaTime;
                if (navegacionNeutral || enfriamientoSalto <= 0f)
                {
                    SaltarAlMasCercanoEnDireccion(nav.normalized);
                    enfriamientoSalto = 0.24f;
                    navegacionNeutral = false;
                }
            }
            else
            {
                navegacionNeutral = true;
                enfriamientoSalto = 0f;
            }

            if (modoRaton)
            {
                ActualizarPorRaton(posRaton);
            }
            else
            {
                if (!BuscarCandidato(candidatoEnfocadoId, candidatoEnfocadoEsForma, out Candidato actual))
                {
                    actual = candidatos[0];
                    candidatoEnfocadoId = actual.Id;
                    candidatoEnfocadoEsForma = actual.EsForma;
                }
                puntoMundoLibre = actual.PosicionMundo;
            }
        }

        void ActualizarPorRaton(Vector2 posPantalla)
        {
            float alto = cam ? cam.pixelHeight : Screen.height;
            float radioIman = Mathf.Max(48f, alto * 0.085f);
            float mejorDist = radioIman;
            int mejor = -1;

            for (int i = 0; i < candidatos.Count; i++)
            {
                if (trazando && !trazoPorToques && candidatos[i].EsForma) continue;
                // En ratón libre, el espacio abierto se suelta en cualquier hueco vacío sin imán artificial.
                if (candidatos[i].EsExtremoLibre && !trazando) continue;
                float d = Vector2.Distance(posPantalla, candidatos[i].PosicionPantalla);
                float efectivo = candidatos[i].EsForma ? d * 0.92f : (candidatos[i].EsExtremoLibre ? d * 1.15f : d);
                if (efectivo < mejorDist)
                {
                    mejorDist = efectivo;
                    mejor = i;
                }
            }

            if (mejor >= 0)
            {
                candidatoEnfocadoId = candidatos[mejor].Id;
                candidatoEnfocadoEsForma = candidatos[mejor].EsForma;
                puntoMundoLibre = candidatos[mejor].PosicionMundo;
                return;
            }

            candidatoEnfocadoId = null;
            candidatoEnfocadoEsForma = false;

            // Proyecta el cursor libre sobre el plano medio del cuadro para mover el punto de tinta sin saltos.
            Vector3 centro = Vector3.zero;
            for (int i = 0; i < candidatos.Count; i++) centro += candidatos[i].PosicionMundo;
            centro /= candidatos.Count;
            var plano = new Plane(-cam.transform.forward, centro);
            Ray rayo = cam.ScreenPointToRay(new Vector3(posPantalla.x, posPantalla.y, 0f));
            if (plano.Raycast(rayo, out float distancia))
                puntoMundoLibre = rayo.GetPoint(distancia);
        }

        void SaltarAlMasCercanoEnDireccion(Vector2 direccion)
        {
            if (!BuscarCandidato(candidatoEnfocadoId, candidatoEnfocadoEsForma, out Candidato origen))
            {
                candidatoEnfocadoId = candidatos[0].Id;
                candidatoEnfocadoEsForma = candidatos[0].EsForma;
                return;
            }

            int mejor = -1;
            float mejorPuntaje = float.PositiveInfinity;

            for (int i = 0; i < candidatos.Count; i++)
            {
                Candidato c = candidatos[i];
                if (trazando && c.EsForma) continue;
                if (c.Id == origen.Id && c.EsForma == origen.EsForma) continue;

                Vector2 delta = c.PosicionPantalla - origen.PosicionPantalla;
                float dist = delta.magnitude;
                if (dist < 4f) continue;

                float alineacion = Vector2.Dot(delta / dist, direccion);
                if (alineacion < 0.25f) continue;

                float puntaje = dist * (1.85f - alineacion);
                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejor = i;
                }
            }

            if (mejor >= 0)
            {
                candidatoEnfocadoId = candidatos[mejor].Id;
                candidatoEnfocadoEsForma = candidatos[mejor].EsForma;

                // Si se sigue un rastro y el jugador navega a un elemento fuera del tramo actual, vuelve al cuadro base.
                if (EstaSiguiendoRastro && !candidatos[mejor].EsForma && candidatos[mejor].Punto &&
                    candidatos[mejor].Punto.Tipo != TipoElementoSigno.Huella)
                {
                    nivelSeguimientoRastro = 0;
                    signoActivo.Encuadrable?.RestaurarCuadroBase();
                }
            }
        }

        void ProcesarAccionTrazado()
        {
            if (accionCancelarTrazo.WasPressedThisFrame() || accionCancelarTrazo.WasPressedThisDynamicUpdate())
            {
                if (trazando)
                {
                    trazando = false;
                    origenTrazo = null;
                    return;
                }
                if (cartelAbsorcion && cartelAbsorcion.Visible)
                {
                    cartelAbsorcion.Ocultar();
                    return;
                }
                if (VolverEnRastro())
                    return;
            }

            bool tieneFoco = BuscarCandidato(candidatoEnfocadoId, candidatoEnfocadoEsForma, out Candidato foco);
            bool pulso = accionTrazar.WasPressedThisFrame() || accionTrazar.WasPressedThisDynamicUpdate();
            bool solto = accionTrazar.WasReleasedThisFrame() || accionTrazar.WasReleasedThisDynamicUpdate();
            bool esDudar = signoActivo.Datos && signoActivo.Datos.PideVerbo(VerboDelSigno.Dudar);

            // Si el cartel de absorción está visible y el jugador pulsa fuera de un elemento,
            // retira el cartel sin perder los vínculos para que las gotas y el punto de tinta vuelvan al instante.
            if (pulso && cartelAbsorcion && cartelAbsorcion.Visible && !tieneFoco)
            {
                cartelAbsorcion.Ocultar();
                return;
            }

            if (alternarTrazado)
            {
                if (!pulso) return;

                if (!trazando)
                {
                    if (!tieneFoco) return;
                    if (foco.EsForma) SeleccionarForma(foco.Id);
                    else if (foco.EsExtremoLibre && esDudar && gestor.Gramatica.TieneExtremoAbierto)
                    {
                        OcultarAbsorcionSiActiva();
                        if (gestor.Gramatica.Paso == PasoDelSigno.Proponer) gestor.Gramatica.RetirarPropuesta();
                        gestor.Gramatica.RetirarExtremoAbierto();
                        tienePuntaExtremoPersonalizada = false;
                    }
                    else if (foco.Punto)
                    {
                        OcultarAbsorcionSiActiva();
                        origenTrazo = foco.Punto;
                        trazando = true;
                        ReanudarRastroSiCorresponde(foco.Punto);
                    }
                }
                else CompletarTrazo(tieneFoco, foco, esDudar);
                return;
            }

            // Modo mantener: pulsar en un elemento, arrastrar hasta otro y soltar; clic en una forma la pinta.
            // También vale tocar un elemento y después el otro: un toque corto deja la línea en la mano.
            // En Dudar, soltar en el vacío (sin tocar ningún elemento) deja el extremo abierto ondeando.
            if (pulso && trazando && trazoPorToques)
            {
                CompletarTrazo(tieneFoco, foco, esDudar);
            }
            else if (pulso && tieneFoco)
            {
                if (foco.EsForma)
                {
                    SeleccionarForma(foco.Id);
                }
                else if (foco.EsExtremoLibre && esDudar && gestor.Gramatica.TieneExtremoAbierto)
                {
                    OcultarAbsorcionSiActiva();
                    if (gestor.Gramatica.Paso == PasoDelSigno.Proponer) gestor.Gramatica.RetirarPropuesta();
                    gestor.Gramatica.RetirarExtremoAbierto();
                    tienePuntaExtremoPersonalizada = false;
                }
                else if (foco.Punto)
                {
                    OcultarAbsorcionSiActiva();
                    origenTrazo = foco.Punto;
                    trazando = true;
                    trazoPorToques = solto;
                    instantePulso = Time.unscaledTime;
                    ReanudarRastroSiCorresponde(foco.Punto);
                }
            }
            else if (solto && trazando && !trazoPorToques)
            {
                if (tieneFoco && foco.Punto && foco.Punto == origenTrazo && Time.unscaledTime - instantePulso < DuracionToque)
                    trazoPorToques = true;
                else
                    CompletarTrazo(tieneFoco, foco, esDudar);
            }
        }

        /// <summary>Termina la línea en curso sobre el elemento señalado, o en el aire si el signo pide Dudar.</summary>
        void CompletarTrazo(bool tieneFoco, Candidato foco, bool esDudar)
        {
            PuntoDeElemento origen = origenTrazo;
            trazando = false;
            trazoPorToques = false;
            origenTrazo = null;
            if (!tieneFoco)
            {
                if (esDudar && origen)
                    EjecutarDejarExtremoAbierto(origen, AcotarPuntaAbierta(puntoMundoLibre));
                return;
            }
            if (foco.EsForma) SeleccionarForma(foco.Id);
            else if (foco.EsExtremoLibre && esDudar && origen)
                EjecutarDejarExtremoAbierto(origen, foco.PosicionMundo);
            else if (foco.Punto && origen && foco.Punto != origen)
                EjecutarVinculo(origen, foco.Punto);
        }

        Vector3 AcotarPuntaAbierta(Vector3 candidata)
        {
            Vector3 centro = signoActivo.PosicionExtremoAbiertoMundo;
            Vector3 delta = candidata - centro;
            if (delta.magnitude > 1.75f)
                return centro + delta.normalized * 1.75f;
            return candidata;
        }

        bool EjecutarDejarExtremoAbierto(PuntoDeElemento origen, Vector3 puntaMundo)
        {
            if (!gestor || !signoActivo || !origen) return false;
            GramaticaDelSigno gramatica = gestor.Gramatica;
            if (!gestor.TryObtenerElemento(origen.IdElemento, out ElementoDelCuadro elem)) return false;

            OcultarAbsorcionSiActiva();
            if (gramatica.Paso == PasoDelSigno.Encuadrar) gramatica.Vincular();
            if (gramatica.Paso == PasoDelSigno.Proponer) gramatica.RetirarPropuesta();

            if (!gramatica.DejarExtremoAbierto(elem)) return false;
            puntaExtremoAbiertoMundo = puntaMundo;
            tienePuntaExtremoPersonalizada = true;
            return true;
        }

        bool EjecutarVinculo(PuntoDeElemento puntoA, PuntoDeElemento puntoB)
        {
            if (!gestor || !signoActivo || !puntoA || !puntoB || puntoA == puntoB) return false;
            GramaticaDelSigno gramatica = gestor.Gramatica;
            if (!gestor.TryObtenerElemento(puntoA.IdElemento, out ElementoDelCuadro elemA) ||
                !gestor.TryObtenerElemento(puntoB.IdElemento, out ElementoDelCuadro elemB))
                return false;

            OcultarAbsorcionSiActiva();
            if (gramatica.Paso == PasoDelSigno.Encuadrar) gramatica.Vincular();
            if (gramatica.Paso == PasoDelSigno.Proponer) gramatica.RetirarPropuesta();

            // Trazar de nuevo la misma línea la borra.
            if (gramatica.TieneVinculo(elemA, elemB))
            {
                bool borro = gramatica.Borrar(elemA, elemB);
                if (borro) ActualizarSeguimientoDeRastro();
                return borro;
            }

            // Unir el signo encuadrado con otro signo parecido ejecuta Distinguir.
            if (elemA == gramatica.SignoEncuadrado && elemB is Signo otroB)
            {
                if (gramatica.Distinguir(otroB, out var dif))
                {
                    signoActivo.AplicarDiferenciaDistinguir();
                    AlDistinguir?.Invoke(dif);
                    return true;
                }
            }
            else if (elemB == gramatica.SignoEncuadrado && elemA is Signo otroA)
            {
                if (gramatica.Distinguir(otroA, out var dif))
                {
                    signoActivo.AplicarDiferenciaDistinguir();
                    AlDistinguir?.Invoke(dif);
                    return true;
                }
            }

            bool ok = gramatica.Trazar(elemA, elemB);
            if (ok) ActualizarSeguimientoDeRastro();
            return ok;
        }

        void ActualizarSeguimientoDeRastro()
        {
            if (!signoActivo || !signoActivo.Datos || !signoActivo.Datos.PideVerbo(VerboDelSigno.Rastrear))
                return;
            if (signoActivo.Huellas.Count == 0) return;

            GramaticaDelSigno gramatica = gestor.Gramatica;
            int alcanzadas = gramatica.HuellasAlcanzadas;
            signoActivo.ActualizarHuellasVisibles(alcanzadas, gramatica.RastroCompleto);

            if (gramatica.RastroCompleto || alcanzadas == 0)
            {
                nivelSeguimientoRastro = 0;
                signoActivo.Encuadrable?.RestaurarCuadroBase();
                if (gramatica.RastroCompleto)
                {
                    candidatoEnfocadoId = signoActivo.Datos.idSigno;
                    candidatoEnfocadoEsForma = false;
                }
                return;
            }

            if (alcanzadas < signoActivo.Huellas.Count)
            {
                nivelSeguimientoRastro = alcanzadas;
                EnfocarVentanaDeRastro(alcanzadas);
            }
        }

        void ReanudarRastroSiCorresponde(PuntoDeElemento origen)
        {
            if (!origen || origen.Tipo != TipoElementoSigno.Huella || EstaSiguiendoRastro) return;
            int alcanzadas = gestor?.Gramatica != null ? gestor.Gramatica.HuellasAlcanzadas : 0;
            if (alcanzadas > 0 && alcanzadas < signoActivo.Huellas.Count &&
                signoActivo.Huellas[alcanzadas - 1]?.idHuella == origen.IdElemento)
            {
                SeguirRastroActual();
            }
        }

        void EnfocarVentanaDeRastro(int indiceNuevaHuella)
        {
            if (!signoActivo || !signoActivo.Encuadrable) return;
            if (indiceNuevaHuella <= 0 || indiceNuevaHuella >= signoActivo.Huellas.Count)
            {
                signoActivo.Encuadrable.RestaurarCuadroBase();
                return;
            }

            ventanaRastroBuffer.Clear();
            HuellaEnEscena previa = signoActivo.Huellas[indiceNuevaHuella - 1];
            HuellaEnEscena nueva = signoActivo.Huellas[indiceNuevaHuella];

            if (previa?.objetivoCuadro) ventanaRastroBuffer.Add(previa.objetivoCuadro);
            else if (previa?.punto) ventanaRastroBuffer.Add(previa.punto.transform);

            if (nueva?.objetivoCuadro) ventanaRastroBuffer.Add(nueva.objetivoCuadro);
            else if (nueva?.punto) ventanaRastroBuffer.Add(nueva.punto.transform);

            // Al llegar cerca de la última huella, asoma también la cosa para leer hacia dónde lleva el rastro.
            if (indiceNuevaHuella == signoActivo.Huellas.Count - 1 && signoActivo.Datos)
            {
                string idCosa = !string.IsNullOrEmpty(signoActivo.Datos.idCosaDelRastro)
                    ? signoActivo.Datos.idCosaDelRastro
                    : (signoActivo.Datos.usos is { Length: > 0 } ? signoActivo.Datos.usos[0].idCosa : null);
                PuntoDeElemento pCosa = !string.IsNullOrEmpty(idCosa) ? signoActivo.BuscarPunto(idCosa) : null;
                if (pCosa) ventanaRastroBuffer.Add(pCosa.transform);
            }

            if (ventanaRastroBuffer.Count > 0)
                signoActivo.Encuadrable.FijarElementosDinamicos(ventanaRastroBuffer);
        }

        bool SeleccionarForma(string idForma)
        {
            if (!gestor || !signoActivo || string.IsNullOrWhiteSpace(idForma)) return false;
            GramaticaDelSigno gramatica = gestor.Gramatica;

            OcultarAbsorcionSiActiva();
            if (gramatica.Paso == PasoDelSigno.Encuadrar) gramatica.Vincular();
            if (gramatica.Paso == PasoDelSigno.Proponer) gramatica.RetirarPropuesta();

            gramatica.EvaluarVinculosActuales(out Cosa cosa, out Persona persona);
            return gramatica.Proponer(idForma, cosa, persona);
        }

        void ActualizarVisualesDeCuadro()
        {
            GramaticaDelSigno gramatica = gestor.Gramatica;
            bool tieneVinculos = gramatica.Vinculos.Count > 0 || gramatica.TieneExtremoAbierto;
            bool debil = (tieneVinculos || gramatica.Paso == PasoDelSigno.Proponer) &&
                         gramatica.Firmeza == FirmezaDelVinculo.Debil;
            bool absorcion = cartelAbsorcion && cartelAbsorcion.Visible;
            AvisoDebilActivo = debil && !absorcion;
            FijarDebilidad(AvisoDebilActivo ? 1f : 0f);

            // Pulso acompasado al ciclo de 3,6 s de Altavoz: late el propio letrero y la línea impresa.
            float pulso = AvisoDebilActivo
                ? 0.5f + 0.5f * Mathf.Sin(Time.time * (Mathf.PI * 2f / CicloAltavoz) * 2f)
                : 0f;
            signoActivo.FijarLatidoAviso(AvisoDebilActivo, pulso);

            // Actualiza representaciones específicas de los verbos sobre el signo activo.
            if (signoActivo.Datos)
            {
                if (signoActivo.Datos.PideVerbo(VerboDelSigno.Rastrear))
                    signoActivo.ActualizarHuellasVisibles(gramatica.HuellasAlcanzadas, gramatica.RastroCompleto);

                if (signoActivo.Datos.PideVerbo(VerboDelSigno.Desmontar))
                    signoActivo.ActualizarPartesDesmontadas(id =>
                        gestor.TryObtenerElemento(id, out ElementoDelCuadro e) && e is Parte pt && gramatica.EstaParteUnida(pt));

                if (signoActivo.Datos.PideVerbo(VerboDelSigno.Disputar))
                    signoActivo.ActualizarNombresRespaldados(id =>
                        gestor.TryObtenerElemento(id, out ElementoDelCuadro e) && e is Nombre nm && gramatica.EstaNombreRespaldado(nm));

                if (signoActivo.Datos.PideVerbo(VerboDelSigno.Dudar))
                {
                    if (gramatica.TieneExtremoAbierto && !absorcion)
                    {
                        PuntoDeElemento orig = signoActivo.BuscarPunto(gramatica.OrigenExtremoAbierto.Id);
                        Vector3 punta = tienePuntaExtremoPersonalizada ? puntaExtremoAbiertoMundo : signoActivo.PosicionExtremoAbiertoMundo;
                        if (orig) signoActivo.MostrarExtremoAbierto(orig.PosicionAnclaMundo, punta, debil, pulso);
                        signoActivo.ActualizarMiradaCandidatosDudar(true, punta);
                    }
                    else
                    {
                        signoActivo.OcultarExtremoAbierto();
                        signoActivo.ActualizarMiradaCandidatosDudar(false, Vector3.zero);
                    }
                }
            }

            PuntoDeElemento pSigno = signoActivo.BuscarPunto(signoActivo.Datos.idSigno);

            // Formas pintadas sobre el propio letrero (nunca en un menú) cuando hay vínculos y no hay cartel de absorción encima.
            if (tieneVinculos && !absorcion && !EstaSiguiendoRastro)
            {
                selectorFormas.MostrarPara(signoActivo);
                string propuestaForma = gramatica.PropuestaActual?.Forma;
                string focoForma = candidatoEnfocadoEsForma ? candidatoEnfocadoId : null;
                selectorFormas.ActualizarEstado(focoForma, propuestaForma, debil, pulso);
            }
            else
            {
                selectorFormas.Ocultar();
            }

            // Gotas de tinta discretas sobre cada elemento visible y enlazable; ocultas durante la absorción.
            for (int i = 0; i < signoActivo.Puntos.Count; i++)
            {
                PuntoDeElemento p = signoActivo.Puntos[i];
                if (!p) continue;
                bool visibleElem = !gestor.TryObtenerElemento(p.IdElemento, out ElementoDelCuadro elem) || gramatica.EsElementoVisible(elem);
                if (absorcion || !visibleElem)
                {
                    p.FijarEstado(false);
                    continue;
                }
                bool foco = !candidatoEnfocadoEsForma && candidatoEnfocadoId == p.IdElemento;
                bool esOrigen = trazando && origenTrazo == p;
                p.FijarEstado(true, (foco || esOrigen) ? 1 : 0, opacidad: 0.94f);
            }

            // Vínculos fijados del intento actual.
            RecogerSegmentosActuales(segmentosBuffer);
            trazador.ActualizarVinculos(segmentosBuffer, debil, pulso);

            // Línea viva desde el hilo de la figura hasta el punto de tinta.
            Vector3 origenHilo = hiloFigura ? hiloFigura.OrigenMundo : (signoActivo.transform.position + Vector3.up * 1.1f);
            if (!absorcion && trazando && origenTrazo)
            {
                if (hiloFigura) hiloFigura.AnclaExterna = origenTrazo.PosicionAnclaMundo;
                trazador.ActualizarTrazoVivo(origenHilo, origenTrazo.PosicionAnclaMundo, puntoMundoLibre, debil, pulso);
            }
            else
            {
                if (hiloFigura) hiloFigura.AnclaExterna = pSigno ? pSigno.PosicionAnclaMundo : (Vector3?)null;
                trazador.OcultarTrazoVivo();
            }

            if (absorcion)
            {
                trazador.OcultarPuntoDeTinta();
            }
            else
            {
                bool sobreCandidato = !string.IsNullOrEmpty(candidatoEnfocadoId);
                trazador.MostrarPuntoDeTinta(puntoMundoLibre, sobreCandidato);
            }
        }

        void RecogerSegmentosActuales(List<(Vector3 a, Vector3 b)> destino)
        {
            destino.Clear();
            if (!signoActivo || gestor?.Gramatica == null) return;
            var vinculos = gestor.Gramatica.Vinculos;
            for (int i = 0; i < vinculos.Count; i++)
            {
                PuntoDeElemento a = signoActivo.BuscarPunto(vinculos[i].Primero.Id);
                PuntoDeElemento b = signoActivo.BuscarPunto(vinculos[i].Segundo.Id);
                if (a && b) destino.Add((a.PosicionAnclaMundo, b.PosicionAnclaMundo));
            }

            // Cuando el rastro alcanza la última huella, muestra la llegada a la cosa ya unida.
            if (gestor.Gramatica.RastroCompleto && signoActivo.Huellas.Count > 0 && signoActivo.Datos)
            {
                PuntoDeElemento ultima = signoActivo.Huellas[signoActivo.Huellas.Count - 1]?.punto;
                string idCosa = !string.IsNullOrEmpty(signoActivo.Datos.idCosaDelRastro)
                    ? signoActivo.Datos.idCosaDelRastro
                    : (signoActivo.Datos.usos is { Length: > 0 } ? signoActivo.Datos.usos[0].idCosa : null);
                PuntoDeElemento pCosa = !string.IsNullOrEmpty(idCosa) ? signoActivo.BuscarPunto(idCosa) : null;
                if (ultima && pCosa)
                    destino.Add((ultima.PosicionAnclaMundo, pCosa.PosicionAnclaMundo));
            }
        }

        void OcultarAbsorcionSiActiva()
        {
            if (cartelAbsorcion && cartelAbsorcion.Visible)
                cartelAbsorcion.Ocultar();
        }

        void LimpiarSoloInterfazDeCuadro()
        {
            if (signoActivo)
            {
                signoActivo.FijarLatidoAviso(false, 0f);
                signoActivo.OcultarMarcasDeElementos();
                signoActivo.Encuadrable?.RestaurarCuadroBase();
            }
            signoActivo = null;
            nivelSeguimientoRastro = 0;
            origenTrazo = null;
            trazando = false;
            AvisoDebilActivo = false;
            FijarDebilidad(0f);
            candidatoEnfocadoId = null;
            candidatoEnfocadoEsForma = false;

            trazador?.OcultarTodo();
            selectorFormas?.Ocultar();
            cartelAbsorcion?.Ocultar();
            if (hiloFigura) hiloFigura.AnclaExterna = null;
        }

        void LimpiarEstadoDeCuadro()
        {
            if (signoActivo && signoActivo != signoEsperandoDudar)
            {
                signoActivo.OcultarExtremoAbierto();
                signoActivo.ActualizarMiradaCandidatosDudar(false, Vector3.zero);
                if (!signoActivo.EstaRehecho && signoActivo.Datos)
                {
                    if (signoActivo.Datos.PideVerbo(VerboDelSigno.Rastrear))
                        signoActivo.ActualizarHuellasVisibles(0, false);
                    if (signoActivo.Datos.PideVerbo(VerboDelSigno.Desmontar))
                        signoActivo.ActualizarPartesDesmontadas(null);
                    if (signoActivo.Datos.PideVerbo(VerboDelSigno.Disputar))
                        signoActivo.ActualizarNombresRespaldados(null);
                }
            }
            LimpiarSoloInterfazDeCuadro();
        }

        void FijarDebilidad(float valor)
        {
            float nuevo = Mathf.Clamp01(valor);
            if (Mathf.Approximately(debilidadDelVinculo, nuevo)) return;
            debilidadDelVinculo = nuevo;
            AlCambiarDebilidad?.Invoke(debilidadDelVinculo);
        }

        bool BuscarCandidato(string id, bool esForma, out Candidato encontrado)
        {
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < candidatos.Count; i++)
                {
                    if (candidatos[i].Id == id && candidatos[i].EsForma == esForma)
                    {
                        encontrado = candidatos[i];
                        return true;
                    }
                }
            }
            encontrado = default;
            return false;
        }
    }
}
