using UnityEngine;

namespace PortSemblant.Juego
{
    /// <summary>
    /// La grisalla saca el tono, el grano y la identidad de tinta de cada objeto de su posición.
    /// Lo que se mueve debe conservar la de partida; si no, cambia de tono en cada fotograma.
    /// </summary>
    public static class OrigenEstable
    {
        static readonly int IdOrigenFijo = Shader.PropertyToID("_OrigenFijo");

        public static void Fijar(GameObject raiz)
        {
            var bloque = new MaterialPropertyBlock();
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.sharedMaterial || !r.sharedMaterial.HasProperty(IdOrigenFijo) || EstaFijado(r)) continue;
                Vector3 p = r.transform.position;
                r.GetPropertyBlock(bloque);
                bloque.SetVector(IdOrigenFijo, new Vector4(p.x, p.y, p.z, 1f));
                r.SetPropertyBlock(bloque);
            }
        }

        public static bool EstaFijado(Renderer r)
        {
            var bloque = new MaterialPropertyBlock();
            r.GetPropertyBlock(bloque);
            return bloque.GetVector(IdOrigenFijo).w > 0.5f;
        }
    }
}
