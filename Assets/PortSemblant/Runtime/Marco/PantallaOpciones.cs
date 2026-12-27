using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace PortSemblant.Marco
{
    public enum PestanaOpciones
    {
        General = 0,
        Sonido = 1,
        Controles = 2,
    }

    /// <summary>
    /// Pantalla completa de opciones sobre papel y tinta sin recuadros: pestaña activa marcada con subrayado de tinta,
    /// desplazamiento automático con el foco en General y Controles, cabecera fija en Controles y teclas compactas.
    /// </summary>
    public sealed class PantallaOpciones
    {
        sealed class FilaControlUi
        {
            public AccionControl Accion;
            public RectTransform FilaRect;
            public UnityEngine.UI.LayoutElement LayoutFila;
            public UnityEngine.UI.Text EtiquetaAccion;
            public UnityEngine.UI.Button BotonTeclado;
            public UnityEngine.UI.Text TextoTeclado;
            public UnityEngine.UI.Button BotonMando;
            public UnityEngine.UI.Text TextoMando;
        }

        readonly GameObject raiz;
        readonly UnityEngine.UI.Image hoja;
        readonly Action alVolver;

        readonly UnityEngine.UI.Text titulo;
        readonly UnityEngine.UI.Button[] botonesPestana = new UnityEngine.UI.Button[3];
        readonly UnityEngine.UI.Text[] textosPestana = new UnityEngine.UI.Text[3];
        readonly GameObject[] panelesPestana = new GameObject[3];

        // Pestaña General (con desplazamiento suave por si el texto Muy grande supera el alto visible)
        UnityEngine.UI.ScrollRect scrollGeneral;
        RectTransform viewportGeneral;
        RectTransform contenidoGeneral;
        UnityEngine.UI.Button btnIdioma, btnTrazar, btnGuia, btnReducir, btnLetra, btnContraste, btnPantalla, btnResolucion;
        UnityEngine.UI.Text lblIdioma, valIdioma, lblTrazar, valTrazar, lblGuia, valGuia, lblReducir, valReducir;
        UnityEngine.UI.Text lblLetra, valLetra, lblContraste, valContraste, lblPantalla, valPantalla, lblResolucion, valResolucion;

        // Pestaña Sonido
        UnityEngine.UI.Button btnVolGeneral, btnVolMusica, btnVolAmbiente, btnVolVoces, btnVolSimulacro, btnAvisoVisual;
        UnityEngine.UI.Text lblVolGeneral, valVolGeneral, lblVolMusica, valVolMusica, lblVolAmbiente, valVolAmbiente;
        UnityEngine.UI.Text lblVolVoces, valVolVoces, lblVolSimulacro, valVolSimulacro, lblAvisoVisual, valAvisoVisual;

        // Pestaña Controles (cabecera fija + lista desplazable con el foco + aviso y restablecer fijos)
        readonly List<FilaControlUi> filasControles = new();
        RectTransform cabeceraControlesRect;
        UnityEngine.UI.ScrollRect scrollControles;
        RectTransform viewportControles;
        RectTransform contenidoControles;
        UnityEngine.UI.Text cabeceraTeclado;
        UnityEngine.UI.Text cabeceraMando;
        GameObject cajaConflicto;
        UnityEngine.UI.Image fondoConflicto;
        UnityEngine.UI.Text textoConflicto;
        UnityEngine.UI.Button btnRestablecer;
        UnityEngine.UI.Text textoRestablecer;

        readonly UnityEngine.UI.Button btnVolver;
        readonly UnityEngine.UI.Text textoVolver;

        PestanaOpciones pestanaActual = PestanaOpciones.General;
        bool escuchando;
        AccionControl accionEscuchada;
        DispositivoControl dispositivoEscuchado;
        int fotogramaInicioEscucha = -1;
        bool tieneParConflicto;
        AccionControl conflictoA;
        AccionControl conflictoB;
        DispositivoControl conflictoDisp;

        public GameObject Raiz => raiz;
        public RectTransform Hoja => hoja ? hoja.rectTransform : null;
        public RectTransform ViewportControles => viewportControles;
        public RectTransform ViewportGeneral => viewportGeneral;
        public RectTransform CabeceraControles => cabeceraControlesRect;
        public PestanaOpciones PestanaActual => pestanaActual;
        public bool EscuchandoReasignacion => escuchando;
        public bool TieneAvisoConflictoVisible => cajaConflicto && cajaConflicto.activeSelf;
        public string TextoConflictoActual => textoConflicto ? textoConflicto.text : string.Empty;
        public UnityEngine.UI.Button BotonVolver => btnVolver;
        public UnityEngine.UI.Button BotonRestablecer => btnRestablecer;

        public PantallaOpciones(Transform padre, Action volver)
        {
            alVolver = volver;

            raiz = new GameObject("PantallaOpciones");
            raiz.transform.SetParent(padre, false);
            var rtRaiz = raiz.AddComponent<RectTransform>();
            rtRaiz.anchorMin = Vector2.zero;
            rtRaiz.anchorMax = Vector2.one;
            rtRaiz.offsetMin = Vector2.zero;
            rtRaiz.offsetMax = Vector2.zero;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(raiz.transform, "HojaOpciones", new Vector2(1280f, 836f));
            var rtHoja = hojaGo.GetComponent<RectTransform>();
            rtHoja.anchorMin = new Vector2(0.5f, 0.5f);
            rtHoja.anchorMax = new Vector2(0.5f, 0.5f);
            rtHoja.anchoredPosition = Vector2.zero;
            hoja = hojaGo.GetComponent<UnityEngine.UI.Image>();

            var vl = hojaGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(56, 56, 30, 26);
            vl.spacing = 10f;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            titulo = EstiloPapelTinta.CrearTexto(hojaGo.transform, "TituloOpciones", string.Empty, 34, RolTexto.Cabecera, FontStyle.Bold, TextAnchor.MiddleLeft, 48f);
            EstiloPapelTinta.CrearSeparador(hojaGo.transform);

            // Barra superior de pestañas con subrayado de tinta en la pestaña activa.
            var barraTabs = new GameObject("BarraPestanas");
            barraTabs.transform.SetParent(hojaGo.transform, false);
            var leTabs = barraTabs.AddComponent<UnityEngine.UI.LayoutElement>();
            leTabs.minHeight = 64f;
            leTabs.preferredHeight = 64f;
            var hlTabs = barraTabs.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlTabs.spacing = 24f;
            hlTabs.childControlWidth = true;
            hlTabs.childControlHeight = true;
            hlTabs.childForceExpandWidth = true;
            hlTabs.childForceExpandHeight = true;

            for (int i = 0; i < 3; i++)
            {
                PestanaOpciones p = (PestanaOpciones)i;
                botonesPestana[i] = EstiloPapelTinta.CrearBoton(
                    barraTabs.transform,
                    "Pestana_" + p,
                    string.Empty,
                    out textosPestana[i],
                    () => AbrirPestana(p),
                    alto: 54f,
                    tamanoBase: 25,
                    alineacion: TextAnchor.MiddleCenter);
            }

            // Contenedor flexible central que ocupa el espacio exacto entre pestañas y pie.
            var contenido = new GameObject("ContenidoOpciones");
            contenido.transform.SetParent(hojaGo.transform, false);
            var leCont = contenido.AddComponent<UnityEngine.UI.LayoutElement>();
            leCont.flexibleHeight = 1f;
            leCont.minHeight = 460f;

            panelesPestana[0] = ConstruirPestanaGeneral(contenido.transform);
            panelesPestana[1] = ConstruirPestanaSonido(contenido.transform);
            panelesPestana[2] = ConstruirPestanaControles(contenido.transform);

            // Pie fijo con botón Volver siempre visible dentro de la hoja.
            EstiloPapelTinta.CrearSeparador(hojaGo.transform);
            var pie = new GameObject("PieOpciones");
            pie.transform.SetParent(hojaGo.transform, false);
            var lePie = pie.AddComponent<UnityEngine.UI.LayoutElement>();
            lePie.minHeight = 64f;
            lePie.preferredHeight = 64f;
            var hlPie = pie.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlPie.spacing = 16f;
            hlPie.childAlignment = TextAnchor.MiddleRight;
            hlPie.childControlWidth = true;
            hlPie.childControlHeight = true;
            hlPie.childForceExpandWidth = false;
            hlPie.childForceExpandHeight = true;

            btnVolver = EstiloPapelTinta.CrearBoton(pie.transform, "BotonVolverOpciones", string.Empty, out textoVolver, () =>
            {
                CancelarEscucha();
                alVolver?.Invoke();
            }, alto: 54f, tamanoBase: 25, alineacion: TextAnchor.MiddleCenter);
            var leVolver = btnVolver.GetComponent<UnityEngine.UI.LayoutElement>();
            leVolver.minWidth = 220f;
            leVolver.preferredWidth = 220f;

            raiz.SetActive(false);
        }

        public void Mostrar(PestanaOpciones pestana = PestanaOpciones.General)
        {
            CancelarEscucha();
            raiz.SetActive(true);
            AbrirPestana(pestana);
        }

        public void Ocultar()
        {
            CancelarEscucha();
            raiz.SetActive(false);
        }

        public void AbrirPestana(PestanaOpciones pestana)
        {
            CancelarEscucha();
            pestanaActual = pestana;
            for (int i = 0; i < panelesPestana.Length; i++)
                if (panelesPestana[i]) panelesPestana[i].SetActive(i == (int)pestana);

            if (pestana == PestanaOpciones.General && contenidoGeneral)
                contenidoGeneral.anchoredPosition = Vector2.zero;
            if (pestana == PestanaOpciones.Controles && contenidoControles)
                contenidoControles.anchoredPosition = Vector2.zero;

            Refrescar();
            SeleccionarPrimeroDePestana();
        }

        public UnityEngine.UI.Selectable ObtenerControlInicial()
        {
            return pestanaActual switch
            {
                PestanaOpciones.Sonido => btnVolGeneral,
                PestanaOpciones.Controles => filasControles.Count > 0 ? filasControles[0].BotonTeclado : btnRestablecer,
                _ => btnIdioma,
            };
        }

        public void SeleccionarPrimeroDePestana()
        {
            UnityEngine.UI.Selectable inicial = ObtenerControlInicial();
            if (inicial && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(inicial.gameObject);
            EstiloPapelTinta.RefrescarTodoEn(raiz.transform);
        }

        public void IniciarEscucha(AccionControl accion, DispositivoControl dispositivo)
        {
            if (!MapaDeControles.EsReasignableEn(accion, dispositivo)) return;
            // Sin mando conectado, evita quedar atrapado esperando un botón inexistente.
            if (dispositivo == DispositivoControl.Mando && Gamepad.current == null) return;
            escuchando = true;
            accionEscuchada = accion;
            dispositivoEscuchado = dispositivo;
            fotogramaInicioEscucha = Time.frameCount;
            Refrescar();
        }

        public void CancelarEscucha()
        {
            if (!escuchando) return;
            escuchando = false;
            Refrescar();
        }

        public void ActualizarEscucha()
        {
            if (!escuchando || Time.frameCount <= fotogramaInicioEscucha) return;

            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                CancelarEscucha();
                return;
            }

            if (dispositivoEscuchado == DispositivoControl.Teclado)
            {
                Keyboard kb = Keyboard.current;
                if (kb == null)
                {
                    CancelarEscucha();
                    return;
                }
                if (kb.escapeKey.wasPressedThisFrame &&
                    accionEscuchada != AccionControl.Pausa &&
                    accionEscuchada != AccionControl.SalirCuadro)
                {
                    CancelarEscucha();
                    return;
                }
                for (int i = 0; i < kb.allKeys.Count; i++)
                {
                    KeyControl tecla = kb.allKeys[i];
                    if (tecla == null || !tecla.wasPressedThisFrame) continue;
                    AplicarNuevaRuta("<Keyboard>/" + tecla.name);
                    return;
                }
            }
            else
            {
                if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    CancelarEscucha();
                    return;
                }
                Gamepad pad = Gamepad.current;
                if (pad == null)
                {
                    CancelarEscucha();
                    return;
                }
                ButtonControl[] candidatos =
                {
                    pad.buttonSouth, pad.buttonEast, pad.buttonWest, pad.buttonNorth,
                    pad.leftShoulder, pad.rightShoulder, pad.leftTrigger, pad.rightTrigger,
                    pad.startButton, pad.selectButton,
                };
                for (int i = 0; i < candidatos.Length; i++)
                {
                    if (candidatos[i] == null || !candidatos[i].wasPressedThisFrame) continue;
                    AplicarNuevaRuta("<Gamepad>/" + candidatos[i].name);
                    return;
                }
            }
        }

        public ResultadoReasignacion AplicarReasignacionDirecta(AccionControl accion, DispositivoControl dispositivo, string ruta)
        {
            escuchando = false;
            ResultadoReasignacion res = OpcionesDelJuego.ReasignarControl(accion, dispositivo, ruta);
            ActualizarMensajeConflicto(res);
            Refrescar();
            return res;
        }

        public void Refrescar()
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            float esc = OpcionesDelJuego.EscalaTexto;
            if (hoja) hoja.color = EstiloPapelTinta.PapelBase(alto);

            titulo.text = TextosDelJuego.Obtener("opciones.titulo");
            textosPestana[0].text = TextosDelJuego.Obtener("opciones.pestana.general");
            textosPestana[1].text = TextosDelJuego.Obtener("opciones.pestana.sonido");
            textosPestana[2].text = TextosDelJuego.Obtener("opciones.pestana.controles");
            textoVolver.text = TextosDelJuego.Obtener("comun.volver");

            // Marca explícitamente cuál de las tres pestañas está activa.
            for (int i = 0; i < 3; i++)
                botonesPestana[i]?.GetComponent<FocoDeTinta>()?.FijarPestanaActiva(i == (int)pestanaActual);

            // General
            lblIdioma.text = TextosDelJuego.Obtener("opciones.idioma");
            valIdioma.text = TextosDelJuego.Obtener("opciones.idioma." + TextosDelJuego.Codigo(OpcionesDelJuego.Idioma));

            lblTrazar.text = TextosDelJuego.Obtener("opciones.trazar");
            valTrazar.text = TextosDelJuego.Obtener(OpcionesDelJuego.AlternarTrazado ? "opciones.trazar.alternar" : "opciones.trazar.mantener");

            lblGuia.text = TextosDelJuego.Obtener("opciones.guia");
            valGuia.text = TextosDelJuego.Obtener(OpcionesDelJuego.Guia ? "comun.si" : "comun.no");

            lblReducir.text = TextosDelJuego.Obtener("opciones.reducir_movimiento");
            valReducir.text = TextosDelJuego.Obtener(OpcionesDelJuego.ReducirMovimiento ? "comun.si" : "comun.no");

            lblLetra.text = TextosDelJuego.Obtener("opciones.tamano_letra");
            valLetra.text = TextosDelJuego.Obtener("opciones.tamano_letra." + (int)OpcionesDelJuego.TamanoDeLetra);

            lblContraste.text = TextosDelJuego.Obtener("opciones.contraste");
            valContraste.text = TextosDelJuego.Obtener("opciones.contraste." + (int)OpcionesDelJuego.Contraste);

            lblPantalla.text = TextosDelJuego.Obtener("opciones.pantalla");
            valPantalla.text = TextosDelJuego.Obtener(OpcionesDelJuego.PantallaCompleta ? "opciones.pantalla.completa" : "opciones.pantalla.ventana");

            lblResolucion.text = TextosDelJuego.Obtener("opciones.resolucion");
            valResolucion.text = $"{OpcionesDelJuego.AnchoResolucion} x {OpcionesDelJuego.AltoResolucion}";

            // Sonido
            lblVolGeneral.text = TextosDelJuego.Obtener("opciones.vol_general");
            valVolGeneral.text = FormatearPorcentaje(OpcionesDelJuego.VolumenGeneral);

            lblVolMusica.text = TextosDelJuego.Obtener("opciones.vol_musica");
            valVolMusica.text = FormatearPorcentaje(OpcionesDelJuego.VolumenMusica);

            lblVolAmbiente.text = TextosDelJuego.Obtener("opciones.vol_ambiente");
            valVolAmbiente.text = FormatearPorcentaje(OpcionesDelJuego.VolumenAmbiente);

            lblVolVoces.text = TextosDelJuego.Obtener("opciones.vol_voces");
            valVolVoces.text = FormatearPorcentaje(OpcionesDelJuego.VolumenVoces);

            lblVolSimulacro.text = TextosDelJuego.Obtener("opciones.vol_simulacro");
            valVolSimulacro.text = FormatearPorcentaje(OpcionesDelJuego.VolumenSimulacro);

            lblAvisoVisual.text = TextosDelJuego.Obtener("opciones.aviso_visual");
            valAvisoVisual.text = TextosDelJuego.Obtener(OpcionesDelJuego.AvisoVisualSimulacro ? "comun.si" : "comun.no");

            // Controles
            cabeceraTeclado.text = TextosDelJuego.Obtener("controles.teclado");
            cabeceraMando.text = TextosDelJuego.Obtener("controles.mando");
            textoRestablecer.text = TextosDelJuego.Obtener("controles.restablecer");

            MapaDeControles mapa = OpcionesDelJuego.Controles;
            float altoFilaControl = Mathf.Round(52f * Mathf.Lerp(1f, esc, 0.45f));
            for (int i = 0; i < filasControles.Count; i++)
            {
                FilaControlUi f = filasControles[i];
                if (f.LayoutFila)
                {
                    f.LayoutFila.minHeight = altoFilaControl;
                    f.LayoutFila.preferredHeight = altoFilaControl;
                }
                f.EtiquetaAccion.text = TextosDelJuego.Obtener(MapaDeControles.ClaveTextoDeAccion(f.Accion));

                bool espTec = escuchando && accionEscuchada == f.Accion && dispositivoEscuchado == DispositivoControl.Teclado;
                f.TextoTeclado.text = espTec
                    ? TextosDelJuego.Obtener("controles.esperando_tecla")
                    : MapaDeControles.EtiquetaControl(mapa.ObtenerRuta(f.Accion, DispositivoControl.Teclado));

                bool espMan = escuchando && accionEscuchada == f.Accion && dispositivoEscuchado == DispositivoControl.Mando;
                f.TextoMando.text = espMan
                    ? TextosDelJuego.Obtener("controles.esperando_mando")
                    : MapaDeControles.EtiquetaControl(mapa.ObtenerRuta(f.Accion, DispositivoControl.Mando));
            }

            RefrescarBannerConflicto(alto);
            CablearNavegacionPestanaActual();
            EstiloPapelTinta.RefrescarTodoEn(raiz.transform);
            Canvas.ForceUpdateCanvases();
            if (contenidoGeneral) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(contenidoGeneral);
            if (contenidoControles) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(contenidoControles);
        }

        void AplicarNuevaRuta(string ruta)
        {
            escuchando = false;
            ResultadoReasignacion res = OpcionesDelJuego.ReasignarControl(accionEscuchada, dispositivoEscuchado, ruta);
            ActualizarMensajeConflicto(res);
            Refrescar();
        }

        void ActualizarMensajeConflicto(ResultadoReasignacion res)
        {
            if (res.TieneConflicto)
            {
                tieneParConflicto = true;
                conflictoA = res.Accion;
                conflictoB = res.AccionEnConflicto;
                conflictoDisp = res.Dispositivo;
            }
            else if (OpcionesDelJuego.Controles.TieneAlgunConflicto(out AccionControl a, out AccionControl b, out DispositivoControl disp))
            {
                tieneParConflicto = true;
                conflictoA = a;
                conflictoB = b;
                conflictoDisp = disp;
            }
            else
            {
                tieneParConflicto = false;
            }
        }

        void RefrescarBannerConflicto(bool alto)
        {
            if (!cajaConflicto) return;

            // Si ya no existe ningún conflicto real (por ejemplo tras RestablecerControles), limpia siempre el aviso.
            if (!OpcionesDelJuego.Controles.TieneAlgunConflicto(out AccionControl a, out AccionControl b, out DispositivoControl disp))
            {
                tieneParConflicto = false;
                cajaConflicto.SetActive(false);
                return;
            }

            // Si el par guardado sigue en conflicto, lo usa; si no, toma el detectado. Siempre formatea en el idioma actual.
            AccionControl mA = a, mB = b;
            DispositivoControl mDisp = disp;
            if (tieneParConflicto &&
                OpcionesDelJuego.Controles.BuscarConflicto(conflictoA, conflictoDisp, OpcionesDelJuego.Controles.ObtenerRuta(conflictoA, conflictoDisp), out AccionControl actualB) &&
                actualB == conflictoB)
            {
                mA = conflictoA;
                mB = conflictoB;
                mDisp = conflictoDisp;
            }

            string nombreA = TextosDelJuego.Obtener(MapaDeControles.ClaveTextoDeAccion(mA));
            string nombreB = TextosDelJuego.Obtener(MapaDeControles.ClaveTextoDeAccion(mB));
            string tecla = MapaDeControles.EtiquetaControl(OpcionesDelJuego.Controles.ObtenerRuta(mA, mDisp));

            cajaConflicto.SetActive(true);
            fondoConflicto.color = EstiloPapelTinta.AvisoConflictoFondo(alto);
            textoConflicto.color = EstiloPapelTinta.AvisoConflictoTinta(alto);
            textoConflicto.text = TextosDelJuego.Formatear("controles.conflicto", nombreA, nombreB, tecla);
        }

        GameObject ConstruirPestanaGeneral(Transform padre)
        {
            GameObject p = CrearContenedorPestana(padre, "PestanaGeneral", 0f);
            CrearListaDesplazable(p.transform, "ListaGeneral", 8f, out scrollGeneral, out viewportGeneral, out contenidoGeneral);

            btnIdioma = CrearFilaGeneral("Opt_Idioma", out lblIdioma, out valIdioma, paso =>
            {
                int next = ((int)OpcionesDelJuego.Idioma + paso + 3) % 3;
                OpcionesDelJuego.FijarIdioma((IdiomaJuego)next);
                Refrescar();
            });

            btnTrazar = CrearFilaGeneral("Opt_Trazar", out lblTrazar, out valTrazar, _ =>
            {
                OpcionesDelJuego.FijarAlternarTrazado(!OpcionesDelJuego.AlternarTrazado);
                Refrescar();
            });

            btnGuia = CrearFilaGeneral("Opt_Guia", out lblGuia, out valGuia, _ =>
            {
                OpcionesDelJuego.FijarGuia(!OpcionesDelJuego.Guia);
                Refrescar();
            });

            btnReducir = CrearFilaGeneral("Opt_ReducirMovimiento", out lblReducir, out valReducir, _ =>
            {
                OpcionesDelJuego.FijarReducirMovimiento(!OpcionesDelJuego.ReducirMovimiento);
                Refrescar();
            });

            btnLetra = CrearFilaGeneral("Opt_TamanoLetra", out lblLetra, out valLetra, paso =>
            {
                int next = ((int)OpcionesDelJuego.TamanoDeLetra + paso + 3) % 3;
                OpcionesDelJuego.FijarTamanoLetra((TamanoLetra)next);
                Refrescar();
            });

            btnContraste = CrearFilaGeneral("Opt_Contraste", out lblContraste, out valContraste, _ =>
            {
                ContrasteDeTinta next = OpcionesDelJuego.Contraste == ContrasteDeTinta.Normal
                    ? ContrasteDeTinta.Alto
                    : ContrasteDeTinta.Normal;
                OpcionesDelJuego.FijarContrasteDeTinta(next);
                Refrescar();
            });

            btnPantalla = CrearFilaGeneral("Opt_Pantalla", out lblPantalla, out valPantalla, _ =>
            {
                OpcionesDelJuego.FijarPantalla(!OpcionesDelJuego.PantallaCompleta, OpcionesDelJuego.AnchoResolucion, OpcionesDelJuego.AltoResolucion);
                Refrescar();
            });

            btnResolucion = CrearFilaGeneral("Opt_Resolucion", out lblResolucion, out valResolucion, paso =>
            {
                List<(int ancho, int alto)> lista = OpcionesDelJuego.ResolucionesDisponibles();
                if (lista.Count == 0) return;
                int actual = lista.FindIndex(r => r.ancho == OpcionesDelJuego.AnchoResolucion && r.alto == OpcionesDelJuego.AltoResolucion);
                int idx = actual < 0 ? 0 : (actual + paso + lista.Count) % lista.Count;
                OpcionesDelJuego.FijarPantalla(OpcionesDelJuego.PantallaCompleta, lista[idx].ancho, lista[idx].alto);
                Refrescar();
            });

            return p;
        }

        UnityEngine.UI.Button CrearFilaGeneral(
            string nombre, out UnityEngine.UI.Text lbl, out UnityEngine.UI.Text val, Action<int> ajustar)
        {
            UnityEngine.UI.Button btn = EstiloPapelTinta.CrearFilaValor(contenidoGeneral, nombre, out lbl, out val, ajustar, alto: 54f, tamanoBase: 24);
            FocoDeTinta foco = btn.GetComponent<FocoDeTinta>();
            if (foco) foco.AlRecibirFoco += rt => DesplazarHaciaObjetivo(viewportGeneral, contenidoGeneral, rt);
            return btn;
        }

        GameObject ConstruirPestanaSonido(Transform padre)
        {
            GameObject p = CrearContenedorPestana(padre, "PestanaSonido", 12f);

            btnVolGeneral = EstiloPapelTinta.CrearFilaValor(p.transform, "Opt_VolGeneral", out lblVolGeneral, out valVolGeneral, paso =>
            {
                float v = PasoVolumen(OpcionesDelJuego.VolumenGeneral, paso);
                OpcionesDelJuego.FijarVolumenes(v, OpcionesDelJuego.VolumenAmbiente, OpcionesDelJuego.VolumenVoces, OpcionesDelJuego.VolumenSimulacro);
                Refrescar();
            }, alto: 56f, tamanoBase: 24);

            btnVolMusica = EstiloPapelTinta.CrearFilaValor(p.transform, "Opt_VolMusica", out lblVolMusica, out valVolMusica, paso =>
            {
                OpcionesDelJuego.FijarVolumenMusica(PasoVolumen(OpcionesDelJuego.VolumenMusica, paso));
                Refrescar();
            }, alto: 56f, tamanoBase: 24);

            btnVolAmbiente = EstiloPapelTinta.CrearFilaValor(p.transform, "Opt_VolAmbiente", out lblVolAmbiente, out valVolAmbiente, paso =>
            {
                float v = PasoVolumen(OpcionesDelJuego.VolumenAmbiente, paso);
                OpcionesDelJuego.FijarVolumenes(OpcionesDelJuego.VolumenGeneral, v, OpcionesDelJuego.VolumenVoces, OpcionesDelJuego.VolumenSimulacro);
                Refrescar();
            }, alto: 56f, tamanoBase: 24);

            btnVolVoces = EstiloPapelTinta.CrearFilaValor(p.transform, "Opt_VolVoces", out lblVolVoces, out valVolVoces, paso =>
            {
                float v = PasoVolumen(OpcionesDelJuego.VolumenVoces, paso);
                OpcionesDelJuego.FijarVolumenes(OpcionesDelJuego.VolumenGeneral, OpcionesDelJuego.VolumenAmbiente, v, OpcionesDelJuego.VolumenSimulacro);
                Refrescar();
            }, alto: 56f, tamanoBase: 24);

            btnVolSimulacro = EstiloPapelTinta.CrearFilaValor(p.transform, "Opt_VolSimulacro", out lblVolSimulacro, out valVolSimulacro, paso =>
            {
                float v = PasoVolumen(OpcionesDelJuego.VolumenSimulacro, paso);
                OpcionesDelJuego.FijarVolumenes(OpcionesDelJuego.VolumenGeneral, OpcionesDelJuego.VolumenAmbiente, OpcionesDelJuego.VolumenVoces, v);
                Refrescar();
            }, alto: 56f, tamanoBase: 24);

            btnAvisoVisual = EstiloPapelTinta.CrearFilaValor(p.transform, "Opt_AvisoVisual", out lblAvisoVisual, out valAvisoVisual, _ =>
            {
                OpcionesDelJuego.FijarAvisoVisualSimulacro(!OpcionesDelJuego.AvisoVisualSimulacro);
                Refrescar();
            }, alto: 56f, tamanoBase: 24);

            return p;
        }

        GameObject ConstruirPestanaControles(Transform padre)
        {
            GameObject p = CrearContenedorPestana(padre, "PestanaControles", 8f);

            // Cabecera fija de columnas: permanece visible mientras la lista se desplaza con el foco.
            var cab = new GameObject("CabeceraControles");
            cab.transform.SetParent(p.transform, false);
            cabeceraControlesRect = cab.AddComponent<RectTransform>();
            var leCab = cab.AddComponent<UnityEngine.UI.LayoutElement>();
            leCab.minHeight = 40f;
            leCab.preferredHeight = 40f;
            var hlCab = cab.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlCab.spacing = 16f;
            hlCab.childControlWidth = true;
            hlCab.childControlHeight = true;
            hlCab.childForceExpandWidth = true;
            hlCab.childForceExpandHeight = true;

            UnityEngine.UI.Text hueco = EstiloPapelTinta.CrearTexto(cab.transform, "ColAccion", string.Empty, 24, RolTexto.Secundario, FontStyle.Bold, TextAnchor.MiddleLeft, 36f);
            hueco.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1.6f;
            cabeceraTeclado = EstiloPapelTinta.CrearTexto(cab.transform, "ColTeclado", string.Empty, 24, RolTexto.Secundario, FontStyle.Bold, TextAnchor.MiddleCenter, 36f);
            cabeceraTeclado.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 0.85f;
            cabeceraMando = EstiloPapelTinta.CrearTexto(cab.transform, "ColMando", string.Empty, 24, RolTexto.Secundario, FontStyle.Bold, TextAnchor.MiddleCenter, 36f);
            cabeceraMando.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 0.85f;

            // Área desplazable con máscara de recorte: nada sale jamás de la hoja.
            CrearListaDesplazable(p.transform, "ListaControles", 4f, out scrollControles, out viewportControles, out contenidoControles);

            IReadOnlyList<AccionControl> acciones = MapaDeControles.Acciones;
            for (int i = 0; i < acciones.Count; i++)
            {
                AccionControl acc = acciones[i];
                var filaGo = new GameObject("FilaControl_" + acc);
                filaGo.transform.SetParent(contenidoControles, false);
                var filaRt = filaGo.AddComponent<RectTransform>();
                var leFila = filaGo.AddComponent<UnityEngine.UI.LayoutElement>();
                leFila.minHeight = 52f;
                leFila.preferredHeight = 52f;
                var hl = filaGo.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hl.spacing = 16f;
                hl.childControlWidth = true;
                hl.childControlHeight = true;
                hl.childForceExpandWidth = true;
                hl.childForceExpandHeight = true;

                UnityEngine.UI.Text lbl = EstiloPapelTinta.CrearTexto(filaGo.transform, "Accion", string.Empty, 24, RolTexto.Cuerpo, FontStyle.Normal, TextAnchor.MiddleLeft, 48f);
                lbl.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1.6f;

                UnityEngine.UI.Button bTec = EstiloPapelTinta.CrearBoton(
                    filaGo.transform, "Teclado_" + acc, string.Empty, out UnityEngine.UI.Text tTec,
                    () => IniciarEscucha(acc, DispositivoControl.Teclado),
                    alto: 48f, tamanoBase: 24, alineacion: TextAnchor.MiddleCenter, compacto: true);
                bTec.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 0.85f;
                bTec.GetComponent<FocoDeTinta>().AlRecibirFoco += _ => DesplazarHaciaObjetivo(viewportControles, contenidoControles, filaRt);

                UnityEngine.UI.Button bMan = EstiloPapelTinta.CrearBoton(
                    filaGo.transform, "Mando_" + acc, string.Empty, out UnityEngine.UI.Text tMan,
                    () => IniciarEscucha(acc, DispositivoControl.Mando),
                    alto: 48f, tamanoBase: 24, alineacion: TextAnchor.MiddleCenter, compacto: true);
                bMan.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 0.85f;
                bMan.interactable = MapaDeControles.EsReasignableEn(acc, DispositivoControl.Mando);
                bMan.GetComponent<FocoDeTinta>().AlRecibirFoco += _ => DesplazarHaciaObjetivo(viewportControles, contenidoControles, filaRt);

                filasControles.Add(new FilaControlUi
                {
                    Accion = acc,
                    FilaRect = filaRt,
                    LayoutFila = leFila,
                    EtiquetaAccion = lbl,
                    BotonTeclado = bTec,
                    TextoTeclado = tTec,
                    BotonMando = bMan,
                    TextoMando = tMan,
                });
            }

            // Aviso de conflicto fijo bajo la lista (aguada cálida sin borde de caja).
            cajaConflicto = new GameObject("AvisoConflicto");
            cajaConflicto.transform.SetParent(p.transform, false);
            var leConf = cajaConflicto.AddComponent<UnityEngine.UI.LayoutElement>();
            leConf.minHeight = 54f;
            leConf.preferredHeight = 54f;
            fondoConflicto = cajaConflicto.AddComponent<UnityEngine.UI.Image>();
            fondoConflicto.sprite = EstiloPapelTinta.SpriteAguadaFoco();
            fondoConflicto.raycastTarget = false;

            textoConflicto = EstiloPapelTinta.CrearTexto(cajaConflicto.transform, "TextoConflicto", string.Empty, 24, RolTexto.Cuerpo, FontStyle.Bold, TextAnchor.MiddleCenter, 42f, colorPropio: true);
            var rtConfTxt = textoConflicto.GetComponent<RectTransform>();
            rtConfTxt.anchorMin = Vector2.zero;
            rtConfTxt.anchorMax = Vector2.one;
            rtConfTxt.offsetMin = new Vector2(14f, 2f);
            rtConfTxt.offsetMax = new Vector2(-14f, -2f);
            cajaConflicto.SetActive(false);

            btnRestablecer = EstiloPapelTinta.CrearBoton(p.transform, "BotonRestablecerControles", string.Empty, out textoRestablecer, () =>
            {
                CancelarEscucha();
                OpcionesDelJuego.RestablecerControles();
                tieneParConflicto = false;
                Refrescar();
            }, alto: 54f, tamanoBase: 24, alineacion: TextAnchor.MiddleCenter);

            return p;
        }

        static void CrearListaDesplazable(
            Transform padre, string nombre, float espacio,
            out UnityEngine.UI.ScrollRect scroll,
            out RectTransform viewport,
            out RectTransform contenido)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            le.flexibleHeight = 1f;
            le.minHeight = 220f;

            var vpGo = new GameObject("Viewport");
            vpGo.transform.SetParent(go.transform, false);
            viewport = vpGo.AddComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            vpGo.AddComponent<UnityEngine.UI.RectMask2D>();

            var contGo = new GameObject("Contenido");
            contGo.transform.SetParent(vpGo.transform, false);
            contenido = contGo.AddComponent<RectTransform>();
            contenido.anchorMin = new Vector2(0f, 1f);
            contenido.anchorMax = new Vector2(1f, 1f);
            contenido.pivot = new Vector2(0.5f, 1f);
            contenido.anchoredPosition = Vector2.zero;
            contenido.sizeDelta = Vector2.zero;

            var vl = contGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.spacing = espacio;
            vl.padding = new RectOffset(0, 0, 4, 8);
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            var fitter = contGo.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;

            scroll = go.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = contenido;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;
        }

        static void DesplazarHaciaObjetivo(RectTransform viewport, RectTransform contenido, RectTransform objetivo)
        {
            if (!viewport || !contenido || !objetivo) return;
            Canvas.ForceUpdateCanvases();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(contenido);

            float altoViewport = viewport.rect.height;
            float altoContenido = contenido.rect.height;
            if (altoContenido <= altoViewport + 1f)
            {
                contenido.anchoredPosition = Vector2.zero;
                return;
            }

            Bounds limitesObjetivo = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, objetivo);
            float arribaViewport = viewport.rect.yMax - 6f;
            float abajoViewport = viewport.rect.yMin + 6f;

            float desplazamiento = contenido.anchoredPosition.y;
            if (limitesObjetivo.max.y > arribaViewport)
                desplazamiento -= (limitesObjetivo.max.y - arribaViewport);
            else if (limitesObjetivo.min.y < abajoViewport)
                desplazamiento += (abajoViewport - limitesObjetivo.min.y);

            float maxDespl = Mathf.Max(0f, altoContenido - altoViewport);
            contenido.anchoredPosition = new Vector2(0f, Mathf.Clamp(desplazamiento, 0f, maxDespl));
        }

        void CablearNavegacionPestanaActual()
        {
            for (int i = 0; i < 3; i++)
            {
                UnityEngine.UI.Navigation nav = botonesPestana[i].navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnLeft = botonesPestana[(i + 2) % 3];
                nav.selectOnRight = botonesPestana[(i + 1) % 3];
                nav.selectOnDown = ObtenerControlInicial();
                nav.selectOnUp = btnVolver;
                botonesPestana[i].navigation = nav;
            }

            if (pestanaActual == PestanaOpciones.General)
            {
                var lista = new UnityEngine.UI.Selectable[]
                {
                    botonesPestana[0], btnIdioma, btnTrazar, btnGuia, btnReducir, btnLetra, btnContraste, btnPantalla, btnResolucion, btnVolver,
                };
                CablearListaConPestanas(lista, 0);
            }
            else if (pestanaActual == PestanaOpciones.Sonido)
            {
                var lista = new UnityEngine.UI.Selectable[]
                {
                    botonesPestana[1], btnVolGeneral, btnVolMusica, btnVolAmbiente, btnVolVoces, btnVolSimulacro, btnAvisoVisual, btnVolver,
                };
                CablearListaConPestanas(lista, 1);
            }
            else
            {
                int n = filasControles.Count;
                for (int i = 0; i < n; i++)
                {
                    UnityEngine.UI.Button tec = filasControles[i].BotonTeclado;
                    UnityEngine.UI.Button man = filasControles[i].BotonMando;
                    UnityEngine.UI.Selectable arribaTec = i == 0 ? botonesPestana[2] : filasControles[i - 1].BotonTeclado;
                    UnityEngine.UI.Selectable abajoTec = i == n - 1 ? btnRestablecer : filasControles[i + 1].BotonTeclado;

                    var navTec = tec.navigation;
                    navTec.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                    navTec.selectOnUp = arribaTec;
                    navTec.selectOnDown = abajoTec;
                    navTec.selectOnRight = man.interactable ? man : null;
                    navTec.selectOnLeft = null;
                    tec.navigation = navTec;

                    if (man.interactable)
                    {
                        var navMan = man.navigation;
                        navMan.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                        navMan.selectOnLeft = tec;
                        navMan.selectOnRight = null;
                        navMan.selectOnUp = BuscarMandoInteractivo(i - 1, -1) ?? botonesPestana[2];
                        navMan.selectOnDown = BuscarMandoInteractivo(i + 1, 1) ?? btnRestablecer;
                        man.navigation = navMan;
                    }
                }

                var navRest = btnRestablecer.navigation;
                navRest.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                navRest.selectOnUp = n > 0 ? filasControles[n - 1].BotonTeclado : botonesPestana[2];
                navRest.selectOnDown = btnVolver;
                btnRestablecer.navigation = navRest;

                var navVol = btnVolver.navigation;
                navVol.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                navVol.selectOnUp = btnRestablecer;
                navVol.selectOnDown = botonesPestana[2];
                btnVolver.navigation = navVol;
            }
        }

        UnityEngine.UI.Selectable BuscarMandoInteractivo(int inicio, int paso)
        {
            for (int i = inicio; i >= 0 && i < filasControles.Count; i += paso)
                if (filasControles[i].BotonMando.interactable)
                    return filasControles[i].BotonMando;
            return null;
        }

        void CablearListaConPestanas(UnityEngine.UI.Selectable[] lista, int idxPestana)
        {
            for (int i = 1; i < lista.Length; i++)
            {
                UnityEngine.UI.Navigation nav = lista[i].navigation;
                nav.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                nav.selectOnUp = lista[i - 1];
                nav.selectOnDown = i + 1 < lista.Length ? lista[i + 1] : botonesPestana[idxPestana];
                nav.selectOnLeft = null;
                nav.selectOnRight = null;
                lista[i].navigation = nav;
            }
        }

        static GameObject CrearContenedorPestana(Transform padre, string nombre, float espacio)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var vl = go.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.spacing = espacio;
            vl.padding = new RectOffset(0, 0, 6, 4);
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            return go;
        }

        static float PasoVolumen(float actual, int direccion)
        {
            int decimas = Mathf.RoundToInt(actual * 10f) + direccion;
            if (decimas > 10) decimas = 0;
            if (decimas < 0) decimas = 10;
            return decimas * 0.1f;
        }

        static string FormatearPorcentaje(float valor) => Mathf.RoundToInt(Mathf.Clamp01(valor) * 100f) + "%";
    }
}