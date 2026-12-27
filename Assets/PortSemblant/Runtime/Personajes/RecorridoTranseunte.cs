using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Recorrido pausado para las dos personas de paso en el mercado: caminan por el pasillo,
    /// se detienen a mirar puestos y ceden paso si la figura se acerca de frente.
    /// </summary>
    [RequireComponent(typeof(ComportamientoPersonaje))]
    public sealed class RecorridoTranseunte : MonoBehaviour
    {
        [SerializeField] Vector3[] puntos = System.Array.Empty<Vector3>();
        [SerializeField] float velocidad = 1.15f;
        [SerializeField] float giroPorSegundo = 150f;
        [SerializeField] float pausaBase = 2.6f;

        ComportamientoPersonaje comportamiento;
        int indice;
        float pausaRestante;
        float reloj;

        public void Configurar(Vector3[] ruta, float vel, float pausa)
        {
            puntos = ruta;
            velocidad = vel;
            pausaBase = pausa;
            indice = 0;
            pausaRestante = 0f;
        }

        void Awake()
        {
            comportamiento = GetComponent<ComportamientoPersonaje>();
            OrigenEstable.Fijar(gameObject);
        }

        void Update()
        {
            if (puntos == null || puntos.Length < 2)
            {
                comportamiento.IntensidadPaso = 0f;
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            reloj += dt;

            if (pausaRestante > 0f)
            {
                pausaRestante -= dt;
                comportamiento.IntensidadPaso = Mathf.MoveTowards(comportamiento.IntensidadPaso, 0f, dt * 3f);
                return;
            }

            Vector3 meta = puntos[indice];
            Vector3 plano = new(meta.x - transform.position.x, 0f, meta.z - transform.position.z);
            float dist = plano.magnitude;
            if (dist < 0.25f)
            {
                indice = (indice + 1) % puntos.Length;
                // Pausas irregulares para que el mercado nunca parezca un reloj mecánico.
                pausaRestante = pausaBase * (0.65f + Mathf.PerlinNoise(reloj * 0.3f, indice * 1.9f) * 0.9f);
                return;
            }

            Vector3 dir = plano / dist;
            Quaternion destino = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, destino, giroPorSegundo * dt);
            transform.position += dir * (velocidad * dt);
            comportamiento.IntensidadPaso = Mathf.MoveTowards(comportamiento.IntensidadPaso, 1f, dt * 3.5f);
        }
    }
}
