using System;
using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Pasos muy tenues de la figura, distintos según la superficie de cada mundo
    /// (madera, piedra, sal, baldosa con eco, piedra en escalera y tierra irregular).
    /// Se acopla al objeto de la figura sin tocar MovimientoFigura.
    /// </summary>
    public sealed class PasosFigura : MonoBehaviour
    {
        [SerializeField] AudioClip[] madera = Array.Empty<AudioClip>();
        [SerializeField] AudioClip[] piedra = Array.Empty<AudioClip>();
        [SerializeField] AudioClip[] sal = Array.Empty<AudioClip>();
        [SerializeField] AudioClip[] baldosa = Array.Empty<AudioClip>();
        [SerializeField] AudioClip[] piedraEscalera = Array.Empty<AudioClip>();
        [SerializeField] AudioClip[] tierra = Array.Empty<AudioClip>();
        [SerializeField] int semilla = 31;
        [SerializeField] float distanciaPaso = 1.15f;
        [SerializeField, Range(0f, 0.5f)] float volumenBase = 0.16f;
        [SerializeField] float umbralMaderaZ = -25f;
        // Queda ajustable por si los pasos ganan presencia con la definición.
        [SerializeField, Range(0f, 1f)] float influenciaDefinicion;

        const int CantidadSuperficies = 6;

        readonly int[] ultimoPorSuperficie = new int[CantidadSuperficies];
        readonly bool[] bancoRetenido = new bool[CantidadSuperficies];
        readonly RaycastHit[] impactos = new RaycastHit[16];
        readonly List<float> intervalosRegistrados = new();

        AudioSource fuente;
        FiguraEterea eterea;
        System.Random azar;
        Vector3 posicionPrevia;
        float acumulado;
        float objetivoPaso;
        float ultimaDistanciaIrregular = -1f;
        int pasosDados;
        SuperficiePaso ultimaSuperficie = SuperficiePaso.Madera;

        public int PasosDados => pasosDados;
        public SuperficiePaso UltimaSuperficie => ultimaSuperficie;
        public IReadOnlyList<float> IntervalosRegistrados => intervalosRegistrados;
        public float VolumenBase { get => volumenBase; set => volumenBase = Mathf.Clamp(value, 0f, 0.5f); }
        public float InfluenciaDefinicion { get => influenciaDefinicion; set => influenciaDefinicion = Mathf.Clamp01(value); }

        public void Preparar(AudioClip[] clipsMadera, AudioClip[] clipsPiedra, int semillaInicial = 31, float volumen = 0.16f)
        {
            madera = clipsMadera ?? Array.Empty<AudioClip>();
            piedra = clipsPiedra ?? Array.Empty<AudioClip>();
            semilla = semillaInicial;
            volumenBase = Mathf.Clamp(volumen, 0f, 0.5f);
            AsegurarFuente();
            Reiniciar(semilla);
        }

        public void PrepararSuperficiesMundos(
            AudioClip[] clipsSal,
            AudioClip[] clipsBaldosa,
            AudioClip[] clipsPiedraEscalera,
            AudioClip[] clipsTierra)
        {
            sal = clipsSal ?? Array.Empty<AudioClip>();
            baldosa = clipsBaldosa ?? Array.Empty<AudioClip>();
            piedraEscalera = clipsPiedraEscalera ?? Array.Empty<AudioClip>();
            tierra = clipsTierra ?? Array.Empty<AudioClip>();
            AsegurarFuente();
            if (Application.isPlaying && isActiveAndEnabled)
                SincronizarMemoriaDeBancos();
        }

        void Awake()
        {
            AsegurarFuente();
            eterea = GetComponent<FiguraEterea>();
            Reiniciar(semilla);
        }

        void OnEnable()
        {
            posicionPrevia = transform.position;
            acumulado = 0f;
            if (Application.isPlaying)
            {
                SceneManager.sceneLoaded += AlCargarEscena;
                SceneManager.sceneUnloaded += AlDescargarEscena;
                SincronizarMemoriaDeBancos();
            }
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneUnloaded -= AlDescargarEscena;
            if (fuente) fuente.Stop();
            for (int i = 0; i < CantidadSuperficies; i++)
                EstablecerRetencion((SuperficiePaso)i, false);
        }

        public void Reiniciar(int nuevaSemilla)
        {
            semilla = nuevaSemilla;
            azar = new System.Random(semilla);
            posicionPrevia = transform.position;
            acumulado = 0f;
            pasosDados = 0;
            ultimaDistanciaIrregular = -1f;
            intervalosRegistrados.Clear();
            for (int i = 0; i < ultimoPorSuperficie.Length; i++) ultimoPorSuperficie[i] = -1;
            ultimaSuperficie = DetectarSuperficie(transform.position);
            objetivoPaso = SiguienteDistancia(ultimaSuperficie);
        }

        void LateUpdate() => RegistrarPosicion(transform.position);

        /// <summary>Evalúa el avance horizontal y dispara un paso al cubrir la zancada. Público para pruebas.</summary>
        public bool RegistrarPosicion(Vector3 actual)
        {
            Vector3 delta = actual - posicionPrevia;
            posicionPrevia = actual;
            delta.y = 0f;
            float d = delta.magnitude;
            // Evita disparar pasos cuando la figura salta de escena o se recoloca en pruebas.
            if (d > 4f) { acumulado = 0f; return false; }

            acumulado += d;
            if (acumulado < objetivoPaso) return false;

            float intervaloUsado = objetivoPaso;
            acumulado -= objetivoPaso;
            DispararPaso(actual);
            intervalosRegistrados.Add(intervaloUsado);
            objetivoPaso = SiguienteDistancia(ultimaSuperficie);
            return true;
        }

        public SuperficiePaso DetectarSuperficie(Vector3 pos)
        {
            // Usa todas las capas porque las rampas de escalinata de Ciudad Alta viven en Ignore Raycast.
            int n = Physics.RaycastNonAlloc(
                pos + Vector3.up * 0.45f,
                Vector3.down,
                impactos,
                1.45f,
                ~0,
                QueryTriggerInteraction.Ignore);

            float menorDist = float.MaxValue;
            Collider elegido = null;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = impactos[i];
                if (!h.collider) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.normal.y <= 0.5f) continue;
                if (h.distance < menorDist)
                {
                    menorDist = h.distance;
                    elegido = h.collider;
                }
            }

            if (elegido)
                return ClasificarSuperficie(elegido.gameObject.name, elegido.gameObject.scene.name);

            SuperficiePaso? porEscena = SuperficiePorEscenasCargadas();
            if (porEscena.HasValue) return porEscena.Value;
            return pos.z < umbralMaderaZ ? SuperficiePaso.Madera : SuperficiePaso.Piedra;
        }

        public static SuperficiePaso ClasificarNombre(string nombre) =>
            ClasificarSuperficie(nombre, null);

        public static SuperficiePaso ClasificarSuperficie(string nombre, string nombreEscena)
        {
            if (!string.IsNullOrEmpty(nombre))
            {
                string n = nombre.ToLowerInvariant();
                if (n.Contains("embarcadero") || n.Contains("madera") || n.Contains("tabla")
                    || n.Contains("barco") || n.Contains("tarima") || n.Contains("muelle de carga"))
                    return SuperficiePaso.Madera;

                if (n.Contains("escalinata") || n.Contains("escalera") || n.Contains("escalon")
                    || n.Contains("escalón") || n.Contains("peldano") || n.Contains("peldaño")
                    || n.Contains("descansillo") || n.Contains("grada"))
                    return SuperficiePaso.PiedraEscalera;

                if (n.Contains("salitre") || n.Contains("salmuera") || n.Contains("monticulosal")
                    || ContienePalabraSal(n))
                    return SuperficiePaso.Sal;

                if (n.Contains("baldosa") || n.Contains("galeria") || n.Contains("galería")
                    || n.Contains("rotonda") || n.Contains("pasaje") || n.Contains("mosaico"))
                    return SuperficiePaso.Baldosa;

                if (n.Contains("tierra") || n.Contains("polvo") || n.Contains("barrio viejo")
                    || n.Contains("patio"))
                    return SuperficiePaso.Tierra;
            }

            if (!string.IsNullOrEmpty(nombreEscena))
            {
                switch (nombreEscena)
                {
                    case "Almacenes": return SuperficiePaso.Sal;
                    case "Pasaje": return SuperficiePaso.Baldosa;
                    case "BarrioViejo": return SuperficiePaso.Tierra;
                    case "CiudadAlta": return SuperficiePaso.Piedra;
                }
            }

            return SuperficiePaso.Piedra;
        }

        public AudioClip[] BancoPara(SuperficiePaso superficie) => superficie switch
        {
            SuperficiePaso.Madera => madera,
            SuperficiePaso.Sal => sal,
            SuperficiePaso.Baldosa => baldosa,
            SuperficiePaso.PiedraEscalera => piedraEscalera,
            SuperficiePaso.Tierra => tierra,
            _ => piedra,
        };

        /// <summary>Calcula la siguiente zancada para una superficie. En tierra evita cualquier compás regular.</summary>
        public float SiguienteDistanciaPara(SuperficiePaso superficie) => SiguienteDistancia(superficie);

        void DispararPaso(Vector3 pos)
        {
            AsegurarFuente();
            if (azar == null) Reiniciar(semilla);

            ultimaSuperficie = DetectarSuperficie(pos);
            AudioClip[] banco = BancoPara(ultimaSuperficie);
            if (banco == null || banco.Length == 0) banco = piedra;
            int indiceSup = (int)ultimaSuperficie;
            if (indiceSup < 0 || indiceSup >= ultimoPorSuperficie.Length) indiceSup = (int)SuperficiePaso.Piedra;

            pasosDados++;
            if (banco == null || banco.Length == 0) return;

            int elegido = ElegirSinRepetir(banco.Length, ultimoPorSuperficie[indiceSup]);
            ultimoPorSuperficie[indiceSup] = elegido;
            AudioClip clip = banco[elegido];
            if (!clip) return;

            float factorDef = 1f;
            if (influenciaDefinicion > 0.001f && eterea)
                factorDef = Mathf.Lerp(1f - 0.55f * influenciaDefinicion, 1f + 0.35f * influenciaDefinicion, eterea.Definicion);

            float variacion = 0.80f + (float)azar.NextDouble() * 0.20f;
            fuente.pitch = 0.93f + (float)azar.NextDouble() * 0.15f;
            if (Application.isPlaying && isActiveAndEnabled)
            {
                MemoriaSonido.AsegurarCargado(clip);
                fuente.PlayOneShot(clip, volumenBase * variacion * factorDef * MezcladorDeVolumen.Ambiente);
            }
        }

        void AlCargarEscena(Scene escena, LoadSceneMode modo) => SincronizarMemoriaDeBancos();
        void AlDescargarEscena(Scene escena) => SincronizarMemoriaDeBancos();

        void SincronizarMemoriaDeBancos()
        {
            if (!Application.isPlaying) return;
            bool m1 = EscenaCargada("Muelle") || EscenaCargada("Mercado");
            bool m2 = EscenaCargada("Almacenes");
            bool m3 = EscenaCargada("Pasaje");
            bool m4 = EscenaCargada("CiudadAlta");
            bool m5 = EscenaCargada("BarrioViejo");

            // Si ninguna escena de mundo está cargada (p. ej. prueba aislada), no descarga los bancos.
            if (!m1 && !m2 && !m3 && !m4 && !m5) return;

            EstablecerRetencion(SuperficiePaso.Madera, m1 || m2);
            EstablecerRetencion(SuperficiePaso.Piedra, m1 || m4);
            EstablecerRetencion(SuperficiePaso.Sal, m2);
            EstablecerRetencion(SuperficiePaso.Baldosa, m3);
            EstablecerRetencion(SuperficiePaso.PiedraEscalera, m4);
            EstablecerRetencion(SuperficiePaso.Tierra, m5);
        }

        void EstablecerRetencion(SuperficiePaso superficie, bool activo)
        {
            int idx = (int)superficie;
            AudioClip[] banco = BancoPara(superficie);
            if (activo)
            {
                if (!bancoRetenido[idx])
                {
                    bancoRetenido[idx] = true;
                    MemoriaSonido.RetenerTodos(banco);
                }
            }
            else
            {
                if (bancoRetenido[idx])
                {
                    bancoRetenido[idx] = false;
                    MemoriaSonido.LiberarTodos(banco);
                }
                else
                {
                    MemoriaSonido.DescargarTodosSiSinUso(banco);
                }
            }
        }

        static bool EscenaCargada(string nombre)
        {
            Scene s = SceneManager.GetSceneByName(nombre);
            return s.IsValid() && s.isLoaded;
        }

        static SuperficiePaso? SuperficiePorEscenasCargadas()
        {
            if (EscenaCargada("Almacenes")) return SuperficiePaso.Sal;
            if (EscenaCargada("Pasaje")) return SuperficiePaso.Baldosa;
            if (EscenaCargada("BarrioViejo")) return SuperficiePaso.Tierra;
            if (EscenaCargada("CiudadAlta")) return SuperficiePaso.Piedra;
            return null;
        }

        static bool ContienePalabraSal(string texto)
        {
            int pos = 0;
            while (pos <= texto.Length - 3)
            {
                int idx = texto.IndexOf("sal", pos, StringComparison.Ordinal);
                if (idx < 0) return false;
                bool antesOk = idx == 0 || !char.IsLetter(texto[idx - 1]);
                int fin = idx + 3;
                bool despuesOk = fin >= texto.Length || !char.IsLetter(texto[fin]);
                if (antesOk && despuesOk) return true;
                pos = idx + 1;
            }
            return false;
        }

        int ElegirSinRepetir(int n, int previo)
        {
            if (n <= 1) return 0;
            int idx = azar.Next(n);
            if (idx == previo) idx = (idx + 1 + azar.Next(n - 1)) % n;
            return idx;
        }

        float SiguienteDistancia(SuperficiePaso superficie)
        {
            if (azar == null) azar = new System.Random(semilla);
            if (superficie != SuperficiePaso.Tierra)
                return distanciaPaso * (0.92f + (float)azar.NextDouble() * 0.16f);

            // En el Barrio Viejo (tierra nocturna), la zancada evita cualquier compás mecánico.
            float d = distanciaPaso;
            for (int intento = 0; intento < 8; intento++)
            {
                double u = azar.NextDouble();
                float factor = u < 0.48
                    ? 0.56f + (float)azar.NextDouble() * 0.28f
                    : 1.18f + (float)azar.NextDouble() * 0.54f;
                d = distanciaPaso * factor;
                if (ultimaDistanciaIrregular < 0f || Mathf.Abs(d - ultimaDistanciaIrregular) >= distanciaPaso * 0.28f)
                    break;
            }
            ultimaDistanciaIrregular = d;
            return d;
        }

        void AsegurarFuente()
        {
            if (fuente) return;
            Transform hijo = transform.Find("Pasos");
            GameObject go = hijo ? hijo.gameObject : new GameObject("Pasos");
            go.transform.SetParent(transform, false);
            fuente = go.GetComponent<AudioSource>() ? go.GetComponent<AudioSource>() : go.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.dopplerLevel = 0f;
            fuente.spatialBlend = 0.35f;
            fuente.minDistance = 2f;
            fuente.maxDistance = 12f;
        }
    }
}
