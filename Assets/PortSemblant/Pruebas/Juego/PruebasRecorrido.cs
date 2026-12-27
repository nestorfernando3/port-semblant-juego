using System.Collections;
using NUnit.Framework;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasRecorrido
    {
        [TearDown]
        public void RestaurarTiempo() => Time.captureFramerate = 0;

        [UnityTest, Timeout(60000)]
        public IEnumerator LaFiguraCaminaDelMuelleAlMercado()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            Assert.That(SceneManager.GetSceneByName("Muelle").isLoaded, Is.True);
            Assert.That(SceneManager.GetSceneByName("Mercado").isLoaded, Is.True);

            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            yield return null;
            yield return null;
            figura.enabled = false;

            // Avanza en pasos fijos para que el resultado no dependa de los fotogramas por segundo.
            for (int i = 0; i < 60 * 24 && figura.transform.position.z < 18f; i++)
                figura.Avanzar(Vector2.up, 1f / 60f);

            Assert.That(figura.transform.position.z, Is.GreaterThanOrEqualTo(18f), "No llegó a los puestos.");
            Assert.That(figura.transform.position.y, Is.GreaterThan(-0.2f), "Cayó por debajo del suelo.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ElHiloSigueEnLaManoAlCaminar()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var linea = figura.GetComponentInChildren<LineRenderer>();
            yield return null;
            yield return null;
            figura.enabled = false;
            Time.captureFramerate = 60; // tiempo de juego estable aunque no haya pantalla
            for (int i = 0; i < 120; i++)
            {
                figura.Avanzar(Vector2.up, 1f / 60f);
                yield return null;
            }
            // Una vuelta más: el hilo se actualiza después del movimiento.
            yield return null;
            Vector3 fin = linea.GetPosition(linea.positionCount - 1);
            Assert.That(Vector3.Distance(linea.GetPosition(0), linea.transform.position), Is.LessThan(0.05f), "El hilo se soltó de la mano.");
            Assert.That(Vector3.Distance(fin, linea.transform.position), Is.LessThan(2.6f), "El hilo se estiró sin control.");
            Assert.That(fin.y, Is.GreaterThan(-0.2f), "El hilo atraviesa el suelo.");

            figura.transform.position += Vector3.forward * 20f;
            yield return null;
            yield return null;
            fin = linea.GetPosition(linea.positionCount - 1);
            Assert.That(Vector3.Distance(fin, linea.transform.position), Is.LessThan(2.6f), "El hilo no acompañó el salto.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ElColorSoloDeshaceElLetreroRehecho()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);

            SignoEnEscena clave = gestor.BuscarSignoEnEscena("seco");
            Assert.That(clave, Is.Not.Null, "Falta el signo clave del puesto de quien seca.");
            int impresos = ImpresosVisibles();
            Assert.That(ZonaDeColor.Activas, Is.Zero);

            Time.captureFramerate = 10;
            string[] personas = { "quien-seca", "quien-pesca" };
            for (int i = 0; i < personas.Length; i++)
            {
                ZonaDeColor zona = clave.AplicarRehecho("pescado-tendido", personas[i], i == 0 ? "seco" : "pesca", null, inmediato: false);
                Assert.That(ZonaDeColor.Activas, Is.EqualTo(1));
                for (int f = 0; f <= zona.Total * 10f + 2f; f++) yield return null;
                Assert.That(ImpresosVisibles(), Is.EqualTo(impresos - zona.Impresos.Length), "Quedó un resto impreso o cedió otro letrero.");
            }

            clave.RetirarRehecho();
            Assert.That(ZonaDeColor.Activas, Is.Zero);
            Assert.That(ImpresosVisibles(), Is.EqualTo(impresos), "El letrero no volvió a la grisalla.");
        }

        static int ImpresosVisibles()
        {
            int n = 0;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.enabled && r.sharedMaterial.shader.name == "PortSemblant/Impreso") n++;
            return n;
        }
    }
}
