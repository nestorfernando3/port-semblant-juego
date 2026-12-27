using PortSemblant.Marco;
using PortSemblant.Personajes;
using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Habitante con dos estados: la pose rígida del cartel mientras el signo sigue cooptado
    /// y un gesto propio cuando el signo se rehace. Es el único responsable del estado;
    /// cuando tiene un cuerpo articulado (<see cref="IComportamientoHabitante"/>), delega la animación
    /// al esqueleto y evita balancear la raíz.
    /// </summary>
    public sealed class HabitanteEnEscena : MonoBehaviour
    {
        [SerializeField] string idPersona;
        [SerializeField] Vector3 posicionPose;
        [SerializeField] float giroPose;
        [SerializeField] Vector3 posicionPropia;
        [SerializeField] float giroPropio;

        IComportamientoHabitante comportamiento;
        bool comportamientoBuscado;
        bool tieneEsqueleto;

        bool rehecho;
        float fase;
        Vector3? miradaTemporalMundo;
        bool adelantarHaciaMirada;

        public string IdPersona => idPersona;
        public bool EnGestoPropio => rehecho;
        public bool MirandoExtremoAbierto => miradaTemporalMundo.HasValue;

        public bool TieneEsqueleto
        {
            get
            {
                AsegurarComportamiento();
                return tieneEsqueleto;
            }
        }

        public IComportamientoHabitante Comportamiento
        {
            get
            {
                AsegurarComportamiento();
                return comportamiento;
            }
        }

        void Awake()
        {
            OrigenEstable.Fijar(gameObject);
            AsegurarComportamiento();
            comportamiento?.FijarEstadoDesdeHabitante(rehecho, inmediato: true);
        }

        void AsegurarComportamiento()
        {
            if (comportamientoBuscado)
            {
                if (comportamiento is UnityEngine.Object obj && !obj)
                    comportamiento = null;
                else
                    return;
            }
            comportamientoBuscado = true;
            comportamiento = GetComponentInChildren<IComportamientoHabitante>(true);
            tieneEsqueleto = comportamiento != null && comportamiento.TieneEsqueleto;
        }

        /// <summary>Vuelve a enlazar el cuerpo articulado tras sustituir un prefab en edición o pruebas.</summary>
        public void RefrescarComportamiento()
        {
            comportamientoBuscado = false;
            AsegurarComportamiento();
        }

        public void Preparar(string id, Vector3 posPose, float rotPose, Vector3 posPropia, float rotPropia)
        {
            idPersona = id;
            posicionPose = posPose;
            giroPose = rotPose;
            posicionPropia = posPropia;
            giroPropio = rotPropia;
            fase = Mathf.Abs(id != null ? id.GetHashCode() : 0) % 17 * 0.37f;
            comportamientoBuscado = false;
            AplicarEstado(false, inmediato: true);
        }

        public void AplicarEstado(bool signoRehecho, bool inmediato = false)
        {
            rehecho = signoRehecho;
            if (rehecho) miradaTemporalMundo = null;
            AsegurarComportamiento();
            comportamiento?.FijarEstadoDesdeHabitante(rehecho, inmediato);
            if (!inmediato) return;
            transform.localPosition = rehecho ? posicionPropia : posicionPose;
            transform.localRotation = Quaternion.Euler(0f, rehecho ? giroPropio : giroPose, 0f);
        }

        /// <summary>
        /// En Dudar, quienes podrían tomar el extremo abierto lo miran desde su lado antes de que el jugador decida.
        /// </summary>
        public void FijarMiradaTemporal(Vector3? objetivoMundo, bool adelantar = false, bool inmediato = false)
        {
            miradaTemporalMundo = objetivoMundo;
            adelantarHaciaMirada = adelantar && objetivoMundo.HasValue;
            if (inmediato && miradaTemporalMundo.HasValue && !rehecho)
                AplicarMiradaInmediata();
        }

        void AplicarMiradaInmediata()
        {
            Vector3 dirMundo = miradaTemporalMundo.Value - transform.position;
            dirMundo.y = 0f;
            if (dirMundo.sqrMagnitude < 0.001f) return;
            Vector3 dirLocal = transform.parent ? transform.parent.InverseTransformDirection(dirMundo.normalized) : dirMundo.normalized;
            float yaw = Mathf.Atan2(dirLocal.x, dirLocal.z) * Mathf.Rad2Deg;
            Vector3 destPos = posicionPose + (adelantarHaciaMirada ? dirLocal * 0.24f : Vector3.zero);
            float inclinacion = tieneEsqueleto ? 0f : (adelantarHaciaMirada ? 6f : 2.5f);
            transform.localPosition = destPos;
            transform.localRotation = Quaternion.Euler(inclinacion, yaw, 0f);
        }

        void Update()
        {
            Vector3 destinoPos = rehecho ? posicionPropia : posicionPose;
            float destinoGiro = rehecho ? giroPropio : giroPose;

            if (rehecho)
            {
                if (tieneEsqueleto)
                {
                    // Un solo balanceo: el esqueleto anima el gesto y la raíz solo traslada al puesto propio.
                    Quaternion rot = Quaternion.Euler(0f, destinoGiro, 0f);
                    transform.localPosition = Vector3.Lerp(transform.localPosition, destinoPos, 1f - Mathf.Exp(-4f * Time.deltaTime));
                    transform.localRotation = Quaternion.Slerp(transform.localRotation, rot, 1f - Mathf.Exp(-4f * Time.deltaTime));
                }
                else
                {
                    // Gesto provisional para cápsulas sin esqueleto (calmado al reducir movimiento).
                    bool reducir = OpcionesDelJuego.ReducirMovimiento;
                    float t = Time.time + fase;
                    if (!reducir) destinoPos.y += Mathf.Sin(t * 1.9f) * 0.03f;
                    float balanceo = reducir ? 0f : Mathf.Sin(t * 1.1f) * 3.5f + Mathf.Cos(t * 0.7f) * 2.0f;
                    Quaternion rot = Quaternion.Euler(reducir ? 0f : Mathf.Sin(t * 1.4f) * 2.5f, destinoGiro + balanceo, 0f);
                    transform.localPosition = Vector3.Lerp(transform.localPosition, destinoPos, 1f - Mathf.Exp(-4f * Time.deltaTime));
                    transform.localRotation = Quaternion.Slerp(transform.localRotation, rot, 1f - Mathf.Exp(-4f * Time.deltaTime));
                }
            }
            else if (miradaTemporalMundo.HasValue)
            {
                Vector3 dirMundo = miradaTemporalMundo.Value - transform.position;
                dirMundo.y = 0f;
                Vector3 dirLocal = dirMundo.sqrMagnitude > 0.001f
                    ? (transform.parent ? transform.parent.InverseTransformDirection(dirMundo.normalized) : dirMundo.normalized)
                    : Vector3.forward;
                float yaw = Mathf.Atan2(dirLocal.x, dirLocal.z) * Mathf.Rad2Deg;
                Vector3 posObjetivo = posicionPose + (adelantarHaciaMirada ? dirLocal * 0.24f : Vector3.zero);
                float inclinacion = tieneEsqueleto ? 0f : (adelantarHaciaMirada ? 6f : 2.5f);
                Quaternion rot = Quaternion.Euler(inclinacion, yaw, 0f);
                transform.localPosition = Vector3.Lerp(transform.localPosition, posObjetivo, 1f - Mathf.Exp(-6f * Time.deltaTime));
                transform.localRotation = Quaternion.Slerp(transform.localRotation, rot, 1f - Mathf.Exp(-7f * Time.deltaTime));
            }
            else
            {
                // Pose de cartel: con esqueleto la raíz no se balancea; sin él repite el vaivén mecánico.
                float inclinacion = 0f;
                if (!tieneEsqueleto && !OpcionesDelJuego.ReducirMovimiento)
                {
                    float ciclo = Mathf.Repeat(Time.time, 2.2f);
                    inclinacion = ciclo < 0.25f ? Mathf.Sin(ciclo / 0.25f * Mathf.PI) * 5f : 0f;
                }
                Quaternion rot = Quaternion.Euler(inclinacion, destinoGiro, 0f);
                transform.localPosition = Vector3.Lerp(transform.localPosition, destinoPos, 1f - Mathf.Exp(-6f * Time.deltaTime));
                transform.localRotation = Quaternion.Slerp(transform.localRotation, rot, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
        }
    }
}
