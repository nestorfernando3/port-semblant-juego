using System;
using System.Collections;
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
    /// Pruebas de juego del marco completo: título sobre el muelle vivo, pausa con Esc y mando sin interferir
    /// con la salida de cuadros, recorrido completo del menú con teclado y con mando, opciones en vivo,
    /// ausencia de desbordamiento en los tres idiomas y tamaños, regreso con cinco, tres y ningún signo,
    /// e imagen final (~12 s de acercamiento) hasta créditos y retorno al título.
    /// </summary>
    public sealed class PruebasMarcoJuego
    {
        InputTestFixture entrada;
        string rutaProgreso;
        string rutaOpciones;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaProgreso = Path.Combine(Path.GetTempPath(), "ps-juego-marco-prog-" + Guid.NewGuid().ToString("N") + ".json");
            rutaOpciones = Path.Combine(Path.GetTempPath(), "ps-juego-marco-opt-" + Guid.NewGuid().ToString("N") + ".json");

            MenuDePartida.AbrirTituloAlIniciarEnPruebas = false;
            OpcionesDelJuego.Almacen.RutaPersonalizada = rutaOpciones;
            OpcionesDelJuego.AplicarPantallaAlSistema = false;
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
        }

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = false;
            OpcionesDelJuego.Almacen.RutaPersonalizada = null;
            OpcionesDelJuego.AplicarPantallaAlSistema = true;
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            MezcladorDeVolumen.Restablecer();
            TextosDelJuego.IdiomaActual = IdiomaJuego.Espanol;
            entrada?.TearDown();

            if (!string.IsNullOrEmpty(rutaProgreso) && File.Exists(rutaProgreso)) File.Delete(rutaProgreso);
            if (!string.IsNullOrEmpty(rutaOpciones) && File.Exists(rutaOpciones)) File.Delete(rutaOpciones);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TituloSobreMuelleYPausaConEscYMandoSinRomperSalidaDeCuadro()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            MenuDePartida.AbrirTituloAlIniciarEnPruebas = true;
            yield return CargarJuego();

            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            MenuDePartida menu = gestor.Menu;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));
            Assert.That(gestor.HoraDelDia.FraccionAmanecer, Is.LessThan(0.1f));

            menu.RefrescarTextosYEstilo();
            yield return null;
            Assert.That(menu.BotonContinuarVisible, Is.False, "Continuar no debe aparecer si no hay partida.");

            GameObject sel = EventSystem.current.currentSelectedGameObject;
            Assert.That(sel, Is.Not.Null);
            Assert.That(sel.name, Is.EqualTo("BotonEmpezarNuevo"));
            entrada.PressAndRelease(teclado.enterKey);
            yield return null;
            Assert.That(menu.Abierto, Is.False, "Sin partida guardada, Empezar de nuevo debe iniciar sin pedir confirmación.");

            entrada.PressAndRelease(teclado.escapeKey);
            yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Pausa));
            entrada.PressAndRelease(teclado.escapeKey);
            yield return null;
            Assert.That(menu.Abierto, Is.False);

            entrada.PressAndRelease(mando.startButton);
            yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Pausa));
            entrada.PressAndRelease(mando.startButton);
            yield return null;
            Assert.That(menu.Abierto, Is.False);

            // Esc dentro de un cuadro sigue saliendo del cuadro sin abrir Pausa.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-cestas");
            ColocarFigura(figura, umbral.Encuadrable.CentroActivacionMundo);
            yield return null;
            cam.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True);

            entrada.PressAndRelease(teclado.escapeKey);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.False, "Esc dentro de un cuadro debe salir del cuadro.");
            Assert.That(menu.Abierto, Is.False, "Esc al salir de un cuadro no debe abrir el menú de pausa.");

            // Con partida guardada: Continuar aparece y Empezar de nuevo pide confirmación.
            gestor.GuardarProgreso();
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);

            menu.MostrarTitulo();
            yield return null;
            Assert.That(menu.BotonContinuarVisible, Is.True, "Continuar debe aparecer cuando existe partida guardada.");
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonContinuar"));

            entrada.PressAndRelease(teclado.downArrowKey);
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonEmpezarNuevo"));
            entrada.PressAndRelease(teclado.enterKey);
            yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.ConfirmarNuevo));

            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonCancelarNuevo"));
            entrada.PressAndRelease(teclado.enterKey);
            yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);

            entrada.PressAndRelease(teclado.downArrowKey);
            yield return null;
            entrada.PressAndRelease(teclado.enterKey);
            yield return null;
            entrada.PressAndRelease(teclado.downArrowKey);
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonConfirmarNuevo"));
            entrada.PressAndRelease(teclado.enterKey);
            yield return null;
            Assert.That(menu.Abierto, Is.False);
            Assert.That(gestor.Progreso.ExisteGuardado, Is.False);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator MenuRecorridoConTecladoYConMandoConFocoSiempreVisible()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            MenuDePartida menu = gestor.Menu;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            gestor.GuardarProgreso();
            menu.MostrarTitulo();
            yield return null;
            AsegurarFocoActivo();

            // ---- 1. Recorrido con teclado ----
            yield return PulsarTecla(teclado.downArrowKey);
            AsegurarFocoActivo();
            yield return PulsarTecla(teclado.downArrowKey);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonMundosVisitados"));
            AsegurarFocoActivo();

            yield return PulsarTecla(teclado.enterKey);
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Mundos));
            AsegurarFocoActivo();
            yield return PulsarTecla(teclado.escapeKey);
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));

            for (int i = 0; i < 6 && EventSystem.current.currentSelectedGameObject.name != "BotonOpciones"; i++)
                yield return PulsarTecla(teclado.downArrowKey);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonOpciones"));
            yield return PulsarTecla(teclado.enterKey);
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Opciones));
            AsegurarFocoActivo();

            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Opt_Idioma"));
            yield return PulsarTecla(teclado.rightArrowKey);
            Assert.That(OpcionesDelJuego.Idioma, Is.EqualTo(IdiomaJuego.Frances));
            string notaFr = TextosDelJuego.CargarArchivo(IdiomaJuego.Frances).notaInterna;
            foreach (UnityEngine.UI.Text txt in menu.Lienzo.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                Assert.That(txt.text.Contains(notaFr), Is.False, "La nota interna del francés nunca debe mostrarse.");

            menu.OpcionesUi.AbrirPestana(PestanaOpciones.General);
            yield return null;
            int tamanoNormal = menu.Lienzo.GetComponentInChildren<UnityEngine.UI.Text>().fontSize;
            OpcionesDelJuego.FijarTamanoLetra(TamanoLetra.Grande);
            yield return null;
            int tamanoGrande = menu.Lienzo.GetComponentInChildren<UnityEngine.UI.Text>().fontSize;
            OpcionesDelJuego.FijarTamanoLetra(TamanoLetra.MuyGrande);
            yield return null;
            int tamanoMuyGrande = menu.Lienzo.GetComponentInChildren<UnityEngine.UI.Text>().fontSize;
            Assert.That(tamanoGrande, Is.GreaterThan(tamanoNormal));
            Assert.That(tamanoMuyGrande, Is.GreaterThan(tamanoGrande));

            OpcionesDelJuego.FijarIdioma(IdiomaJuego.Espanol);
            OpcionesDelJuego.FijarTamanoLetra(TamanoLetra.Normal);
            yield return PulsarTecla(teclado.escapeKey);
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));

            for (int i = 0; i < 6 && EventSystem.current.currentSelectedGameObject.name != "BotonCreditos"; i++)
                yield return PulsarTecla(teclado.downArrowKey);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonCreditos"));
            yield return PulsarTecla(teclado.enterKey);
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Creditos));
            AsegurarFocoActivo();
            yield return PulsarTecla(teclado.escapeKey);
            yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));

            // ---- 2. Recorrido con mando ----
            menu.Cerrar();
            yield return null;

            entrada.PressAndRelease(mando.startButton);
            yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Pausa));
            AsegurarFocoActivo();

            yield return PulsarBotonMando(mando.dpad.down);
            AsegurarFocoActivo();
            yield return PulsarBotonMando(mando.dpad.down);
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonPausaOpciones"));
            yield return PulsarBotonMando(mando.buttonSouth);
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Opciones));
            AsegurarFocoActivo();

            yield return PulsarBotonMando(mando.dpad.up);
            yield return PulsarBotonMando(mando.dpad.right);
            yield return PulsarBotonMando(mando.buttonSouth);
            Assert.That(menu.OpcionesUi.PestanaActual, Is.EqualTo(PestanaOpciones.Sonido));
            AsegurarFocoActivo();

            float volAntes = OpcionesDelJuego.VolumenGeneral;
            yield return PulsarBotonMando(mando.dpad.left);
            Assert.That(OpcionesDelJuego.VolumenGeneral, Is.LessThan(volAntes));

            menu.OpcionesUi.AbrirPestana(PestanaOpciones.Controles);
            yield return null;
            AsegurarFocoActivo();
            menu.OpcionesUi.AplicarReasignacionDirecta(AccionControl.Encuadrar, DispositivoControl.Teclado, "<Keyboard>/w");
            yield return null;
            Assert.That(menu.OpcionesUi.TieneAvisoConflictoVisible, Is.True);

            OpcionesDelJuego.RestablecerControles();
            menu.OpcionesUi.Refrescar();
            yield return null;
            Assert.That(menu.OpcionesUi.TieneAvisoConflictoVisible, Is.False);

            yield return PulsarBotonMando(mando.buttonEast);
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Pausa));
            yield return PulsarBotonMando(mando.buttonEast);
            Assert.That(menu.Abierto, Is.False);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator NingunTextoNiControlSeSaleDeSuHojaEnLosTresIdiomasYTamanos()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            MenuDePartida menu = gestor.Menu;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            // Guarda una partida con mundos recorridos para comprobar Mundos visitados y Continuar.
            DatosDeProgreso prog = CrearProgresoConSignos(1, 2, 3, 4, 5);
            prog.RegistrarMundoVisitado("mundo-1");
            prog.RegistrarMundoVisitado("regreso");
            gestor.Progreso.Guardar(prog);

            IdiomaJuego[] idiomas = { IdiomaJuego.Espanol, IdiomaJuego.Frances, IdiomaJuego.Ingles };
            TamanoLetra[] tamanos = { TamanoLetra.Normal, TamanoLetra.Grande, TamanoLetra.MuyGrande };

            foreach (IdiomaJuego idioma in idiomas)
            {
                OpcionesDelJuego.FijarIdioma(idioma, guardar: false);
                foreach (TamanoLetra tamano in tamanos)
                {
                    OpcionesDelJuego.FijarTamanoLetra(tamano, guardar: false);
                    string contexto = $"{idioma}/{tamano}";

                    menu.MostrarTitulo();
                    yield return null;
                    VerificarDentroDeHoja(menu.HojaActiva, null, contexto + "/Titulo", tamano == TamanoLetra.Normal);

                    menu.AbrirConfirmacionNuevo();
                    yield return null;
                    VerificarDentroDeHoja(menu.HojaActiva, null, contexto + "/ConfirmarNuevo", tamano == TamanoLetra.Normal);

                    menu.AbrirPausa();
                    yield return null;
                    VerificarDentroDeHoja(menu.HojaActiva, null, contexto + "/Pausa", tamano == TamanoLetra.Normal);

                    // En Mundos visitados ningún mundo marcado como recorrido puede verse desactivado.
                    menu.AbrirMundos();
                    yield return null;
                    VerificarDentroDeHoja(menu.HojaActiva, null, contexto + "/Mundos", tamano == TamanoLetra.Normal);
                    string textoRecorrido = TextosDelJuego.Obtener("mundos.completado");
                    foreach (UnityEngine.UI.Button b in menu.MundosUi.Hoja.GetComponentsInChildren<UnityEngine.UI.Button>(false))
                    {
                        if (!b.name.StartsWith("Mundo_", StringComparison.Ordinal)) continue;
                        UnityEngine.UI.Text[] txts = b.GetComponentsInChildren<UnityEngine.UI.Text>(false);
                        bool esRecorrido = txts.Length >= 2 && txts[1].text == textoRecorrido;
                        if (esRecorrido)
                            Assert.That(b.interactable, Is.True, $"El mundo recorrido '{b.name}' no puede aparecer desactivado ({contexto}).");
                    }

                    // Opciones: General, Sonido y Controles (con conflicto visible y desplazamiento con foco).
                    menu.AbrirOpciones(PestanaOpciones.General);
                    yield return null;
                    VerificarDentroDeHoja(menu.OpcionesUi.Hoja, menu.OpcionesUi.ViewportGeneral, contexto + "/OpcionesGeneral", tamano == TamanoLetra.Normal);

                    menu.OpcionesUi.AbrirPestana(PestanaOpciones.Sonido);
                    yield return null;
                    VerificarDentroDeHoja(menu.OpcionesUi.Hoja, null, contexto + "/OpcionesSonido", tamano == TamanoLetra.Normal);

                    menu.OpcionesUi.AbrirPestana(PestanaOpciones.Controles);
                    menu.OpcionesUi.AplicarReasignacionDirecta(AccionControl.Encuadrar, DispositivoControl.Teclado, "<Keyboard>/w");
                    yield return null;
                    VerificarDentroDeHoja(menu.OpcionesUi.Hoja, menu.OpcionesUi.ViewportControles, contexto + "/OpcionesControles", tamano == TamanoLetra.Normal);

                    // Desplaza hasta el último control con teclado y comprueba cabecera fija y foco dentro del viewport.
                    for (int paso = 0; paso < 8; paso++)
                        yield return PulsarTecla(teclado.downArrowKey);
                    Assert.That(ContieneRect(menu.OpcionesUi.Hoja, menu.OpcionesUi.CabeceraControles, 4f), Is.True,
                        $"La cabecera de Controles dejó de estar visible al desplazarse ({contexto}).");
                    GameObject enfocado = EventSystem.current.currentSelectedGameObject;
                    Assert.That(enfocado, Is.Not.Null);
                    Assert.That(ContieneRect(menu.OpcionesUi.ViewportControles, enfocado.GetComponent<RectTransform>(), 8f), Is.True,
                        $"El control enfocado '{enfocado.name}' quedó fuera del área visible ({contexto}).");
                    OpcionesDelJuego.RestablecerControles(guardar: false);

                    menu.AbrirAyuda();
                    yield return null;
                    VerificarDentroDeHoja(menu.HojaActiva, null, contexto + "/Ayuda", tamano == TamanoLetra.Normal);

                    menu.AbrirCreditos();
                    yield return null;
                    VerificarDentroDeHoja(menu.CreditosUi.Columna, null, contexto + "/Creditos", tamano == TamanoLetra.Normal);
                }
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OpcionesEnJuegoReducirMovimientoAvisoVisualYReasignacionReal()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            OpcionesDelJuego.ReasignarControl(AccionControl.Encuadrar, DispositivoControl.Teclado, "<Keyboard>/f");
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-cestas");
            ColocarFigura(figura, umbral.Encuadrable.CentroActivacionMundo);
            yield return null;
            yield return null;

            entrada.PressAndRelease(teclado.eKey);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.False, "La tecla E anterior ya no debe encuadrar tras reasignarla a F.");

            entrada.PressAndRelease(teclado.fKey);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True, "La nueva tecla F debe encuadrar el signo.");
            cam.SalirDeSigno(inmediato: true);

            OpcionesDelJuego.RestablecerControles();
            yield return null;
            entrada.PressAndRelease(teclado.eKey);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True, "Tras restablecer, E vuelve a encuadrar.");

            OpcionesDelJuego.FijarReducirMovimiento(true);
            Assert.That(Shader.GetGlobalFloat("_PSReducirMovimiento"), Is.EqualTo(1f));
            Assert.That(ctrl.TrazarPorId("umbral-cestas", "gaviotas-del-mar"), Is.True);
            Assert.That(ctrl.TrazarPorId("gaviotas-del-mar", "quien-recoge-cestas"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("gaviota"), Is.True);
            yield return null;

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 18 && cam.EstaEncuadrando; i++) yield return null;
            entrada.Release(teclado.wKey);
            yield return null;

            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(cam.EstaCelebrando, Is.False, "Con Reducir movimiento no debe haber celebración de cámara.");

            // Aviso visual sin texto, oculto durante pausa y visible en juego al sonar el simulacro.
            OpcionesDelJuego.FijarAvisoVisualSimulacro(true);
            gestor.AvisoSimulacro.FijarInmediato(0.85f);
            gestor.AvisoVisual.RefrescarAhora();
            yield return null;
            Assert.That(gestor.AvisoVisual.TieneTexto, Is.False, "El aviso visual del simulacro no debe llevar texto.");
            Assert.That(gestor.AvisoVisual.Visible, Is.True, "El aviso visual debe mostrarse cuando suena el simulacro.");

            gestor.Menu.AbrirPausa();
            yield return null;
            Assert.That(gestor.AvisoVisual.Visible, Is.False, "El aviso visual del simulacro no debe aparecer en pausa.");
            gestor.Menu.Cerrar();
            yield return null;
            Assert.That(gestor.AvisoVisual.Visible, Is.True, "El aviso visual debe reaparecer al cerrar pausa.");

            gestor.AvisoSimulacro.FijarInmediato(0f);
            OpcionesDelJuego.FijarAvisoVisualSimulacro(false);
            gestor.AvisoVisual.RefrescarAhora();
            yield return null;
            Assert.That(gestor.AvisoVisual.Visible, Is.False);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RegresoConCincoTresYNingunSignoYFinalHastaElTitulo()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            Mouse raton = InputSystem.AddDevice<Mouse>();

            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            yield return gestor.IrAMundo("regreso");
            yield return null;

            ControladorDeRegreso regreso = gestor.RegresoActivo;
            Assert.That(regreso, Is.Not.Null, "Regreso.unity debe activar ControladorDeRegreso.");
            Assert.That(gestor.HoraDelDia.FraccionAmanecer, Is.LessThan(0.05f),
                "El regreso al muelle debe ocurrir a la hora del prólogo (antes del amanecer).");

            // Caso 1: cinco signos clave en uso y paleta elegidos.
            DatosDeProgreso cinco = CrearProgresoConSignos(1, 2, 3, 4, 5);
            gestor.Progreso.Guardar(cinco);
            regreso.ReaplicarDesdeProgreso(cinco);
            yield return null;

            Assert.That(regreso.CantidadTramosConColor, Is.EqualTo(5));
            Assert.That(regreso.CantidadTramosGrises, Is.EqualTo(0));
            Assert.That(regreso.BuscarTramo(1).IndiceUsoAplicado, Is.EqualTo(1));
            Assert.That(regreso.BuscarTramo(3).IndiceUsoAplicado, Is.EqualTo(1));
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(1f).Within(0.001f));
            Assert.That(gestor.Figura.CantidadManchas, Is.EqualTo(5));
            Assert.That(gestor.Figura.CirculoCabezaAbierto, Is.True);

            // Caso 2: tres signos clave -> dos tramos quedan grises.
            DatosDeProgreso tres = CrearProgresoConSignos(1, 3, 5);
            regreso.ReaplicarDesdeProgreso(tres);
            yield return null;

            Assert.That(regreso.CantidadTramosConColor, Is.EqualTo(3));
            Assert.That(regreso.CantidadTramosGrises, Is.EqualTo(2));
            Assert.That(regreso.BuscarTramo(2).TieneColor, Is.False);
            Assert.That(regreso.BuscarTramo(4).TieneColor, Is.False);
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(1f).Within(0.001f));
            Assert.That(gestor.Figura.CirculoCabezaAbierto, Is.True);

            // Caso 3: ningún signo -> los cinco tramos quedan grises y no impiden terminar.
            var ninguno = new DatosDeProgreso();
            regreso.ReaplicarDesdeProgreso(ninguno);
            yield return null;

            Assert.That(regreso.CantidadTramosConColor, Is.EqualTo(0));
            Assert.That(regreso.CantidadTramosGrises, Is.EqualTo(5));
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(1f).Within(0.001f));
            Assert.That(gestor.Figura.CirculoCabezaAbierto, Is.True);

            // Imagen final con el gesto conocido hasta créditos y título.
            ActoFinalMuelle actoFinal = regreso.ActoFinal;
            Assert.That(actoFinal, Is.Not.Null);
            Assert.That(actoFinal.CartelEstaEnBlanco, Is.True);
            Assert.That(actoFinal.DuracionAcercamiento, Is.InRange(10f, 14f));

            Vector3 posFinal = actoFinal.Encuadrable.CentroActivacionMundo;
            posFinal.y = 0.05f;
            ColocarFigura(figura, posFinal);
            yield return null;
            yield return null;

            entrada.PressAndRelease(teclado.eKey);
            yield return null;
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True);
            Assert.That(actoFinal.Estado, Is.EqualTo(EstadoActoFinal.Encuadrado));

            // La protagonista aparece de espaldas en el borde del cuadro.
            Camera mainCam = cam.GetComponent<Camera>();
            Vector3 vpProtag = mainCam.WorldToViewportPoint(gestor.Figura.transform.position + Vector3.up * 1.1f);
            Assert.That(vpProtag.z, Is.GreaterThan(0.5f));
            Assert.That(vpProtag.x, Is.InRange(0.75f, 0.99f), "La protagonista debe verse en el borde del cuadro.");
            Assert.That(Vector3.Dot(gestor.Figura.transform.forward, mainCam.transform.forward), Is.GreaterThan(0.35f),
                "La protagonista debe aparecer de espaldas mirando hacia el agua.");

            Assert.That(actoFinal.ObtenerPosicionEnPantalla(ActoFinalMuelle.IdAnclaMuelle, out Vector2 pMuelle), Is.True);
            Assert.That(actoFinal.ObtenerPosicionEnPantalla(ActoFinalMuelle.IdExtremoAgua, out Vector2 pAgua), Is.True);

            entrada.Set(raton.position, pMuelle);
            entrada.Set(raton.delta, new Vector2(2f, 0f));
            yield return null;
            entrada.Press(raton.leftButton);
            yield return null;

            Vector2 medio = Vector2.Lerp(pMuelle, pAgua, 0.5f);
            entrada.Set(raton.position, medio);
            entrada.Set(raton.delta, medio - pMuelle);
            yield return null;

            entrada.Set(raton.position, pAgua);
            entrada.Set(raton.delta, pAgua - medio);
            yield return null;

            entrada.Release(raton.leftButton);
            yield return null;

            Assert.That(actoFinal.LineaAtadaYMuelleAbierto, Is.True);
            Assert.That(actoFinal.LongitudLineaFinal, Is.GreaterThanOrEqualTo(4.0f),
                "La línea final debe extenderse larga y visible sobre el agua.");
            Assert.That(actoFinal.OtraFiguraVisible, Is.True);
            Assert.That(actoFinal.OtraFiguraEterea.CirculoCabezaAbierto, Is.True);

            // Comprueba la duración del acercamiento (~12 s): a mitad del trayecto (6 s) sigue acercándose sin fundir aún.
            actoFinal.AvanzarSecuenciaFinal(6.0f);
            yield return null;
            Assert.That(actoFinal.Estado, Is.EqualTo(EstadoActoFinal.AcercandoOtraFigura),
                "A los 6 s la otra figura todavía debe seguir acercándose antes del fundido.");

            for (int i = 0; i < 24 && actoFinal.Estado != EstadoActoFinal.Completado; i++)
            {
                actoFinal.AvanzarSecuenciaFinal(0.5f);
                yield return null;
            }
            Assert.That(actoFinal.Estado, Is.EqualTo(EstadoActoFinal.Completado));
            Assert.That(gestor.Menu.PantallaActual, Is.EqualTo(PantallaMenu.Creditos));

            entrada.PressAndRelease(teclado.escapeKey);
            for (int i = 0; i < 120 && gestor.Menu.PantallaActual != PantallaMenu.Titulo; i++)
                yield return null;

            Assert.That(gestor.Menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));
            Assert.That(SceneManager.GetSceneByName("Muelle").isLoaded, Is.True);
            Assert.That(gestor.HoraDelDia.FraccionAmanecer, Is.LessThan(0.1f));
        }

        // ---- Ayudantes ----

        static void VerificarDentroDeHoja(RectTransform hoja, RectTransform viewportRecorte, string etiqueta, bool exigirMinimo24)
        {
            Assert.That(hoja, Is.Not.Null, $"Falta hoja en {etiqueta}.");
            Canvas.ForceUpdateCanvases();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(hoja);

            foreach (UnityEngine.UI.Text txt in hoja.GetComponentsInChildren<UnityEngine.UI.Text>(false))
            {
                if (!txt.gameObject.activeInHierarchy || string.IsNullOrEmpty(txt.text)) continue;
                if (exigirMinimo24)
                    Assert.That(txt.fontSize, Is.GreaterThanOrEqualTo(24),
                        $"Texto '{txt.name}' ({txt.text}) mide {txt.fontSize} px (< 24 px) en {etiqueta}.");

                // Los elementos dentro de un ScrollRect con RectMask2D quedan recortados al viewport;
                // el resto debe quedar íntegramente dentro de la hoja.
                if (viewportRecorte && txt.transform.IsChildOf(viewportRecorte)) continue;

                RectTransform rt = txt.rectTransform;
                Assert.That(ContieneRect(hoja, rt, 6f), Is.True,
                    $"El texto '{txt.name}' ('{txt.text}') se sale de su hoja en {etiqueta}.");
            }

            if (viewportRecorte)
            {
                Assert.That(ContieneRect(hoja, viewportRecorte, 6f), Is.True,
                    $"El viewport '{viewportRecorte.name}' se sale de su hoja en {etiqueta}.");
            }
        }

        static bool ContieneRect(RectTransform contenedor, RectTransform hijo, float margen)
        {
            if (!contenedor || !hijo) return false;
            var esqCont = new Vector3[4];
            var esqHijo = new Vector3[4];
            contenedor.GetWorldCorners(esqCont);
            hijo.GetWorldCorners(esqHijo);

            float minX = esqCont[0].x - margen;
            float maxX = esqCont[2].x + margen;
            float minY = esqCont[0].y - margen;
            float maxY = esqCont[2].y + margen;

            for (int i = 0; i < 4; i++)
            {
                Vector3 p = esqHijo[i];
                if (p.x < minX || p.x > maxX || p.y < minY || p.y > maxY)
                    return false;
            }
            return true;
        }

        static IEnumerator CargarJuego()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            Time.captureFramerate = 30;
            yield return null;
            yield return null;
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

        static void AsegurarFocoActivo()
        {
            GameObject sel = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            Assert.That(sel, Is.Not.Null, "El foco del menú nunca debe quedar vacío.");
            FocoDeTinta foco = sel.GetComponent<FocoDeTinta>();
            Assert.That(foco, Is.Not.Null, $"El control enfocado '{sel.name}' debe llevar FocoDeTinta.");
            Assert.That(foco.TieneFoco, Is.True, $"El control '{sel.name}' debe mostrar visualmente su foco.");
        }

        IEnumerator PulsarTecla(UnityEngine.InputSystem.Controls.KeyControl tecla)
        {
            entrada.Press(tecla);
            yield return null;
            entrada.Release(tecla);
            yield return null;
        }

        IEnumerator PulsarBotonMando(UnityEngine.InputSystem.Controls.ButtonControl boton)
        {
            entrada.Press(boton);
            yield return null;
            entrada.Release(boton);
            yield return null;
        }

        static DatosDeProgreso CrearProgresoConSignos(params int[] ordenes)
        {
            var datos = new DatosDeProgreso { mundoActual = "regreso", definicionFigura = 1f };
            for (int i = 0; i < ordenes.Length; i++)
            {
                int o = ordenes[i];
                var def = PaletasDeRegreso.ObtenerDefinicion(o);
                bool usarB = o is 1 or 3;
                Color[] paleta = usarB ? def.PaletaUsoB : def.PaletaUsoA;
                datos.RegistrarMundoCompletado(def.IdMundo);
                datos.RegistrarManchaDeMundo(def.IdMundo, o, paleta[0]);
                datos.RegistrarSignoRehecho(new SignoGuardado
                {
                    idMundo = def.IdMundo,
                    idSigno = def.AliasSignoClave[0],
                    forma = "forma-" + o,
                    idCosa = "cosa-" + o,
                    idPersona = usarB ? def.PalabrasUsoB[0] : "uso-a-" + o,
                    paleta = usarB ? def.PalabrasUsoB[0] : "paleta-a-" + o,
                    esSignoClave = true,
                    paletaColores = (Color[])paleta.Clone(),
                });
            }
            return datos;
        }
    }
}