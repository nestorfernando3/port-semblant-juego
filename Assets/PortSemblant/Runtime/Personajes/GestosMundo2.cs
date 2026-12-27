using System;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Los nueve habitantes del Mundo 2 (Almacenes del muelle).
    /// Cada rol corresponde exactamente a un <c>idPersona</c> existente en <c>Almacenes.unity</c>.
    /// </summary>
    public enum RolMundo2
    {
        QuienCultiva,
        QuienCarga,
        QuienRepinta,
        QuienEstibaCajas,
        QuienCuidaFrigorifico,
        HabitanteInventario,
        AmbCanal,
        AmbMuelleEste,
        AmbMesaOrigen,
    }

    public static class DatosRolMundo2
    {
        public static string IdPersona(RolMundo2 rol) => rol switch
        {
            RolMundo2.QuienCultiva => "quien-cultiva",
            RolMundo2.QuienCarga => "quien-carga",
            RolMundo2.QuienRepinta => "quien-repinta",
            RolMundo2.QuienEstibaCajas => "quien-estiba-cajas",
            RolMundo2.QuienCuidaFrigorifico => "quien-cuida-frigorifico",
            RolMundo2.HabitanteInventario => "habitante-inventario",
            RolMundo2.AmbCanal => "amb-canal",
            RolMundo2.AmbMuelleEste => "amb-muelle-este",
            RolMundo2.AmbMesaOrigen => "amb-mesa-origen",
            _ => "quien-cultiva",
        };

        public static string NombreArchivo(RolMundo2 rol) => rol switch
        {
            RolMundo2.QuienCultiva => "QuienCultiva",
            RolMundo2.QuienCarga => "QuienCarga",
            RolMundo2.QuienRepinta => "QuienRepinta",
            RolMundo2.QuienEstibaCajas => "QuienEstibaCajas",
            RolMundo2.QuienCuidaFrigorifico => "QuienCuidaFrigorifico",
            RolMundo2.HabitanteInventario => "HabitanteInventario",
            RolMundo2.AmbCanal => "AmbCanal",
            RolMundo2.AmbMuelleEste => "AmbMuelleEste",
            RolMundo2.AmbMesaOrigen => "AmbMesaOrigen",
            _ => "QuienCultiva",
        };

        public static bool TryDesdeIdPersona(string idPersona, out RolMundo2 rol)
        {
            switch (idPersona)
            {
                case "quien-cultiva": rol = RolMundo2.QuienCultiva; return true;
                case "quien-carga": rol = RolMundo2.QuienCarga; return true;
                case "quien-repinta": rol = RolMundo2.QuienRepinta; return true;
                case "quien-estiba-cajas": rol = RolMundo2.QuienEstibaCajas; return true;
                case "quien-cuida-frigorifico": rol = RolMundo2.QuienCuidaFrigorifico; return true;
                case "habitante-inventario": rol = RolMundo2.HabitanteInventario; return true;
                case "amb-canal": rol = RolMundo2.AmbCanal; return true;
                case "amb-muelle-este": rol = RolMundo2.AmbMuelleEste; return true;
                case "amb-mesa-origen": rol = RolMundo2.AmbMesaOrigen; return true;
                default: rol = default; return false;
            }
        }

        /// <summary>
        /// Quienes están ligados a un signo arrancan en la pose cooptada del cartel «Mercancía»;
        /// los habitantes de ambiente y de inventario viven ya en su gesto propio.
        /// </summary>
        public static bool EsHabitanteDeSigno(RolMundo2 rol) => rol switch
        {
            RolMundo2.QuienCultiva => true,
            RolMundo2.QuienCarga => true,
            RolMundo2.QuienRepinta => true,
            RolMundo2.QuienEstibaCajas => true,
            RolMundo2.QuienCuidaFrigorifico => true,
            _ => false,
        };

        public static void GravedadObjetos(RolMundo2 rol, out float gravD, out float gravI)
        {
            switch (rol)
            {
                case RolMundo2.QuienCarga:
                    gravD = 0.40f; gravI = 0f; return;
                case RolMundo2.AmbCanal:
                    gravD = 0f; gravI = 0.85f; return;
                case RolMundo2.AmbMuelleEste:
                    gravD = 0.92f; gravI = 0f; return;
                case RolMundo2.AmbMesaOrigen:
                    gravD = 0f; gravI = 0.85f; return;
                default:
                    gravD = 0f; gravI = 0f; return;
            }
        }
    }

    /// <summary>
    /// Pose cooptada del cartel del Mundo 2 («Mercancía») y gestos propios de oficio de los nueve habitantes.
    /// Sin repetición exacta: combina ruido Perlin, frecuencias irracionales, pausas de labor y peso real.
    /// </summary>
    public static class GestosMundo2
    {
        public static PoseArticulada EvaluarPoseCopiada(float tiempo, bool reducirMovimiento = false)
        {
            // Bucle mecánico exacto cada 2,2 s: cuerpo encajonado y brazo derecho tendido en etiqueta de flete.
            float ciclo = Mathf.Repeat(tiempo, 2.2f);
            float pulso = reducirMovimiento ? 0f : (ciclo < 0.25f ? Mathf.Sin(ciclo / 0.25f * Mathf.PI) : 0f);
            return new PoseArticulada
            {
                DesplazamientoCadera = Vector3.zero,
                Cadera = Vector3.zero,
                Columna = new Vector3(-2f + pulso * 2.2f, 0f, 0f),
                Pecho = new Vector3(-2f + pulso * 1.6f, 0f, 0f),
                Cuello = new Vector3(-1f, 0f, 0f),
                Cabeza = new Vector3(-2f, -3f, 0f),
                HombroD = new Vector3(0f, 0f, 2f),
                BrazoD = new Vector3(-12f, 0f, 42f + pulso * 3.5f),
                AntebrazoD = new Vector3(-6f, 0f, 4f),
                ManoD = new Vector3(-18f, 0f, -14f),
                HombroI = new Vector3(0f, 0f, 6f),
                BrazoI = new Vector3(-4f, 0f, 28f),
                AntebrazoI = new Vector3(-8f, 0f, 4f),
                ManoI = new Vector3(4f, 0f, 0f),
                MusloD = new Vector3(0f, 0f, -3f),
                MusloI = new Vector3(0f, 0f, 3f),
            };
        }

        public static PoseArticulada EvaluarPropio(RolMundo2 rol, float tiempo, float semilla, bool reducirMovimiento = false)
        {
            float amp = reducirMovimiento ? 0.16f : 1f;
            float p1 = Ruido(tiempo * 0.29f, semilla + 1.3f);
            float p2 = Ruido(tiempo * 0.47f, semilla + 7.1f);
            float p3 = Ruido(tiempo * 0.17f, semilla + 13.7f);
            float pausa = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(0.55f + 0.65f * Ruido(tiempo * 0.13f, semilla + 23.9f)));
            float labor = (Mathf.Sin(tiempo * 1.618f + semilla) * 0.62f + Mathf.Cos(tiempo * 2.414f + semilla * 1.7f) * 0.38f) * pausa * amp;
            float resp = (Mathf.Sin(tiempo * 0.732f + semilla * 0.5f) * 0.55f + p3 * 0.45f) * amp;

            return rol switch
            {
                RolMundo2.QuienCultiva => GestoQuienCultiva(labor, resp, p1 * amp, p2 * amp),
                RolMundo2.QuienCarga => GestoQuienCarga(labor, resp, p1 * amp, p2 * amp),
                RolMundo2.QuienRepinta => GestoQuienRepinta(labor, resp, p1 * amp, p2 * amp),
                RolMundo2.QuienEstibaCajas => GestoQuienEstibaCajas(labor, resp, p1 * amp, p2 * amp),
                RolMundo2.QuienCuidaFrigorifico => GestoQuienCuidaFrigorifico(labor, resp, p1 * amp, p2 * amp),
                RolMundo2.HabitanteInventario => GestoHabitanteInventario(labor, resp, p1 * amp, p2 * amp),
                RolMundo2.AmbCanal => GestoAmbCanal(labor, resp, p1 * amp, p2 * amp),
                RolMundo2.AmbMuelleEste => GestoAmbMuelleEste(labor, resp, p1 * amp, p2 * amp),
                RolMundo2.AmbMesaOrigen => GestoAmbMesaOrigen(labor, resp, p1 * amp, p2 * amp),
                _ => default,
            };
        }

        static float Ruido(float t, float s) => Mathf.PerlinNoise(t, s) * 2f - 1f;

        static PoseArticulada GestoQuienCultiva(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.02f + p1 * 0.01f, -0.008f + Mathf.Abs(labor) * 0.006f, 0.01f),
            Cadera = new Vector3(6f + resp * 2f, -14f + p1 * 5f, -4f + p2 * 2f),
            Columna = new Vector3(8f + labor * 2.5f, 10f + p2 * 4f, 5f),
            Pecho = new Vector3(6f + resp * 2.5f, 12f + p1 * 5f, 4f),
            Cuello = new Vector3(4f, -8f + p2 * 4f, -8f),
            Cabeza = new Vector3(10f + p2 * 4f, -12f + p1 * 6f, -10f + p2 * 3f),
            HombroI = new Vector3(-6f, 10f, -12f),
            BrazoI = new Vector3(-42f + labor * 7f, 16f + p1 * 5f, -24f + labor * 4f),
            AntebrazoI = new Vector3(-48f - labor * 8f, -12f, 18f + p2 * 4f),
            ManoI = new Vector3(-10f + labor * 9f, 12f, 10f),
            HombroD = new Vector3(-4f, -8f, 10f),
            BrazoD = new Vector3(-40f + labor * 6f, -16f, 22f - labor * 4f),
            AntebrazoD = new Vector3(-52f - labor * 7f, 18f, -14f),
            ManoD = new Vector3(-14f + labor * 10f, 18f, -14f),
            MusloD = new Vector3(-22f, 12f, 12f),
            PiernaD = new Vector3(28f, 0f, 0f),
            PieD = new Vector3(-6f, 12f, 0f),
            MusloI = new Vector3(8f, -10f, -8f),
            PiernaI = new Vector3(10f, 0f, 0f),
            PieI = new Vector3(-6f, -10f, 0f),
            ObjetoI = new Vector3(16f + labor * 10f, 24f + p1 * 6f, 18f + p2 * 5f),
        };

        static PoseArticulada GestoQuienCarga(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(-0.03f, -0.075f + Mathf.Max(0f, labor) * 0.008f, 0.03f),
            Cadera = new Vector3(12f + resp * 2f, 18f + p1 * 4f, 10f),
            Columna = new Vector3(16f + labor * 3.5f, -10f + p2 * 3f, 14f),
            Pecho = new Vector3(12f + resp * 2.8f, -14f, 12f),
            Cuello = new Vector3(-10f, 10f + p1 * 4f, -12f),
            Cabeza = new Vector3(-10f + p2 * 3f, 16f + p1 * 5f, -10f),
            HombroD = new Vector3(8f, -8f, -12f),
            BrazoD = new Vector3(-32f + labor * 9f, -16f, 12f + p1 * 4f),
            AntebrazoD = new Vector3(-28f - labor * 7f, 10f, 8f),
            ManoD = new Vector3(12f + labor * 8f, -14f, -14f),
            HombroI = new Vector3(-10f, 8f, -14f),
            BrazoI = new Vector3(-34f + resp * 3f, 12f, -28f),
            AntebrazoI = new Vector3(-96f + p2 * 4f, -22f, 88f),
            ManoI = new Vector3(-18f, -16f, 24f),
            MusloD = new Vector3(-34f, 10f, 10f),
            PiernaD = new Vector3(42f, 0f, 0f),
            PieD = new Vector3(-8f, 12f, 0f),
            MusloI = new Vector3(16f, -14f, -12f),
            PiernaI = new Vector3(18f, 0f, 0f),
            PieI = new Vector3(-10f, -14f, 0f),
            ObjetoD = new Vector3(10f + labor * 8f, 24f + p2 * 6f, -10f),
        };

        static PoseArticulada GestoQuienRepinta(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(-0.02f + p1 * 0.015f, -0.008f, 0.02f),
            Cadera = new Vector3(6f + resp * 1.5f, 18f + p1 * 5f, 6f),
            Columna = new Vector3(8f + labor * 4f, -12f + p2 * 4f, 8f),
            Pecho = new Vector3(6f + labor * 3f, -18f + p1 * 5f, 6f),
            Cuello = new Vector3(-6f, 14f, -6f),
            Cabeza = new Vector3(-8f + p2 * 4f, 20f + p1 * 6f, -8f),
            HombroI = new Vector3(-6f, 10f, -16f),
            BrazoI = new Vector3(-42f + labor * 12f, 16f + p2 * 5f, -48f - labor * 6f),
            AntebrazoI = new Vector3(-32f - labor * 9f, -14f, 16f),
            ManoI = new Vector3(-12f + labor * 6f, 10f, 10f),
            HombroD = new Vector3(4f, -12f, -6f),
            BrazoD = new Vector3(-50f + labor * 10f, -34f, -12f),
            AntebrazoD = new Vector3(-52f - labor * 8f, 28f, -28f),
            ManoD = new Vector3(-14f + labor * 6f, 14f, -12f),
            MusloD = new Vector3(14f, 12f, 8f),
            PiernaD = new Vector3(14f, 0f, 0f),
            PieD = new Vector3(-6f, 12f, 0f),
            MusloI = new Vector3(-26f, -12f, -10f),
            PiernaI = new Vector3(30f, 0f, 0f),
            PieI = new Vector3(-6f, -12f, 0f),
            ObjetoI = new Vector3(labor * 5f, p2 * 4f, 0f),
        };

        static PoseArticulada GestoQuienEstibaCajas(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.02f, -0.065f + Mathf.Max(0f, labor) * 0.008f, 0.03f),
            Cadera = new Vector3(12f + labor * 3f, 14f + p1 * 4f, -4f),
            Columna = new Vector3(16f + labor * 5f, -8f + p2 * 3f, 6f),
            Pecho = new Vector3(12f + resp * 2.5f, -12f, 6f),
            Cuello = new Vector3(-10f, 12f, -8f),
            Cabeza = new Vector3(-8f + p2 * 3f, 16f + p1 * 5f, -8f),
            HombroI = new Vector3(6f, 8f, -14f),
            BrazoI = new Vector3(-26f + labor * 11f, 14f, -40f - labor * 5f),
            AntebrazoI = new Vector3(-20f - labor * 7f, -10f, 14f),
            ManoI = new Vector3(12f + labor * 6f, -10f, 14f),
            HombroD = new Vector3(-4f, -14f, -4f),
            BrazoD = new Vector3(-38f + labor * 9f, -22f, -18f),
            AntebrazoD = new Vector3(-40f - labor * 7f, 20f, -16f),
            ManoD = new Vector3(10f + labor * 6f, 14f, -14f),
            MusloD = new Vector3(14f, 12f, 12f),
            PiernaD = new Vector3(16f, 0f, 0f),
            PieD = new Vector3(-8f, 12f, 0f),
            MusloI = new Vector3(-32f, -12f, -14f),
            PiernaI = new Vector3(40f, 0f, 0f),
            PieI = new Vector3(-10f, -12f, 0f),
            ObjetoI = new Vector3(labor * 6f, p1 * 3f, 0f),
        };

        static PoseArticulada GestoQuienCuidaFrigorifico(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(-0.03f, -0.024f + Mathf.Abs(labor) * 0.006f, 0.02f),
            Cadera = new Vector3(10f + resp * 2f, -12f + p1 * 4f, -4f),
            Columna = new Vector3(12f + labor * 3.5f, 8f + p2 * 4f, 8f + labor * 3f),
            Pecho = new Vector3(10f + resp * 2.5f, 12f + p1 * 4f, 8f),
            Cuello = new Vector3(4f, -10f, -10f),
            Cabeza = new Vector3(4f + p2 * 3f, -14f + p1 * 5f, -12f),
            HombroD = new Vector3(-2f, 8f, 6f),
            BrazoD = new Vector3(-22f + labor * 8f, -14f, 18f + labor * 6f),
            AntebrazoD = new Vector3(-36f - labor * 6f, 14f, -14f),
            ManoD = new Vector3(10f + labor * 7f, 12f, -12f),
            HombroI = new Vector3(-2f, 12f, -4f),
            BrazoI = new Vector3(-28f + labor * 7f, 22f, -12f - labor * 5f),
            AntebrazoI = new Vector3(-44f - labor * 6f, -18f, 22f),
            ManoI = new Vector3(-10f + labor * 6f, -14f, 14f),
            MusloD = new Vector3(-24f, 14f, 14f),
            PiernaD = new Vector3(32f, 0f, 0f),
            PieD = new Vector3(-8f, 14f, 0f),
            MusloI = new Vector3(-8f, -14f, -12f),
            PiernaI = new Vector3(16f, 0f, 0f),
            PieI = new Vector3(-6f, -14f, 0f),
            ObjetoD = new Vector3(labor * 6f, p2 * 4f, 0f),
            Faldilla = new Vector3(14f + resp * 2f, 0f, 10f),
        };

        static PoseArticulada GestoHabitanteInventario(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.02f + p1 * 0.01f, 0f, 0f),
            Cadera = new Vector3(-4f + resp * 1.5f, -10f + p1 * 4f, -6f),
            Columna = new Vector3(-2f, 8f + p2 * 4f, -6f),
            Pecho = new Vector3(2f + resp * 2f, 10f + p1 * 4f, -5f),
            Cuello = new Vector3(6f + p2 * 4f, -8f + p1 * 5f, 12f),
            Cabeza = new Vector3(4f + p2 * 5f, -14f + p1 * 7f, 18f + p2 * 4f),
            HombroI = new Vector3(-6f, 8f, -14f),
            BrazoI = new Vector3(-38f + resp * 3f, 12f, -34f + p1 * 3f),
            AntebrazoI = new Vector3(-64f + p2 * 4f, -18f, 40f),
            ManoI = new Vector3(-14f, 12f, 10f),
            HombroD = new Vector3(-4f, -6f, 12f),
            BrazoD = new Vector3(-36f + labor * 7f, -10f + p2 * 5f, 38f + labor * 4f),
            AntebrazoD = new Vector3(-68f - labor * 10f, 18f, 24f),
            ManoD = new Vector3(-18f + labor * 12f, 16f, -14f),
            MusloD = new Vector3(-16f, 10f, 8f),
            PiernaD = new Vector3(20f, 0f, 0f),
            PieD = new Vector3(-4f, 12f, 0f),
            MusloI = new Vector3(10f, -10f, -8f),
            PiernaI = new Vector3(12f, 0f, 0f),
            PieI = new Vector3(-6f, -10f, 0f),
            ObjetoI = new Vector3(8f + p2 * 4f, -28f + p1 * 5f, 10f),
            ObjetoD = new Vector3(-6f + labor * 8f, 12f, -8f),
            Faldilla = new Vector3(16f + resp * 2f, 0f, -8f),
        };

        static PoseArticulada GestoAmbCanal(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.02f, 0f, 0.01f),
            Cadera = new Vector3(10f + resp * 1.5f, 14f + p1 * 4f, -6f),
            Columna = new Vector3(12f + labor * 3f, -10f + p2 * 3f, -8f),
            Pecho = new Vector3(10f + resp * 2f, -12f, -6f),
            Cuello = new Vector3(4f, 12f + p1 * 5f, 10f),
            Cabeza = new Vector3(10f + p2 * 4f, 16f + p1 * 7f, 12f),
            HombroI = new Vector3(-2f, 8f, -8f),
            BrazoI = new Vector3(-34f + labor * 6f, 12f, -16f),
            AntebrazoI = new Vector3(-44f - labor * 6f, -12f, 18f),
            ManoI = new Vector3(6f + labor * 6f, -8f, 10f),
            HombroD = new Vector3(4f, -8f, 10f),
            BrazoD = new Vector3(-10f + labor * 5f, -20f, 28f),
            AntebrazoD = new Vector3(-56f - labor * 6f, 18f, 32f),
            ManoD = new Vector3(10f + labor * 7f, 14f, -14f),
            MusloD = new Vector3(-22f, 12f, 12f),
            PiernaD = new Vector3(28f, 0f, 0f),
            PieD = new Vector3(-6f, 12f, 0f),
            MusloI = new Vector3(12f, -12f, -10f),
            PiernaI = new Vector3(12f, 0f, 0f),
            PieI = new Vector3(-8f, -12f, 0f),
            ObjetoI = new Vector3(6f + labor * 5f, 32f + p1 * 6f, 6f),
        };

        static PoseArticulada GestoAmbMuelleEste(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(-0.02f, -0.006f, 0.01f),
            Cadera = new Vector3(6f + resp * 1.5f, -12f + p1 * 4f, -4f),
            Columna = new Vector3(8f + labor * 2.5f, 8f + p2 * 3f, 10f),
            Pecho = new Vector3(6f + resp * 2f, 12f, 10f),
            Cuello = new Vector3(-4f, -10f + p1 * 4f, -12f),
            Cabeza = new Vector3(-4f + p2 * 3f, -16f + p1 * 6f, -14f),
            HombroD = new Vector3(4f, -8f, -4f),
            BrazoD = new Vector3(-48f + labor * 6f, -14f, 22f + p1 * 3f),
            AntebrazoD = new Vector3(-36f - labor * 5f, 14f, 18f),
            ManoD = new Vector3(10f + labor * 6f, 10f, -14f),
            HombroI = new Vector3(-4f, 4f, -10f),
            BrazoI = new Vector3(8f, 8f, -24f),
            AntebrazoI = new Vector3(-26f, -14f, 62f),
            ManoI = new Vector3(-10f, -10f, 16f),
            MusloD = new Vector3(-20f, 12f, 12f),
            PiernaD = new Vector3(26f, 0f, 0f),
            PieD = new Vector3(-6f, 12f, 0f),
            MusloI = new Vector3(8f, -12f, -12f),
            PiernaI = new Vector3(12f, 0f, 0f),
            PieI = new Vector3(-6f, -12f, 0f),
            ObjetoD = new Vector3(4f + labor * 6f, 28f + p2 * 5f, -8f),
            Pelo = new Vector3(14f + resp * 3f, -8f + p1 * 4f, 6f),
        };

        static PoseArticulada GestoAmbMesaOrigen(float labor, float resp, float p1, float p2) => new()
        {
            DesplazamientoCadera = new Vector3(0.01f, -0.020f, 0f),
            Cadera = new Vector3(-4f + resp * 1.5f, 12f + p1 * 4f, -5f),
            Columna = new Vector3(-4f, -8f + p2 * 3f, -6f),
            Pecho = new Vector3(-2f + resp * 2f, -12f, -4f),
            Cuello = new Vector3(6f, 10f + p1 * 4f, 10f),
            Cabeza = new Vector3(8f + p2 * 4f, 14f + p1 * 6f, 14f + p2 * 3f),
            HombroI = new Vector3(-6f, 8f, -14f),
            BrazoI = new Vector3(-42f + labor * 6f, 12f, -28f),
            AntebrazoI = new Vector3(-76f - labor * 8f, -18f, 48f),
            ManoI = new Vector3(-14f + labor * 7f, 12f, 12f),
            HombroD = new Vector3(4f, -6f, 6f),
            BrazoD = new Vector3(-22f + labor * 5f, -12f, 22f),
            AntebrazoD = new Vector3(-34f - labor * 5f, 14f, 10f),
            ManoD = new Vector3(12f + labor * 6f, 12f, -14f),
            MusloD = new Vector3(-26f, 12f, 10f),
            PiernaD = new Vector3(32f, 0f, 0f),
            PieD = new Vector3(-6f, 12f, 0f),
            MusloI = new Vector3(16f, -12f, -10f),
            PiernaI = new Vector3(16f, 0f, 0f),
            PieI = new Vector3(-8f, -12f, 0f),
            ObjetoD = new Vector3(10f + labor * 5f, 14f, -12f),
            ObjetoI = new Vector3(labor * 4f, 22f + p1 * 5f, 4f),
        };
    }
}
