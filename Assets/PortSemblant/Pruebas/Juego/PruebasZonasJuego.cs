using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasZonasJuego
    {
        static readonly Color[] PaletaA = { new(0.87f, 0.25f, 0.17f), new(0.95f, 0.68f, 0.20f), new(0.05f, 0.50f, 0.54f), new(0.90f, 0.72f, 0.50f) };
        static readonly Color[] PaletaB = { new(0.16f, 0.24f, 0.52f), new(0.68f, 0.31f, 0.16f), new(0.86f, 0.81f, 0.70f), new(0.48f, 0.54f, 0.64f) };

        readonly List<GameObject> creados = new();

        [TearDown]
        public void Limpiar()
        {
            Time.captureFramerate = 0;
            foreach (GameObject go in creados)
            {
                if (!go) continue;
                var z = go.GetComponent<ZonaDeColor>();
                if (z) z.Retirar();
                UnityEngine.Object.Destroy(go);
            }
            creados.Clear();
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator DoceSignosSecanYSeFundenEnTiempoDeJuego()
        {
            Time.captureFramerate = 20;
            TecnicaDeColor[] tecnicas = (TecnicaDeColor[])Enum.GetValues(typeof(TecnicaDeColor));

            // Primera tanda de 6 signos con tiempos cortos: avanzan y secan en Update().
            for (int i = 0; i < 6; i++)
            {
                ZonaDeColor z = Crear(new Vector3(i * 8f, 1f, 0f), i % 2 == 0 ? PaletaA : PaletaB, tecnicas[i % tecnicas.Length]);
                z.Comenzar();
            }
            Assert.That(ZonaDeColor.Activas, Is.EqualTo(6));
            Assert.That(ZonaDeColor.Fundidas, Is.Zero);

            for (int f = 0; f < 30; f++) yield return null;

            Assert.That(ZonaDeColor.Activas, Is.Zero, "Las zonas secas debieron liberar sus plazas activas.");
            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(6));

            // Segunda tanda de 6 signos (total 12 > Maximo 8): todas entran y secan sin desbordar las 8 plazas.
            for (int i = 6; i < 12; i++)
            {
                ZonaDeColor z = Crear(new Vector3(i * 8f, 1f, 8f), i % 2 == 0 ? PaletaA : PaletaB, tecnicas[i % tecnicas.Length]);
                z.Comenzar();
            }
            Assert.That(ZonaDeColor.Activas, Is.EqualTo(6));
            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(6));

            for (int f = 0; f < 30; f++) yield return null;

            Assert.That(ZonaDeColor.Activas, Is.Zero);
            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(12));
            Assert.That(Shader.GetGlobalFloat("_PSZonasSecas"), Is.EqualTo(12f));

            // Un 13.º signo puede comenzar con holgura sobre los 12 fundidos.
            ZonaDeColor extra = Crear(new Vector3(-10f, 1f, 0f), PaletaA, TecnicaDeColor.Oleo);
            extra.Comenzar();
            Assert.That(ZonaDeColor.Activas, Is.EqualTo(1));
            Assert.That(ZonaDeColor.Fundidas, Is.EqualTo(12));
        }

        ZonaDeColor Crear(Vector3 pos, Color[] paleta, TecnicaDeColor tecnica)
        {
            var go = new GameObject("ZonaJuego_" + tecnica);
            go.transform.position = pos;
            creados.Add(go);
            var z = go.AddComponent<ZonaDeColor>();
            z.ConfigurarTiempos(0.6f, 0.4f);
            z.Preparar(null, Array.Empty<Renderer>(), paleta, 4.5f, tecnica);
            return z;
        }
    }
}
