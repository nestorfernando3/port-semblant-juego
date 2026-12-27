using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Controla en tiempo real a un habitante del Mundo 5 (Barrio Viejo): alterna entre la pose de
    /// Fachada y su gesto propio al recibir el estado de <see cref="HabitanteEnEscena"/> o el color de
    /// <see cref="SensorDeColor"/>, arranca el cambio desde las manos hacia el cuerpo entero, responde
    /// a la atención de Dudar (<c>MirandoExtremoAbierto</c>) y mira a la figura con cabeza y torso.
    /// </summary>
    [DefaultExecutionOrder(5)]
    public sealed class ComportamientoMundo5 : MonoBehaviour, IComportamientoHabitante
    {
        [SerializeField] RolMundo5 rol;
        [SerializeField] float semilla = 1f;
        [SerializeField] float duracionDespertar = 2.2f;
        [SerializeField] float duracionRetorno = 1.2f;
        [SerializeField] float radioMirada = 4.8f;
        [SerializeField] float tiempoAtencion = 3.6f;

        EsqueletoPersonaje esqueleto;
        HabitanteEnEscena habitantePadre;
        Transform objetivoMirada;
        bool estadoForzado;
        bool forzadoPropio;
        float avancePropio;
        float tiempoInterno;

        float pesoMirada;
        float pesoDudar;
        float tiempoMirando;
        bool yaMiroCerca;
        Vector3 ultimaPosFigura;
        Vector3 miradaPechoActual, miradaCabezaActual;
        PoseArticulada ultimaPose;

        public RolMundo5 Rol => rol;
        public string IdPersona => DatosRolMundo5.IdPersona(rol);
        public bool TieneEsqueleto => Esqueleto.CantidadHuesos > 0;
        public float Libertad => avancePropio;
        public float LibertadManos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(avancePropio / 0.36f));
        public float LibertadBrazos => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.22f) / 0.46f));
        public float LibertadCuerpo => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((avancePropio - 0.44f) / 0.56f));
        public bool EnColor { get; private set; }
        public float PesoMirada => pesoMirada;
        public PoseArticulada UltimaPose => ultimaPose;
        public EsqueletoPersonaje Esqueleto => esqueleto ??= new EsqueletoPersonaje(transform);
        public Transform ApoyoMascara => Esqueleto.ObtenerTransform("ApoyoMascara");

        public void Configurar(RolMundo5 nuevoRol, float nuevaSemilla)
        {
            rol = nuevoRol;
            semilla = nuevaSemilla;
            avancePropio = DatosRolMundo5.IniciaEnPropio(rol) ? 1f : 0f;
        }

        public void FijarEstadoDesdeHabitante(bool propio, bool inmediato = false) =>
            ForzarEstado(propio || DatosRolMundo5.IniciaEnPropio(rol), inmediato);

        public void ForzarEstado(bool propio, bool inmediato = true)
        {
            estadoForzado = true;
            forzadoPropio = propio;
            EnColor = propio;
            if (inmediato)
            {
                avancePropio = propio ? 1f : 0f;
                EvaluarYAplicar();
            }
        }

        public void UsarSensorColor() => estadoForzado = false;

        public void FijarObjetivoMirada(Transform objetivo) => objetivoMirada = objetivo;

        void Awake()
        {
            OrigenEstable.Fijar(gameObject);
            esqueleto = new EsqueletoPersonaje(transform);
            habitantePadre = GetComponentInParent<HabitanteEnEscena>();
            if (!estadoForzado)
                avancePropio = DatosRolMundo5.IniciaEnPropio(rol) ? 1f : 0f;
        }

        void OnEnable() => EvaluarYAplicar();

        void LateUpdate() => Avanzar(Mathf.Min(Time.deltaTime, 0.1f));

        public void Avanzar(float dt)
        {
            tiempoInterno += dt;
            ActualizarEstado(dt);
            ActualizarMirada(dt);
            EvaluarYAplicar();
        }

        void ActualizarEstado(float dt)
        {
            bool objetivoPropio;
            if (estadoForzado)
            {
                objetivoPropio = forzadoPropio;
                EnColor = forzadoPropio;
            }
            else if (DatosRolMundo5.IniciaEnPropio(rol))
            {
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

            bool mirandoExtremo = !objetivoPropio && habitantePadre && habitantePadre.MirandoExtremoAbierto;
            pesoDudar = Mathf.MoveTowards(pesoDudar, mirandoExtremo ? 1f : 0f, 3.5f * dt);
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

                        float yawClamped = Mathf.Clamp(yaw, -66f, 66f);
                        float pitchClamped = Mathf.Clamp(pitch, -22f, 22f);
                        objPecho = new Vector3(pitchClamped * 0.20f, yawClamped * 0.36f, 0f);
                        objCabeza = new Vector3(pitchClamped * 0.80f, yawClamped * 0.64f, 0f);
                    }
                }
                else if (dist > radioMirada + 0.65f)
                {
                    yaMiroCerca = false;
                    tiempoMirando = 0f;
                }
            }

            float factorEstado = DatosRolMundo5.IniciaEnPropio(rol) ? 1f : Mathf.Lerp(0.18f, 1f, LibertadCuerpo);
            float destinoPeso = debeMirar ? factorEstado : 0f;
            float mezcla = 1f - Mathf.Exp(-(debeMirar ? 4.8f : 2.6f) * Mathf.Max(dt, 0.0001f));
            pesoMirada = Mathf.Lerp(pesoMirada, destinoPeso, mezcla);
            miradaPechoActual = Vector3.Lerp(miradaPechoActual, objPecho * pesoMirada, mezcla);
            miradaCabezaActual = Vector3.Lerp(miradaCabezaActual, objCabeza * pesoMirada, mezcla);
        }

        void EvaluarYAplicar()
        {
            esqueleto ??= new EsqueletoPersonaje(transform);
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            PoseArticulada cooptada = PoseCartelMundo5.Evaluar(tiempoInterno, reducir);
            PoseArticulada propia = GestosMundo5.Evaluar(rol, tiempoInterno, semilla, reducir);
            ultimaPose = PoseArticulada.MezclarPorCadena(cooptada, propia, LibertadManos, LibertadBrazos, LibertadCuerpo);

            // Atención leve hacia el extremo abierto mientras el jugador duda (verbo Dudar).
            Vector3 dudaPecho = new Vector3(5f, 0f, 0f) * pesoDudar;
            Vector3 dudaCabeza = new Vector3(8f, 0f, 0f) * pesoDudar;

            (float gravD, float gravI) = DatosRolMundo5.GravedadObjetos(rol);
            esqueleto.Aplicar(ultimaPose, miradaPechoActual + dudaPecho, miradaCabezaActual + dudaCabeza, gravD, gravI);
        }
    }
}
