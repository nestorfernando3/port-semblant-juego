using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Edicion;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasMusica
    {
        GameObject go;

        [SetUp]
        public void Limpiar() => MezcladorDeVolumen.Restablecer();

        [TearDown]
        public void Recoger()
        {
            MezcladorDeVolumen.Restablecer();
            if (go) Object.DestroyImmediate(go);
        }

        [Test]
        public void BaseTieneMusicaEnCadaLugarYDosPiezasEnMercadoYBarrioViejo()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity", OpenSceneMode.Single);
            try
            {
                MusicaDeLaCiudad[] halladas = Object.FindObjectsByType<MusicaDeLaCiudad>(FindObjectsSortMode.None);
                Assert.That(halladas.Length, Is.EqualTo(1));

                var clips = new HashSet<AudioClip>();
                foreach ((int lugar, string nombre, float _) in ConstruirMusica.Piezas)
                {
                    AudioClip clip = halladas[0].ClipDe(lugar);
                    Assert.That(clip, Is.Not.Null, $"El lugar {lugar} no tiene música.");
                    Assert.That(clip.length, Is.GreaterThan(60f), $"{clip.name} es demasiado corta y cansaría.");
                    Assert.That(clip.channels, Is.EqualTo(2), $"{clip.name} debe ser estéreo.");
                    Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming), $"{clip.name} debe leerse por flujo.");
                    Assert.That(clip.name, Is.EqualTo(nombre));
                    clips.Add(clip);
                    halladas[0].PasarTurno(lugar);
                }
                Assert.That(clips.Count, Is.EqualTo(9));
                Assert.That(halladas[0].CantidadPiezas, Is.EqualTo(9));
                foreach (int lugar in new[] { 1, 5 })
                    Assert.That(ConstruirMusica.Piezas.Count(p => p.Lugar == lugar), Is.EqualTo(2));
                Assert.That(halladas[0].ClipDe(1).name, Is.EqualTo("musica_1_mercado"), "Tras las dos, vuelve la primera.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void LaMusicaCruzaDeLugarSeAbreConElColorYCedeAnteElAviso()
        {
            MusicaDeLaCiudad musica = CrearMusica();

            musica.CambiarALugar(1);
            musica.Avanzar(10f, 0f, 0f);
            float velada = musica.VolumenDe(1);
            Assert.That(velada, Is.GreaterThan(0f));
            Assert.That(musica.VolumenDe(2), Is.EqualTo(0f));

            musica.Avanzar(10f, 1f, 0f);
            float abierta = musica.VolumenDe(1);
            Assert.That(abierta, Is.GreaterThan(velada), "La música debe crecer al rehacer los signos.");

            musica.Avanzar(2f, 1f, 1f);
            Assert.That(musica.VolumenDe(1), Is.LessThan(abierta * 0.5f), "La música debe retirarse ante el simulacro.");

            musica.CambiarALugar(2);
            musica.Avanzar(2f, 1f, 0f);
            Assert.That(musica.VolumenDe(1), Is.GreaterThan(0f));
            Assert.That(musica.VolumenDe(2), Is.GreaterThan(0f));
            musica.Avanzar(10f, 1f, 0f);
            Assert.That(musica.VolumenDe(1), Is.EqualTo(0f));
        }

        [Test]
        public void ElCanalDeMusicaSilenciaSoloLaMusica()
        {
            MusicaDeLaCiudad musica = CrearMusica();
            musica.CambiarALugar(1);
            musica.Avanzar(10f, 1f, 0f);
            Assert.That(musica.VolumenDe(1), Is.GreaterThan(0f));

            MezcladorDeVolumen.Aplicar(1f, 1f, 1f, 1f, 0f);
            musica.Avanzar(0f, 1f, 0f);
            Assert.That(musica.VolumenDe(1), Is.EqualTo(0f));
            Assert.That(MezcladorDeVolumen.Ambiente, Is.EqualTo(1f));
        }

        MusicaDeLaCiudad CrearMusica()
        {
            go = new GameObject("Prueba Música");
            var musica = go.AddComponent<MusicaDeLaCiudad>();
            musica.Preparar(ConstruirMusica.Piezas
                .Select(p => new MusicaDeLaCiudad.PiezaDeLugar { lugar = p.Lugar, volumen = p.Volumen })
                .ToArray(), null);
            return musica;
        }
    }
}
