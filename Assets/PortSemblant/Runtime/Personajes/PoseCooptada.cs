using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Pose rígida de cartel que copian por igual los cuatro vendedores mientras el signo está cooptado.
    /// Cuerpo tieso, piernas juntas en paralelo, brazo derecho rígido al costado y brazo izquierdo
    /// congelado en ángulo recto de escaparate («mire aquí»), casi sin respirar.
    /// </summary>
    public static class PoseCooptada
    {
        public static PoseArticulada Evaluar(float tiempo)
        {
            // Respiración mínima y mecánica: el cuerpo parece impreso en un catálogo.
            float pulso = Mathf.Sin(tiempo * 0.9f) * 0.22f;

            return new PoseArticulada
            {
                DesplazamientoCadera = Vector3.zero,
                Cadera = Vector3.zero,
                Columna = new Vector3(-2f + pulso, 0f, 0f),
                Pecho = new Vector3(-2f + pulso, 0f, 0f),
                Cuello = new Vector3(-1f, 0f, 2f),
                Cabeza = new Vector3(-2f, 3f, 4f),

                // Brazo derecho pegado y rígido al costado (desde 34° de reposo hacia vertical tiesa).
                HombroD = new Vector3(0f, 0f, -6f),
                BrazoD = new Vector3(-10f, 0f, -20f),
                AntebrazoD = new Vector3(-22f, 0f, -6f),
                ManoD = new Vector3(4f, 0f, 0f),

                // Brazo izquierdo congelado en ángulo recto de cartel publicitario (legible de frente y 3/4).
                HombroI = new Vector3(0f, 0f, -4f),
                BrazoI = new Vector3(-12f, 0f, -46f),
                AntebrazoI = new Vector3(-18f, 0f, -84f),
                ManoI = new Vector3(-6f, 0f, 10f),

                // Piernas rectas y paralelas, sin apoyo ni peso personal.
                MusloD = Vector3.zero,
                PiernaD = Vector3.zero,
                PieD = Vector3.zero,
                MusloI = Vector3.zero,
                PiernaI = Vector3.zero,
                PieI = Vector3.zero,

                ObjetoD = Vector3.zero,
                ObjetoI = Vector3.zero,
                Pelo = Vector3.zero,
                Faldilla = Vector3.zero,
            };
        }
    }
}
