using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PortSemblant.Edicion;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Pruebas
{
    /// <summary>Comprueba los requisitos técnicos de todos los prefabs generados por ConstruirModelos.</summary>
    public sealed class PruebasModelos
    {
        static IEnumerable<ConstruirModelos.Ficha> Piezas() => ConstruirModelos.Catalogo;

        [TestCaseSource(nameof(Piezas))]
        public void ElPrefabCumpleEscalaPresupuestoMaterialesYNormales(ConstruirModelos.Ficha ficha)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
            Assert.That(prefab, Is.Not.Null, $"Falta el prefab {ficha.RutaPrefab}.");

            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                Assert.That(Vector3.Distance(t.localScale, Vector3.one), Is.LessThan(0.001f), $"{ficha.Nombre}/{t.name} no tiene escala 1.");

            MeshFilter[] filtros = prefab.GetComponentsInChildren<MeshFilter>(true);
            Assert.That(filtros.Length, Is.GreaterThan(0), $"{ficha.Nombre} no contiene mallas.");

            int totalTriangulos = 0;
            foreach (MeshFilter mf in filtros)
            {
                Mesh malla = mf.sharedMesh;
                Assert.That(malla, Is.Not.Null, $"{ficha.Nombre}/{mf.name} tiene malla nula.");
                Assert.That(malla.vertexCount, Is.GreaterThan(0), $"{ficha.Nombre} no tiene vértices.");
                Assert.That(malla.normals.Length, Is.EqualTo(malla.vertexCount), $"{ficha.Nombre} tiene mallas sin normales.");
                Assert.That(malla.normals.All(n => n.sqrMagnitude > 0.5f), Is.True, $"{ficha.Nombre} tiene normales nulas o degeneradas.");
                Assert.That(malla.bounds.min.y, Is.GreaterThanOrEqualTo(-0.02f), $"{ficha.Nombre} se hunde por debajo del suelo.");
                totalTriangulos += malla.triangles.Length / 3;
            }

            Assert.That(totalTriangulos, Is.GreaterThan(0).And.LessThanOrEqualTo(ficha.MaxTriangulos),
                $"{ficha.Nombre} tiene {totalTriangulos} triángulos (presupuesto: {ficha.MaxTriangulos}).");

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.GreaterThan(0), $"{ficha.Nombre} no tiene MeshRenderer.");
            foreach (Renderer r in renderers)
            {
                Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0), $"{ficha.Nombre} no tiene materiales.");
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.That(m, Is.Not.Null, $"{ficha.Nombre} tiene una ranura de material vacía.");
                    Assert.That(m.shader.name, Is.EqualTo(ConstruirModelos.ShaderGrisalla),
                        $"{ficha.Nombre} usa {m.shader.name} en lugar de {ConstruirModelos.ShaderGrisalla}.");
                }
            }

            // Ningún prefab debe usar MeshCollider: solo cajas simples cuando proceda.
            Assert.That(prefab.GetComponentsInChildren<MeshCollider>(true), Is.Empty, $"{ficha.Nombre} usa MeshCollider.");
        }

        [Test]
        public void ElMuestrarioExisteYNoEstaEnLaCompilacion()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ConstruirModelos.RutaMuestrario), Is.Not.Null,
                "Falta la escena Escenas/Muestrario.unity.");
            Assert.That(EditorBuildSettings.scenes.Any(s => s.path == ConstruirModelos.RutaMuestrario), Is.False,
                "Muestrario.unity no debe estar en EditorBuildSettings.");
        }

        [Test]
        public void LosPuestosMiranHaciaMasZComoConstruirEscenas()
        {
            foreach (ConstruirModelos.Ficha ficha in ConstruirModelos.Catalogo.Where(f => f.Grupo == "Puestos"))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ficha.RutaPrefab);
                Mesh malla = prefab.GetComponentInChildren<MeshFilter>(true).sharedMesh;
                // En ConstruirEscenas el toldo va de z = -0.7 a +1.7 (centro en +Z).
                Assert.That(malla.bounds.center.z, Is.GreaterThan(0.2f), $"{ficha.Nombre} no mira hacia +Z.");
            }
        }
    }
}
