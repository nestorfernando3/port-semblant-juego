using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Consulta si una posición del mundo está alcanzada por alguna zona de color activa o seca (fundida),
    /// con respaldo sobre los globales de shader (_PSZonas y _PSZona) cuando no hay instancias registradas.
    /// </summary>
    public static class SensorDeColor
    {
        static readonly int IdZonas = Shader.PropertyToID("_PSZonas");
        static readonly int IdZona = Shader.PropertyToID("_PSZona");
        static readonly List<Vector4> cache = new(ZonaDeColor.Maximo);

        /// <summary>
        /// Devuelve cierto cuando la mancha de pintura de alguna zona activa o ya seca alcanza esta posición.
        /// </summary>
        public static bool Alcanzado(Vector3 posicionMundo, out float margenDentro, float holgura = 0.25f)
        {
            if (ZonaDeColor.Activas > 0 || ZonaDeColor.Fundidas > 0)
                return ZonaDeColor.Alcanza(posicionMundo, out margenDentro, holgura);

            margenDentro = -100f;
            int total = Mathf.RoundToInt(Shader.GetGlobalFloat(IdZonas));
            if (total <= 0) return false;

            cache.Clear();
            Shader.GetGlobalVectorArray(IdZona, cache);
            int limite = Mathf.Min(total, cache.Count);
            for (int i = 0; i < limite; i++)
            {
                Vector4 z = cache[i];
                if (z.w <= 0.001f) continue;
                float dist = Vector3.Distance(posicionMundo, new Vector3(z.x, z.y, z.z));
                float dentro = z.w - dist + holgura;
                if (dentro > margenDentro) margenDentro = dentro;
            }
            return margenDentro >= 0f;
        }
    }
}
