using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PortSemblant
{
    /// <summary>
    /// Movimiento de la figura relativo a la cámara. Mantiene la dirección estable al cortar de encuadre
    /// mientras el jugador conserva su entrada, y se detiene al encuadrar un signo.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class MovimientoFigura : MonoBehaviour
    {
        [SerializeField] float velocidad = 3.2f;
        [SerializeField] float giroPorSegundo = 540f;
        [SerializeField] float gravedad = -18f;
        [SerializeField] float umbralCorte = 12f;
        [SerializeField] float anguloSoltarReferencia = 50f;
        [SerializeField] Transform camara;

        CharacterController controlador;
        CamaraCompuesta camaraCompuesta;
        InputAction mover, moverFlechas;
        float velocidadVertical;
        float giroReferencia, ultimoGiroCamara;
        bool referenciaInicializada, referenciaAnclada;
        Vector2 entradaAnclada;

        public Transform Camara
        {
            set
            {
                camara = value;
                camaraCompuesta = camara ? camara.GetComponent<CamaraCompuesta>() : null;
            }
        }

        public bool Bloqueado { get; set; }
        public Vector2 EntradaActual { get; private set; }
        public Vector3 UltimaDireccion { get; private set; }

        void Awake()
        {
            controlador = GetComponent<CharacterController>();
            if (camara) camaraCompuesta = camara.GetComponent<CamaraCompuesta>();
            ReconstruirAcciones();

            // Las flechas mueven a la figura al pasear, pero al encuadrar un signo se reservan para el punto de tinta.
            moverFlechas = new InputAction("MoverFlechas", InputActionType.Value, expectedControlType: "Vector2");
            moverFlechas.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiarControles += ReconstruirAcciones;
            ReconstruirAcciones();
            mover?.Enable();
            moverFlechas?.Enable();
        }

        void OnDisable()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            mover?.Disable();
            moverFlechas?.Disable();
        }

        void OnDestroy()
        {
            OpcionesDelJuego.AlCambiarControles -= ReconstruirAcciones;
            mover?.Dispose();
            moverFlechas?.Dispose();
        }

        void ReconstruirAcciones()
        {
            bool estabaActiva = mover != null && mover.enabled;
            mover?.Disable();
            mover?.Dispose();

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            string arriba = mapa.ObtenerRuta(AccionControl.MoverArriba, DispositivoControl.Teclado);
            string abajo = mapa.ObtenerRuta(AccionControl.MoverAbajo, DispositivoControl.Teclado);
            string izq = mapa.ObtenerRuta(AccionControl.MoverIzquierda, DispositivoControl.Teclado);
            string der = mapa.ObtenerRuta(AccionControl.MoverDerecha, DispositivoControl.Teclado);

            mover = new InputAction("Mover", InputActionType.Value, expectedControlType: "Vector2");
            mover.AddCompositeBinding("2DVector")
                .With("Up", string.IsNullOrEmpty(arriba) ? "<Keyboard>/w" : arriba)
                .With("Down", string.IsNullOrEmpty(abajo) ? "<Keyboard>/s" : abajo)
                .With("Left", string.IsNullOrEmpty(izq) ? "<Keyboard>/a" : izq)
                .With("Right", string.IsNullOrEmpty(der) ? "<Keyboard>/d" : der);
            mover.AddBinding("<Gamepad>/leftStick");
            if (estabaActiva || isActiveAndEnabled) mover.Enable();
        }

        void Update()
        {
            Vector2 entrada = mover.ReadValue<Vector2>();
            if (!Bloqueado && entrada.sqrMagnitude < 0.01f)
                entrada = moverFlechas.ReadValue<Vector2>();
            Avanzar(entrada, Time.deltaTime);
        }

        /// <summary>Ancla el giro anterior al producirse un corte de encuadre mientras la figura camina.</summary>
        public void NotificarCorte(float giroAnterior)
        {
            if (EntradaActual.sqrMagnitude <= 0.04f) return;
            if (!referenciaAnclada)
            {
                giroReferencia = giroAnterior;
                referenciaAnclada = true;
                entradaAnclada = EntradaActual.normalized;
            }
        }

        /// <summary>Aplica un paso de movimiento. Público para poder probarlo sin dispositivo de entrada.</summary>
        public void Avanzar(Vector2 entrada, float dt)
        {
            bool yaCaminaba = EntradaActual.sqrMagnitude > 0.04f;
            EntradaActual = entrada;
            if (Bloqueado)
            {
                UltimaDireccion = Vector3.zero;
                return;
            }

            float giroActual = ObtenerGiroCamara();
            if (!referenciaInicializada)
            {
                giroReferencia = ultimoGiroCamara = giroActual;
                referenciaInicializada = true;
            }
            else if (yaCaminaba && Mathf.Abs(Mathf.DeltaAngle(ultimoGiroCamara, giroActual)) > umbralCorte && entrada.sqrMagnitude > 0.04f)
            {
                if (!referenciaAnclada)
                {
                    giroReferencia = ultimoGiroCamara;
                    referenciaAnclada = true;
                    entradaAnclada = entrada.normalized;
                }
            }
            ultimoGiroCamara = giroActual;

            if (entrada.sqrMagnitude <= 0.04f)
            {
                referenciaAnclada = false;
                giroReferencia = giroActual;
            }
            else if (referenciaAnclada)
            {
                if (Vector2.Angle(entrada.normalized, entradaAnclada) > anguloSoltarReferencia)
                {
                    referenciaAnclada = false;
                    giroReferencia = giroActual;
                }
            }
            else
            {
                giroReferencia = giroActual;
            }

            Vector3 direccion = DireccionEnMundo(entrada, giroReferencia);
            UltimaDireccion = direccion;
            if (direccion.sqrMagnitude > 0.0001f)
            {
                Quaternion destino = Quaternion.LookRotation(direccion);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, destino, giroPorSegundo * dt);
            }

            velocidadVertical = controlador.isGrounded && velocidadVertical < 0f ? -2f : velocidadVertical + gravedad * dt;
            controlador.Move((direccion * velocidad + Vector3.up * velocidadVertical) * dt);
        }

        float ObtenerGiroCamara()
        {
            if (!camaraCompuesta && camara) camaraCompuesta = camara.GetComponent<CamaraCompuesta>();
            if (camaraCompuesta) return camaraCompuesta.GiroBaseMovimiento;
            return camara ? camara.eulerAngles.y : 0f;
        }

        public static Vector3 DireccionEnMundo(Vector2 entrada, float giroCamara)
        {
            entrada = Vector2.ClampMagnitude(entrada, 1f);
            return Quaternion.Euler(0f, giroCamara, 0f) * new Vector3(entrada.x, 0f, entrada.y);
        }
    }
}
