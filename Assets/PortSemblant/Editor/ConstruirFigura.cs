using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Genera las mallas, los materiales y el prefab de la figura:
    /// velo doble esbelto y reactivo, círculo abierto que nunca se cierra,
    /// y un solo brazo continuo con piel (SkinnedMeshRenderer) de hombro a codo, muñeca, palma y dedos,
    /// más el hilo de tinta.
    /// </summary>
    public static class ConstruirFigura
    {
        const string Carpeta = "Assets/PortSemblant/Figura/";
        public const string RutaPrefab = Carpeta + "Figura.prefab";

        [MenuItem("Port-Semblant/Reconstruir figura")]
        public static GameObject Ejecutar()
        {
            Directory.CreateDirectory(Carpeta);
            AssetDatabase.Refresh();

            Material aguada = Material("Figura_Aguada", "PortSemblant/FiguraAguada");
            aguada.SetFloat("_DesvanecerBase", 1f);
            aguada.SetFloat("_Altura", 1.56f);
            aguada.SetFloat("_CantidadMancha", 0f);
            aguada.SetFloat("_CantidadManchas", 0f);
            EditorUtility.SetDirty(aguada);

            Material aguadaBrazo = Material("Figura_Brazo", "PortSemblant/FiguraAguada");
            aguadaBrazo.SetFloat("_DesvanecerBase", 0f);
            aguadaBrazo.SetFloat("_Altura", 1.56f);
            aguadaBrazo.SetFloat("_CantidadMancha", 0f);
            aguadaBrazo.SetFloat("_CantidadManchas", 0f);
            EditorUtility.SetDirty(aguadaBrazo);

            Material trazo = Material("Figura_Trazo", "PortSemblant/TrazoAbierto");
            Material tinta = Material("Figura_Hilo", "PortSemblant/HiloDeTinta");

            var raiz = new GameObject("Figura");
            var cc = raiz.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.28f; cc.center = new Vector3(0f, 0.92f, 0f); cc.stepOffset = 0.35f;

            Transform cuerpo = new GameObject("Cuerpo").transform;
            cuerpo.SetParent(raiz.transform, false);

            // Dos velos esbeltos y asimétricos dentro del presupuesto de 5000 triángulos totales.
            Renderer velo = Parte("Velo", cuerpo, Guardar(Tunica(0.30f, 0.23f, 0.12f, 5, 28, 28), "Velo"), aguada);
            Renderer nucleo = Parte("Núcleo", cuerpo, Guardar(Tunica(0.17f, 0.10f, 0.06f, 4, 20, 22), "Nucleo"), aguada);

            // Jerarquía de huesos del ÚNICO brazo (derecho): Hombro, Codo, Muñeca y Pulgar / Índice / Dedos.
            Transform hombro = new GameObject("Hombro").transform;
            hombro.SetParent(cuerpo, false);
            hombro.localPosition = new Vector3(0.095f, 1.36f, 0.01f);

            Transform codo = new GameObject("Codo").transform;
            codo.SetParent(hombro, false);
            codo.localPosition = new Vector3(0.020f, -0.29f, 0f);

            Transform muneca = new GameObject("Muneca").transform;
            muneca.SetParent(codo, false);
            muneca.localPosition = new Vector3(0f, -0.26f, 0.008f);

            Transform pulgar = new GameObject("Pulgar").transform;
            pulgar.SetParent(muneca, false);
            pulgar.localPosition = new Vector3(-0.024f, -0.036f, 0.008f);

            Transform indice = new GameObject("Indice").transform;
            indice.SetParent(muneca, false);
            indice.localPosition = new Vector3(-0.022f, -0.084f, 0.005f);

            Transform dedos = new GameObject("Dedos").transform;
            dedos.SetParent(muneca, false);
            dedos.localPosition = new Vector3(0.010f, -0.084f, 0.003f);

            // Una sola malla continua con piel que reúne brazo, codo, antebrazo, muñeca, palma y cinco dedos redondeados.
            Transform[] huesosBrazo = { hombro, codo, muneca, pulgar, indice, dedos };
            Mesh mallaBrazo = Guardar(BrazoYManoConPiel(huesosBrazo, cuerpo), "BrazoContinuo");
            var brazoGo = new GameObject("BrazoEtereo");
            brazoGo.transform.SetParent(cuerpo, false);
            var smrBrazo = brazoGo.AddComponent<SkinnedMeshRenderer>();
            smrBrazo.sharedMesh = mallaBrazo;
            smrBrazo.bones = huesosBrazo;
            smrBrazo.rootBone = hombro;
            smrBrazo.sharedMaterial = aguadaBrazo;
            smrBrazo.updateWhenOffscreen = true;
            smrBrazo.forceMatrixRecalculationPerRender = true;

            // Hilo de tinta: nace junto a la yema del índice de la mano articulada.
            var manoHilo = new GameObject("Hilo de tinta");
            manoHilo.transform.SetParent(muneca, false);
            manoHilo.transform.localPosition = new Vector3(-0.024f, -0.158f, 0.020f);
            var linea = manoHilo.AddComponent<LineRenderer>();
            linea.sharedMaterial = tinta;
            linea.widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.026f), new Keyframe(0.22f, 0.060f),
                new Keyframe(0.68f, 0.034f), new Keyframe(1f, 0.008f));
            linea.numCornerVertices = 4;
            linea.textureMode = LineTextureMode.Stretch;
            linea.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            manoHilo.AddComponent<HiloDeTinta>();

            // Círculo de pincel abierto: sin rostro ni espalda.
            var cabeza = new GameObject("Trazo abierto");
            cabeza.transform.SetParent(cuerpo, false);
            cabeza.transform.localPosition = new Vector3(0f, 1.74f, 0.02f);
            cabeza.transform.localScale = Vector3.one * 0.50f;
            cabeza.AddComponent<MeshFilter>().sharedMesh = Guardar(Cuadro(), "Cuadro");
            var rc = cabeza.AddComponent<MeshRenderer>();
            rc.sharedMaterial = trazo;
            rc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var eterea = raiz.AddComponent<FiguraEterea>();
            eterea.Preparar(cuerpo, new Renderer[] { velo, nucleo, smrBrazo }, rc);
            eterea.PrepararArticulacion(hombro, codo, muneca, pulgar, indice, dedos);
            raiz.AddComponent<MovimientoFigura>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
            UnityEngine.Object.DestroyImmediate(raiz);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        static Renderer Parte(string nombre, Transform padre, Mesh malla, Material m)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            go.AddComponent<MeshFilter>().sharedMesh = malla;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            return r;
        }

        /// <summary>
        /// Construye el brazo único completo (hombro disuelto dentro del velo, codo, antebrazo, muñeca,
        /// palma y cinco dedos redondeados) en una sola malla con piel y UV longitudinal para fundir el hombro.
        /// </summary>
        static Mesh BrazoYManoConPiel(Transform[] huesos, Transform espacioRaiz)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var pesos = new List<BoneWeight>();

            Vector3 pHom = espacioRaiz.InverseTransformPoint(huesos[0].position);
            Vector3 pCod = espacioRaiz.InverseTransformPoint(huesos[1].position);
            Vector3 pMun = espacioRaiz.InverseTransformPoint(huesos[2].position);

            // 1. Brazo continuo desde dentro del velo (t=0, uv.y=0 disuelto) hasta los nudillos de la palma (t=1).
            AnadirTuboConPiel(verts, norms, uvs, tris, pesos, 14, 28, (u, t) =>
            {
                float ang = u * Mathf.PI * 2f;
                Vector3 centro;
                float rx, rz;
                if (t < 0.44f)
                {
                    float s = t / 0.44f;
                    // Arranca suave y ancho dentro del velo sin tapa ni borde cerrado; uv.y lo disuelve en bruma.
                    centro = Vector3.Lerp(pHom + new Vector3(-0.060f, 0.024f, 0f), pCod, s);
                    float r = Mathf.Lerp(0.052f, 0.030f, s);
                    rx = r; rz = r * 0.90f;
                }
                else if (t < 0.84f)
                {
                    float s = (t - 0.44f) / 0.40f;
                    centro = Vector3.Lerp(pCod, pMun, s);
                    float r = Mathf.Lerp(0.030f, 0.0185f, s);
                    rx = r; rz = r * 0.86f;
                }
                else
                {
                    float s = (t - 0.84f) / 0.16f;
                    // Palma anatómica: se ensancha desde la muñeca hasta los nudillos y cierra redondeada sin picos.
                    float cierre = s > 0.86f ? Mathf.Cos(((s - 0.86f) / 0.14f) * Mathf.PI * 0.5f) : 1f;
                    centro = pMun + new Vector3(0.002f * s, -s * 0.094f, s * s * 0.007f);
                    rx = Mathf.Lerp(0.0185f, 0.039f, Mathf.SmoothStep(0f, 1f, Mathf.Min(s * 1.18f, 1f))) * Mathf.Max(cierre, 0.16f);
                    rz = Mathf.Lerp(0.0155f, 0.0115f, s) * Mathf.Max(cierre, 0.20f);
                }
                return centro + new Vector3(Mathf.Cos(ang) * rx, 0f, Mathf.Sin(ang) * rz);
            }, t =>
            {
                if (t < 0.34f) return Peso(0, 1f);
                if (t < 0.54f) return Peso(0, 1f - Mathf.SmoothStep(0f, 1f, (t - 0.34f) / 0.20f), 1);
                if (t < 0.74f) return Peso(1, 1f);
                if (t < 0.86f) return Peso(1, 1f - Mathf.SmoothStep(0f, 1f, (t - 0.74f) / 0.12f), 2);
                return Peso(2, 1f);
            }, t => t);

            // 2. Pulgar redondeado (hueso 3 fundido suavemente con muñeca 2 a lo largo de la base).
            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(-0.012f, -0.026f, 0.004f), // nace dentro de la palma para que no se vea suelto
                new Vector3(-0.046f, -0.060f, 0.018f),
                new Vector3(-0.004f, 0f, 0.010f),
                0.0132f, 0.0074f, 3);

            // 3. Cuatro dedos esculpidos con yema redondeada (índice en hueso 4; medio, anular y meñique en hueso 5).
            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(-0.024f, -0.075f, 0.004f),
                new Vector3(-0.006f, -0.088f, 0.013f),
                new Vector3(0f, 0f, 0.012f),
                0.0090f, 0.0064f, 4);

            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(-0.006f, -0.078f, 0.003f),
                new Vector3(-0.001f, -0.096f, 0.014f),
                new Vector3(0f, 0f, 0.014f),
                0.0092f, 0.0066f, 5);

            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(0.013f, -0.075f, 0.002f),
                new Vector3(0.004f, -0.087f, 0.013f),
                new Vector3(0f, 0f, 0.013f),
                0.0085f, 0.0060f, 5);

            AnadirDedo(verts, norms, uvs, tris, pesos,
                pMun + new Vector3(0.028f, -0.069f, 0.001f),
                new Vector3(0.010f, -0.070f, 0.011f),
                new Vector3(0f, 0f, 0.011f),
                0.0074f, 0.0054f, 5);

            var m = new Mesh
            {
                name = "BrazoContinuo",
                vertices = verts.ToArray(),
                normals = norms.ToArray(),
                uv = uvs.ToArray(),
                triangles = tris.ToArray(),
                boneWeights = pesos.ToArray(),
            };
            var bind = new Matrix4x4[huesos.Length];
            for (int i = 0; i < huesos.Length; i++)
                bind[i] = huesos[i].worldToLocalMatrix * espacioRaiz.localToWorldMatrix;
            m.bindposes = bind;
            m.RecalculateBounds();
            Bounds lim = m.bounds; lim.Expand(1.4f); m.bounds = lim;
            return m;
        }

        /// <summary>
        /// Esculpe un dedo cilíndrico suavemente curvado con yema semiesférica (nunca en pico)
        /// y transición larga de pesos entre la muñeca (hueso 2) y el hueso del dedo.
        /// </summary>
        static void AnadirDedo(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, List<BoneWeight> pesos,
            Vector3 origen, Vector3 desplazamiento, Vector3 arco, float radioBase, float radioPunta, int huesoDedo)
        {
            Vector3 dir = desplazamiento.normalized;
            Vector3 ejeX = Vector3.Cross(Vector3.forward, dir);
            if (ejeX.sqrMagnitude < 0.001f) ejeX = Vector3.right;
            ejeX.Normalize();
            Vector3 ejeZ = Vector3.Cross(dir, ejeX).normalized;

            AnadirTuboConPiel(verts, norms, uvs, tris, pesos, 8, 10, (u, t) =>
            {
                float ang = u * Mathf.PI * 2f;
                // Yema redondeada en los últimos dos anillos para que nunca acabe en aguja ni pico.
                float yema = t > 0.84f ? Mathf.Cos(((t - 0.84f) / 0.16f) * Mathf.PI * 0.48f) : 1f;
                float r = Mathf.Lerp(radioBase, radioPunta, t) * Mathf.Max(yema, 0.10f);
                Vector3 c = origen + desplazamiento * t + arco * (t * t);
                return c + ejeX * (Mathf.Cos(ang) * r) + ejeZ * (Mathf.Sin(ang) * r * 0.88f);
            }, t =>
            {
                float wDedo = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.48f));
                return Peso(2, 1f - wDedo, huesoDedo);
            }, t => Mathf.Lerp(0.90f, 1f, t));
        }

        static BoneWeight Peso(int b0, float w0, int b1 = 0)
        {
            w0 = Mathf.Clamp01(w0);
            return new BoneWeight { boneIndex0 = b0, weight0 = w0, boneIndex1 = b1, weight1 = 1f - w0 };
        }

        static void AnadirTuboConPiel(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris, List<BoneWeight> pesos,
            int lados, int anillos, Func<float, float, Vector3> forma, Func<float, BoneWeight> pesoFn, Func<float, float> uvYFn)
        {
            Mesh sub = Tubo("Sub", lados, anillos, forma);
            int baseV = verts.Count;
            verts.AddRange(sub.vertices);
            norms.AddRange(sub.normals);
            foreach (int idx in sub.triangles) tris.Add(baseV + idx);
            for (int j = 0; j <= anillos; j++)
            {
                float t = (float)j / anillos;
                BoneWeight bw = pesoFn(t);
                float vy = uvYFn(t);
                for (int i = 0; i <= lados; i++)
                {
                    pesos.Add(bw);
                    uvs.Add(new Vector2((float)i / lados, vy));
                }
            }
            UnityEngine.Object.DestroyImmediate(sub);
        }

        /// <summary>Velo esbelto y asimétrico: se afina suavemente hacia arriba y cae con pliegues orgánicos.</summary>
        static Mesh Tunica(float radioBajo, float cola, float pliegue, int pliegues, int lados, int anillos)
        {
            var perfil = new AnimationCurve(
                new Keyframe(0f, radioBajo),
                new Keyframe(0.28f, radioBajo * 0.68f),
                new Keyframe(0.60f, radioBajo * 0.45f),
                new Keyframe(0.82f, 0.145f),
                new Keyframe(0.93f, 0.095f),
                new Keyframe(1f, 0.026f));
            return Tubo("Tunica", lados, anillos, (u, t) =>
            {
                float a = u * Mathf.PI * 2f;
                float abajo = 1f - t;
                float onda = 1f + Mathf.Sin(a * pliegues + t * 2.8f) * pliegue * abajo + Mathf.Sin(a * 3f - t * 3.6f) * 0.06f * abajo;
                float r = perfil.Evaluate(t) * onda;
                float x = Mathf.Sin(a) * r + Mathf.Sin(t * 2.8f - 0.5f) * 0.025f * abajo;
                float z = Mathf.Cos(a) * r * 0.84f - cola * abajo * abajo;
                return new Vector3(x, t * 1.56f, z);
            });
        }

        static Mesh Tubo(string nombre, int lados, int anillos, Func<float, float, Vector3> forma)
        {
            var v = new Vector3[(lados + 1) * (anillos + 1)];
            var tri = new int[lados * anillos * 6];
            for (int j = 0, k = 0; j <= anillos; j++)
                for (int i = 0; i <= lados; i++, k++)
                    v[k] = forma((float)i / lados, (float)j / anillos);
            for (int j = 0, q = 0; j < anillos; j++)
                for (int i = 0; i < lados; i++)
                {
                    int a = j * (lados + 1) + i, b = a + lados + 1;
                    tri[q++] = a; tri[q++] = a + 1; tri[q++] = b;
                    tri[q++] = a + 1; tri[q++] = b + 1; tri[q++] = b;
                }
            var m = new Mesh { name = nombre, vertices = v, triangles = tri };
            m.RecalculateNormals();
            Vector3[] n = m.normals;
            for (int j = 0; j <= anillos; j++)
            {
                int a = j * (lados + 1), b = a + lados;
                n[a] = n[b] = (n[a] + n[b]).normalized;
            }
            m.normals = n;
            int medio = anillos / 2 * (lados + 1);
            Vector3 centro = Vector3.zero;
            for (int i = 0; i < lados; i++) centro += v[medio + i];
            if (Vector3.Dot(n[medio], v[medio] - centro / lados) < 0f)
            {
                Array.Reverse(tri);
                m.triangles = tri;
                for (int i = 0; i < n.Length; i++) n[i] = -n[i];
                m.normals = n;
            }
            m.RecalculateBounds();
            Bounds limites = m.bounds; limites.Expand(1.2f); m.bounds = limites;
            return m;
        }

        static Mesh Cuadro() => new()
        {
            name = "Cuadro",
            vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
            triangles = new[] { 0, 2, 1, 1, 2, 3 },
            bounds = new Bounds(Vector3.zero, Vector3.one * 1.5f),
        };

        static Mesh Guardar(Mesh m, string nombre)
        {
            string ruta = Carpeta + nombre + ".asset";
            var previa = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (!previa) { AssetDatabase.CreateAsset(m, ruta); return m; }
            // Limpia explícitamente la malla previa para evitar desajustes de búfer cuando cambia el número de vértices.
            previa.Clear();
            previa.name = m.name;
            previa.vertices = m.vertices;
            previa.normals = m.normals;
            if (m.uv != null && m.uv.Length == m.vertexCount) previa.uv = m.uv;
            previa.triangles = m.triangles;
            if (m.boneWeights != null && m.boneWeights.Length == m.vertexCount) previa.boneWeights = m.boneWeights;
            if (m.bindposes != null && m.bindposes.Length > 0) previa.bindposes = m.bindposes;
            previa.bounds = m.bounds;
            EditorUtility.SetDirty(previa);
            UnityEngine.Object.DestroyImmediate(m);
            return previa;
        }

        static Material Material(string nombre, string shader)
        {
            string ruta = Carpeta + nombre + ".mat";
            Shader s = Shader.Find(shader);
            if (!s) throw new InvalidOperationException("Falta el shader " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, ruta); }
            m.shader = s;
            return m;
        }
    }
}
