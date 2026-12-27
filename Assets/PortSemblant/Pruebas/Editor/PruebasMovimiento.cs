using NUnit.Framework;
using UnityEngine;

namespace PortSemblant.Pruebas
{
    public sealed class PruebasMovimiento
    {
        [Test]
        public void AvanzarSigueElGiroDeLaCamara()
        {
            Vector3 d = MovimientoFigura.DireccionEnMundo(Vector2.up, 90f);
            Assert.That(Vector3.Distance(d, Vector3.right), Is.LessThan(0.001f));
        }

        [Test]
        public void LaDiagonalNoEsMasRapida()
        {
            Assert.That(MovimientoFigura.DireccionEnMundo(Vector2.one, 0f).magnitude, Is.EqualTo(1f).Within(0.001f));
        }
    }
}
