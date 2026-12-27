using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasCamaraJuego
    {
        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            if (Camera.main) Camera.main.ResetAspect();
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator LaFiguraEsVisibleEnCadaEncuadreDelMuelleAlMercado(
            [Values(ModoCamara.Fijo, ModoCamara.ConMargen, ModoCamara.Guiado)] ModoCamara modo)
        {
            yield return CargarEscenaBase();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camCompuesta = Object.FindAnyObjectByType<CamaraCompuesta>();
            Camera cam = Camera.main;

            yield return null;
            yield return null;
            figura.enabled = false;
            camCompuesta.Modo = modo;
            camCompuesta.Actualizar(0f, inmediato: true);
            Time.captureFramerate = 30;

            var visitados = new HashSet<Encuadre>();
            float[] aspectos = { 16f / 9f, 16f / 10f };

            for (int paso = 0; paso < 30 * 34 && figura.transform.position.z < 34f; paso++)
            {
                Vector3 objetivoRuta = new(0f, figura.transform.position.y, 38f);
                Vector3 dirMundo = (objetivoRuta - figura.transform.position);
                dirMundo.y = 0f;
                dirMundo.Normalize();
                Vector3 dirLocal = Quaternion.Euler(0f, -camCompuesta.GiroBaseMovimiento, 0f) * dirMundo;
                figura.Avanzar(new Vector2(dirLocal.x, dirLocal.z), 1f / 30f);
                yield return null;

                if (camCompuesta.EncuadreActual) visitados.Add(camCompuesta.EncuadreActual);

                Vector3 foco = figura.transform.position + Vector3.up * 1.15f;
                Assert.That(
                    OclusionCamara.TieneLineaLibre(cam.transform.position, foco, figura.transform, OclusionCamara.MascaraPorDefecto),
                    Is.True,
                    $"La figura quedó oculta en modo {modo}, encuadre {camCompuesta.EncuadreActual?.name}, z={figura.transform.position.z:0.0}.");

                foreach (float aspecto in aspectos)
                {
                    cam.aspect = aspecto;
                    Vector3 vp = cam.WorldToViewportPoint(foco);
                    Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane),
                        $"La figura quedó detrás de la cámara en {modo}/{camCompuesta.EncuadreActual?.name}.");
                    Assert.That(vp.x, Is.InRange(0.02f, 0.98f),
                        $"La figura salió por el borde horizontal en {modo}/{camCompuesta.EncuadreActual?.name} (x={vp.x:0.00}, z={figura.transform.position.z:0.0}, aspecto {aspecto:0.00}).");
                    Assert.That(vp.y, Is.InRange(0.02f, 0.98f),
                        $"La figura salió por el borde vertical en {modo}/{camCompuesta.EncuadreActual?.name} (y={vp.y:0.00}, z={figura.transform.position.z:0.0}, aspecto {aspecto:0.00}).");
                }
            }

            Assert.That(figura.transform.position.z, Is.GreaterThanOrEqualTo(34f), "No completó el recorrido hasta el mercado.");
            Assert.That(visitados.Count, Is.GreaterThanOrEqualTo(5), $"Se esperaban al menos 5 encuadres en {modo}.");
        }

        [UnityTest]
        public IEnumerator AlArrancarDesdeParadaMandaLaCamaraActual()
        {
            var camGo = new GameObject("Camara de prueba");
            var figGo = new GameObject("Figura de prueba");
            try
            {
                figGo.AddComponent<CharacterController>();
                var figura = figGo.AddComponent<MovimientoFigura>();
                figura.enabled = false;
                figura.Camara = camGo.transform;
                camGo.transform.rotation = Quaternion.Euler(0f, -75f, 0f);
                figura.Avanzar(Vector2.up, 0.02f);
                figura.Avanzar(Vector2.zero, 0.02f);

                camGo.transform.rotation = Quaternion.identity;
                figura.Avanzar(Vector2.up, 0.02f);

                Assert.That(Vector3.Dot(figura.UltimaDireccion, Vector3.forward), Is.GreaterThan(0.99f),
                    "Al arrancar parada, la figura no debe heredar la dirección de la cámara anterior.");
            }
            finally
            {
                Object.Destroy(camGo);
                Object.Destroy(figGo);
            }
            yield return null;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LaMarchaNoSeInvierteAlCambiarDeEncuadre()
        {
            yield return CargarEscenaBase();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camCompuesta = Object.FindAnyObjectByType<CamaraCompuesta>();
            yield return null;
            yield return null;
            figura.enabled = false;
            camCompuesta.Modo = ModoCamara.Fijo;
            camCompuesta.Actualizar(0f, inmediato: true);
            Time.captureFramerate = 30;

            // Parte 1: cruza varios cortes reales del recorrido manteniendo la misma dirección.
            figura.Avanzar(Vector2.up, 1f / 30f);
            Vector3 direccionInicial = figura.UltimaDireccion.normalized;
            Encuadre anterior = camCompuesta.EncuadreActual;
            int cortes = 0;

            for (int paso = 0; paso < 30 * 24 && cortes < 3; paso++)
            {
                figura.Avanzar(Vector2.up, 1f / 30f);
                yield return null;
                if (camCompuesta.EncuadreActual != anterior)
                {
                    cortes++;
                    anterior = camCompuesta.EncuadreActual;
                }
                Assert.That(Vector3.Dot(direccionInicial, figura.UltimaDireccion.normalized), Is.GreaterThan(0.95f),
                    $"La marcha cambió al cortar a {camCompuesta.EncuadreActual?.name}.");
            }
            Assert.That(cortes, Is.GreaterThanOrEqualTo(2), "No se produjeron cortes de encuadre durante la marcha.");

            // Parte 2: corte extremo de 180 grados (contraplano puro) mientras se mantiene la entrada.
            var contraGo = new GameObject("EncuadreContraplano");
            try
            {
                Vector3 pos = figura.transform.position;
                var contra = contraGo.AddComponent<Encuadre>();
                contra.Preparar(
                    pos + Vector3.forward * 6f, new Vector3(16f, 8f, 12f),
                    pos + Vector3.forward * 6f,
                    pos + new Vector3(0f, 3f, 16f), pos + new Vector3(0f, 1.4f, -4f),
                    44f, new Vector2(10f, 6f), 99, prioridadVolumen: 10);

                Vector3 dirAntes = figura.UltimaDireccion.normalized;
                bool entroEnContraplano = false;
                for (int i = 0; i < 60; i++)
                {
                    figura.Avanzar(Vector2.up, 1f / 30f);
                    yield return null;
                    if (camCompuesta.EncuadreActual == contra) entroEnContraplano = true;
                    Assert.That(Vector3.Dot(dirAntes, figura.UltimaDireccion.normalized), Is.GreaterThan(0.98f),
                        "La figura invirtió su marcha en un contraplano de 180 grados.");
                }
                Assert.That(entroEnContraplano, Is.True, "No entró en el encuadre de contraplano.");
                Assert.That(camCompuesta.EncuadreActual, Is.EqualTo(contra), "Salió del contraplano antes de comprobar el reinicio.");

                // Al soltar y volver a pulsar adelante, adopta la nueva cámara.
                figura.Avanzar(Vector2.zero, 1f / 30f);
                yield return null;
                figura.Avanzar(Vector2.up, 1f / 30f);
                Assert.That(Vector3.Dot(dirAntes, figura.UltimaDireccion.normalized), Is.LessThan(-0.9f),
                    "Tras soltar la entrada no adoptó la orientación del nuevo encuadre.");
            }
            finally
            {
                Object.Destroy(contraGo);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ElGiroConMargenNoSuperaSuLimiteYVuelveSolo()
        {
            yield return CargarEscenaBase();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camCompuesta = Object.FindAnyObjectByType<CamaraCompuesta>();
            Camera cam = Camera.main;
            yield return null;
            yield return null;
            figura.enabled = false;
            camCompuesta.Modo = ModoCamara.ConMargen;
            camCompuesta.Actualizar(0f, inmediato: true);
            Time.captureFramerate = 30;

            Vector2 margen = camCompuesta.EncuadreActual.MargenGiro;
            Quaternion baseRot = camCompuesta.EncuadreActual.RotacionBase;
            Vector3 baseEuler = baseRot.eulerAngles;
            float basePitch = baseEuler.x > 180f ? baseEuler.x - 360f : baseEuler.x;

            for (int i = 0; i < 45; i++)
            {
                camCompuesta.AplicarGiro(new Vector2(2500f, 2500f), Vector2.zero, 1f / 30f);
                camCompuesta.Actualizar(1f / 30f);
                yield return null;

                Vector3 actual = cam.transform.eulerAngles;
                float pitch = actual.x > 180f ? actual.x - 360f : actual.x;
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(baseEuler.y, actual.y)), Is.LessThanOrEqualTo(margen.x + 0.15f),
                    "El giro horizontal superó el margen permitido.");
                Assert.That(Mathf.Abs(pitch - basePitch), Is.LessThanOrEqualTo(margen.y + 0.15f),
                    "El giro vertical superó el margen permitido.");
            }
            Assert.That(camCompuesta.GiroActual.magnitude, Is.GreaterThan(margen.x * 0.5f),
                "El giro con margen no respondió al control.");

            for (int i = 0; i < 90; i++)
            {
                camCompuesta.AplicarGiro(Vector2.zero, Vector2.zero, 1f / 30f);
                camCompuesta.Actualizar(1f / 30f);
                yield return null;
            }

            Assert.That(Quaternion.Angle(baseRot, cam.transform.rotation), Is.LessThan(0.6f),
                "La cámara no volvió a la composición original al soltar el giro.");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EncuadrarSignoMuestraTodosLosElementosYDetieneLaFigura()
        {
            yield return CargarEscenaBase();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camCompuesta = Object.FindAnyObjectByType<CamaraCompuesta>();
            Camera cam = Camera.main;
            yield return null;
            yield return null;
            figura.enabled = false;
            Time.captureFramerate = 30;

            // Coloca la figura frente al puesto «Seca el pescado».
            var cc = figura.GetComponent<CharacterController>();
            cc.enabled = false;
            figura.transform.position = new Vector3(-3.8f, 0.05f, 18.6f);
            cc.enabled = true;
            Physics.SyncTransforms();
            yield return null;

            Assert.That(camCompuesta.SignoCercano, Is.Not.Null, "No detectó el signo cercano en el puesto.");
            Assert.That(camCompuesta.IntentarEncuadrarSigno(), Is.True);
            Assert.That(camCompuesta.EstaEncuadrando, Is.True);

            // Mientras está encuadrado, la figura no se desplaza (ni siquiera con empuje directo).
            Vector3 posAntes = figura.transform.position;
            for (int i = 0; i < 10; i++)
                figura.Avanzar(Vector2.up, 1f / 30f);
            Assert.That(camCompuesta.EstaEncuadrando, Is.True);
            Assert.That(Vector3.Distance(posAntes, figura.transform.position), Is.LessThan(0.001f),
                "La figura se desplazó mientras el signo estaba encuadrado.");

            // Deja que el cuadro del signo se asiente sin intención de salir.
            figura.Avanzar(Vector2.zero, 1f / 30f);
            for (int i = 0; i < 45; i++) yield return null;

            Assert.That(camCompuesta.EstaEncuadrando, Is.True, "Salió del signo sin que el jugador lo pidiera.");
            Assert.That(Vector3.Distance(posAntes, figura.transform.position), Is.LessThan(0.001f),
                "La figura se desplazó al asentarse el encuadre del signo.");

            // Verifica todos los elementos en 16:9 y 16:10.
            foreach (float aspecto in new[] { 16f / 9f, 16f / 10f })
            {
                cam.aspect = aspecto;
                camCompuesta.Actualizar(0f, inmediato: true);
                foreach (Transform elemento in camCompuesta.SignoActual.Elementos)
                {
                    Bounds b = SignoEncuadrable.LimitesDeElemento(elemento);
                    foreach (Vector3 esquina in Esquinas(b))
                    {
                        Vector3 vp = cam.WorldToViewportPoint(esquina);
                        Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane));
                        Assert.That(vp.x, Is.InRange(0.01f, 0.99f),
                            $"Elemento {elemento.name} fuera horizontalmente en aspecto {aspecto:0.00} (x={vp.x:0.00}).");
                        Assert.That(vp.y, Is.InRange(0.01f, 0.99f),
                            $"Elemento {elemento.name} fuera verticalmente en aspecto {aspecto:0.00} (y={vp.y:0.00}).");
                    }
                }
            }

            // Salida explícita (Escape / botón este).
            camCompuesta.SalirDeSigno();
            Assert.That(camCompuesta.EstaEncuadrando, Is.False);
            Assert.That(figura.Bloqueado, Is.False);

            // Reentrada y salida real caminando (a través de LateUpdate de CamaraCompuesta).
            Assert.That(camCompuesta.IntentarEncuadrarSigno(), Is.True);
            for (int i = 0; i < 15 && camCompuesta.EstaEncuadrando; i++)
            {
                figura.Avanzar(Vector2.up, 1f / 30f);
                yield return null;
            }
            Assert.That(camCompuesta.EstaEncuadrando, Is.False, "No salió del encuadre del signo al caminar.");

            // Al salir, la figura vuelve a desplazarse normalmente.
            for (int i = 0; i < 10; i++) figura.Avanzar(Vector2.up, 1f / 30f);
            Assert.That(Vector3.Distance(posAntes, figura.transform.position), Is.GreaterThan(0.5f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LaCamaraNoAtraviesaMurosNiPierdeALaFiguraDetrasDeUnVolumen()
        {
            yield return CargarEscenaBase();
            var figura = Object.FindAnyObjectByType<MovimientoFigura>();
            var camCompuesta = Object.FindAnyObjectByType<CamaraCompuesta>();
            Camera cam = Camera.main;
            yield return null;
            yield return null;
            figura.enabled = false;
            Time.captureFramerate = 30;

            var muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.name = "MuroPruebaOclusion";
            try
            {
                foreach (ModoCamara modo in new[] { ModoCamara.Fijo, ModoCamara.ConMargen, ModoCamara.Guiado })
                {
                    camCompuesta.Modo = modo;
                    muro.SetActive(false);
                    Physics.SyncTransforms();
                    camCompuesta.Actualizar(0f, inmediato: true);

                    Vector3 foco = figura.transform.position + Vector3.up * 1.15f;
                    Vector3 entre = Vector3.Lerp(foco, cam.transform.position, 0.5f);
                    muro.transform.position = entre;
                    muro.transform.localScale = new Vector3(14f, 8f, 1f);
                    muro.SetActive(true);
                    Physics.SyncTransforms();

                    camCompuesta.Actualizar(1f / 30f);
                    yield return null;

                    BoxCollider col = muro.GetComponent<BoxCollider>();
                    Assert.That(col.bounds.Contains(cam.transform.position), Is.False,
                        $"La cámara quedó dentro del muro en modo {modo}.");
                    Assert.That(
                        OclusionCamara.TieneLineaLibre(cam.transform.position, foco, figura.transform, OclusionCamara.MascaraPorDefecto),
                        Is.True,
                        $"El muro ocultó a la figura en modo {modo}.");
                    Vector3 vp = cam.WorldToViewportPoint(foco);
                    Assert.That(vp.z, Is.GreaterThan(cam.nearClipPlane));
                    Assert.That(vp.x, Is.InRange(0.02f, 0.98f));
                    Assert.That(vp.y, Is.InRange(0.02f, 0.98f));
                }
            }
            finally
            {
                Object.Destroy(muro);
            }
        }

        static IEnumerator CargarEscenaBase()
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);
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
