using System;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Resultado completo del signo clave real montado para un tramo del regreso:
    /// ambos usos, formas opcionales, visuales comunes al color, impresos que ceden y personas que lo usan.
    /// </summary>
    public sealed class ResultadoSignoDeRegreso
    {
        public GameObject UsoA;
        public GameObject UsoB;
        public FormaVisualOpcional[] FormasUsoA = Array.Empty<FormaVisualOpcional>();
        public FormaVisualOpcional[] FormasUsoB = Array.Empty<FormaVisualOpcional>();
        public GameObject[] VisualesComunesAlColor = Array.Empty<GameObject>();
        public Renderer[] ImpresosBase = Array.Empty<Renderer>();
        public HabitanteEnEscena[] HabitantesUsoA = Array.Empty<HabitanteEnEscena>();
        public HabitanteEnEscena[] HabitantesUsoB = Array.Empty<HabitanteEnEscena>();
        public float AlcanceZona = 4.2f;
        public Vector3 CentroZonaLocal = new(0.2f, 1.35f, 0.3f);
    }

    /// <summary>
    /// Fábrica de los cinco signos clave reales para la escena de regreso al muelle.
    /// Construye cada signo reutilizando directamente la función común de su mundo (sin duplicar geometría),
    /// y mantiene el registro reemplazable por orden para pruebas de marco.
    /// </summary>
    public static class FabricaDeSignosDeRegreso
    {
        public delegate (GameObject usoA, GameObject usoB) ConstructorDeSigno(Transform padre, MaterialesBase materiales);

        public static ConstructorDeSigno FabricaMundo1 { get; set; }
        public static ConstructorDeSigno FabricaMundo2 { get; set; }
        public static ConstructorDeSigno FabricaMundo3 { get; set; }
        public static ConstructorDeSigno FabricaMundo4 { get; set; }
        public static ConstructorDeSigno FabricaMundo5 { get; set; }

        public static void Registrar(int ordenMundo, ConstructorDeSigno fabrica)
        {
            switch (ordenMundo)
            {
                case 1: FabricaMundo1 = fabrica; break;
                case 2: FabricaMundo2 = fabrica; break;
                case 3: FabricaMundo3 = fabrica; break;
                case 4: FabricaMundo4 = fabrica; break;
                case 5: FabricaMundo5 = fabrica; break;
                default: throw new ArgumentOutOfRangeException(nameof(ordenMundo), "El orden de signo clave debe estar entre 1 y 5.");
            }
        }

        public static ConstructorDeSigno Obtener(int ordenMundo) => ordenMundo switch
        {
            1 => FabricaMundo1,
            2 => FabricaMundo2,
            3 => FabricaMundo3,
            4 => FabricaMundo4,
            5 => FabricaMundo5,
            _ => null,
        };

        public static (GameObject usoA, GameObject usoB) Construir(int ordenMundo, Transform padre, MaterialesBase m)
        {
            ResultadoSignoDeRegreso res = ConstruirCompleto(ordenMundo, padre, m);
            return (res.UsoA, res.UsoB);
        }

        public static ResultadoSignoDeRegreso ConstruirCompleto(int ordenMundo, Transform padre, MaterialesBase m)
        {
            ConstructorDeSigno personalizada = Obtener(ordenMundo);
            if (personalizada != null)
            {
                var (usoA, usoB) = personalizada(padre, m);
                return new ResultadoSignoDeRegreso { UsoA = usoA, UsoB = usoB, AlcanceZona = 3.2f };
            }

            ResultadoSignoDeRegreso resultado = ordenMundo switch
            {
                1 => ConstruirMundo1.ConstruirSignoClaveParaRegreso(padre, m),
                2 => ConstruirMundo2.ConstruirSignoClaveParaRegreso(padre, m),
                3 => ConstruirMundo3.ConstruirSignoClaveParaRegreso(padre, m),
                4 => ConstruirMundo4.ConstruirSignoClaveParaRegreso(padre, m),
                5 => ConstruirMundo5.ConstruirSignoClaveParaRegreso(padre, m),
                _ => throw new ArgumentOutOfRangeException(nameof(ordenMundo), "El orden de signo clave debe estar entre 1 y 5."),
            };

            if (resultado.UsoA) resultado.UsoA.SetActive(false);
            if (resultado.UsoB) resultado.UsoB.SetActive(false);
            if (resultado.VisualesComunesAlColor != null)
                for (int i = 0; i < resultado.VisualesComunesAlColor.Length; i++)
                    if (resultado.VisualesComunesAlColor[i]) resultado.VisualesComunesAlColor[i].SetActive(false);

            return resultado;
        }
    }
}
