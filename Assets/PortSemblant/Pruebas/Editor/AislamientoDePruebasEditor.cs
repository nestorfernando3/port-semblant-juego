using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Aísla en una carpeta temporal toda lectura, escritura y borrado de progreso, primer cuadro y opciones
/// durante cualquier ejecución de pruebas de editor, antes de que empiece cada prueba.
/// </summary>
[SetUpFixture]
[AislarAlmacenamientoDeEditorPorPrueba]
public sealed class AislamientoDePruebasEditor
{
    internal static string CarpetaSesion { get; private set; }

    [OneTimeSetUp]
    public void ActivarAislamiento()
    {
        CarpetaSesion = AlmacenamientoDelJuego.ActivarCarpetaTemporal("ps-pruebas-editor");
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
            CarpetaSesion = AlmacenamientoDelJuego.ActivarCarpetaTemporal("ps-pruebas-editor");
        return CarpetaSesion;
    }
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class AislarAlmacenamientoDeEditorPorPruebaAttribute : NUnitAttribute, IOuterUnityTestAction
{
    string carpetaPrueba;

    public IEnumerator BeforeTest(ITest test)
    {
        string sesion = AislamientoDePruebasEditor.AsegurarCarpetaSesion();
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

        OpcionesDelJuego.Almacen.RutaPersonalizada = null;
        OpcionesDelJuego.RestablecerTodoEnMemoria(guardar: false);

        if (!string.IsNullOrWhiteSpace(AislamientoDePruebasEditor.CarpetaSesion) &&
            Directory.Exists(AislamientoDePruebasEditor.CarpetaSesion))
        {
            AlmacenamientoDelJuego.FijarCarpetaTemporal(AislamientoDePruebasEditor.CarpetaSesion);
        }

        AlmacenamientoDelJuego.BorrarCarpetaTemporal(anterior);
        yield break;
    }
}

namespace PortSemblant.Pruebas
{
    [TestFixture]
    public sealed class PruebasAislamientoEditor
    {
        [Test]
        public void RutaActivaDurantePruebasDeEditorNoEsLaReal()
        {
            Assert.That(AlmacenamientoDelJuego.EstaAislado, Is.True,
                "Durante las pruebas el almacenamiento debe estar aislado en una carpeta temporal.");
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(AlmacenamientoDelJuego.CarpetaActiva), Is.False,
                "La carpeta activa durante las pruebas no puede coincidir con la carpeta real de quien juega.");

            var progreso = new ProgresoDePartida();
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(progreso.RutaArchivo), Is.False,
                "progreso-port-semblant.json no puede apuntar a la carpeta real durante las pruebas.");
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(progreso.RutaPrimerCuadro), Is.False,
                "primer-cuadro-port-semblant.jpg no puede apuntar a la carpeta real durante las pruebas.");
            Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(OpcionesDelJuego.Almacen.RutaArchivo), Is.False,
                "opciones-port-semblant.json no puede apuntar a la carpeta real durante las pruebas.");
        }

        [Test]
        public void AplicacionNormalUsaCarpetaRealYMedirAislaAntesDeArrancar()
        {
            string carpetaPrevia = AlmacenamientoDelJuego.CarpetaActiva;
            bool aplicarPantallaPrevio = OpcionesDelJuego.AplicarPantallaAlSistema;

            try
            {
                AlmacenamientoDelJuego.Restablecer(borrarTemporal: false);
                OpcionesDelJuego.Almacen.RutaPersonalizada = null;

                Assert.That(AlmacenamientoDelJuego.EstaAislado, Is.False);
                Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(AlmacenamientoDelJuego.CarpetaActiva), Is.True);

                var progreso = new ProgresoDePartida();
                Assert.That(progreso.RutaArchivo,
                    Is.EqualTo(Path.Combine(Application.persistentDataPath, "progreso-port-semblant.json")));
                Assert.That(progreso.RutaPrimerCuadro,
                    Is.EqualTo(Path.Combine(Application.persistentDataPath, "primer-cuadro-port-semblant.jpg")));
                Assert.That(OpcionesDelJuego.Almacen.RutaArchivo,
                    Is.EqualTo(Path.Combine(Application.persistentDataPath, "opciones-port-semblant.json")));

                // Sin -ps-medir la aplicación normal sigue usando la carpeta real.
                Assert.That(MedirAplicacion.ActivarAislamientoSiProcede(new[] { "Port-Semblant" }, out _), Is.False);
                Assert.That(AlmacenamientoDelJuego.EstaAislado, Is.False);

                // Con -ps-medir se aísla antes de cargar escenas ni arrancar GestorDeMundo.
                Assert.That(
                    MedirAplicacion.ActivarAislamientoSiProcede(new[] { "Port-Semblant", "-ps-medir", "/tmp/medidas" }, out string carpeta),
                    Is.True);
                Assert.That(carpeta, Is.EqualTo("/tmp/medidas"));
                Assert.That(AlmacenamientoDelJuego.EstaAislado, Is.True);
                Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(progreso.RutaArchivo), Is.False);
                Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(progreso.RutaPrimerCuadro), Is.False);
                Assert.That(AlmacenamientoDelJuego.EsRutaEnCarpetaReal(OpcionesDelJuego.Almacen.RutaArchivo), Is.False);

                AlmacenamientoDelJuego.Restablecer(borrarTemporal: true);
            }
            finally
            {
                OpcionesDelJuego.AplicarPantallaAlSistema = aplicarPantallaPrevio;
                if (!string.IsNullOrWhiteSpace(carpetaPrevia) && !AlmacenamientoDelJuego.EsRutaEnCarpetaReal(carpetaPrevia))
                    AlmacenamientoDelJuego.FijarCarpetaTemporal(carpetaPrevia);
                OpcionesDelJuego.Almacen.RutaPersonalizada = null;
            }
        }
    }
}
