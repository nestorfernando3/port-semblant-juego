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
    /// Pruebas de juego completas del Mundo 4 (Ciudad Alta):
    /// recorrido entero con ratón, recorrido entero con mando, dos usos del signo clave,
    /// relectura de elemento entre mundos, viaje real con TransicionarAMundo,
    /// guardar/continuar, Empezar de nuevo hasta el muelle y secuencias aleatorias con semilla fija.
    /// </summary>
    public sealed class PruebasMundo4
    {
        InputTestFixture entrada;
        string rutaGuardado;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaGuardado = Path.Combine(Path.GetTempPath(), "ps-juego-mundo4-" + Guid.NewGuid().ToString("N") + ".json");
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
        public IEnumerator RecorridoCompletoMundo4ConRaton()
        {
            Mouse raton = InputSystem.AddDevice<Mouse>();
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarEnCiudadAlta();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            Assert.That(GameObject.Find("Cartel: Figura estatua"), Is.Not.Null);
            Assert.That(GameObject.Find("Oficina vacía de Le Catalogue"), Is.Not.Null);
            Assert.That(GameObject.Find("Balcón sobre la ciudad tendida"), Is.Not.Null);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);

            var prensa = UnityEngine.Object.FindAnyObjectByType<PrensaCatalogoAnimada>();
            Assert.That(prensa, Is.Not.Null, "Falta la máquina que imprime sola en la oficina vacía.");
            Assert.That(prensa.Activa, Is.True);

            var vistaCiudad = UnityEngine.Object.FindAnyObjectByType<VistaCiudadTendida>();
            Assert.That(vistaCiudad, Is.Not.Null, "Falta VistaCiudadTendida en el balcón.");
            Assert.That(vistaCiudad.CantidadCasasInstanciadas, Is.GreaterThanOrEqualTo(150));
            Assert.That(vistaCiudad.CantidadDistritos, Is.EqualTo(5));
            Assert.That(vistaCiudad.EstaDistritoConColor("mundo-4"), Is.False,
                "Antes de rehacer nombre-ciudad, Ciudad Alta debe seguir en grisalla sobre el balcón.");

            // 1. Umbral: la placa pequeña y el banco (Disputar con dos nombres respaldados + usuario).
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-banco");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, umbral);
            yield return ArrastrarConRaton(ctrl, raton, "umbral-banco", "nombre-placa-oficial");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-placa-oficial", "respaldo-placa-banco");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-banco", "nombre-banco-vecinos");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-banco-vecinos", "respaldo-nombre-banco");
            yield return ArrastrarConRaton(ctrl, raton, "umbral-banco", "quien-usa-banco");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            Assert.That(ctrl.FormasVisibles, Is.True);
            yield return PulsarFormaConRaton(ctrl, raton, "dos-nombres");
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(umbral.EstaRehecho, Is.True);
            Assert.That(umbral.PaletaElegida, Is.EqualTo("banco"));
            Assert.That(umbral.NombresRehechosVisiblesCount, Is.EqualTo(2));
            Assert.That(umbral.ImpresoBaseDisputarVisible, Is.True, "La placa base del banco debe quedar debajo sin tachar.");
            Assert.That(vistaCiudad.EstaDistritoConColor("mundo-4"), Is.False, "El banco no basta para encender la Ciudad Alta en la vista.");
            Assert.That(cam.EstaCelebrando, Is.True);
            Assert.That(figura.Bloqueado, Is.False);

            // 2. Desarrollo (la grúa): Distinguir + borrado por retrazar + aviso/absorción Falta.Cosa + reintento.
            SignoEnEscena grua = gestor.BuscarSignoEnEscena("desarrollo-grua");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, grua);
            bool distinguio = false;
            ctrl.AlDistinguir += _ => distinguio = true;

            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-grua", "placa-inventario-gemela");
            Assert.That(distinguio, Is.True, "Unir la placa de la grúa con la caja numerada debe ejecutar Distinguir.");

            // Retrazar el mismo vínculo lo borra.
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-grua", "nombre-numero-grua");
            int vinculosAntes = gestor.Gramatica.Vinculos.Count;
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-grua", "nombre-numero-grua");
            Assert.That(gestor.Gramatica.Vinculos.Count, Is.EqualTo(vinculosAntes - 1), "Retrazar debe borrar el vínculo.");

            // Dos nombres respaldados + usuario pero sin brazo de la grúa (Cosa) genera aviso débil y absorción Falta.Cosa.
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-grua", "nombre-numero-grua");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-numero-grua", "trabajador-grua-a");
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-grua", "nombre-propio-grua");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-propio-grua", "trabajador-grua-b");
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-grua", "quien-mantiene-grua");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(ctrl.AvisoDebilActivo, Is.True);
            if (gestor.AvisoSimulacro) Assert.That(gestor.AvisoSimulacro.Valor, Is.GreaterThan(0.9f));

            yield return PulsarFormaConRaton(ctrl, raton, "dos-nombres");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Cosa));
            Assert.That(cam.EstaEncuadrando, Is.True);

            // Reintento inmediato enlazando la Cosa (brazo-de-grua).
            yield return ArrastrarConRaton(ctrl, raton, "desarrollo-grua", "brazo-de-grua");
            yield return null;
            Assert.That(ctrl.AbsorcionVisible, Is.False);
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "dos-nombres");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(grua.EstaRehecho, Is.True);
            Assert.That(grua.PaletaElegida, Is.EqualTo("grua"));
            Assert.That(grua.ImpresoBaseDisputarVisible, Is.True);

            // 3. Signo clave (nombre-ciudad): absorción Falta.Respaldo con 1 solo respaldo y luego Uso 1 (biblioteca).
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("nombre-ciudad");
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, clave);
            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", "nombre-port-semblant");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-port-semblant", "respaldo-port-semblant");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", "quien-cuida-biblioteca");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Debil));
            Assert.That(ctrl.AvisoDebilActivo, Is.True);

            yield return PulsarFormaConRaton(ctrl, raton, "dos-nombres");
            yield return SoltarConTeclado(teclado, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Respaldo));

            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", "nombre-la-otra-orilla");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-la-otra-orilla", "respaldo-la-otra-orilla");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "dos-nombres");
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(clave.PaletaElegida, Is.EqualTo("biblioteca"));
            Assert.That(clave.NombresRehechosVisiblesCount, Is.EqualTo(2));
            Assert.That(clave.ImpresoBaseDisputarVisible, Is.True, "La placa oficial Port-Semblant no debe borrarse.");
            Assert.That(gestor.Figura.Definicion, Is.GreaterThanOrEqualTo(0.2f));
            Assert.That(gestor.Figura.TieneMancha, Is.True);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True, "Rehacer el nombre de la ciudad debe abrir la salida.");

            yield return null;
            Assert.That(vistaCiudad.EstaDistritoConColor("mundo-4"), Is.True,
                "Tras rehacer nombre-ciudad, la vista del balcón debe teñir el barrio del Mundo 4.");
            Assert.That(vistaCiudad.EstaDistritoConColor("mundo-2"), Is.False,
                "Los mundos cuyo signo clave no se ha rehecho deben seguir en grisalla desde el balcón.");
            Assert.That(vistaCiudad.EstaDistritoConColor("mundo-5"), Is.False);
            Color colorVistaBiblioteca = vistaCiudad.PaletaActivaDeDistrito("mundo-4")[0];

            // 4. Relectura del sello de la caja traída del Mundo 2 (sirve igual aunque venga en grisalla).
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-sello-caja");
            PuntoDeElemento pCajaM2 = relectura.BuscarPunto("caja-sellada-puerto");
            Assert.That(pCajaM2, Is.Not.Null);
            Assert.That(pCajaM2.VieneDeOtroMundo, Is.True);
            Assert.That(pCajaM2.OrigenRehecho, Is.False);

            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, relectura);
            yield return ArrastrarConRaton(ctrl, raton, "relectura-sello-caja", "caja-sellada-puerto");
            yield return ArrastrarConRaton(ctrl, raton, "relectura-sello-caja", "nombre-sello-francia");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-sello-francia", "respaldo-sello-aduana");
            yield return ArrastrarConRaton(ctrl, raton, "relectura-sello-caja", "nombre-origen-isla");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-origen-isla", "respaldo-sello-carga");
            yield return ArrastrarConRaton(ctrl, raton, "relectura-sello-caja", "quien-anota-caja");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "saco");
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(relectura.EstaRehecho, Is.True);
            Assert.That(relectura.PaletaElegida, Is.EqualTo("caja-releida"));
            Assert.That(relectura.ImpresoBaseDisputarVisible, Is.True);

            // 5. Relectura del signo clave cambiando de Uso 1 (biblioteca) a Uso 2 (plaza).
            yield return AcercarYEncuadrarConTeclado(figura, cam, teclado, clave);
            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", "nombre-port-semblant");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-port-semblant", "respaldo-port-semblant");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", "nombre-la-otra-orilla");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-la-otra-orilla", "respaldo-la-otra-orilla");
            yield return ArrastrarConRaton(ctrl, raton, "nombre-ciudad", "quien-canta-plaza");
            yield return null;
            Assert.That(gestor.Gramatica.Firmeza, Is.EqualTo(FirmezaDelVinculo.Firme));
            yield return PulsarFormaConRaton(ctrl, raton, "plaza-canto");
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(clave.PaletaElegida, Is.EqualTo("plaza"), "La relectura del clave debe cambiar a la paleta de la plaza.");
            yield return null;
            Assert.That(vistaCiudad.EstaDistritoConColor("mundo-4"), Is.True);
            Color colorVistaPlaza = vistaCiudad.PaletaActivaDeDistrito("mundo-4")[0];
            Assert.That(Vector4.Distance(colorVistaBiblioteca, colorVistaPlaza), Is.GreaterThan(0.15f),
                "La mancha del Mundo 4 en el balcón debe reflejar el cambio de paleta de biblioteca a plaza.");

            // 6. Cruza la salida abierta hacia Barrio Viejo caminando con teclado real.
            bool cruzoSalida = false;
            gestor.SalidaActiva.AlCruzarSalida += () => cruzoSalida = true;
            yield return CruzarSalidaHaciaEsteConTeclado(figura, cam, teclado, gestor, () => cruzoSalida);
            Assert.That(cruzoSalida, Is.True, "La figura debe cruzar caminando la salida hacia Barrio Viejo.");
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);
            if (gestor.EnTransicionDeMundo)
                yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator RecorridoCompletoMundo4ConMando()
        {
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            yield return CargarEnCiudadAlta();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            ctrl.AlternarTrazado = true;

            // 1. Umbral con mando.
            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-banco");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, umbral);
            yield return VincularConMandoAlternar(ctrl, mando, "umbral-banco", "nombre-placa-oficial");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-placa-oficial", "respaldo-placa-banco");
            yield return VincularConMandoAlternar(ctrl, mando, "umbral-banco", "nombre-banco-vecinos");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-banco-vecinos", "respaldo-nombre-banco");
            yield return VincularConMandoAlternar(ctrl, mando, "umbral-banco", "quien-usa-banco");
            yield return ElegirFormaConMando(ctrl, mando, "plaza-canto");
            yield return SoltarConMando(mando, cam);
            Assert.That(umbral.EstaRehecho, Is.True);

            // 2. Desarrollo (grúa) con mando.
            SignoEnEscena grua = gestor.BuscarSignoEnEscena("desarrollo-grua");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, grua);
            yield return VincularConMandoAlternar(ctrl, mando, "desarrollo-grua", "brazo-de-grua");
            yield return VincularConMandoAlternar(ctrl, mando, "desarrollo-grua", "nombre-numero-grua");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-numero-grua", "trabajador-grua-a");
            yield return VincularConMandoAlternar(ctrl, mando, "desarrollo-grua", "nombre-propio-grua");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-propio-grua", "trabajador-grua-b");
            yield return VincularConMandoAlternar(ctrl, mando, "desarrollo-grua", "quien-mantiene-grua");
            yield return ElegirFormaConMando(ctrl, mando, "marco-ampliado");
            yield return SoltarConMando(mando, cam);
            Assert.That(grua.EstaRehecho, Is.True);

            // 3. Signo clave con absorción Falta.Respaldo y luego Uso 2 (plaza) con mando.
            SignoEnEscena clave = gestor.BuscarSignoEnEscena("nombre-ciudad");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, clave);
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-ciudad", "nombre-la-otra-orilla");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-la-otra-orilla", "respaldo-la-otra-orilla");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-ciudad", "quien-canta-plaza");
            yield return ElegirFormaConMando(ctrl, mando, "plaza-canto");
            yield return SoltarConMando(mando, cam, esperarAbsorcion: true);
            Assert.That(ctrl.AbsorcionVisible, Is.True);
            Assert.That(ctrl.UltimasFaltas, Is.EqualTo(Falta.Respaldo));

            yield return VincularConMandoAlternar(ctrl, mando, "nombre-ciudad", "nombre-port-semblant");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-port-semblant", "respaldo-port-semblant");
            yield return ElegirFormaConMando(ctrl, mando, "plaza-canto");
            yield return SoltarConMando(mando, cam);
            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(clave.PaletaElegida, Is.EqualTo("plaza"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 4. Recarga, ContinuarYEsperar y comprobar persistencia de alternarTrazado y paleta plaza.
            yield return CargarBase();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            yield return gestor.ContinuarYEsperar();
            yield return null;

            cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ctrl = gestor.Controlador;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-4"));
            Assert.That(ctrl.AlternarTrazado, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("umbral-banco").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("desarrollo-grua").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("nombre-ciudad").PaletaElegida, Is.EqualTo("plaza"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 5. Relectura con mando cambiando a Uso 1 (biblioteca).
            clave = gestor.BuscarSignoEnEscena("nombre-ciudad");
            yield return AcercarYEncuadrarConMando(figura, cam, mando, clave);
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-ciudad", "nombre-port-semblant");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-port-semblant", "respaldo-port-semblant");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-ciudad", "nombre-la-otra-orilla");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-la-otra-orilla", "respaldo-la-otra-orilla");
            yield return VincularConMandoAlternar(ctrl, mando, "nombre-ciudad", "quien-cuida-biblioteca");
            yield return ElegirFormaConMando(ctrl, mando, "dos-nombres");
            yield return SoltarConMando(mando, cam);
            Assert.That(clave.PaletaElegida, Is.EqualTo("biblioteca"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ViajeRealEntreMundosGuardarContinuarYEmpezarDeNuevoHastaElMuelle()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            // 1. Arranca en Base (escena real del mundo 1: Muelle + Mercado) y viaja al mundo inmediatamente anterior a Ciudad Alta.
            yield return CargarBase();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            int indiceM4 = -1;
            for (int i = 0; i < gestor.Mundos.Count; i++)
                if (gestor.Mundos[i] && gestor.Mundos[i].idMundo == "mundo-4") { indiceM4 = i; break; }
            Assert.That(indiceM4, Is.GreaterThan(0), "El Mundo 4 debe estar registrado en GestorDeMundo después de mundos previos.");

            int indiceAnterior = indiceM4 - 1;
            if (indiceAnterior != gestor.IndiceMundoActivo)
                yield return gestor.IrAMundo(indiceAnterior);

            string escenaAnterior = gestor.MundoActivo.nombreEscena;
            Assert.That(SceneManager.GetSceneByName(escenaAnterior).isLoaded, Is.True);

            // 2. Transición real con escenas (TransicionarAMundo) desde el mundo anterior a CiudadAlta.
            yield return gestor.IrAMundo("mundo-4");
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-4"));
            Assert.That(SceneManager.GetSceneByName("CiudadAlta").isLoaded, Is.True, "Debe cargarse CiudadAlta.unity.");
            Assert.That(SceneManager.GetSceneByName(escenaAnterior).isLoaded, Is.False, "Debe descargarse la escena del mundo anterior.");

            // Comprueba la resolución en vivo del elemento entre mundos (caja del mundo 2).
            SignoEnEscena relectura = gestor.BuscarSignoEnEscena("relectura-sello-caja");
            PuntoDeElemento pCaja = relectura.BuscarPunto("caja-sellada-puerto");
            Assert.That(pCaja.OrigenRehecho, Is.False);
            gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-2",
                idSigno = "desarrollo-cajas",
                forma = "saco",
                idPersona = "quien-carga",
                paleta = "almacenes",
            });
            gestor.ResolverElementosDeOtrosMundos();
            Assert.That(pCaja.OrigenRehecho, Is.True,
                "Cuando desarrollo-cajas del mundo 2 está rehecho, la caja de relectura debe mostrar su estado rehecho.");
            yield return null;
            var vistaViaje = UnityEngine.Object.FindAnyObjectByType<VistaCiudadTendida>();
            Assert.That(vistaViaje, Is.Not.Null);
            Assert.That(vistaViaje.EstaDistritoConColor("mundo-2"), Is.False,
                "Solo el signo clave enciende un barrio en la vista del balcón.");
            gestor.EstadoPartida.RegistrarSignoRehecho(new SignoGuardado
            {
                idMundo = "mundo-2",
                idSigno = "clave-saco-cafe",
                forma = "saco-mano",
                idPersona = "quien-cultiva",
                paleta = "cultiva",
            });
            yield return null;
            yield return null;
            Assert.That(vistaViaje.EstaDistritoConColor("mundo-2"), Is.True,
                "Al rehacer el saco de café, la vista del balcón debe encender el distrito de Almacenes.");
            Assert.That(vistaViaje.EstaDistritoConColor("mundo-5"), Is.False,
                "Los barrios no rehechos deben mantenerse en grisalla sobre el balcón.");

            // 3. Rehace el umbral y el signo clave y guarda automáticamente.
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;

            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-banco");
            ColocarFrenteASigno(figura, umbral);
            cam.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-placa-oficial"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-placa-oficial", "respaldo-placa-banco"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-banco-vecinos"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-banco-vecinos", "respaldo-nombre-banco"), Is.True);
            Assert.That(ctrl.TrazarPorId("umbral-banco", "quien-usa-banco"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            yield return null;
            yield return SoltarConTeclado(teclado, cam);
            Assert.That(umbral.EstaRehecho, Is.True);

            SignoEnEscena clave = gestor.BuscarSignoEnEscena("nombre-ciudad");

            ColocarFrenteASigno(figura, clave);
            cam.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
            yield return null;
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-port-semblant"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-port-semblant", "respaldo-port-semblant"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-la-otra-orilla"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-la-otra-orilla", "respaldo-la-otra-orilla"), Is.True);
            Assert.That(ctrl.TrazarPorId("nombre-ciudad", "quien-cuida-biblioteca"), Is.True);
            Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            yield return null;
            yield return SoltarConTeclado(teclado, cam);

            Assert.That(clave.EstaRehecho, Is.True);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            Assert.That(gestor.Progreso.ExisteGuardado, Is.True);

            // 4. Recarga Base desde cero y continúa en CiudadAlta recuperando progreso real.
            yield return CargarBase();
            gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            gestor.Progreso.RutaPersonalizada = rutaGuardado;
            yield return gestor.ContinuarYEsperar();
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-4"));
            Assert.That(SceneManager.GetSceneByName("CiudadAlta").isLoaded, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("nombre-ciudad").EstaRehecho, Is.True);
            Assert.That(gestor.BuscarSignoEnEscena("nombre-ciudad").PaletaElegida, Is.EqualTo("biblioteca"));
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);

            // 5. Empezar de nuevo desde CiudadAlta devuelve al muelle del primer mundo sin restos.
            gestor.EmpezarDeNuevo();
            yield return new WaitUntil(() => !gestor.EnTransicionDeMundo);
            yield return null;

            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-1"));
            Assert.That(SceneManager.GetSceneByName("Muelle").isLoaded, Is.True, "Empezar de nuevo debe recargar Muelle.");
            Assert.That(SceneManager.GetSceneByName("CiudadAlta").isLoaded, Is.False, "Empezar de nuevo debe descargar CiudadAlta.");
            Assert.That(gestor.Figura.transform.position.z, Is.LessThan(-40f), "La figura debe volver al embarcadero del muelle.");
            Assert.That(gestor.Figura.Definicion, Is.Zero);
            Assert.That(gestor.Figura.CantidadManchas, Is.Zero);
            Assert.That(gestor.Progreso.ExisteGuardado, Is.False);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator SecuenciasAleatoriasConSemillaFijaNuncaAtascanCiudadAlta(
            [Values(401, 402, 403)] int semilla)
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            yield return CargarEnCiudadAlta();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            var cam = UnityEngine.Object.FindAnyObjectByType<CamaraCompuesta>();
            var figura = UnityEngine.Object.FindAnyObjectByType<MovimientoFigura>();
            ControladorDeGramatica ctrl = gestor.Controlador;
            gestor.Progreso.RutaPersonalizada = rutaGuardado;

            string[] idsSignos = { "umbral-banco", "desarrollo-grua", "nombre-ciudad", "relectura-sello-caja" };
            var azar = new System.Random(semilla);

            for (int paso = 0; paso < 60; paso++)
            {
                int op = azar.Next(8);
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
                            if (d.respaldos is { Length: > 0 })
                            {
                                var r = d.respaldos[azar.Next(d.respaldos.Length)];
                                ctrl.TrazarPorId(d.idSigno, r.idNombre);
                                ctrl.TrazarPorId(r.idNombre, r.idPersona);
                            }
                            if (d.usos is { Length: > 0 })
                            {
                                var u = d.usos[azar.Next(d.usos.Length)];
                                if (!string.IsNullOrEmpty(u.idCosa))
                                    ctrl.TrazarPorId(d.idSigno, u.idCosa);
                                ctrl.TrazarPorId(d.idSigno, u.idPersona);
                            }
                        }
                        break;
                }
                yield return null;
            }

            // Recuperación tras 60 operaciones aleatorias: la figura queda libre y el umbral y el signo clave abren la salida.
            if (cam.EstaEncuadrando) cam.SalirDeSigno(inmediato: true);
            Assert.That(figura.Bloqueado, Is.False, "La figura quedó bloqueada tras secuencias aleatorias en Ciudad Alta.");

            SignoEnEscena umbral = gestor.BuscarSignoEnEscena("umbral-banco");
            if (!umbral.EstaRehecho)
            {
                ColocarFrenteASigno(figura, umbral);
                cam.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
                yield return null;
                if (gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre)
                {
                    gestor.Gramatica.Abandonar();
                    cam.SalirDeSigno(inmediato: true);
                    cam.IntentarEncuadrarSigno(umbral.Encuadrable, inmediato: true);
                    yield return null;
                }
                Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-placa-oficial"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-placa-oficial", "respaldo-placa-banco"), Is.True);
                Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-banco-vecinos"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-banco-vecinos", "respaldo-nombre-banco"), Is.True);
                Assert.That(ctrl.TrazarPorId("umbral-banco", "quien-usa-banco"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(umbral.EstaRehecho, Is.True, $"umbral-banco quedó sin salida tras semilla {semilla}.");
            }

            SignoEnEscena clave = gestor.BuscarSignoEnEscena("nombre-ciudad");
            if (!clave.EstaRehecho)
            {
                ColocarFrenteASigno(figura, clave);
                cam.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
                yield return null;
                if (gestor.Gramatica.Paso != PasoDelSigno.SinEncuadre)
                {
                    gestor.Gramatica.Abandonar();
                    cam.SalirDeSigno(inmediato: true);
                    cam.IntentarEncuadrarSigno(clave.Encuadrable, inmediato: true);
                    yield return null;
                }
                Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-port-semblant"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-port-semblant", "respaldo-port-semblant"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-la-otra-orilla"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-la-otra-orilla", "respaldo-la-otra-orilla"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-ciudad", "quien-cuida-biblioteca"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
                yield return null;
                yield return SoltarConTeclado(teclado, cam);
                Assert.That(clave.EstaRehecho, Is.True, $"nombre-ciudad quedó sin salida tras semilla {semilla}.");
            }

            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True,
                $"La salida de Ciudad Alta no se abrió tras la prueba de atasco con semilla {semilla}.");
        }

        // ---- Ayudantes de carga y entrada simulada real ----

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

        static IEnumerator CargarEnCiudadAlta()
        {
            yield return CargarBase();
            var gestor = UnityEngine.Object.FindAnyObjectByType<GestorDeMundo>();
            yield return gestor.IrAMundo("mundo-4");
            yield return null;
            yield return null;
        }

        static void ColocarFrenteASigno(MovimientoFigura figura, SignoEnEscena signo)
        {
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            Vector3 destino = signo.Encuadrable.CentroActivacionMundo;
            destino.y = signo.transform.position.y + 0.05f;
            figura.transform.position = destino;
            cc.enabled = true;
            Physics.SyncTransforms();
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

        IEnumerator CruzarSalidaHaciaEsteConTeclado(
            MovimientoFigura figura, CamaraCompuesta cam, Keyboard teclado, GestorDeMundo gestor, Func<bool> yaCruzo)
        {
            cam.CancelarCelebracion();
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            figura.transform.position = new Vector3(36.5f, 10.55f, 146.5f);
            cc.enabled = true;
            Physics.SyncTransforms();
            cam.Actualizar(0f, inmediato: true);
            gestor.SalidaActiva.AplicarEstado(true, inmediato: true);
            yield return null;

            // Calcula las teclas de desplazamiento real para caminar hacia +X (la orientación de la salida).
            Vector3 local = Quaternion.Euler(0f, -cam.GiroBaseMovimiento, 0f) * Vector3.right;
            var teclaX = local.x > 0.25f ? teclado.dKey : (local.x < -0.25f ? teclado.aKey : null);
            var teclaZ = local.z > 0.25f ? teclado.wKey : (local.z < -0.25f ? teclado.sKey : null);
            if (teclaX == null && teclaZ == null) teclaZ = teclado.wKey;

            if (teclaX != null) entrada.Press(teclaX);
            if (teclaZ != null) entrada.Press(teclaZ);
            for (int i = 0; i < 150 && !yaCruzo(); i++)
                yield return null;
            if (teclaX != null) entrada.Release(teclaX);
            if (teclaZ != null) entrada.Release(teclaZ);
            yield return null;
        }
    }
}
