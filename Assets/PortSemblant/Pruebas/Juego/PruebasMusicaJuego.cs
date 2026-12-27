using System.Collections;
using NUnit.Framework;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasMusicaJuego
    {
        GameObject go;

        [SetUp]
        public void Preparar() => MezcladorDeVolumen.Restablecer();

        [TearDown]
        public void Recoger()
        {
            MezcladorDeVolumen.Restablecer();
            if (go) Object.Destroy(go);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator LasDosPiezasDelLugarSeTurnanAlTerminarYAlVolver()
        {
            // Escena propia: con Base cargada, el gestor decidiría el lugar.
            Scene previa = SceneManager.GetActiveScene();
            Scene vacia = SceneManager.CreateScene("Prueba Música " + System.Guid.NewGuid().ToString("N"));
            SceneManager.SetActiveScene(vacia);
            if (previa.isLoaded) yield return SceneManager.UnloadSceneAsync(previa);

            AudioClip a = AudioClip.Create("a", 48000, 1, 48000, false);
            AudioClip b = AudioClip.Create("b", 48000, 1, 48000, false);
            go = new GameObject("Música de prueba");
            go.AddComponent<AudioListener>();
            go.SetActive(false);
            var musica = go.AddComponent<MusicaDeLaCiudad>();
            musica.Preparar(new[]
            {
                new MusicaDeLaCiudad.PiezaDeLugar { lugar = 1, clip = a, volumen = 0.5f },
                new MusicaDeLaCiudad.PiezaDeLugar { lugar = 1, clip = b, volumen = 0.5f },
                new MusicaDeLaCiudad.PiezaDeLugar { lugar = 2, clip = a, volumen = 0.5f },
            }, null);
            go.SetActive(true);
            musica.CambiarALugar(1);
            Assert.That(musica.ClipDe(1), Is.EqualTo(a));

            yield return EsperarPieza(musica, b);
            Assert.That(musica.ClipDe(1), Is.EqualTo(b), "Al terminar la primera debe entrar la segunda.");
            yield return null;
            Assert.That(musica.VolumenDe(1), Is.GreaterThan(0f), "La segunda debe oírse desde el principio.");

            yield return EsperarPieza(musica, a);
            Assert.That(musica.ClipDe(1), Is.EqualTo(a), "Al terminar la segunda debe volver la primera.");

            musica.CambiarALugar(2);
            musica.Avanzar(10f, 1f, 0f);
            Assert.That(musica.ClipDe(1), Is.EqualTo(b), "Al dejar el lugar, el turno pasa a la otra pieza.");
        }

        static IEnumerator EsperarPieza(MusicaDeLaCiudad musica, AudioClip clip)
        {
            float limite = Time.realtimeSinceStartup + 8f;
            while (musica.ClipDe(1) != clip && Time.realtimeSinceStartup < limite) yield return null;
        }
    }
}
