using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// Aísla en una carpeta temporal toda lectura, escritura y borrado de progreso, primer cuadro y opciones
/// durante cualquier prueba o película en modo de juego, antes de que arranque <see cref="GestorDeMundo"/>.
/// </summary>
[SetUpFixture]
[AislarAlmacenamientoDeJuegoPorPrueba]
public sealed class AislamientoDePruebasJuego
{
    internal static string CarpetaSesion { get; private set; }

    [OneTimeSetUp]
    public void ActivarAislamiento()
    {
        CarpetaSesion = AlmacenamientoDelJuego.ActivarCarpetaTemporal("ps-pruebas-juego");
        OpcionesDelJuego.Almacen.RutaPersonalizada = null;
        OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
    }

    [OneTimeTearDown]
    public void RestaurarAislamiento()
    {
        OpcionesDelJuego.Almacen.RutaPersonalizada = null;
        OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);

        string sesion = CarpetaSesion;
        CarpetaSesion = null;
        AlmacenamientoDelJuego.Restablecer(borrarTemporal: true);
        AlmacenamientoDelJuego.BorrarCarpetaTemporal(sesion);
    }

    internal static string AsegurarCarpetaSesion()
    {
        if (string.IsNullOrWhiteSpace(CarpetaSesion) || !Directory.Exists(CarpetaSesion))
            CarpetaSesion = AlmacenamientoDelJuego.ActivarCarpetaTemporal("ps-pruebas-juego");
        return CarpetaSesion;
    }
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class AislarAlmacenamientoDeJuegoPorPruebaAttribute : NUnitAttribute, IOuterUnityTestAction
{
    string carpetaPrueba;

    public IEnumerator BeforeTest(ITest test)
    {
        string sesion = AislamientoDePruebasJuego.AsegurarCarpetaSesion();
        carpetaPrueba = Path.Combine(sesion, "t-" + Guid.NewGuid().ToString("N"));
        AlmacenamientoDelJuego.FijarCarpetaTemporal(carpetaPrueba);
        OpcionesDelJuego.Almacen.RutaPersonalizada = null;
        OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);
        yield break;
    }

    public IEnumerator AfterTest(ITest test)
    {
        string anterior = carpetaPrueba;
        carpetaPrueba = null;

        CapturadorPrimerCuadro capturador = Object.FindAnyObjectByType<CapturadorPrimerCuadro>();
        if (capturador) capturador.CancelarCaptura();

        OpcionesDelJuego.Almacen.RutaPersonalizada = null;
        OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);

        if (!string.IsNullOrWhiteSpace(AislamientoDePruebasJuego.CarpetaSesion) &&
            Directory.Exists(AislamientoDePruebasJuego.CarpetaSesion))
        {
            AlmacenamientoDelJuego.FijarCarpetaTemporal(AislamientoDePruebasJuego.CarpetaSesion);
        }

        AlmacenamientoDelJuego.BorrarCarpetaTemporal(anterior);
        yield break;
    }
}

namespace PortSemblant.Pruebas
{
    [TestFixture]
    public sealed class PruebasAislamientoJuego
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator RutaActivaDurantePruebasDeJuegoNoEsLaRealAntesYDespuesDeArrancarGestor()
        {
            // Antes de cargar Base ni arrancar GestorDeMundo, la ruta ya está aislada.
            Assert.That(AlmacenamientoDelJuego.EstaAislado, Is.True,
                "El almacenamiento debe estar aislado antes de cargar la escena.");
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(AlmacenamientoDelJuego.CarpetaActiva), Is.False,
                "La carpeta activa no puede ser la carpeta real de quien juega.");

            var progresoInicial = new ProgresoDePartida();
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(progresoInicial.RutaArchivo), Is.False);
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(progresoInicial.RutaPrimerCuadro), Is.False);
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(OpcionesDelJuego.Almacen.RutaArchivo), Is.False);

            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);

            // Sin asignar ninguna RutaPersonalizada a mano, el gestor y las opciones escriben solo en la carpeta temporal.
            Assert.That(string.IsNullOrWhiteSpace(gestor.Progreso.RutaPersonalizada), Is.True);
            Assert.That(string.IsNullOrWhiteSpace(OpcionesDelJuego.Almacen.RutaPersonalizada), Is.True);

            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(gestor.Progreso.RutaArchivo), Is.False,
                "El gestor no puede usar el progreso real durante las pruebas.");
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(gestor.Progreso.RutaPrimerCuadro), Is.False,
                "El gestor no puede usar el primer cuadro real durante las pruebas.");
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(OpcionesDelJuego.Almacen.RutaArchivo), Is.False,
                "OpcionesDelJuego no puede usar el archivo real de opciones durante las pruebas.");

            gestor.GuardarProgreso();
            OpcionesDelJuego.Guardar();
            byte[] imagenMinima = new byte[160];
            imagenMinima[0] = 0xFF;
            imagenMinima[1] = 0xD8;
            imagenMinima[2] = 0xFF;
            Assert.That(gestor.Progreso.GuardarPrimerCuadro(imagenMinima), Is.True);

            Assert.That(File.Exists(gestor.Progreso.RutaArchivo), Is.True);
            Assert.That(File.Exists(gestor.Progreso.RutaPrimerCuadro), Is.True);
            Assert.That(File.Exists(OpcionesDelJuego.Almacen.RutaArchivo), Is.True);
        }
    }
}
