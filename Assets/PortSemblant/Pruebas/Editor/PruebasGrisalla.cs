using System.Linq;
using NUnit.Framework;
using PortSemblant.Edicion;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasGrisalla
    {
        static readonly string[] Shaders =
        {
            "PortSemblant/Grisalla", "PortSemblant/Impreso", "PortSemblant/CieloGrisalla", "Hidden/PortSemblant/PasadaDeTinta",
            "PortSemblant/FiguraAguada", "PortSemblant/TrazoAbierto", "PortSemblant/HiloDeTinta",
            "PortSemblant/LineaDeVinculo", "PortSemblant/MarcaDeTinta",
            "PortSemblant/FormaPintada", "PortSemblant/ImpresoTextura",
        };

        [TestCaseSource(nameof(Shaders))]
        public void ElShaderCompila(string nombre)
        {
            Shader s = Shader.Find(nombre);
            Assert.That(s, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(s), Is.False);
        }

        [Test]
        public void CadaVarianteCambiaElEstilo()
        {
            var bandas = ConstruirGrisalla.Nombres.Select(n =>
            {
                AssetDatabase.LoadAssetAtPath<EstiloGrisalla>($"Assets/PortSemblant/Settings/Grisalla_{n}.asset").Aplicar();
                Assert.That(Shader.GetGlobalTexture("_PSPigmento"), Is.Not.Null);
                return Shader.GetGlobalVector("_PSPincel");
            });
            Assert.That(bandas.Distinct().Count(), Is.EqualTo(ConstruirGrisalla.Nombres.Length));
        }
    }
}
