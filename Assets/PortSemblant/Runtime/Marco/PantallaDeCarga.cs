using System.Collections;
using UnityEngine;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Hoja de papel con el rótulo que cubre los segundos en que se carga la ciudad.
    /// Se retira cuando el título ya responde, para que nadie toque un menú que aún no existe.
    /// </summary>
    public sealed class PantallaDeCarga : MonoBehaviour
    {
        CanvasGroup grupo;

        public static PantallaDeCarga Mostrar(Transform padre)
        {
            var go = new GameObject("PantallaDeCarga");
            if (padre) go.transform.SetParent(padre, false);
            var lienzo = go.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 95;
            var escala = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            escala.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1600f, 900f);
            escala.matchWidthOrHeight = 0.5f;

            var pantalla = go.AddComponent<PantallaDeCarga>();
            pantalla.grupo = go.AddComponent<CanvasGroup>();
            pantalla.grupo.blocksRaycasts = false;

            var papel = new GameObject("Papel").AddComponent<UnityEngine.UI.Image>();
            papel.transform.SetParent(go.transform, false);
            papel.rectTransform.anchorMin = Vector2.zero;
            papel.rectTransform.anchorMax = Vector2.one;
            papel.rectTransform.offsetMin = Vector2.zero;
            papel.rectTransform.offsetMax = Vector2.zero;
            papel.color = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto
                ? new Color(0.985f, 0.98f, 0.96f, 1f)
                : new Color(0.95f, 0.94f, 0.915f, 1f);

            UnityEngine.UI.Image rotulo = EstiloPapelTinta.CrearRotuloPortSemblant(go.transform, "RotuloCarga", 130f);
            rotulo.rectTransform.sizeDelta = new Vector2(760f, 130f);
            return pantalla;
        }

        public void Retirar() => StartCoroutine(Desvanecer());

        IEnumerator Desvanecer()
        {
            for (float t = 0f; t < 0.6f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                grupo.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / 0.6f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
