using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Edicion;
using PortSemblant.Juego;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasCamara
    {
        [Test]
        public void LosEncuadresDeLasEscenasSonDatosValidos()
        {
            AbrirEscenasCompletas();
            var encuadres = new List<Encuadre>();
            Encuadre.Recoger(encuadres);

            Assert.That(encuadres.Count, Is.GreaterThanOrEqualTo(5), "Faltan encuadres a lo largo del recorrido.");
            foreach (Encuadre e in encuadres)
            {
                Assert.That(e.Volumen, Is.Not.Null, $"El encuadre {e.name} no tiene volumen de activación.");
                Assert.That(e.Volumen.isTrigger, Is.True, $"El volumen de {e.name} debe ser trigger.");
                Assert.That(e.Volumen.size.x * e.Volumen.size.y * e.Volumen.size.z, Is.GreaterThan(1f));
                Assert.That(Vector3.Distance(e.PosicionMundo, e.MiradaMundo), Is.GreaterThan(0.5f));
                Assert.That(e.CampoDeVision, Is.InRange(20f, 75f));
                Assert.That(e.MargenGiro.x, Is.GreaterThan(0f));
                Assert.That(e.MargenGiro.y, Is.GreaterThan(0f));
            }
        }

        [TestCase(16f / 9f)]
        [TestCase(16f / 10f)]
        public void TodosLosElementosDeCadaSignoCabenEnPantalla(float aspecto)
        {
            AbrirEscenasCompletas();
            Physics.SyncTransforms();

            Camera cam = Camera.main;
            var signos = new List<SignoEncuadrable>();
            SignoEncuadrable.Recoger(signos);
            Assert.That(signos.Count, Is.GreaterThanOrEqualTo(4), "Deben existir los cuatro puestos encuadrables del mercado.");

            try
            {
                cam.aspect = aspecto;
                foreach (SignoEncuadrable signo in signos)
                {
                    Assert.That(signo.Elementos.Count, Is.GreaterThanOrEqualTo(3),
                        $"El signo {signo.name} debe reunir forma, cosa y persona.");

                    signo.CalcularCuadro(aspecto, out Vector3 pos, out Quaternion rot, out float fov, OclusionCamara.MascaraPorDefecto);
                    Assert.That(signo.ElementosSinObstaculoExterno(pos, OclusionCamara.MascaraPorDefecto), Is.True,
                        $"Un volumen externo (columna o muro) tapa el cuadro del signo {signo.name} (aspecto {aspecto:0.00}).");
                    cam.transform.SetPositionAndRotation(pos, rot);
                    cam.fieldOfView = fov;

                    foreach (Transform elemento in signo.Elementos)
                    {
                        Bounds b = SignoEncuadrable.LimitesDeElemento(elemento);
                        foreach (Vector3 esquina in Esquinas(b))
                        {
                            Vector3 vp = cam.WorldToViewportPoint(esquina);
                            Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane),
                                $"{signo.name}/{elemento.name} quedó detrás de la cámara (aspecto {aspecto:0.00}).");
                            Assert.That(vp.x, Is.InRange(0.01f, 0.99f),
                                $"{signo.name}/{elemento.name} salió por el borde horizontal (x={vp.x:0.000}, aspecto {aspecto:0.00}).");
                            Assert.That(vp.y, Is.InRange(0.01f, 0.99f),
                                $"{signo.name}/{elemento.name} salió por el borde vertical (y={vp.y:0.000}, aspecto {aspecto:0.00}).");
                        }
                    }

                    // Comprueba también que las formas propuestas sobre el letrero están incluidas y no se cortan.
                    SignoEnEscena enEscena = signo.GetComponent<SignoEnEscena>();
                    if (enEscena)
                    {
                        Transform sop = enEscena.SoporteFormas;
                        Assert.That(sop, Is.Not.Null, $"{signo.name} no tiene SoporteFormas.");
                        VolumenDeEncuadre vol = sop.GetComponent<VolumenDeEncuadre>();
                        Assert.That(vol, Is.Not.Null, $"{signo.name}/SoporteFormas debe declarar VolumenDeEncuadre.");
                        Assert.That(signo.Elementos.Contains(sop), Is.True,
                            $"{signo.name} debe incluir SoporteFormas en SignoEncuadrable.Elementos.");

                        Bounds bf = vol.ObtenerLimitesMundo();
                        foreach (Vector3 esquina in Esquinas(bf))
                        {
                            Vector3 vp = cam.WorldToViewportPoint(esquina);
                            Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane),
                                $"{signo.name}/FormasPropuestas quedó detrás de la cámara (aspecto {aspecto:0.00}).");
                            Assert.That(vp.x, Is.InRange(0.01f, 0.99f),
                                $"{signo.name}/FormasPropuestas quedó cortada en horizontal (x={vp.x:0.000}, aspecto {aspecto:0.00}).");
                            Assert.That(vp.y, Is.InRange(0.01f, 0.99f),
                                $"{signo.name}/FormasPropuestas quedó cortada en vertical (y={vp.y:0.000}, aspecto {aspecto:0.00}).");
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
        public void ElGiroConMargenNuncaSuperaSuLimite()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var goEnc = new GameObject("EncuadrePrueba");
            var goObj = new GameObject("FiguraPrueba");
            var goCam = new GameObject("CamaraPrueba");

            try
            {
                var enc = goEnc.AddComponent<Encuadre>();
                Vector2 margen = new(12f, 7f);
                enc.Preparar(Vector3.zero, new Vector3(20f, 10f, 20f), Vector3.zero,
                    new Vector3(0f, 3f, -10f), new Vector3(0f, 1.5f, 5f), 44f, margen, 0);

                goCam.AddComponent<Camera>();
                var camCompuesta = goCam.AddComponent<CamaraCompuesta>();
                camCompuesta.Preparar(goObj.transform, null, ModoCamara.ConMargen);
                camCompuesta.Actualizar(0f, inmediato: true);

                // Empuje desmesurado de ratón y palanca en ambos sentidos.
                for (int i = 0; i < 30; i++)
                {
                    camCompuesta.AplicarGiro(new Vector2(5000f, 5000f), Vector2.zero, 1f / 30f);
                    Assert.That(Mathf.Abs(camCompuesta.GiroActual.x), Is.LessThanOrEqualTo(margen.x + 0.001f));
                    Assert.That(Mathf.Abs(camCompuesta.GiroActual.y), Is.LessThanOrEqualTo(margen.y + 0.001f));
                }
                for (int i = 0; i < 30; i++)
                {
                    camCompuesta.AplicarGiro(Vector2.zero, new Vector2(-2f, -2f), 1f / 30f);
                    Assert.That(Mathf.Abs(camCompuesta.GiroActual.x), Is.LessThanOrEqualTo(margen.x + 0.001f));
                    Assert.That(Mathf.Abs(camCompuesta.GiroActual.y), Is.LessThanOrEqualTo(margen.y + 0.001f));
                }

                // Al soltar el control, vuelve solo a la composición base.
                for (int i = 0; i < 120; i++)
                    camCompuesta.AplicarGiro(Vector2.zero, Vector2.zero, 1f / 30f);

                Assert.That(camCompuesta.GiroActual.magnitude, Is.LessThan(0.25f),
                    "El giro con margen no volvió a la composición original.");
            }
            finally
            {
                Object.DestroyImmediate(goCam);
                Object.DestroyImmediate(goObj);
                Object.DestroyImmediate(goEnc);
            }
        }

        static void AbrirEscenasCompletas()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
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
