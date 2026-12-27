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
    /// Pruebas de juego completas del Mundo 3 (El Pasaje · Desmontar · Mediodía · Acrílico):
    /// recorrido entero con ratón y teclado, recorrido entero con mando, ambos usos y paletas
    /// del signo clave, viaje real con TransicionarAMundo, guardado, continuar y Empezar de nuevo
    /// hasta el muelle, más secuencias aleatorias con semilla fija sin atasco.
    /// </summary>
    public sealed class PruebasMundo3
    {
        InputTestFixture entrada;
        string rutaGuardado;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-juego-mundo3-" + Guid.NewGuid().ToString("N") + ".json");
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
        public IEnumerator RecorridoCompletoMundo3ConRaton()
        {
            Mouse raton = InputSystem.AddDevice<Mouse>();
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarMundo3(rutaGuardado);
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-3"));
            Assert.That(gestor.MundoActivo.luz, Is.Not.Null);
            Assert.That(gestor.MundoActivo.luz.activa, Is.True);
            Light sol = Array.Find(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None),
                l => l.type == LightType.Directional);
            Assert.That(sol, Is.Not.Null);
            Assert.That(sol.transform.eulerAngles.x, Is.InRange(55f, 88f), "HoraDelDia debe aplicar la luz cenital de mediodía.");
            Assert.That(sol.intensity, Is.GreaterThan(1.5f));
            Assert.That(GameObject.Find("Cartel: Figura de círculo cerrado (postal)"), Is.Not.Null);
            Assert.That(GameObject.Find("Mirada: La que posa"), Is.Not.Null);
            Assert.That(GameObject.Find("Respuesta clara: Encargo unico y pilas repetidas"), Is.Not.Null);
            Assert.That(gestor.SalidaActiva, Is.Not.Null);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);

            // 1. Umbral: escaparate con reflejo (Desmontar: dos partes ensanchan el marco, original intacto).
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-escaparate");
            Vector3 escalaInicialUmbral = umbral.EscalaInicialMarco;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, umbral);
            yield return ArrastrarConRaton(ctrl, raton, "umbral-escaparate", "parte-reflejo-trastienda");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-escaparate", "parte-reflejo-bastidor");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-escaparate", "quien-limpia-cristal");
            yield return null;
            Assert.That(umbral.PartesVisiblesCount, Is.EqualTo(2));
            Assert.That(umbral.EscalaMarcoAmpliable.x, Is.GreaterThan(escalaInicialUmbral.x + 0.5f));
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "marco-ampliado");
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(umbral.PaletaElegida, Is.EqualTo("escaparate"));
            Assert.That(umbral.ImagenOriginalDesmontarVisible, Is.True);
            Assert.That(umbral.ZonaActiva.Tecnica, Is.EqualTo(TecnicaDeColor.Acrilico));
            Assert.That(cam.EstaCelebrando, Is.True);

            // 2. Desarrollo: taza «Exotique» (Desmontar + Rastrear + saco de café del Mundo 2 en grisalla).
            SignoEnEscena taza = gestor.BuscarSignoEnEscena("taza-exotique");
            PuntoDeElemento pSaco = taza.BuscarPunto("saco-cafe-almacenes");
            Assert.That(pSaco, Is.Not.Null);
            Assert.That(pSaco.VieneDeOtroMundo, Is.True);
            Assert.That(pSaco.OrigenRehecho, Is.False, "Sin rehacer el Mundo 2, el saco aparece en grisalla y funciona igual.");

            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, taza);
            Assert.That(taza.HuellasVisiblesCount, Is.EqualTo(1));

            // Sin seguir el rastro se produce absorción por Falta.Huella.
            yield return ArrastrarConRaton(ctrl, raton, "taza-exotique", "parte-lavado");
            yield return ArrastrarConRaton(ctrl, raton, "taza-exotique", "parte-rotulista");
            yield return ArrastrarConRaton(ctrl, raton, "taza-exotique", "quien-lava-tazas");
            yield return PulsarFormaConRaton(ctrl, raton, "saco");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas.HasFlag(Falta.Huella), Is.True);

            // Sigue las huellas (granos y molino) hacia el saco del Mundo 2.
            yield return ArrastrarConRaton(ctrl, raton, "taza-exotique", "huella-grano");
            yield return null;
            Assert.That(taza.HuellasVisiblesCount, Is.EqualTo(2));
            Assert.That(ctrl.EstaSiguiendoRastro, Is.True);
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            yield return ArrastrarConRaton(ctrl, raton, "huella-grano", "huella-molino");
            yield return null;
            Assert.That(gestor.Gramatica.RastroCompleto, Is.True);
            Assert.That(ctrl.EstaSiguiendoRastro, Is.False);
            cam.Actualizar(0f, inmediato: true);
            yield return null;

            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "saco");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(taza.EstaRehecho, Is.True);
            Assert.That(taza.PaletaElegida, Is.EqualTo("taza-cafe"));
            Assert.That(taza.ImagenOriginalDesmontarVisible, Is.True);

            // 3. Signo clave: la postal de la vendedora (absorción por 1 parte, luego uso 1: «la-vendedora»).
            SignoEnEscena postal = gestor.BuscarSignoEnEscena("postal-vendedora");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, postal);

            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", "parte-fotografo");
            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", "la-vendedora");
            yield return null;
            Assert.That(postal.PartesVisiblesCount, Is.EqualTo(1));
            Assert.That(ctrl.AvisoDebilActivo, Is.True);
            yield return PulsarFormaConRaton(ctrl, raton, "marco-ampliado");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Parte));

            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", "parte-carga");
            yield return null;
            Assert.That(postal.PartesVisiblesCount, Is.EqualTo(2));
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "marco-ampliado");
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(postal.EstaRehecho, Is.True);
            Assert.That(postal.PaletaElegida, Is.EqualTo("vendedora"));
            Assert.That(postal.ImagenOriginalDesmontarVisible, Is.True);
            Assert.That(postal.ZonaActiva.Tecnica, Is.EqualTo(TecnicaDeColor.Acrilico));
            Assert.That(gestor.Figura.Definicion, Is.GreaterThanOrEqualTo(0.2f));
            Assert.That(gestor.Figura.TieneMancha, Is.True);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True, "Al rehacer la postal debe abrirse la salida hacia Ciudad Alta.");

            // 4. Relectura opcional: un toldo del mercado (Distinguir + Desmontar).
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-toldo");
            bool distinguio = false;
            ctrl.AlDistinguir += _ => distinguio = true;
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, relectura);
            yield return ArrastrarConRaton(ctrl, raton, "relectura-toldo", "toldo-adorno-pasaje");
            Assert.That(distinguio, Is.True);
            yield return ArrastrarConRaton(ctrl, raton, "relectura-toldo", "parte-costura-lona");
            yield return ArrastrarConRaton(ctrl, raton, "relectura-toldo", "parte-brazo-hierro");
            yield return ArrastrarConRaton(ctrl, raton, "relectura-toldo", "quien-cose-toldo");
            yield return PulsarFormaConRaton(ctrl, raton, "franjas");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(relectura.EstaRehecho, Is.True);
            Assert.That(relectura.PaletaElegida, Is.EqualTo("relectura-toldo"));

            // 5. Guardado, recarga y Continuar: verifica persistencia completa del Mundo 3 y la paleta «vendedora».
            gestor.GuardarProgreso();
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);

            yield return CargarBase();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            yield return gestor.ContinuarYEsperar();
            yield return null;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-3"));
            Assert.That(gestor.BuscarSignoEnEscena("umbral-escaparate").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("taza-exotique").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("postal-vendedora").PaletaElegida, Is.EqualTo("vendedora"));
            Assert.That(gestor.BuscarSignoEnEscena("postal-vendedora").ImagenOriginalDesmontarVisible, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("relectura-toldo").EstaRehecho, Is.True);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 6. Segundo uso del signo clave mediante relectura: quien pintó el telón (paleta «taller»).
            postal = gestor.BuscarSignoEnEscena("postal-vendedora");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, postal);
            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", "parte-fotografo");
            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", "parte-telon");
            yield return ArrastrarConRaton(ctrl, raton, "postal-vendedora", "taller-telon");
            yield return PulsarFormaConRaton(ctrl, raton, "telon");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(postal.EstaRehecho, Is.True);
            Assert.That(postal.PaletaElegida, Is.EqualTo("taller"));
            Assert.That(postal.ImagenOriginalDesmontarVisible, Is.True);

            // 7. Cruce real de la salida caminando con teclado.
            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator RecorridoCompletoMundo3ConMando()
        {
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            yield return CargarMundo3(rutaGuardado);
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            ctrl.AlternarTrazado = true;

            // 1. Umbral con mando.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-escaparate");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, umbral);
            yield return VincularConMandoAlternar(ctrl, mando, "umbral-escaparate", "parte-reflejo-trastienda");
            yield return VincularConMandoAlternar(ctrl, mando, "umbral-escaparate", "parte-reflejo-bastidor");
            yield return VincularConMandoAlternar(ctrl, mando, "umbral-escaparate", "quien-limpia-cristal");
            yield return ElegirFormaConMando(ctrl, mando, "telon");
            yield return SoltarConMando(mando, cam);
            Assert.That(umbral.EstaRehecho, Is.True);

            // 2. Desarrollo (Desmontar + Rastrear) con mando.
            SignoEnEscena taza = gestor.BuscarSignoEnEscena("taza-exotique");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, taza);
            yield return VincularConMandoAlternar(ctrl, mando, "taza-exotique", "huella-grano");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMandoAlternar(ctrl, mando, "huella-grano", "huella-molino");
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            yield return VincularConMandoAlternar(ctrl, mando, "taza-exotique", "parte-lavado");
            yield return VincularConMandoAlternar(ctrl, mando, "taza-exotique", "parte-rotulista");
            yield return VincularConMandoAlternar(ctrl, mando, "taza-exotique", "quien-lava-tazas");
            yield return ElegirFormaConMando(ctrl, mando, "saco");
            yield return SoltarConMando(mando, cam);
            Assert.That(taza.EstaRehecho, Is.True);

            // 3. Signo clave con mando: absorción por 1 parte, luego segundo uso («taller-telon», paleta «taller»).
            SignoEnEscena postal = gestor.BuscarSignoEnEscena("postal-vendedora");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, postal);
            yield return VincularConMandoAlternar(ctrl, mando, "postal-vendedora", "parte-fotografo");
            yield return VincularConMandoAlternar(ctrl, mando, "postal-vendedora", "taller-telon");
            yield return ElegirFormaConMando(ctrl, mando, "telon");
            yield return SoltarConMando(mando, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Parte));

            yield return VincularConMandoAlternar(ctrl, mando, "postal-vendedora", "parte-telon");
            yield return ElegirFormaConMando(ctrl, mando, "telon");
            yield return SoltarConMando(mando, cam);
            Assert.That(postal.EstaRehecho, Is.True);
            Assert.That(postal.PaletaElegida, Is.EqualTo("taller"));
            Assert.That(postal.ImagenOriginalDesmontarVisible, Is.True);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 4. Relectura opcional con mando.
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-toldo");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, relectura);
            yield return VincularConMandoAlternar(ctrl, mando, "relectura-toldo", "parte-costura-lona");
            yield return VincularConMandoAlternar(ctrl, mando, "relectura-toldo", "parte-brazo-hierro");
            yield return VincularConMandoAlternar(ctrl, mando, "relectura-toldo", "quien-cose-toldo");
            yield return ElegirFormaConMando(ctrl, mando, "vela");
            yield return SoltarConMando(mando, cam);
            Assert.That(relectura.EstaRehecho, Is.True);

            // 5. Cruce real de la salida con palanca izquierda del mando.
            yield return CruzarSalidaConMando(figura, cam, mando, gestor);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ViajeRealDesdeMundoAnteriorGuardarContinuarYEmpezarDeNuevoHastaElMuelle()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarBase();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            int idxM3 = -1;
            for (int i = 0; i < gestor.Mundos.Count; i++)
                if (gestor.Mundos[i] && gestor.Mundos[i].idMundo == "mundo-3")
                    idxM3 = i;
            Assert.That(idxM3, Is.GreaterThanOrEqualTo(1), "El Mundo 3 debe estar registrado tras al menos un mundo anterior.");

            // Se sitúa en el mundo inmediatamente anterior a El Pasaje (Mercado ahora, o Almacenes cuando exista Mundo 2).
            int idxAnterior = idxM3 - 1;
            if (gestor.IndiceMundoActivo != idxAnterior)
                yield return gestor.IrAMundo(idxAnterior);

            string escenaAnterior = gestor.MundoActivo.nombreEscena;
            Assert.That(SceneManager.GetSceneByName(escenaAnterior).isLoaded, Is.True);

            // Viaje real con TransicionarAMundo hacia El Pasaje.
            yield return gestor.IrAMundo("Pasaje");
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-3"));
            Assert.That(SceneManager.GetSceneByName("Pasaje").isLoaded, Is.True);
            Assert.That(SceneManager.GetSceneByName(escenaAnterior).isLoaded, Is.False,
                $"La escena anterior ({escenaAnterior}) debe descargarse al entrar en Pasaje.");
            Assert.That(Vector3.Distance(gestor.Figura.transform.position, gestor.MundoActivo.posicionEntrada), Is.LessThan(0.5f));

            // Rehace el umbral y la postal clave dentro de la escena real de El Pasaje y comprueba el enlace entre mundos del saco.
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;

            SignoEnEscena umbralM3 = gestor.BuscarSignoEnEscena("umbral-escaparate");
            ColocarFrenteASigno(figura, umbralM3);
            cam.IntentarEncuadrarSigno(umbralM3.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-trastienda"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-bastidor"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-escaparate", "quien-limpia-cristal"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(umbralM3.EstaRehecho, Is.True);

            SignoEnEscena postal = gestor.BuscarSignoEnEscena("postal-vendedora");
            ColocarFrenteASigno(figura, postal);
            cam.IntentarEncuadrarSigno(postal.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-fotografo"), Is.True);
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-carga"), Is.True);
            Assert.That(ctrl.TrazarPorId("postal-vendedora", "la-vendedora"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(postal.EstaRehecho, Is.True);
            Assert.That(postal.PaletaElegida, Is.EqualTo("vendedora"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // Comprueba que si el saco del Mundo 2 consta rehecho en la partida, cambia de grisalla a color del Mundo 2.
            PuntoDeElemento pSaco = gestor.BuscarSignoEnEscena("taza-exotique").BuscarPunto("saco-cafe-almacenes");
            Assert.That(pSaco.OrigenRehecho, Is.False);
            gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-2",
                idSigno = "clave-saco-cafe",
                forma = "saco",
                idPersona = "quien-carga-cafe",
                paleta = "cafe",
            });
            gestor.ResolverElementosDeOtrosMundos();
            Assert.That(pSaco.OrigenRehecho, Is.True);
            gestor.GuardarProgreso();
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);

            // Recarga desde cero la escena Base y ejecuta Continuar hasta restaurar El Pasaje.
            yield return CargarBase();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            yield return gestor.ContinuarYEsperar();
            yield return null;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-3"));
            Assert.That(SceneManager.GetSceneByName("Pasaje").isLoaded, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("postal-vendedora").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("postal-vendedora").PaletaElegida, Is.EqualTo("vendedora"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("taza-exotique").BuscarPunto("saco-cafe-almacenes").OrigenRehecho, Is.True);

            // «Empezar de nuevo» desde el Mundo 3: borra progreso, descarga Pasaje y vuelve al muelle del Mundo 1.
            gestor.EmpezarDeNuevo();
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-1"));
            Assert.That(SceneManager.GetSceneByName("Muelle").isLoaded, Is.True, "Empezar de nuevo debe recargar el Muelle.");
            Assert.That(SceneManager.GetSceneByName("Mercado").isLoaded, Is.True, "Empezar de nuevo debe recargar el Mercado.");
            Assert.That(SceneManager.GetSceneByName("Pasaje").isLoaded, Is.False, "Empezar de nuevo debe descargar Pasaje.");
            Assert.That(gestor.EstadoPartida.signosRehechos, Is.Empty, "Empezar de nuevo debe limpiar los signos rehechos.");
            Assert.That(gestor.Figura.Definicion, Is.Zero);
            Assert.That(gestor.Figura.CantidadManchas, Is.Zero);
            Assert.That(gestor.Figura.transform.position.z, Is.LessThan(-40f), "La figura debe regresar al muelle.");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SecuenciasAleatoriasMundo3NuncaDejanLaPartidaAtascada(
            [Values(301, 302, 303)] int semilla)
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            yield return CargarMundo3(rutaGuardado);

            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;

            string[] idsSignos = { "umbral-escaparate", "taza-exotique", "postal-vendedora", "relectura-toldo" };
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
                        if (cam.EstaEncuadrando)
                        {
                            entrada.PressAndRelease(teclado.escapeKey);
                            yield return null;
                        }
                        break;
                    case 5:
                        if (cam.EstaEncuadrando)
                            ctrl.VolverEnRastro();
                        break;
                    case 6:
                        ctrl.AlternarTrazado = !ctrl.AlternarTrazado;
                        break;
                    case 7:
                        if (!cam.EstaEncuadrando)
                        {
                            gestor.GuardarProgreso();
                            gestor.Continuar();
                        }
                        break;
                    case 8:
                        if (cam.EstaEncuadrando && ctrl.SignoActivo && ctrl.SignoActivo.Datos.idSigno == "postal-vendedora")
                        {
                            ctrl.TrazarPorId("postal-vendedora", "parte-fotografo");
                            ctrl.TrazarPorId("postal-vendedora", "parte-carga");
                            ctrl.TrazarPorId("postal-vendedora", "la-vendedora");
                        }
                        break;
                }
                yield return null;
            }

            // Recuperación garantizada tras secuencias aleatorias: la figura no queda bloqueada y todos los signos se resuelven.
            if (cam.EstaEncuadrando) cam.SalirDeSigno(inmediato: true);
            if (gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre) gestor.Gramatica.Abandonar();
            Assert.That(figura.Bloqueado, Is.False, $"La figura quedó bloqueada tras semilla {semilla}.");

            yield return AsegurarCompletado("umbral-escaparate", figura, cam, teclado, gestor, () =>
            {
                ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-trastienda");
                ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-bastidor");
                ctrl.TrazarPorId("umbral-escaparate", "quien-limpia-cristal");
                ctrl.ProponerFormaPorId("marco-ampliado");
            });

            yield return AsegurarCompletado("taza-exotique", figura, cam, teclado, gestor, () =>
            {
                ctrl.TrazarPorId("taza-exotique", "huella-grano");
                ctrl.TrazarPorId("huella-grano", "huella-molino");
                ctrl.TrazarPorId("taza-exotique", "parte-lavado");
                ctrl.TrazarPorId("taza-exotique", "parte-rotulista");
                ctrl.TrazarPorId("taza-exotique", "quien-lava-tazas");
                ctrl.ProponerFormaPorId("saco");
            });

            yield return AsegurarCompletado("postal-vendedora", figura, cam, teclado, gestor, () =>
            {
                ctrl.TrazarPorId("postal-vendedora", "parte-fotografo");
                ctrl.TrazarPorId("postal-vendedora", "parte-carga");
                ctrl.TrazarPorId("postal-vendedora", "la-vendedora");
                ctrl.ProponerFormaPorId("marco-ampliado");
            });

            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True, $"La salida no se abrió tras semilla {semilla}.");
        }

        // ---- Ayudantes ----

        static IEnumerator CargarBase()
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

        static IEnumerator CargarMundo3(string rutaGuardado)
        {
            yield return CargarBase();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            yield return gestor.IrAMundo("Pasaje");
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
            GestorDeMundo gestor, Action preparar)
        {
            SignoEnEscena s = gestor.BuscarSignoEnEscena(idSigno);
            if (s.EstaRehecho) yield break;
            ColocarFrenteASigno(figura, s);
            cam.IntentarEncuadrarSigno(s.Encuadrable, inmediato: true);
            yield return null;
            preparar();
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(s.EstaRehecho, Is.True, $"No se pudo completar {idSigno} tras secuencias aleatorias.");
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

        IEnumerator CruzarSalidaConTeclado(MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, GestorDeMundo gestor)
        {
            cam.CancelarCelebracion();
            SalidaDeMundo salida = gestor.SalidaActiva;
            bool cruzo = false;
            gestor.AlCompletarMundo += () => cruzo = true;

            MoverFiguraDirecto(figura, new Vector3(0f, 0.05f, 129.0f));
            cam.Actualizar(0f, inmediato: true);
            salida.AplicarEstado(true, inmediato: true);
            yield return null;

            entrada.Press(teclado.wKey);
            for (int i = 0; i < 160 && !cruzo && (salida && !salida.HaSidoCruzada); i++)
                yield return null;
            entrada.Release(teclado.wKey);
            yield return null;
            if (gestor.EnTransicionDeMundo)
                yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);

            Assert.That(cruzo || (salida && salida.HaSidoCruzada), Is.True, "La figura no cruzó la salida hacia Ciudad Alta con teclado.");
        }

        IEnumerator CruzarSalidaConMando(MovimientoFigura figura, CamaraCompuesta cam, Gamepad mando, GestorDeMundo gestor)
        {
            cam.CancelarCelebracion();
            SalidaDeMundo salida = gestor.SalidaActiva;
            bool cruzo = false;
            gestor.AlCompletarMundo += () => cruzo = true;

            MoverFiguraDirecto(figura, new Vector3(0f, 0.05f, 129.0f));
            cam.Actualizar(0f, inmediato: true);
            salida.AplicarEstado(true, inmediato: true);
            yield return null;

            entrada.Set(mando.leftStick, Vector2.up);
            for (int i = 0; i < 160 && !cruzo && (salida && !salida.HaSidoCruzada); i++)
                yield return null;
            entrada.Set(mando.leftStick, Vector2.zero);
            yield return null;
            if (gestor.EnTransicionDeMundo)
                yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);

            Assert.That(cruzo || (salida && salida.HaSidoCruzada), Is.True, "La figura no cruzó la salida hacia Ciudad Alta con mando.");
        }
    }
}
