using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo5
    {
        static readonly Dictionary<string, Mesh> mallasDibujoM5 = new(StringComparer.Ordinal);

        static void PrepararMallasDibujosM5()
        {
            Directory.CreateDirectory(CarpetaMallasM5);
            mallasDibujoM5.Clear();

            // Tablas cortadas a pulso (borde ligeramente ondulado, nunca caja plana estéril).
            mallasDibujoM5["tabla_umbral"] = CrearTablaPintada("M5_Tabla_Umbral", 2.68f, 1.04f, 11);
            mallasDibujoM5["tabla_relectura"] = CrearTablaPintada("M5_Tabla_Relectura", 2.52f, 0.96f, 23);
            mallasDibujoM5["tabla_clave"] = CrearTablaPintada("M5_Tabla_Clave", 3.38f, 1.08f, 37);
            mallasDibujoM5["ala_carnaval"] = CrearTablaPintada("M5_Ala_Carnaval", 1.06f, 1.16f, 41);

            // 1. Umbral: silueta a pincel de una casa abierta con hilo suelto que sale al aire.
            mallasDibujoM5["umbral_techo"] = CrearTrazoPincel("M5_Trazo_UmbralTecho",
                new Vector2[] { new(-0.88f, -0.02f), new(-0.46f, 0.34f), new(-0.04f, -0.02f) }, 0.085f);
            mallasDibujoM5["umbral_muro"] = CrearTrazoPincel("M5_Trazo_UmbralMuro",
                new Vector2[] { new(-0.76f, -0.32f), new(-0.74f, 0.02f), new(-0.16f, 0.02f), new(-0.18f, -0.32f) }, 0.072f);
            mallasDibujoM5["umbral_hilo"] = CrearTrazoPincel("M5_Trazo_UmbralHilo",
                new Vector2[] { new(-0.46f, -0.26f), new(-0.12f, -0.08f), new(0.24f, -0.24f), new(0.58f, 0.14f), new(0.96f, -0.02f) }, 0.078f);

            // 2. Carnaval: ondas de tambor y cintas de baile pintadas a pincel para alas y cresta (sin esferas ni cajas).
            mallasDibujoM5["carnaval_onda_a"] = CrearTrazoPincel("M5_Trazo_CarnavalOndaA",
                new Vector2[] { new(-1.38f, -0.06f), new(-0.84f, 0.24f), new(-0.28f, -0.06f), new(0.30f, 0.26f), new(0.86f, -0.04f), new(1.38f, 0.20f) }, 0.090f);
            mallasDibujoM5["carnaval_arco_b"] = CrearTrazoPincel("M5_Trazo_CarnavalArcoB",
                new Vector2[] { new(-0.96f, 0.08f), new(-0.45f, 0.36f), new(0.08f, 0.12f), new(0.58f, 0.38f), new(1.02f, 0.10f) }, 0.070f);
            mallasDibujoM5["carnaval_ala_tambor"] = CrearTrazoPincel("M5_Trazo_CarnavalAlaTambor",
                new Vector2[] { new(-0.28f, -0.36f), new(-0.22f, 0.04f), new(-0.26f, 0.34f), new(0.24f, 0.34f), new(0.20f, -0.02f), new(0.28f, -0.36f) }, 0.075f);
            mallasDibujoM5["carnaval_ala_baile"] = CrearTrazoPincel("M5_Trazo_CarnavalAlaBaile",
                new Vector2[] { new(-0.30f, -0.34f), new(0.18f, -0.14f), new(-0.22f, 0.10f), new(0.26f, 0.32f) }, 0.082f);

            // 3. Relectura (postal del Pasaje): marco abierto pintado a pincel con telón corrido y olas.
            mallasDibujoM5["relectura_marco"] = CrearTrazoPincel("M5_Trazo_RelecturaMarco",
                new Vector2[] { new(-0.92f, -0.28f), new(-0.92f, 0.28f), new(0.88f, 0.30f), new(0.92f, -0.26f) }, 0.078f);
            mallasDibujoM5["relectura_telon"] = CrearTrazoPincel("M5_Trazo_RelecturaTelon",
                new Vector2[] { new(-0.82f, 0.24f), new(-0.56f, 0.02f), new(-0.74f, -0.28f) }, 0.095f);
            mallasDibujoM5["relectura_mar"] = CrearTrazoPincel("M5_Trazo_RelecturaMar",
                new Vector2[] { new(-0.48f, -0.16f), new(-0.08f, 0.04f), new(0.28f, -0.14f), new(0.74f, 0.06f) }, 0.080f);

            // 4. Clave Uso 1 (quienes la habitan ahora): tres dibujos distintos a pincel (casa abierta, hilo abierto, canto del hogar).
            mallasDibujoM5["clave_hab_techo"] = CrearTrazoPincel("M5_Trazo_ClaveHabTecho",
                new Vector2[] { new(-1.02f, -0.04f), new(-0.02f, 0.38f), new(1.02f, -0.04f) }, 0.096f);
            mallasDibujoM5["clave_hab_puerta"] = CrearTrazoPincel("M5_Trazo_ClaveHabPuerta",
                new Vector2[] { new(-0.40f, -0.36f), new(-0.36f, 0.06f), new(0.0f, 0.20f), new(0.36f, 0.06f), new(0.40f, -0.36f) }, 0.086f);
            mallasDibujoM5["clave_hab_mesa"] = CrearTrazoPincel("M5_Trazo_ClaveHabMesa",
                new Vector2[] { new(-0.76f, -0.26f), new(-0.20f, -0.22f), new(0.42f, -0.26f), new(0.96f, -0.10f) }, 0.072f);

            mallasDibujoM5["clave_hilo_lazo"] = CrearTrazoPincel("M5_Trazo_ClaveHiloLazo",
                new Vector2[] { new(-1.26f, -0.18f), new(-0.72f, 0.28f), new(-0.14f, -0.20f), new(0.46f, 0.26f), new(0.98f, -0.06f), new(1.30f, 0.14f) }, 0.094f);
            mallasDibujoM5["clave_hilo_eco"] = CrearTrazoPincel("M5_Trazo_ClaveHiloEco",
                new Vector2[] { new(-0.92f, -0.28f), new(-0.36f, 0.04f), new(0.24f, -0.24f), new(0.82f, 0.08f) }, 0.064f);

            mallasDibujoM5["clave_canto_a"] = CrearTrazoPincel("M5_Trazo_ClaveCantoA",
                new Vector2[] { new(-1.12f, -0.24f), new(-0.56f, 0.14f), new(0.0f, 0.34f), new(0.56f, 0.14f), new(1.12f, -0.24f) }, 0.088f);
            mallasDibujoM5["clave_canto_b"] = CrearTrazoPincel("M5_Trazo_ClaveCantoB",
                new Vector2[] { new(-0.72f, -0.28f), new(-0.32f, -0.02f), new(0.0f, 0.12f), new(0.32f, -0.02f), new(0.72f, -0.28f) }, 0.076f);

            // 5. Clave Uso 2 (la fiesta que la cruza): guirnalda caligráfica, cintas de verbena y volutas de baile.
            mallasDibujoM5["clave_fiesta_guirnalda"] = CrearTrazoPincel("M5_Trazo_ClaveFiestaGuirnalda",
                new Vector2[] { new(-1.36f, 0.24f), new(-0.72f, -0.12f), new(0.0f, -0.24f), new(0.72f, -0.12f), new(1.36f, 0.24f) }, 0.090f);
            mallasDibujoM5["clave_fiesta_llama_a"] = CrearTrazoPincel("M5_Trazo_ClaveFiestaLlamaA",
                new Vector2[] { new(-0.88f, -0.08f), new(-0.62f, 0.26f), new(-0.36f, -0.08f), new(0.0f, 0.30f), new(0.36f, -0.08f), new(0.62f, 0.26f), new(0.88f, -0.08f) }, 0.082f);
            mallasDibujoM5["clave_fiesta_cinta"] = CrearTrazoPincel("M5_Trazo_ClaveFiestaCinta",
                new Vector2[] { new(-1.24f, -0.28f), new(-0.48f, 0.02f), new(0.34f, -0.26f), new(1.18f, 0.04f) }, 0.072f);
        }

        static Mesh MallaDibujoM5(string clave)
        {
            if (mallasDibujoM5.TryGetValue(clave, out Mesh m) && m) return m;
            PrepararMallasDibujosM5();
            return mallasDibujoM5.TryGetValue(clave, out m) ? m : null;
        }

        static Transform PonerTrazoPintado(string nombre, Transform padre, string claveMalla, Vector3 posLocal, Material mat, float giroZ = 0f, float escala = 1f)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, Quaternion.Euler(0f, 0f, giroZ));
            go.transform.localScale = Vector3.one * escala;
            go.AddComponent<MeshFilter>().sharedMesh = MallaDibujoM5(claveMalla);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Cuelga una placa o letrero con dos tirantes de hierro hacia una viga o alero (nada flota).</summary>
        static void ColgarConTirantes(Transform padre, float xSeparacion, float yDesdePlaca, float zPlaca, float yAnclaje, float zAnclaje, Material hierro)
        {
            foreach (float sx in new[] { -xSeparacion, xSeparacion })
            {
                Vector3 a = new(sx, yDesdePlaca, zPlaca);
                Vector3 b = new(sx, yAnclaje, zAnclaje);
                Vector3 diff = b - a;
                float largo = diff.magnitude;
                if (largo < 0.02f) continue;
                Transform barra = MaterialesBase.Caja(sx < 0f ? "TiranteIzq" : "TiranteDer", padre,
                    (a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, (a.z + b.z) * 0.5f, 0.036f, largo, 0.036f, hierro, false);
                barra.localRotation = Quaternion.FromToRotation(Vector3.up, diff / largo);
            }
        }

        /// <summary>Genera un trazo continuo de pincel con entrada fina, cuerpo lleno y salida afilada, anclado a un activo Mesh.</summary>
        static Mesh CrearTrazoPincel(string nombreAsset, Vector2[] control, float grosorBase, float grosorZ = 0.026f)
        {
            var pts = MuestrearCurva(control, 10);
            int n = pts.Count;
            var verts = new Vector3[n * 4];
            var norms = new Vector3[n * 4];
            var tris = new List<int>((n - 1) * 18);

            for (int i = 0; i < n; i++)
            {
                float t = (float)i / (n - 1);
                Vector2 dir = i == 0 ? (pts[1] - pts[0])
                    : i == n - 1 ? (pts[n - 1] - pts[n - 2])
                    : (pts[i + 1] - pts[i - 1]);
                if (dir.sqrMagnitude < 1e-6f) dir = Vector2.right;
                dir.Normalize();
                Vector2 perp = new(-dir.y, dir.x);

                // Perfil de pincel cargado: punta fina, cuerpo con pulso manual y remate suelto.
                float perfil = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                float pulso = 0.84f + 0.24f * Mathf.Sin(t * 11.3f + 0.6f);
                float medio = grosorBase * (0.28f + 0.72f * Mathf.Pow(Mathf.Max(0f, perfil), 0.55f)) * pulso;

                Vector2 pA = pts[i] + perp * medio;
                Vector2 pB = pts[i] - perp * medio;

                int k = i * 4;
                verts[k + 0] = new Vector3(pA.x, pA.y, grosorZ * 0.5f);
                verts[k + 1] = new Vector3(pB.x, pB.y, grosorZ * 0.5f);
                verts[k + 2] = new Vector3(pA.x, pA.y, -grosorZ * 0.5f);
                verts[k + 3] = new Vector3(pB.x, pB.y, -grosorZ * 0.5f);

                norms[k + 0] = Vector3.forward;
                norms[k + 1] = Vector3.forward;
                norms[k + 2] = Vector3.back;
                norms[k + 3] = Vector3.back;
            }

            for (int i = 0; i < n - 1; i++)
            {
                int a = i * 4;
                int b = (i + 1) * 4;
                // Cara frontal (+Z)
                tris.Add(a + 0); tris.Add(a + 1); tris.Add(b + 0);
                tris.Add(a + 1); tris.Add(b + 1); tris.Add(b + 0);
                // Cara trasera (-Z)
                tris.Add(a + 2); tris.Add(b + 2); tris.Add(a + 3);
                tris.Add(a + 3); tris.Add(b + 2); tris.Add(b + 3);
                // Cantos laterales para volumen de pasta al óleo
                tris.Add(a + 0); tris.Add(b + 0); tris.Add(a + 2);
                tris.Add(a + 2); tris.Add(b + 0); tris.Add(b + 2);
                tris.Add(a + 1); tris.Add(a + 3); tris.Add(b + 1);
                tris.Add(a + 3); tris.Add(b + 3); tris.Add(b + 1);
            }

            var mesh = new Mesh { name = nombreAsset, vertices = verts, normals = norms, triangles = tris.ToArray() };
            mesh.RecalculateBounds();
            return GuardarMallaM5(nombreAsset, mesh);
        }

        /// <summary>Tabla de madera pintada de bordes irregulares a mano (sin aspecto de caja perfecta).</summary>
        static Mesh CrearTablaPintada(string nombreAsset, float ancho, float alto, int semilla)
        {
            const int cols = 8;
            const int filas = 4;
            const float fondo = 0.045f;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            Vector2 PuntoBorde(int ix, int iy)
            {
                float u = (float)ix / cols - 0.5f;
                float v = (float)iy / filas - 0.5f;
                float bx = u * ancho;
                float by = v * alto;
                float borde = Mathf.Max(Mathf.Abs(u) * 2f, Mathf.Abs(v) * 2f);
                if (borde > 0.85f)
                {
                    bx += Mathf.Sin(iy * 2.1f + semilla) * 0.032f;
                    by += Mathf.Cos(ix * 1.9f + semilla * 1.3f) * 0.026f;
                }
                return new Vector2(bx, by);
            }

            // Cara frontal (+Z) y trasera (-Z).
            int stride = cols + 1;
            int caraTam = stride * (filas + 1);
            for (int iz = 0; iz < 2; iz++)
            {
                float z = iz == 0 ? fondo * 0.5f : -fondo * 0.5f;
                for (int iy = 0; iy <= filas; iy++)
                    for (int ix = 0; ix <= cols; ix++)
                    {
                        Vector2 p = PuntoBorde(ix, iy);
                        verts.Add(new Vector3(p.x, p.y, z));
                    }
            }

            for (int iy = 0; iy < filas; iy++)
            {
                for (int ix = 0; ix < cols; ix++)
                {
                    int i0 = iy * stride + ix;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    // Frente (+Z)
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                    // Trasera (-Z)
                    int b0 = caraTam + i0, b1 = caraTam + i1, b2 = caraTam + i2, b3 = caraTam + i3;
                    tris.Add(b0); tris.Add(b2); tris.Add(b1);
                    tris.Add(b1); tris.Add(b2); tris.Add(b3);
                }
            }

            var mesh = new Mesh { name = nombreAsset, vertices = verts.ToArray(), triangles = tris.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return GuardarMallaM5(nombreAsset, mesh);
        }

        static List<Vector2> MuestrearCurva(Vector2[] control, int pasosPorTramo)
        {
            var salida = new List<Vector2>();
            if (control == null || control.Length < 2) return salida;
            for (int i = 0; i < control.Length - 1; i++)
            {
                Vector2 p0 = control[Mathf.Max(0, i - 1)];
                Vector2 p1 = control[i];
                Vector2 p2 = control[i + 1];
                Vector2 p3 = control[Mathf.Min(control.Length - 1, i + 2)];
                int lim = i == control.Length - 2 ? pasosPorTramo : pasosPorTramo - 1;
                for (int s = 0; s <= lim; s++)
                {
                    float t = (float)s / pasosPorTramo;
                    float t2 = t * t, t3 = t2 * t;
                    Vector2 p = 0.5f * (
                        2f * p1 +
                        (-p0 + p2) * t +
                        (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                        (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    salida.Add(p);
                }
            }
            return salida;
        }

        static Mesh GuardarMallaM5(string nombreAsset, Mesh nueva)
        {
            string ruta = CarpetaMallasM5 + nombreAsset + ".asset";
            var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!previa)
            {
                AssetDatabase.CreateAsset(nueva, ruta);
                return nueva;
            }
            EditorUtility.CopySerialized(nueva, previa);
            UnityEngine.Object.DestroyImmediate(nueva);
            EditorUtility.SetDirty(previa);
            return previa;
        }
    }
}
