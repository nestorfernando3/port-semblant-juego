using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PortSemblant.Marco
{
    /// <summary>
    /// «Cómo se juega»: cuatro viñetas a tinta con una frase cada una y los controles vigentes.
    /// Se abre desde el título y desde la pausa, y permite repetir la guía de la partida.
    /// </summary>
    public sealed class PantallaAyuda
    {
        const int Vinetas = 4;

        readonly GameObject raiz;
        readonly UnityEngine.UI.Image hoja;
        readonly UnityEngine.UI.Text titulo;
        readonly UnityEngine.UI.Text[] frases = new UnityEngine.UI.Text[Vinetas];
        readonly UnityEngine.UI.Text controles;
        readonly UnityEngine.UI.Button btnGuia;
        readonly UnityEngine.UI.Text textoGuia;
        readonly UnityEngine.UI.Button btnVolver;
        readonly UnityEngine.UI.Text textoVolver;

        public RectTransform Hoja => hoja ? hoja.rectTransform : null;

        public PantallaAyuda(Transform padre, Action volver)
        {
            raiz = new GameObject("PantallaAyuda");
            raiz.transform.SetParent(padre, false);
            var rtRaiz = raiz.AddComponent<RectTransform>();
            rtRaiz.anchorMin = Vector2.zero;
            rtRaiz.anchorMax = Vector2.one;
            rtRaiz.offsetMin = Vector2.zero;
            rtRaiz.offsetMax = Vector2.zero;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(raiz.transform, "HojaAyuda", new Vector2(1200f, 836f));
            hoja = hojaGo.GetComponent<UnityEngine.UI.Image>();
            hoja.rectTransform.anchorMin = hoja.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            hoja.rectTransform.anchoredPosition = Vector2.zero;

            var vl = hojaGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(56, 56, 28, 26);
            vl.spacing = 8f;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            titulo = EstiloPapelTinta.CrearTexto(hojaGo.transform, "TituloAyuda", string.Empty, 34, RolTexto.Cabecera, FontStyle.Bold, TextAnchor.MiddleLeft, 44f);
            EstiloPapelTinta.CrearSeparador(hojaGo.transform);

            for (int i = 0; i < Vinetas; i++)
            {
                var fila = new GameObject("Vineta_" + (i + 1));
                fila.transform.SetParent(hojaGo.transform, false);
                fila.AddComponent<RectTransform>();
                var leFila = fila.AddComponent<UnityEngine.UI.LayoutElement>();
                leFila.minHeight = leFila.preferredHeight = 112f;
                var hl = fila.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hl.spacing = 32f;
                hl.childAlignment = TextAnchor.MiddleLeft;
                hl.childControlWidth = true;
                hl.childControlHeight = true;
                hl.childForceExpandWidth = false;
                hl.childForceExpandHeight = true;

                var dibujo = new GameObject("Dibujo").AddComponent<UnityEngine.UI.RawImage>();
                dibujo.transform.SetParent(fila.transform, false);
                dibujo.texture = Resources.Load<Texture2D>("Ayuda/ayuda_" + (i + 1));
                dibujo.raycastTarget = false;
                var leDibujo = dibujo.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                leDibujo.minWidth = leDibujo.preferredWidth = 224f;

                frases[i] = EstiloPapelTinta.CrearTexto(fila.transform, "Frase", string.Empty, 25, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleLeft, 100f);
                frases[i].GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            }

            EstiloPapelTinta.CrearSeparador(hojaGo.transform);
            controles = EstiloPapelTinta.CrearTexto(hojaGo.transform, "ControlesAyuda", string.Empty, 24, RolTexto.Secundario, FontStyle.Normal, TextAnchor.MiddleLeft, 62f);

            var pie = new GameObject("PieAyuda");
            pie.transform.SetParent(hojaGo.transform, false);
            pie.AddComponent<RectTransform>();
            var lePie = pie.AddComponent<UnityEngine.UI.LayoutElement>();
            lePie.minHeight = lePie.preferredHeight = 62f;
            var hlPie = pie.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlPie.spacing = 24f;
            hlPie.childControlWidth = true;
            hlPie.childControlHeight = true;
            hlPie.childForceExpandWidth = true;
            hlPie.childForceExpandHeight = true;

            btnGuia = EstiloPapelTinta.CrearBoton(pie.transform, "BotonRepetirGuia", string.Empty, out textoGuia, () =>
            {
                OpcionesDelJuego.FijarGuia(true);
                volver?.Invoke();
            }, alto: 54f, tamanoBase: 25, alineacion: TextAnchor.MiddleCenter);
            btnVolver = EstiloPapelTinta.CrearBoton(pie.transform, "BotonVolverAyuda", string.Empty, out textoVolver,
                () => volver?.Invoke(), alto: 54f, tamanoBase: 25, alineacion: TextAnchor.MiddleCenter);

            raiz.SetActive(false);
        }

        public void Mostrar()
        {
            raiz.SetActive(true);
            Refrescar();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(btnVolver.gameObject);
            EstiloPapelTinta.RefrescarTodoEn(raiz.transform);
        }

        public void Ocultar() => raiz.SetActive(false);

        public UnityEngine.UI.Selectable ObtenerControlInicial() => btnVolver;

        public void Refrescar()
        {
            if (hoja) hoja.color = EstiloPapelTinta.PapelBase(OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto);
            titulo.text = TextosDelJuego.Obtener("ayuda.titulo");
            for (int i = 0; i < Vinetas; i++)
                frases[i].text = TextosDelJuego.Obtener("ayuda.paso." + (i + 1));

            controles.text = TextosDelJuego.Formatear("ayuda.controles",
                EtiquetasDeGuia.Mover(false),
                EtiquetasDeGuia.De(AccionControl.Encuadrar, false),
                EtiquetasDeGuia.De(AccionControl.CancelarTrazo, false),
                EtiquetasDeGuia.De(AccionControl.Pausa, false));
            textoGuia.text = TextosDelJuego.Obtener("ayuda.repetir_guia");
            textoVolver.text = TextosDelJuego.Obtener("comun.volver");

            foreach (var (boton, otro) in new[] { (btnGuia, btnVolver), (btnVolver, btnGuia) })
            {
                UnityEngine.UI.Navigation nav = boton.navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnLeft = nav.selectOnRight = nav.selectOnUp = nav.selectOnDown = otro;
                boton.navigation = nav;
            }
        }
    }

    /// <summary>Nombres de los controles vigentes, con las reasignaciones del jugador.</summary>
    public static class EtiquetasDeGuia
    {
        public static string De(AccionControl accion, bool mando) =>
            MapaDeControles.EtiquetaControl(OpcionesDelJuego.Controles.ObtenerRuta(
                accion, mando ? DispositivoControl.Mando : DispositivoControl.Teclado));

        public static string Mover(bool mando) => mando
            ? TextosDelJuego.Obtener("guia.palanca")
            : string.Join(" ",
                De(AccionControl.MoverArriba, false), De(AccionControl.MoverIzquierda, false),
                De(AccionControl.MoverAbajo, false), De(AccionControl.MoverDerecha, false));
    }
}
