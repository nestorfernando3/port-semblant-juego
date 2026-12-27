using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de juego del Mundo 2 (Almacenes del muelle): recorrido completo con ratón,
    /// recorrido con mando y segundo uso del saco de café, transición real desde el Mundo 1 con
    /// guardado, Continuar y Empezar de nuevo hasta el muelle, y secuencias aleatorias sin atasco.
    /// </summary>
    public sealed class PruebasMundo2
    {
        InputTestFixture entrada;
        string rutaGuardado;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-juego-mundo2-" + Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            entrada?.TearDown();
            if (!string.IsNullOrEmpty(rutaGuardado) && File.Exists(rutaGuardado))
                File.Delete(rutaGuardado);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator RecorridoCompletoMundo2ConRaton()
        {
            Mouse raton = InputSystem.AddDevice<Mouse>();
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarAlmacenes();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-2"));
            Assert.That(SceneManager.GetSceneByName("Almacenes").isLoaded, Is.True);
            Assert.That(SceneManager.GetSceneByName("Mercado").isLoaded, Is.False);
            Assert.That(GameObject.Find("Cartel: Figura de círculo cerrado (Mercancía)"), Is.Not.Null);
            Assert.That(GameObject.Find("Dibujo de habitantes: La que inspecciona"), Is.Not.Null);
            Assert.That(gestor.MundoActivo.luz, Is.Not.Null);
            Assert.That(gestor.MundoActivo.luz.activa, Is.True);
            Assert.That(gestor.HoraDelDia.FraccionAmanecer, Is.EqualTo(1f).Within(0.01f));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);

            // 1. Umbral: huellas de pintura fresca hasta unos zapatos, con vuelta y reanudación en el rastro.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-huellas");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, umbral);
            Assert.That(umbral.HuellasVisiblesCount, Is.EqualTo(1));

            yield return ArrastrarConRaton(ctrl, raton, "umbral-huellas", "huella-pintura-1");
            yield return null;
            Assert.That(umbral.HuellasVisiblesCount, Is.EqualTo(2));
            Assert.That(ctrl.EstaSiguiendoRastro, Is.True, "La cámara debe seguir la huella fuera del primer cuadro.");

            Assert.That(ctrl.VolverEnRastro(), Is.True);
            Assert.That(ctrl.EstaSiguiendoRastro, Is.False);
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.SeguirRastroActual(), Is.True);
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            yield return ArrastrarConRaton(ctrl, raton, "huella-pintura-1", "huella-pintura-2");
            yield return null;
            Assert.That(gestor.Gramatica.RastroCompleto, Is.True);
            Assert.That(ctrl.EstaSiguiendoRastro, Is.False);
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            yield return ArrastrarConRaton(ctrl, raton, "umbral-huellas", "quien-repinta");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "rastro-pintura");
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(umbral.PaletaElegida, Is.EqualTo("pintura"));
            Assert.That(cam.EstaCelebrando, Is.True, "El color y el gesto deben verse dentro del cuadro tras soltar.");
            Assert.That(figura.Bloqueado, Is.False);

            // 2. Desarrollo: tres cajas selladas «Produit de France» (Distinguir + Rastrear melaza, sal y tierra roja).
            SignoEnEscena cajas = gestor.BuscarSignoEnEscena("desarrollo-cajas");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, cajas);
            bool distinguio = false;
            ctrl.AlDistinguir += _ => distinguio = true;

            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-cajas", "caja-sello-gemelo");
            Assert.That(distinguio, Is.True, "Unir las dos etiquetas iguales debe ejecutar Distinguir.");

            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-cajas", "huella-melaza");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-melaza", "huella-sal");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-sal", "huella-tierra");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(gestor.Gramatica.RastroCompleto, Is.True);

            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-cajas", "quien-estiba-cajas");
            yield return PulsarFormaConRaton(ctrl, raton, "carga-mar-sal");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(cajas.EstaRehecho, Is.True);
            Assert.That(cajas.PaletaElegida, Is.EqualTo("estiba"));

            // 3. Clave (El saco de café): absorción por Falta.Huella sin rastro, reintento inmediato y Uso 1 (quien-cultiva).
            SignoEnEscena cafe = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, cafe);

            yield return ArrastrarConRaton(ctrl, raton, "clave-saco-cafe", "quien-cultiva");
            yield return null;
            Assert.That(ctrl.AvisoDebilActivo, Is.True);
            yield return PulsarFormaConRaton(ctrl, raton, "saco-mano");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True, "Sin seguir el rastro el simulacro debe absorber el intento.");
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Huella));
            Assert.That(cam.EstaEncuadrando, Is.True);

            yield return ArrastrarConRaton(ctrl, raton, "clave-saco-cafe", "huella-mano");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-mano", "huella-polvo-1");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-polvo-1", "huella-polvo-2");
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            Assert.That(gestor.Gramatica.RastroCompleto, Is.True);
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(ctrl.AvisoDebilActivo, Is.False);
            yield return PulsarFormaConRaton(ctrl, raton, "saco-mano");
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(cafe.EstaRehecho, Is.True);
            Assert.That(cafe.PaletaElegida, Is.EqualTo("cultiva"));
            Assert.That(gestor.Figura.TieneMancha, Is.True);
            Assert.That(gestor.Figura.Definicion, Is.GreaterThanOrEqualTo(0.2f));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True, "Rehacer el saco de café debe abrir la salida a El Pasaje.");

            // 4. Relectura del letrero del hielo hasta la cámara frigorífica.
            SignoEnEscena hielo = gestor.BuscarSignoEnEscena("relectura-hielo");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, hielo);
            yield return ArrastrarConRaton(ctrl, raton, "relectura-hielo", "huella-frio-1");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-frio-1", "huella-frio-2");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-frio-2", "huella-frio-3");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "relectura-hielo", "quien-cuida-frigorifico");
            yield return PulsarFormaConRaton(ctrl, raton, "hielo-frigorifico");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(hielo.EstaRehecho, Is.True);
            Assert.That(hielo.PaletaElegida, Is.EqualTo("frigorifico"));

            // 5. Cruza la salida abierta caminando con teclado hacia El Pasaje (+X mundo).
            SalidaDeMundo salidaPasaje = gestor.SalidaActiva;
            yield return CruzarSalidaHaciaPasajeConTeclado(figura, cam, teclado, salidaPasaje);
            Assert.That(salidaPasaje.HaSidoCruzada, Is.True);
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator RecorridoMundo2ConMandoYDosUsosDelSacoDeCafe()
        {
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            yield return CargarAlmacenes();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;
            ctrl.AlternarTrazado = true;

            // 1. Umbral con mando en modo alternar trazado.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-huellas");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, umbral);
            yield return VincularConMando(ctrl, mando, "umbral-huellas", "huella-pintura-1");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "huella-pintura-1", "huella-pintura-2");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "umbral-huellas", "quien-repinta");
            yield return ElegirFormaConMando(ctrl, mando, "trazo-fresco");
            yield return SoltarConMando(mando, cam);
            Assert.That(umbral.EstaRehecho, Is.True);

            // 2. Clave (Uso 2: quien-carga, paleta añil, óxido y hueso) con mando.
            SignoEnEscena cafe = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, cafe);
            yield return VincularConMando(ctrl, mando, "clave-saco-cafe", "huella-mano");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "huella-mano", "huella-polvo-1");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "huella-polvo-1", "huella-polvo-2");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "clave-saco-cafe", "quien-carga");
            yield return ElegirFormaConMando(ctrl, mando, "lona-muelle");
            yield return SoltarConMando(mando, cam);

            Assert.That(cafe.EstaRehecho, Is.True);
            Assert.That(cafe.PaletaElegida, Is.EqualTo("carga"), "El segundo uso del saco de café debe activar la paleta 'carga'.");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 3. Relectura del signo clave hacia el primer uso (quien-cultiva) con mando.
            yield return AcercarYEncuadrarConMando(figura, cam, mando, cafe);
            yield return VincularConMando(ctrl, mando, "clave-saco-cafe", "huella-mano");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "huella-mano", "huella-polvo-1");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "huella-polvo-1", "huella-polvo-2");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "clave-saco-cafe", "quien-cultiva");
            yield return ElegirFormaConMando(ctrl, mando, "rastro-cafe");
            yield return SoltarConMando(mando, cam);

            Assert.That(cafe.EstaRehecho, Is.True);
            Assert.That(cafe.PaletaElegida, Is.EqualTo("cultiva"), "La relectura del signo clave debe cambiar a la paleta 'cultiva'.");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TransicionRealDesdeMundo1GuardarContinuarYEmpezarDeNuevoHastaElMuelle()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            // Arranca en escenas reales del Mundo 1 (Base + Muelle + Mercado).
            yield return CargarBase();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-1"));

            // Completa el umbral y los cuatro signos clave del Mundo 1 (incluido «hielo») para abrir la salida real.
            string[][] claveM1 =
            {
                new[] { "umbral-cestas", "gaviotas-del-mar", "quien-recoge-cestas", "gaviota" },
                new[] { "seco", "pescado-seco", "quien-seca", "pescado-tendido" },
                new[] { "vivo", "pescado-vivo", "quien-lo-trae-vivo", "cola" },
                new[] { "frito", "pescado-frito", "quien-frie", "sarten" },
                new[] { "hielo", "hielo-en-bloque", "quien-vende-hielo", "bloque" },
            };
            foreach (string[] paso in claveM1)
            {
                SignoEnEscena s = gestor.BuscarSignoEnEscena(paso[0]);
                ColocarFrenteASigno(figura, s);
                cam.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
                yield return null;
                Assert.That(ctrl.TrazarPorId(paso[0], paso[1]), Is.True);
                Assert.That(ctrl.TrazarPorId(paso[1], paso[2]), Is.True);
                Assert.That(ctrl.ProponerFormaPorId(paso[3]), Is.True);
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(s.EstaRehecho, Is.True);
            }

            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);

            // Cruza la salida del Mercado caminando: dispara TransicionarAMundo hacia Almacenes reales.
            cam.CancelarCelebracion();
            MoverFiguraA(figura, new Vector3(0f, 0.05f, 42.5f));
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 120 && !gestor.EnTransicionDeMundo && gestor.MundoActivo.idMundo == "mundo-1"; i++)
                yield return null;
            entrada.Release(teclado.wKey);

            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo && gestor.MundoActivo != null && gestor.MundoActivo.idMundo == "mundo-2");
            yield return null;

            Assert.That(SceneManager.GetSceneByName("Almacenes").isLoaded, Is.True, "Al cruzar la salida debe cargarse Almacenes.");
            Assert.That(SceneManager.GetSceneByName("Mercado").isLoaded, Is.False, "Mercado debe descargarse al entrar en Almacenes.");
            Assert.That(SceneManager.GetSceneByName("Muelle").isLoaded, Is.False, "Muelle debe descargarse al salir del Mundo 1.");

            // El elemento entre mundos «hielo-del-mercado» debe reconocer que «hielo» ya se rehízo en el Mundo 1.
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-hielo");
            Assert.That(relectura, Is.Not.Null);
            PuntoDeElemento refHielo = relectura.BuscarPunto("hielo-del-mercado");
            Assert.That(refHielo, Is.Not.Null);
            Assert.That(refHielo.OrigenRehecho, Is.True, "El elemento entre mundos debe reflejar el hielo rehecho del Mercado.");

            // Rehace el umbral y el signo clave del Mundo 2 (clave-saco-cafe -> quien-cultiva) y guarda en disco.
            SignoEnEscena umbralM2 = gestor.BuscarSignoEnEscena("umbral-huellas");
            ColocarFrenteASigno(figura, umbralM2);
            cam.IntentarEncuadrarSigno(umbralM2.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("umbral-huellas", "huella-pintura-1"), Is.True);
            Assert.That(ctrl.TrazarPorId("huella-pintura-1", "huella-pintura-2"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-huellas", "quien-repinta"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("trazo-fresco"), Is.True);
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(umbralM2.EstaRehecho, Is.True);

            SignoEnEscena cafe = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            ColocarFrenteASigno(figura, cafe);
            cam.IntentarEncuadrarSigno(cafe.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "huella-mano"), Is.True);
            Assert.That(ctrl.TrazarPorId("huella-mano", "huella-polvo-1"), Is.True);
            Assert.That(ctrl.TrazarPorId("huella-polvo-1", "huella-polvo-2"), Is.True);
            Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "quien-cultiva"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("saco-mano"), Is.True);
            yield return null;
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(cafe.EstaRehecho, Is.True);
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(0.4f).Within(0.001f), "Dos mundos deben sumar 0,4 de definición.");
            Assert.That(gestor.Figura.CantidadManchas, Is.EqualTo(2));
            gestor.GuardarProgreso();
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);

            // Recarga desde Base y usa ContinuarYEsperar: debe regresar a Almacenes con el saco rehecho y la salida abierta.
            yield return CargarBase();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            yield return gestor.ContinuarYEsperar();
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-2"));
            Assert.That(SceneManager.GetSceneByName("Almacenes").isLoaded, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("clave-saco-cafe").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("clave-saco-cafe").PaletaElegida, Is.EqualTo("cultiva"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(gestor.Figura.CantidadManchas, Is.EqualTo(2));

            Assert.That(gestor.EstaSignoRehechoEnPartida("mundo-1", "seco"), Is.True,
                "Continuar en otro mundo no puede borrar lo rehecho en el primero.");

            // «Empezar de nuevo» desde Almacenes debe volver al muelle del primer mundo limpio de manchas y progreso.
            gestor.EmpezarDeNuevo();
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo && gestor.MundoActivo != null && gestor.MundoActivo.idMundo == "mundo-1");
            yield return null;

            Assert.That(gestor.Progreso.ExisteGuardado, Is.False);
            Assert.That(SceneManager.GetSceneByName("Muelle").isLoaded, Is.True);
            Assert.That(SceneManager.GetSceneByName("Mercado").isLoaded, Is.True);
            Assert.That(SceneManager.GetSceneByName("Almacenes").isLoaded, Is.False);
            Assert.That(gestor.Figura.Definicion, Is.Zero);
            Assert.That(gestor.Figura.CantidadManchas, Is.Zero);
            Assert.That(Vector3.Distance(gestor.Figura.transform.position, new Vector3(0f, 0.05f, -56f)), Is.LessThan(1.0f),
                "Empezar de nuevo debe devolver la figura al muelle del primer mundo.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SecuenciasAleatoriasMundo2ConSemillaFijaNuncaAtascan(
            [Values(201, 202, 203)] int semilla)
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            yield return CargarAlmacenes();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;

            string[] idsSignos = { "umbral-huellas", "desarrollo-cajas", "clave-saco-cafe", "relectura-hielo" };
            var azar = new System.Random(semilla);

            for (int paso = 0; paso < 60; paso++)
            {
                int op = azar.Next(9);
                switch (op)
                {
                    case 0:
                        if (!cam.EstaEncuadrando)
                        {
                            SignoEnEscena elegido = gestor.BuscarSignoEnEscena(idsSignos[azar.Next(idsSignos.Length)]);
                            if (elegido && (!elegido.EstaRehecho || elegido.PermiteRelectura))
                            {
                                ColocarFrenteASigno(figura, elegido);
                                cam.IntentarEncuadrarSigno(elegido.Encuadrable, inmediato: true);
                            }
                        }
                        break;
                    case 1:
                        if (cam.EstaEncuadrando && ctrl.SignoActivo && ctrl.SignoActivo.Puntos.Count >= 2)
                        {
                            var pts = ctrl.SignoActivo.Puntos;
                            ctrl.TrazarPorId(pts[azar.Next(pts.Count)].IdElemento, pts[azar.Next(pts.Count)].IdElemento);
                        }
                        break;
                    case 2:
                        if (cam.EstaEncuadrando && ctrl.SignoActivo && ctrl.SignoActivo.Datos.formas.Length > 0)
                        {
                            var fs = ctrl.SignoActivo.Datos.formas;
                            ctrl.ProponerFormaPorId(fs[azar.Next(fs.Length)].id);
                        }
                        break;
                    case 3:
                        if (cam.EstaEncuadrando)
                            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: ctrl.AvisoDebilActivo);
                        break;
                    case 4:
                        if (cam.EstaEncuadrando) ctrl.VolverEnRastro();
                        break;
                    case 5:
                        if (cam.EstaEncuadrando) ctrl.SeguirRastroActual();
                        break;
                    case 6:
                        if (cam.EstaEncuadrando)
                        {
                            entrada.PressAndRelease(teclado.escapeKey);
                            yield return null;
                        }
                        break;
                    case 7:
                        ctrl.AlternarTrazado = !ctrl.AlternarTrazado;
                        break;
                    case 8:
                        if (!cam.EstaEncuadrando)
                        {
                            gestor.GuardarProgreso();
                            gestor.Continuar();
                        }
                        break;
                }
                yield return null;
            }

            if (cam.EstaEncuadrando) cam.SalirDeSigno(inmediato: true);
            if (gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre) gestor.Gramatica.Abandonar();
            Assert.That(figura.Bloqueado, Is.False, $"La figura quedó bloqueada tras semilla {semilla}.");

            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-huellas");
            if (!umbral.EstaRehecho)
            {
                ColocarFrenteASigno(figura, umbral);
                cam.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
                yield return null;
                Assert.That(ctrl.TrazarPorId("umbral-huellas", "huella-pintura-1"), Is.True);
                Assert.That(ctrl.TrazarPorId("huella-pintura-1", "huella-pintura-2"), Is.True);
                Assert.That(ctrl.TrazarPorId("umbral-huellas", "quien-repinta"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("trazo-fresco"), Is.True);
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(umbral.EstaRehecho, Is.True, $"umbral-huellas quedó atascado tras semilla {semilla}.");
            }

            SignoEnEscena clave = gestor.BuscarSignoEnEscena("clave-saco-cafe");
            if (!clave.EstaRehecho)
            {
                ColocarFrenteASigno(figura, clave);
                cam.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
                yield return null;
                Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "huella-mano"), Is.True);
                Assert.That(ctrl.TrazarPorId("huella-mano", "huella-polvo-1"), Is.True);
                Assert.That(ctrl.TrazarPorId("huella-polvo-1", "huella-polvo-2"), Is.True);
                Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "quien-cultiva"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("saco-mano"), Is.True);
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(clave.EstaRehecho, Is.True, $"clave-saco-cafe quedó atascado tras semilla {semilla}.");
            }

            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True, $"La salida no se abrió tras semilla {semilla}.");
        }

        // ---- Ayudantes ----

        static IEnumerator CargarBase()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = UnityEngine.Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            Time.captureFramerate = 30;
            yield return null;
            yield return null;
        }

        IEnumerator CargarAlmacenes()
        {
            yield return CargarBase();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            yield return gestor.IrAMundo("Almacenes");
            yield return null;
        }

        static void MoverFiguraA(MovimientoFigura figura, Vector3 destino)
        {
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            destino.y = 0.05f;
            figura.transform.position = destino;
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        static void ColocarFrenteASigno(MovimientoFigura figura, SignoEnEscena signo) =>
            MoverFiguraA(figura, signo.Encuadrable.CentroActivacionMundo);

        IEnumerator AcercarYEncuadrarConTeclado(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, SignoEnEscena signo)
        {
            cam.CancelarCelebracion();
            ColocarFrenteASigno(figura, signo);
            yield return null;
            yield return null;
            entrada.PressAndRelease(teclado.eKey);
            yield return null;
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True, $"No encuadró {signo.name} con teclado.");
        }

        IEnumerator AcercarYEncuadrarConMando(MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, SignoEnEscena signo)
        {
            cam.CancelarCelebracion();
            ColocarFrenteASigno(figura, signo);
            yield return null;
            yield return null;
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(cam.EstaEncuadrando, Is.True, $"No encuadró {signo.name} con mando.");
        }

        IEnumerator ArrastrarConRaton(ControladorDeGramatica ctrl, Mouse raton, string idA, string idB)
        {
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idA, false, out Vector2 posA), Is.True, $"No se halló {idA} en pantalla.");
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idB, false, out Vector2 posB), Is.True, $"No se halló {idB} en pantalla.");

            entrada.Set(raton.position, posA);
            entrada.Set(raton.delta, new Vector2(2f, 0f));
            yield return null;
            entrada.Press(raton.leftButton);
            yield return null;

            Vector2 medio = Vector2.Lerp(posA, posB, 0.5f);
            entrada.Set(raton.position, medio);
            entrada.Set(raton.delta, medio - posA);
            yield return null;

            entrada.Set(raton.position, posB);
            entrada.Set(raton.delta, posB - medio);
            yield return null;

            entrada.Release(raton.leftButton);
            yield return null;
        }

        IEnumerator PulsarFormaConRaton(ControladorDeGramatica ctrl, Mouse raton, string idForma)
        {
            yield return null;
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idForma, true, out Vector2 pos), Is.True, $"No se halló la forma {idForma}.");
            entrada.Set(raton.position, pos);
            entrada.Set(raton.delta, new Vector2(1f, 0f));
            yield return null;
            entrada.PressAndRelease(raton.leftButton);
            yield return null;
        }

        IEnumerator SoltarConTeclado(Keyboard teclado, CamaraCompuesta cam, bool esperarAbsorcion = false)
        {
            entrada.Press(teclado.wKey);
            for (int i = 0; i < 20 && cam.EstaEncuadrando; i++)
            {
                yield return null;
                if (esperarAbsorcion && i >= 12) break;
            }
            entrada.Release(teclado.wKey);
            yield return null;
        }

        IEnumerator NavegarMandoHasta(ControladorDeGramatica ctrl, Gamepad mando, string idDestino, bool esForma)
        {
            for (int intento = 0; intento < 22; intento++)
            {
                if (ctrl.CandidatoEnfocadoId == idDestino && ctrl.CandidatoEnfocadoEsForma == esForma)
                    yield break;

                Assert.That(ctrl.ObtenerPosicionEnPantalla(idDestino, esForma, out Vector2 dest), Is.True,
                    $"No se halló {idDestino} (forma={esForma}) en pantalla.");
                ctrl.ObtenerPosicionEnPantalla(ctrl.CandidatoEnfocadoId, ctrl.CandidatoEnfocadoEsForma, out Vector2 orig);
                Vector2 dir = (dest - orig).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;

                bool cardinal = Mathf.Abs(dir.x) > 0.85f || Mathf.Abs(dir.y) > 0.85f;
                if (cardinal)
                {
                    var boton = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y)
                        ? (dir.x >= 0f ? mando.dpad.right : mando.dpad.left)
                        : (dir.y >= 0f ? mando.dpad.up : mando.dpad.down);
                    entrada.Press(boton);
                    yield return null;
                    entrada.Release(boton);
                }
                else
                {
                    entrada.Set(mando.rightStick, dir);
                    yield return null;
                    entrada.Set(mando.rightStick, Vector2.zero);
                }
                yield return null;
            }
            Assert.Fail($"El mando no alcanzó {idDestino} (actual: {ctrl.CandidatoEnfocadoId}).");
        }

        IEnumerator VincularConMando(ControladorDeGramatica ctrl, Gamepad mando, string idA, string idB)
        {
            yield return NavegarMandoHasta(ctrl, mando, idA, false);
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
            yield return NavegarMandoHasta(ctrl, mando, idB, false);
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
        }

        IEnumerator ElegirFormaConMando(ControladorDeGramatica ctrl, Gamepad mando, string idForma)
        {
            yield return null;
            yield return NavegarMandoHasta(ctrl, mando, idForma, true);
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
        }

        IEnumerator SoltarConMando(Gamepad mando, CamaraCompuesta cam, bool esperarAbsorcion = false)
        {
            entrada.Set(mando.leftStick, Vector2.up);
            for (int i = 0; i < 20 && cam.EstaEncuadrando; i++)
            {
                yield return null;
                if (esperarAbsorcion && i >= 12) break;
            }
            entrada.Set(mando.leftStick, Vector2.zero);
            yield return null;
        }

        IEnumerator CruzarSalidaHaciaPasajeConTeclado(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, SalidaDeMundo salida)
        {
            cam.CancelarCelebracion();
            MoverFiguraA(figura, new Vector3(69.2f, 0.05f, 68.5f));
            cam.Actualizar(0f, inmediato: true);
            salida.AplicarEstado(true, inmediato: true);
            yield return null;

            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * Vector3.right;
            var teclaX = local.x > 0.25f ? teclado.dKey : (local.x < -0.25f ? teclado.aKey : null);
            var teclaZ = local.z > 0.25f ? teclado.wKey : (local.z < -0.25f ? teclado.sKey : null);
            if (teclaX == null && teclaZ == null) teclaZ = teclado.wKey;

            if (teclaX != null) entrada.Press(teclaX);
            if (teclaZ != null) entrada.Press(teclaZ);
            for (int i = 0; i < 120 && !salida.HaSidoCruzada; i++)
                yield return null;
            if (teclaX != null) entrada.Release(teclaX);
            if (teclaZ != null) entrada.Release(teclaZ);
            yield return null;
        }
    }
}
