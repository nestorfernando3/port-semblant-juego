using System;
using System.Collections;
using UnityEngine;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Fundido al color del papel (nunca a negro) para el final del juego, los cambios de mundo
    /// y las transiciones suaves cuando está activa la opción de reducir movimiento.
    /// </summary>
    public sealed class FundidoDePapel : MonoBehaviour
    {
        static FundidoDePapel instancia;

        Canvas lienzo;
        CanvasGroup grupo;
        UnityEngine.UI.Image lamina;
        Coroutine rutina;

        public static FundidoDePapel Instancia => instancia;
        public float Opacidad => grupo ? grupo.alpha : 0f;
        public bool EnFundido => rutina != null || Opacidad > 0.01f;

        public static FundidoDePapel Asegurar(Transform padre = null)
        {
            if (instancia) return instancia;
            instancia = FindAnyObjectByType<FundidoDePapel>();
            if (instancia) return instancia;

            var go = new GameObject("FundidoDePapel");
            if (padre) go.transform.SetParent(padre, false);
            instancia = go.AddComponent<FundidoDePapel>();
            return instancia;
        }

        void Awake()
        {
            if (instancia && instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            instancia = this;
            ConstruirLienzo();
            FijarInmediato(0f);
        }

        void OnEnable()
        {
            OpcionesDelJuego.AlCambiar += ActualizarColorPapel;
            ActualizarColorPapel();
        }

        void OnDisable() => OpcionesDelJuego.AlCambiar -= ActualizarColorPapel;

        void OnDestroy()
        {
            if (instancia == this) instancia = null;
        }

        public void FijarInmediato(float alpha)
        {
            if (rutina != null)
            {
                StopCoroutine(rutina);
                rutina = null;
            }
            ConstruirLienzo();
            ActualizarColorPapel();
            grupo.alpha = Mathf.Clamp01(alpha);
            lienzo.gameObject.SetActive(grupo.alpha > 0.001f);
        }

        public IEnumerator FundirAPapel(float duracion = 1.2f)
        {
            ConstruirLienzo();
            ActualizarColorPapel();
            yield return AnimarHasta(1f, duracion);
        }

        public IEnumerator VolverDelPapel(float duracion = 0.8f)
        {
            ConstruirLienzo();
            ActualizarColorPapel();
            yield return AnimarHasta(0f, duracion);
        }

        /// <summary>Fundido breve al papel, ejecuta la acción en el pico y vuelve al cuadro.</summary>
        public void PulsoTransicion(float duracionMitad = 0.16f, Action enPico = null)
        {
            if (!isActiveAndEnabled)
            {
                enPico?.Invoke();
                return;
            }
            if (rutina != null) StopCoroutine(rutina);
            rutina = StartCoroutine(RutinaPulso(duracionMitad, enPico));
        }

        IEnumerator RutinaPulso(float duracionMitad, Action enPico)
        {
            yield return AnimarHasta(0.92f, duracionMitad);
            enPico?.Invoke();
            yield return AnimarHasta(0f, duracionMitad * 1.2f);
            rutina = null;
        }

        IEnumerator AnimarHasta(float objetivo, float duracion)
        {
            ConstruirLienzo();
            lienzo.gameObject.SetActive(true);
            float inicio = grupo.alpha;
            if (duracion <= 0.001f)
            {
                grupo.alpha = objetivo;
                lienzo.gameObject.SetActive(objetivo > 0.001f);
                yield break;
            }

            float t = 0f;
            while (t < duracion)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duracion);
                grupo.alpha = Mathf.Lerp(inicio, objetivo, Mathf.SmoothStep(0f, 1f, u));
                yield return null;
            }
            grupo.alpha = objetivo;
            lienzo.gameObject.SetActive(objetivo > 0.001f);
        }

        void ActualizarColorPapel()
        {
            if (!lamina) return;
            lamina.color = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto
                ? new Color(0.985f, 0.98f, 0.96f, 1f)
                : new Color(0.95f, 0.94f, 0.915f, 1f);
        }

        void ConstruirLienzo()
        {
            if (lienzo) return;
            var go = new GameObject("LienzoFundidoPapel");
            go.transform.SetParent(transform, false);
            lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 90;

            grupo = go.AddComponent<CanvasGroup>();
            grupo.interactable = false;
            grupo.blocksRaycasts = false;

            var fondo = new GameObject("LaminaPapel");
            fondo.transform.SetParent(go.transform, false);
            var rt = fondo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            lamina = fondo.AddComponent<UnityEngine.UI.Image>();
            lamina.raycastTarget = false;
            ActualizarColorPapel();
        }
    }
}
