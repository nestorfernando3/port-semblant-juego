using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Pruebas de juego del Banco de Verbos (ratón, mando, 200 secuencias con semilla fija sin atasco)
    /// y de la cadena de cinco mundos con elementos entre mundos.
    /// </summary>
    public sealed class PruebasBancoDeVerbos
    {
        const string RutaBanco = "Assets/PortSemblant/Escenas/BancoDeVerbos.unity";

        InputTestFixture entrada;
        string rutaGuardado;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-juego-banco-" + Guid.NewGuid().ToString("N") + ".json");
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
        public IEnumerator RecorridoBancoConRaton()
        {
            Mouse raton = InputSystem.AddDevice<Mouse>();
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarBanco();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            // 1. Distinguir con ratón.
            SignoEnEscena sDist = gestor.BuscarSignoEnEscena("banco-distinguir");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, sDist);
            yield return ArrastrarConRaton(ctrl, raton, "banco-distinguir", "banco-distinguir-gemelo");
            yield return ArrastrarConRaton(ctrl, raton, "banco-distinguir", "cosa-distinguir");
            yield return ArrastrarConRaton(ctrl, raton, "cosa-distinguir", "persona-distinguir");
            yield return PulsarFormaConRaton(ctrl, raton, "gaviota");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(sDist.EstaRehecho, Is.True);

            // 2. Rastrear con ratón: huellas en orden, seguimiento del cuadro fuera del primer encuadre y vuelta.
            SignoEnEscena sRast = gestor.BuscarSignoEnEscena("banco-rastrear");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, sRast);
            Assert.That(sRast.HuellasVisiblesCount, Is.EqualTo(1), "Solo debe verse la primera huella al inicio.");

            // Intentar soltar sin rastro completo -> absorción con Falta.Huella.
            yield return ArrastrarConRaton(ctrl, raton, "banco-rastrear", "persona-rastro-a");
            yield return PulsarFormaConRaton(ctrl, raton, "huella");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Huella));

            // Sigue huella-1 -> aparece huella-2 y el cuadro la sigue.
            yield return ArrastrarConRaton(ctrl, raton, "banco-rastrear", "huella-1");
            yield return null;
            Assert.That(sRast.HuellasVisiblesCount, Is.EqualTo(2));
            Assert.That(ctrl.EstaSiguiendoRastro, Is.True, "El cuadro debe seguir a la huella fuera del primer encuadre.");

            // Comprueba que se puede volver al cuadro base y retomar el rastro hacia la siguiente huella.
            Assert.That(ctrl.VolverEnRastro(), Is.True);
            Assert.That(ctrl.EstaSiguiendoRastro, Is.False);
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(ctrl.SeguirRastroActual(), Is.True);
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return ArrastrarConRaton(ctrl, raton, "huella-1", "huella-2");
            yield return null;
            Assert.That(sRast.HuellasVisiblesCount, Is.EqualTo(3));
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            yield return ArrastrarConRaton(ctrl, raton, "huella-2", "huella-3");
            yield return null;
            Assert.That(gestor.Gramatica.RastroCompleto, Is.True);
            Assert.That(ctrl.EstaSiguiendoRastro, Is.False, "Al completar el rastro el cuadro vuelve a la base.");
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "saco");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(sRast.EstaRehecho, Is.True);
            Assert.That(sRast.PaletaElegida, Is.EqualTo("rastro-a"));

            // 3. Desmontar con ratón: cada parte ensancha el marco, 1 parte falla con Falta.Parte, original no se borra.
            SignoEnEscena sDesm = gestor.BuscarSignoEnEscena("banco-desmontar");
            Vector3 escalaInicial = sDesm.EscalaInicialMarco;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, sDesm);
            yield return ArrastrarConRaton(ctrl, raton, "banco-desmontar", "parte-izq");
            yield return ArrastrarConRaton(ctrl, raton, "banco-desmontar", "persona-desmontar-a");
            yield return null;
            Assert.That(sDesm.PartesVisiblesCount, Is.EqualTo(1));
            Assert.That(sDesm.EscalaMarcoAmpliable.x, Is.GreaterThan(escalaInicial.x + 0.1f));

            yield return PulsarFormaConRaton(ctrl, raton, "marco-ampliado");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Parte));

            yield return ArrastrarConRaton(ctrl, raton, "banco-desmontar", "parte-der");
            yield return null;
            Assert.That(sDesm.PartesVisiblesCount, Is.EqualTo(2));
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "marco-ampliado");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(sDesm.EstaRehecho, Is.True);
            Assert.That(sDesm.PaletaElegida, Is.EqualTo("desmontar-a"));
            Assert.That(sDesm.ImagenOriginalDesmontarVisible, Is.True, "La imagen original no debe borrarse al desmontar.");

            // 4. Disputar con ratón: 1 respaldo falla con Falta.Respaldo; 2 respaldos + usuario resiste con impreso intacto debajo.
            SignoEnEscena sDisp = gestor.BuscarSignoEnEscena("banco-disputar");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, sDisp);
            yield return ArrastrarConRaton(ctrl, raton, "banco-disputar", "nombre-a");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-a", "respaldo-a");
            yield return ArrastrarConRaton(ctrl, raton, "banco-disputar", "persona-disputar-a");
            yield return PulsarFormaConRaton(ctrl, raton, "dos-nombres");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Respaldo));

            yield return ArrastrarConRaton(ctrl, raton, "banco-disputar", "nombre-b");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-b", "respaldo-b");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "dos-nombres");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(sDisp.EstaRehecho, Is.True);
            Assert.That(sDisp.PaletaElegida, Is.EqualTo("disputar-a"));
            Assert.That(sDisp.NombresRehechosVisiblesCount, Is.EqualTo(2));
            Assert.That(sDisp.ImpresoBaseDisputarVisible, Is.True, "El impreso debe quedar debajo sin tacharse.");

            // 5. Dudar con ratón: atar a persona -> ExtremoAtado; dejar abierto y quedarse cerca -> sin castigo; apartarse 3 m -> resiste.
            SignoEnEscena sDud = gestor.BuscarSignoEnEscena("banco-dudar");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, sDud);
            yield return ArrastrarConRaton(ctrl, raton, "banco-dudar", "cosa-dudar");
            yield return ArrastrarConRaton(ctrl, raton, "cosa-dudar", "persona-dudar-izq");
            yield return PulsarFormaConRaton(ctrl, raton, "casa-abierta");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.ExtremoAtado));

            // Retraza para borrar la atadura a la persona y arrastra el extremo al vacío.
            yield return ArrastrarConRaton(ctrl, raton, "cosa-dudar", "persona-dudar-izq");
            yield return ArrastrarAlVacioConRaton(ctrl, raton, "cosa-dudar");
            yield return null;
            Assert.That(gestor.Gramatica.TieneExtremoAbierto, Is.True);
            Assert.That(sDud.ExtremoAbiertoVisible, Is.True);
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));

            yield return PulsarFormaConRaton(ctrl, raton, "casa-abierta");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True, "Dudar debe quedar esperando a que el jugador se aparte unos 3 m.");
            Assert.That(sDud.EstaRehecho, Is.False);

            // Se queda encima varios fotogramas: ondea y no pasa nada, sin castigo.
            for (int i = 0; i < 12; i++) yield return null;
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            Assert.That(ctrl.AbsorcionVisible, Is.False);
            Assert.That(sDud.EstaRehecho, Is.False);

            // Se aparta >= 3 m hacia el lado izquierdo (sur, -Z en mundo) -> lo toma persona-dudar-izq.
            yield return CaminarHastaDistancia(figura, cam, teclado, Vector3.back, 3.6f);
            Assert.That(sDud.EstaRehecho, Is.True);
            Assert.That(sDud.PaletaElegida, Is.EqualTo("dudar-izq"));

            // 6. Recarga y Continuar: verifica persistencia de los cinco verbos.
            yield return CargarBanco();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            Assert.That(gestor.Continuar(), Is.True);
            yield return null;
            Assert.That(gestor.BuscarSignoEnEscena("banco-distinguir").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("banco-rastrear").PaletaElegida, Is.EqualTo("rastro-a"));
            Assert.That(gestor.BuscarSignoEnEscena("banco-desmontar").PartesVisiblesCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(gestor.BuscarSignoEnEscena("banco-disputar").NombresRehechosVisiblesCount, Is.EqualTo(2));
            Assert.That(gestor.BuscarSignoEnEscena("banco-dudar").PaletaElegida, Is.EqualTo("dudar-izq"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RecorridoBancoConMando()
        {
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            yield return CargarBanco();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            ctrl.AlternarTrazado = true;

            // 1. Distinguir con mando.
            SignoEnEscena sDist = gestor.BuscarSignoEnEscena("banco-distinguir");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, sDist);
            yield return VincularConMando(ctrl, mando, "banco-distinguir", "cosa-distinguir");
            yield return VincularConMando(ctrl, mando, "cosa-distinguir", "persona-distinguir");
            yield return ElegirFormaConMando(ctrl, mando, "ola-cesta");
            yield return SoltarConMando(mando, cam);
            Assert.That(sDist.EstaRehecho, Is.True);

            // 2. Rastrear con mando (segundo uso: persona-rastro-b).
            SignoEnEscena sRast = gestor.BuscarSignoEnEscena("banco-rastrear");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, sRast);
            yield return VincularConMando(ctrl, mando, "banco-rastrear", "huella-1");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "huella-1", "huella-2");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "huella-2", "huella-3");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "banco-rastrear", "persona-rastro-b");
            yield return ElegirFormaConMando(ctrl, mando, "huella");
            yield return SoltarConMando(mando, cam);
            Assert.That(sRast.EstaRehecho, Is.True);
            Assert.That(sRast.PaletaElegida, Is.EqualTo("rastro-b"));

            // 3. Desmontar con mando (segundo uso: persona-desmontar-b).
            SignoEnEscena sDesm = gestor.BuscarSignoEnEscena("banco-desmontar");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, sDesm);
            yield return VincularConMando(ctrl, mando, "banco-desmontar", "parte-izq");
            yield return VincularConMando(ctrl, mando, "banco-desmontar", "parte-fondo");
            yield return VincularConMando(ctrl, mando, "banco-desmontar", "persona-desmontar-b");
            yield return ElegirFormaConMando(ctrl, mando, "telon");
            yield return SoltarConMando(mando, cam);
            Assert.That(sDesm.EstaRehecho, Is.True);
            Assert.That(sDesm.PaletaElegida, Is.EqualTo("desmontar-b"));

            // 4. Disputar con mando (segundo uso: persona-disputar-b).
            SignoEnEscena sDisp = gestor.BuscarSignoEnEscena("banco-disputar");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, sDisp);
            yield return VincularConMando(ctrl, mando, "banco-disputar", "nombre-a");
            yield return VincularConMando(ctrl, mando, "nombre-a", "respaldo-a");
            yield return VincularConMando(ctrl, mando, "banco-disputar", "nombre-b");
            yield return VincularConMando(ctrl, mando, "nombre-b", "respaldo-b");
            yield return VincularConMando(ctrl, mando, "banco-disputar", "persona-disputar-b");
            yield return ElegirFormaConMando(ctrl, mando, "plaza-canto");
            yield return SoltarConMando(mando, cam);
            Assert.That(sDisp.EstaRehecho, Is.True);
            Assert.That(sDisp.PaletaElegida, Is.EqualTo("disputar-b"));

            // 5. Dudar con mando (suelta sobre el espacio abierto y se aparta hacia la derecha -> dudar-der).
            SignoEnEscena sDud = gestor.BuscarSignoEnEscena("banco-dudar");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, sDud);
            yield return VincularConMando(ctrl, mando, "banco-dudar", "cosa-dudar");
            yield return VincularConMando(ctrl, mando, "cosa-dudar", ControladorDeGramatica.IdExtremoAbierto);
            Assert.That(gestor.Gramatica.TieneExtremoAbierto, Is.True);
            yield return ElegirFormaConMando(ctrl, mando, "hilo-abierto");
            yield return SoltarConMando(mando, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);

            // Se aparta >= 3 m hacia la derecha (norte, +Z en mundo) con palanca izquierda -> dudar-der.
            yield return CaminarConMandoHastaDistancia(figura, cam, mando, Vector3.forward, 3.6f);
            Assert.That(sDud.EstaRehecho, Is.True);
            Assert.That(sDud.PaletaElegida, Is.EqualTo("dudar-der"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator DoscientasSecuenciasConSemillaFijaNuncaAtascanElBanco(
            [Values(2501, 2502)] int semilla)
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            yield return CargarBanco();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            string[] idsSignos = { "banco-distinguir", "banco-rastrear", "banco-desmontar", "banco-disputar", "banco-dudar" };
            var azar = new System.Random(semilla);

            for (int paso = 0; paso < 200; paso++)
            {
                int op = azar.Next(10);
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
                        if (cam.EstaEncuadrando && ctrl.SignoActivo && ctrl.SignoActivo.Datos.verbo == VerboDelSigno.Dudar)
                            ctrl.DejarExtremoAbiertoPorId(azar.Next(2) == 0 ? "cosa-dudar" : "banco-dudar");
                        break;
                    case 3:
                        if (cam.EstaEncuadrando && ctrl.SignoActivo && ctrl.SignoActivo.Datos.formas.Length > 0)
                        {
                            var fs = ctrl.SignoActivo.Datos.formas;
                            ctrl.ProponerFormaPorId(fs[azar.Next(fs.Length)].id);
                        }
                        break;
                    case 4:
                        if (cam.EstaEncuadrando)
                            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: ctrl.AvisoDebilActivo);
                        break;
                    case 5:
                        if (cam.EstaEncuadrando)
                            ctrl.VolverEnRastro();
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
                        if (!cam.EstaEncuadrando && ctrl.EstaEsperandoApartarse)
                        {
                            // Desplaza un tramo corto o largo al azar para cubrir ambos casos de Dudar.
                            float metros = azar.Next(2) == 0 ? 1.2f : 3.6f;
                            MoverFiguraDirecto(figura, figura.transform.position + Vector3.back * metros);
                        }
                        break;
                    case 9:
                        if (!cam.EstaEncuadrando && !ctrl.EstaEsperandoApartarse)
                        {
                            gestor.GuardarProgreso();
                            gestor.Continuar();
                        }
                        break;
                }
                yield return null;
            }

            // Recuperación tras 200 secuencias: la figura nunca queda bloqueada y los 5 signos se pueden completar.
            if (cam.EstaEncuadrando) cam.SalirDeSigno(inmediato: true);
            ctrl.CancelarEsperaDudar();
            if (gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre) gestor.Gramatica.Abandonar();
            Assert.That(figura.Bloqueado, Is.False, "La figura quedó bloqueada tras 200 secuencias aleatorias.");

            // Completa los signos que sigan sin rehacer.
            yield return AsegurarCompletado("banco-distinguir", figura, cam, teclado, gestor, () =>
            {
                ctrl.TrazarPorId("banco-distinguir", "cosa-distinguir");
                ctrl.TrazarPorId("cosa-distinguir", "persona-distinguir");
                ctrl.ProponerFormaPorId("gaviota");
            });
            yield return AsegurarCompletado("banco-rastrear", figura, cam, teclado, gestor, () =>
            {
                ctrl.TrazarPorId("banco-rastrear", "huella-1");
                ctrl.TrazarPorId("huella-1", "huella-2");
                ctrl.TrazarPorId("huella-2", "huella-3");
                ctrl.TrazarPorId("banco-rastrear", "persona-rastro-a");
                ctrl.ProponerFormaPorId("saco");
            });
            yield return AsegurarCompletado("banco-desmontar", figura, cam, teclado, gestor, () =>
            {
                ctrl.TrazarPorId("banco-desmontar", "parte-izq");
                ctrl.TrazarPorId("banco-desmontar", "parte-der");
                ctrl.TrazarPorId("banco-desmontar", "persona-desmontar-a");
                ctrl.ProponerFormaPorId("marco-ampliado");
            });
            yield return AsegurarCompletado("banco-disputar", figura, cam, teclado, gestor, () =>
            {
                ctrl.TrazarPorId("banco-disputar", "nombre-a");
                ctrl.TrazarPorId("nombre-a", "respaldo-a");
                ctrl.TrazarPorId("banco-disputar", "nombre-b");
                ctrl.TrazarPorId("nombre-b", "respaldo-b");
                ctrl.TrazarPorId("banco-disputar", "persona-disputar-a");
                ctrl.ProponerFormaPorId("dos-nombres");
            });

            SignoEnEscena sDud = gestor.BuscarSignoEnEscena("banco-dudar");
            if (!sDud.EstaRehecho)
            {
                ColocarFrenteASigno(figura, sDud);
                cam.IntentarEncuadrarSigno(sDud.Encuadrable, inmediato: true);
                yield return null;
                ctrl.TrazarPorId("banco-dudar", "cosa-dudar");
                ctrl.DejarExtremoAbiertoPorId("cosa-dudar");
                ctrl.ProponerFormaPorId("casa-abierta");
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
                MoverFiguraDirecto(figura, figura.transform.position + Vector3.back * 3.6f);
                yield return null;
                yield return null;
                Assert.That(sDud.EstaRehecho, Is.True, $"banco-dudar quedó atascado tras semilla {semilla}.");
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator CadenaDeCincoMundosSumaDefinicionGuardaManchasYResuelveElementosEntreMundos()
        {
            yield return CargarBanco();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            // Crea cinco DatosDeMundo en cadena (mundo-1 a mundo-5) con un signo clave cada uno.
            var mundos = new DatosDeMundo[5];
            Color[] pigmentos =
            {
                new(0.87f, 0.25f, 0.17f, 1f),
                new(0.68f, 0.26f, 0.18f, 1f),
                new(0.74f, 0.14f, 0.24f, 1f),
                new(0.48f, 0.12f, 0.18f, 1f),
                new(0.84f, 0.55f, 0.18f, 1f),
            };
            for (int i = 0; i < 5; i++)
            {
                int num = i + 1;
                var signo = ScriptableObject.CreateInstance<DatosDeSigno>();
                signo.idSigno = $"clave-m{num}";
                signo.esSignoClave = true;
                signo.verbo = (VerboDelSigno)i;
                signo.elementos = new[]
                {
                    new ElementoDato
                    {
                        id = $"cosa-m{num}",
                        tipo = TipoElementoSigno.Cosa,
                        idMundoOrigen = num == 3 ? "mundo-2" : null,
                        idSignoOrigen = num == 3 ? "clave-m2" : null,
                    },
                    new ElementoDato { id = $"persona-m{num}", tipo = TipoElementoSigno.Persona, idPaleta = $"pal-m{num}" },
                };
                signo.usos = new[]
                {
                    new UsoDato
                    {
                        idCosa = $"cosa-m{num}",
                        idPersona = $"persona-m{num}",
                        idPaleta = $"pal-m{num}",
                        pigmentoFigura = pigmentos[i],
                    },
                };
                signo.formas = new[] { new FormaDato { id = $"forma-m{num}", icono = "gaviota" } };

                var dm = ScriptableObject.CreateInstance<DatosDeMundo>();
                dm.idMundo = $"mundo-{num}";
                dm.nombreEscena = $"EscenaPrueba_{num}";
                dm.orden = num;
                dm.signos = new[] { signo };
                dm.signosClaveRequeridos = new[] { signo.idSigno };
                dm.idSignoPigmento = signo.idSigno;
                dm.nombreSiguienteMundo = num < 5 ? $"mundo-{num + 1}" : "";
                dm.posicionEntrada = new Vector3(num * 2f, 0.05f, num * 5f);
                mundos[i] = dm;
            }

            try
            {
                gestor.Preparar(mundos, null, gestor.Camara, gestor.Figura, gestor.Movimiento, mundos[0].posicionEntrada);
                gestor.EmpezarDeNuevo();
                yield return null;

                // Antes de rehacer mundo-2, el elemento entre mundos en mundo-3 aparece en grisalla y sirve igual.
                var pOtroMundo = new GameObject("ElementoEntreMundos").AddComponent<PuntoDeElemento>();
                pOtroMundo.Preparar("cosa-m3", TipoElementoSigno.Cosa);
                pOtroMundo.ConfigurarOrigenOtroMundo("mundo-2", "clave-m2");
                pOtroMundo.AplicarEstadoOtroMundo(gestor.EstaSignoRehechoEnPartida("mundo-2", "clave-m2"));
                Assert.That(pOtroMundo.OrigenRehecho, Is.False, "Si no se rehízo en el mundo 2, aparece en grisalla.");

                // Recorre los 5 mundos en cadena: cada uno aporta +0,2 de definición y su mancha propia.
                for (int i = 0; i < 5; i++)
                {
                    int num = i + 1;
                    Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo($"mundo-{num}"));
                    Assert.That(Vector3.Distance(gestor.Figura.transform.position, mundos[i].posicionEntrada), Is.LessThan(0.25f),
                        $"La figura no quedó en la entrada de mundo-{num}.");

                    // Simula el signo clave del mundo (rehecho y pigmento).
                    Assert.That(gestor.TryObtenerSignoGramatica($"clave-m{num}", out Signo sg), Is.True);
                    Assert.That(gestor.TryObtenerElemento($"cosa-m{num}", out ElementoDelCuadro ec), Is.True);
                    Assert.That(gestor.TryObtenerElemento($"persona-m{num}", out ElementoDelCuadro ep), Is.True);
                    var cosa = ec as Cosa;
                    var pers = ep as Persona;
                    Assert.That(cosa, Is.Not.Null);
                    Assert.That(pers, Is.Not.Null);
                    Assert.That(gestor.Gramatica.RestaurarRehecho(sg, $"forma-m{num}", cosa, pers), Is.True);
                    gestor.EstadoPartida.RegistrarManchaDeMundo(mundos[i].idMundo, mundos[i].orden, pigmentos[i]);
                    gestor.Figura.FijarManchaDeMundo(mundos[i].idMundo, mundos[i].orden, pigmentos[i]);

                    if (i < 4)
                    {
                        Assert.That(gestor.CambiarMundoEnMemoria(i + 1, marcarAnteriorCompletado: true), Is.True);
                    }
                    else
                    {
                        gestor.EstadoPartida.RegistrarMundoCompletado(mundos[i].idMundo);
                        gestor.Figura.Definicion = Mathf.Clamp01(gestor.EstadoPartida.ContarMundosConAvance() * 0.2f);
                        gestor.GuardarProgreso();
                    }
                    Assert.That(gestor.Figura.Definicion, Is.EqualTo(num * 0.2f).Within(0.001f));
                }

                Assert.That(gestor.Figura.Definicion, Is.EqualTo(1.0f).Within(0.001f));
                Assert.That(gestor.Figura.CantidadManchas, Is.EqualTo(5));

                // Ahora mundo-2 ya está rehecho: el elemento entre mundos de mundo-3 se resuelve como rehecho.
                pOtroMundo.AplicarEstadoOtroMundo(gestor.EstaSignoRehechoEnPartida("mundo-2", "clave-m2"));
                Assert.That(pOtroMundo.OrigenRehecho, Is.True);
                UnityEngine.Object.Destroy(pOtroMundo.gameObject);

                // Volver a mundo-1 y mundo-2 conserva intacto lo rehecho.
                Assert.That(gestor.CambiarMundoEnMemoria(0), Is.True);
                Assert.That(gestor.TryObtenerSignoGramatica("clave-m1", out Signo s1), Is.True);
                Assert.That(gestor.Gramatica.SignosRehechos.ContainsKey(s1), Is.True,
                    "Volver a un mundo visitado debe conservar los signos rehechos.");
                Assert.That(gestor.CambiarMundoEnMemoria(1), Is.True);
                Assert.That(gestor.TryObtenerSignoGramatica("clave-m2", out Signo s2), Is.True);
                Assert.That(gestor.Gramatica.SignosRehechos.ContainsKey(s2), Is.True);

                // Empezar de nuevo desde otro mundo vuelve al primero, sin restos de la partida anterior.
                gestor.EmpezarDeNuevo();
                yield return null;
                Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-1"));
                Assert.That(gestor.Figura.Definicion, Is.Zero);
                Assert.That(gestor.Figura.CantidadManchas, Is.Zero);
                Assert.That(gestor.EstadoPartida.signosRehechos, Is.Empty);
            }
            finally
            {
                foreach (DatosDeMundo dm in mundos)
                {
                    if (!dm) continue;
                    foreach (DatosDeSigno s in dm.signos)
                        if (s) UnityEngine.Object.Destroy(s);
                    UnityEngine.Object.Destroy(dm);
                }
            }
        }

        // ---- Ayudantes ----

        static IEnumerator CargarBanco()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                RutaBanco, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("BancoDeVerbos", LoadSceneMode.Single);
