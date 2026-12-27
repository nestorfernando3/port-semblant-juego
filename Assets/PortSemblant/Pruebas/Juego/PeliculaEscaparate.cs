using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Material de la página pública: por cada signo clave, el mismo cuadro en grisalla y con sus dos usos,
    /// y la posición en pantalla de cada elemento. Escribe en Capturas/escaparate.
    /// </summary>
    public sealed class PeliculaEscaparate
    {
        const int Ancho = 2560, Alto = 1440;

        [Serializable] sealed class Punto { public string id; public string tipo; public float x, y; }
        [Serializable] sealed class Cuadro { public string mundo; public string signo; public string[] usos; public List<Punto> puntos = new(); }
        [Serializable] sealed class Indice { public List<Cuadro> cuadros = new(); }

        [UnityTest, Explicit, Timeout(900000)]
        public IEnumerator CuadrosDelEscaparate()
        {
            string ruta = Path.Combine(Path.GetTempPath(), "ps-escaparate.json");
            if (File.Exists(ruta)) File.Delete(ruta);
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador && cargador.Listo);
            var gestor = Object.FindAnyObjectByType<GestorDeMundo>();
            yield return new WaitUntil(() => gestor && gestor.Listo);
            gestor.Progreso.RutaPersonalizada = ruta;

            Camera cam = Camera.main;
            cam.aspect = 16f / 9f;
            Directory.CreateDirectory("Capturas/escaparate");
            Time.captureFramerate = 24;
            var indice = new Indice();

            void Grabar(string nombre)
            {
                var rt = new RenderTexture(Ancho, Alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                var tex = new Texture2D(Ancho, Alto, TextureFormat.RGB24, false);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Ancho, Alto), 0, 0);
                RenderTexture.active = null;
                cam.targetTexture = null;
                File.WriteAllBytes($"Capturas/escaparate/{nombre}.png", tex.EncodeToPNG());
                Object.Destroy(tex);
                Object.Destroy(rt);
            }

            foreach (DatosDeMundo mundo in gestor.Mundos.Where(m => m && m.orden is >= 1 and <= 5).OrderBy(m => m.orden).ToList())
            {
                if (gestor.MundoActivo != mundo) yield return gestor.IrAMundo(mundo.nombreEscena);
                yield return null;
                DatosDeSigno datos = mundo.signos.First(s => s && s.esSignoClave);
                SignoEnEscena signo = gestor.BuscarSignoEnEscena(datos.idSigno);
                var figura = gestor.Movimiento;
                figura.enabled = false;
                var cc = figura.GetComponent<CharacterController>();
                cc.enabled = false;
                figura.transform.position = signo.Encuadrable.CentroActivacionMundo;
                Physics.SyncTransforms();
                if (gestor.HoraDelDia) gestor.HoraDelDia.AplicarParaZ(figura.transform.position.z);

                gestor.Camara.enabled = true;
                gestor.Camara.Actualizar(0f, inmediato: true);
                Assert.That(gestor.Camara.IntentarEncuadrarSigno(signo.Encuadrable, inmediato: true), Is.True, datos.idSigno);
                gestor.Camara.Actualizar(0f, inmediato: true);
                Vector3 pos = cam.transform.position;
                Quaternion giro = cam.transform.rotation;
                float fov = cam.fieldOfView;
                gestor.Camara.SalirDeSigno(inmediato: true);
                gestor.Camara.enabled = false;

                // La línea la traza quien visita la página: aquí la figura y su hilo no se dibujan.
                Renderer[] ocultos = figura.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                foreach (Renderer r in ocultos) r.enabled = false;

                IEnumerator Asentar(int n)
                {
                    for (int i = 0; i < n; i++)
                    {
                        cam.transform.SetPositionAndRotation(pos, giro);
                        cam.fieldOfView = fov;
                        yield return null;
                    }
                    cam.transform.SetPositionAndRotation(pos, giro);
                    cam.fieldOfView = fov;
                }

                yield return Asentar(12);
                var cuadro = new Cuadro { mundo = mundo.nombreEscena, signo = datos.idSigno, usos = datos.usos.Select(u => u.idPersona).ToArray() };
                foreach (PuntoDeElemento p in signo.GetComponentsInChildren<PuntoDeElemento>(true))
                {
                    Vector3 v = cam.WorldToViewportPoint(p.transform.position);
                    cuadro.puntos.Add(new Punto { id = p.IdElemento, tipo = p.Tipo.ToString(), x = v.x, y = 1f - v.y });
                }
                indice.cuadros.Add(cuadro);
                Grabar($"mundo{mundo.orden}-gris");
                for (int u = 0; u < datos.usos.Length; u++)
                {
                    UsoDato uso = datos.usos[u];
                    signo.AplicarRehecho(datos.formas[Mathf.Min(u, datos.formas.Length - 1)].id, uso.idPersona, uso.idPaleta,
                        Array.Empty<(string Primero, string Segundo)>(), inmediato: true);
                    yield return Asentar(30);
                    Grabar($"mundo{mundo.orden}-uso{u + 1}");
                }
                foreach (Renderer r in ocultos) if (r) r.enabled = true;
                gestor.Camara.enabled = true;
            }
            File.WriteAllText("Capturas/escaparate/indice.json", JsonUtility.ToJson(indice, true));
            Time.captureFramerate = 0;
        }
    }
}
