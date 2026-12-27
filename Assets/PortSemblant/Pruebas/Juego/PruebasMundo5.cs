using System;
using System.Collections;
using System.IO;
using System.Linq;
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
    /// Pruebas de juego completas del Mundo 5 (Barrio Viejo):
    /// recorrido íntegro con ratón y teclado (luz nocturna en DatosDeMundo.luz, óleo Empaste,
    /// Dudar + Rastrear y revelación lateral del decorado, Dudar + Desmontar, relectura de la postal
    /// del Pasaje, interior de la Casa de la Postal, dos usos de la clave y salida),
    /// recorrido íntegro con mando, viaje real desde el mundo anterior con guardar, continuar y empezar de nuevo
    /// hasta el muelle, y 120 secuencias aleatorias con semilla fija sin atascos.
    /// </summary>
    public sealed class PruebasMundo5
    {
        InputTestFixture entrada;
        string rutaGuardado;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-juego-mundo5-" + Guid.NewGuid().ToString("N") + ".json");
        }

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            entrada?.TearDown();

            foreach (Grisalla g in UnityEngine.Object.FindObjectsByType<Grisalla>(FindObjectsSortMode.None))
            {
                if (g && g.gameObject.scene.name == "Base" && g.Variantes is { Length: > 0 })
                    g.Actual = 0;
            }

            if (!string.IsNullOrEmpty(rutaGuardado) && File.Exists(rutaGuardado))
                File.Delete(rutaGuardado);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RecorridoCompletoMundo5ConRaton()
        {
            Mouse raton = InputSystem.AddDevice<Mouse>();
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarMundo5();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;

            // Comprueba luz nocturna declarada en DatosDeMundo.luz y variante Grisalla_Empaste activa.
            Assert.That(gestor.HoraDelDia, Is.Not.Null);
            Assert.That(gestor.MundoActivo.luz, Is.Not.Null);
            Assert.That(gestor.MundoActivo.luz.activa, Is.True);
            Assert.That(gestor.MundoActivo.luz.variante, Is.EqualTo(1));
            Grisalla grisallaBase = UnityEngine.Object.FindAnyObjectByType<Grisalla>();
            Assert.That(grisallaBase, Is.Not.Null);
            Assert.That(grisallaBase.Actual, Is.EqualTo(1),
                "Barrio Viejo debe activar Grisalla_Empaste desde DatosDeMundo.luz.");
            Assert.That(Shader.GetGlobalFloat("_PSNiebla"), Is.InRange(0.25f, 0.55f),
                "La niebla nocturna del Barrio Viejo debe aplicarse en shader.");
            Assert.That(Shader.GetGlobalVector("_PSTonos").x, Is.LessThan(0.32f),
                "Las sombras nocturnas del Barrio Viejo deben mantenerse profundas.");
            Assert.That(GameObject.Find("Cartel: Figura de círculo cerrado (fachada)"), Is.Not.Null);
            Assert.That(GameObject.Find("Nombrar: La que ya vivía aquí"), Is.Not.Null);
            Assert.That(gestor.SalidaActiva, Is.Not.Null);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);

            // 1. Umbral: fachada copiada de postal (Dudar + Rastrear) y revelación lateral del decorado.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-fachada");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, umbral);
            Assert.That(umbral.HuellasVisiblesCount, Is.EqualTo(1),
                "Al empezar el umbral solo debe verse la primera postal.");

            yield return ArrastrarConRaton(ctrl, raton, "umbral-fachada", "postal-copia-1");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(umbral.HuellasVisiblesCount, Is.EqualTo(2));

            yield return ArrastrarConRaton(ctrl, raton, "postal-copia-1", "postal-copia-2");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(gestor.Gramatica.RastroCompleto, Is.True);

            // Atar el extremo a la vecina produce absorción por ExtremoAtado.
            yield return ArrastrarConRaton(ctrl, raton, "muro-de-fachada", "vecina-fachada");
            yield return PulsarFormaConRaton(ctrl, raton, "hilo-abierto");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.ExtremoAtado));

            // Borra la atadura, suelta el extremo en el aire y da tres pasos al este (+X) para descubrir el decorado.
            yield return ArrastrarConRaton(ctrl, raton, "muro-de-fachada", "vecina-fachada");
            yield return ArrastrarAlVacioConRaton(ctrl, raton, "muro-de-fachada");
            yield return null;
            Assert.That(gestor.Gramatica.TieneExtremoAbierto, Is.True);
            Assert.That(umbral.ExtremoAbiertoVisible, Is.True);
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));

            yield return PulsarFormaConRaton(ctrl, raton, "hilo-abierto");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);

            yield return CaminarHastaDistancia(figura, cam, teclado, Vector3.right, 3.5f);
            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(umbral.PaletaElegida, Is.EqualTo("fachada-noche"));
            Assert.That(umbral.ZonaActiva.Tecnica, Is.EqualTo(TecnicaDeColor.Oleo));

            // Comprueba que al dar esos tres pasos al lado entra el encuadre lateral que revela los puntales traseros.
            cam.CancelarCelebracion();
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(cam.EncuadreActual, Is.Not.Null);
            Assert.That(cam.EncuadreActual.name, Does.Contain("Costado del decorado"),
                "Apartarse al costado del umbral debe activar el encuadre que revela el decorado.");

            // 2. Desarrollo: folleto del carnaval (Dudar + Desmontar).
            SignoEnEscena carnaval = gestor.BuscarSignoEnEscena("desarrollo-carnaval");
            Vector3 escalaInicialMarco = carnaval.EscalaInicialMarco;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, carnaval);
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-carnaval", "parte-tambor");
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-carnaval", "pista-carnaval");
            yield return ArrastrarAlVacioConRaton(ctrl, raton, "pista-carnaval");
            yield return null;
            Assert.That(carnaval.PartesVisiblesCount, Is.EqualTo(1));
            Assert.That(carnaval.EscalaMarcoAmpliable.x, Is.GreaterThan(escalaInicialMarco.x + 0.1f));

            // Con una sola parte falta la segunda (Falta.Parte).
            yield return PulsarFormaConRaton(ctrl, raton, "plaza-canto");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Parte));

            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-carnaval", "parte-mascaras");
            yield return null;
            Assert.That(carnaval.PartesVisiblesCount, Is.EqualTo(2));
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));

            yield return PulsarFormaConRaton(ctrl, raton, "plaza-canto");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);

            yield return CaminarHastaDistancia(figura, cam, teclado, Vector3.left, 3.6f);
            Assert.That(carnaval.EstaRehecho, Is.True);
            Assert.That(carnaval.PaletaElegida, Is.EqualTo("carnaval-libre"));
            Assert.That(carnaval.VecinosAlterados, Is.True,
                "Al dejar la línea abierta en el carnaval, los participantes deben soltar el folleto.");
            Assert.That(carnaval.ImagenOriginalDesmontarVisible, Is.True,
                "El folleto original no debe desaparecer al desmontar.");
            Assert.That(carnaval.ZonaActiva.Tecnica, Is.EqualTo(TecnicaDeColor.Oleo));

            // 3. Relectura opcional: la postal del Pasaje (origen mundo-3; sirve igual en grisalla).
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-postal");
            PuntoDeElemento pPasaje = relectura.BuscarPunto("postal-del-pasaje");
            Assert.That(pPasaje, Is.Not.Null);
            Assert.That(pPasaje.VieneDeOtroMundo, Is.True);
            Assert.That(pPasaje.OrigenRehecho, Is.False);

            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, relectura);
            yield return ArrastrarConRaton(ctrl, raton, "relectura-postal", "postal-del-pasaje");
            yield return ArrastrarAlVacioConRaton(ctrl, raton, "postal-del-pasaje");
            yield return PulsarFormaConRaton(ctrl, raton, "marco-ampliado");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);

            yield return CaminarHastaDistancia(figura, cam, teclado, Vector3.right, 3.6f);
            Assert.That(relectura.EstaRehecho, Is.True);
            Assert.That(relectura.PaletaElegida, Is.EqualTo("postal-noche"));

            // 4. Paseo por el interior habitado de la Casa de la Postal a través de la puerta abierta (z = 126).
            cam.CancelarCelebracion();
            MoverFiguraDirecto(figura, new Vector3(8.0f, 0.05f, 124.2f));
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return CaminarHaciaPunto(figura, cam, teclado, new Vector3(8.0f, 0.05f, 127.6f));
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(figura.transform.position.z, Is.GreaterThan(126.7f),
                "La figura debe poder entrar caminando al interior de la Casa de la Postal.");
            Assert.That(cam.EncuadreActual, Is.Not.Null);
            Assert.That(cam.EncuadreActual.Prioridad, Is.GreaterThanOrEqualTo(2),
                "Al entrar en la Casa de la Postal debe activarse el encuadre interior.");
            Assert.That(Vector3.Distance(cam.transform.position, figura.transform.position + Vector3.up * 1.15f),
                Is.GreaterThanOrEqualTo(CamaraCompuesta.DistanciaMinimaSegura - 0.05f));

            // 5. Signo clave: la Casa de la Postal (Dudar, absorción por ExtremoAtado, espera sin castigo y Uso 1).
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("casa-postal");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, clave);
            yield return ArrastrarConRaton(ctrl, raton, "casa-postal", "casa-habitada");
            yield return ArrastrarConRaton(ctrl, raton, "casa-habitada", "quienes-habitan");
            yield return PulsarFormaConRaton(ctrl, raton, "casa-abierta");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.ExtremoAtado));

            yield return ArrastrarConRaton(ctrl, raton, "casa-habitada", "quienes-habitan");
            yield return ArrastrarAlVacioConRaton(ctrl, raton, "casa-habitada");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));

            yield return PulsarFormaConRaton(ctrl, raton, "casa-abierta");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);

            // Quedarse cerca no castiga ni resuelve.
            for (int i = 0; i < 12; i++) yield return null;
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            Assert.That(ctrl.AbsorcionVisible, Is.False);
            Assert.That(clave.EstaRehecho, Is.False);

            // Apartarse hacia el oeste (-X, lado de quienes la habitan ahora) activa Uso 1 al óleo y su dibujo pintado.
            yield return CaminarHastaDistancia(figura, cam, teclado, Vector3.left, 3.6f);
            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(clave.PaletaElegida, Is.EqualTo("habitantes"));
            Assert.That(clave.ZonaActiva.Tecnica, Is.EqualTo(TecnicaDeColor.Oleo));
            VarianteVisualDeUso varHab = clave.BuscarVariante("quienes-habitan");
            Assert.That(varHab.formasOpcionales.Any(f => f.visual && f.visual.activeInHierarchy), Is.True,
                "Al elegir casa-abierta en habitantes debe quedar activo su dibujo pintado.");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True,
                "Al rehacer la Casa de la Postal debe abrirse la salida al mirador final.");
            Assert.That(gestor.Figura.TieneMancha, Is.True);

            // Cruza la salida abierta caminando con teclado real.
            yield return CruzarSalidaMundo5Jugando(figura, cam, teclado, gestor);
            Assert.That(gestor.SalidaActiva.HaSidoCruzada, Is.True);
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);

            // 6. Recarga y Continuar: conserva el progreso del Mundo 5 y la paleta de habitantes.
            yield return CargarBaseConGuardado();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ctrl = gestor.Controlador;
            yield return gestor.ContinuarYEsperar();
            yield return null;

            // La salida lleva al regreso cuando está en el proyecto; al volver, el barrio conserva lo rehecho.
            if (gestor.MundoActivo.idMundo != "mundo-5") yield return gestor.IrAMundo("mundo-5");
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-5"));
            Assert.That(gestor.BuscarSignoEnEscena("umbral-fachada").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("desarrollo-carnaval").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("relectura-postal").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("casa-postal").PaletaElegida, Is.EqualTo("habitantes"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 7. Relectura de la clave hacia el segundo uso: la fiesta que la cruza (este, +X).
            SignoEnEscena claveReleer = gestor.BuscarSignoEnEscena("casa-postal");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, claveReleer);
            yield return ArrastrarConRaton(ctrl, raton, "casa-postal", "casa-habitada");
            yield return ArrastrarAlVacioConRaton(ctrl, raton, "casa-habitada");
            yield return PulsarFormaConRaton(ctrl, raton, "plaza-canto");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);

            yield return CaminarHastaDistancia(figura, cam, teclado, Vector3.right, 3.6f);
            Assert.That(claveReleer.EstaRehecho, Is.True);
            Assert.That(claveReleer.PaletaElegida, Is.EqualTo("fiesta"),
                "Apartarse hacia el este en la clave debe activar la paleta de la fiesta que la cruza.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RecorridoCompletoMundo5ConMando()
        {
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            yield return CargarMundo5();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            ctrl.AlternarTrazado = true;

            // 1. Umbral (Dudar + Rastrear) con mando.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-fachada");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, umbral);
            yield return VincularConMando(ctrl, mando, "umbral-fachada", "postal-copia-1");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "postal-copia-1", "postal-copia-2");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMando(ctrl, mando, "muro-de-fachada", ControladorDeGramatica.IdExtremoAbierto);
            yield return ElegirFormaConMando(ctrl, mando, "casa-abierta");
            yield return SoltarConMando(mando, cam);
            yield return CaminarConMandoHastaDistancia(figura, cam, mando, Vector3.right, 3.6f);
            Assert.That(umbral.EstaRehecho, Is.True);

            // 2. Desarrollo (Dudar + Desmontar) con mando.
            SignoEnEscena carnaval = gestor.BuscarSignoEnEscena("desarrollo-carnaval");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, carnaval);
            yield return VincularConMando(ctrl, mando, "desarrollo-carnaval", "parte-tambor");
            yield return VincularConMando(ctrl, mando, "desarrollo-carnaval", "parte-mascaras");
            yield return VincularConMando(ctrl, mando, "desarrollo-carnaval", "pista-carnaval");
            yield return VincularConMando(ctrl, mando, "pista-carnaval", ControladorDeGramatica.IdExtremoAbierto);
            yield return ElegirFormaConMando(ctrl, mando, "hilo-abierto");
            yield return SoltarConMando(mando, cam);
            yield return CaminarConMandoHastaDistancia(figura, cam, mando, Vector3.left, 3.6f);
            Assert.That(carnaval.EstaRehecho, Is.True);

            // 3. Relectura de la postal del Pasaje con mando.
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-postal");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, relectura);
            yield return VincularConMando(ctrl, mando, "relectura-postal", "postal-del-pasaje");
            yield return VincularConMando(ctrl, mando, "postal-del-pasaje", ControladorDeGramatica.IdExtremoAbierto);
            yield return ElegirFormaConMando(ctrl, mando, "telon");
            yield return SoltarConMando(mando, cam);
            yield return CaminarConMandoHastaDistancia(figura, cam, mando, Vector3.right, 3.6f);
            Assert.That(relectura.EstaRehecho, Is.True);

            // 4. Clave (Uso 2: fiesta) con mando, apartándose hacia el este (+X).
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("casa-postal");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, clave);
            yield return VincularConMando(ctrl, mando, "casa-postal", "casa-habitada");
            yield return VincularConMando(ctrl, mando, "casa-habitada", ControladorDeGramatica.IdExtremoAbierto);
            yield return ElegirFormaConMando(ctrl, mando, "plaza-canto");
            yield return SoltarConMando(mando, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            yield return CaminarConMandoHastaDistancia(figura, cam, mando, Vector3.right, 3.6f);
            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(clave.PaletaElegida, Is.EqualTo("fiesta"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 5. Recarga y Continuar con mando: conserva AlternarTrazado y paleta fiesta; luego relectura a habitantes (-X).
            yield return CargarBaseConGuardado();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ctrl = gestor.Controlador;
            yield return gestor.ContinuarYEsperar();
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-5"));
            Assert.That(ctrl.AlternarTrazado, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("casa-postal").PaletaElegida, Is.EqualTo("fiesta"));

            SignoEnEscena claveHab = gestor.BuscarSignoEnEscena("casa-postal");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, claveHab);
            yield return VincularConMando(ctrl, mando, "casa-postal", "casa-habitada");
            yield return VincularConMando(ctrl, mando, "casa-habitada", ControladorDeGramatica.IdExtremoAbierto);
            yield return ElegirFormaConMando(ctrl, mando, "hilo-abierto");
            yield return SoltarConMando(mando, cam);
            yield return CaminarConMandoHastaDistancia(figura, cam, mando, Vector3.left, 3.6f);
            Assert.That(claveHab.PaletaElegida, Is.EqualTo("habitantes"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ViajeRealDesdeMundoAnteriorGuardarContinuarYEmpezarDeNuevoHastaElMuelle()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            // 1. Arranca en la cadena real de escenas y se sitúa en el mundo inmediatamente anterior al Mundo 5.
            yield return CargarBaseConGuardado();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();

            int indiceM5 = -1;
            for (int i = 0; i < gestor.Mundos.Count; i++)
                if (gestor.Mundos[i] && gestor.Mundos[i].idMundo == "mundo-5") { indiceM5 = i; break; }
            Assert.That(indiceM5, Is.GreaterThanOrEqualTo(1), "Mundo 5 debe seguir al menos a un mundo anterior.");

            if (indiceM5 > 1)
                yield return gestor.IrAMundo(indiceM5 - 1);

            string escenaAnterior = gestor.MundoActivo.nombreEscena;
            Assert.That(SceneManager.GetSceneByName(escenaAnterior).isLoaded, Is.True);

            // 2. Viaje real al Mundo 5 mediante carga y descarga de escenas aditivas.
            yield return gestor.IrAMundo("mundo-5");
            yield return null;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-5"));
            Assert.That(SceneManager.GetSceneByName("BarrioViejo").isLoaded, Is.True);
            Assert.That(SceneManager.GetSceneByName(escenaAnterior).isLoaded, Is.False);
            Assert.That(figura.transform.position.y, Is.GreaterThan(1.8f),
                "La llegada al Mundo 5 debe situar la figura en el mirador alto.");

            // 3. Rehace el umbral y la Casa de la Postal (guarda automáticamente en disco).
            ControladorDeGramatica ctrl = gestor.Controlador;
            SignoEnEscena umbralM5 = gestor.BuscarSignoEnEscena("umbral-fachada");
            ColocarFrenteASigno(figura, umbralM5);
            cam.IntentarEncuadrarSigno(umbralM5.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("umbral-fachada", "postal-copia-1"), Is.True);
            Assert.That(ctrl.TrazarPorId("postal-copia-1", "postal-copia-2"), Is.True);
            Assert.That(ctrl.DejarExtremoAbiertoPorId("muro-de-fachada"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("hilo-abierto"), Is.True);
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            MoverFiguraDirecto(figura, figura.transform.position + Vector3.right * 3.6f);
            yield return null;
            yield return null;
            Assert.That(umbralM5.EstaRehecho, Is.True);

            SignoEnEscena clave = gestor.BuscarSignoEnEscena("casa-postal");
            ColocarFrenteASigno(figura, clave);
            cam.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("casa-postal", "casa-habitada"), Is.True);
            Assert.That(ctrl.DejarExtremoAbiertoPorId("casa-habitada"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("casa-abierta"), Is.True);
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
            MoverFiguraDirecto(figura, figura.transform.position + Vector3.left * 3.6f);
            yield return null;
            yield return null;
            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);

            // 4. Recarga Base y continúa la partida: vuelve directamente a BarrioViejo con el progreso intacto.
            yield return CargarBaseConGuardado();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            yield return gestor.ContinuarYEsperar();
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-5"));
            Assert.That(SceneManager.GetSceneByName("BarrioViejo").isLoaded, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("casa-postal").EstaRehecho, Is.True);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 5. Empezar de nuevo desde Barrio Viejo vuelve siempre al muelle del Mundo 1 sin restos.
            gestor.EmpezarDeNuevo();
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);
            yield return null;
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-1"));
            Assert.That(SceneManager.GetSceneByName("Muelle").isLoaded, Is.True,
                "Empezar de nuevo debe recargar Muelle.");
            Assert.That(SceneManager.GetSceneByName("Mercado").isLoaded, Is.True,
                "Empezar de nuevo debe recargar el primer mundo (Mercado).");
            Assert.That(SceneManager.GetSceneByName("BarrioViejo").isLoaded, Is.False,
                "Empezar de nuevo debe descargar BarrioViejo.");
            Assert.That(gestor.Progreso.ExisteGuardado, Is.False,
                "Empezar de nuevo no debe dejar un guardado antiguo en disco.");
            Assert.That(gestor.Figura.transform.position.z, Is.LessThan(-50f),
                "La figura debe volver al embarcadero del muelle.");
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(0f));
            Assert.That(gestor.Figura.CantidadManchas, Is.Zero);
            Assert.That(gestor.EstadoPartida.signosRehechos, Is.Empty);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SecuenciasAleatoriasMundo5ConSemillaFijaNuncaAtascan(
            [Values(501, 502, 503)] int semilla)
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            yield return CargarMundo5();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;

            string[] idsSignos = { "umbral-fachada", "desarrollo-carnaval", "relectura-postal", "casa-postal" };
            var azar = new System.Random(semilla);

            for (int paso = 0; paso < 120; paso++)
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
                        if (cam.EstaEncuadrando && ctrl.SignoActivo && ctrl.SignoActivo.Puntos.Count > 0)
                        {
                            var pts = ctrl.SignoActivo.Puntos;
                            ctrl.DejarExtremoAbiertoPorId(pts[azar.Next(pts.Count)].IdElemento);
                        }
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
                            float metros = azar.Next(2) == 0 ? 1.2f : 3.6f;
                            Vector3 dir = azar.Next(2) == 0 ? Vector3.left : Vector3.right;
                            MoverFiguraDirecto(figura, figura.transform.position + dir * metros);
                        }
                        break;
                    case 9:
                        if (!cam.EstaEncuadrando && !ctrl.EstaEsperandoApartarse)
                        {
                            gestor.GuardarProgreso();
                            yield return gestor.ContinuarYEsperar();
                        }
                        break;
                }
                yield return null;
            }

            // Recuperación tras 120 operaciones aleatorias: la figura queda libre y la clave siempre puede resolverse.
            if (cam.EstaEncuadrando) cam.SalirDeSigno(inmediato: true);
            ctrl.CancelarEsperaDudar();
            if (gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre) gestor.Gramatica.Abandonar();
            Assert.That(figura.Bloqueado, Is.False,
                $"La figura quedó bloqueada tras secuencias aleatorias (semilla {semilla}).");

            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-fachada");
            if (!umbral.EstaRehecho)
            {
                ColocarFrenteASigno(figura, umbral);
                cam.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
                yield return null;
                Assert.That(ctrl.TrazarPorId("umbral-fachada", "postal-copia-1"), Is.True);
                Assert.That(ctrl.TrazarPorId("postal-copia-1", "postal-copia-2"), Is.True);
                Assert.That(ctrl.DejarExtremoAbiertoPorId("muro-de-fachada"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("hilo-abierto"), Is.True);
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
                MoverFiguraDirecto(figura, figura.transform.position + Vector3.right * 3.6f);
                yield return null;
                yield return null;
                Assert.That(umbral.EstaRehecho, Is.True, $"umbral-fachada quedó atascada tras semilla {semilla}.");
            }

            SignoEnEscena clave = gestor.BuscarSignoEnEscena("casa-postal");
            if (!clave.EstaRehecho)
            {
                ColocarFrenteASigno(figura, clave);
                cam.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
                yield return null;
                Assert.That(ctrl.TrazarPorId("casa-postal", "casa-habitada"), Is.True);
                Assert.That(ctrl.DejarExtremoAbiertoPorId("casa-habitada"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("casa-abierta"), Is.True);
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(ctrl.EstaEsperandoApartarse, Is.True);
                MoverFiguraDirecto(figura, figura.transform.position + Vector3.left * 3.6f);
                yield return null;
                yield return null;
            }

            Assert.That(clave.EstaRehecho, Is.True, $"casa-postal quedó atascada tras semilla {semilla}.");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True,
                $"La salida del Mundo 5 no se abrió tras semilla {semilla}.");
        }

        // ---- Ayudantes ----

        IEnumerator CargarBaseConGuardado()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = UnityEngine.Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            Time.captureFramerate = 30;
            yield return null;
            yield return null;
        }

        IEnumerator CargarMundo5()
        {
            yield return CargarBaseConGuardado();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            yield return gestor.IrAMundo("mundo-5");
            yield return null;
            yield return null;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-5"));
            Assert.That(SceneManager.GetSceneByName("BarrioViejo").isLoaded, Is.True);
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

        IEnumerator AcercarYEncuadrarConTeclado(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, SignoEnEscena signo)
        {
            cam.CancelarCelebracion();
            ColocarFrenteASigno(figura, signo);
            cam.Actualizar(0f, inmediato: true);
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
            cam.Actualizar(0f, inmediato: true);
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
            Assert.That(ctrl.ObtenerPosicionEnPantalla(ControladorDeGramatica.IdExtremoAbierto, false, out Vector2 posLibre), Is.True,
                "No se halló el punto de extremo abierto en pantalla.");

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

        IEnumerator CaminarHaciaPunto(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Vector3 destino)
        {
            for (int paso = 0; paso < 45; paso++)
            {
                Vector3 delta = destino - figura.transform.position;
                delta.y = 0f;
                if (delta.magnitude <= 0.45f) break;

                cam.Actualizar(0f, inmediato: true);
                Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * delta.normalized;
                var teclaX = local.x > 0.35f ? teclado.dKey : (local.x < -0.35f ? teclado.aKey : null);
                var teclaZ = local.z > 0.35f ? teclado.wKey : (local.z < -0.35f ? teclado.sKey : null);
                if (teclaX == null && teclaZ == null)
                    teclaZ = local.z >= 0f ? teclado.wKey : teclado.sKey;

                if (teclaX != null) entrada.Press(teclaX);
                if (teclaZ != null) entrada.Press(teclaZ);
                for (int f = 0; f < 4; f++) yield return null;
                if (teclaX != null) entrada.Release(teclaX);
                if (teclaZ != null) entrada.Release(teclaZ);
                yield return null;
            }
            yield return null;
        }

        IEnumerator CaminarHastaDistancia(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, Vector3 dirMundo, float metros)
        {
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Vector3 inicio = figura.transform.position;
            dirMundo.y = 0f;
            dirMundo.Normalize();
            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dirMundo;

            var teclaX = local.x > 0.25f ? teclado.dKey : (local.x < -0.25f ? teclado.aKey : null);
            var teclaZ = local.z > 0.25f ? teclado.wKey : (local.z < -0.25f ? teclado.sKey : null);
            if (teclaX == null && teclaZ == null) teclaZ = teclado.wKey;

            if (teclaX != null) entrada.Press(teclaX);
            if (teclaZ != null) entrada.Press(teclaZ);
            for (int i = 0; i < 120; i++)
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
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Vector3 inicio = figura.transform.position;
            dirMundo.y = 0f;
            dirMundo.Normalize();
            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * dirMundo;
            Vector2 palanca = new Vector2(local.x, local.z).normalized;

            entrada.Set(mando.leftStick, palanca);
            for (int i = 0; i < 120; i++)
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
            for (int intento = 0; intento < 24; intento++)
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

        IEnumerator CruzarSalidaMundo5Jugando(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, GestorDeMundo gestor)
        {
            cam.CancelarCelebracion();
            MoverFiguraDirecto(figura, new Vector3(-4.0f, 0.05f, 144.6f));
            cam.Actualizar(0f, inmediato: true);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            yield return null;

            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * Vector3.forward;
            var teclaZ = local.z >= 0f ? teclado.wKey : teclado.sKey;
            entrada.Press(teclaZ);
            for (int i = 0; i < 180 && !gestor.SalidaActiva.HaSidoCruzada; i++)
                yield return null;
            entrada.Release(teclaZ);
            yield return null;
        }
    }
}
