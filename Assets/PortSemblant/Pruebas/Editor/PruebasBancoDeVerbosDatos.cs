using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Edicion.Mundos;
using PortSemblant.Gramatica;
using PortSemblant.Juego;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasBancoDeVerbosDatos
    {
        [Test]
        public void BancoDeVerbosEstaFueraDeCompilacionYReuneLosCincoVerbos()
        {
            Assert.That(File.Exists(ConstruirBancoDeVerbos.RutaEscena), Is.True,
                "Falta BancoDeVerbos.unity (debe generarse al construir escenas).");

            bool enBuild = EditorBuildSettings.scenes.Any(s => s.path == ConstruirBancoDeVerbos.RutaEscena);
            Assert.That(enBuild, Is.False, "BancoDeVerbos.unity debe quedar fuera de EditorBuildSettings.");

            var mundo = AssetDatabase.LoadAssetAtPath<DatosDeMundo>("Assets/PortSemblant/Datos/BancoDeVerbos/Mundo_BancoDeVerbos.asset");
            Assert.That(mundo, Is.Not.Null, "Falta Mundo_BancoDeVerbos.asset.");
            Assert.That(mundo.signos.Length, Is.EqualTo(5));

            VerboDelSigno[] esperados =
            {
                VerboDelSigno.Distinguir,
                VerboDelSigno.Rastrear,
                VerboDelSigno.Desmontar,
                VerboDelSigno.Disputar,
                VerboDelSigno.Dudar,
            };
            Assert.That(mundo.signos.Select(s => s.verbo).ToArray(), Is.EquivalentTo(esperados));

            GramaticaDelSigno gramatica = mundo.ConstruirGramatica(out var indice);
            Assert.That(gramatica, Is.Not.Null);
            Assert.That(indice.ContainsKey("huella-1"), Is.True);
            Assert.That(indice.ContainsKey("parte-izq"), Is.True);
            Assert.That(indice.ContainsKey("nombre-a"), Is.True);
            Assert.That(indice.ContainsKey("cosa-dudar"), Is.True);
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void EncuadresDelBancoCabenEnPantallaSinSangradoYConHuellasFueraDelPrimerCuadro(float aspecto)
        {
            EditorSceneManager.OpenScene(ConstruirBancoDeVerbos.RutaEscena, OpenSceneMode.Single);
            Physics.SyncTransforms();

            Camera cam = Camera.main;
            Assert.That(cam, Is.Not.Null);
            SignoEnEscena[] signos = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None);
            Assert.That(signos.Length, Is.EqualTo(5));

            try
            {
                cam.aspect = aspecto;
                foreach (SignoEnEscena enEscena in signos)
                {
                    SignoEncuadrable enc = enEscena.Encuadrable;
                    enc.CalcularCuadro(aspecto, out Vector3 pos, out Quaternion rot, out float fov, OclusionCamara.MascaraPorDefecto);
                    cam.transform.SetPositionAndRotation(pos, rot);
                    cam.fieldOfView = fov;

                    foreach (Transform elem in enc.Elementos)
                    {
                        Bounds b = SignoEncuadrable.LimitesDeElemento(elem);
                        foreach (Vector3 esq in Esquinas(b))
                        {
                            Vector3 vp = cam.WorldToViewportPoint(esq);
                            Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane));
                            Assert.That(vp.x, Is.InRange(0.01f, 0.99f), $"{enEscena.name}/{elem.name} fuera horizontalmente.");
                            Assert.That(vp.y, Is.InRange(0.01f, 0.99f), $"{enEscena.name}/{elem.name} fuera verticalmente.");
                        }
                    }

                    // En Rastrear, las huellas 2 y 3 quedan fuera del primer cuadro para probar el seguimiento.
                    if (enEscena.Datos.verbo == VerboDelSigno.Rastrear)
                    {
                        PuntoDeElemento h2 = enEscena.BuscarPunto("huella-2");
                        Vector3 vpH2 = cam.WorldToViewportPoint(h2.PosicionAnclaMundo);
                        Assert.That(vpH2.x < 0f || vpH2.x > 1f, Is.True,
                            $"huella-2 debería quedar fuera del primer cuadro (vp.x={vpH2.x:F2}, aspecto={aspecto:F2}).");
                    }
                }

                // Ninguna zona de color alcanza otro signo del banco.
                const float margenAcuarela = 1.85f;
                foreach (SignoEnEscena origen in signos)
                {
                    foreach (VarianteVisualDeUso v in origen.Variantes)
                    {
                        if (v?.zona == null) continue;
                        float alcance = v.zona.Alcance;
                        Vector3 centro = v.zona.transform.position;
                        foreach (SignoEnEscena otro in signos)
                        {
                            if (otro == origen) continue;
                            float dist = Vector3.Distance(centro, otro.transform.position);
                            Assert.That(dist, Is.GreaterThan(alcance + margenAcuarela + 4f),
                                $"{origen.name} está demasiado cerca de {otro.name}.");
                        }
                    }
                }
            }
            finally
            {
                cam.ResetAspect();
            }
        }

        [Test]
        public void CartelDeAbsorcionTieneDibujoDistintoParaCadaFalta()
        {
            Falta[] faltas =
            {
                Falta.Forma,
                Falta.Cosa,
                Falta.QuienLaUsa,
                Falta.Huella,
                Falta.Parte,
                Falta.Respaldo,
                Falta.ExtremoAtado,
            };

            var firmas = new Dictionary<Falta, string>();
            foreach (Falta f in faltas)
            {
                Texture2D tex = CartelDeAbsorcion.GenerarTexturaParaFalta(f);
                try
                {
                    Assert.That(tex, Is.Not.Null);
                    Color[] region = tex.GetPixels(320, 74, 130, 130);
                    int pixelesTinta = 0;
                    ulong hash = 14695981039346656037UL;
                    for (int i = 0; i < region.Length; i++)
                    {
                        // Tinta carmín o negra; la crema y el hueco no cuentan.
                        bool esTrazo = region[i].r - region[i].g > 0.35f || region[i].r < 0.2f;
                        if (esTrazo) pixelesTinta++;
                        hash ^= (ulong)(esTrazo ? 1 : 0) + (ulong)(i * 131);
                        hash *= 1099511628211UL;
                    }
                    Assert.That(pixelesTinta, Is.GreaterThan(80), $"La falta {f} quedó casi vacía en el cartel.");
                    firmas[f] = $"{pixelesTinta}:{hash}";
                }
                finally
                {
                    Object.DestroyImmediate(tex);
                }
            }

            Assert.That(firmas.Values.Distinct().Count(), Is.EqualTo(faltas.Length),
                "Cada una de las siete faltas debe producir un dibujo distinto en CartelDeAbsorcion.");
        }

        [Test]
        public void ProgresoDePartidaGuardaCincoMundosManchasYConsultasEntreMundos()
        {
            string ruta = Path.Combine(Path.GetTempPath(), "ps-cinco-mundos-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var progreso = new ProgresoDePartida { RutaPersonalizada = ruta };
                var datos = new DatosDeProgreso { mundoActual = "mundo-5" };
                for (int i = 1; i <= 5; i++)
                {
                    string idMundo = $"mundo-{i}";
                    datos.RegistrarMundoCompletado(idMundo);
                    datos.RegistrarManchaDeMundo(idMundo, i, new Color(0.15f * i, 0.2f, 0.9f - 0.1f * i, 1f));
                    datos.RegistrarSignoRehecho(new SignoGuardado
                    {
                        idMundo = idMundo,
                        idSigno = $"clave-{i}",
                        forma = $"forma-{i}",
                        idCosa = $"cosa-{i}",
                        idPersona = $"persona-{i}",
                        paleta = $"paleta-{i}",
                        conExtremoAbierto = i == 5,
                    });
                }
                datos.definicionFigura = datos.ContarMundosConAvance() * 0.2f;
                progreso.Guardar(datos);

                Assert.That(progreso.IntentarCargar(out DatosDeProgreso cargado), Is.True);
                Assert.That(cargado.definicionFigura, Is.EqualTo(1.0f).Within(0.001f));
                Assert.That(cargado.manchasPorMundo.Count, Is.EqualTo(5));
                Assert.That(cargado.signosRehechos.Count, Is.EqualTo(5));
                Assert.That(cargado.SignoEstaRehecho("mundo-2", "clave-2"), Is.True);
                Assert.That(cargado.SignoEstaRehecho("mundo-2", "sin-rehacer"), Is.False);
                Assert.That(progreso.SignoEstaRehechoEnDisco("mundo-4", "clave-4"), Is.True);
            }
            finally
            {
                if (File.Exists(ruta)) File.Delete(ruta);
            }
        }

        static IEnumerable<Vector3> Esquinas(Bounds b)
        {
            Vector3 c = b.center, e = b.extents;
            yield return new Vector3(c.x - e.x, c.y - e.y, c.z - e.z);
            yield return new Vector3(c.x - e.x, c.y - e.y, c.z + e.z);
            yield return new Vector3(c.x - e.x, c.y + e.y, c.z - e.z);
            yield return new Vector3(c.x - e.x, c.y + e.y, c.z + e.z);
            yield return new Vector3(c.x + e.x, c.y - e.y, c.z - e.z);
            yield return new Vector3(c.x + e.x, c.y - e.y, c.z + e.z);
            yield return new Vector3(c.x + e.x, c.y + e.y, c.z - e.z);
            yield return new Vector3(c.x + e.x, c.y + e.y, c.z + e.z);
        }
    }
}
