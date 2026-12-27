using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using PortSemblant.Gramatica;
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
    /// Pruebas de juego centradas en quien abre Port-Semblant por primera vez:
    /// botón Empezar sin guardado, escucha de controles sin mando ni bloqueos, traducción del aviso de conflicto,
    /// descarte limpio de absorción conservando vínculos, desconexión de mando durante trazado y reasignación,
    /// entrada a mundos visitados desde el título sin perder el progreso del Mundo 1, y cierre/reinicio completo.
    /// </summary>
    public sealed class PruebasPrimeraPartida
    {
        InputTestFixture entrada;
        string rutaProgreso;
        string rutaOpciones;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaProgreso = Path.Combine(Path.GetTempPath(), "ps-primera-prog-" + Guid.NewGuid().ToString("N") + ".json");
            rutaOpciones = Path.Combine(Path.GetTempPath(), "ps-primera-opt-" + Guid.NewGuid().ToString("N") + ".json");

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
        public IEnumerator PrimeraPartidaMuestraEmpezarNoBloqueaEscuchaSinMandoYTraduceConflicto()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            MenuDePartida.AbrirTituloAlIniciarEnPruebas = true;
            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            MenuDePartida menu = gestor.Menu;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            menu.RefrescarTextosYEstilo();
            yield return null;

            // 1. Sin partida guardada muestra «Empezar», no «Empezar de nuevo».
            GameObject botonInicio = EventSystem.current.currentSelectedGameObject;
            Assert.That(botonInicio, Is.Not.Null);
            Assert.That(botonInicio.name, Is.EqualTo("BotonEmpezarNuevo"));
            UnityEngine.UI.Text lblInicio = botonInicio.GetComponentInChildren<UnityEngine.UI.Text>();
            Assert.That(lblInicio.text, Is.EqualTo("Empezar"));

            // 2. Sin mando conectado, pulsar reasignar en columna Mando no bloquea Opciones.
            menu.AbrirOpciones(PestanaOpciones.Controles);
            yield return null;
            menu.OpcionesUi.IniciarEscucha(AccionControl.Encuadrar, DispositivoControl.Mando);
            yield return null;
            Assert.That(menu.OpcionesUi.EscuchandoReasignacion, Is.False,
                "Sin mando conectado no debe quedar bloqueada la escucha de botón de mando.");

            // 3. En escucha de teclado, Esc cancela sin sobrescribir MoverArriba con Esc.
            menu.OpcionesUi.IniciarEscucha(AccionControl.MoverArriba, DispositivoControl.Teclado);
            yield return null;
            Assert.That(menu.OpcionesUi.EscuchandoReasignacion, Is.True);
            yield return PulsarTecla(teclado.escapeKey);
            Assert.That(menu.OpcionesUi.EscuchandoReasignacion, Is.False);
            Assert.That(OpcionesDelJuego.Controles.ObtenerRuta(AccionControl.MoverArriba, DispositivoControl.Teclado),
                Is.EqualTo("<Keyboard>/w"));

            // 4. Al cambiar idioma con conflicto activo, el aviso se traduce inmediatamente.
            menu.OpcionesUi.AplicarReasignacionDirecta(AccionControl.Encuadrar, DispositivoControl.Teclado, "<Keyboard>/w");
            yield return null;
            Assert.That(menu.OpcionesUi.TieneAvisoConflictoVisible, Is.True);
            Assert.That(menu.OpcionesUi.TextoConflictoActual, Does.Contain("Conflicto"));

            OpcionesDelJuego.FijarIdioma(IdiomaJuego.Ingles);
            yield return null;
            Assert.That(menu.OpcionesUi.TextoConflictoActual, Does.Contain("Conflict"));
            OpcionesDelJuego.FijarIdioma(IdiomaJuego.Espanol);
            OpcionesDelJuego.RestablecerControles();
            yield return null;

            // 5. Reasignar Pausa a otra tecla no impide retroceder con Esc en submenús.
            OpcionesDelJuego.ReasignarControl(AccionControl.Pausa, DispositivoControl.Teclado, "<Keyboard>/p");
            yield return null;
            yield return PulsarTecla(teclado.escapeKey);
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo),
                "Esc debe seguir retrocediendo en submenús aunque Pausa se haya reasignado.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DesconexionDeMandoCancelaTrazoYAbrePausaYPermiteSeguirConTeclado()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;
            MenuDePartida menu = gestor.Menu;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            // Caso A: desconectar el mando durante escucha de reasignación cancela sin bloquear.
            menu.AbrirOpciones(PestanaOpciones.Controles);
            yield return null;
            menu.OpcionesUi.IniciarEscucha(AccionControl.Trazar, DispositivoControl.Mando);
            yield return null;
            Assert.That(menu.OpcionesUi.EscuchandoReasignacion, Is.True);

            InputSystem.RemoveDevice(mando);
            yield return null;
            Assert.That(menu.OpcionesUi.EscuchandoReasignacion, Is.False,
                "Al desconectar el mando, la escucha de reasignación debe cancelarse.");

            menu.Cerrar();
            yield return null;

            // Caso B: desconectar el mando mientras se traza un vínculo en modo mantener.
            mando = InputSystem.AddDevice<Gamepad>();
            yield return null;

            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-cestas");
            ColocarFigura(figura, umbral.Encuadrable.CentroActivacionMundo);
            yield return null;
            cam.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True);

            entrada.Press(mando.buttonSouth);
            yield return null;
            Assert.That(ctrl.EstaTrazando, Is.True);

            // Desconexión brusca sin soltar el botón.
            InputSystem.RemoveDevice(mando);
            yield return null;

            Assert.That(ctrl.EstaTrazando, Is.False, "Desconectar el mando debe soltar cualquier trazo en curso.");
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Pausa),
                "Desconectar el último mando durante la partida debe abrir la pausa.");

            // El jugador reanuda con teclado y completa el signo sin quedar bloqueado.
            yield return PulsarTecla(teclado.escapeKey);
            Assert.That(menu.Abierto, Is.False);
            Assert.That(cam.EstaEncuadrando, Is.True);

            Assert.That(ctrl.TrazarPorId("umbral-cestas", "gaviotas-del-mar"), Is.True);
            Assert.That(ctrl.TrazarPorId("gaviotas-del-mar", "quien-recoge-cestas"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("gaviota"), Is.True);
            yield return null;

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 20 && cam.EstaEncuadrando; i++) yield return null;
            entrada.Release(teclado.wKey);
            yield return null;

            Assert.That(umbral.EstaRehecho, Is.True,
                "Tras desconectar el mando y reanudar, el jugador debe poder terminar el signo con teclado.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AbsorcionSeDescartaConCancelarTrazoSinPerderVinculosYPermiteCompletar()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            ColocarFigura(figura, seco.Encuadrable.CentroActivacionMundo);
            yield return null;
            cam.IntentarEncuadrarSigno(seco.Encuadrable, inmediato: true);
            yield return null;

            // Equivocación: solo forma y cosa, falta quien la usa -> absorción al soltar.
            Assert.That(ctrl.TrazarPorId("seco", "pescado-seco"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("pescado-tendido"), Is.True);
            yield return null;

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 20 && !ctrl.AbsorcionVisible; i++) yield return null;
            entrada.Release(teclado.wKey);
            yield return null;

            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.QuienLaUsa));

            // CancelarTrazo (Retroceso) retira el cartel de absorción sin salir del cuadro ni borrar vínculos.
            yield return PulsarTecla(teclado.backspaceKey);
            Assert.That(ctrl.AbsorcionVisible, Is.False, "Retroceso debe cerrar el cartel de absorción.");
            Assert.That(cam.EstaEncuadrando, Is.True, "Cerrar la absorción no debe expulsar del cuadro.");
            Assert.That(gestor.Gramatica.Vinculos.Count, Is.EqualTo(1),
                "El vínculo ya trazado debe conservarse tras cerrar la absorción.");

            // Completa el vínculo que faltaba y suelta.
            Assert.That(ctrl.TrazarPorId("pescado-seco", "quien-seca"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("pescado-tendido"), Is.True);
            yield return null;

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 20 && cam.EstaEncuadrando; i++) yield return null;
            entrada.Release(teclado.wKey);
            yield return null;

            Assert.That(seco.EstaRehecho, Is.True);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EntrarAMundoVisitadoDesdeTituloConservaProgresoDelMundoUno()
        {
            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            MenuDePartida menu = gestor.Menu;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            // Guarda un progreso real con Mundo 1 rehecho y Mundo 2 visitado.
            var guardado = new DatosDeProgreso
            {
                mundoActual = "mundo-2",
                definicionFigura = 0.2f,
            };
            guardado.RegistrarMundoCompletado("mundo-1");
            guardado.RegistrarMundoVisitado("mundo-2");
            guardado.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-1",
                idSigno = "seco",
                forma = "pescado-tendido",
                idCosa = "pescado-seco",
                idPersona = "quien-seca",
                paleta = "seco",
                esSignoClave = true,
            });
            gestor.Progreso.Guardar(guardado);

            // Desde el título (con Mundo 1 en memoria vacío), entra en Mundo 2 vía Mundos visitados.
            menu.MostrarTitulo();
            yield return null;
            menu.AbrirMundos();
            yield return null;

            gestor.EntrarEnMundoVisitado("mundo-2", desdeTitulo: true);
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo && gestor.MundoActivo.idMundo == "mundo-2");
            yield return null;

            Assert.That(gestor.EstaSignoRehechoEnPartida("mundo-1", "seco"), Is.True,
                "Entrar en Mundo 2 desde el título no debe borrar los signos rehechos del Mundo 1.");
            Assert.That(gestor.Progreso.SignoEstaRehechoEnDisco("mundo-1", "seco"), Is.True,
                "El archivo guardado debe conservar íntegro el signo rehecho del Mundo 1.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DesactivarAlternarTrazadoPersisteYSalirYReiniciarTrasFinalFunciona()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarJuego();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            MenuDePartida menu = gestor.Menu;
            gestor.Progreso.RutaPersonalizada = rutaProgreso;

            // 1. Activa Alternar, guarda partida, luego lo desactiva en Opciones y continúa: no debe revertirse.
            OpcionesDelJuego.FijarAlternarTrazado(true, guardar: true);
            yield return null;
            Assert.That(ctrl.AlternarTrazado, Is.True);
            gestor.GuardarProgreso();

            OpcionesDelJuego.FijarAlternarTrazado(false, guardar: true);
            yield return null;
            Assert.That(ctrl.AlternarTrazado, Is.False);

            Assert.That(gestor.Continuar(), Is.True);
            yield return null;
            Assert.That(ctrl.AlternarTrazado, Is.False,
                "Al desactivar Alternar trazado en Opciones, Continuar no debe reactivarlo.");

            // 2. Pantalla completa / ventana se guarda y se lee desde disco.
            OpcionesDelJuego.FijarPantalla(true, 1920, 1080, guardar: true);
            OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
            Assert.That(OpcionesDelJuego.CargarDesdeDisco(), Is.True);
            Assert.That(OpcionesDelJuego.PantallaCompleta, Is.True);

            // 3. Salir desde el menú marca la solicitud de salida.
            menu.AbrirPausa();
            yield return null;
            UnityEngine.UI.Button btnSalir = menu.HojaActiva.Find("BotonPausaSalir")?.GetComponent<UnityEngine.UI.Button>();
            Assert.That(btnSalir, Is.Not.Null);
            btnSalir.onClick.Invoke();
            Assert.That(menu.SalidaSolicitada, Is.True);
            menu.Cerrar();
            yield return null;

            // 4. Terminar la partida en Regreso, llegar a créditos, volver al título y empezar de nuevo.
            yield return gestor.IrAMundo("regreso");
            yield return null;
            ActoFinalMuelle actoFinal = gestor.RegresoActivo.ActoFinal;
            Assert.That(actoFinal.EjecutarTrazoFinalPorCodigo(), Is.True);
            for (int i = 0; i < 36 && actoFinal.Estado != EstadoActoFinal.Completado; i++)
            {
                actoFinal.AvanzarSecuenciaFinal(0.5f);
                yield return null;
            }
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Creditos));

            yield return PulsarTecla(teclado.escapeKey);
            for (int i = 0; i < 120 && menu.PantallaActual != PantallaMenu.Titulo; i++)
                yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));

            gestor.EmpezarDeNuevo();
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);
            yield return null;
            Assert.That(gestor.Progreso.ExisteGuardado, Is.False);
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-1"));
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(0f).Within(0.001f));
            Assert.That(OpcionesDelJuego.Almacen.ExisteArchivo, Is.True,
                "Empezar de nuevo no debe borrar las opciones guardadas.");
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

        IEnumerator PulsarTecla(UnityEngine.InputSystem.Controls.KeyControl tecla)
        {
            entrada.Press(tecla);
            yield return null;
            entrada.Release(tecla);
            yield return null;
        }
    }
}
