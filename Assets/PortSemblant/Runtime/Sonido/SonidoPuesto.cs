using System;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Coordina en un puesto el simulacro, el trazo de tinta y agua y la entrada del sonido vivo
    /// enganchándose al estado público de ZonaDeColor a lo largo de la mancha (9 s) y el secado (5 s).
    /// </summary>
    public sealed class SonidoPuesto : MonoBehaviour
    {
        [Serializable]
        public struct EnlaceZona
        {
            public ZonaDeColor Zona;
            public SonidoVivoPuesto Vivo;
        }

        [SerializeField] SonidoSimulacro simulacro;
        [SerializeField] AudioSource fuenteTrazo;
        [SerializeField] AudioClip clipRuptura;
        [SerializeField] AudioClip clipTrazo;
        [SerializeField] EnlaceZona[] enlaces = Array.Empty<EnlaceZona>();
        [SerializeField, Range(0f, 1f)] float volumenRuptura = 0.52f;
        [SerializeField, Range(0f, 1f)] float volumenTrazo = 0.54f;

        ZonaDeColor zonaActual;

        public SonidoSimulacro Simulacro => simulacro;
        public EnlaceZona[] Enlaces => enlaces;

        public void Preparar(
            SonidoSimulacro sim,
            AudioSource trazoFuente,
            AudioClip ruptura,
            AudioClip trazo,
            params EnlaceZona[] pares)
        {
            simulacro = sim;
            fuenteTrazo = trazoFuente;
            clipRuptura = ruptura;
            clipTrazo = trazo;
            enlaces = pares ?? Array.Empty<EnlaceZona>();
            ConfigurarFuenteTrazo();
            Suscribir(true);
            Sincronizar();
        }

        void Awake() => ConfigurarFuenteTrazo();

        void OnEnable()
        {
            ConfigurarFuenteTrazo();
            Suscribir(true);
            Sincronizar();
        }

        void OnDisable() => Suscribir(false);

        void Update() => Sincronizar();

        /// <summary>Refleja de inmediato el estado público de las zonas enlazadas. Público para pruebas.</summary>
        public void Sincronizar()
        {
            ZonaDeColor activa = BuscarZonaActiva();
            if (activa != zonaActual)
            {
                zonaActual = activa;
                if (zonaActual) IniciarRuptura(zonaActual);
                else VolverASimulacro();
            }

            if (!zonaActual)
            {
                ApagarVivos(null);
                return;
            }

            float t = zonaActual.Tiempo;
            float dur = Mathf.Max(0.1f, zonaActual.Duracion);
            float sec = Mathf.Max(0.1f, zonaActual.Secado);

            if (simulacro) simulacro.AplicarRuptura(t, dur, sec);
            ActualizarTrazo(t, dur);

            float presencia = CalcularPresenciaViva(t, dur, sec);
            for (int i = 0; i < enlaces.Length; i++)
            {
                if (!enlaces[i].Vivo) continue;
                enlaces[i].Vivo.Presencia = enlaces[i].Zona == zonaActual ? presencia : 0f;
            }
        }

        void AlComenzarZona(ZonaDeColor z)
        {
            if (zonaActual == z) return;
            zonaActual = z;
            IniciarRuptura(z);
            Sincronizar();
        }

        void AlRetirarZona(ZonaDeColor z)
        {
            if (zonaActual != z) return;
            Sincronizar();
        }

        void IniciarRuptura(ZonaDeColor z)
        {
            if (fuenteTrazo && Application.isPlaying && isActiveAndEnabled)
            {
                if (clipRuptura && z.Tiempo < 0.5f)
                {
                    MemoriaSonido.AsegurarCargado(clipRuptura);
                    fuenteTrazo.PlayOneShot(clipRuptura, volumenRuptura * MezcladorDeVolumen.Voces);
                }

                if (clipTrazo && z.Tiempo < z.Duracion)
                {
                    MemoriaSonido.AsegurarCargado(clipTrazo);
                    fuenteTrazo.clip = clipTrazo;
                    fuenteTrazo.time = Mathf.Clamp(z.Tiempo, 0f, Mathf.Max(0f, clipTrazo.length - 0.02f));
                    fuenteTrazo.volume = volumenTrazo * MezcladorDeVolumen.Voces;
                    fuenteTrazo.Play();
                }
            }
        }

        void VolverASimulacro()
        {
            if (fuenteTrazo && fuenteTrazo.isPlaying) fuenteTrazo.Stop();
            ApagarVivos(null);
            if (simulacro) simulacro.Restaurar();
        }

        void ActualizarTrazo(float t, float dur)
        {
            if (!fuenteTrazo) return;
            float fin = dur + 0.6f;
            if (t >= fin)
            {
                fuenteTrazo.volume = 0f;
                if (fuenteTrazo.isPlaying) fuenteTrazo.Stop();
                return;
            }
            float salida = t > dur - 0.8f ? 1f - Mathf.SmoothStep(0f, 1f, (t - (dur - 0.8f)) / 1.4f) : 1f;
            fuenteTrazo.volume = volumenTrazo * salida * MezcladorDeVolumen.Voces;
        }

        void ApagarVivos(ZonaDeColor excepto)
        {
            for (int i = 0; i < enlaces.Length; i++)
                if (enlaces[i].Vivo && enlaces[i].Zona != excepto)
                    enlaces[i].Vivo.Presencia = 0f;
        }

        ZonaDeColor BuscarZonaActiva()
        {
            for (int i = 0; i < enlaces.Length; i++)
                if (enlaces[i].Zona && enlaces[i].Zona.Activa)
                    return enlaces[i].Zona;
            return null;
        }

        void Suscribir(bool activar)
        {
            if (enlaces == null) return;
            for (int i = 0; i < enlaces.Length; i++)
            {
                ZonaDeColor z = enlaces[i].Zona;
                if (!z) continue;
                z.AlComenzar -= AlComenzarZona;
                z.AlRetirar -= AlRetirarZona;
                if (activar)
                {
                    z.AlComenzar += AlComenzarZona;
                    z.AlRetirar += AlRetirarZona;
                }
            }
        }

        void ConfigurarFuenteTrazo()
        {
            if (!fuenteTrazo) return;
            fuenteTrazo.playOnAwake = false;
            fuenteTrazo.loop = false;
            fuenteTrazo.dopplerLevel = 0f;
            fuenteTrazo.spatialBlend = 0.85f;
            fuenteTrazo.minDistance = 2.2f;
            fuenteTrazo.maxDistance = 14f;
        }

        public static float CalcularPresenciaViva(float t, float duracionMancha, float secado)
        {
            const float inicio = 1.5f;
            if (t <= inicio) return 0f;
            if (t < duracionMancha)
                return 0.72f * Mathf.SmoothStep(0f, 1f, (t - inicio) / Mathf.Max(0.1f, duracionMancha - inicio));
            if (t < duracionMancha + secado)
                return Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 1f, (t - duracionMancha) / Mathf.Max(0.1f, secado)));
            return 1f;
        }
    }
}
