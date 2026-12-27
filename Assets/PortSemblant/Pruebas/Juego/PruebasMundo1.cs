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
    /// Pruebas de juego completas del Mundo 1:
    /// recorrido entero con entradas simuladas de ratón, recorrido entero con mando,
    /// y secuencias aleatorias con semilla fija que nunca dejan la partida atascada.
    /// </summary>
    public sealed class PruebasMundo1
    {
        InputTestFixture entrada;
        string rutaGuardado;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-juego-mundo1-" + Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            entrada?.TearDown();
            if (!string.IsNullOrEmpty(rutaGuardado) && File.Exists(rutaGuardado))
                File.Delete(rutaGuardado);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RecorridoCompletoConRaton()
        {
            Mouse raton = InputSystem.AddDevice<Mouse>();
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarJuego();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            // Comprueba prólogo en el muelle, transición de hora del día y que F1-F3 ya no cambian la cámara.
            Assert.That(GameObject.Find("Prólogo: Cartel de círculo cerrado"), Is.Not.Null);
            Assert.That(gestor.HoraDelDia, Is.Not.Null, "Falta HoraDelDia en la escena base.");
            Assert.That(gestor.HoraDelDia.FraccionAmanecer, Is.LessThan(0.1f), "El prólogo debe empezar antes del amanecer.");
            Assert.That(cam.Modo, Is.EqualTo(ModoCamara.ConMargen));
            entrada.PressAndRelease(teclado.f1Key);
            yield return null;
            entrada.PressAndRelease(teclado.f3Key);
            yield return null;
            Assert.That(cam.Modo, Is.EqualTo(ModoCamara.ConMargen), "Las teclas F1 a F3 deben estar retiradas.");

            // 1. Umbral de las dos cestas: distinguir, enlazar, proponer y soltar caminando.
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, gestor.BuscarSignoEnEscena("umbral-cestas"));
            bool distinguio = false;
            ctrl.AlDistinguir += _ => distinguio = true;

            yield return ArrastrarConRaton(ctrl, raton, "umbral-cestas", "umbral-cesta-vacia");
            Assert.That(distinguio, Is.True, "Unir las dos cestas debe ejecutar Distinguir.");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-cestas", "gaviotas-del-mar");
            yield return ArrastrarConRaton(ctrl, raton, "gaviotas-del-mar", "quien-recoge-cestas");
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(ctrl.FormasVisibles, Is.True);
            yield return PulsarFormaConRaton(ctrl, raton, "gaviota");
            yield return SoltarConTeclado(teclado, cam);

            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-cestas");
            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(umbral.LineasTenuesVisibles, Is.GreaterThanOrEqualTo(2));
            Assert.That(cam.EstaCelebrando, Is.True, "Al soltar, la cámara debe mantenerse en el cuadro mientras avanza el color.");
            Assert.That(figura.Bloqueado, Is.False, "La figura debe quedar libre mientras se celebra el signo.");

            // 2. Signo clave («seco»): prueba de borrado al retrazar, aviso débil en AvisoSimulacro, absorción y reintento inmediato.
            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, seco);
            Assert.That(gestor.HoraDelDia.FraccionAmanecer, Is.GreaterThan(0.99f), "Al llegar al mercado debe ser amanecer pleno.");

            yield return ArrastrarConRaton(ctrl, raton, "seco", "pescado-seco");
            Assert.That(gestor.Gramatica.Vinculos.Count, Is.EqualTo(1));
            // Trazar de nuevo la misma línea la borra.
            yield return ArrastrarConRaton(ctrl, raton, "seco", "pescado-seco");
            Assert.That(gestor.Gramatica.Vinculos.Count, Is.Zero, "Trazar de nuevo la misma línea debe borrarla.");

            // Vínculo débil sin persona -> aviso visual y melodía real de AvisoSimulacro + absorción al soltar.
            yield return ArrastrarConRaton(ctrl, raton, "seco", "pescado-seco");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(ctrl.AvisoDebilActivo, Is.True);
            Assert.That(ctrl.DebilidadDelVinculo, Is.GreaterThan(0.9f));
            Assert.That(gestor.AvisoSimulacro, Is.Not.Null, "Debe existir AvisoSimulacro montado en la escena.");
            Assert.That(gestor.AvisoSimulacro.Valor, Is.GreaterThan(0.9f));

            yield return PulsarFormaConRaton(ctrl, raton, "pescado-tendido");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True, "Soltar con firmeza débil debe mostrar el cartel de absorción.");
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.QuienLaUsa));
            Assert.That(cam.EstaEncuadrando, Is.True, "Tras la absorción el reintento debe ser inmediato en el mismo cuadro.");

            // Reintento inmediato completando el vínculo con quien seca.
            yield return ArrastrarConRaton(ctrl, raton, "pescado-seco", "quien-seca");
            yield return null;
            Assert.That(ctrl.AbsorcionVisible, Is.False);
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(ctrl.AvisoDebilActivo, Is.False);
            Assert.That(ctrl.DebilidadDelVinculo, Is.EqualTo(0f));
            Assert.That(gestor.AvisoSimulacro.Valor, Is.EqualTo(0f));

            yield return PulsarFormaConRaton(ctrl, raton, "pescado-tendido");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(seco.EstaRehecho, Is.True);
            Assert.That(seco.PaletaElegida, Is.EqualTo("seco"));
            Assert.That(gestor.AvisoSimulacro.EstaSonando, Is.False, "La melodía de aviso debe cortarse al rehacer.");
            Assert.That(cam.EstaCelebrando, Is.True);
            Assert.That(gestor.Figura.Definicion, Is.GreaterThanOrEqualTo(0.2f));
            Assert.That(gestor.Figura.TieneMancha, Is.True);

            // 3. Resto de letreros de pescado y los toldos (desarrollo).
            yield return CompletarSignoConRaton(figura, cam, teclado, raton, gestor, "vivo", "pescado-vivo", "quien-lo-trae-vivo", "cola");
            yield return CompletarSignoConRaton(figura, cam, teclado, raton, gestor, "frito", "pescado-frito", "quien-frie", "sarten");
            yield return CompletarSignoConRaton(figura, cam, teclado, raton, gestor, "hielo", "hielo-en-bloque", "quien-vende-hielo", "bloque");
            yield return CompletarSignoConRaton(figura, cam, teclado, raton, gestor, "toldos", "lona-de-sombra", "quien-tiende-toldo", "franjas");

            Assert.That(gestor.BuscarSignoEnEscena("toldos").VecinosAlterados, Is.True, "Cambiar los toldos debe alterar a los vecinos.");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True, "Al rehacer los signos clave debe abrirse la salida hacia los almacenes.");

            // Cruza la salida abierta jugando con teclado real hacia los almacenes.
            yield return CruzarSalidaJugando(figura, cam, teclado, gestor);
            Assert.That(gestor.SalidaActiva.HaSidoCruzada, Is.True);
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);

            // 4. Recarga y Continuar: verifica que se recupera todo el progreso y la paleta elegida.
            yield return CargarJuego();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            Assert.That(gestor.Continuar(), Is.True, "Debe poder continuar desde el guardado automático.");
            yield return null;
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);
            // Cruzar la salida deja la partida en el mundo siguiente; al volver, el primero conserva lo rehecho.
            if (gestor.MundoActivo.idMundo != "mundo-1") yield return gestor.IrAMundo("mundo-1");
            Assert.That(gestor.BuscarSignoEnEscena("umbral-cestas").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("seco").PaletaElegida, Is.EqualTo("seco"));
            Assert.That(gestor.BuscarSignoEnEscena("seco").LineasTenuesVisibles, Is.GreaterThanOrEqualTo(2));
            Assert.That(gestor.BuscarSignoEnEscena("vivo").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("frito").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("hielo").EstaRehecho, Is.True);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 5. Empezar de nuevo y comprobar el segundo uso del signo clave (quien-pesca).
            gestor.EmpezarDeNuevo();
            yield return null;
            Assert.That(gestor.Progreso.ExisteGuardado, Is.False);
            Assert.That(gestor.BuscarSignoEnEscena("seco").EstaRehecho, Is.False);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);

            yield return CompletarSignoConRaton(figura, cam, teclado, raton, gestor, "seco", "pescado-seco", "quien-pesca", "pez-salto");
            SignoEnEscena secoNuevo = gestor.BuscarSignoEnEscena("seco");
            Assert.That(secoNuevo.EstaRehecho, Is.True);
            Assert.That(secoNuevo.PaletaElegida, Is.EqualTo("pesca"), "El segundo uso del signo clave debe activar la paleta de quien pesca.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RecorridoCompletoConMando()
        {
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            yield return CargarJuego();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            // Prueba con la opción de alternar trazado activada en mando.
            ctrl.AlternarTrazado = true;

            // 1. Umbral de las dos cestas con mando.
            yield return AcercarYEncuadrarConMando(figura, cam, mando, gestor.BuscarSignoEnEscena("umbral-cestas"));
            yield return VincularConMandoAlternar(ctrl, mando, "umbral-cestas", "umbral-cesta-vacia");
            yield return VincularConMandoAlternar(ctrl, mando, "umbral-cestas", "gaviotas-del-mar");
            yield return VincularConMandoAlternar(ctrl, mando, "gaviotas-del-mar", "quien-recoge-cestas");
            yield return ElegirFormaConMando(ctrl, mando, "ola-cesta");
            yield return SoltarConMando(mando, cam);
            Assert.That(gestor.BuscarSignoEnEscena("umbral-cestas").EstaRehecho, Is.True);

            // 2. Signo clave («seco») con absorción previa y luego primer uso (quien-pesca) con mando.
            SignoEnEscena seco = gestor.BuscarSignoEnEscena("seco");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, seco);
            yield return VincularConMandoAlternar(ctrl, mando, "seco", "pescado-seco");
            yield return ElegirFormaConMando(ctrl, mando, "pez-salto");
            yield return SoltarConMando(mando, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.QuienLaUsa));

            yield return VincularConMandoAlternar(ctrl, mando, "pescado-seco", "quien-pesca");
            yield return ElegirFormaConMando(ctrl, mando, "pez-salto");
            yield return SoltarConMando(mando, cam);
            Assert.That(seco.EstaRehecho, Is.True);
            Assert.That(seco.PaletaElegida, Is.EqualTo("pesca"));

            // 3. Los otros tres letreros de pescado con mando.
            yield return CompletarSignoConMando(figura, cam, mando, gestor, "vivo", "pescado-vivo", "quien-lo-trae-vivo", "pescado-en-agua");
            yield return CompletarSignoConMando(figura, cam, mando, gestor, "frito", "pescado-frito", "quien-frie", "pescado-en-aceite");
            yield return CompletarSignoConMando(figura, cam, mando, gestor, "hielo", "hielo-en-bloque", "quien-vende-hielo", "hielo-partido");

            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 4. Recarga, Continuar y comprobar persistencia de la opción alternarTrazado y paleta pesca.
            yield return CargarJuego();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            Assert.That(gestor.Continuar(), Is.True);
            yield return null;
            Assert.That(ctrl.AlternarTrazado, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("seco").PaletaElegida, Is.EqualTo("pesca"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 5. Empezar de nuevo y rehacer el signo clave con el otro uso (quien-seca) usando mando.
            gestor.EmpezarDeNuevo();
            yield return null;
            yield return CompletarSignoConMando(figura, cam, mando, gestor, "seco", "pescado-seco", "quien-seca", "espina");
            Assert.That(gestor.BuscarSignoEnEscena("seco").PaletaElegida, Is.EqualTo("seco"));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator SecuenciasAleatoriasConSemillaFijaNuncaDejanLaPartidaAtascada(
            [Values(101, 202, 303)] int semilla)
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            yield return CargarJuego();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            string[] idsSignos = { "umbral-cestas", "seco", "vivo", "frito", "hielo", "toldos" };
            var azar = new System.Random(semilla);

            for (int paso = 0; paso < 45; paso++)
            {
                int op = azar.Next(8);
                switch (op)
                {
                    case 0:
                        if (!cam.EstaEncuadrando)
                        {
                            SignoEnEscena elegido = gestor.BuscarSignoEnEscena(idsSignos[azar.Next(idsSignos.Length)]);
                            if (elegido && !elegido.EstaRehecho)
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
                        if (cam.EstaEncuadrando)
                        {
                            entrada.PressAndRelease(teclado.escapeKey);
                            yield return null;
                        }
                        break;
                    case 5:
                        ctrl.AlternarTrazado = !ctrl.AlternarTrazado;
                        break;
                    case 6:
                        if (!cam.EstaEncuadrando)
                        {
                            gestor.GuardarProgreso();
                            gestor.Continuar();
                        }
                        break;
                    case 7:
                        if (cam.EstaEncuadrando && ctrl.SignoActivo)
                        {
                            var d = ctrl.SignoActivo.Datos;
                            if (d.usos.Length > 0)
                            {
                                var u = d.usos[azar.Next(d.usos.Length)];
                                ctrl.TrazarPorId(d.idSigno, u.idCosa);
                                ctrl.TrazarPorId(u.idCosa, u.idPersona);
                            }
                        }
                        break;
                }
                yield return null;
            }

            // Recuperación tras las secuencias aleatorias: siempre debe poder salir y completar los cuatro signos clave.
            if (cam.EstaEncuadrando) cam.SalirDeSigno(inmediato: true);
            Assert.That(figura.Bloqueado, Is.False, "La figura quedó bloqueada tras secuencias aleatorias.");

            string[][] requeridos =
            {
                new[] { "umbral-cestas", "gaviotas-del-mar", "quien-recoge-cestas", "gaviota" },
                new[] { "seco", "pescado-seco", "quien-seca", "pescado-tendido" },
                new[] { "vivo", "pescado-vivo", "quien-lo-trae-vivo", "cola" },
                new[] { "frito", "pescado-frito", "quien-frie", "sarten" },
                new[] { "hielo", "hielo-en-bloque", "quien-vende-hielo", "bloque" },
            };

            foreach (string[] c in requeridos)
            {
                SignoEnEscena s = gestor.BuscarSignoEnEscena(c[0]);
                if (s.EstaRehecho) continue;
                ColocarFrenteASigno(figura, s);
                cam.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
                yield return null;
                // Limpia cualquier vínculo previo aleatorio y traza los dos válidos.
                if (gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre)
                {
                    gestor.Gramatica.Abandonar();
                    cam.SalirDeSigno(inmediato: true);
                    cam.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
                    yield return null;
                }
                Assert.That(ctrl.TrazarPorId(c[0], c[1]), Is.True);
                Assert.That(ctrl.TrazarPorId(c[1], c[2]), Is.True);
                Assert.That(ctrl.ProponerFormaPorId(c[3]), Is.True);
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(s.EstaRehecho, Is.True, $"El signo {c[0]} quedó sin salida tras semilla {semilla}.");
            }

            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True, $"La salida no se abrió tras la prueba de atasco con semilla {semilla}.");
        }

        // ---- Ayudantes de entrada simulada real ----

        static IEnumerator CargarJuego()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = UnityEngine.Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);
            Time.captureFramerate = 30;
            yield return null;
            yield return null;
        }

        static void ColocarFrenteASigno(MovimientoFigura figura, SignoEnEscena signo)
        {
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            Vector3 destino = signo.Encuadrable.CentroActivacionMundo;
            destino.y = 0.05f;
            figura.transform.position = destino;
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        IEnumerator AcercarYEncuadrarConTeclado(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, SignoEnEscena signo)
        {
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

            // Arrastra en dos pasos reales hacia el destino.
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
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idForma, true, out Vector2 pos), Is.True, $"No se halló la forma {idForma} en el letrero.");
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

        IEnumerator CompletarSignoConRaton(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Mouse raton,
            GestorDeMundo gestor, string idSigno, string idCosa, string idPersona, string idForma)
        {
            SignoEnEscena signo = gestor.BuscarSignoEnEscena(idSigno);
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, signo);
            yield return ArrastrarConRaton(gestor.Controlador, raton, idSigno, idCosa);
            yield return ArrastrarConRaton(gestor.Controlador, raton, idCosa, idPersona);
            yield return PulsarFormaConRaton(gestor.Controlador, raton, idForma);
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(signo.EstaRehecho, Is.True, $"No se rehízo el signo {idSigno} con ratón.");
        }

        IEnumerator NavegarMandoHasta(ControladorDeGramatica ctrl, Gamepad mando, string idDestino, bool esForma)
        {
            for (int intento = 0; intento < 18; intento++)
            {
                if (ctrl.CandidatoEnfocadoId == idDestino && ctrl.CandidatoEnfocadoEsForma == esForma)
                    yield break;

                Assert.That(ctrl.ObtenerPosicionEnPantalla(idDestino, esForma, out Vector2 dest), Is.True,
                    $"No se halló {idDestino} (forma={esForma}) en pantalla.");
                ctrl.ObtenerPosicionEnPantalla(ctrl.CandidatoEnfocadoId, ctrl.CandidatoEnfocadoEsForma, out Vector2 orig);
                Vector2 dir = (dest - orig).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;

                // Usa cruceta cuando el objetivo está alineado con un eje y palanca derecha para saltos diagonales.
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

        IEnumerator VincularConMandoAlternar(ControladorDeGramatica ctrl, Gamepad mando, string idA, string idB)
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

        IEnumerator CompletarSignoConMando(
            MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando,
            GestorDeMundo gestor, string idSigno, string idCosa, string idPersona, string idForma)
        {
            SignoEnEscena signo = gestor.BuscarSignoEnEscena(idSigno);
            yield return AcercarYEncuadrarConMando(figura, cam, mando, signo);
            yield return VincularConMandoAlternar(gestor.Controlador, mando, idSigno, idCosa);
            yield return VincularConMandoAlternar(gestor.Controlador, mando, idCosa, idPersona);
            yield return ElegirFormaConMando(gestor.Controlador, mando, idForma);
            yield return SoltarConMando(mando, cam);
            Assert.That(signo.EstaRehecho, Is.True, $"No se rehízo el signo {idSigno} con mando.");
        }

        IEnumerator CruzarSalidaJugando(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, GestorDeMundo gestor)
        {
            cam.CancelarCelebracion();
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            figura.transform.position = new Vector3(0f, 0.05f, 41.0f);
            cc.enabled = true;
            Physics.SyncTransforms();
            cam.Actualizar(0f, inmediato: true);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            yield return null;

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 120 && !gestor.SalidaActiva.HaSidoCruzada; i++)
                yield return null;
            entrada.Release(teclado.wKey);
            yield return null;
        }
    }
}
