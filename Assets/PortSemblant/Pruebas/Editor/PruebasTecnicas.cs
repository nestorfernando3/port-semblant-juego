using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasTecnicas
    {
        static readonly Color[] PaletaA = { new(0.87f, 0.25f, 0.17f), new(0.95f, 0.68f, 0.20f), new(0.05f, 0.50f, 0.54f), new(0.90f, 0.72f, 0.50f) };
        static readonly Color[] PaletaB = { new(0.16f, 0.24f, 0.52f), new(0.68f, 0.31f, 0.16f), new(0.86f, 0.81f, 0.70f), new(0.48f, 0.54f, 0.64f) };

        readonly List<GameObject> creados = new();

        [TearDown]
        public void Limpiar()
        {
            foreach (GameObject go in creados)
            {
                if (!go) continue;
                var z = go.GetComponent<ZonaDeColor>();
                if (z) z.Retirar();
                UnityEngine.Object.DestroyImmediate(go);
            }
            creados.Clear();
            Assert.That(ZonaDeColor.Activas, Is.Zero);
            Assert.That(ZonaDeColor.Fundidas, Is.Zero);
        }

        [TestCase(TecnicaDeColor.Acuarela)]
        [TestCase(TecnicaDeColor.AcuarelaConTintaCorrida)]
        [TestCase(TecnicaDeColor.Acrilico)]
        [TestCase(TecnicaDeColor.AcrilicoDenso)]
        [TestCase(TecnicaDeColor.Oleo)]
        public void CadaTecnicaSubeSuCodigoAlShader(TecnicaDeColor tecnica)
        {
            ZonaDeColor z = CrearZona(Vector3.zero, PaletaA, 5f, tecnica);
            z.Fijar(2f);

            Assert.That(z.Tecnica, Is.EqualTo(tecnica));
            Assert.That(ZonaDeColor.Activas, Is.EqualTo(1));
            Assert.That(ZonaDeColor.Fundidas, Is.Zero);

            Vector4[] estados = Shader.GetGlobalVectorArray("_PSZonaEstado");
            Assert.That(estados[0].y, Is.EqualTo((float)tecnica).Within(0.001f));
            Assert.That(Shader.GetGlobalFloat("_PSTieneTintaCorrida"), Is.EqualTo(tecnica == TecnicaDeColor.AcuarelaConTintaCorrida ? 1f : 0f));
            Assert.That(Shader.GetGlobalFloat("_PSTieneOtrasTecnicas"), Is.EqualTo(tecnica != TecnicaDeColor.Acuarela ? 1f : 0f));
        }

        [Test]
        public void PrepararDeCuatroArgumentosConservaAcuarelaPorDefecto()
        {
            var go = new GameObject("ZonaPorDefecto");
            creados.Add(go);
            var z = go.AddComponent<ZonaDeColor>();
            z.Preparar(null, Array.Empty<Renderer>(), PaletaA, 5f);
            z.Fijar(1f);

            Assert.That(z.Tecnica, Is.EqualTo(TecnicaDeColor.Acuarela));
            Assert.That(Shader.GetGlobalFloat("_PSTieneOtrasTecnicas"), Is.Zero);
            Assert.That(Shader.GetGlobalFloat("_PSTieneTintaCorrida"), Is.Zero);
        }

        [Test]
        public void ZonaSecaSeFundeYLiberaSuPlazaActiva()
        {
            ZonaDeColor z = CrearZona(new Vector3(4f, 1f, 2f), PaletaA, 6f, TecnicaDeColor.Acrilico);
            z.Fijar(2f);
            Assert.That(ZonaDeColor.Activas, Is.EqualTo(1));
            Assert.That(ZonaDeColor.Fundidas, Is.Zero);

            z.Fijar(z.Total);
            Assert.That(z.Seca, Is.True);
            Assert.That(ZonaDeColor.Activas, Is.Zero);
            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(1));
            Assert.That(Shader.GetGlobalFloat("_PSZonas"), Is.Zero);
            Assert.That(Shader.GetGlobalFloat("_PSZonasSecas"), Is.EqualTo(1f));
            Assert.That(Shader.GetGlobalTexture("_PSMapaSeco"), Is.Not.Null);
            Assert.That(Shader.GetGlobalTexture("_PSDatosSecos"), Is.Not.Null);

            // Relectura o rebobinado devuelve la zona a las plazas activas sin duplicarla.
            z.Fijar(1.5f);
            Assert.That(ZonaDeColor.Activas, Is.EqualTo(1));
            Assert.That(ZonaDeColor.Fundidas, Is.Zero);
        }

        [Test]
        public void MasDeOchoZonasRehechasConvivenSinAgotarPlazasActivas()
        {
            TecnicaDeColor[] todas = (TecnicaDeColor[])Enum.GetValues(typeof(TecnicaDeColor));
            for (int i = 0; i < 12; i++)
            {
                Color[] pal = i % 2 == 0 ? PaletaA : PaletaB;
                ZonaDeColor z = CrearZona(new Vector3(i * 7f, 1f, (i % 3) * 6f), pal, 4.5f, todas[i % todas.Length]);
                z.Fijar(z.Total);
            }

            Assert.That(ZonaDeColor.Activas, Is.Zero);
            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(12));
            Assert.That(Shader.GetGlobalFloat("_PSZonasSecas"), Is.EqualTo(12f));

            // Dos signos adicionales pueden expandirse a la vez sobre las 12 zonas ya secas.
            ZonaDeColor a = CrearZona(new Vector3(-12f, 1f, 0f), PaletaA, 5f, TecnicaDeColor.Oleo);
            ZonaDeColor b = CrearZona(new Vector3(-24f, 1f, 0f), PaletaB, 5f, TecnicaDeColor.AcuarelaConTintaCorrida);
            a.Fijar(2f);
            b.Fijar(3f);

            Assert.That(ZonaDeColor.Activas, Is.EqualTo(2));
            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(12));
            Assert.That(Shader.GetGlobalFloat("_PSZonas"), Is.EqualTo(2f));
            Assert.That(Shader.GetGlobalFloat("_PSZonasSecas"), Is.EqualTo(12f));
            Assert.That(Shader.GetGlobalFloat("_PSTieneTintaCorrida"), Is.EqualTo(1f));
        }

        [Test]
        public void ZonaEnvueltaPorOtraIdenticaSeCompactaEnGpu()
        {
            ZonaDeColor chica = CrearZona(new Vector3(0f, 1f, 0f), PaletaA, 3f, TecnicaDeColor.Acrilico);
            ZonaDeColor grande = CrearZona(new Vector3(0.5f, 1f, 0f), PaletaA, 7f, TecnicaDeColor.Acrilico);
            chica.Fijar(chica.Total);
            grande.Fijar(grande.Total);

            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(2));
            Assert.That(ZonaDeColor.FundidasEnGpu, Is.EqualTo(1));
            Assert.That(Shader.GetGlobalFloat("_PSZonasSecas"), Is.EqualTo(1f));

            // Al retirar la mayor, la menor vuelve a subir automáticamente.
            grande.Retirar();
            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(1));
            Assert.That(ZonaDeColor.FundidasEnGpu, Is.EqualTo(1));
        }

        [Test]
        public void TodasLasTecnicasSeDistinguenDelImpresoEnEscalaDeGrises()
        {
            EstiloGrisalla aguada = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Aguada.asset");
            EstiloGrisalla empaste = AssetDatabase.LoadAssetAtPath<EstiloGrisalla>("Assets/PortSemblant/Settings/Grisalla_Empaste.asset");
            Assert.That(aguada, Is.Not.Null);
            Assert.That(empaste, Is.Not.Null);

            var raiz = new GameObject("PruebaGrises");
            creados.Add(raiz);

            var luzGo = new GameObject("LuzPrueba");
            luzGo.transform.SetParent(raiz.transform);
            var luz = luzGo.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 2.5f;
            luzGo.transform.rotation = Quaternion.Euler(26f, 45f, 0f);

            Vector3 basePrueba = new(0f, 500f, 0f);
            var camGo = new GameObject("CamPrueba");
            camGo.transform.SetParent(raiz.transform);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.gray;
            cam.fieldOfView = 40f;
            cam.farClipPlane = 20f;
            camGo.transform.position = basePrueba + new Vector3(0f, 1.5f, -5.2f);
            camGo.transform.LookAt(basePrueba + new Vector3(0f, 1.5f, 0f));

            var muroMat = new Material(Shader.Find("PortSemblant/Grisalla"));
            muroMat.SetFloat("_Valor", 0.70f);
            muroMat.SetFloat("_Pigmento", 0f);
            var impresoMat = new Material(Shader.Find("PortSemblant/Impreso"));
            impresoMat.SetColor("_Color", new Color(0.87f, 0.25f, 0.17f));

            GameObject muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.transform.SetParent(raiz.transform);
            muro.transform.position = basePrueba + new Vector3(0f, 1.5f, 0f);
            muro.transform.localScale = new Vector3(6f, 4f, 0.2f);
            muro.GetComponent<Renderer>().sharedMaterial = muroMat;

            var destino = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32);
            var lectura = new Texture2D(256, 256, TextureFormat.RGB24, false);
            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            bool prevFog = RenderSettings.fog;
            FogMode prevFogMode = RenderSettings.fogMode;
            float prevFogStart = RenderSettings.fogStartDistance, prevFogEnd = RenderSettings.fogEndDistance;
            ShaderUtil.allowAsyncCompilation = false;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 360f;
            try
            {
                cam.targetTexture = destino;
                aguada.Aplicar();
                cam.Render(); // descarta primer fotograma tras crear recursos

                // 1. Color impreso: variación nula en escala de grises.
                muro.GetComponent<Renderer>().sharedMaterial = impresoMat;
                float desvImpreso = DesviacionLuminancia(cam, destino, lectura);
                Assert.That(desvImpreso, Is.LessThan(0.5f), "El color impreso debe ser plano en escala de grises.");

                // 2. Cada técnica pintada muestra textura y variación claras en escala de grises.
                muro.GetComponent<Renderer>().sharedMaterial = muroMat;
                ZonaDeColor zona = CrearZona(basePrueba + new Vector3(-1.2f, 1.5f, -0.2f), PaletaA, 4.5f, TecnicaDeColor.Acuarela);
                foreach (TecnicaDeColor tec in Enum.GetValues(typeof(TecnicaDeColor)))
                {
                    (tec == TecnicaDeColor.Oleo ? empaste : aguada).Aplicar();
                    zona.Tecnica = tec;
                    zona.Fijar(4.5f);
                    float desv = DesviacionLuminancia(cam, destino, lectura);
                    Assert.That(desv, Is.GreaterThan(3.0f), $"La técnica {tec} no se distingue del impreso en grises (desv={desv:0.00}).");
                }
                zona.Retirar();
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = prevAsync;
                RenderSettings.fog = prevFog;
                RenderSettings.fogMode = prevFogMode;
                RenderSettings.fogStartDistance = prevFogStart;
                RenderSettings.fogEndDistance = prevFogEnd;
                aguada.Aplicar();
                cam.targetTexture = null;
                RenderTexture.active = null;
                UnityEngine.Object.DestroyImmediate(lectura);
                destino.Release();
                UnityEngine.Object.DestroyImmediate(destino);
                UnityEngine.Object.DestroyImmediate(muroMat);
                UnityEngine.Object.DestroyImmediate(impresoMat);
            }
        }

        static float DesviacionLuminancia(Camera cam, RenderTexture destino, Texture2D lectura)
        {
            cam.Render();
            RenderTexture.active = destino;
            lectura.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
            RenderTexture.active = null;
            Color[] pix = lectura.GetPixels(48, 48, 160, 160);
            double suma = 0, suma2 = 0;
            for (int i = 0; i < pix.Length; i++)
            {
                double l = (0.2126 * pix[i].r + 0.7152 * pix[i].g + 0.0722 * pix[i].b) * 255.0;
                suma += l;
                suma2 += l * l;
            }
            double media = suma / pix.Length;
            return (float)Math.Sqrt(Math.Max(0.0, suma2 / pix.Length - media * media));
        }

        ZonaDeColor CrearZona(Vector3 pos, Color[] paleta, float alcance, TecnicaDeColor tecnica)
        {
            var go = new GameObject("ZonaPrueba_" + tecnica);
            go.transform.position = pos;
            creados.Add(go);
            var z = go.AddComponent<ZonaDeColor>();
            z.Preparar(null, Array.Empty<Renderer>(), paleta, alcance, tecnica);
            return z;
        }
    }
}
