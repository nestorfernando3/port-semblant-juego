using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Controla los dos estados (cooptada y propia), el paso desde las manos al cambiar de estado,
    /// el gesto propio sin repetición exacta y la mirada hacia la figura con cabeza y torso.
    /// Cuando habita bajo <see cref="HabitanteEnEscena"/>, este dirige su estado como único responsable.
    /// </summary>
    [DefaultExecutionOrder(5)]
    public sealed class ComportamientoPersonaje : MonoBehaviour, IComportamientoHabitante
    {
        [SerializeField] RolPersonaje rol;
        [SerializeField] float semilla = 1f;
        [SerializeField] float duracionDespertar = 2.2f;
        [SerializeField] float duracionRetorno = 1.2f;
        [SerializeField] float radioMirada = 4.6f;
        [SerializeField] float tiempoAtencion = 3.6f;

        EsqueletoPersonaje esqueleto;
        Transform objetivoMirada;
        bool estadoForzado;
        bool forzadoPropio;
        float avancePropio;
        float tiempoInterno;
        float intensidadPaso;

        // Estado de mirada hacia la figura: mira al acercarse, mantiene atención y vuelve a lo suyo.
        float pesoMirada;
        float tiempoMirando;
        bool yaMiroCerca;
        Vector3 ultimaPosFigura;
        Vector3 miradaPechoActual, miradaCabezaActual;

        PoseArticulada ultimaPose;

        public RolPersonaje Rol => rol;
        public bool TieneEsqueleto => Esqueleto.CantidadHuesos > 0;
        public float Libertad => avancePropio;
        public float LibertadManos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(avancePropio / 0.36f));
        public float LibertadBrazos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.22f) / 0.46f));
        public float LibertadCuerpo => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.44f) / 0.56f));
        public bool EnColor { get; private set; }
        public float PesoMirada => pesoMirada;
        public PoseArticulada UltimaPose => ultimaPose;
        public EsqueletoPersonaje Esqueleto => esqueleto ??= new EsqueletoPersonaje(transform);
        public float IntensidadPaso { get => intensidadPaso; set => intensidadPaso = Mathf.Clamp01(value); }

        public void Configurar(RolPersonaje nuevoRol, float nuevaSemilla)
        {
            rol = nuevoRol;
            semilla = nuevaSemilla;
            if (!estadoForzado)
                avancePropio = DatosRolPersonaje.EsVendedor(rol) ? 0f : 1f;
        }

        /// <summary>Fija el estado dirigido por HabitanteEnEscena (pose de cartel o gesto propio).</summary>
        public void FijarEstadoDesdeHabitante(bool propio, bool inmediato = false) =>
            ForzarEstado(propio, inmediato);

        /// <summary>Fija manualmente el estado (cooptada o propia) para juego, láminas, depuración y pruebas.</summary>
        public void ForzarEstado(bool propio, bool inmediato = true)
        {
            estadoForzado = true;
            forzadoPropio = propio;
            EnColor = propio;
            if (inmediato)
            {
                avancePropio = propio ? 1f : 0f;
                EvaluarYAplicar(0f);
            }
        }

        /// <summary>Devuelve el control al sensor de ZonaDeColor (escenas sin HabitanteEnEscena, como Elenco).</summary>
        public void UsarSensorColor() => estadoForzado = false;

        /// <summary>Asigna un objetivo de mirada explícito (si no se fija, busca FiguraEterea en la escena).</summary>
        public void FijarObjetivoMirada(Transform objetivo) => objetivoMirada = objetivo;

        void Awake()
        {
            OrigenEstable.Fijar(gameObject);
            esqueleto = new EsqueletoPersonaje(transform);
            if (!estadoForzado)
                avancePropio = DatosRolPersonaje.EsVendedor(rol) ? 0f : 1f;
        }

        void OnEnable() => EvaluarYAplicar(0f);

        void LateUpdate() => Avanzar(Mathf.Min(Time.deltaTime, 0.1f));

        /// <summary>Avanza un paso de tiempo concreto; usable desde pruebas deterministas y capturas.</summary>
        public void Avanzar(float dt)
        {
            if (!OpcionesDelJuego.ReducirMovimiento)
                tiempoInterno += dt;
            ActualizarEstadoColor(dt);
            ActualizarMirada(dt);
            EvaluarYAplicar(dt);
        }

        void ActualizarEstadoColor(float dt)
        {
            bool objetivoPropio;
            if (estadoForzado)
            {
                objetivoPropio = forzadoPropio;
                EnColor = forzadoPropio;
            }
            else if (!DatosRolPersonaje.EsVendedor(rol))
            {
                // Las dos personas de paso caminan en su propio gesto; también detectan el color al cruzarlo.
                EnColor = SensorDeColor.Alcanzado(transform.position + Vector3.up * 0.9f, out _);
                objetivoPropio = true;
            }
            else
            {
                EnColor = SensorDeColor.Alcanzado(transform.position + Vector3.up * 0.9f, out _);
                objetivoPropio = EnColor;
            }

            float tasa = objetivoPropio ? (1f / Mathf.Max(duracionDespertar, 0.01f)) : (1f / Mathf.Max(duracionRetorno, 0.01f));
            avancePropio = Mathf.MoveTowards(avancePropio, objetivoPropio ? 1f : 0f, tasa * dt);
        }

        void ActualizarMirada(float dt)
        {
            if (!objetivoMirada)
            {
                FiguraEterea fig = FindAnyObjectByType<FiguraEterea>();
                if (fig) objetivoMirada = fig.transform;
            }

            Vector3 objPecho = Vector3.zero;
            Vector3 objCabeza = Vector3.zero;
            bool debeMirar = false;

            if (objetivoMirada)
            {
                Vector3 cabezaMundo = transform.position + Vector3.up * 1.55f;
                Vector3 destino = objetivoMirada.position + Vector3.up * 1.65f;
                Vector3 delta = destino - cabezaMundo;
                float dist = delta.magnitude;

                if (dist <= radioMirada && dist > 0.25f)
                {
                    Vector3 local = transform.InverseTransformDirection(delta.normalized);
                    float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                    float pitch = -Mathf.Asin(Mathf.Clamp(local.y, -0.8f, 0.8f)) * Mathf.Rad2Deg;

                    // Si la figura se mueve de forma apreciable cerca, renueva la atención.
                    if (yaMiroCerca && Vector3.Distance(objetivoMirada.position, ultimaPosFigura) > 1.2f)
                    {
                        yaMiroCerca = false;
                        tiempoMirando = 0f;
                    }

                    if (Mathf.Abs(yaw) <= 118f && !yaMiroCerca)
                    {
                        debeMirar = true;
                        tiempoMirando += dt;
                        if (tiempoMirando >= tiempoAtencion)
                        {
                            yaMiroCerca = true;
                            ultimaPosFigura = objetivoMirada.position;
                        }

                        float yawClamped = Mathf.Clamp(yaw, -68f, 68f);
                        float pitchClamped = Mathf.Clamp(pitch, -22f, 22f);
                        objPecho = new Vector3(pitchClamped * 0.18f, yawClamped * 0.36f, 0f);
                        objCabeza = new Vector3(pitchClamped * 0.82f, yawClamped * 0.64f, 0f);
                    }
                }
                else if (dist > radioMirada + 0.65f)
                {
                    yaMiroCerca = false;
                    tiempoMirando = 0f;
                }
            }

            // En pose cooptada la mirada casi no cede; al recuperar el color responde con cabeza y torso.
            float factorEstado = (estadoForzado || DatosRolPersonaje.EsVendedor(rol)) ? Mathf.Lerp(0.18f, 1f, LibertadCuerpo) : 1f;
            float destinoPeso = debeMirar ? factorEstado : 0f;
            float mezcla = 1f - Mathf.Exp(-(debeMirar ? 4.8f : 2.6f) * Mathf.Max(dt, 0.0001f));
            pesoMirada = Mathf.Lerp(pesoMirada, destinoPeso, mezcla);
            miradaPechoActual = Vector3.Lerp(miradaPechoActual, objPecho * pesoMirada, mezcla);
            miradaCabezaActual = Vector3.Lerp(miradaCabezaActual, objCabeza * pesoMirada, mezcla);
        }

        void EvaluarYAplicar(float dt)
        {
            esqueleto ??= new EsqueletoPersonaje(transform);
            PoseArticulada cooptada = PoseCooptada.Evaluar(tiempoInterno);
            PoseArticulada propia = GestosPropios.Evaluar(rol, tiempoInterno, semilla, intensidadPaso);

            // El paso arranca desde las manos (LibertadManos), sigue a brazos (LibertadBrazos) y cierra en cuerpo.
            ultimaPose = PoseArticulada.MezclarPorCadena(cooptada, propia, LibertadManos, LibertadBrazos, LibertadCuerpo);

            // Gravedad en objetos colgantes o sostenidos a plomo: pescados, balde, tenazas con hielo, paraguas y bolsa.
            float gravD = rol switch
            {
                RolPersonaje.SecaPescado => 0.90f,
                RolPersonaje.TraeVivo => 0.92f,
                RolPersonaje.VendeHielo => 0.92f,
                RolPersonaje.TranseunteParaguas => 0.97f,
                _ => 0f,
            };
            float gravI = rol == RolPersonaje.TranseunteParaguas ? 0.92f : 0f;

            esqueleto.Aplicar(ultimaPose, miradaPechoActual, miradaCabezaActual, gravD, gravI);
        }
    }
}
