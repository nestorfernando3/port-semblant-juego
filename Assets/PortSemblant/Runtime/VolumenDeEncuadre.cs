using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Volumen sin colisión que declara el espacio reservado por elementos que aparecen durante el encuadre
    /// (como las formas pintadas sobre un letrero) para que <see cref="SignoEncuadrable"/> nunca las corte.
    /// </summary>
    public sealed class VolumenDeEncuadre : MonoBehaviour
    {
        [SerializeField] Vector3 centroLocal;
        [SerializeField] Vector3 tamano = new(2.4f, 0.9f, 0.3f);

        public void Preparar(Vector3 tam, Vector3 centro = default)
        {
            tamano = tam;
            centroLocal = centro;
        }

        public Bounds ObtenerLimitesMundo()
        {
            Vector3 c = transform.TransformPoint(centroLocal);
            Vector3 e = tamano * 0.5f;
            Vector3 ax = transform.TransformVector(new Vector3(e.x, 0f, 0f));
            Vector3 ay = transform.TransformVector(new Vector3(0f, e.y, 0f));
            Vector3 az = transform.TransformVector(new Vector3(0f, 0f, e.z));
            Vector3 ext = new(
                Mathf.Abs(ax.x) + Mathf.Abs(ay.x) + Mathf.Abs(az.x),
                Mathf.Abs(ax.y) + Mathf.Abs(ay.y) + Mathf.Abs(az.y),
                Mathf.Abs(ax.z) + Mathf.Abs(ay.z) + Mathf.Abs(az.z));
            return new Bounds(c, ext * 2f);
        }
    }
}
