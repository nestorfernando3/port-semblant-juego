using PortSemblant.Juego;
using PortSemblant.Sonido;
using UnityEngine;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Indicador visual de la melodía del simulacro para quien no la oye:
    /// sin texto y oculto cuando hay cualquier pantalla de menú o pausa abierta.
    /// Aparece como un temblor mecánico de barras impresas en el borde de la pantalla, del lado del simulacro.
    /// </summary>
    public sealed class AvisoVisualSimulacro : MonoBehaviour
    {
        const int BarrasPorLado = 11;

        static readonly Color ImpresoCarmin = PaletaImpresa.Carmin;
        static readonly Color ImpresoMostaza = PaletaImpresa.Mostaza;
        static readonly Color ImpresoNegro = PaletaImpresa.Negro;

        GestorDeMundo gestor;
        Canvas lienzo;
        GameObject franjaIzquierda;
        GameObject franjaDerecha;
        UnityEngine.UI.Image[] barrasIzq;
        UnityEngine.UI.Image[] barrasDer;

        float intensidadActual;
        float direccionLateral; // -1 izquierda, 0 centro, +1 derecha

        public bool Visible => (franjaIzquierda && franjaIzquierda.activeSelf) || (franjaDerecha && franjaDerecha.activeSelf);
        public bool LadoIzquierdoVisible => franjaIzquierda && franjaIzquierda.activeSelf;
        public bool LadoDerechoVisible => franjaDerecha && franjaDerecha.activeSelf;
        public bool TieneTexto => lienzo && lienzo.GetComponentInChildren<UnityEngine.UI.Text>(true) != null;
        public float IntensidadActual => intensidadActual;
        public float DireccionLateral => direccionLateral;

        public void Preparar(GestorDeMundo g)
        {
            gestor = g;
            ConstruirInterfaz();
            ActualizarEstado(0f, 0f);
        }

        void Update()
        {
            if (!lienzo) return;
            if (!PuedeMostrarse())
            {
                ActualizarEstado(0f, 0f);
                return;
            }

            CalcularIntensidad(out float intensidad, out float lateral);
            ActualizarEstado(intensidad, lateral);
        }

        public void RefrescarAhora()
        {
            if (!lienzo) ConstruirInterfaz();
            if (!PuedeMostrarse())
            {
                ActualizarEstado(0f, 0f);
                return;
            }
            CalcularIntensidad(out float intensidad, out float lateral);
            ActualizarEstado(intensidad, lateral);
        }

        bool PuedeMostrarse()
        {
            if (!OpcionesDelJuego.AvisoVisualSimulacro) return false;
            if (gestor && gestor.Menu && gestor.Menu.Abierto) return false;
            return true;
        }

        void CalcularIntensidad(out float intensidad, out float lateral)
        {
            intensidad = 0f;
            lateral = 0f;

            Camera cam = gestor && gestor.Camara ? gestor.Camara.GetComponent<Camera>() : Camera.main;
            Vector3 origenOyente = gestor && gestor.Figura
                ? gestor.Figura.transform.position
                : (cam ? cam.transform.position : Vector3.zero);

            // Busca el simulacro activo más cercano para determinar de qué lado suena.
            float mejorCercano = 0f;
            float mejorLateral = 0f;
            SonidoSimulacro[] fuentes = FindObjectsByType<SonidoSimulacro>(FindObjectsSortMode.None);
            for (int i = 0; i < fuentes.Length; i++)
            {
                SonidoSimulacro s = fuentes[i];
                if (!s || !s.isActiveAndEnabled || !s.EstaSonando) continue;
                float dMax = Mathf.Max(2f, s.DistanciaMaxima);
                float dist = Vector3.Distance(origenOyente, s.transform.position);
                if (dist >= dMax) continue;

                float cercania = Mathf.Pow(1f - Mathf.Clamp01(dist / dMax), 1.35f) * Mathf.Clamp01(s.IntensidadSinEscala);
                if (cercania > mejorCercano)
                {
                    mejorCercano = cercania;
                    if (cam)
                    {
                        Vector3 dir = (s.transform.position - cam.transform.position).normalized;
                        mejorLateral = Mathf.Clamp(Vector3.Dot(dir, cam.transform.right), -1f, 1f);
                    }
                }
            }

            intensidad = mejorCercano;
            lateral = mejorLateral;

            if (gestor)
            {
                float aviso = 0f;
                if (gestor.AvisoSimulacro)
                    aviso = Mathf.Max(gestor.AvisoSimulacro.NivelActual, gestor.AvisoSimulacro.Valor);
                aviso = Mathf.Max(aviso, gestor.DebilidadDelVinculo);
                if (aviso > intensidad)
                {
                    intensidad = aviso;
                    // Si hay una fuente cercana, conserva su costado; si no, muestra el aviso en el costado del signo encuadrado o en ambos.
                    if (mejorCercano <= 0.02f && gestor.Camara && gestor.Camara.SignoActual && cam)
                    {
                        Vector3 dir = (gestor.Camara.SignoActual.transform.position - cam.transform.position).normalized;
                        lateral = Mathf.Clamp(Vector3.Dot(dir, cam.transform.right), -1f, 1f);
                    }
                }
            }
        }

        void ActualizarEstado(float intensidad, float lateral)
        {
            intensidadActual = Mathf.Clamp01(intensidad);
            direccionLateral = Mathf.Clamp(lateral, -1f, 1f);

            bool activo = PuedeMostrarse() && intensidadActual > 0.04f;
            bool mostrarIzq = activo && direccionLateral <= 0.18f;
            bool mostrarDer = activo && direccionLateral >= -0.18f;

            if (franjaIzquierda) franjaIzquierda.SetActive(mostrarIzq);
            if (franjaDerecha) franjaDerecha.SetActive(mostrarDer);
            if (!activo) return;

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float paso = reducir ? 0f : Mathf.Floor(Time.unscaledTime * 14f);

            if (mostrarIzq) ActualizarBarras(barrasIzq, izquierda: true, paso, reducir);
            if (mostrarDer) ActualizarBarras(barrasDer, izquierda: false, paso, reducir);
        }

        void ActualizarBarras(UnityEngine.UI.Image[] barras, bool izquierda, float paso, bool reducir)
        {
            if (barras == null) return;
            for (int i = 0; i < barras.Length; i++)
            {
                if (!barras[i]) continue;
                float u = (float)i / (BarrasPorLado - 1);
                float centro = 1f - Mathf.Abs(u - 0.5f) * 2f;

                // Compás mecánico de imprenta: barras rígidas que golpean al ritmo del bucle del simulacro.
                float fase = paso * 0.85f + i * 1.13f + (izquierda ? 0f : 2.1f);
                float pulso = reducir
                    ? 0.60f + 0.40f * centro
                    : 0.30f + 0.70f * Mathf.Abs(Mathf.Sin(fase));
                float largo = Mathf.Lerp(10f, 54f, intensidadActual * pulso * (0.45f + 0.55f * centro));
                float temblorY = reducir ? 0f : Mathf.Sin(paso * 3.7f + i * 2.3f) * 2.5f * intensidadActual;

                RectTransform rt = barras[i].rectTransform;
                float yBase = (u - 0.5f) * 270f;
                rt.anchoredPosition = new Vector2(0f, yBase + temblorY);
                rt.sizeDelta = new Vector2(largo, i % 3 == 0 ? 11f : 7f);

                Color c = i % 3 == 0 ? ImpresoCarmin : (i % 3 == 1 ? ImpresoMostaza : ImpresoNegro);
                c.a = Mathf.Lerp(0.75f, 1f, intensidadActual);
                barras[i].color = c;
            }
        }

        void ConstruirInterfaz()
        {
            if (lienzo) return;

            var goCanvas = new GameObject("LienzoAvisoSimulacro");
            goCanvas.transform.SetParent(transform, false);
            lienzo = goCanvas.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 40;
            var scaler = goCanvas.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            franjaIzquierda = CrearFranjaBorde(goCanvas.transform, "BarrasSimulacroIzquierda", izquierda: true, out barrasIzq);
            franjaDerecha = CrearFranjaBorde(goCanvas.transform, "BarrasSimulacroDerecha", izquierda: false, out barrasDer);
        }

        static GameObject CrearFranjaBorde(Transform padre, string nombre, bool izquierda, out UnityEngine.UI.Image[] barras)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = izquierda ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            rt.anchorMax = rt.anchorMin;
            rt.pivot = izquierda ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(64f, 300f);

            barras = new UnityEngine.UI.Image[BarrasPorLado];
            for (int i = 0; i < BarrasPorLado; i++)
            {
                var b = new GameObject("BarraImpresa_" + i);
                b.transform.SetParent(go.transform, false);
                var rtb = b.AddComponent<RectTransform>();
                rtb.anchorMin = izquierda ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                rtb.anchorMax = rtb.anchorMin;
                rtb.pivot = izquierda ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                rtb.sizeDelta = new Vector2(24f, 8f);
                var img = b.AddComponent<UnityEngine.UI.Image>();
                img.raycastTarget = false;
                barras[i] = img;
            }

            go.SetActive(false);
            return go;
        }
    }
}