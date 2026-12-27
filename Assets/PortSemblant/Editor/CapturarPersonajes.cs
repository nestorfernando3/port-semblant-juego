using System.IO;
using PortSemblant.Personajes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Genera las láminas de revisión obligatorias en Capturas/:
    /// personajes-lamina.png (grisalla y color, ambos estados),
    /// personajes-figura.png (Definicion 0/0.5/1 y cuatro posturas),
    /// y la serie de control de deslizamiento de grano y tinta.
    /// </summary>
    public static class CapturarPersonajes
    {
        public static void ConstruirYCapturar()
        {
            ConstruirPersonajes.Ejecutar();
            Todas();
        }

        public static void Todas()
        {
            Lamina();
            Figura();
            ComprobarDeslizamiento();
        }

        /// <summary>
        /// Lámina 2x2 de los seis personajes en Elenco.unity:
        /// arriba grisalla (cooptada y propia), abajo color con ambas paletas (propia).
        /// </summary>
        public static void Lamina()
        {
            EditorSceneManager.OpenScene(ConstruirPersonajes.RutaElenco);
            Directory.CreateDirectory("Capturas");

            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla) grisalla.Actual = 0;

            var personajes = Object.FindObjectsByType<ComportamientoPersonaje>(FindObjectsSortMode.None);
            var figura = Object.FindAnyObjectByType<FiguraEterea>();
            if (figura) figura.gameObject.SetActive(false); // la figura tiene su propia lámina

            var zonas = Object.FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None);
            ZonaDeColor zSeca = System.Array.Find(zonas, z => z.name.Contains("seca")) ?? (zonas.Length > 0 ? zonas[0] : null);
            ZonaDeColor zPesca = System.Array.Find(zonas, z => z.name.Contains("pesca")) ?? (zonas.Length > 1 ? zonas[1] : null);
            Camera cam = Camera.main;
            cam.fieldOfView = 30f;
            cam.transform.position = new Vector3(-1.15f, 1.44f, -15.8f);
            cam.transform.LookAt(new Vector3(-1.15f, 1.02f, 0f));

            // Descarta el primer fotograma tras abrir la escena.
            cam.Render();

            // 1. Grisalla · pose cooptada (los cuatro vendedores idénticos y rígidos; los dos de paso en su caminar).
            foreach (ZonaDeColor z in zonas) z.Retirar();
            foreach (var p in personajes)
            {
                p.FijarObjetivoMirada(null);
                bool esVendedor = DatosRolPersonaje.EsVendedor(p.Rol);
                p.ForzarEstado(!esVendedor, true);
                if (!esVendedor) p.Avanzar(0.8f);
            }
            Texture2D p1 = Tomar(cam, 1200, 675);

            // 2. Grisalla · gesto propio (cada cuerpo en su gesto de trabajo con peso).
            foreach (var p in personajes)
            {
                p.ForzarEstado(true, true);
                p.Avanzar(1.4f);
            }
            Texture2D p2 = Tomar(cam, 1200, 675);

            // 3. Color paleta 1 (quien seca: ocre, coral, turquesa) · gesto propio.
            if (zSeca) zSeca.Fijar(zSeca.Total);
            foreach (var p in personajes) p.Avanzar(0.6f);
            Texture2D p3 = Tomar(cam, 1200, 675);

            // 4. Color paleta 2 (quien pesca: azul, verde, naranja) · gesto propio.
            if (zSeca) zSeca.Retirar();
            if (zPesca) zPesca.Fijar(zPesca.Total);
            foreach (var p in personajes) p.Avanzar(0.6f);
            Texture2D p4 = Tomar(cam, 1200, 675);
            foreach (ZonaDeColor z in zonas) z.Retirar();

            GuardarCuadricula("Capturas/personajes-lamina.png", new[] { p1, p2, p3, p4 }, 2, 2);
            foreach (Texture2D t in new[] { p1, p2, p3, p4 }) Object.DestroyImmediate(t);
            Debug.Log("[Port-Semblant] Capturas/personajes-lamina.png guardada.");
        }

        /// <summary>
        /// Lámina de la figura mejorada: Definicion 0 / 0.5 / 1 (arriba) y
        /// las cuatro posturas quieta, caminar, señalar y soltar (abajo).
        /// </summary>
        public static void Figura()
        {
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Base.unity");
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Muelle.unity", OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(ConstruirEscenas.Carpeta + "Mercado.unity", OpenSceneMode.Additive);
            Directory.CreateDirectory("Capturas");

            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla) grisalla.Actual = 0;

            var figura = Object.FindAnyObjectByType<FiguraEterea>();
            var mov = figura.GetComponent<MovimientoFigura>();
            if (mov) mov.enabled = false;
            var hilo = figura.GetComponentInChildren<HiloDeTinta>();

            Camera cam = Camera.main;
            cam.fieldOfView = 38f;
            cam.Render();

            Vector3 baseMuelle = new(0f, 0f, -12f);
            Vector3 baseMercado = new(0f, 0f, 16f);

            // Fila superior: Definicion 0, 0.5 y 1 (comprueba círculo abierto y un solo brazo en todas).
            var arriba = new Texture2D[4];
            float[] defs = { 0f, 0.5f, 1f };
            for (int i = 0; i < 3; i++)
            {
                figura.transform.SetPositionAndRotation(baseMuelle, Quaternion.Euler(0f, 18f, 0f));
                figura.Definicion = defs[i];
                figura.FijarPostura(PosturaFigura.Quieta, true);
                hilo.Reiniciar();
                hilo.Simular(140);
                cam.transform.position = baseMuelle + new Vector3(1.45f, 1.38f, 3.45f);
                cam.transform.LookAt(baseMuelle + new Vector3(0.05f, 1.05f, 0f));
                arriba[i] = Tomar(cam, 600, 620);
            }
            // Cuarto panel superior: vista de espalda con Definicion 0.6 y giro activo del velo.
            figura.transform.SetPositionAndRotation(baseMercado, Quaternion.Euler(0f, 20f, 0f));
            figura.Definicion = 0.6f;
            figura.FijarPostura(PosturaFigura.Caminar, true);
            for (int k = 0; k < 8; k++)
            {
                figura.transform.position += figura.transform.forward * 0.14f;
                figura.transform.Rotate(0f, 9f, 0f);
                figura.AvanzarPostura(1f / 24f);
            }
            hilo.Reiniciar();
            hilo.Simular(110);
            cam.transform.position = figura.transform.position + new Vector3(-0.75f, 1.55f, -3.55f);
            cam.transform.LookAt(figura.transform.position + new Vector3(0f, 1.02f, 0f));
            arriba[3] = Tomar(cam, 600, 620);

            // Fila inferior: las cuatro posturas (Quieta, Caminar, Señalar, Soltar) con Definicion 0.65.
            PosturaFigura[] posturas = { PosturaFigura.Quieta, PosturaFigura.Caminar, PosturaFigura.Senalar, PosturaFigura.Soltar };
            var abajo = new Texture2D[4];
            for (int i = 0; i < 4; i++)
            {
                figura.transform.SetPositionAndRotation(baseMercado, Quaternion.Euler(0f, 18f, 0f));
                figura.Definicion = 0.65f;
                figura.FijarPostura(posturas[i], true);
                if (posturas[i] == PosturaFigura.Caminar)
                {
                    for (int k = 0; k < 10; k++)
                    {
                        figura.transform.position += figura.transform.forward * 0.16f;
                        figura.AvanzarPostura(1f / 24f);
                    }
                }
                else if (posturas[i] == PosturaFigura.Soltar)
                {
                    for (int k = 0; k < 6; k++)
                    {
                        figura.transform.position += figura.transform.forward * 0.14f;
                        figura.AvanzarPostura(1f / 24f);
                    }
                    for (int k = 0; k < 5; k++) figura.AvanzarPostura(1f / 24f);
                }
                else
                {
                    figura.AvanzarPostura(1f / 24f);
                }

                hilo.Reiniciar();
                hilo.Simular(130);
                // Cámara en tres cuartos frontales derechos para leer siempre hombro, codo, muñeca, mano, círculo abierto e hilo.
                cam.transform.position = figura.transform.position + new Vector3(1.68f, 1.36f, 2.58f);
                cam.transform.LookAt(figura.transform.position + new Vector3(0.14f, 1.12f, 0.06f));
                abajo[i] = Tomar(cam, 600, 620);
            }

            var todos = new[] { arriba[0], arriba[1], arriba[2], arriba[3], abajo[0], abajo[1], abajo[2], abajo[3] };
            GuardarCuadricula("Capturas/personajes-figura.png", todos, 4, 2);
            foreach (Texture2D t in todos) Object.DestroyImmediate(t);
            Debug.Log("[Port-Semblant] Capturas/personajes-figura.png guardada.");
        }

        /// <summary>
        /// Cuatro fotogramas seguidos en primer plano de un cuerpo en movimiento y color
        /// para comprobar empíricamente si el grano de Grisalla y la línea de PasadaDeTinta resbalan.
        /// </summary>
        public static void ComprobarDeslizamiento()
        {
            EditorSceneManager.OpenScene(ConstruirPersonajes.RutaElenco);
            Directory.CreateDirectory("Capturas");

            var grisalla = Object.FindAnyObjectByType<Grisalla>();
            if (grisalla) grisalla.Actual = 0;

            var zonas = Object.FindObjectsByType<ZonaDeColor>(FindObjectsSortMode.None);
            ZonaDeColor z = System.Array.Find(zonas, item => item.name.Contains("seca")) ?? (zonas.Length > 0 ? zonas[0] : null);
            if (z) z.Fijar(z.Total);

            ComportamientoPersonaje objetivo = null;
            foreach (var p in Object.FindObjectsByType<ComportamientoPersonaje>(FindObjectsSortMode.None))
            {
                if (p.Rol == RolPersonaje.TraeVivo) objetivo = p;
                p.ForzarEstado(true, true);
            }
            if (!objetivo) return;

            Camera cam = Camera.main;
            cam.fieldOfView = 30f;
            cam.Render();

            var cuadros = new Texture2D[4];
            Vector3 origen = objetivo.transform.position;
            for (int i = 0; i < 4; i++)
            {
                objetivo.transform.position = origen + Vector3.right * (i * 0.24f);
                objetivo.Avanzar(0.35f);
                cam.transform.position = objetivo.transform.position + new Vector3(0.45f, 1.15f, -3.1f);
                cam.transform.LookAt(objetivo.transform.position + new Vector3(0f, 0.95f, 0f));
                cuadros[i] = Tomar(cam, 600, 600);
            }
            foreach (ZonaDeColor zona in zonas) zona.Retirar();

            GuardarCuadricula("Capturas/deslizamiento-check.png", cuadros, 4, 1);
            foreach (Texture2D t in cuadros) Object.DestroyImmediate(t);
            Debug.Log("[Port-Semblant] Capturas/deslizamiento-check.png guardada.");
        }

        static Texture2D Tomar(Camera cam, int ancho, int alto)
        {
            // En modo editor fuera del bucle de animación, fuerza a SkinnedMeshRenderer a recalcular las matrices de huesos.
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                smr.forceMatrixRecalculationPerRender = true;
                smr.updateWhenOffscreen = true;
            }
            var rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            return tex;
        }

        static void GuardarCuadricula(string ruta, Texture2D[] paneles, int cols, int filas)
        {
            int w = paneles[0].width, h = paneles[0].height;
            const int borde = 6;
            int totalW = cols * w + (cols - 1) * borde;
            int totalH = filas * h + (filas - 1) * borde;
            var lienzo = new Texture2D(totalW, totalH, TextureFormat.RGB24, false);
            Color[] fondo = new Color[totalW * totalH];
            var grisBorde = new Color(0.14f, 0.13f, 0.12f);
            for (int i = 0; i < fondo.Length; i++) fondo[i] = grisBorde;
            lienzo.SetPixels(fondo);

            for (int f = 0; f < filas; f++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int idx = f * cols + c;
                    if (idx >= paneles.Length) continue;
                    int px = c * (w + borde);
                    int py = (filas - 1 - f) * (h + borde);
                    lienzo.SetPixels(px, py, w, h, paneles[idx].GetPixels());
                }
            }
            lienzo.Apply();
            File.WriteAllBytes(ruta, lienzo.EncodeToPNG());
            Object.DestroyImmediate(lienzo);
        }
    }
}
