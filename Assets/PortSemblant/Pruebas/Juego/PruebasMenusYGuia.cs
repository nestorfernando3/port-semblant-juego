using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Todo menú se puede usar solo con el ratón y la guía acompaña desde el muelle hasta el primer letrero rehecho.
    /// </summary>
    public sealed class PruebasMenusYGuia
    {
        InputTestFixture entrada;
        Mouse raton;
        Keyboard teclado;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            OpcionesDelJuego.AplicarPantallaAlSistema = false;
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
        }

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            GuiaInicial.ActivarEnPruebas = false;
            OpcionesDelJuego.AplicarPantallaAlSistema = true;
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            MezcladorDeVolumen.Restablecer();
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
            entrada?.TearDown();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator CadaPantallaSeRecorreSoloConElRaton()
        {
            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            MenuDePartida menu = gestor.Menu;

            // Sin partida guardada, ninguna opción lleva a una pantalla vacía.
            menu.MostrarTitulo();
            yield return null;
            Assert.That(BuscarBoton("BotonMundosVisitados"), Is.Null, "Sin partida no hay mundos que visitar.");
            ComprobarBotones("Título sin partida");
            yield return Capturar("menu-titulo");

            yield return Pulsar("BotonAyuda");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Ayuda));
            ComprobarBotones("Ayuda");
            yield return Capturar("menu-ayuda");
            yield return Pulsar("BotonVolverAyuda");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));

            yield return Pulsar("BotonOpciones");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Opciones));
            foreach (PestanaOpciones p in new[] { PestanaOpciones.Sonido, PestanaOpciones.Controles, PestanaOpciones.General })
            {
                yield return Pulsar("Pestana_" + p);
                Assert.That(menu.OpcionesUi.PestanaActual, Is.EqualTo(p));
                ComprobarBotones("Opciones/" + p);
                yield return Capturar("menu-opciones-" + p);
            }
            Assert.That(OpcionesDelJuego.Guia, Is.True);
            yield return Pulsar("Opt_Guia");
            Assert.That(OpcionesDelJuego.Guia, Is.False);
            yield return Pulsar("Opt_Guia");
            yield return Pulsar("BotonVolverOpciones");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo), "Volver debe responder al ratón en Opciones.");

            yield return Pulsar("BotonCreditos");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Creditos));
            ComprobarBotones("Créditos");
            menu.MostrarTitulo();
            yield return null;

            yield return Pulsar("BotonEmpezarNuevo");
            Assert.That(menu.Abierto, Is.False, "Empezar debe iniciar la partida.");

            gestor.GuardarProgreso();
            menu.AbrirPausa();
            yield return null;
            ComprobarBotones("Pausa");
            yield return Capturar("menu-pausa");
            yield return Pulsar("BotonPausaAyuda");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Ayuda));
            yield return Pulsar("BotonVolverAyuda");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Pausa), "La ayuda abierta desde la pausa vuelve a la pausa.");
            yield return Pulsar("BotonPausaMundos");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Mundos));
            ComprobarBotones("Mundos");
            yield return Pulsar("BotonVolverMundos");
            yield return Pulsar("BotonReanudar");
            Assert.That(menu.Abierto, Is.False);

            menu.MostrarTitulo();
            yield return null;
            ComprobarBotones("Título con partida");
            yield return Pulsar("BotonEmpezarNuevo");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.ConfirmarNuevo));
            ComprobarBotones("Confirmar");
            yield return Pulsar("BotonCancelarNuevo");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator LaGuiaLlevaDelMuelleAlPrimerLetreroRehechoConClics()
        {
            GuiaInicial.ActivarEnPruebas = true;
            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            GuiaInicial guia = gestor.Guia;
            ControladorDeGramatica ctrl = gestor.Controlador;
            yield return null;
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Caminar));
            Assert.That(guia.TextoVisible, Does.Contain("W A S D"));
            yield return Capturar("guia-1-caminar");

            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-cestas");
            ColocarFigura(gestor.Movimiento, new Vector3(0f, 0f, -20f));
            yield return Esperar(3);
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Acercarse));
            yield return Capturar("guia-2-acercarse");

            ColocarFigura(gestor.Movimiento, umbral.Encuadrable.CentroActivacionMundo);
            yield return Esperar(3);
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Encuadrar));
            yield return Capturar("guia-3-encuadrar");

            entrada.Press(teclado.eKey);
            yield return null;
            entrada.Release(teclado.eKey);
            yield return Esperar(60);
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Cosa));
            yield return Capturar("guia-4-cosa");

            // Un clic en el letrero deja la línea en la mano y otro clic la ata a la cosa, sin arrastrar.
            yield return ClicEnPunto(ctrl, "umbral-cestas", false);
            Assert.That(ctrl.EstaTrazando, Is.True, "Un toque corto debe dejar la línea en la mano.");
            yield return ClicEnPunto(ctrl, "gaviotas-del-mar", false);
            Assert.That(gestor.Gramatica.Vinculos.Count, Is.EqualTo(1));
            yield return null;
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Persona));
            yield return Capturar("guia-5-persona");

            yield return ClicEnPunto(ctrl, "gaviotas-del-mar", false);
            yield return ClicEnPunto(ctrl, "quien-recoge-cestas", false);
            yield return null;
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Forma));
            yield return Capturar("guia-6-forma");

            yield return ClicEnPunto(ctrl, "gaviota", true);
            yield return null;
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Soltar));
            yield return Capturar("guia-7-soltar");

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 40 && gestor.Camara.EstaEncuadrando; i++) yield return null;
            entrada.Release(teclado.wKey);
            yield return null;
            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Aviso));
            Assert.That(OpcionesDelJuego.GuiaAprendido & 1, Is.EqualTo(1));
            yield return Capturar("guia-8-rehecho");

            // La absorción siempre dice qué faltó, también cuando el verbo ya se aprendió.
            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            ColocarFigura(gestor.Movimiento, seco.Encuadrable.CentroActivacionMundo);
            yield return null;
            gestor.Camara.IntentarEncuadrarSigno(seco.Encuadrable, inmediato: true);
            yield return null;
            ctrl.TrazarPorId("seco", "pescado-seco");
            ctrl.ProponerFormaPorId("pescado-tendido");
            entrada.Press(teclado.wKey);
            for (int i = 0; i < 40 && !ctrl.AbsorcionVisible; i++) yield return null;
            entrada.Release(teclado.wKey);
            yield return null;
            Assert.That(guia.PasoActual, Is.EqualTo(GuiaInicial.Paso.Absorcion));
            Assert.That(guia.TextoVisible, Is.EqualTo(TextosDelJuego.Obtener("guia.falta.persona")));
            yield return Capturar("guia-9-absorcion");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator LosTextosDeAyudaYGuiaCabenEnTodosLosIdiomasYTamanos()
        {
            GuiaInicial.ActivarEnPruebas = true;
            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return null;
            GuiaInicial guia = gestor.Guia;

            foreach (IdiomaJuego idioma in new[] { IdiomaJuego.Espanol, IdiomaJuego.Frances, IdiomaJuego.Ingles })
            {
                foreach (TamanoLetra tamano in new[] { TamanoLetra.Normal, TamanoLetra.Grande, TamanoLetra.MuyGrande })
                {
                    OpcionesDelJuego.FijarIdioma(idioma, guardar: false);
                    OpcionesDelJuego.FijarTamanoLetra(tamano, guardar: false);
                    gestor.Menu.AbrirAyuda();
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    foreach (UnityEngine.UI.Text t in gestor.Menu.HojaActiva.GetComponentsInChildren<UnityEngine.UI.Text>())
                        ComprobarQueCabe(t, t.text, $"{idioma}/{tamano}");
                    gestor.Menu.Cerrar();
                    yield return null;
                    yield return null;
                    Assert.That(guia.Visible, Is.True);
                    foreach (KeyValuePair<string, string> par in TextosDelJuego.ObtenerTabla(idioma))
                        if (par.Key.StartsWith("guia.") && par.Key != "guia.paso" && par.Key != "guia.aviso")
                            ComprobarQueCabe(guia.TextoPrincipal, par.Value.Replace("{0}", "la palanca izquierda"), $"{idioma}/{tamano}");
                    ComprobarQueCabe(guia.TextoSecundario, guia.TextoSecundario.text, $"{idioma}/{tamano}");
                }
            }
        }

        static void ComprobarQueCabe(UnityEngine.UI.Text t, string contenido, string contexto)
        {
            Rect r = t.rectTransform.rect;
            TextGenerationSettings ajustes = t.GetGenerationSettings(new Vector2(r.width, 0f));
            float alto = new TextGenerator().GetPreferredHeight(contenido, ajustes) / t.pixelsPerUnit;
            Assert.That(alto, Is.LessThanOrEqualTo(r.height + 1f), $"«{contenido}» no cabe en {t.name} ({contexto}).");
        }

        // ---- Ratón ----

        static UnityEngine.UI.Button BuscarBoton(string nombre)
        {
            foreach (UnityEngine.UI.Button b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
                if (b.name == nombre) return b;
            return null;
        }

        static Vector2 Centro(Component c)
        {
            var esquinas = new Vector3[4];
            c.GetComponent<RectTransform>().GetWorldCorners(esquinas);
            return (esquinas[0] + esquinas[2]) * 0.5f;
        }

        /// <summary>Todo botón activo tiene tamaño real y recibe el puntero en su centro, salvo que una lista lo recorte.</summary>
        static void ComprobarBotones(string pantalla)
        {
            Canvas.ForceUpdateCanvases();
            foreach (UnityEngine.UI.Button b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            {
                if (!b.interactable) continue;
                Rect r = b.GetComponent<RectTransform>().rect;
                Assert.That(r.width, Is.GreaterThan(80f), $"'{b.name}' no tiene ancho donde pulsar ({pantalla}).");
                Assert.That(r.height, Is.GreaterThan(30f), $"'{b.name}' no tiene alto donde pulsar ({pantalla}).");
                Vector2 centro = Centro(b);
                var recorte = b.GetComponentInParent<UnityEngine.UI.RectMask2D>();
                if (recorte && !RectTransformUtility.RectangleContainsScreenPoint(recorte.rectTransform, centro)) continue;
                Assert.That(BotonEn(centro), Is.EqualTo(b), $"'{b.name}' no recibe el puntero ({pantalla}).");
            }
        }

        static UnityEngine.UI.Button BotonEn(Vector2 posicion)
        {
            var toques = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = posicion }, toques);
            return toques.Count > 0 ? toques[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() : null;
        }

        IEnumerator Pulsar(string nombre)
        {
            UnityEngine.UI.Button b = BuscarBoton(nombre);
            Assert.That(b, Is.Not.Null, $"Falta el botón '{nombre}'.");
            Canvas.ForceUpdateCanvases();
            yield return Clic(Centro(b));
        }

        IEnumerator ClicEnPunto(ControladorDeGramatica ctrl, string id, bool esForma)
        {
            Assert.That(ctrl.ObtenerPosicionEnPantalla(id, esForma, out Vector2 pos), Is.True, $"'{id}' no está en el cuadro.");
            yield return Clic(pos);
        }

        IEnumerator Clic(Vector2 posicion)
        {
            entrada.Set(raton.position, posicion);
            yield return null;
            entrada.Press(raton.leftButton);
            yield return null;
            entrada.Release(raton.leftButton);
            yield return null;
            yield return null;
        }

        // ---- Escena ----

        IEnumerator CargarJuego()
        {
            raton = InputSystem.AddDevice<Mouse>();
            teclado = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("Base");
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            Time.captureFramerate = 30;
            yield return null;
            yield return null;
        }

        static IEnumerator Esperar(int fotogramas)
        {
            for (int i = 0; i < fotogramas; i++) yield return null;
        }

        static void ColocarFigura(MovimientoFigura figura, Vector3 pos)
        {
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            pos.y = 0.05f;
            figura.transform.position = pos;
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        /// <summary>Solo guarda imágenes si existe Capturas/guia; en una pasada normal no escribe nada.</summary>
        static IEnumerator Capturar(string nombre)
        {
            if (!Directory.Exists("Capturas/guia")) yield break;
            yield return Esperar(45);
            yield return PeliculasMarco.GrabarConInterfaz(Object.FindAnyObjectByType<CamaraCompuesta>().GetComponent<Camera>(), "guia/" + nombre);
        }
    }
}
