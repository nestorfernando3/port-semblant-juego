using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Juego;
using PortSemblant.Personajes;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    /// <summary>
    /// Graba los fotogramas de Capturas/personajes.mp4 con el mismo plano del puesto que retorno-del-color.mp4.
    /// Solo corre si se invoca con -testFilter PortSemblant.Pruebas.PeliculaPersonajes.
    /// </summary>
    [Explicit]
    public sealed class PeliculaPersonajes
    {
        [TearDown]
        public void RestaurarTiempo() => Time.captureFramerate = 0;

        static MontadorDePersonajes.Catalogo CargarCatalogo()
        {
#if UNITY_EDITOR
            const string carpeta = "Assets/PortSemblant/Personajes/";
            return new MontadorDePersonajes.Catalogo
            {
                SecaPescado = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + "QuienSeca.prefab"),
                TraeVivo = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + "QuienTraeVivo.prefab"),
                FriePescado = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + "QuienFrie.prefab"),
                VendeHielo = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + "QuienVendeHielo.prefab"),
                TranseunteParaguas = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + "TranseunteParaguas.prefab"),
                TranseunteMochila = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + "TranseunteMochila.prefab"),
            };
#else
            return default;
#endif
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Puesto([Values(0, 1)] int persona)
        {
            yield return SceneManager.LoadSceneAsync("Base");
            var cargador = Object.FindAnyObjectByType<CargadorDeZonas>();
            yield return new WaitUntil(() => cargador.Listo);

            List<ComportamientoPersonaje> montados = MontadorDePersonajes.MontarEnEscenasAbiertas(CargarCatalogo());
            Assert.That(montados.Count, Is.GreaterThanOrEqualTo(7));

            // Posiciona a la transeúnte del paraguas cruzando limpia por el fondo del pasillo sin quedar recortada.
            ComportamientoPersonaje paraguas = montados.Find(p => p.Rol == RolPersonaje.TranseunteParaguas && p.GetComponent<RecorridoTranseunte>());
            if (paraguas)
            {
                paraguas.transform.SetPositionAndRotation(new Vector3(-4.2f, 0f, 27.0f), Quaternion.Euler(0f, 174f, 0f));
                var rec = paraguas.GetComponent<RecorridoTranseunte>();
                if (rec)
                {
                    rec.Configurar(new[]
                    {
                        new Vector3(-4.2f, 0f, 27.0f),
                        new Vector3(-3.8f, 0f, 22.6f),
                        new Vector3(-1.8f, 0f, 25.0f),
                    }, 0.92f, 2.0f);
                }
            }

            var camCompuesta = Object.FindAnyObjectByType<CamaraCompuesta>();
            if (camCompuesta) camCompuesta.enabled = false;
            var mov = Object.FindAnyObjectByType<MovimientoFigura>();
            var eterea = mov.GetComponent<FiguraEterea>();
            SignoEnEscena clave = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None)
                .FirstOrDefault(s => s.Datos && s.Datos.idSigno == "seco");
            Assert.That(clave, Is.Not.Null);
            clave.RetirarRehecho();

            yield return null;
            yield return null;
            mov.enabled = false;
            var cuerpo = mov.GetComponent<CharacterController>();
            cuerpo.enabled = false;
            mov.transform.SetPositionAndRotation(new Vector3(-3.4f, 0.05f, 15.9f), Quaternion.Euler(0f, -42f, 0f));
            eterea.Definicion = 0.55f;
            eterea.FijarPostura(PosturaFigura.Quieta, true);
            var hilo = mov.GetComponentInChildren<HiloDeTinta>();
            if (hilo) { hilo.Reiniciar(); hilo.Simular(80); }
            Time.captureFramerate = 24;

            string carpeta = $"Capturas/personajes-video-{persona}";
            Directory.CreateDirectory(carpeta);
            Camera cam = Camera.main;
            var destino = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var imagen = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            cam.targetTexture = destino;

            const int total = 24 * 11;
            for (int i = 0; i < total; i++)
            {
                // La figura señala el puesto al empezar el trazo y suelta al volver el color.
                if (i == 6) eterea.FijarPostura(PosturaFigura.Senalar, false);
                if (i == 18)
                {
                    string idPersona = persona == 0 ? "quien-seca" : "quien-pesca";
                    string paleta = persona == 0 ? "seco" : "pesca";
                    clave.AplicarRehecho("pescado-tendido", idPersona, paleta, null, inmediato: false);
                    eterea.FijarPostura(PosturaFigura.Soltar, false);
                }
                if (i == 84) eterea.FijarPostura(PosturaFigura.Quieta, false);

                float t = Mathf.SmoothStep(0f, 1f, (float)i / total);
                // Exactamente el mismo recorrido de cámara que Peliculas.Color (retorno-del-color.mp4).
                cam.transform.position = Vector3.Lerp(new Vector3(0.9f, 1.8f, 17.0f), new Vector3(1.9f, 2.3f, 18.4f), t);
                cam.transform.LookAt(new Vector3(-7f, 1.6f, 19.6f));
                yield return null;

                RenderTexture.active = destino;
                imagen.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"{carpeta}/{i:0000}.jpg", imagen.EncodeToJPG(93));
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(destino);
            Object.DestroyImmediate(imagen);
        }
    }
}
