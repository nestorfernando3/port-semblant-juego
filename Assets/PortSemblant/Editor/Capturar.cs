using System.IO;
using System.Linq;
using PortSemblant.Juego;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortSemblant.Edicion
{
    /// <summary>Guarda vistas fijas en Capturas/ para revisar el aspecto sin abrir el editor.</summary>
    public static class Capturar
    {
        public static void Vistas()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
            Directory.CreateDirectory("Capturas");

            Transform figura = Object.FindAnyObjectByType<MovimientoFigura>().transform;
            // El primer dibujado tras abrir escenas puede salir con materiales sin actualizar: se descarta.
            Camera.main.Render();
            Vista(figura, "01-llegada", ConstruirEscenas.Llegada, new Vector3(0f, 3.4f, -7.5f), 1.5f);
            Vista(figura, "02-explanada", new Vector3(0f, 0f, -10f), new Vector3(0f, 3.4f, -7.5f), 1.5f);
            Vista(figura, "03-mercado", new Vector3(0f, 0f, 15f), new Vector3(0f, 3.4f, -7.5f), 1.5f);
            Vista(figura, "04-conjunto", new Vector3(0f, 0f, -20f), new Vector3(-46f, 32f, -52f), 6f);
        }

        /// <summary>Las variantes de la grisalla desde los mismos tres puntos.</summary>
        public static void Variantes()
        {
            Vistas();
            Transform figura = Object.FindAnyObjectByType<MovimientoFigura>().transform;
            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            for (int i = 0; i < grisalla.Variantes.Length; i++)
            {
                grisalla.Actual = i;
                string n = "grisalla-" + ConstruirGrisalla.Nombres[i];
                Vista(figura, n + "-1-llegada", new Vector3(0f, 0f, -40f), new Vector3(0f, 3.0f, -7.5f), 2.2f);
                Vista(figura, n + "-2-mercado", new Vector3(0f, 0f, 14f), new Vector3(1.5f, 2.4f, -6f), 1.8f);
                Vista(figura, n + "-3-puesto", new Vector3(-3.2f, 0f, 19.4f), new Vector3(3.4f, 1.6f, -3.0f), 1.7f);
            }
            grisalla.Actual = 0;
        }

        /// <summary>El puesto clave que recupera el color, con sus dos usos y en tres momentos.</summary>
        public static void Color()
        {
            Vistas();
            Transform figura = Object.FindAnyObjectByType<MovimientoFigura>().transform;
            SignoEnEscena clave = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None)
                .First(s => s.Datos && s.Datos.idSigno == "seco");
            string[] usos = { "quien-seca", "quien-pesca" };
            for (int i = 0; i < usos.Length; i++)
            {
                ZonaDeColor z = clave.AplicarRehecho("pescado-tendido", usos[i], i == 0 ? "seco" : "pesca", null, inmediato: false);
                foreach (float t in new[] { 1.2f, 3.5f, z.Total })
                {
                    z.Fijar(t);
                    Vista(figura, $"color-{i + 1}-{t * 10f:000}", new Vector3(-2.6f, 0f, 16.6f), new Vector3(3.6f, 1.9f, 0.6f), 1.5f, new Vector3(-7.2f, 1.7f, 19.2f));
                }
            }
            Vista(figura, "color-mercado", new Vector3(0f, 0f, 14f), new Vector3(1.5f, 2.4f, -6f), 1.8f);
            clave.RetirarRehecho();
        }

        /// <summary>Lámina de la figura: de aguada a presencia plena, sobre el muelle y sobre el mercado.</summary>
        public static void Figura()
        {
            Vistas();
            var eterea = Object.FindAnyObjectByType<FiguraEterea>();
            foreach (float d in new[] { 0f, 0.5f, 1f })
            {
                eterea.Definicion = d;
                Vista(eterea.transform, $"figura-frente-{d * 100:0}", new Vector3(0f, 0f, -12f), new Vector3(1.6f, 1.5f, 4.2f), 1f);
                Vista(eterea.transform, $"figura-espalda-{d * 100:0}", new Vector3(0f, 0f, 20f), new Vector3(-0.8f, 1.7f, -4.2f), 1f);
            }
        }

        /// <summary>Capturas comparables de los tres modos de cámara en muelle, explanada y mercado, y de un signo encuadrado.</summary>
        [MenuItem("Port-Semblant/Capturar cámara")]
        public static void Camara()
        {
            AbrirEscenas();
            Transform figura = Object.FindAnyObjectByType<MovimientoFigura>().transform;
            var camCompuesta = Object.FindAnyObjectByType<CamaraCompuesta>();
            Camera cam = Camera.main;
            cam.Render();

            (string lugar, Vector3 pos, float giro)[] puntos =
            {
                ("muelle", new Vector3(0f, 0.05f, -54f), 0f),
                ("explanada", new Vector3(0f, 0.05f, -10f), 0f),
                ("mercado", new Vector3(0f, 0.05f, 19f), 0f),
            };
            (ModoCamara modo, string nombre)[] modos =
            {
                (ModoCamara.Fijo, "fijo"),
                (ModoCamara.ConMargen, "margen"),
                (ModoCamara.Guiado, "guiado"),
            };

            foreach (var (modo, nombreModo) in modos)
            {
                camCompuesta.SalirDeSigno(inmediato: true);
                camCompuesta.Modo = modo;
                foreach (var (lugar, pos, giro) in puntos)
                {
                    ColocarFigura(figura, pos, giro);
                    cam.aspect = 16f / 9f;
                    camCompuesta.Actualizar(0f, inmediato: true);
                    if (modo == ModoCamara.ConMargen)
                    {
                        // Muestra el margen de giro en acción sin abandonar el cuadro compuesto.
                        camCompuesta.AplicarGiro(Vector2.zero, new Vector2(0.75f, 0.25f), 0f);
                        camCompuesta.Actualizar(0f, inmediato: true);
                    }
                    Grabar(cam, $"camara-{nombreModo}-{lugar}", 1600, 900);
                }
            }

            // Encuadre de un signo completo en 16:9 y 16:10 (puesto «Seca el pescado», con las dos personas).
            ColocarFigura(figura, new Vector3(-3.8f, 0.05f, 18.6f), -70f);
            camCompuesta.IntentarEncuadrarSigno(inmediato: true);
            cam.aspect = 16f / 9f;
            camCompuesta.Actualizar(0f, inmediato: true);
            Grabar(cam, "camara-signo-16x9", 1600, 900);

            cam.aspect = 16f / 10f;
            camCompuesta.Actualizar(0f, inmediato: true);
            Grabar(cam, "camara-signo-16x10", 1600, 1000);

            // Segundo puesto («Lo fríe») para verificar que el encuadre funciona en otros signos.
            camCompuesta.SalirDeSigno(inmediato: true);
            ColocarFigura(figura, new Vector3(-3.8f, 0.05f, 28.6f), -70f);
            camCompuesta.IntentarEncuadrarSigno(inmediato: true);
            cam.aspect = 16f / 9f;
            camCompuesta.Actualizar(0f, inmediato: true);
            Grabar(cam, "camara-signo-fogon", 1600, 900);

            camCompuesta.SalirDeSigno(inmediato: true);
            cam.ResetAspect();
        }

        static void AbrirEscenas()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
            Directory.CreateDirectory("Capturas");
        }

        static void ColocarFigura(Transform figura, Vector3 posicion, float giroY)
        {
            figura.SetPositionAndRotation(posicion, Quaternion.Euler(0f, giroY, 0f));
            Physics.SyncTransforms();
            var eterea = figura.GetComponent<FiguraEterea>();
            if (eterea) eterea.Aplicar();
            var hilo = figura.GetComponentInChildren<HiloDeTinta>();
            if (hilo)
            {
                hilo.Reiniciar();
                hilo.Simular(150);
            }
        }

        static void Grabar(Camera cam, string nombre, int ancho, int alto)
        {
            var destino = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = destino;
            cam.Render();
            RenderTexture.active = destino;
            var imagen = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            imagen.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            File.WriteAllBytes($"Capturas/{nombre}.png", imagen.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(imagen);
            Object.DestroyImmediate(destino);
        }

        static void Vista(Transform figura, string nombre, Vector3 posicion, Vector3 desplazamiento, float alturaMirada, Vector3? mira = null)
        {
            figura.position = posicion;
            // En el editor no corre el tiempo de juego: se adelanta el hilo a mano.
            var hilo = figura.GetComponentInChildren<HiloDeTinta>();
            hilo.Reiniciar();
            hilo.Simular(150);
            Camera cam = Camera.main;
            cam.transform.position = posicion + desplazamiento;
            cam.transform.LookAt(mira ?? posicion + Vector3.up * alturaMirada);

            var destino = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = destino;
            cam.Render();
            RenderTexture.active = destino;
            var imagen = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            imagen.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes($"Capturas/{nombre}.png", imagen.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
        }
    }
}
