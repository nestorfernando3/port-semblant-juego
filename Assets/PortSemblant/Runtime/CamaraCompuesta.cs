using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant
{
    /// <summary>
    /// Cámara compuesta de Port-Semblant con cámara con margen como base y paso de encuadrar un signo.
    /// Toda composición procede de componentes Encuadre y SignoEncuadrable.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CamaraCompuesta : MonoBehaviour
    {
        [SerializeField] Transform objetivo;
        [SerializeField] MovimientoFigura movimiento;
        [SerializeField] ModoCamara modo = ModoCamara.ConMargen;

        [Header("Seguimiento y encuadre")]
        [SerializeField] float alturaFocoFigura = 1.15f;
        [SerializeField] float suavizadoGuiado = 0.35f;
        [SerializeField] float distanciaGuiadoMinima = 6.8f;
        [SerializeField] float distanciaGuiadoMaxima = 8.8f;
        [SerializeField] float alturaGuiadoMinima = 2.1f;
        [SerializeField] float alturaGuiadoMaxima = 3.1f;
        [SerializeField, Range(0f, 1f)] float pesoMiradaFigura = 0.52f;
        [SerializeField] float suavizadoSigno = 0.28f;
        [SerializeField] float esperaSalidaCaminando = 0.18f;

        [Header("Margen de giro")]
        [SerializeField] float sensibilidadRaton = 0.08f;
        [SerializeField] float suavizadoGiro = 10f;
        [SerializeField] float esperaRetorno = 0.35f;
        [SerializeField] float velocidadRetorno = 4.5f;

        [Header("Oclusión")]
        public const float DistanciaMinimaSegura = 2.0f;
        [SerializeField] float radioCamara = 0.25f;
        [SerializeField] float margenObstaculo = 0.15f;
        [SerializeField] float distanciaMinima = DistanciaMinimaSegura;

        public float DistanciaMinimaEfectiva => Mathf.Max(DistanciaMinimaSegura, distanciaMinima);

        readonly List<Encuadre> encuadres = new();
        readonly List<SignoEncuadrable> signos = new();

        Camera cam;
        Encuadre encuadreActual;
        SignoEncuadrable signoActual;
        SignoEncuadrable signoCercano;
        SignoEncuadrable signoCelebrando;
        float tiempoRestanteCelebracion;
        float duracionCelebracion;
        float distanciaLiberarCelebracion;
        Vector3 origenCelebracion;
        float tiempoRetornoSuave;

        Vector2 objetivoMargen, giroMargen;
        float tiempoSinGiro;
        Vector3 velPosicion;
        float velFov;
        bool inicializada;
        float tiempoIntencionCaminar;
        bool esperandoSoltarMovimiento;
        int ultimoFotogramaSalirDeSigno = -1;
        int ignorarEntradaHastaFotograma = -1;

        InputAction accionInteractuar, accionSalir, accionRaton, accionPalanca;

        public event Action<SignoEncuadrable> AlEntrarEnSigno;
        public event Action<SignoEncuadrable> AlSalirDeSigno;
        public Func<bool> AlIntentarSalirCaminando;
        public Func<bool> AlIntentarCancelarSigno;
        public bool BloquearInteraccionExterna { get; set; }
        /// <summary>Evita que la misma tecla que cierra un menú salga de un signo en el mismo fotograma.</summary>
        public void IgnorarEntradaEnEsteFotograma() => ignorarEntradaHastaFotograma = Time.frameCount;
        /// <summary>Verdadero en el mismo fotograma en que Esc/B salió o canceló dentro de un signo, para no abrir pausa a la vez.</summary>
        public bool SalioDeSignoEnEsteFotograma => ultimoFotogramaSalirDeSigno == Time.frameCount;

        public Transform Objetivo { get => objetivo; set => objetivo = value; }
        public Encuadre EncuadreActual => encuadreActual;
        public SignoEncuadrable SignoActual => signoActual;
        public SignoEncuadrable SignoCercano => signoCercano;
        public SignoEncuadrable SignoCelebrando => signoCelebrando;
        public bool EstaEncuadrando => signoActual != null;
        public bool EstaCelebrando => signoCelebrando != null;
        public Vector2 GiroActual => giroMargen;

        /// <summary>Giro horizontal de referencia para el movimiento: en Fijo y ConMargen usa el encuadre base.</summary>
        public float GiroBaseMovimiento
        {
            get
            {
                if (!EstaEncuadrando && !EstaCelebrando && modo != ModoCamara.Guiado && encuadreActual)
                    return encuadreActual.RotacionBase.eulerAngles.y;
                return transform.eulerAngles.y;
            }
        }

        public ModoCamara Modo
        {
            get => modo;
            set
            {
                if (modo == value) return;
                float giroPrevio = GiroBaseMovimiento;
                modo = value;
                ReiniciarGiro();
                velPosicion = Vector3.zero;
                velFov = 0f;
                if (movimiento && !EstaEncuadrando) movimiento.NotificarCorte(giroPrevio);
            }
        }

        public void Preparar(Transform obj, MovimientoFigura mov, ModoCamara modoInicial = ModoCamara.ConMargen)
        {
            objetivo = obj;
            movimiento = mov;
            modo = modoInicial;
        }

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (!movimiento && objetivo) movimiento = objetivo.GetComponent<MovimientoFigura>();

            ReconstruirAccionesReasignables();

            accionRaton = new InputAction("GiroRaton", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            accionPalanca = new InputAction("GiroPalanca", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2");
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAccionesReasignables;
            ReconstruirAccionesReasignables();
            accionInteractuar?.Enable(); accionSalir?.Enable();
            accionRaton?.Enable(); accionPalanca?.Enable();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesReasignables;
            accionInteractuar?.Disable(); accionSalir?.Disable();
            accionRaton?.Disable(); accionPalanca?.Disable();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAccionesReasignables;
            accionInteractuar?.Dispose(); accionSalir?.Dispose();
            accionRaton?.Dispose(); accionPalanca?.Dispose();
        }

        void ReconstruirAccionesReasignables()
        {
            bool activar = isActiveAndEnabled || (accionInteractuar != null && accionInteractuar.enabled);
            accionInteractuar?.Disable(); accionInteractuar?.Dispose();
            accionSalir?.Disable(); accionSalir?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string encTec = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Teclado);
            string encMan = mapa.ObtenerRuta(AccionControl.Encuadrar, DispositivoControl.Mando);
            string salTec = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Teclado);
            string salMan = mapa.ObtenerRuta(AccionControl.SalirCuadro, DispositivoControl.Mando);

            accionInteractuar = new InputAction("EncuadrarSigno", InputActionType.Button);
            accionInteractuar.AddBinding(string.IsNullOrEmpty(encTec) ? "<Keyboard>/e" : encTec);
            accionInteractuar.AddBinding(string.IsNullOrEmpty(encMan) ? "<Gamepad>/buttonSouth" : encMan);

            accionSalir = new InputAction("SalirEncuadre", InputActionType.Button);
            accionSalir.AddBinding(string.IsNullOrEmpty(salTec) ? "<Keyboard>/escape" : salTec);
            accionSalir.AddBinding(string.IsNullOrEmpty(salMan) ? "<Gamepad>/buttonEast" : salMan);

            if (activar)
            {
                accionInteractuar.Enable();
                accionSalir.Enable();
            }
        }

        void Update()
        {
            ActualizarSignoCercano();

            if (Time.frameCount <= ignorarEntradaHastaFotograma) return;

            if (!BloquearInteraccionExterna && !EstaEncuadrando && accionInteractuar.WasPressedThisFrame() && signoCercano)
            {
                IntentarEncuadrarSigno(signoCercano);
            }
            else if (!BloquearInteraccionExterna && EstaEncuadrando && accionSalir.WasPressedThisFrame())
            {
                ultimoFotogramaSalirDeSigno = Time.frameCount;
                if (AlIntentarCancelarSigno == null || AlIntentarCancelarSigno())
                    SalirDeSigno();
            }
        }

        void LateUpdate()
        {
            ActualizarSignoCercano();

            if (!BloquearInteraccionExterna && EstaEncuadrando && movimiento)
                ProcesarSalidaCaminando(movimiento.EntradaActual, Time.deltaTime);

            if (!EstaEncuadrando && !BloquearInteraccionExterna && modo == ModoCamara.ConMargen)
                AplicarGiro(accionRaton.ReadValue<Vector2>(), accionPalanca.ReadValue<Vector2>(), Time.deltaTime);

            Actualizar(Time.deltaTime, inmediato: !inicializada);
        }

        /// <summary>Inicia el encuadre del signo cercano o del indicado. Detiene a la figura mientras dura.</summary>
        public bool IntentarEncuadrarSigno(SignoEncuadrable signo = null, bool inmediato = false)
        {
            if (!signo)
            {
                ActualizarSignoCercano();
                signo = signoCercano;
            }
            if (!signo) return false;

            signoActual = signo;
            signoCelebrando = null;
            tiempoRestanteCelebracion = 0f;
            tiempoRetornoSuave = 0f;
            ReiniciarGiro();
            velPosicion = Vector3.zero;
            velFov = 0f;
            tiempoIntencionCaminar = 0f;
            esperandoSoltarMovimiento = movimiento && movimiento.EntradaActual.sqrMagnitude > 0.12f;
            if (movimiento) movimiento.Bloqueado = true;

            if (inmediato) Actualizar(0f, inmediato: true);
            else if (OpcionesDelJuego.ReducirMovimiento)
            {
                FundidoDePapel.Instancia?.PulsoTransicion(0.14f, () => Actualizar(0f, inmediato: true));
            }
            AlEntrarEnSigno?.Invoke(signoActual);
            return true;
        }

        /// <summary>Abandona el encuadre del signo y devuelve el movimiento a la figura.</summary>
        public void SalirDeSigno(bool inmediato = false)
        {
            if (inmediato)
            {
                signoCelebrando = null;
                tiempoRestanteCelebracion = 0f;
                tiempoRetornoSuave = 0f;
            }
            if (!signoActual) return;
            SignoEncuadrable previo = signoActual;
            signoActual = null;
            velPosicion = Vector3.zero;
            velFov = 0f;
            tiempoIntencionCaminar = 0f;
            esperandoSoltarMovimiento = false;
            if (movimiento) movimiento.Bloqueado = false;
            if (inmediato) Actualizar(0f, inmediato: true);
            else if (OpcionesDelJuego.ReducirMovimiento)
            {
                FundidoDePapel.Instancia?.PulsoTransicion(0.14f, () => Actualizar(0f, inmediato: true));
            }
            AlSalirDeSigno?.Invoke(previo);
        }

        /// <summary>
        /// Libera a la figura tras rehacer un signo pero mantiene el cuadro sobre el puesto mientras avanza el color
        /// y quien lo usa recupera su gesto; devuelve la cámara con calma al terminar o si la figura se aleja.
        /// </summary>
        public void MantenerCuadroTrasRehacer(SignoEncuadrable signo, float duracion = 5.5f, float distanciaLiberacion = 3.2f)
        {
            if (!signo) return;
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                CancelarCelebracion();
                return;
            }
            signoCelebrando = signo;
            duracionCelebracion = Mathf.Max(0.5f, duracion);
            tiempoRestanteCelebracion = duracionCelebracion;
            distanciaLiberarCelebracion = Mathf.Max(1f, distanciaLiberacion);
            origenCelebracion = objetivo ? objetivo.position : signo.CentroActivacionMundo;
            tiempoRetornoSuave = 0f;
        }

        public void CancelarCelebracion()
        {
            signoCelebrando = null;
            tiempoRestanteCelebracion = 0f;
            tiempoRetornoSuave = 0f;
        }

        /// <summary>Procesa la intención de caminar para salir del encuadre de un signo. Público para pruebas.</summary>
        public bool ProcesarSalidaCaminando(Vector2 entrada, float dt)
        {
            if (!EstaEncuadrando) return false;
            bool activa = entrada.sqrMagnitude > 0.12f;
            if (!activa)
            {
                esperandoSoltarMovimiento = false;
                tiempoIntencionCaminar = 0f;
                return false;
            }

            // Si el jugador aún mantenía una tecla al pulsar E, evita salir en el primer fotograma.
            float umbral = esperandoSoltarMovimiento ? esperaSalidaCaminando * 2f : esperaSalidaCaminando;
            tiempoIntencionCaminar += dt;
            if (tiempoIntencionCaminar >= umbral)
            {
                tiempoIntencionCaminar = 0f;
                esperandoSoltarMovimiento = true;
                if (AlIntentarSalirCaminando != null && !AlIntentarSalirCaminando())
                    return false;
                SalirDeSigno();
                return true;
            }
            return false;
        }

        /// <summary>Aplica el giro limitado del modo ConMargen y su retorno automático a la composición.</summary>
        public void AplicarGiro(Vector2 deltaRaton, Vector2 palanca, float dt)
        {
            if (OpcionesDelJuego.ReducirMovimiento)
            {
                ReiniciarGiro();
                return;
            }
            Vector2 margen = encuadreActual ? encuadreActual.MargenGiro : Vector2.zero;
            if (margen.sqrMagnitude < 0.0001f)
            {
                ReiniciarGiro();
                return;
            }

            if (palanca.sqrMagnitude > 0.01f)
            {
                Vector2 acotada = Vector2.ClampMagnitude(palanca, 1f);
                objetivoMargen = new Vector2(acotada.x * margen.x, acotada.y * margen.y);
                tiempoSinGiro = 0f;
            }
            else if (deltaRaton.sqrMagnitude > 0.0001f)
            {
                objetivoMargen.x = Mathf.Clamp(objetivoMargen.x + deltaRaton.x * sensibilidadRaton, -margen.x, margen.x);
                objetivoMargen.y = Mathf.Clamp(objetivoMargen.y + deltaRaton.y * sensibilidadRaton, -margen.y, margen.y);
                tiempoSinGiro = 0f;
            }
            else
            {
                tiempoSinGiro += dt;
                if (tiempoSinGiro >= esperaRetorno)
                {
                    float factor = 1f - Mathf.Exp(-velocidadRetorno * dt);
                    objetivoMargen = Vector2.Lerp(objetivoMargen, Vector2.zero, factor);
                    if (objetivoMargen.sqrMagnitude < 0.0004f) objetivoMargen = Vector2.zero;
                }
            }

            objetivoMargen.x = Mathf.Clamp(objetivoMargen.x, -margen.x, margen.x);
            objetivoMargen.y = Mathf.Clamp(objetivoMargen.y, -margen.y, margen.y);

            float t = dt > 0f ? 1f - Mathf.Exp(-suavizadoGiro * dt) : 1f;
            giroMargen = Vector2.Lerp(giroMargen, objetivoMargen, t);
            giroMargen.x = Mathf.Clamp(giroMargen.x, -margen.x, margen.x);
            giroMargen.y = Mathf.Clamp(giroMargen.y, -margen.y, margen.y);
        }

        /// <summary>Calcula y aplica la posición, orientación y campo de visión de la cámara.</summary>
        public void Actualizar(float dt, bool inmediato = false)
        {
            if (!cam) cam = GetComponent<Camera>();
            if (!objetivo && !signoActual) return;

            if (signoActual)
            {
                ActualizarSigno(signoActual, dt, inmediato, aperturaExtra: 0f);
                inicializada = true;
                return;
            }

            if (signoCelebrando)
            {
                bool lejos = objetivo && Vector3.Distance(objetivo.position, origenCelebracion) >= distanciaLiberarCelebracion;
                if (dt > 0f) tiempoRestanteCelebracion -= dt;
                if (lejos || tiempoRestanteCelebracion <= 0f)
                {
                    signoCelebrando = null;
                    tiempoRestanteCelebracion = 0f;
                    tiempoRetornoSuave = 1.15f;
                    velPosicion = Vector3.zero;
                    velFov = 0f;
                }
                else
                {
                    float progreso = 1f - Mathf.Clamp01(tiempoRestanteCelebracion / Mathf.Max(0.1f, duracionCelebracion));
                    // Abre ligeramente el cuadro mientras se extiende la acuarela para que todo el puesto respire.
                    ActualizarSigno(signoCelebrando, dt, inmediato, aperturaExtra: Mathf.SmoothStep(0f, 3.5f, progreso));
                    inicializada = true;
                    return;
                }
            }

            Encuadre.Recoger(encuadres);
            if (encuadres.Count == 0) return;

            if (modo == ModoCamara.Guiado)
                ActualizarGuiado(dt, inmediato);
            else
                ActualizarPorEncuadre(dt, inmediato);

            inicializada = true;
        }

        void ActualizarSigno(SignoEncuadrable signo, float dt, bool inmediato, float aperturaExtra)
        {
            signo.CalcularCuadro(
                cam.aspect, out Vector3 destinoPos, out Quaternion destinoRot, out float destinoFov,
                OclusionCamara.MascaraPorDefecto, objetivo);
            destinoFov = Mathf.Clamp(destinoFov + aperturaExtra, 24f, 64f);

            if (inmediato || dt <= 0f)
            {
                transform.SetPositionAndRotation(destinoPos, destinoRot);
                cam.fieldOfView = destinoFov;
                velPosicion = Vector3.zero;
                velFov = 0f;
                return;
            }

            transform.position = Vector3.SmoothDamp(transform.position, destinoPos, ref velPosicion, suavizadoSigno, Mathf.Infinity, dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, destinoRot, 1f - Mathf.Exp(-9f * dt));
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, destinoFov, ref velFov, suavizadoSigno, Mathf.Infinity, dt);
        }

        void ActualizarPorEncuadre(float dt, bool inmediato)
        {
            Vector3 foco = FocoFigura();
            Encuadre siguiente = ElegirEncuadre(foco);
            if (!siguiente) return;

            bool huboCorte = encuadreActual && encuadreActual != siguiente;
            if (huboCorte)
            {
                float giroAnterior = encuadreActual.RotacionBase.eulerAngles.y;
                encuadreActual = siguiente;
                ReiniciarGiro();
                if (movimiento) movimiento.NotificarCorte(giroAnterior);
                if (OpcionesDelJuego.ReducirMovimiento && !inmediato && dt > 0f && inicializada)
                    FundidoDePapel.Instancia?.PulsoTransicion(0.12f);
            }
            else if (!encuadreActual)
            {
                encuadreActual = siguiente;
            }

            float minDist = DistanciaMinimaEfectiva;
            Encuadre encuadreVisual = encuadreActual;
            Vector3 deseada = encuadreVisual.PosicionMundo;
            bool obstruida;
            Vector3 segura;
            bool vistaLateral = false;

            if (!OclusionCamara.TryResolverEncuadre(
                    foco, deseada, objetivo, radioCamara, margenObstaculo, minDist,
                    OclusionCamara.MascaraPorDefecto, out segura, out obstruida))
            {
                // Si el encuadre actual no cabe a >= 2 m, prueba primero un encuadre vecino despejado y luego una posición lateral.
                if (IntentarEncuadreVecino(foco, encuadreActual, minDist, out Encuadre vecino, out Vector3 posVecino, out bool obsVecino))
                {
                    encuadreVisual = vecino;
                    deseada = vecino.PosicionMundo;
                    segura = posVecino;
                    obstruida = obsVecino;
                }
                else
                {
                    segura = OclusionCamara.Resolver(
                        foco, deseada, objetivo, radioCamara, margenObstaculo, minDist,
                        OclusionCamara.MascaraPorDefecto, out obstruida);
                    vistaLateral = true;
                }
            }

            Vector3 mirada = encuadreVisual.MiradaMundo;
            if (vistaLateral)
            {
                mirada = foco;
            }
            else if (obstruida)
            {
                float desplazamiento = Vector3.Distance(deseada, segura);
                float peso = Mathf.Clamp01(desplazamiento / 2.5f);
                mirada = Vector3.Lerp(mirada, foco, peso);
            }

            Quaternion rotBase = Quaternion.LookRotation((mirada - segura).normalized, Vector3.up);
            Quaternion rotFinal = rotBase;
            if (modo == ModoCamara.ConMargen && giroMargen.sqrMagnitude > 0.000001f)
            {
                Vector3 euler = rotBase.eulerAngles;
                float cabeceo = NormalizarAngulo(euler.x);
                rotFinal = Quaternion.Euler(Mathf.Clamp(cabeceo - giroMargen.y, -80f, 80f), euler.y + giroMargen.x, 0f);
            }

            // En Fijo y ConMargen se corta limpio al entrar en un nuevo cuadro, salvo al volver con calma de celebrar un signo.
            if (tiempoRetornoSuave > 0f && !inmediato && dt > 0f)
            {
                tiempoRetornoSuave = Mathf.Max(0f, tiempoRetornoSuave - dt);
                transform.position = Vector3.SmoothDamp(transform.position, segura, ref velPosicion, 0.36f, Mathf.Infinity, dt);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotFinal, 1f - Mathf.Exp(-5.5f * dt));
                cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, encuadreVisual.CampoDeVision, ref velFov, 0.36f, Mathf.Infinity, dt);
                return;
            }

            if (inmediato || huboCorte || dt <= 0f || !inicializada)
            {
                transform.SetPositionAndRotation(segura, rotFinal);
                cam.fieldOfView = encuadreVisual.CampoDeVision;
                velPosicion = Vector3.zero;
                return;
            }

            Vector3 siguientePos = obstruida
                ? segura
                : Vector3.SmoothDamp(transform.position, segura, ref velPosicion, 0.25f, Mathf.Infinity, dt);
            if (!OclusionCamara.TryResolverEncuadre(
                    foco, siguientePos, objetivo, radioCamara, margenObstaculo, minDist,
                    OclusionCamara.MascaraPorDefecto, out Vector3 pasoSeguro, out bool obstruidaPaso))
            {
                pasoSeguro = segura;
                obstruidaPaso = true;
            }
            if (obstruidaPaso) velPosicion = Vector3.zero;
            transform.SetPositionAndRotation(pasoSeguro, rotFinal);
            cam.fieldOfView = encuadreVisual.CampoDeVision;
        }

        void ActualizarGuiado(float dt, bool inmediato)
        {
            encuadres.Sort((a, b) => a.Orden.CompareTo(b.Orden));
            Vector3 posFigura = objetivo.position;
            Vector3 foco = FocoFigura();

            EvaluarRecorrido(posFigura, out Vector3 desplazamiento, out Vector3 miradaRelativa, out float fovDestino, out Encuadre cercano);
            encuadreActual = cercano;

            // El modo guiado acompasa el avance de la figura conservando el ángulo, la altura y el lente de cada encuadre.
            float minDist = DistanciaMinimaEfectiva;
            Vector3 deseada = posFigura + desplazamiento;
            bool vistaLateral = !OclusionCamara.TryResolverEncuadre(
                foco, deseada, objetivo, radioCamara, margenObstaculo, minDist,
                OclusionCamara.MascaraPorDefecto, out Vector3 segura, out bool obstruida);
            if (vistaLateral)
            {
                segura = OclusionCamara.Resolver(
                    foco, deseada, objetivo, radioCamara, margenObstaculo, minDist,
                    OclusionCamara.MascaraPorDefecto, out obstruida);
            }

            Vector3 miradaBase = posFigura + miradaRelativa;
            Vector3 miraFigura = foco + Vector3.up * 0.35f;
            Vector3 mirada = vistaLateral ? foco : Vector3.Lerp(miradaBase, miraFigura, obstruida ? 0.9f : pesoMiradaFigura);
            Quaternion rotDestino = Quaternion.LookRotation((mirada - segura).normalized, Vector3.up);

            if (inmediato || dt <= 0f || !inicializada)
            {
                transform.SetPositionAndRotation(segura, rotDestino);
                cam.fieldOfView = fovDestino;
                velPosicion = Vector3.zero;
                velFov = 0f;
                return;
            }

            Vector3 siguientePos = obstruida
                ? segura
                : Vector3.SmoothDamp(transform.position, segura, ref velPosicion, suavizadoGuiado, Mathf.Infinity, dt);
            bool vistaLateralPaso = !OclusionCamara.TryResolverEncuadre(
                foco, siguientePos, objetivo, radioCamara, margenObstaculo, minDist,
                OclusionCamara.MascaraPorDefecto, out Vector3 pasoSeguro, out bool obstruidaPaso);
            if (vistaLateralPaso)
            {
                pasoSeguro = OclusionCamara.Resolver(
                    foco, siguientePos, objetivo, radioCamara, margenObstaculo, minDist,
                    OclusionCamara.MascaraPorDefecto, out obstruidaPaso);
            }
            if (obstruida || obstruidaPaso) velPosicion = Vector3.zero;
            transform.position = pasoSeguro;
            Vector3 miradaActual = (vistaLateral || vistaLateralPaso)
                ? foco
                : Vector3.Lerp(miradaBase, miraFigura, obstruida || obstruidaPaso ? 0.9f : pesoMiradaFigura);
            Quaternion rotSuave = Quaternion.LookRotation((miradaActual - transform.position).normalized, Vector3.up);
            transform.rotation = obstruida || obstruidaPaso
                ? rotSuave
                : Quaternion.Slerp(transform.rotation, rotSuave, 1f - Mathf.Exp(-7f * dt));
            cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, fovDestino, ref velFov, suavizadoGuiado, Mathf.Infinity, dt);
        }

        void EvaluarRecorrido(
            Vector3 posicion, out Vector3 desplazamiento, out Vector3 miradaRelativa,
            out float fov, out Encuadre cercano)
        {
            if (encuadres.Count == 1)
            {
                cercano = encuadres[0];
                desplazamiento = DesplazamientoGuiado(cercano);
                miradaRelativa = cercano.MiradaMundo - cercano.AnclaMundo;
                fov = cercano.CampoDeVision;
                return;
            }

            int mejor = 0;
            float mejorT = 0f;
            float menorDistSq = float.PositiveInfinity;

            for (int i = 0; i < encuadres.Count - 1; i++)
            {
                Vector3 a = encuadres[i].AnclaMundo;
                Vector3 b = encuadres[i + 1].AnclaMundo;
                Vector3 seg = b - a;
                float largoSq = seg.sqrMagnitude;
                float t = largoSq > 0.0001f ? Mathf.Clamp01(Vector3.Dot(posicion - a, seg) / largoSq) : 0f;
                Vector3 p = a + seg * t;
                float distSq = (posicion - p).sqrMagnitude;
                if (distSq < menorDistSq)
                {
                    menorDistSq = distSq;
                    mejor = i;
                    mejorT = t;
                }
            }

            Encuadre e0 = encuadres[mejor];
            Encuadre e1 = encuadres[mejor + 1];
            desplazamiento = Vector3.Lerp(DesplazamientoGuiado(e0), DesplazamientoGuiado(e1), mejorT);
            miradaRelativa = Vector3.Lerp(e0.MiradaMundo - e0.AnclaMundo, e1.MiradaMundo - e1.AnclaMundo, mejorT);
            fov = Mathf.Lerp(e0.CampoDeVision, e1.CampoDeVision, mejorT);
            cercano = mejorT < 0.5f ? e0 : e1;
        }

        Vector3 DesplazamientoGuiado(Encuadre e)
        {
            Vector3 rel = e.PosicionMundo - e.AnclaMundo;
            Vector3 plano = new(rel.x, 0f, rel.z);
            float dist = Mathf.Clamp(plano.magnitude * 0.55f, distanciaGuiadoMinima, distanciaGuiadoMaxima);
            Vector3 dirPlano = plano.sqrMagnitude > 0.001f ? plano.normalized : Vector3.back;
            float altura = Mathf.Clamp(rel.y * 0.85f, alturaGuiadoMinima, alturaGuiadoMaxima);
            return dirPlano * dist + Vector3.up * altura;
        }

        Encuadre ElegirEncuadre(Vector3 punto)
        {
            // Histéresis: mantiene el encuadre activo mientras la figura siga dentro de su volumen,
            // salvo que entre en otro de prioridad estrictamente mayor.
            if (encuadreActual && encuadres.Contains(encuadreActual) && encuadreActual.Contiene(punto))
            {
                Encuadre superior = encuadreActual;
                for (int i = 0; i < encuadres.Count; i++)
                {
                    Encuadre e = encuadres[i];
                    if (e.Prioridad > superior.Prioridad && e.Contiene(punto)) superior = e;
                }
                return superior;
            }

            Encuadre dentro = null;
            for (int i = 0; i < encuadres.Count; i++)
            {
                Encuadre e = encuadres[i];
                if (!e.Contiene(punto)) continue;
                if (!dentro || e.Prioridad > dentro.Prioridad || (e.Prioridad == dentro.Prioridad && e.Orden > dentro.Orden))
                    dentro = e;
            }
            if (dentro) return dentro;

            // Respaldo si la figura roza el borde exterior: el volumen más cercano.
            Encuadre masCercano = encuadres[0];
            float menor = masCercano.DistanciaAlVolumen(punto);
            for (int i = 1; i < encuadres.Count; i++)
            {
                float d = encuadres[i].DistanciaAlVolumen(punto);
                if (d < menor) { menor = d; masCercano = encuadres[i]; }
            }
            return masCercano;
        }

        void ActualizarSignoCercano()
        {
            signoCercano = null;
            if (!objetivo) return;

            SignoEncuadrable.Recoger(signos);
            float menor = float.PositiveInfinity;
            Vector3 pos = objetivo.position;
            for (int i = 0; i < signos.Count; i++)
            {
                SignoEncuadrable s = signos[i];
                if (!s.EstaAlAlcance(pos)) continue;
                float d = s.DistanciaHorizontal(pos);
                if (d < menor) { menor = d; signoCercano = s; }
            }
        }

        bool IntentarEncuadreVecino(
            Vector3 foco, Encuadre origen, float minDist,
            out Encuadre vecino, out Vector3 segura, out bool obstruida)
        {
            vecino = null;
            segura = Vector3.zero;
            obstruida = false;
            if (!origen || encuadres.Count <= 1) return false;

            float mejorCosto = float.PositiveInfinity;
            for (int i = 0; i < encuadres.Count; i++)
            {
                Encuadre candidato = encuadres[i];
                if (!candidato || candidato == origen) continue;
                int saltoOrden = Mathf.Abs(candidato.Orden - origen.Orden);
                if (saltoOrden > 2) continue;

                float distCam = Vector3.Distance(candidato.PosicionMundo, foco);
                if (distCam < minDist || distCam > 42f) continue;

                if (!OclusionCamara.TryResolverEncuadre(
                        foco, candidato.PosicionMundo, objetivo, radioCamara, margenObstaculo, minDist,
                        OclusionCamara.MascaraPorDefecto, out Vector3 posCand, out bool obsCand))
                    continue;

                float costo = (obsCand ? 100f : 0f) + saltoOrden * 15f + distCam;
                if (costo < mejorCosto)
                {
                    mejorCosto = costo;
                    vecino = candidato;
                    segura = posCand;
                    obstruida = obsCand;
                }
            }
            return vecino != null;
        }

        Vector3 FocoFigura() => objetivo.position + Vector3.up * alturaFocoFigura;

        void ReiniciarGiro()
        {
            objetivoMargen = Vector2.zero;
            giroMargen = Vector2.zero;
            tiempoSinGiro = 0f;
        }

        static float NormalizarAngulo(float angulo) => angulo > 180f ? angulo - 360f : angulo;
    }
}
