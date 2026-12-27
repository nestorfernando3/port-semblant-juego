using System.Diagnostics;
using System.Linq;
using PortSemblant.Juego;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Mide el fotograma completo (procesador y gráfica en serie, con espera) a 2560x1440 y MSAA 4x.
    /// Es una cota alta: en el juego ambos trabajan a la vez. Ejecutar sin otros procesos pesados.
    /// </summary>
    public static class Medir
    {
        public static void Fotogramas()
        {
            foreach (string n in new[] { "Base", "Muelle", "Mercado" })
                EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + n + ".unity", n == "Base" ? OpenSceneMode.Single : OpenSceneMode.Additive);
            Camera cam = Camera.main;
            var destino = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = destino;
            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            var tinta = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/PortSemblant/Settings/PortSemblant_Renderer.asset")
                .rendererFeatures.OfType<PasadaDeTinta>().Single();

            foreach ((string lugar, Vector3 pos) in new[] { ("llegada", new Vector3(0f, 3f, -47f)), ("mercado", new Vector3(1.5f, 2.4f, 8f)) })
            {
                cam.transform.SetPositionAndRotation(pos, Quaternion.Euler(4f, 0f, 0f));
                for (int i = 0; i < grisalla.Variantes.Length; i++)
                {
                    grisalla.Actual = i;
                    Debug.Log($"[Medida] {lugar} {ConstruirGrisalla.Nombres[i]}: {Mediana(cam, destino):0.00} ms");
                }
                grisalla.Actual = 0;
                SignoEnEscena clave = Object.FindObjectsByType<SignoEnEscena>(FindObjectsSortMode.None)
                    .First(s => s.Datos && s.Datos.idSigno == "seco");
                clave.AplicarRehecho("pescado-tendido", "quien-seca", "seco", null, inmediato: false).Fijar(4f);
                Debug.Log($"[Medida] {lugar} Aguada con una zona de color: {Mediana(cam, destino):0.00} ms");
                clave.RetirarRehecho();
                tinta.SetActive(false);
                Debug.Log($"[Medida] {lugar} sin tinta: {Mediana(cam, destino):0.00} ms");
                tinta.SetActive(true);
                int mascara = cam.cullingMask;
                cam.cullingMask = 0;
                Debug.Log($"[Medida] {lugar} solo cielo y tinta: {Mediana(cam, destino):0.00} ms");
                cam.cullingMask = mascara;
            }
            cam.targetTexture = null;
        }

        static double Mediana(Camera cam, RenderTexture destino)
        {
            var tiempos = new double[150];
            var reloj = new Stopwatch();
            for (int i = -30; i < tiempos.Length; i++)
            {
                reloj.Restart();
                cam.Render();
                AsyncGPUReadback.Request(destino, 0, 0, 1, 0, 1, 0, 1).WaitForCompletion();
                if (i >= 0) tiempos[i] = reloj.Elapsed.TotalMilliseconds;
            }
            return tiempos.OrderBy(t => t).ElementAt(tiempos.Length / 2);
        }
    }
}
