using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Melodía impecable y en bucle exacto de un signo cooptado.
    /// Al rehacerse el signo se quiebra y se apaga por completo antes de concluir la zona.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SonidoSimulacro : MonoBehaviour
    {
        [SerializeField] AudioClip[] candidatas = new AudioClip[3];
        [SerializeField] CandidataSimulacro candidata = CandidataSimulacro.Altavoz;
        [SerializeField] SeleccionSimulacro seleccion;
        [SerializeField, Range(0f, 1f)] float volumenBase = 0.34f;
        [SerializeField] float distanciaMinima = 1.6f;
        [SerializeField] float distanciaMaxima = 9.5f;
        [SerializeField] bool espacial = true;

        // Micro-cortes fijos durante el quiebre para simular el cartel desprendiéndose.
        static readonly (float a, float b)[] Cortes =
        {
            (0.65f, 0.85f),
            (1.75f, 2.08f),
            (3.10f, 3.65f),
            (4.55f, 5.20f),
            (5.85f, 6.50f),
        };

        AudioSource fuente;
        AudioClip clipRetenido;
        bool apagado;
        float volumenActual;
        float alturaActual = 1f;

        public SeleccionSimulacro Seleccion => seleccion;

        public CandidataSimulacro Candidata
        {
            get => seleccion ? seleccion.Candidata : candidata;
            set
            {
                candidata = value;
                if (seleccion) seleccion.Candidata = value;
                else AplicarClip();
            }
        }

        public AudioClip ClipActual => ClipPara(Candidata);
        public float VolumenActual => volumenActual;
        public float VolumenEfectivo => fuente ? fuente.volume : 0f;
        public float DistanciaMaxima => distanciaMaxima;
        public float IntensidadSinEscala => volumenBase > 0.001f ? Mathf.Clamp01(volumenActual / volumenBase) : 0f;
        public float AlturaActual => alturaActual;
        public bool EstaSonando => !apagado && volumenActual > 0.0001f && fuente && fuente.clip && (!Application.isPlaying || fuente.isPlaying);

        public void Preparar(AudioClip[] clips, CandidataSimulacro inicial, float volumen = 0.34f, float dMax = 9.5f, bool es3d = true)
        {
            candidatas = clips;
            candidata = inicial;
            volumenBase = Mathf.Clamp01(volumen);
            distanciaMaxima = Mathf.Max(2f, dMax);
            espacial = es3d;
            ConfigurarFuente();
            AplicarClip();
            if (!apagado) Restaurar();
        }

        public void AsignarSeleccion(SeleccionSimulacro nuevaSeleccion)
        {
            if (seleccion) seleccion.AlCambiar -= AlCambiarSeleccion;
            seleccion = nuevaSeleccion;
            if (seleccion && isActiveAndEnabled) seleccion.AlCambiar += AlCambiarSeleccion;
            ConfigurarFuente();
            AplicarClip();
        }

        void Awake()
        {
            ConfigurarFuente();
            AplicarClip();
            if (!apagado) Restaurar();
        }

        void OnEnable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes += ActualizarVolumenFuente;
            if (seleccion) seleccion.AlCambiar += AlCambiarSeleccion;
            ConfigurarFuente();
            AplicarClip();
            DescargarInactivas();
            if (!apagado) Restaurar();
        }

        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= ActualizarVolumenFuente;
            if (seleccion) seleccion.AlCambiar -= AlCambiarSeleccion;
            if (fuente)
            {
                fuente.Stop();
                if (Application.isPlaying) fuente.clip = null;
            }
            LiberarClipRetenido();
            MemoriaSonido.DescargarTodosSiSinUso(candidatas);
        }

        void AlCambiarSeleccion(CandidataSimulacro _) => AplicarClip();

        void ActualizarVolumenFuente()
        {
            if (fuente) fuente.volume = apagado ? 0f : volumenActual * MezcladorDeVolumen.Simulacro;
        }

        /// <summary>Vuelve al bucle exacto e intacto del signo cooptado.</summary>
        public void Restaurar()
        {
            ConfigurarFuente();
            AplicarClip();
            apagado = false;
            alturaActual = 1f;
            volumenActual = volumenBase;
            fuente.pitch = 1f;
            fuente.volume = volumenBase * MezcladorDeVolumen.Simulacro;
            if (fuente.clip && !fuente.isPlaying && isActiveAndEnabled && Application.isPlaying)
            {
                MemoriaSonido.AsegurarCargado(fuente.clip);
                fuente.Play();
            }
        }

        /// <summary>Quiebra el bucle a lo largo del avance de la mancha hasta detenerlo por completo.</summary>
        public void AplicarRuptura(float tiempo, float duracionMancha, float secado)
        {
            ConfigurarFuente();
            float limite = Mathf.Max(0.1f, duracionMancha * 0.78f);
            if (tiempo >= limite || tiempo >= duracionMancha + secado)
            {
                Detener();
                return;
            }

            AplicarClip();
            apagado = false;
            float u = Mathf.Clamp01(tiempo / limite);
            float caida = Mathf.Pow(1f - u, 1.5f);
            float hueco = 1f;
            for (int i = 0; i < Cortes.Length; i++)
            {
                if (tiempo >= Cortes[i].a && tiempo <= Cortes[i].b) { hueco = 0.08f; break; }
            }

            alturaActual = 1f - 0.16f * Mathf.Pow(u, 1.3f);
            volumenActual = volumenBase * caida * hueco;
            fuente.pitch = alturaActual;
            fuente.volume = volumenActual * MezcladorDeVolumen.Simulacro;
            if (fuente.clip && !fuente.isPlaying && isActiveAndEnabled && Application.isPlaying)
            {
                MemoriaSonido.AsegurarCargado(fuente.clip);
                fuente.Play();
            }
        }

        public void Detener()
        {
            ConfigurarFuente();
            apagado = true;
            volumenActual = 0f;
            alturaActual = 1f;
            fuente.volume = 0f;
            fuente.pitch = 1f;
            if (fuente.isPlaying) fuente.Stop();
        }

        AudioClip ClipPara(CandidataSimulacro cual)
        {
            int idx = (int)cual;
            if (candidatas == null || candidatas.Length == 0) return null;
            if (idx >= 0 && idx < candidatas.Length && candidatas[idx]) return candidatas[idx];
            for (int i = 0; i < candidatas.Length; i++)
                if (candidatas[i]) return candidatas[i];
            return null;
        }

        void AplicarClip()
        {
            if (!fuente) return;
            AudioClip nuevo = ClipPara(Candidata);
            if (fuente.clip == nuevo && clipRetenido == nuevo) return;

            bool sonaba = fuente.isPlaying;
            if (sonaba) fuente.Stop();
            fuente.clip = nuevo;

            if (Application.isPlaying)
            {
                if (clipRetenido != nuevo)
                {
                    AudioClip anterior = clipRetenido;
                    clipRetenido = nuevo;
                    if (nuevo) MemoriaSonido.Retener(nuevo);
                    if (anterior) MemoriaSonido.Liberar(anterior);
                }
                DescargarInactivas();
            }

            if (sonaba && nuevo && !apagado && isActiveAndEnabled && Application.isPlaying)
            {
                MemoriaSonido.AsegurarCargado(nuevo);
                fuente.Play();
            }
        }

        void LiberarClipRetenido()
        {
            if (!clipRetenido) return;
            AudioClip anterior = clipRetenido;
            clipRetenido = null;
            MemoriaSonido.Liberar(anterior);
        }

        void DescargarInactivas()
        {
            if (!Application.isPlaying || candidatas == null) return;
            for (int i = 0; i < candidatas.Length; i++)
                if (candidatas[i] && candidatas[i] != clipRetenido)
                    MemoriaSonido.DescargarSiSinUso(candidatas[i]);
        }

        void ConfigurarFuente()
        {
            if (!fuente) fuente = GetComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = true;
            fuente.dopplerLevel = 0f;
            fuente.spatialBlend = espacial ? 1f : 0f;
            if (espacial)
            {
                fuente.minDistance = distanciaMinima;
                fuente.maxDistance = distanciaMaxima;
                fuente.rolloffMode = AudioRolloffMode.Custom;
                // Llega a cero exacto en distanciaMaxima para dejar el resto de la ciudad en silencio.
                fuente.SetCustomCurve(AudioSourceCurveType.CustomRolloff, CurvaAtenuacion());
            }
        }

        static AnimationCurve CurvaAtenuacion() => new(
            new Keyframe(0f, 1f, 0f, 0f),
            new Keyframe(0.18f, 1f, 0f, -1.4f),
            new Keyframe(0.65f, 0.25f, -0.9f, -0.6f),
            new Keyframe(1f, 0f, -0.4f, 0f));
    }
}
