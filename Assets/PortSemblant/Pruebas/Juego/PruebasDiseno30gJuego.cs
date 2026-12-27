using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de juego del diseño de partida:
    /// captura y persistencia del primer cuadro hasta la oficina del Mundo 4, respaldo si falta o se daña,
    /// borrado al empezar de nuevo, salida con solo umbral / solo clave / ambos, compatibilidad con partidas
    /// guardadas anteriores y relectura de «seco» en el Mundo 1.
    /// </summary>
    public sealed class PruebasDiseno30gJuego
    {
        InputTestFixture entrada;
        string rutaGuardado;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-30g-juego-" + Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void Limpiar()
        {
            entrada.TearDown();
            Time.captureFramerate = 0;
            var p = new ProgresoDePartida { RutaPersonalizada = rutaGuardado };
            p.Borrar();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PrimerCuadroSeCapturaSobreviveCierreSeMuestraImpresoEnMundo4YSeBorraAlReiniciar()
        {
            yield return CargarBase();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            Assert.That(gestor.Progreso.ExistePrimerCuadro, Is.False);

            // Al encuadrar por primera vez un signo cooptado del Mundo 1 se captura el primer cuadro.
            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            ColocarFrenteASigno(figura, seco);
            cam.IntentarEncuadrarSigno(seco.Encuadrable, inmediato: true);
            yield return null;
            gestor.CapturadorPrimerCuadro?.CompletarPendiente();
            yield return null;
            cam.SalirDeSigno(inmediato: true);

            Assert.That(gestor.Progreso.ExistePrimerCuadro, Is.True,
                "El primer encuadre de un signo cooptado en Mundo 1 debe guardar el archivo del primer cuadro.");
            long tamano = new FileInfo(gestor.Progreso.RutaPrimerCuadro).Length;
            Assert.That(tamano, Is.GreaterThan(1024).And.LessThan(128 * 1024),
                "El archivo del primer cuadro debe ser pequeño y válido.");

            // Viaja a Ciudad Alta y guarda allí para simular cerrar la aplicación y volver a entrar.
            yield return gestor.IrAMundo("mundo-4");
            yield return null;
            gestor.GuardarProgreso();

            yield return CargarBase();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            yield return gestor.ContinuarYEsperar();
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-4"));
            CuadroDelJugadorEnVenta cuadro = Object.FindAnyObjectByType<CuadroDelJugadorEnVenta>();
            Assert.That(cuadro, Is.Not.Null, "Debe existir CuadroDelJugadorEnVenta en la oficina vacía.");
            Assert.That(cuadro.MuestraCuadroDelJugador, Is.True,
                "Tras cerrar y continuar, el caballete de la oficina debe mostrar el primer cuadro guardado.");
            Assert.That(cuadro.MaterialCuadroJugador.shader.name, Does.Contain("Impreso"));

            // Si el archivo se daña en disco, cae a la lámina fija sin romper nada.
            File.WriteAllText(gestor.Progreso.RutaPrimerCuadro, "dañado");
            Assert.That(cuadro.ActualizarDesde(gestor.Progreso), Is.False);
            Assert.That(cuadro.UsaLaminaFija, Is.True);

            // Al empezar de nuevo, el archivo del primer cuadro se borra por completo.
            gestor.EmpezarDeNuevo();
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo && gestor.MundoActivo.idMundo == "mundo-1");
            yield return null;
            Assert.That(gestor.Progreso.ExistePrimerCuadro, Is.False,
                "Empezar de nuevo debe borrar el archivo del primer cuadro.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SalidaExigeUmbralYClaveConMedallonesIndependientes()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            // 1. Solo umbral -> salida cerrada, medallón del umbral pintado y medallones clave impresos.
            yield return CargarBase();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            yield return ResolverSigno(gestor, teclado, "umbral-cestas", "gaviotas-del-mar", "quien-recoge-cestas", "gaviota");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False, "Solo el umbral no debe abrir la salida.");
            MedallonDeSalida medUmbral = gestor.SalidaActiva.BuscarMedallon("umbral-cestas");
            MedallonDeSalida medSeco = gestor.SalidaActiva.BuscarMedallon("seco");
            Assert.That(medUmbral, Is.Not.Null);
            Assert.That(medUmbral.pintado.activeSelf, Is.True);
            Assert.That(medUmbral.impreso.activeSelf, Is.False);
            Assert.That(medSeco, Is.Not.Null);
            Assert.That(medSeco.impreso.activeSelf, Is.True);
            Assert.That(medSeco.pintado.activeSelf, Is.False);

            // 2. Reinicia: solo signos clave (sin umbral) -> salida sigue cerrada, medallón del umbral sigue impreso.
            gestor.EmpezarDeNuevo();
            yield return null;

            yield return ResolverSigno(gestor, teclado, "seco", "pescado-seco", "quien-seca", "pescado-tendido");
            yield return ResolverSigno(gestor, teclado, "vivo", "pescado-vivo", "quien-lo-trae-vivo", "cola");
            yield return ResolverSigno(gestor, teclado, "frito", "pescado-frito", "quien-frie", "sarten");
            yield return ResolverSigno(gestor, teclado, "hielo", "hielo-en-bloque", "quien-vende-hielo", "bloque");

            Assert.That(gestor.TodosLosSignosClaveRehechos(), Is.True);
            Assert.That(gestor.TodosLosUmbralesRehechos(), Is.False);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False,
                "Solo los signos clave sin el umbral no deben abrir la salida.");
            Assert.That(gestor.SalidaActiva.BuscarMedallon("umbral-cestas").impreso.activeSelf, Is.True);
            Assert.That(gestor.SalidaActiva.BuscarMedallon("seco").pintado.activeSelf, Is.True);

            // 3. Completa también el umbral -> la salida se abre y todos los medallones quedan pintados.
            yield return ResolverSigno(gestor, teclado, "umbral-cestas", "gaviotas-del-mar", "quien-recoge-cestas", "gaviota");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True,
                "Con umbral y signos clave rehechos la salida debe abrirse.");
            Assert.That(gestor.SalidaActiva.BuscarMedallon("umbral-cestas").pintado.activeSelf, Is.True);
            Assert.That(gestor.SalidaActiva.BuscarMedallon("seco").pintado.activeSelf, Is.True);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PartidaAnteriorAlCambioNoQuedaAtrapadaYMundoTerminadoSigueAbierto()
        {
            // Crea un guardado de versión 2 (anterior a 30g) con los cuatro signos clave del Mundo 1 y sin umbral.
            var progresoPrevio = new ProgresoDePartida { RutaPersonalizada = rutaGuardado };
            var datosV2 = new DatosDeProgreso
            {
                version = 2,
                mundoActual = "mundo-1",
                salidaAbierta = true,
                definicionFigura = 0.2f,
            };
            datosV2.RegistrarMundoVisitado("mundo-1");
            datosV2.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-1", idSigno = "seco", forma = "pescado-tendido",
                idCosa = "pescado-seco", idPersona = "quien-seca", paleta = "seco", esSignoClave = true,
            });
            datosV2.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-1", idSigno = "vivo", forma = "cola",
                idCosa = "pescado-vivo", idPersona = "quien-lo-trae-vivo", paleta = "vivo",
            });
            datosV2.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-1", idSigno = "frito", forma = "sarten",
                idCosa = "pescado-frito", idPersona = "quien-frie", paleta = "frito",
            });
            datosV2.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-1", idSigno = "hielo", forma = "bloque",
                idCosa = "hielo-en-bloque", idPersona = "quien-vende-hielo", paleta = "hielo",
            });
            progresoPrevio.Guardar(datosV2);

            yield return CargarBase();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            yield return gestor.ContinuarYEsperar();
            yield return null;

            Assert.That(gestor.BuscarSignoEnEscena("umbral-cestas").EstaRehecho, Is.False);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True,
                "Una partida guardada antes de exigir el umbral no puede quedar atrapada.");

            // Incluso tras volver a guardar en versión 3 y recargar, la salida heredada sigue abierta.
            gestor.GuardarProgreso();
            yield return CargarBase();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            yield return gestor.ContinuarYEsperar();
            yield return null;
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // Al marcar el mundo como terminado, ir a otro mundo y volver, la salida sigue abierta.
            gestor.EstadoPartida.RegistrarMundoCompletado("mundo-1");
            gestor.GuardarProgreso();
            yield return gestor.IrAMundo("mundo-2");
            yield return null;
            yield return gestor.IrAMundo("mundo-1");
            yield return null;
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True,
                "Al volver a un mundo ya terminado, su salida debe seguir abierta.");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator RelecturaDeSecoEnMundo1CambiaUsoYPaletaSinReiniciar()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarBase();
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            Assert.That(seco.PermiteRelectura, Is.True);

            yield return ResolverSigno(gestor, teclado, "seco", "pescado-seco", "quien-seca", "pescado-tendido");
            Assert.That(seco.EstaRehecho, Is.True);
            Assert.That(seco.PaletaElegida, Is.EqualTo("seco"));

            // Relectura directa hacia el segundo uso (quien-pesca) sin reiniciar la partida.
            yield return ResolverSigno(gestor, teclado, "seco", "pescado-seco", "quien-pesca", "pez-salto");
            Assert.That(seco.EstaRehecho, Is.True);
            Assert.That(seco.PaletaElegida, Is.EqualTo("pesca"),
                "La relectura de seco debe cambiar al uso y paleta de quien pesca.");
        }

        static IEnumerator CargarBase()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            Time.captureFramerate = 30;
            yield return null;
            yield return null;
        }

        static void ColocarFrenteASigno(MovimientoFigura figura, SignoEnEscena signo)
        {
            Vector3 destino = signo.Encuadrable.CentroActivacionMundo;
            destino.y = signo.transform.position.y + 0.05f;
            var cc = figura.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            figura.transform.position = destino;
            if (cc) cc.enabled = true;
            Physics.SyncTransforms();
        }

        IEnumerator ResolverSigno(
            GestorDeMundo gestor, Keyboard teclado,
            string idSigno, string idCosa, string idPersona, string idForma)
        {
            SignoEnEscena s = gestor.BuscarSignoEnEscena(idSigno);
            CamaraCompuesta cam = gestor.Camara;
            ControladorDeGramatica ctrl = gestor.Controlador;

            cam.CancelarCelebracion();
            ColocarFrenteASigno(gestor.Movimiento, s);
            cam.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId(idSigno, idCosa), Is.True);
            Assert.That(ctrl.TrazarPorId(idCosa, idPersona), Is.True);
            Assert.That(ctrl.ProponerFormaPorId(idForma), Is.True);
            yield return null;

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 20 && cam.EstaEncuadrando; i++) yield return null;
            entrada.Release(teclado.wKey);
            yield return null;

            Assert.That(s.EstaRehecho, Is.True, $"No se pudo resolver {idSigno}.");
        }
    }
}
