using System.Collections.Generic;
using NUnit.Framework;
using PortSemblant.Edicion;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasMascaras
    {
        [Test]
        public void ExistenSeisMascarasConPartesSeparadas()
        {
            Assert.That(ConstruirMascaras.Nombres.Length, Is.EqualTo(ConstruirMascaras.Cantidad));
            for (int i = 0; i < ConstruirMascaras.Cantidad; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirMascaras.RutaPrefab(i));
                Assert.That(prefab, Is.Not.Null, $"Falta el prefab {ConstruirMascaras.Nombres[i]}");
                Assert.That(prefab.GetComponentsInChildren<MeshRenderer>(true).Length, Is.GreaterThanOrEqualTo(2),
                    $"{ConstruirMascaras.Nombres[i]} debe tener partes separadas.");
            }
        }

        [Test]
        public void CadaMascaraRespetaTriangulosYAltura()
        {
            var cabeza = new GameObject("CabezaPrueba");
            try
            {
                for (int i = 0; i < ConstruirMascaras.Cantidad; i++)
                {
                    GameObject instancia = ConstruirMascaras.Poner(cabeza.transform, i);
                    try
                    {
                        Assert.That(instancia.transform.parent, Is.EqualTo(cabeza.transform));
                        Assert.That(instancia.transform.localPosition, Is.EqualTo(Vector3.zero));
                        Assert.That(instancia.transform.localRotation, Is.EqualTo(Quaternion.identity));

                        int triangulos = 0;
                        foreach (MeshFilter mf in instancia.GetComponentsInChildren<MeshFilter>(true))
                        {
                            Assert.That(mf.sharedMesh, Is.Not.Null, $"{ConstruirMascaras.Nombres[i]} tiene una parte sin malla.");
                            triangulos += mf.sharedMesh.triangles.Length / 3;
                        }
                        Assert.That(triangulos, Is.GreaterThan(0).And.LessThanOrEqualTo(ConstruirMascaras.LimiteTriangulos),
                            $"{ConstruirMascaras.Nombres[i]} tiene {triangulos} triángulos (límite {ConstruirMascaras.LimiteTriangulos}).");

                        Renderer[] renderers = instancia.GetComponentsInChildren<Renderer>(true);
                        Bounds b = renderers[0].bounds;
                        for (int k = 1; k < renderers.Length; k++) b.Encapsulate(renderers[k].bounds);

                        Assert.That(b.size.y, Is.InRange(ConstruirMascaras.AlturaMinima, ConstruirMascaras.AlturaMaxima),
                            $"{ConstruirMascaras.Nombres[i]} mide {b.size.y:0.000} m de alto (esperado 0,3 a 0,6 m).");
                    }
                    finally
                    {
                        Object.DestroyImmediate(instancia);
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(cabeza);
            }
        }

        [Test]
        public void NingunaMascaraUsaElShaderImpreso()
        {
            for (int i = 0; i < ConstruirMascaras.Cantidad; i++)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConstruirMascaras.RutaPrefab(i));
                Assert.That(prefab, Is.Not.Null);

                var pigmentos = new HashSet<int>();
                foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0));
                    foreach (Material m in r.sharedMaterials)
                    {
                        Assert.That(m, Is.Not.Null, $"{ConstruirMascaras.Nombres[i]} tiene material nulo en {r.name}.");
                        Assert.That(m.shader.name, Is.Not.EqualTo("PortSemblant/Impreso"),
                            $"{ConstruirMascaras.Nombres[i]} no puede usar el shader impreso.");
                        Assert.That(m.shader.name, Is.EqualTo("PortSemblant/Grisalla"),
                            $"{ConstruirMascaras.Nombres[i]} debe usar PortSemblant/Grisalla.");
                        pigmentos.Add(Mathf.RoundToInt(m.GetFloat("_Pigmento")));
                    }
                }
                Assert.That(pigmentos.Count, Is.GreaterThanOrEqualTo(2),
                    $"{ConstruirMascaras.Nombres[i]} debe repartir más de un pigmento entre sus partes.");
            }
        }
    }
}