#endif
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            Time.captureFramerate = 30;
            yield return null;
            yield return null;
        }

        static void MoverFiguraDirecto(MovimientoFigura figura, Vector3 destino)
        {
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            destino.y = 0.05f;
            figura.transform.position = destino;
            cc.enabled = true;
            Physics.SyncTransforms();
        }

        static void ColocarFrenteASigno(MovimientoFigura figura, SignoEnEscena signo) =>
            MoverFiguraDirecto(figura, signo.Encuadrable.CentroActivacionMundo);

        IEnumerator AsegurarCompletado(
            string idSigno, MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado,
            GestorDeMundo gestor, Action prepararIntento)
        {
            SignoEnEscena s = gestor.BuscarSignoEnEscena(idSigno);
            if (s.EstaRehecho) yield break;
            ColocarFrenteASigno(figura, s);
            cam.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
            yield return null;
            prepararIntento();
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(s.EstaRehecho, Is.True, $"No se pudo completar {idSigno} tras la ráfaga aleatoria.");
        }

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
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idA, false, out Vector2 posA), Is.True, $"No se halló {idA}.");
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idB, false, out Vector2 posB), Is.True, $"No se halló {idB}.");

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

        IEnumerator ArrastrarAlVacioConRaton(ControladorDeGramatica ctrl, Mouse raton, string idOrigen)
        {
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idOrigen, false, out Vector2 posA), Is.True, $"No se halló {idOrigen}.");
            Assert.That(ctrl.ObtenerPosicionEnPantalla(ControladorDeGramatica.IdExtremoAbierto, false, out Vector2 posLibre), Is.True);

            entrada.Set(raton.position, posA);
            entrada.Set(raton.delta, new Vector2(2f, 0f));
            yield return null;
            entrada.Press(raton.leftButton);
            yield return null;

            entrada.Set(raton.position, posLibre);
            entrada.Set(raton.delta, posLibre - posA);
            yield return null;

            entrada.Release(raton.leftButton);
            yield return null;
        }

        IEnumerator PulsarFormaConRaton(ControladorDeGramatica ctrl, Mouse raton, string idForma)
        {
            yield return null;
            Assert.That(ctrl.ObtenerPosicionEnPantalla(idForma, true, out Vector2 pos), Is.True, $"No se halló forma {idForma}.");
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

        IEnumerator CaminarHastaDistancia(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Vector3 dirMundo, float metros)
        {
            Vector3 inicio = figura.transform.position;
            dirMundo.y = 0f;
            dirMundo.Normalize();
            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dirMundo;

            var teclaX = local.x > 0.25f ? teclado.dKey : (local.x < -0.25f ? teclado.aKey : null);
            var teclaZ = local.z > 0.25f ? teclado.wKey : (local.z < -0.25f ? teclado.sKey : null);
            if (teclaX == null && teclaZ == null) teclaZ = teclado.wKey;

            if (teclaX != null) entrada.Press(teclaX);
            if (teclaZ != null) entrada.Press(teclaZ);
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                Vector3 d = figura.transform.position - inicio;
                d.y = 0f;
                if (d.magnitude >= metros) break;
            }
            if (teclaX != null) entrada.Release(teclaX);
            if (teclaZ != null) entrada.Release(teclaZ);
            yield return null;
            yield return null;
        }

        IEnumerator CaminarConMandoHastaDistancia(MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, Vector3 dirMundo, float metros)
        {
            Vector3 inicio = figura.transform.position;
            dirMundo.y = 0f;
            dirMundo.Normalize();
            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dirMundo;
            Vector2 palanca = new Vector2(local.x, local.z).normalized;

            entrada.Set(mando.leftStick, palanca);
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                Vector3 d = figura.transform.position - inicio;
                d.y = 0f;
                if (d.magnitude >= metros) break;
            }
            entrada.Set(mando.leftStick, Vector2.zero);
            yield return null;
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
    }
}
