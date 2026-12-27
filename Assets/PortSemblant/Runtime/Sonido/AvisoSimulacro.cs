using System;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Aviso de vínculo débil: introduce gradualmente la melodía del simulacro
    /// del mundo donde está la figura según un valor de 0 a 1 que fija otro sistema.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AvisoSimulacro : MonoBehaviour
    {
        [Serializable]
        public struct BancoSimulacroMundo
        {
            public int ordenMundo;
            public string nombreEscena;
            public AudioClip[] candidatas;
        }

        [SerializeField] AudioClip[] candidatas = new AudioClip[3];
        [SerializeField] CandidataSimulacro candidata = CandidataSimulacro.Altavoz;
        [SerializeField] SeleccionSimulacro seleccion;
        [SerializeField] BancoSimulacroMundo[] porMundo = Array.Empty<BancoSimulacroMundo>();
        [SerializeField, Range(0f, 1f)] float valor;
        [SerializeField, Range(0f, 1f)] float volumenMaximo = 0.42f;
        [SerializeField] float velocidadEntrada = 1.4f;
        [SerializeField] float velocidadSalida = 2.2f;

        AudioSource fuente;
        AudioClip clipRetenido;
        GestorDeMundo gestorEnlazado;
        float nivelActual;
        int mundoActual = 1;

        public float Valor
        {
            get => valor;
            set => valor = Mathf.Clamp01(value);
        }

        public SeleccionSimulacro Seleccion => seleccion;
        public int MundoActual => mundoActual;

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

        public AudioClip ClipActual => ClipPara(mundoActual, Candidata);
        public float NivelActual => nivelActual;
        public float VolumenActual => fuente ? fuente.volume : 0f;
        public bool EstaSonando => nivelActual > 0.001f && fuente && fuente.clip && (!Application.isPlaying || fuente.isPlaying);

        public void Preparar(AudioClip[] clips, CandidataSimulacro inicial, float maxVolumen = 0.42f)
        {
            candidatas = clips;
            candidata = inicial;
            volumenMaximo = Mathf.Clamp01(maxVolumen);
            ConfigurarFuente();
            AplicarClip();
            AplicarNivel();
        }

        public void PrepararMundos(SeleccionSimulacro sel, BancoSimulacroMundo[] bancos)
        {
            if (seleccion) seleccion.AlCambiar -= AlCambiarSeleccion;
            seleccion = sel;
            porMundo = bancos ?? Array.Empty<BancoSimulacroMundo>();
            if (seleccion && isActiveAndEnabled) seleccion.AlCambiar += AlCambiarSeleccion;
            ConfigurarFuente();
            AplicarClip();
            AplicarNivel();
        }

        public void FijarMundo(int ordenMundo)
        {
            int objetivo = ResolverOrden(ordenMundo);
            if (mundoActual == objetivo && fuente && fuente.clip == ClipPara(objetivo, Candidata))
            {
                DescargarMundosInactivos();
                return;
            }
            mundoActual = objetivo;
            ConfigurarFuente();
            AplicarClip();
            AplicarNivel();
            DescargarMundosInactivos();
        }

        void Awake()
        {
            ConfigurarFuente();
            AplicarClip();
            AplicarNivel();
        }

        void OnEnable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes += AplicarNivel;
            if (seleccion) seleccion.AlCambiar += AlCambiarSeleccion;
            if (Application.isPlaying)
            {
                SceneManager.sceneLoaded += AlCambiarEscenas;
                SceneManager.sceneUnloaded += AlDescargarEscena;
                SincronizarMundoActivo();
            }
            AplicarClip();
            DescargarMundosInactivos();
            AplicarNivel();
        }

        void OnDisable()
        {
            MezcladorDeVolumen.AlCambiarVolumenes -= AplicarNivel;
            if (seleccion) seleccion.AlCambiar -= AlCambiarSeleccion;
            if (gestorEnlazado) gestorEnlazado.AlCambiarDeMundo -= AlCambiarDeMundo;
            gestorEnlazado = null;
            SceneManager.sceneLoaded -= AlCambiarEscenas;
            SceneManager.sceneUnloaded -= AlDescargarEscena;

            if (fuente)
            {
                fuente.Stop();
                if (Application.isPlaying) fuente.clip = null;
            }
            LiberarClipRetenido();
            DescargarTodosLosClipsInactivos();
        }

        void Update()
        {
            if (Application.isPlaying) SincronizarMundoActivo();
            Avanzar(Time.deltaTime);
        }

        /// <summary>Avanza la rampa del aviso. Público para pruebas deterministas.</summary>
        public void Avanzar(float dt)
        {
            ConfigurarFuente();
            AplicarClip();
            float velocidad = valor > nivelActual ? velocidadEntrada : velocidadSalida;
            nivelActual = Mathf.MoveTowards(nivelActual, valor, Mathf.Max(0f, dt) * velocidad);
            AplicarNivel();
        }

        /// <summary>Fija el nivel al instante (útil al reiniciar escenas o en pruebas).</summary>
        public void FijarInmediato(float nuevoValor)
        {
            valor = Mathf.Clamp01(nuevoValor);
            nivelActual = valor;
            ConfigurarFuente();
            AplicarClip();
            AplicarNivel();
        }

        void AlCambiarSeleccion(CandidataSimulacro _) => AplicarClip();
        void AlCambiarDeMundo(DatosDeMundo mundo) { if (mundo) FijarMundo(mundo.orden); }
        void AlCambiarEscenas(Scene escena, LoadSceneMode modo) => SincronizarMundoActivo(forzarEscenas: true);
        void AlDescargarEscena(Scene escena) => SincronizarMundoActivo(forzarEscenas: true);

        void SincronizarMundoActivo(bool forzarEscenas = false)
        {
            if (!gestorEnlazado)
            {
                gestorEnlazado = FindAnyObjectByType<GestorDeMundo>();
                if (gestorEnlazado)
                {
                    gestorEnlazado.AlCambiarDeMundo -= AlCambiarDeMundo;
                    gestorEnlazado.AlCambiarDeMundo += AlCambiarDeMundo;
                }
            }

            if (gestorEnlazado && gestorEnlazado.MundoActivo)
            {
                FijarMundo(gestorEnlazado.MundoActivo.orden);
                return;
            }

            if (!forzarEscenas) return;
            int detectado = DetectarMundoPorEscenasCargadas();
            if (detectado > 0) FijarMundo(detectado);
        }

        int DetectarMundoPorEscenasCargadas()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                int porNombre = OrdenPorEscena(s.name);
                if (porNombre > 1) return porNombre;
            }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.isLoaded && (s.name == "Mercado" || s.name == "Muelle")) return 1;
            }
            return 0;
        }

        int OrdenPorEscena(string nombreEscena)
        {
            if (porMundo != null)
            {
                for (int i = 0; i < porMundo.Length; i++)
                    if (string.Equals(porMundo[i].nombreEscena, nombreEscena, StringComparison.Ordinal))
                        return porMundo[i].ordenMundo;
            }
            return nombreEscena switch
            {
                "Mercado" or "Muelle" => 1,
                "Almacenes" => 2,
                "Pasaje" => 3,
                "CiudadAlta" => 4,
                "BarrioViejo" => 5,
                _ => 0,
            };
        }

        int ResolverOrden(int ordenMundo)
        {
            if (ordenMundo <= 1 || ordenMundo > 5) return 1;
            if (porMundo != null)
            {
                for (int i = 0; i < porMundo.Length; i++)
                    if (porMundo[i].ordenMundo == ordenMundo)
                        return ordenMundo;
            }
            return 1;
        }

        void AplicarNivel()
        {
            if (!fuente) return;
            if (nivelActual <= 0.001f)
            {
                fuente.volume = 0f;
                if (fuente.isPlaying) fuente.Stop();
                return;
            }

            // Curva suave: al principio asoma apenas y crece con claridad hacia 1.
            fuente.volume = Mathf.Pow(nivelActual, 1.35f) * volumenMaximo * MezcladorDeVolumen.Simulacro;
            if (fuente.clip && !fuente.isPlaying && isActiveAndEnabled && Application.isPlaying)
            {
                MemoriaSonido.AsegurarCargado(fuente.clip);
                fuente.Play();
            }
        }

        AudioClip ClipPara(int ordenMundo, CandidataSimulacro cual)
        {
            AudioClip[] banco = candidatas;
            if (porMundo != null)
            {
                for (int i = 0; i < porMundo.Length; i++)
                {
                    if (porMundo[i].ordenMundo == ordenMundo && porMundo[i].candidatas is { Length: > 0 })
                    {
                        banco = porMundo[i].candidatas;
                        break;
                    }
                }
            }
            if (banco == null || banco.Length == 0) return null;
            int idx = (int)cual;
            if (idx >= 0 && idx < banco.Length && banco[idx]) return banco[idx];
            for (int i = 0; i < banco.Length; i++)
                if (banco[i]) return banco[i];
            return null;
        }

        void AplicarClip()
        {
            if (!fuente) return;
            AudioClip elegido = ClipPara(mundoActual, Candidata);
            if (fuente.clip == elegido && clipRetenido == elegido) return;

            bool sonaba = fuente.isPlaying;
            if (sonaba) fuente.Stop();
            fuente.clip = elegido;

            if (Application.isPlaying)
            {
                if (clipRetenido != elegido)
                {
                    AudioClip anterior = clipRetenido;
                    clipRetenido = elegido;
                    if (elegido) MemoriaSonido.Retener(elegido);
                    if (anterior) MemoriaSonido.Liberar(anterior);
                }
                DescargarMundosInactivos();
            }

            if (sonaba && elegido && nivelActual > 0.001f && isActiveAndEnabled && Application.isPlaying)
            {
                MemoriaSonido.AsegurarCargado(elegido);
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

        void DescargarMundosInactivos()
        {
            if (!Application.isPlaying) return;
            DescargarArregloExcepto(candidatas, clipRetenido);
            if (porMundo == null) return;
            for (int i = 0; i < porMundo.Length; i++)
                DescargarArregloExcepto(porMundo[i].candidatas, clipRetenido);
        }

        void DescargarTodosLosClipsInactivos()
        {
            if (!Application.isPlaying) return;
            MemoriaSonido.DescargarTodosSiSinUso(candidatas);
            if (porMundo == null) return;
            for (int i = 0; i < porMundo.Length; i++)
                MemoriaSonido.DescargarTodosSiSinUso(porMundo[i].candidatas);
        }

        static void DescargarArregloExcepto(AudioClip[] clips, AudioClip conservar)
        {
            if (clips == null) return;
            for (int i = 0; i < clips.Length; i++)
                if (clips[i] && clips[i] != conservar)
                    MemoriaSonido.DescargarSiSinUso(clips[i]);
        }

        void ConfigurarFuente()
        {
            if (!fuente) fuente = GetComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = true;
            fuente.pitch = 1f;
            fuente.dopplerLevel = 0f;
            fuente.spatialBlend = 0f;
        }
    }
}
