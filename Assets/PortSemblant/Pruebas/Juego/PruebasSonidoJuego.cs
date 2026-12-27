using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Juego;
using PortSemblant.Sonido;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PortSemblant.Pruebas
{
    public sealed class PruebasSonidoJuego
    {
        const string Carpeta = "Assets/PortSemblant/Sonido/";
        static readonly int[] Familias = { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2 };

        [TearDown]
        public void RestaurarTiempo() => Time.captureFramerate = 0;

        [UnityTest, Timeout(60000)]
        public IEnumerator AlCompletarLaZonaYaNoSuenaElSimulacroYEntraElSonidoVivo()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor.Listo);

            SignoEnEscena clave = gestor.BuscarSignoEnEscena("seco");
            Assert.That(clave, Is.Not.Null, "Falta el signo clave del puesto de quien seca.");
            ZonaDeColor[] zonas = clave.GetComponentsInChildren<ZonaDeColor>(true);
            Assert.That(zonas.Length, Is.EqualTo(2));

            SonidoPuesto puesto = clave.GetComponentInChildren<SonidoPuesto>(true) ?? MontarPuestoEnJuego(clave.transform, zonas);
            yield return null;

            Assert.That(puesto.Simulacro.EstaSonando, Is.True, "El simulacro debe sonar al inicio.");
            float alturaInicial = puesto.Simulacro.AlturaActual;
            Assert.That(alturaInicial, Is.EqualTo(1f).Within(0.0001f));

            Time.captureFramerate = 10;
            (string forma, string persona, string paleta)[] usos =
            {
                ("pescado-tendido", "quien-seca", "seco"),
                ("pez-salto", "quien-pesca", "pesca"),
            };
            for (int opcion = 0; opcion < usos.Length; opcion++)
            {
                ZonaDeColor zona = clave.AplicarRehecho(usos[opcion].forma, usos[opcion].persona, usos[opcion].paleta, null, inmediato: false);
                yield return null;
                puesto.Sincronizar();

                // Recorre los 9 s de mancha y los 5 s de secado (14 s en total).
                for (int f = 0; f <= zona.Total * 10f + 4f; f++) yield return null;

                Assert.That(zona.Completada, Is.True);
                Assert.That(puesto.Simulacro.EstaSonando, Is.False, "El simulacro siguió sonando al completar la zona.");
                Assert.That(puesto.Simulacro.VolumenActual, Is.EqualTo(0f));

                SonidoVivoPuesto vivo = puesto.Enlaces.First(e => e.Zona == zona).Vivo;
                Assert.That(vivo.Presencia, Is.EqualTo(1f).Within(0.001f));
                Assert.That(vivo.Historial.Count, Is.GreaterThanOrEqualTo(4), "El sonido vivo no disparó piezas durante la transición.");
            }

            clave.RetirarRehecho();
            yield return null;
            Assert.That(puesto.Simulacro.EstaSonando, Is.True, "Al volver a grisalla debe retomarse el simulacro.");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator ElSonidoVivoDifiereConSemillasDistintasYNoRepiteSecuenciaEnJuego()
        {
            var raiz = new GameObject("Prueba Vivos Juego");
            try
            {
                AudioClip[] secadorClips = CargarBanco("vivo_secador_", "cuerda", "viento", "madera");
                var vivoA = new GameObject("Vivo A").AddComponent<SonidoVivoPuesto>();
                vivoA.transform.SetParent(raiz.transform);
                vivoA.Preparar(TipoPuestoVivo.Secador, secadorClips, Familias, 303);
                vivoA.Presencia = 1f;

                var vivoB = new GameObject("Vivo B").AddComponent<SonidoVivoPuesto>();
                vivoB.transform.SetParent(raiz.transform);
                vivoB.Preparar(TipoPuestoVivo.Secador, secadorClips, Familias, 707);
                vivoB.Presencia = 1f;

                for (int i = 0; i < 600; i++)
                {
                    vivoA.Avanzar(0.1f);
                    vivoB.Avanzar(0.1f);
                }
                yield return null;

                Assert.That(vivoA.Historial.Count, Is.GreaterThan(35));
                Assert.That(vivoB.Historial.Count, Is.GreaterThan(35));

                int n = Mathf.Min(vivoA.Historial.Count, vivoB.Historial.Count);
                int distintos = 0;
                for (int i = 0; i < n; i++)
                    if (vivoA.Historial[i].Indice != vivoB.Historial[i].Indice) distintos++;
                Assert.That(distintos, Is.GreaterThan(n / 2), "Las dos semillas no produjeron secuencias distintas.");

                VerificarSinTrigramasRepetidos(vivoA.Historial);
                VerificarSinTrigramasRepetidos(vivoB.Historial);
            }
            finally
            {
                Object.Destroy(raiz);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator ElAvisoYPasosRespondenEnEscenaReal()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);

            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var pasos = figura.GetComponent<PasosFigura>() ?? figura.gameObject.AddComponent<PasosFigura>();
            pasos.Preparar(CargarSerie("paso_madera_", 4), CargarSerie("paso_piedra_", 4), 41);

            var aviso = Object.FindAnyObjectByType<AvisoSimulacro>();
            if (!aviso)
            {
                var avisoGo = new GameObject("Aviso Prueba");
                aviso = avisoGo.AddComponent<AvisoSimulacro>();
                aviso.Preparar(CargarCandidatas(), CandidataSimulacro.Altavoz);
            }
            aviso.FijarInmediato(0f);

            yield return null;
            Assert.That(aviso.EstaSonando, Is.False);
            aviso.Valor = 0.8f;
            aviso.Avanzar(1f);
            Assert.That(aviso.EstaSonando, Is.True);
            Assert.That(aviso.VolumenActual, Is.GreaterThan(0.2f));

            // En el embarcadero (Z = -56) detecta madera; en el mercado (Z = 18) detecta piedra.
            Assert.That(pasos.DetectarSuperficie(figura.transform.position), Is.EqualTo(SuperficiePaso.Madera));
            Assert.That(pasos.DetectarSuperficie(new Vector3(0f, 0.05f, 18f)), Is.EqualTo(SuperficiePaso.Piedra));

            figura.enabled = false;
            for (int i = 0; i < 60; i++)
            {
                figura.Avanzar(Vector2.up, 1f / 60f);
                yield return null;
            }
            Assert.That(pasos.PasosDados, Is.GreaterThanOrEqualTo(2), "La figura caminó pero no disparó pasos.");
            Assert.That(pasos.UltimaSuperficie, Is.EqualTo(SuperficiePaso.Madera));
        }

        static SonidoPuesto MontarPuestoEnJuego(Transform puesto, ZonaDeColor[] zonas)
        {
            var nodo = new GameObject("Sonido · Prueba");
            nodo.transform.SetParent(puesto, false);
            nodo.transform.localPosition = new Vector3(0f, 2.55f, 1.75f);

            var sim = nodo.AddComponent<SonidoSimulacro>();
            sim.Preparar(CargarCandidatas(), CandidataSimulacro.Altavoz);

            AudioClip[] secador = CargarBanco("vivo_secador_", "cuerda", "viento", "madera");
            AudioClip[] pescador = CargarBanco("vivo_pescador_", "agua", "red", "casco");

            var enlaces = new SonidoPuesto.EnlaceZona[zonas.Length];
            for (int i = 0; i < zonas.Length; i++)
            {
                bool esPescador = zonas[i].name.ToLowerInvariant().Contains("quien lo pesca");
                var vgo = new GameObject(esPescador ? "Vivo · Pescador" : "Vivo · Secador");
                vgo.transform.SetParent(nodo.transform, false);
                vgo.transform.position = zonas[i].transform.position;
                var vivo = vgo.AddComponent<SonidoVivoPuesto>();
                vivo.Preparar(esPescador ? TipoPuestoVivo.Pescador : TipoPuestoVivo.Secador, esPescador ? pescador : secador, Familias, esPescador ? 202 : 101);
                enlaces[i] = new SonidoPuesto.EnlaceZona { Zona = zonas[i], Vivo = vivo };
            }

            var trazoGo = new GameObject("Trazo");
            trazoGo.transform.SetParent(nodo.transform, false);
            var gestor = nodo.AddComponent<SonidoPuesto>();
            gestor.Preparar(sim, trazoGo.AddComponent<AudioSource>(), Cargar("trazo_ruptura"), Cargar("trazo_tinta_agua"), enlaces);
            return gestor;
        }

        static void VerificarSinTrigramasRepetidos(IReadOnlyList<EventoVivo> lista)
        {
            var vistos = new HashSet<(int, int, int)>();
            for (int i = 1; i < lista.Count; i++)
                Assert.That(lista[i].Indice, Is.Not.EqualTo(lista[i - 1].Indice));
            for (int i = 2; i < lista.Count; i++)
                Assert.That(vistos.Add((lista[i - 2].Indice, lista[i - 1].Indice, lista[i].Indice)), Is.True);
        }

        static AudioClip[] CargarCandidatas() => new[]
        {
            Cargar("simulacro_a_vitrina"),
            Cargar("simulacro_b_altavoz"),
            Cargar("simulacro_c_espejo"),
        };

        static AudioClip[] CargarSerie(string prefijo, int n)
        {
            var arr = new AudioClip[n];
            for (int i = 0; i < n; i++) arr[i] = Cargar($"{prefijo}{i + 1:00}");
            return arr;
        }

        static AudioClip[] CargarBanco(string prefijo, params string[] familias)
        {
            var lista = new List<AudioClip>(familias.Length * 4);
            foreach (string f in familias) lista.AddRange(CargarSerie($"{prefijo}{f}_", 4));
            return lista.ToArray();
        }

        static AudioClip Cargar(string nombre)
        {
#if UNITY_EDITOR
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Carpeta + nombre + ".wav");
            Assert.That(clip, Is.Not.Null, $"Falta {Carpeta}{nombre}.wav");
            return clip;
#else
            return null;
#endif
        }
    }
}
