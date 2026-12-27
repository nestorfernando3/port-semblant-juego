using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Rotaciones incrementales en espacio de la raíz del personaje (+X derecha, +Y arriba, +Z frente).
    /// Independiza la animación de los ejes internos de los huesos exportados por Blender.
    /// </summary>
    public struct PoseArticulada
    {
        public Vector3 DesplazamientoCadera;
        public Vector3 Cadera, Columna, Pecho, Cuello, Cabeza;
        public Vector3 HombroD, BrazoD, AntebrazoD, ManoD;
        public Vector3 HombroI, BrazoI, AntebrazoI, ManoI;
        public Vector3 MusloD, PiernaD, PieD;
        public Vector3 MusloI, PiernaI, PieI;
        public Vector3 ObjetoD, ObjetoI, Pelo, Faldilla;

        /// <summary>
        /// Mezcla dos poses por cadenas: las manos arrancan primero, siguen los brazos y al final el cuerpo entero.
        /// </summary>
        public static PoseArticulada MezclarPorCadena(in PoseArticulada a, in PoseArticulada b, float manos, float brazos, float cuerpo)
        {
            return new PoseArticulada
            {
                DesplazamientoCadera = Vector3.Lerp(a.DesplazamientoCadera, b.DesplazamientoCadera, cuerpo),
                Cadera = Vector3.Lerp(a.Cadera, b.Cadera, cuerpo),
                Columna = Vector3.Lerp(a.Columna, b.Columna, cuerpo),
                Pecho = Vector3.Lerp(a.Pecho, b.Pecho, cuerpo),
                Cuello = Vector3.Lerp(a.Cuello, b.Cuello, cuerpo),
                Cabeza = Vector3.Lerp(a.Cabeza, b.Cabeza, cuerpo),
                MusloD = Vector3.Lerp(a.MusloD, b.MusloD, cuerpo),
                PiernaD = Vector3.Lerp(a.PiernaD, b.PiernaD, cuerpo),
                PieD = Vector3.Lerp(a.PieD, b.PieD, cuerpo),
                MusloI = Vector3.Lerp(a.MusloI, b.MusloI, cuerpo),
                PiernaI = Vector3.Lerp(a.PiernaI, b.PiernaI, cuerpo),
                PieI = Vector3.Lerp(a.PieI, b.PieI, cuerpo),
                Pelo = Vector3.Lerp(a.Pelo, b.Pelo, cuerpo),
                Faldilla = Vector3.Lerp(a.Faldilla, b.Faldilla, cuerpo),

                HombroD = Vector3.Lerp(a.HombroD, b.HombroD, brazos),
                BrazoD = Vector3.Lerp(a.BrazoD, b.BrazoD, brazos),
                AntebrazoD = Vector3.Lerp(a.AntebrazoD, b.AntebrazoD, brazos),
                HombroI = Vector3.Lerp(a.HombroI, b.HombroI, brazos),
                BrazoI = Vector3.Lerp(a.BrazoI, b.BrazoI, brazos),
                AntebrazoI = Vector3.Lerp(a.AntebrazoI, b.AntebrazoI, brazos),

                ManoD = Vector3.Lerp(a.ManoD, b.ManoD, manos),
                ManoI = Vector3.Lerp(a.ManoI, b.ManoI, manos),
                ObjetoD = Vector3.Lerp(a.ObjetoD, b.ObjetoD, manos),
                ObjetoI = Vector3.Lerp(a.ObjetoI, b.ObjetoI, manos),
            };
        }

        /// <summary>Diferencia angular acumulada (grados) entre dos poses, útil para pruebas.</summary>
        public static float Diferencia(in PoseArticulada a, in PoseArticulada b)
        {
            return (a.Columna - b.Columna).magnitude
                 + (a.Pecho - b.Pecho).magnitude
                 + (a.Cabeza - b.Cabeza).magnitude
                 + (a.BrazoD - b.BrazoD).magnitude
                 + (a.AntebrazoD - b.AntebrazoD).magnitude
                 + (a.ManoD - b.ManoD).magnitude
                 + (a.BrazoI - b.BrazoI).magnitude
                 + (a.AntebrazoI - b.AntebrazoI).magnitude
                 + (a.ManoI - b.ManoI).magnitude
                 + (a.MusloD - b.MusloD).magnitude
                 + (a.MusloI - b.MusloI).magnitude;
        }
    }
}
