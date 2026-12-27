using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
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
    /// Pruebas de principio a fin del juego entero:
    /// dos partidas completas desde el título hasta volver al título (una con ratón y teclado en el primer uso
    /// de cada signo clave, y otra con mando en el segundo uso), comprobación de ausencia de atascos en cualquier
    /// orden y posición alcanzable a pie, y lectura fiel de elementos entre mundos y del balcón de Ciudad Alta.
    /// </summary>
    public sealed partial class PruebasJuegoEntero
    {
        InputTestFixture entrada;
        string rutaProgreso;
        string rutaOpciones;

        [SetUp]
        public void Preparar()
        {
            entrada = new InputTestFixture();
            entrada.Setup();
            rutaProgreso = Path.Combine(Path.GetTempPath(), "ps-juego-entero-prog-" + Guid.NewGuid().ToString("N") + ".json");
            rutaOpciones = Path.Combine(Path.GetTempPath(), "ps-juego-entero-opt-" + Guid.NewGuid().ToString("N") + ".json");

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

            foreach (Grisalla g in Object.FindObjectsByType<Grisalla>(FindObjectsSortMode.None))
            {
                if (g && g.gameObject.scene.name == "Base" && g.Variantes is { Length: > 0 })
                    g.Actual = 0;
            }

            entrada?.TearDown();

            if (!string.IsNullOrEmpty(rutaProgreso) && File.Exists(rutaProgreso)) File.Delete(rutaProgreso);
            if (!string.IsNullOrEmpty(rutaOpciones) && File.Exists(rutaOpciones)) File.Delete(rutaOpciones);
        }

        [UnityTest, Timeout(420000)]
        public IEnumerator JuegoEnteroConRatonYTecladoUsoA()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();
            Mouse raton = InputSystem.AddDevice<Mouse>();

            // 0. Título sobre el muelle vivo y comienzo desde Empezar de nuevo.
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = true;
            yield return CargarJuegoConProgreso();
            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;
            MenuDePartida menu = gestor.Menu;

            menu.RefrescarTextosYEstilo();
            yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));
            Assert.That(SceneManager.GetSceneByName("Muelle").isLoaded, Is.True);
            Assert.That(SceneManager.GetSceneByName("Mercado").isLoaded, Is.True);
            Assert.That(gestor.HoraDelDia.FraccionAmanecer, Is.LessThan(0.1f));
            Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("BotonEmpezarNuevo"));

            entrada.PressAndRelease(teclado.enterKey);
            yield return null;
            Assert.That(menu.Abierto, Is.False);
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = false;

            // Prólogo a pie desde el embarcadero hacia el mercado al amanecer.
            Assert.That(GameObject.Find("Prólogo: Cartel de círculo cerrado"), Is.Not.Null);
            float zInicioPrologo = figura.transform.position.z;
            yield return CaminarEnDireccionConTeclado(figura, cam, teclado, Vector3.forward, 12.0f);
            Assert.That(figura.transform.position.z, Is.GreaterThan(zInicioPrologo + 8.0f),
                "La figura debe recorrer el prólogo del muelle caminando.");
            Assert.That(figura.transform.position.y, Is.GreaterThan(-0.25f));

            // 1. Mundo 1 (Mercado, Distinguir, Acuarela): umbral obligatorio, Uso A del signo clave y signos para relectura posterior.
            yield return CompletarSignoDistinguirRaton(figura, cam, teclado, raton, gestor,
                "umbral-cestas", "gaviotas-del-mar", "quien-recoge-cestas", "gaviota");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False, "Solo el umbral no debe abrir la salida.");
            yield return CompletarSignoDistinguirRaton(figura, cam, teclado, raton, gestor,
                "seco", "pescado-seco", "quien-seca", "pescado-tendido");
            Assert.That(gestor.BuscarSignoEnEscena("seco").PaletaElegida, Is.EqualTo("seco"));
            Assert.That(gestor.Progreso.ExistePrimerCuadro, Is.True, "El primer signo encuadrado del Mundo 1 debe guardarse junto a la partida.");
            yield return CompletarSignoDistinguirRaton(figura, cam, teclado, raton, gestor,
                "vivo", "pescado-vivo", "quien-lo-trae-vivo", "cola");
            yield return CompletarSignoDistinguirRaton(figura, cam, teclado, raton, gestor,
                "frito", "pescado-frito", "quien-frie", "sarten");
            yield return CompletarSignoDistinguirRaton(figura, cam, teclado, raton, gestor,
                "hielo", "hielo-en-bloque", "quien-vende-hielo", "bloque");
            yield return CompletarSignoDistinguirRaton(figura, cam, teclado, raton, gestor,
                "toldos", "lona-de-sombra", "quien-tiende-toldo", "franjas");

            Color pigmentoM1 = ObtenerPigmentoUso(gestor, "mundo-1", "seco", "quien-seca");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 1, "mundo-1", pigmentoM1);

            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(0f, 0.05f, 41.0f), Vector3.forward, "mundo-2");
            VerificarEscenasActivas(cargadas: new[] { "Base", "Almacenes" }, descargadas: new[] { "Muelle", "Mercado" });
            VerificarProgresoYFigura(gestor, 1, "mundo-1", pigmentoM1);

            // Cierra y continúa entre Mundo 1 y Mundo 2 para confirmar que se conserva todo.
            yield return CerrarYContinuarPartida(desdeTituloConTeclado: teclado);
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            ctrl = gestor.Controlador;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-2"));
            VerificarEscenasActivas(cargadas: new[] { "Base", "Almacenes" }, descargadas: new[] { "Muelle", "Mercado" });
            VerificarProgresoYFigura(gestor, 1, "mundo-1", pigmentoM1);
            Assert.That(gestor.EstaSignoRehechoEnPartida("mundo-1", "seco"), Is.True);
            Assert.That(gestor.EstaSignoRehechoEnPartida("mundo-1", "hielo"), Is.True);
            Assert.That(gestor.EstaSignoRehechoEnPartida("mundo-1", "toldos"), Is.True);

            // 2. Mundo 2 (Almacenes, Rastrear, Acuarela con tinta corrida): verifica hielo del Mercado y elige Uso A.
            PuntoDeElemento pHieloM1 = gestor.BuscarSignoEnEscena("relectura-hielo").BuscarPunto("hielo-del-mercado");
            Assert.That(pHieloM1.OrigenRehecho, Is.True, "El hielo del Mercado debe llegar rehecho a Almacenes.");
            Assert.That(pHieloM1.TecnicaOrigenAplicada, Is.EqualTo(TecnicaDeColor.Acuarela));
            Assert.That(pHieloM1.PaletaOrigenAplicada, Is.Not.Null);

            yield return CompletarUmbralHuellasRaton(figura, cam, teclado, raton, gestor);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarDesarrolloCajasRaton(figura, cam, teclado, raton, gestor);
            yield return CompletarClaveCafeRaton(figura, cam, teclado, raton, gestor, "quien-cultiva", "rastro-cafe");
            Assert.That(gestor.BuscarSignoEnEscena("clave-saco-cafe").PaletaElegida, Is.EqualTo("cultiva"));

            Color pigmentoM2 = ObtenerPigmentoUso(gestor, "mundo-2", "clave-saco-cafe", "quien-cultiva");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 2, "mundo-2", pigmentoM2);

            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(69.2f, 0.05f, 68.5f), Vector3.right, "mundo-3");
            VerificarEscenasActivas(cargadas: new[] { "Base", "Pasaje" }, descargadas: new[] { "Muelle", "Mercado", "Almacenes" });
            VerificarProgresoYFigura(gestor, 2, "mundo-2", pigmentoM2);

            yield return CerrarYContinuarPartida();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            ctrl = gestor.Controlador;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-3"));
            VerificarEscenasActivas(cargadas: new[] { "Base", "Pasaje" }, descargadas: new[] { "Almacenes" });
            VerificarProgresoYFigura(gestor, 2, "mundo-2", pigmentoM2);

            // 3. Mundo 3 (El Pasaje, Desmontar, Acrílico): verifica saco del Mundo 2 (Uso A) y toldo del Mundo 1.
            PuntoDeElemento pSacoM2 = gestor.BuscarSignoEnEscena("taza-exotique").BuscarPunto("saco-cafe-almacenes");
            Assert.That(pSacoM2.OrigenRehecho, Is.True);
            Assert.That(pSacoM2.IndiceUsoOrigenAplicado, Is.EqualTo(0), "El saco en Pasaje debe reflejar el Uso A de Almacenes.");
            Assert.That(pSacoM2.TecnicaOrigenAplicada, Is.EqualTo(TecnicaDeColor.AcuarelaConTintaCorrida));
            VerificarPaletaCercana(pSacoM2.PaletaOrigenAplicada, ObtenerPaletaUso(gestor, "mundo-2", "clave-saco-cafe", "quien-cultiva"), "saco-cafe-almacenes Uso A");

            PuntoDeElemento pToldoM1 = gestor.BuscarSignoEnEscena("relectura-toldo").BuscarPunto("relectura-toldo");
            Assert.That(pToldoM1.OrigenRehecho, Is.True);
            Assert.That(pToldoM1.TecnicaOrigenAplicada, Is.EqualTo(TecnicaDeColor.Acuarela));

            yield return CompletarUmbralEscaparateRaton(figura, cam, teclado, raton, gestor);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarClavePostalRaton(figura, cam, teclado, raton, gestor,
                "parte-fotografo", "parte-carga", "la-vendedora", "marco-ampliado");
            Assert.That(gestor.BuscarSignoEnEscena("postal-vendedora").PaletaElegida, Is.EqualTo("vendedora"));

            Color pigmentoM3 = ObtenerPigmentoUso(gestor, "mundo-3", "postal-vendedora", "la-vendedora");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 3, "mundo-3", pigmentoM3);

            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(0f, 0.05f, 129.0f), Vector3.forward, "mundo-4");
            VerificarEscenasActivas(cargadas: new[] { "Base", "CiudadAlta" }, descargadas: new[] { "Pasaje" });
            VerificarProgresoYFigura(gestor, 3, "mundo-3", pigmentoM3);

            yield return CerrarYContinuarPartida();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            ctrl = gestor.Controlador;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-4"));
            VerificarEscenasActivas(cargadas: new[] { "Base", "CiudadAlta" }, descargadas: new[] { "Pasaje" });
            VerificarProgresoYFigura(gestor, 3, "mundo-3", pigmentoM3);

            // 4. Mundo 4 (Ciudad Alta, Disputar, Acrílico denso): verifica el primer cuadro impreso, caja del Mundo 2, balcón y Uso A.
            CuadroDelJugadorEnVenta cuadroVenta = Object.FindAnyObjectByType<CuadroDelJugadorEnVenta>();
            Assert.That(cuadroVenta, Is.Not.Null, "Falta CuadroDelJugadorEnVenta en la oficina del Mundo 4.");
            Assert.That(cuadroVenta.MuestraCuadroDelJugador, Is.True,
                "La oficina vacía del Mundo 4 debe mostrar el primer cuadro capturado en el Mundo 1.");

            PuntoDeElemento pCajaM2 = gestor.BuscarSignoEnEscena("relectura-sello-caja").BuscarPunto("caja-sellada-puerto");
            Assert.That(pCajaM2.OrigenRehecho, Is.True, "La caja sellada en Ciudad Alta debe reconocer desarrollo-cajas del Mundo 2.");
            Assert.That(pCajaM2.TecnicaOrigenAplicada, Is.EqualTo(TecnicaDeColor.AcuarelaConTintaCorrida));

            VistaCiudadTendida vista = Object.FindAnyObjectByType<VistaCiudadTendida>();
            Assert.That(vista, Is.Not.Null);
            vista.ActualizarManchas(gestor);
            yield return null;
            Assert.That(vista.EstaDistritoConColor("mundo-1"), Is.True);
            Assert.That(vista.EstaDistritoConColor("mundo-2"), Is.True);
            Assert.That(vista.EstaDistritoConColor("mundo-3"), Is.True);
            Assert.That(vista.EstaDistritoConColor("mundo-4"), Is.False);
            Assert.That(vista.EstaDistritoConColor("mundo-5"), Is.False);
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-1"), ObtenerPaletaUso(gestor, "mundo-1", "seco", "quien-seca"), "Vista M1 Uso A");
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-2"), ObtenerPaletaUso(gestor, "mundo-2", "clave-saco-cafe", "quien-cultiva"), "Vista M2 Uso A");
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-3"), ObtenerPaletaUso(gestor, "mundo-3", "postal-vendedora", "la-vendedora"), "Vista M3 Uso A");

            yield return CompletarUmbralBancoRaton(figura, cam, teclado, raton, gestor);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarClaveNombreCiudadRaton(figura, cam, teclado, raton, gestor, "quien-cuida-biblioteca", "dos-nombres");
            Assert.That(gestor.BuscarSignoEnEscena("nombre-ciudad").PaletaElegida, Is.EqualTo("biblioteca"));
            vista.ActualizarManchas(gestor);
            yield return null;
            Assert.That(vista.EstaDistritoConColor("mundo-4"), Is.True);
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-4"), ObtenerPaletaUso(gestor, "mundo-4", "nombre-ciudad", "quien-cuida-biblioteca"), "Vista M4 Uso A");

            Color pigmentoM4 = ObtenerPigmentoUso(gestor, "mundo-4", "nombre-ciudad", "quien-cuida-biblioteca");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 4, "mundo-4", pigmentoM4);

            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(36.5f, 10.55f, 146.5f), Vector3.right, "mundo-5");
            VerificarEscenasActivas(cargadas: new[] { "Base", "BarrioViejo" }, descargadas: new[] { "CiudadAlta" });
            VerificarProgresoYFigura(gestor, 4, "mundo-4", pigmentoM4);

            yield return CerrarYContinuarPartida();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            ctrl = gestor.Controlador;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-5"));
            VerificarEscenasActivas(cargadas: new[] { "Base", "BarrioViejo" }, descargadas: new[] { "CiudadAlta" });
            VerificarProgresoYFigura(gestor, 4, "mundo-4", pigmentoM4);

            // 5. Mundo 5 (Barrio Viejo, Dudar, Óleo): verifica cielo nocturno, postal del Pasaje (Uso A) y elige Uso A.
            Assert.That(Shader.GetGlobalFloat("_PSNocheCielo"), Is.GreaterThan(0.7f),
                "El cielo nocturno de Barrio Viejo debe aplicarse en shader.");
            PuntoDeElemento pPostalM3 = gestor.BuscarSignoEnEscena("relectura-postal").BuscarPunto("postal-del-pasaje");
            Assert.That(pPostalM3.OrigenRehecho, Is.True);
            Assert.That(pPostalM3.IndiceUsoOrigenAplicado, Is.EqualTo(0), "La postal en Barrio Viejo debe reflejar el Uso A del Pasaje.");
            Assert.That(pPostalM3.TecnicaOrigenAplicada, Is.EqualTo(TecnicaDeColor.Acrilico));
            VerificarPaletaCercana(pPostalM3.PaletaOrigenAplicada, ObtenerPaletaUso(gestor, "mundo-3", "postal-vendedora", "la-vendedora"), "postal-del-pasaje Uso A");

            yield return CompletarUmbralFachadaRaton(figura, cam, teclado, raton, gestor);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarClaveCasaPostalRaton(figura, cam, teclado, raton, gestor, "hilo-abierto", Vector3.left);
            Assert.That(gestor.BuscarSignoEnEscena("casa-postal").PaletaElegida, Is.EqualTo("habitantes"));

            Color pigmentoM5 = ObtenerPigmentoUso(gestor, "mundo-5", "casa-postal", "quienes-habitan");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 5, "mundo-5", pigmentoM5);

            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(-4.0f, 0.05f, 144.6f), Vector3.forward, "regreso");
            VerificarEscenasActivas(cargadas: new[] { "Base", "Regreso" }, descargadas: new[] { "BarrioViejo" });

            // Cierra y continúa ya en el regreso.
            yield return CerrarYContinuarPartida();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            menu = gestor.Menu;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("regreso"));
            VerificarEscenasActivas(cargadas: new[] { "Base", "Regreso" }, descargadas: new[] { "BarrioViejo" });
            Assert.That(Shader.GetGlobalFloat("_PSNocheCielo"), Is.EqualTo(0f).Within(0.01f));
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(1f).Within(0.001f));
            Assert.That(gestor.Figura.CantidadManchas, Is.EqualTo(5));
            Assert.That(gestor.Figura.CirculoCabezaAbierto, Is.True);

            // 6. Regreso con los cinco signos reales en Uso A, forma, paleta y técnica elegidos.
            ControladorDeRegreso regreso = gestor.RegresoActivo;
            Assert.That(regreso, Is.Not.Null);
            Assert.That(regreso.CantidadTramosConColor, Is.EqualTo(5));
            Assert.That(regreso.CantidadTramosGrises, Is.Zero);
            VerificarTramosDeRegreso(regreso, gestor, usoB: false,
                new[] { "pescado-tendido", "rastro-cafe", "marco-ampliado", "dos-nombres", "hilo-abierto" });

            // 7. Imagen final con ratón, comprobación del hilo saliendo limpio de la mano, créditos y retorno al título.
            ActoFinalMuelle actoFinal = regreso.ActoFinal;
            Assert.That(actoFinal, Is.Not.Null);
            MoverFiguraA(figura, actoFinal.Encuadrable.CentroActivacionMundo);
            yield return null;
            yield return null;
            entrada.PressAndRelease(teclado.eKey);
            yield return null;
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(actoFinal.Estado, Is.EqualTo(EstadoActoFinal.Encuadrado));
            VerificarHiloLimpioSinCruzarTorso(gestor.Figura);

            Assert.That(actoFinal.ObtenerPosicionEnPantalla(ActoFinalMuelle.IdAnclaMuelle, out Vector2 pMuelle), Is.True);
            Assert.That(actoFinal.ObtenerPosicionEnPantalla(ActoFinalMuelle.IdExtremoAgua, out Vector2 pAgua), Is.True);
            yield return ArrastrarPantallaConRaton(raton, pMuelle, pAgua);

            Assert.That(actoFinal.LineaAtadaYMuelleAbierto, Is.True);
            Assert.That(actoFinal.OtraFiguraVisible, Is.True);
            VerificarHiloLimpioSinCruzarTorso(gestor.Figura);

            yield return AvanzarFinalHastaCreditos(actoFinal, menu);
            VerificarAutorEnCreditos(menu);

            entrada.PressAndRelease(teclado.escapeKey);
            for (int i = 0; i < 160 && menu.PantallaActual != PantallaMenu.Titulo; i++)
                yield return null;

            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));
            VerificarEscenasActivas(cargadas: new[] { "Base", "Muelle", "Mercado" }, descargadas: new[] { "Regreso" });
            Assert.That(gestor.HoraDelDia.FraccionAmanecer, Is.LessThan(0.1f));
        }

        [UnityTest, Timeout(420000)]
        public IEnumerator JuegoEnteroConMandoUsoB()
        {
            Gamepad mando = InputSystem.AddDevice<Gamepad>();

            // 0. Título sobre el muelle vivo y comienzo con mando.
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = true;
            yield return CargarJuegoConProgreso();
            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;
            MenuDePartida menu = gestor.Menu;
            ctrl.AlternarTrazado = true;

            menu.RefrescarTextosYEstilo();
            yield return null;
            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
            Assert.That(menu.Abierto, Is.False);
            MenuDePartida.AbrirTituloAlIniciarEnPruebas = false;

            // Prólogo a pie con la palanca izquierda del mando.
            float zInicio = figura.transform.position.z;
            yield return CaminarEnDireccionConMando(figura, cam, mando, Vector3.forward, 12.0f);
            Assert.That(figura.transform.position.z, Is.GreaterThan(zInicio + 8.0f));

            // 1. Mundo 1 con mando eligiendo umbral obligatorio y Uso B («quien-pesca»).
            yield return CompletarSignoDistinguirMando(figura, cam, mando, gestor,
                "umbral-cestas", "gaviotas-del-mar", "quien-recoge-cestas", "ola-cesta");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarSignoDistinguirMando(figura, cam, mando, gestor,
                "seco", "pescado-seco", "quien-pesca", "pez-salto");
            Assert.That(gestor.BuscarSignoEnEscena("seco").PaletaElegida, Is.EqualTo("pesca"));
            yield return CompletarSignoDistinguirMando(figura, cam, mando, gestor,
                "vivo", "pescado-vivo", "quien-lo-trae-vivo", "pescado-en-agua");
            yield return CompletarSignoDistinguirMando(figura, cam, mando, gestor,
                "frito", "pescado-frito", "quien-frie", "pescado-en-aceite");
            yield return CompletarSignoDistinguirMando(figura, cam, mando, gestor,
                "hielo", "hielo-en-bloque", "quien-vende-hielo", "hielo-partido");

            Color pigmentoM1B = ObtenerPigmentoUso(gestor, "mundo-1", "seco", "quien-pesca");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 1, "mundo-1", pigmentoM1B);

            yield return CruzarSalidaConMando(figura, cam, mando, gestor, new Vector3(0f, 0.05f, 41.0f), Vector3.forward, "mundo-2");
            VerificarEscenasActivas(cargadas: new[] { "Base", "Almacenes" }, descargadas: new[] { "Muelle", "Mercado" });

            yield return CerrarYContinuarPartida(desdeTituloConMando: mando);
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            ctrl = gestor.Controlador;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-2"));
            Assert.That(ctrl.AlternarTrazado, Is.True, "Continuar debe conservar el modo alternar trazado.");
            VerificarProgresoYFigura(gestor, 1, "mundo-1", pigmentoM1B);

            // 2. Mundo 2 con mando eligiendo umbral, Uso B («quien-carga») y desarrollo-cajas.
            Assert.That(gestor.BuscarSignoEnEscena("relectura-hielo").BuscarPunto("hielo-del-mercado").OrigenRehecho, Is.True);
            yield return CompletarUmbralHuellasMando(figura, cam, mando, gestor);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarDesarrolloCajasMando(figura, cam, mando, gestor);
            yield return CompletarClaveCafeMando(figura, cam, mando, gestor, "quien-carga", "lona-muelle");
            Assert.That(gestor.BuscarSignoEnEscena("clave-saco-cafe").PaletaElegida, Is.EqualTo("carga"));

            Color pigmentoM2B = ObtenerPigmentoUso(gestor, "mundo-2", "clave-saco-cafe", "quien-carga");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 2, "mundo-2", pigmentoM2B);

            yield return CruzarSalidaConMando(figura, cam, mando, gestor, new Vector3(69.2f, 0.05f, 68.5f), Vector3.right, "mundo-3");
            VerificarEscenasActivas(cargadas: new[] { "Base", "Pasaje" }, descargadas: new[] { "Almacenes" });

            yield return CerrarYContinuarPartida();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            ctrl = gestor.Controlador;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-3"));
            VerificarProgresoYFigura(gestor, 2, "mundo-2", pigmentoM2B);

            // 3. Mundo 3 con mando eligiendo Uso B («taller-telon»): saco del Mundo 2 debe reflejar Uso B.
            PuntoDeElemento pSacoM2 = gestor.BuscarSignoEnEscena("taza-exotique").BuscarPunto("saco-cafe-almacenes");
            Assert.That(pSacoM2.OrigenRehecho, Is.True);
            Assert.That(pSacoM2.IndiceUsoOrigenAplicado, Is.EqualTo(1), "El saco en Pasaje debe reflejar el Uso B de Almacenes.");
            VerificarPaletaCercana(pSacoM2.PaletaOrigenAplicada, ObtenerPaletaUso(gestor, "mundo-2", "clave-saco-cafe", "quien-carga"), "saco-cafe-almacenes Uso B");

            // Los toldos no se rehicieron en esta partida: su elemento en Pasaje debe seguir en grisalla.
            Assert.That(gestor.BuscarSignoEnEscena("relectura-toldo").BuscarPunto("relectura-toldo").OrigenRehecho, Is.False);

            yield return CompletarUmbralEscaparateMando(figura, cam, mando, gestor);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarClavePostalMando(figura, cam, mando, gestor,
                "parte-fotografo", "parte-telon", "taller-telon", "telon");
            Assert.That(gestor.BuscarSignoEnEscena("postal-vendedora").PaletaElegida, Is.EqualTo("taller"));

            Color pigmentoM3B = ObtenerPigmentoUso(gestor, "mundo-3", "postal-vendedora", "taller-telon");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 3, "mundo-3", pigmentoM3B);

            yield return CruzarSalidaConMando(figura, cam, mando, gestor, new Vector3(0f, 0.05f, 129.0f), Vector3.forward, "mundo-4");
            VerificarEscenasActivas(cargadas: new[] { "Base", "CiudadAlta" }, descargadas: new[] { "Pasaje" });

            yield return CerrarYContinuarPartida();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            ctrl = gestor.Controlador;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-4"));
            VerificarProgresoYFigura(gestor, 3, "mundo-3", pigmentoM3B);

            // 4. Mundo 4 con mando eligiendo Uso B («quien-canta-plaza»): el balcón lee Uso B de M1..M3.
            Assert.That(gestor.BuscarSignoEnEscena("relectura-sello-caja").BuscarPunto("caja-sellada-puerto").OrigenRehecho, Is.True);
            VistaCiudadTendida vista = Object.FindAnyObjectByType<VistaCiudadTendida>();
            vista.ActualizarManchas(gestor);
            yield return null;
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-1"), ObtenerPaletaUso(gestor, "mundo-1", "seco", "quien-pesca"), "Vista M1 Uso B");
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-2"), ObtenerPaletaUso(gestor, "mundo-2", "clave-saco-cafe", "quien-carga"), "Vista M2 Uso B");
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-3"), ObtenerPaletaUso(gestor, "mundo-3", "postal-vendedora", "taller-telon"), "Vista M3 Uso B");

            CuadroDelJugadorEnVenta cuadroVentaB = Object.FindAnyObjectByType<CuadroDelJugadorEnVenta>();
            Assert.That(cuadroVentaB, Is.Not.Null);
            Assert.That(cuadroVentaB.MuestraCuadroDelJugador, Is.True);

            yield return CompletarUmbralBancoMando(figura, cam, mando, gestor);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarClaveNombreCiudadMando(figura, cam, mando, gestor, "quien-canta-plaza", "plaza-canto");
            Assert.That(gestor.BuscarSignoEnEscena("nombre-ciudad").PaletaElegida, Is.EqualTo("plaza"));
            vista.ActualizarManchas(gestor);
            yield return null;
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-4"), ObtenerPaletaUso(gestor, "mundo-4", "nombre-ciudad", "quien-canta-plaza"), "Vista M4 Uso B");

            Color pigmentoM4B = ObtenerPigmentoUso(gestor, "mundo-4", "nombre-ciudad", "quien-canta-plaza");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 4, "mundo-4", pigmentoM4B);

            yield return CruzarSalidaConMando(figura, cam, mando, gestor, new Vector3(36.5f, 10.55f, 146.5f), Vector3.right, "mundo-5");
            VerificarEscenasActivas(cargadas: new[] { "Base", "BarrioViejo" }, descargadas: new[] { "CiudadAlta" });

            yield return CerrarYContinuarPartida();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            ctrl = gestor.Controlador;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("mundo-5"));
            VerificarProgresoYFigura(gestor, 4, "mundo-4", pigmentoM4B);

            // 5. Mundo 5 con mando eligiendo Uso B («fiesta-calle»): la postal del Pasaje refleja Uso B.
            PuntoDeElemento pPostalM3 = gestor.BuscarSignoEnEscena("relectura-postal").BuscarPunto("postal-del-pasaje");
            Assert.That(pPostalM3.OrigenRehecho, Is.True);
            Assert.That(pPostalM3.IndiceUsoOrigenAplicado, Is.EqualTo(1), "La postal en Barrio Viejo debe reflejar el Uso B del Pasaje.");
            VerificarPaletaCercana(pPostalM3.PaletaOrigenAplicada, ObtenerPaletaUso(gestor, "mundo-3", "postal-vendedora", "taller-telon"), "postal-del-pasaje Uso B");

            yield return CompletarUmbralFachadaMando(figura, cam, mando, gestor);
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return CompletarClaveCasaPostalMando(figura, cam, mando, gestor, "plaza-canto", Vector3.right);
            Assert.That(gestor.BuscarSignoEnEscena("casa-postal").PaletaElegida, Is.EqualTo("fiesta"));

            Color pigmentoM5B = ObtenerPigmentoUso(gestor, "mundo-5", "casa-postal", "fiesta-calle");
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            VerificarProgresoYFigura(gestor, 5, "mundo-5", pigmentoM5B);

            yield return CruzarSalidaConMando(figura, cam, mando, gestor, new Vector3(-4.0f, 0.05f, 144.6f), Vector3.forward, "regreso");
            VerificarEscenasActivas(cargadas: new[] { "Base", "Regreso" }, descargadas: new[] { "BarrioViejo" });

            yield return CerrarYContinuarPartida();
            gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            cam = gestor.Camara;
            figura = gestor.Movimiento;
            menu = gestor.Menu;
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("regreso"));
            Assert.That(gestor.Figura.Definicion, Is.EqualTo(1f).Within(0.001f));
            Assert.That(gestor.Figura.CantidadManchas, Is.EqualTo(5));

            // 6. Regreso con los cinco signos en Uso B.
            ControladorDeRegreso regreso = gestor.RegresoActivo;
            Assert.That(regreso.CantidadTramosConColor, Is.EqualTo(5));
            VerificarTramosDeRegreso(regreso, gestor, usoB: true,
                new[] { "pez-salto", "lona-muelle", "telon", "plaza-canto", "plaza-canto" });

            // 7. Imagen final con mando, créditos y retorno al título con botón Este del mando.
            ActoFinalMuelle actoFinal = regreso.ActoFinal;
            MoverFiguraA(figura, actoFinal.Encuadrable.CentroActivacionMundo);
            yield return null;
            yield return null;
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
            cam.Actualizar(0f, inmediato: true);
            yield return null;
            Assert.That(actoFinal.Estado, Is.EqualTo(EstadoActoFinal.Encuadrado));

            // Con AlternarTrazado activo, pulsar Sur en el ancla inicia el trazo y pasa el foco al agua; pulsar Sur de nuevo lo suelta.
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;
            entrada.PressAndRelease(mando.buttonSouth);
            yield return null;

            Assert.That(actoFinal.LineaAtadaYMuelleAbierto, Is.True);
            Assert.That(actoFinal.OtraFiguraVisible, Is.True);
            VerificarHiloLimpioSinCruzarTorso(gestor.Figura);

            yield return AvanzarFinalHastaCreditos(actoFinal, menu);
            VerificarAutorEnCreditos(menu);

            entrada.PressAndRelease(mando.buttonEast);
            for (int i = 0; i < 160 && menu.PantallaActual != PantallaMenu.Titulo; i++)
                yield return null;

            Assert.That(menu.PantallaActual, Is.EqualTo(PantallaMenu.Titulo));
            VerificarEscenasActivas(cargadas: new[] { "Base", "Muelle", "Mercado" }, descargadas: new[] { "Regreso" });
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SinAtascosConCualquierOrdenDeSignosEnLosCincoMundos()
        {
            Keyboard teclado = InputSystem.AddDevice<Keyboard>();

            yield return CargarJuegoConProgreso();
            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;

            // Mundo 1 en orden inverso (toldos y hielo primero, seco al final, y relectura de seco al otro uso).
            string[][] ordenInversoM1 =
            {
                new[] { "toldos", "lona-de-sombra", "quien-tiende-toldo", "franjas" },
                new[] { "hielo", "hielo-en-bloque", "quien-vende-hielo", "bloque" },
                new[] { "frito", "pescado-frito", "quien-frie", "sarten" },
                new[] { "vivo", "pescado-vivo", "quien-lo-trae-vivo", "cola" },
                new[] { "seco", "pescado-seco", "quien-pesca", "pez-salto" },
            };
            foreach (string[] p in ordenInversoM1)
                yield return ResolverSignoRapido(figura, cam, teclado, gestor, p[0], () =>
                {
                    Assert.That(ctrl.TrazarPorId(p[0], p[1]), Is.True);
                    Assert.That(ctrl.TrazarPorId(p[1], p[2]), Is.True);
                    Assert.That(ctrl.ProponerFormaPorId(p[3]), Is.True);
                });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False, "En Mundo 1 la salida exige también el umbral.");
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "umbral-cestas", () =>
            {
                Assert.That(ctrl.TrazarPorId("umbral-cestas", "gaviotas-del-mar"), Is.True);
                Assert.That(ctrl.TrazarPorId("gaviotas-del-mar", "quien-recoge-cestas"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("gaviota"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(0f, 0.05f, 41.0f), Vector3.forward, "mundo-2");

            // Mundo 2: signo clave primero sin tocar el umbral (salida sigue cerrada), luego relectura y umbral.
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "clave-saco-cafe", () =>
            {
                Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "huella-mano"), Is.True);
                Assert.That(ctrl.TrazarPorId("huella-mano", "huella-polvo-1"), Is.True);
                Assert.That(ctrl.TrazarPorId("huella-polvo-1", "huella-polvo-2"), Is.True);
                Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "quien-carga"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("lona-muelle"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False, "En Mundo 2 la salida exige también el umbral.");
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "relectura-hielo", () =>
            {
                Assert.That(ctrl.TrazarPorId("relectura-hielo", "huella-frio-1"), Is.True);
                Assert.That(ctrl.TrazarPorId("huella-frio-1", "huella-frio-2"), Is.True);
                Assert.That(ctrl.TrazarPorId("huella-frio-2", "huella-frio-3"), Is.True);
                Assert.That(ctrl.TrazarPorId("relectura-hielo", "quien-cuida-frigorifico"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("hielo-frigorifico"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False);
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "umbral-huellas", () =>
            {
                Assert.That(ctrl.TrazarPorId("umbral-huellas", "huella-pintura-1"), Is.True);
                Assert.That(ctrl.TrazarPorId("huella-pintura-1", "huella-pintura-2"), Is.True);
                Assert.That(ctrl.TrazarPorId("umbral-huellas", "quien-repinta"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("trazo-fresco"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(69.2f, 0.05f, 68.5f), Vector3.right, "mundo-3");

            // Mundo 3: relectura y clave antes del umbral (salida sigue cerrada), luego umbral para abrirla.
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "relectura-toldo", () =>
            {
                Assert.That(ctrl.TrazarPorId("relectura-toldo", "parte-costura-lona"), Is.True);
                Assert.That(ctrl.TrazarPorId("relectura-toldo", "parte-brazo-hierro"), Is.True);
                Assert.That(ctrl.TrazarPorId("relectura-toldo", "quien-cose-toldo"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("franjas"), Is.True);
            });
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "postal-vendedora", () =>
            {
                Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-telon"), Is.True);
                Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-carga"), Is.True);
                Assert.That(ctrl.TrazarPorId("postal-vendedora", "la-vendedora"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False, "En Mundo 3 la salida exige también el umbral.");
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "umbral-escaparate", () =>
            {
                Assert.That(ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-trastienda"), Is.True);
                Assert.That(ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-bastidor"), Is.True);
                Assert.That(ctrl.TrazarPorId("umbral-escaparate", "quien-limpia-cristal"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(0f, 0.05f, 129.0f), Vector3.forward, "mundo-4");

            // Mundo 4: clave directa antes del umbral (salida cerrada), luego umbral para abrirla.
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "nombre-ciudad", () =>
            {
                Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-port-semblant"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-port-semblant", "respaldo-port-semblant"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-la-otra-orilla"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-la-otra-orilla", "respaldo-la-otra-orilla"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-ciudad", "quien-cuida-biblioteca"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False, "En Mundo 4 la salida exige también el umbral.");
            yield return ResolverSignoRapido(figura, cam, teclado, gestor, "umbral-banco", () =>
            {
                Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-placa-oficial"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-placa-oficial", "respaldo-placa-banco"), Is.True);
                Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-banco-vecinos"), Is.True);
                Assert.That(ctrl.TrazarPorId("nombre-banco-vecinos", "respaldo-nombre-banco"), Is.True);
                Assert.That(ctrl.TrazarPorId("umbral-banco", "quien-usa-banco"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(36.5f, 10.55f, 146.5f), Vector3.right, "mundo-5");

            // Mundo 5: clave primero (salida sigue cerrada), luego umbral para abrirla.
            yield return ResolverSignoDudarRapido(figura, cam, teclado, gestor, "casa-postal", Vector3.right, () =>
            {
                Assert.That(ctrl.TrazarPorId("casa-postal", "casa-habitada"), Is.True);
                Assert.That(ctrl.DejarExtremoAbiertoPorId("casa-habitada"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("plaza-canto"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.False, "En Mundo 5 la salida exige también el umbral.");
            yield return ResolverSignoDudarRapido(figura, cam, teclado, gestor, "umbral-fachada", Vector3.right, () =>
            {
                Assert.That(ctrl.TrazarPorId("umbral-fachada", "postal-copia-1"), Is.True);
                Assert.That(ctrl.TrazarPorId("postal-copia-1", "postal-copia-2"), Is.True);
                Assert.That(ctrl.DejarExtremoAbiertoPorId("muro-de-fachada"), Is.True);
                Assert.That(ctrl.ProponerFormaPorId("hilo-abierto"), Is.True);
            });
            Assert.That(gestor.SalidaActiva.EstaAbierta, Is.True);
            Assert.That(figura.Bloqueado, Is.False);
            yield return CruzarSalidaConTeclado(figura, cam, teclado, gestor, new Vector3(-4.0f, 0.05f, 144.6f), Vector3.forward, "regreso");
            Assert.That(gestor.MundoActivo.idMundo, Is.EqualTo("regreso"));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator NingunaPosicionAlcanzableAPieEncierraODejaCaerEnMundosYRegreso()
        {
            yield return CargarJuegoConProgreso();
            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;

            // Mundo 1 (Muelle y Mercado): embarcadero, flancos exteriores al mercado y pasillo interior.
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 1 muelle",
                new Vector3(0f, 0.05f, -54f),
                new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward },
                Vector3.forward, -0.25f);
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 1 flanco oeste entrada",
                new Vector3(-14.0f, 0.05f, 8.0f),
                new[] { Vector3.forward, Vector3.left, new Vector3(-1f, 0f, 1f).normalized },
                Vector3.right, -0.25f);
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 1 flanco este entrada",
                new Vector3(14.0f, 0.05f, 8.0f),
                new[] { Vector3.forward, Vector3.right, new Vector3(1f, 0f, 1f).normalized },
                Vector3.left, -0.25f);

            // Mundo 2 (Almacenes): borde sur junto al arco de regreso y extremo este de la terraza de salida.
            yield return gestor.IrAMundo("mundo-2");
            yield return null;
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 2 llegada sur",
                new Vector3(-6.0f, 0.05f, 11.8f),
                new[] { Vector3.back, Vector3.left, new Vector3(-1f, 0f, -1f).normalized },
                Vector3.forward, -0.25f);
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 2 terraza este",
                new Vector3(84.5f, 0.05f, 60.2f),
                new[] { Vector3.right, Vector3.back, new Vector3(1f, 0f, -1f).normalized },
                Vector3.left, -0.25f);

            // Mundo 3 (El Pasaje): entrada, rotonda central y extremo norte hacia Ciudad Alta.
            yield return gestor.IrAMundo("mundo-3");
            yield return null;
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 3 rotonda",
                new Vector3(0f, 0.05f, 95f),
                new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back },
                Vector3.forward, -0.25f);

            // Mundo 4 (Ciudad Alta): escalinata de llegada, terraza de la grúa, plaza alta y balcón.
            yield return gestor.IrAMundo("mundo-4");
            yield return null;
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 4 terraza alta",
                new Vector3(24.0f, 10.55f, 149.0f),
                new[] { Vector3.forward, Vector3.left, Vector3.right, Vector3.back },
                Vector3.right, 9.8f);

            // Mundo 5 (Barrio Viejo): mirador alto, flanco sur tras la rampa, interior de la Casa Postal y mirador del mar.
            yield return gestor.IrAMundo("mundo-5");
            yield return null;
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 5 flanco sur",
                new Vector3(-12.0f, 0.05f, 4.0f),
                new[] { Vector3.back, Vector3.left, new Vector3(-1f, 0f, -1f).normalized },
                Vector3.forward, -0.25f);
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Mundo 5 Casa Postal interior",
                new Vector3(8.0f, 0.05f, 127.6f),
                new[] { Vector3.forward, Vector3.left, Vector3.right },
                Vector3.back, -0.25f);

            // Regreso: espigón completo desde la entrada hasta el extremo del mar.
            yield return gestor.IrAMundo("regreso");
            yield return null;
            yield return ComprobarTramoSinCaidaNiEncierro(figura, cam, "Regreso muelle",
                new Vector3(0f, 0.05f, 12f),
                new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back },
                Vector3.back, -0.25f);
        }

        /// <summary>Quien se balancea conserva su tono: la grisalla lo saca de la posición y saltaría en cada fotograma.</summary>
        [UnityTest]
        public IEnumerator QuienSeMueveConservaElTonoDePartida()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Shader grisalla = Shader.Find("PortSemblant/Grisalla");
            Assert.That(grisalla, Is.Not.Null);
            var material = new Material(grisalla);
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            go.transform.position = new Vector3(3f, 1f, 2f);
            go.AddComponent<HabitanteEnEscena>();
            yield return null;
            Assert.That(OrigenEstable.EstaFijado(renderer), Is.True);

            var bloque = new MaterialPropertyBlock();
            go.transform.position += Vector3.up * 0.03f;
            OrigenEstable.Fijar(go);
            renderer.GetPropertyBlock(bloque);
            Vector4 origen = bloque.GetVector("_OrigenFijo");
            Assert.That(Vector4.Distance(origen, new Vector4(3f, 1f, 2f, 1f)), Is.LessThan(0.001f),
                "Fijar de nuevo no debe cambiar el tono de quien ya se movió.");
            Object.Destroy(go);
            Object.Destroy(material);
        }

        [UnityTest, Timeout(360000)]
        public IEnumerator RecorridoAPieDeLosCincoMundosYElRegreso()
        {
            yield return CargarJuegoConProgreso();
            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            CamaraCompuesta cam = gestor.Camara;
            MovimientoFigura figura = gestor.Movimiento;
            ControladorDeGramatica ctrl = gestor.Controlador;

            // Desactiva Update de MovimientoFigura para conducir cada paso solo con Avanzar sin doble gravedad.
            figura.enabled = false;
            try
            {
                // ---- MUNDO 1: Muelle y Mercado (desde el embarcadero inicial sin recolocar nunca) ----
                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "umbral-cestas", "Mundo 1",
                    new[] { new Vector3(0f, 0.05f, 0f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("umbral-cestas", "gaviotas-del-mar"), Is.True);
                        Assert.That(ctrl.TrazarPorId("gaviotas-del-mar", "quien-recoge-cestas"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("gaviota"), Is.True);
                    });

                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "seco", "Mundo 1",
                    new[] { new Vector3(0f, 0.05f, 10f), new Vector3(0f, 0.05f, 19f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("seco", "pescado-seco"), Is.True);
                        Assert.That(ctrl.TrazarPorId("pescado-seco", "quien-seca"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("pescado-tendido"), Is.True);
                    });
                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "vivo", "Mundo 1",
                    new[] { new Vector3(0f, 0.05f, 19f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("vivo", "pescado-vivo"), Is.True);
                        Assert.That(ctrl.TrazarPorId("pescado-vivo", "quien-lo-trae-vivo"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("cola"), Is.True);
                    });
                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "hielo", "Mundo 1",
                    new[] { new Vector3(0f, 0.05f, 19f), new Vector3(0f, 0.05f, 29f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("hielo", "hielo-en-bloque"), Is.True);
                        Assert.That(ctrl.TrazarPorId("hielo-en-bloque", "quien-vende-hielo"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("bloque"), Is.True);
                    });
                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "frito", "Mundo 1",
                    new[] { new Vector3(0f, 0.05f, 29f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("frito", "pescado-frito"), Is.True);
                        Assert.That(ctrl.TrazarPorId("pescado-frito", "quien-frie"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("sarten"), Is.True);
                    });
                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "toldos", "Mundo 1",
                    new[] { new Vector3(0f, 0.05f, 29f), new Vector3(0f, 0.05f, 42.5f) });
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYCruzarSalida(figura, cam, gestor, "Mundo 1",
                    new[] { new Vector3(0f, 0.05f, 42.5f), new Vector3(0f, 0.05f, 48.0f) }, "mundo-2");

                // ---- MUNDO 2: Almacenes del Muelle (desde la llegada real) ----
                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "umbral-huellas", "Mundo 2",
                    new[] { new Vector3(0f, 0.05f, 28f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("umbral-huellas", "huella-pintura-1"), Is.True);
                        Assert.That(ctrl.TrazarPorId("huella-pintura-1", "huella-pintura-2"), Is.True);
                        Assert.That(ctrl.TrazarPorId("umbral-huellas", "quien-repinta"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("trazo-fresco"), Is.True);
                    });

                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "desarrollo-cajas", "Mundo 2",
                    Array.Empty<Vector3>());
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "relectura-hielo", "Mundo 2",
                    new[] { new Vector3(44f, 0.05f, 27.8f), new Vector3(44f, 0.05f, 58.6f) });
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "clave-saco-cafe", "Mundo 2",
                    new[] { new Vector3(36.6f, 0.05f, 58.6f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "huella-mano"), Is.True);
                        Assert.That(ctrl.TrazarPorId("huella-mano", "huella-polvo-1"), Is.True);
                        Assert.That(ctrl.TrazarPorId("huella-polvo-1", "huella-polvo-2"), Is.True);
                        Assert.That(ctrl.TrazarPorId("clave-saco-cafe", "quien-cultiva"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("saco-mano"), Is.True);
                    });

                yield return CaminarAPieYCruzarSalida(figura, cam, gestor, "Mundo 2",
                    new[]
                    {
                        new Vector3(36.6f, 0.05f, 65.8f),
                        new Vector3(63.5f, 0.05f, 65.8f),
                        new Vector3(63.5f, 0.05f, 68.5f),
                        new Vector3(74.5f, 0.05f, 68.5f),
                    }, "mundo-3");

                // ---- MUNDO 3: El Pasaje (desde la llegada real) ----
                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "umbral-escaparate", "Mundo 3",
                    Array.Empty<Vector3>(),
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-trastienda"), Is.True);
                        Assert.That(ctrl.TrazarPorId("umbral-escaparate", "parte-reflejo-bastidor"), Is.True);
                        Assert.That(ctrl.TrazarPorId("umbral-escaparate", "quien-limpia-cristal"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
                    });

                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "taza-exotique", "Mundo 3",
                    Array.Empty<Vector3>());
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "postal-vendedora", "Mundo 3",
                    Array.Empty<Vector3>(),
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-fotografo"), Is.True);
                        Assert.That(ctrl.TrazarPorId("postal-vendedora", "parte-carga"), Is.True);
                        Assert.That(ctrl.TrazarPorId("postal-vendedora", "la-vendedora"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("marco-ampliado"), Is.True);
                    });

                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "relectura-toldo", "Mundo 3",
                    Array.Empty<Vector3>());
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYCruzarSalida(figura, cam, gestor, "Mundo 3",
                    new[] { new Vector3(0f, 0.05f, 130f), new Vector3(0f, 0.05f, 136.5f) }, "mundo-4");

                // ---- MUNDO 4: Ciudad Alta (subiendo todas las escalinatas a pie) ----
                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "umbral-banco", "Mundo 4",
                    new[] { new Vector3(0f, 0.05f, 29.5f), new Vector3(0f, 1.55f, 35.5f), new Vector3(0f, 1.55f, 38.7f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-placa-oficial"), Is.True);
                        Assert.That(ctrl.TrazarPorId("nombre-placa-oficial", "respaldo-placa-banco"), Is.True);
                        Assert.That(ctrl.TrazarPorId("umbral-banco", "nombre-banco-vecinos"), Is.True);
                        Assert.That(ctrl.TrazarPorId("nombre-banco-vecinos", "respaldo-nombre-banco"), Is.True);
                        Assert.That(ctrl.TrazarPorId("umbral-banco", "quien-usa-banco"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
                    });

                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "desarrollo-grua", "Mundo 4",
                    new[] { new Vector3(-4f, 1.55f, 48f), new Vector3(-4f, 1.55f, 51.5f), new Vector3(-4f, 4.55f, 66f) });
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYResolverSigno(figura, cam, gestor, "nombre-ciudad", "Mundo 4",
                    new[] { new Vector3(2f, 4.55f, 82f), new Vector3(2f, 4.55f, 83.5f), new Vector3(2f, 7.55f, 98f) },
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-port-semblant"), Is.True);
                        Assert.That(ctrl.TrazarPorId("nombre-port-semblant", "respaldo-port-semblant"), Is.True);
                        Assert.That(ctrl.TrazarPorId("nombre-ciudad", "nombre-la-otra-orilla"), Is.True);
                        Assert.That(ctrl.TrazarPorId("nombre-la-otra-orilla", "respaldo-la-otra-orilla"), Is.True);
                        Assert.That(ctrl.TrazarPorId("nombre-ciudad", "quien-cuida-biblioteca"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("dos-nombres"), Is.True);
                    });

                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "relectura-sello-caja", "Mundo 4",
                    new[] { new Vector3(10f, 7.55f, 103.7f) });
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYCruzarSalida(figura, cam, gestor, "Mundo 4",
                    new[]
                    {
                        new Vector3(21.7f, 7.55f, 118f),
                        new Vector3(10f, 7.55f, 121.5f),
                        new Vector3(10f, 7.55f, 123.5f),
                        new Vector3(10f, 10.55f, 138f),
                        new Vector3(10f, 10.55f, 146.5f),
                        new Vector3(43.5f, 10.55f, 146.5f),
                    }, "mundo-5");

                // ---- MUNDO 5: Barrio Viejo (bajando el mirador y recorriendo todas las plazas a pie) ----
                yield return CaminarAPieYResolverSignoDudar(figura, cam, gestor, "umbral-fachada", "Mundo 5",
                    new[] { new Vector3(0f, 0.05f, 28f), new Vector3(0f, 0.05f, 41f) },
                    new Vector3(-5.0f, 0.05f, 48.0f),
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("umbral-fachada", "postal-copia-1"), Is.True);
                        Assert.That(ctrl.TrazarPorId("postal-copia-1", "postal-copia-2"), Is.True);
                        Assert.That(ctrl.DejarExtremoAbiertoPorId("muro-de-fachada"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("hilo-abierto"), Is.True);
                    });

                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "desarrollo-carnaval", "Mundo 5",
                    new[] { new Vector3(-3f, 0.05f, 57f), new Vector3(3.5f, 0.05f, 64f) });
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYEncuadrarSigno(figura, cam, gestor, "relectura-postal", "Mundo 5",
                    new[]
                    {
                        new Vector3(5.0f, 0.05f, 73.5f),
                        new Vector3(4.5f, 0.05f, 78.5f),
                        new Vector3(-1.5f, 0.05f, 88.2f),
                        new Vector3(-5.5f, 0.05f, 92.5f),
                    });
                cam.SalirDeSigno(inmediato: true);

                yield return CaminarAPieYResolverSignoDudar(figura, cam, gestor, "casa-postal", "Mundo 5",
                    new[]
                    {
                        new Vector3(-3.5f, 0.05f, 95.25f),
                        new Vector3(0.5f, 0.05f, 108f),
                        new Vector3(3.75f, 0.05f, 115f),
                    },
                    new Vector3(-0.2f, 0.05f, 120.55f),
                    () =>
                    {
                        Assert.That(ctrl.TrazarPorId("casa-postal", "casa-habitada"), Is.True);
                        Assert.That(ctrl.DejarExtremoAbiertoPorId("casa-habitada"), Is.True);
                        Assert.That(ctrl.ProponerFormaPorId("casa-abierta"), Is.True);
                    });

                yield return CaminarAPieYCruzarSalida(figura, cam, gestor, "Mundo 5",
                    new[] { new Vector3(-4f, 0.05f, 134f), new Vector3(-4f, 0.05f, 150.5f) }, "regreso");

                // ---- REGRESO AL MUELLE: recorrido a pie hasta encuadrar la línea final ----
                ControladorDeRegreso regreso = gestor.RegresoActivo;
                Assert.That(regreso, Is.Not.Null);
                Assert.That(regreso.CantidadTramosConColor, Is.EqualTo(5));
                ActoFinalMuelle actoFinal = regreso.ActoFinal;
                Assert.That(actoFinal, Is.Not.Null);

                yield return CaminarAPiePorRuta(figura, cam, "Regreso",
                    new[] { new Vector3(0f, 0.05f, -50f), actoFinal.Encuadrable.CentroActivacionMundo });
                cam.Actualizar(0f, inmediato: true);
                yield return null;
                Assert.That(cam.IntentarEncuadrarSigno(null, inmediato: true), Is.True,
                    "Al llegar a pie al extremo del muelle debe encuadrarse la imagen final.");
                Assert.That(cam.SignoActual, Is.EqualTo(actoFinal.Encuadrable));
                Assert.That(actoFinal.Estado, Is.EqualTo(EstadoActoFinal.Encuadrado));
            }
            finally
            {
                if (figura) figura.enabled = true;
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ElementosEntreMundosLeenEstadoRealConYSinRehacer()
        {
            yield return CargarJuegoConProgreso();
            GestorDeMundo gestor = Object.FindAnyObjectByType<GestorDeMundo>();

            // 1. Almacenes: hielo-del-mercado grisalla sin rehacer, y con paleta real del Mercado al rehacerlo.
            yield return gestor.IrAMundo("mundo-2");
            yield return null;
            PuntoDeElemento pHielo = gestor.BuscarSignoEnEscena("relectura-hielo").BuscarPunto("hielo-del-mercado");
            Assert.That(pHielo.OrigenRehecho, Is.False);

            RegistrarSignoDePrueba(gestor, "mundo-1", "hielo", "bloque", "hielo-en-bloque", "quien-vende-hielo", "hielo");
            gestor.ResolverElementosDeOtrosMundos();
            Assert.That(pHielo.OrigenRehecho, Is.True);
            Assert.That(pHielo.TecnicaOrigenAplicada, Is.EqualTo(TecnicaDeColor.Acuarela));
            VerificarPaletaCercana(pHielo.PaletaOrigenAplicada, ObtenerPaletaUso(gestor, "mundo-1", "hielo", "quien-vende-hielo"), "hielo-del-mercado");

            // 2. Pasaje: saco-cafe-almacenes distingue Uso A frente a Uso B; relectura-toldo responde a mundo-1/toldos.
            yield return gestor.IrAMundo("mundo-3");
            yield return null;
            PuntoDeElemento pSaco = gestor.BuscarSignoEnEscena("taza-exotique").BuscarPunto("saco-cafe-almacenes");
            PuntoDeElemento pToldo = gestor.BuscarSignoEnEscena("relectura-toldo").BuscarPunto("relectura-toldo");
            Assert.That(pSaco.OrigenRehecho, Is.False);
            Assert.That(pToldo.OrigenRehecho, Is.False);

            RegistrarSignoDePrueba(gestor, "mundo-2", "clave-saco-cafe", "saco-mano", "bascula-cafe", "quien-cultiva", "cultiva");
            RegistrarSignoDePrueba(gestor, "mundo-1", "toldos", "franjas", "lona-de-sombra", "quien-tiende-toldo", "toldos");
            gestor.ResolverElementosDeOtrosMundos();
            Assert.That(pSaco.OrigenRehecho, Is.True);
            Assert.That(pSaco.IndiceUsoOrigenAplicado, Is.EqualTo(0));
            Color colorSacoA = pSaco.PaletaOrigenAplicada[0];
            Assert.That(pToldo.OrigenRehecho, Is.True);

            RegistrarSignoDePrueba(gestor, "mundo-2", "clave-saco-cafe", "lona-muelle", "bascula-cafe", "quien-carga", "carga");
            gestor.ResolverElementosDeOtrosMundos();
            Assert.That(pSaco.IndiceUsoOrigenAplicado, Is.EqualTo(1));
            Assert.That(Vector4.Distance(colorSacoA, pSaco.PaletaOrigenAplicada[0]), Is.GreaterThan(0.15f),
                "El saco en Pasaje debe cambiar de paleta cuando en Almacenes se eligió el otro uso.");

            // 3. Ciudad Alta: caja-sellada-puerto y manchas de VistaCiudadTendida reflejan cada elección real.
            yield return gestor.IrAMundo("mundo-4");
            yield return null;
            PuntoDeElemento pCaja = gestor.BuscarSignoEnEscena("relectura-sello-caja").BuscarPunto("caja-sellada-puerto");
            Assert.That(pCaja.OrigenRehecho, Is.False);

            RegistrarSignoDePrueba(gestor, "mundo-2", "desarrollo-cajas", "carga-mar-sal", "carga-local-cajas", "quien-estiba-cajas", "estiba");
            gestor.ResolverElementosDeOtrosMundos();
            Assert.That(pCaja.OrigenRehecho, Is.True);
            Assert.That(pCaja.TecnicaOrigenAplicada, Is.EqualTo(TecnicaDeColor.AcuarelaConTintaCorrida));

            VistaCiudadTendida vista = Object.FindAnyObjectByType<VistaCiudadTendida>();
            vista.ActualizarManchas(gestor);
            yield return null;
            Assert.That(vista.EstaDistritoConColor("mundo-2"), Is.True);
            VerificarPaletaCercana(vista.PaletaActivaDeDistrito("mundo-2"), ObtenerPaletaUso(gestor, "mundo-2", "clave-saco-cafe", "quien-carga"), "Vista M2 Uso B");

            // 4. Barrio Viejo: postal-del-pasaje grisalla y luego Uso A frente a Uso B.
            yield return gestor.IrAMundo("mundo-5");
            yield return null;
            PuntoDeElemento pPostal = gestor.BuscarSignoEnEscena("relectura-postal").BuscarPunto("postal-del-pasaje");
            Assert.That(pPostal.OrigenRehecho, Is.False);

            RegistrarSignoDePrueba(gestor, "mundo-3", "postal-vendedora", "marco-ampliado", null, "la-vendedora", "vendedora");
            gestor.ResolverElementosDeOtrosMundos();
            Assert.That(pPostal.OrigenRehecho, Is.True);
            Assert.That(pPostal.IndiceUsoOrigenAplicado, Is.EqualTo(0));
            Color colorPostalA = pPostal.PaletaOrigenAplicada[0];

            RegistrarSignoDePrueba(gestor, "mundo-3", "postal-vendedora", "telon", null, "taller-telon", "taller");
            gestor.ResolverElementosDeOtrosMundos();
            Assert.That(pPostal.IndiceUsoOrigenAplicado, Is.EqualTo(1));
            Assert.That(Vector4.Distance(colorPostalA, pPostal.PaletaOrigenAplicada[0]), Is.GreaterThan(0.15f),
                "La postal en Barrio Viejo debe cambiar de paleta cuando en El Pasaje se eligió el otro uso.");
        }
    }
}
