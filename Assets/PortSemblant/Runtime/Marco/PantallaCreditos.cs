using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Créditos sobre papel con el rótulo pintado a pincel, el autor, las herramientas y la declaración de IA
    /// según ASSETS.csv. Sin datos personales; se pueden saltar en cualquier momento hacia el título.
    /// </summary>
    public sealed class PantallaCreditos
    {
        readonly GameObject raiz;
        readonly UnityEngine.UI.Image fondoPapel;
        readonly RectTransform contenido;
        readonly UnityEngine.UI.Image rotulo;
        readonly UnityEngine.UI.LayoutElement layoutFilaAutor;
        readonly UnityEngine.UI.Text secAutor, valAutor;
        readonly UnityEngine.UI.Text secDibujo, valDibujo;
        readonly UnityEngine.UI.Text secHerramientas, valHerramientas;
        readonly UnityEngine.UI.Text secIa, valIaCodigo, valIaImagen, valIaMusica, valIaCriterio;
        readonly UnityEngine.UI.Button btnSaltar;
        readonly UnityEngine.UI.Text textoSaltar;

        readonly Action alTerminarOSaltar;

        float tiempoVisible;
        const float DuracionTotal = 26f;

        public GameObject Raiz => raiz;
        public RectTransform Columna => contenido;
        public UnityEngine.UI.Button BotonSaltar => btnSaltar;

        public PantallaCreditos(Transform padre, Action terminarOSaltar)
        {
            alTerminarOSaltar = terminarOSaltar;

            raiz = new GameObject("PantallaCreditos");
            raiz.transform.SetParent(padre, false);
            var rtRaiz = raiz.AddComponent<RectTransform>();
            rtRaiz.anchorMin = Vector2.zero;
            rtRaiz.anchorMax = Vector2.one;
            rtRaiz.offsetMin = Vector2.zero;
            rtRaiz.offsetMax = Vector2.zero;

            fondoPapel = raiz.AddComponent<UnityEngine.UI.Image>();
            fondoPapel.sprite = EstiloPapelTinta.SpriteHojaPapel();
            fondoPapel.type = UnityEngine.UI.Image.Type.Sliced;

            var columna = new GameObject("ColumnaCreditos");
            columna.transform.SetParent(raiz.transform, false);
            contenido = columna.AddComponent<RectTransform>();
            contenido.anchorMin = new Vector2(0.5f, 0.5f);
            contenido.anchorMax = new Vector2(0.5f, 0.5f);
            contenido.sizeDelta = new Vector2(1320f, 820f);
            contenido.anchoredPosition = new Vector2(0f, 16f);

            var vl = columna.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(36, 36, 18, 18);
            vl.spacing = 8f;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            rotulo = EstiloPapelTinta.CrearRotuloPortSemblant(columna.transform, "RotuloPortSemblant", alto: 88f);
            EstiloPapelTinta.CrearSeparador(columna.transform);

            // Autor y dibujo original en dos columnas equilibradas para dar aire al papel.
            var filaAutor = new GameObject("FilaAutorDibujo");
            filaAutor.transform.SetParent(columna.transform, false);
            layoutFilaAutor = filaAutor.AddComponent<UnityEngine.UI.LayoutElement>();
            layoutFilaAutor.minHeight = 98f;
            layoutFilaAutor.preferredHeight = 98f;
            var hlAutor = filaAutor.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlAutor.spacing = 40f;
            hlAutor.childControlWidth = true;
            hlAutor.childControlHeight = true;
            hlAutor.childForceExpandWidth = true;
            hlAutor.childForceExpandHeight = true;

            Transform colIzq = CrearSubcolumna(filaAutor.transform, "BloqueAutor");
            secAutor = EstiloPapelTinta.CrearTexto(colIzq, "SecAutor", string.Empty, 24, RolTexto.Secundario, FontStyle.Bold, TextAnchor.MiddleCenter, 34f);
            valAutor = EstiloPapelTinta.CrearTexto(colIzq, "ValAutor", string.Empty, 30, RolTexto.Cabecera, FontStyle.Bold, TextAnchor.MiddleCenter, 46f);

            Transform colDer = CrearSubcolumna(filaAutor.transform, "BloqueDibujo");
            secDibujo = EstiloPapelTinta.CrearTexto(colDer, "SecDibujo", string.Empty, 24, RolTexto.Secundario, FontStyle.Bold, TextAnchor.MiddleCenter, 34f);
            valDibujo = EstiloPapelTinta.CrearTexto(colDer, "ValDibujo", string.Empty, 24, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 46f);

            secHerramientas = EstiloPapelTinta.CrearTexto(columna.transform, "SecHerramientas", string.Empty, 24, RolTexto.Secundario, FontStyle.Bold, TextAnchor.MiddleCenter, 34f);
            valHerramientas = EstiloPapelTinta.CrearTexto(columna.transform, "ValHerramientas", string.Empty, 24, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 78f);

            EstiloPapelTinta.CrearSeparador(columna.transform);

            secIa = EstiloPapelTinta.CrearTexto(columna.transform, "SecIA", string.Empty, 24, RolTexto.Secundario, FontStyle.Bold, TextAnchor.MiddleCenter, 34f);
            valIaCodigo = EstiloPapelTinta.CrearTexto(columna.transform, "ValIACodigo", string.Empty, 24, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 68f);
            valIaImagen = EstiloPapelTinta.CrearTexto(columna.transform, "ValIAImagen", string.Empty, 24, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 74f);
            valIaMusica = EstiloPapelTinta.CrearTexto(columna.transform, "ValIAMusica", string.Empty, 24, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleCenter, 40f);
            valIaCriterio = EstiloPapelTinta.CrearTexto(columna.transform, "ValIACriterio", string.Empty, 24, RolTexto.Secundario, FontStyle.Italic, TextAnchor.MiddleCenter, 66f);

            // Botón saltar sin caja rígida, siempre enfocado al pie derecho.
            btnSaltar = EstiloPapelTinta.CrearBoton(raiz.transform, "BotonSaltarCreditos", string.Empty, out textoSaltar, () => alTerminarOSaltar?.Invoke(), alto: 54f, tamanoBase: 25, alineacion: TextAnchor.MiddleCenter);
            var rtSaltar = btnSaltar.GetComponent<RectTransform>();
            rtSaltar.anchorMin = new Vector2(1f, 0f);
            rtSaltar.anchorMax = new Vector2(1f, 0f);
            rtSaltar.pivot = new Vector2(1f, 0f);
            rtSaltar.anchoredPosition = new Vector2(-46f, 24f);
            rtSaltar.sizeDelta = new Vector2(210f, 54f);

            raiz.SetActive(false);
        }

        static Transform CrearSubcolumna(Transform padre, string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var vl = go.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.spacing = 4f;
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            return go.transform;
        }

        public void Mostrar()
        {
            tiempoVisible = 0f;
            raiz.SetActive(true);
            Refrescar();
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(btnSaltar.gameObject);
            EstiloPapelTinta.RefrescarTodoEn(raiz.transform);
        }

        public void Ocultar() => raiz.SetActive(false);

        public void Actualizar(float dtUnscaled)
        {
            if (!raiz.activeSelf) return;
            tiempoVisible += Mathf.Max(0f, dtUnscaled);

            if (!OpcionesDelJuego.ReducirMovimiento)
            {
                float desplazamiento = Mathf.Lerp(12f, 34f, Mathf.Clamp01(tiempoVisible / DuracionTotal));
                contenido.anchoredPosition = new Vector2(0f, desplazamiento);
            }
            else
            {
                contenido.anchoredPosition = new Vector2(0f, 24f);
            }

            if (tiempoVisible >= DuracionTotal)
                alTerminarOSaltar?.Invoke();
        }

        public void Refrescar()
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            fondoPapel.color = alto
                ? new Color(0.985f, 0.98f, 0.96f, 1f)
                : new Color(0.955f, 0.942f, 0.912f, 1f);
            if (rotulo) rotulo.sprite = EstiloPapelTinta.SpriteRotuloPortSemblant(alto);
            if (layoutFilaAutor)
            {
                float hAutor = Mathf.Round(98f * Mathf.Lerp(1f, OpcionesDelJuego.EscalaTexto, 0.72f));
                layoutFilaAutor.minHeight = hAutor;
                layoutFilaAutor.preferredHeight = hAutor;
            }

            secAutor.text = TextosDelJuego.Obtener("creditos.sec_autor");
            valAutor.text = TextosDelJuego.Obtener("creditos.autor");
            secDibujo.text = TextosDelJuego.Obtener("creditos.sec_dibujo");
            valDibujo.text = TextosDelJuego.Obtener("creditos.dibujo");
            secHerramientas.text = TextosDelJuego.Obtener("creditos.sec_herramientas");
            valHerramientas.text = TextosDelJuego.Obtener("creditos.herramientas");
            secIa.text = TextosDelJuego.Obtener("creditos.sec_ia");
            valIaCodigo.text = TextosDelJuego.Obtener("creditos.ia_codigo");
            valIaImagen.text = TextosDelJuego.Obtener("creditos.ia_imagen");
            valIaMusica.text = TextosDelJuego.Obtener("creditos.ia_musica");
            valIaCriterio.text = TextosDelJuego.Obtener("creditos.ia_criterio");
            textoSaltar.text = TextosDelJuego.Obtener("creditos.saltar");

            EstiloPapelTinta.RefrescarTodoEn(raiz.transform);
            Canvas.ForceUpdateCanvases();
        }
    }
}