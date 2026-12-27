using System;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace PortSemblant.Marco
{
    public enum EstadoActoFinal
    {
        Esperando = 0,
        Encuadrado = 1,
        AcercandoOtraFigura = 2,
        FundiendoAlPapel = 3,
        Completado = 4,
    }

    /// <summary>
    /// Imagen final en el extremo del muelle: el cartel en blanco iluminado como el prólogo a un lado,
    /// el agua abierta al otro, la protagonista de espaldas en el borde del cuadro, y la línea larga
    /// atada al bolardo del muelle y abierta sobre el agua. Otra figura de círculo abierto se acerca
    /// desde lejos durante unos doce segundos antes del fundido al papel hacia los créditos.
    /// </summary>
    [RequireComponent(typeof(SignoEncuadrable))]
    public sealed class ActoFinalMuelle : MonoBehaviour
    {
        public const string IdAnclaMuelle = "ancla-muelle";
        public const string IdExtremoAgua = "extremo-agua";

        [SerializeField] SignoEncuadrable encuadrable;
        [SerializeField] Transform cartelEnBlanco;
        [SerializeField] Renderer hojaCartelEnBlanco;
        [SerializeField] PuntoDeElemento puntoMuelle;
        [SerializeField] PuntoDeElemento puntoAgua;
        [SerializeField] Transform otraFigura;
        [SerializeField] FiguraEterea otraFiguraEterea;
        [SerializeField] Vector3 posicionProtagonista = new(1.72f, 0.05f, -57.45f);
        [SerializeField] Vector3 origenOtraFigura = new(-18.5f, -0.78f, -91.4f);
        [SerializeField] Vector3 destinoOtraFigura = new(-2.8f, -0.78f, -67.5f);
        [SerializeField] float duracionAcercamiento = 12.0f;
        [SerializeField] float duracionFundido = 2.0f;

        GestorDeMundo gestor;
        CamaraCompuesta camaraCompuesta;
        Camera cam;
        HiloDeTinta hiloFigura;
        TrazadorDeTinta trazador;

        EstadoActoFinal estado = EstadoActoFinal.Esperando;
        bool trazando;
        bool modoRaton;
        string enfocadoId = IdAnclaMuelle;
        Vector3 puntoLibreMundo;
        Vector2 ultimaPosRaton;
        bool ratonInicializado;
        int ignorarHastaFotograma = -1;
        bool navegacionNeutral = true;
        float enfriamientoSalto;
        bool saltoPendiente;

        LineRenderer lineaFinal;
        Material matLineaFinal;
        Vector3 puntaAguaMundo;
        float tiempoSecuencia;
        float progresoFundido;

        InputAction accionTrazar;
        InputAction accionCancelar;
        InputAction accionPosRaton;
        InputAction accionDeltaRaton;
        InputAction accionNavegar;

        public event Action AlAtarLineaFinal;
        public event Action AlCompletarFinal;

        public SignoEncuadrable Encuadrable => encuadrable ? encuadrable : encuadrable = GetComponent<SignoEncuadrable>();
        public EstadoActoFinal Estado => estado;
        public Transform CartelEnBlanco => cartelEnBlanco;
        public Renderer HojaCartelEnBlanco => hojaCartelEnBlanco;
        public PuntoDeElemento PuntoMuelle => puntoMuelle;
        public PuntoDeElemento PuntoAgua => puntoAgua;
        public Transform OtraFigura => otraFigura;
        public FiguraEterea OtraFiguraEterea => otraFiguraEterea;
        public Vector3 PosicionProtagonistaFinal => posicionProtagonista;
        public float DuracionAcercamiento => duracionAcercamiento;
        public float DuracionFundido => duracionFundido;
        public float TiempoAcercamientoActual => tiempoSecuencia;
        public bool CartelEstaEnBlanco => cartelEnBlanco && cartelEnBlanco.gameObject.activeInHierarchy;
        public bool LineaAtadaYMuelleAbierto => estado >= EstadoActoFinal.AcercandoOtraFigura && lineaFinal && lineaFinal.enabled;
        public float LongitudLineaFinal => puntoMuelle ? Vector3.Distance(puntoMuelle.PosicionAnclaMundo, puntaAguaMundo) : 0f;
        public bool OtraFiguraVisible => otraFigura && otraFigura.gameObject.activeSelf;
        public float ProgresoOtraFigura => duracionAcercamiento > 0.01f
            ? Mathf.Clamp01(tiempoSecuencia / duracionAcercamiento)
            : 1f;
        public string EnfocadoId => enfocadoId;

        public void PrepararEstructura(
            SignoEncuadrable enc,
            Transform cartel,
            Renderer hojaBlanca,
            PuntoDeElemento pMuelle,
            PuntoDeElemento pAgua,
            Transform otraFig,
            FiguraEterea otraEt,
            Vector3 posProtag,
            Vector3 origenOtra,
            Vector3 destinoOtra)
        {
            encuadrable = enc;
            cartelEnBlanco = cartel;
            hojaCartelEnBlanco = hojaBlanca;
            puntoMuelle = pMuelle;
            puntoAgua = pAgua;
            otraFigura = otraFig;
            otraFiguraEterea = otraEt;
            posicionProtagonista = posProtag;
            origenOtraFigura = origenOtra;
            destinoOtraFigura = destinoOtra;
        }

        public void Preparar(GestorDeMundo g)
        {
            gestor = g;
            camaraCompuesta = gestor ? gestor.Camara : FindAnyObjectByType<CamaraCompuesta>();
            cam = camaraCompuesta ? camaraCompuesta.GetComponent<Camera>() : Camera.main;
            hiloFigura = gestor && gestor.Figura ? gestor.Figura.GetComponentInChildren<HiloDeTinta>() : null;
            trazador = GetComponent<TrazadorDeTinta>() ?? gameObject.AddComponent<TrazadorDeTinta>();

            if (camaraCompuesta)
            {
                camaraCompuesta.AlEntrarEnSigno -= AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno -= AlSalirDeSigno;
                camaraCompuesta.AlEntrarEnSigno += AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno += AlSalirDeSigno;
            }

            Reiniciar();
        }

        public void Reiniciar()
        {
            estado = EstadoActoFinal.Esperando;
            trazando = false;
            tiempoSecuencia = 0f;
            progresoFundido = 0f;
            enfocadoId = IdAnclaMuelle;
            puntaAguaMundo = puntoAgua ? puntoAgua.PosicionAnclaMundo : transform.position + Vector3.back * 5f;
            if (lineaFinal) lineaFinal.enabled = false;
            trazador?.OcultarTodo();
            puntoMuelle?.FijarEstado(false);
            puntoAgua?.FijarEstado(false);
            if (otraFigura)
            {
                otraFigura.position = origenOtraFigura;
                otraFigura.gameObject.SetActive(false);
            }
            if (otraFiguraEterea)
                otraFiguraEterea.Definicion = 0.25f;
            if (gestor?.Menu) gestor.Menu.EnSecuenciaFinal = false;
            if (hiloFigura) hiloFigura.AnclaExterna = null;
        }

        void Awake()
        {
            ReconstruirAcciones();
            accionPosRaton = new InputAction("FinalPosRaton", InputActionType.Value, "<Mouse>/position", expectedControlType: "Vector2");
            accionDeltaRaton = new InputAction("FinalDeltaRaton", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            accionNavegar = new InputAction("FinalNavegar", InputActionType.Value, expectedControlType: "Vector2");
            accionNavegar.AddBinding("<Gamepad>/dpad");
            accionNavegar.AddBinding("<Gamepad>/rightStick");
            accionNavegar.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            accionNavegar.performed += AlRecibirNavegacionFinal;
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            InputSystem.onDeviceChange += AlCambiarDispositivo;
            ReconstruirAcciones();
            accionTrazar?.Enable();
            accionCancelar?.Enable();
            accionPosRaton?.Enable();
            accionDeltaRaton?.Enable();
            accionNavegar?.Enable();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            InputSystem.onDeviceChange -= AlCambiarDispositivo;
            accionTrazar?.Disable();
            accionCancelar?.Disable();
            accionPosRaton?.Disable();
            accionDeltaRaton?.Disable();
            accionNavegar?.Disable();
            if (gestor?.Menu) gestor.Menu.EnSecuenciaFinal = false;
            if (camaraCompuesta && (!gestor?.Menu || !gestor.Menu.Abierto))
                camaraCompuesta.BloquearInteraccionExterna = false;
        }

        void AlCambiarDispositivo(InputDevice dispositivo, InputDeviceChange cambio)
        {
            if (dispositivo is not Gamepad) return;
            if (cambio != InputDeviceChange.Removed && cambio != InputDeviceChange.Disconnected) return;
            if (trazando) trazando = false;
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            if (camaraCompuesta)
            {
                camaraCompuesta.AlEntrarEnSigno -= AlEntrarEnSigno;
                camaraCompuesta.AlSalirDeSigno -= AlSalirDeSigno;
            }
            accionTrazar?.Dispose();
            accionCancelar?.Dispose();
            accionPosRaton?.Dispose();
            accionDeltaRaton?.Dispose();
            if (accionNavegar != null) accionNavegar.performed -= AlRecibirNavegacionFinal;
            accionNavegar?.Dispose();
            if (matLineaFinal) Destroy(matLineaFinal);
            if (lineaFinal) Destroy(lineaFinal.gameObject);
        }

        void Update()
        {
            if (estado == EstadoActoFinal.Completado) return;
            if (!cam && camaraCompuesta) cam = camaraCompuesta.GetComponent<Camera>();

            if (estado == EstadoActoFinal.Esperando)
            {
                ActualizarIndicacionCercania();
                return;
            }

            if (estado == EstadoActoFinal.Encuadrado)
            {
                if ((!camaraCompuesta || !camaraCompuesta.BloquearInteraccionExterna) && Time.frameCount > ignorarHastaFotograma)
                {
                    ProcesarNavegacion();
                    ProcesarTrazo();
                }
                ActualizarVisualesEncuadre();
                return;
            }

            AvanzarSecuenciaFinal(Time.deltaTime);
        }

        public bool ObtenerPosicionEnPantalla(string id, out Vector2 pantalla)
        {
            pantalla = Vector2.zero;
            if (!cam) cam = camaraCompuesta ? camaraCompuesta.GetComponent<Camera>() : Camera.main;
            if (!cam) return false;
            PuntoDeElemento p = id == IdAnclaMuelle ? puntoMuelle : id == IdExtremoAgua ? puntoAgua : null;
            if (!p) return false;
            Vector3 sp = cam.WorldToScreenPoint(p.PosicionAnclaMundo);
            if (sp.z <= 0f) return false;
            pantalla = new Vector2(sp.x, sp.y);
            return true;
        }

        public bool EjecutarTrazoFinalPorCodigo()
        {
            if (estado is EstadoActoFinal.AcercandoOtraFigura or EstadoActoFinal.FundiendoAlPapel or EstadoActoFinal.Completado)
                return false;
            ColocarProtagonistaDeEspaldas();
            Vector3 destino = puntoAgua ? puntoAgua.PosicionAnclaMundo : transform.position + Vector3.back * 5f;
            CompletarTrazoFinal(destino);
            return true;
        }

        public void AvanzarSecuenciaFinal(float dt)
        {
            float paso = Mathf.Max(0f, dt);

            if (estado == EstadoActoFinal.AcercandoOtraFigura)
            {
                ActualizarLineaFinal();
                tiempoSecuencia += paso;
                float u = Mathf.Clamp01(tiempoSecuencia / Mathf.Max(0.1f, duracionAcercamiento));
                if (otraFigura)
                {
                    otraFigura.position = Vector3.Lerp(origenOtraFigura, destinoOtraFigura, Mathf.SmoothStep(0f, 1f, u));
                    Vector3 mirar = puntoMuelle ? puntoMuelle.PosicionAnclaMundo : transform.position;
                    Vector3 dir = mirar - otraFigura.position;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.001f)
                        otraFigura.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                }

                if (tiempoSecuencia >= duracionAcercamiento)
                {
                    estado = EstadoActoFinal.FundiendoAlPapel;
                    progresoFundido = 0f;
                }
                return;
            }

            if (estado == EstadoActoFinal.FundiendoAlPapel)
            {
                ActualizarLineaFinal();
                progresoFundido += paso / Mathf.Max(0.1f, duracionFundido);
                float alfa = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progresoFundido));
                FundidoDePapel.Asegurar(gestor ? gestor.transform : null).FijarInmediato(alfa);

                if (progresoFundido >= 1f)
                {
                    estado = EstadoActoFinal.Completado;
                    if (gestor?.Menu) gestor.Menu.EnSecuenciaFinal = false;
                    AlCompletarFinal?.Invoke();
                }
            }
        }

        void ColocarProtagonistaDeEspaldas()
        {
            if (!gestor || !gestor.Figura) return;
            Transform fig = gestor.Figura.transform;
            var cc = fig.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            // Mira mar adentro hacia el horizonte y la otra figura para quedar de espaldas a la cámara.
            Vector3 miraHacia = destinoOtraFigura;
            Vector3 dir = miraHacia - posicionProtagonista;
            dir.y = 0f;
            Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.Euler(0f, 210f, 0f);
            fig.SetPositionAndRotation(posicionProtagonista, rot);
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
            if (hiloFigura)
            {
                hiloFigura.AnclaExterna = null;
                hiloFigura.Reiniciar();
                hiloFigura.Simular(40);
            }
        }

        void ActualizarIndicacionCercania()
        {
            if (!camaraCompuesta || !puntoMuelle) return;
            bool cerca = camaraCompuesta.SignoCercano == Encuadrable && !camaraCompuesta.EstaEncuadrando;
            if (cerca)
            {
                float respira = OpcionesDelJuego.ReducirMovimiento
                    ? 0.72f
                    : 0.55f + 0.25f * Mathf.Sin(Time.time * 2.4f);
                puntoMuelle.FijarEstado(true, estado: 0, opacidad: respira);

                if (!camaraCompuesta.BloquearInteraccionExterna && Mouse.current != null &&
                    Mouse.current.leftButton.wasPressedThisFrame && cam)
                {
                    Vector3 vp = cam.WorldToScreenPoint(puntoMuelle.PosicionAnclaMundo);
                    Vector2 raton = Mouse.current.position.ReadValue();
                    if (vp.z > 0f && Vector2.Distance(new Vector2(vp.x, vp.y), raton) <= Screen.height * 0.22f)
                        camaraCompuesta.IntentarEncuadrarSigno(Encuadrable);
                }
            }
            else
            {
                puntoMuelle.FijarEstado(false);
            }
            puntoAgua?.FijarEstado(false);
        }

        void AlEntrarEnSigno(SignoEncuadrable enc)
        {
            if (enc != Encuadrable || estado != EstadoActoFinal.Esperando) return;
            ColocarProtagonistaDeEspaldas();
            estado = EstadoActoFinal.Encuadrado;
            trazando = false;
            enfocadoId = IdAnclaMuelle;
            puntoLibreMundo = puntoMuelle ? puntoMuelle.PosicionAnclaMundo : transform.position;
            ignorarHastaFotograma = Time.frameCount;
            navegacionNeutral = true;
            enfriamientoSalto = 0f;
            saltoPendiente = false;
            ActualizarVisualesEncuadre();
        }

        void AlSalirDeSigno(SignoEncuadrable enc)
        {
            if (enc != Encuadrable || estado != EstadoActoFinal.Encuadrado) return;
            estado = EstadoActoFinal.Esperando;
            trazando = false;
            trazador?.OcultarTodo();
            puntoMuelle?.FijarEstado(false);
            puntoAgua?.FijarEstado(false);
            if (hiloFigura) hiloFigura.AnclaExterna = null;
        }

        void AlRecibirNavegacionFinal(InputAction.CallbackContext ctx)
        {
            if (estado != EstadoActoFinal.Encuadrado || Time.frameCount <= ignorarHastaFotograma || !navegacionNeutral) return;
            if (ctx.ReadValue<Vector2>().sqrMagnitude > 0.20f)
                saltoPendiente = true;
        }

        void ProcesarNavegacion()
        {
            if (!cam || !puntoMuelle || !puntoAgua) return;

            Vector2 posRaton = accionPosRaton.ReadValue<Vector2>();
            Vector2 deltaRaton = accionDeltaRaton.ReadValue<Vector2>();
            bool movio = ratonInicializado && (posRaton - ultimaPosRaton).sqrMagnitude > 0.25f;
            ultimaPosRaton = posRaton;
            ratonInicializado = true;

            bool pulsoRaton = Mouse.current != null &&
                              (Mouse.current.leftButton.wasPressedThisFrame ||
                               Mouse.current.leftButton.isPressed ||
                               Mouse.current.leftButton.wasReleasedThisFrame);
            if (deltaRaton.sqrMagnitude > 0.25f || movio || pulsoRaton)
                modoRaton = true;

            Vector2 nav = accionNavegar.ReadValue<Vector2>();
            if (saltoPendiente)
            {
                saltoPendiente = false;
                modoRaton = false;
                enfocadoId = enfocadoId == IdAnclaMuelle ? IdExtremoAgua : IdAnclaMuelle;
                if (nav.sqrMagnitude > 0.20f)
                {
                    enfriamientoSalto = 0.24f;
                    navegacionNeutral = false;
                }
                else
                {
                    navegacionNeutral = true;
                    enfriamientoSalto = 0f;
                }
            }
            else if (nav.sqrMagnitude > 0.20f)
            {
                modoRaton = false;
                enfriamientoSalto -= Time.deltaTime;
                if (navegacionNeutral || enfriamientoSalto <= 0f)
                {
                    enfocadoId = enfocadoId == IdAnclaMuelle ? IdExtremoAgua : IdAnclaMuelle;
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
                Vector3 spMuelle = cam.WorldToScreenPoint(puntoMuelle.PosicionAnclaMundo);
                Vector3 spAgua = cam.WorldToScreenPoint(puntoAgua.PosicionAnclaMundo);
                float radio = Mathf.Max(56f, cam.pixelHeight * 0.11f);
                float dMuelle = spMuelle.z > 0f ? Vector2.Distance(posRaton, new Vector2(spMuelle.x, spMuelle.y)) : float.PositiveInfinity;
                float dAgua = spAgua.z > 0f ? Vector2.Distance(posRaton, new Vector2(spAgua.x, spAgua.y)) : float.PositiveInfinity;

                if (!trazando && dMuelle <= radio)
                {
                    enfocadoId = IdAnclaMuelle;
                    puntoLibreMundo = puntoMuelle.PosicionAnclaMundo;
                }
                else if (dAgua <= radio * 1.45f)
                {
                    enfocadoId = IdExtremoAgua;
                    puntoLibreMundo = puntoAgua.PosicionAnclaMundo;
                }
                else
                {
                    enfocadoId = null;
                    Vector3 centro = Vector3.Lerp(puntoMuelle.PosicionAnclaMundo, puntoAgua.PosicionAnclaMundo, 0.5f);
                    var plano = new Plane(-cam.transform.forward, centro);
                    Ray rayo = cam.ScreenPointToRay(new Vector3(posRaton.x, posRaton.y, 0f));
                    if (plano.Raycast(rayo, out float d))
                        puntoLibreMundo = rayo.GetPoint(d);
                }
            }
            else
            {
                puntoLibreMundo = enfocadoId == IdExtremoAgua
                    ? puntoAgua.PosicionAnclaMundo
                    : puntoMuelle.PosicionAnclaMundo;
            }
        }

        void ProcesarTrazo()
        {
            if (accionCancelar.WasPressedThisFrame() && trazando)
            {
                trazando = false;
                return;
            }

            bool alternar = OpcionesDelJuego.Almacen.ExisteArchivo
                ? OpcionesDelJuego.AlternarTrazado
                : (OpcionesDelJuego.AlternarTrazado || (gestor?.Controlador && gestor.Controlador.AlternarTrazado));
            bool pulso = accionTrazar.WasPressedThisFrame();
            bool solto = accionTrazar.WasReleasedThisFrame();

            if (alternar)
            {
                if (!pulso) return;
                if (!trazando)
                {
                    if (enfocadoId == IdAnclaMuelle)
                    {
                        trazando = true;
                        if (!modoRaton) enfocadoId = IdExtremoAgua;
                    }
                }
                else
                {
                    trazando = false;
                    if (enfocadoId != IdAnclaMuelle)
                        CompletarTrazoFinal(AcotarDestinoSobreAgua(puntoLibreMundo));
                }
                return;
            }

            if (pulso && enfocadoId == IdAnclaMuelle)
            {
                trazando = true;
            }
            else if (solto && trazando)
            {
                trazando = false;
                if (enfocadoId != IdAnclaMuelle)
                    CompletarTrazoFinal(AcotarDestinoSobreAgua(puntoLibreMundo));
            }
        }

        Vector3 AcotarDestinoSobreAgua(Vector3 candidato)
        {
            if (!puntoMuelle || !puntoAgua) return candidato;
            if (Vector3.Distance(candidato, puntoMuelle.PosicionAnclaMundo) < 1.2f)
                return puntoAgua.PosicionAnclaMundo;
            Vector3 baseAgua = puntoAgua.PosicionAnclaMundo;
            Vector3 delta = candidato - baseAgua;
            if (delta.magnitude > 2.4f)
                return baseAgua + delta.normalized * 2.4f;
            return candidato;
        }

        void CompletarTrazoFinal(Vector3 destinoAgua)
        {
            puntaAguaMundo = destinoAgua;
            trazando = false;
            estado = EstadoActoFinal.AcercandoOtraFigura;
            tiempoSecuencia = 0f;
            progresoFundido = 0f;

            puntoMuelle?.FijarEstado(false);
            puntoAgua?.FijarEstado(false);
            trazador?.OcultarTodo();
            if (hiloFigura)
            {
                hiloFigura.AnclaExterna = null;
                hiloFigura.Reiniciar();
                hiloFigura.Simular(40);
            }

            if (gestor?.Menu) gestor.Menu.EnSecuenciaFinal = true;
            if (gestor?.Movimiento) gestor.Movimiento.Bloqueado = true;
            if (camaraCompuesta) camaraCompuesta.BloquearInteraccionExterna = true;

            AsegurarLineaFinal();
            lineaFinal.enabled = true;
            ActualizarLineaFinal();

            if (otraFigura)
            {
                otraFigura.position = origenOtraFigura;
                Vector3 mirar = puntoMuelle ? puntoMuelle.PosicionAnclaMundo : transform.position;
                Vector3 dir = mirar - origenOtraFigura;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    otraFigura.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                otraFigura.gameObject.SetActive(true);
            }
            if (otraFiguraEterea)
                otraFiguraEterea.Definicion = 0.25f;

            AlAtarLineaFinal?.Invoke();
        }

        void ActualizarVisualesEncuadre()
        {
            if (puntoMuelle)
                puntoMuelle.FijarEstado(true, (enfocadoId == IdAnclaMuelle || trazando) ? 1 : 0, 0.96f);
            if (puntoAgua)
                puntoAgua.FijarEstado(true, enfocadoId == IdExtremoAgua ? 1 : 0, trazando ? 0.94f : 0.72f);

            // El hilo de la protagonista sale libre de su mano hacia fuera sin cruzarle el torso;
            // el trazo vivo hacia el agua nace directamente del bolardo del muelle.
            if (hiloFigura) hiloFigura.AnclaExterna = null;
            if (trazando && puntoMuelle)
            {
                Vector3 ancla = puntoMuelle.PosicionAnclaMundo;
                trazador.ActualizarTrazoVivo(ancla, ancla, puntoLibreMundo, debil: false, pulso: 0f);
            }
            else
            {
                trazador.OcultarTrazoVivo();
            }

            trazador.MostrarPuntoDeTinta(puntoLibreMundo, !string.IsNullOrEmpty(enfocadoId));
        }

        void AsegurarLineaFinal()
        {
            if (lineaFinal) return;
            Shader s = Shader.Find("PortSemblant/LineaDeVinculo");
            var go = new GameObject("LineaFinalMuelleAgua");
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(transform, true);
            lineaFinal = go.AddComponent<LineRenderer>();
            lineaFinal.useWorldSpace = true;
            lineaFinal.shadowCastingMode = ShadowCastingMode.Off;
            lineaFinal.receiveShadows = false;
            lineaFinal.numCornerVertices = 4;
            lineaFinal.numCapVertices = 4;
            lineaFinal.textureMode = LineTextureMode.Stretch;
            lineaFinal.widthMultiplier = 0.092f;
            lineaFinal.widthCurve = new AnimationCurve(
                new Keyframe(0f, 1.18f),
                new Keyframe(0.35f, 1.0f),
                new Keyframe(0.80f, 0.78f),
                new Keyframe(1f, 0.42f));
            matLineaFinal = new Material(s) { hideFlags = HideFlags.DontSave };
            matLineaFinal.SetFloat("_Impreso", 0f);
            matLineaFinal.SetFloat("_Opacidad", 0.98f);
            matLineaFinal.SetFloat("_FiloPapel", 1f);
            matLineaFinal.SetFloat("_PruebaZ", (float)CompareFunction.LessEqual);
            lineaFinal.sharedMaterial = matLineaFinal;
        }

        void ActualizarLineaFinal()
        {
            if (!lineaFinal || !puntoMuelle) return;
            Vector3 origen = puntoMuelle.PosicionAnclaMundo;
            const int seg = 32;
            lineaFinal.positionCount = seg;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float escalaOnda = reducir ? 0.12f : 1f;
            float t = Time.time;

            for (int i = 0; i < seg; i++)
            {
                float u = (float)i / (seg - 1);
                Vector3 p = Vector3.Lerp(origen, puntaAguaMundo, u);
                // Cae desde el bolardo hacia el agua abierta y deja flotar su extremo suelto sobre el mar.
                p.y -= Mathf.Sin(u * Mathf.PI * 0.80f) * 0.56f;
                float onda = u * u * escalaOnda;
                p.y += Mathf.Sin(t * 1.9f - u * 4.4f) * 0.14f * onda;
                p.x += Mathf.Cos(t * 1.4f - u * 3.1f) * 0.16f * onda;
                lineaFinal.SetPosition(i, p);
            }
        }

        void ReconstruirAcciones()
        {
            bool activar = isActiveAndEnabled || (accionTrazar != null && accionTrazar.enabled);
            accionTrazar?.Disable(); accionTrazar?.Dispose();
            accionCancelar?.Disable(); accionCancelar?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string trTec = mapa.ObtenerRuta(AccionControl.Trazar, DispositivoControl.Teclado);
            string trMan = mapa.ObtenerRuta(AccionControl.Trazar, DispositivoControl.Mando);
            string canTec = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Teclado);
            string canMan = mapa.ObtenerRuta(AccionControl.CancelarTrazo, DispositivoControl.Mando);

            accionTrazar = new InputAction("FinalTrazar", InputActionType.Button);
            accionTrazar.AddBinding("<Mouse>/leftButton");
            accionTrazar.AddBinding(string.IsNullOrEmpty(trMan) ? "<Gamepad>/buttonSouth" : trMan);
            if (string.Equals(trMan, "<Gamepad>/buttonSouth", StringComparison.OrdinalIgnoreCase))
                accionTrazar.AddBinding("<Gamepad>/rightTrigger");
            accionTrazar.AddBinding(string.IsNullOrEmpty(trTec) ? "<Keyboard>/space" : trTec);
            if (string.Equals(trTec, "<Keyboard>/space", StringComparison.OrdinalIgnoreCase))
                accionTrazar.AddBinding("<Keyboard>/enter");

            accionCancelar = new InputAction("FinalCancelar", InputActionType.Button);
            accionCancelar.AddBinding("<Mouse>/rightButton");
            if (!string.IsNullOrEmpty(canTec)) accionCancelar.AddBinding(canTec);
            if (!string.IsNullOrEmpty(canMan)) accionCancelar.AddBinding(canMan);

            if (activar)
            {
                accionTrazar.Enable();
                accionCancelar.Enable();
            }
        }
    }
}