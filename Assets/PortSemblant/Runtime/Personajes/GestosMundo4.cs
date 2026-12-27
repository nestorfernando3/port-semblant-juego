using System;
using System.Collections.Generic;
using PortSemblant.Juego;
using PortSemblant.Marco;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Los diecisiete habitantes del Mundo 4 (Ciudad Alta), ordenados por signo clave,
    /// desarrollo de la grúa, umbral del banco, relectura de la caja y ambiente.
    /// </summary>
    public enum RolMundo4
    {
        QuienCuidaBiblioteca = 0,
        QuienCantaPlaza = 1,
        RespaldoPortSemblant = 2,
        RespaldoLaOtraOrilla = 3,
        QuienMantieneGrua = 4,
        TrabajadorGruaA = 5,
        TrabajadorGruaB = 6,
        QuienUsaBanco = 7,
        RespaldoPlacaBanco = 8,
        RespaldoNombreBanco = 9,
        QuienAnotaCaja = 10,
        RespaldoSelloAduana = 11,
        RespaldoSelloCarga = 12,
        AmbienteMandaA = 13,
        AmbienteMandaB = 14,
        AmbienteLectorBib = 15,
        AmbienteVecinoQuiosco = 16,
    }

    /// <summary>
    /// Enlaza cada <c>idPersona</c> existente de la escena CiudadAlta con su rol, prefab y parámetros físicos.
    /// No altera ningún identificador de escena ni de audio.
    /// </summary>
    public static class DatosRolMundo4
    {
        static readonly Dictionary<string, RolMundo4> PorId = new(StringComparer.Ordinal)
        {
            ["quien-cuida-biblioteca"] = RolMundo4.QuienCuidaBiblioteca,
            ["quien-canta-plaza"] = RolMundo4.QuienCantaPlaza,
            ["respaldo-port-semblant"] = RolMundo4.RespaldoPortSemblant,
            ["respaldo-la-otra-orilla"] = RolMundo4.RespaldoLaOtraOrilla,
            ["quien-mantiene-grua"] = RolMundo4.QuienMantieneGrua,
            ["trabajador-grua-a"] = RolMundo4.TrabajadorGruaA,
            ["trabajador-grua-b"] = RolMundo4.TrabajadorGruaB,
            ["quien-usa-banco"] = RolMundo4.QuienUsaBanco,
            ["respaldo-placa-banco"] = RolMundo4.RespaldoPlacaBanco,
            ["respaldo-nombre-banco"] = RolMundo4.RespaldoNombreBanco,
            ["quien-anota-caja"] = RolMundo4.QuienAnotaCaja,
            ["respaldo-sello-aduana"] = RolMundo4.RespaldoSelloAduana,
            ["respaldo-sello-carga"] = RolMundo4.RespaldoSelloCarga,
            ["ambiente-manda-a"] = RolMundo4.AmbienteMandaA,
            ["ambiente-manda-b"] = RolMundo4.AmbienteMandaB,
            ["ambiente-lector-bib"] = RolMundo4.AmbienteLectorBib,
            ["ambiente-vecino-quiosco"] = RolMundo4.AmbienteVecinoQuiosco,
        };

        public static bool IntentarDesdeIdPersona(string idPersona, out RolMundo4 rol)
        {
            if (string.IsNullOrEmpty(idPersona))
            {
                rol = default;
                return false;
            }
            return PorId.TryGetValue(idPersona, out rol);
        }

        public static string IdPersona(RolMundo4 rol) => rol switch
        {
            RolMundo4.QuienCuidaBiblioteca => "quien-cuida-biblioteca",
            RolMundo4.QuienCantaPlaza => "quien-canta-plaza",
            RolMundo4.RespaldoPortSemblant => "respaldo-port-semblant",
            RolMundo4.RespaldoLaOtraOrilla => "respaldo-la-otra-orilla",
            RolMundo4.QuienMantieneGrua => "quien-mantiene-grua",
            RolMundo4.TrabajadorGruaA => "trabajador-grua-a",
            RolMundo4.TrabajadorGruaB => "trabajador-grua-b",
            RolMundo4.QuienUsaBanco => "quien-usa-banco",
            RolMundo4.RespaldoPlacaBanco => "respaldo-placa-banco",
            RolMundo4.RespaldoNombreBanco => "respaldo-nombre-banco",
            RolMundo4.QuienAnotaCaja => "quien-anota-caja",
            RolMundo4.RespaldoSelloAduana => "respaldo-sello-aduana",
            RolMundo4.RespaldoSelloCarga => "respaldo-sello-carga",
            RolMundo4.AmbienteMandaA => "ambiente-manda-a",
            RolMundo4.AmbienteMandaB => "ambiente-manda-b",
            RolMundo4.AmbienteLectorBib => "ambiente-lector-bib",
            RolMundo4.AmbienteVecinoQuiosco => "ambiente-vecino-quiosco",
            _ => "quien-cuida-biblioteca",
        };

        public static string NombreArchivo(RolMundo4 rol) => rol switch
        {
            RolMundo4.QuienCuidaBiblioteca => "QuienCuidaBiblioteca",
            RolMundo4.QuienCantaPlaza => "QuienCantaPlaza",
            RolMundo4.RespaldoPortSemblant => "RespaldoPortSemblant",
            RolMundo4.RespaldoLaOtraOrilla => "RespaldoLaOtraOrilla",
            RolMundo4.QuienMantieneGrua => "QuienMantieneGrua",
            RolMundo4.TrabajadorGruaA => "TrabajadorGruaA",
            RolMundo4.TrabajadorGruaB => "TrabajadorGruaB",
            RolMundo4.QuienUsaBanco => "QuienUsaBanco",
            RolMundo4.RespaldoPlacaBanco => "RespaldoPlacaBanco",
            RolMundo4.RespaldoNombreBanco => "RespaldoNombreBanco",
            RolMundo4.QuienAnotaCaja => "QuienAnotaCaja",
            RolMundo4.RespaldoSelloAduana => "RespaldoSelloAduana",
            RolMundo4.RespaldoSelloCarga => "RespaldoSelloCarga",
            RolMundo4.AmbienteMandaA => "AmbienteMandaA",
            RolMundo4.AmbienteMandaB => "AmbienteMandaB",
            RolMundo4.AmbienteLectorBib => "AmbienteLectorBib",
            RolMundo4.AmbienteVecinoQuiosco => "AmbienteVecinoQuiosco",
            _ => "QuienCuidaBiblioteca",
        };

        public static (float gravD, float gravI) GravedadObjetos(RolMundo4 rol) => rol switch
        {
            RolMundo4.RespaldoLaOtraOrilla => (0f, 0.90f),
            RolMundo4.QuienUsaBanco => (0.88f, 0f),
            RolMundo4.RespaldoPlacaBanco => (0f, 0.85f),
            RolMundo4.RespaldoNombreBanco => (0.88f, 0f),
            RolMundo4.TrabajadorGruaB => (0.90f, 0f),
            RolMundo4.RespaldoSelloAduana => (0.88f, 0f),
            RolMundo4.RespaldoSelloCarga => (0.80f, 0f),
            RolMundo4.AmbienteMandaA => (0f, 0.85f),
            RolMundo4.AmbienteVecinoQuiosco => (0f, 0.92f),
            _ => (0f, 0f),
        };
    }

    /// <summary>
    /// Pose cooptada común del cartel del Mundo 4 (Estatua):
    /// antebrazo derecho doblado en escuadra vertical monumental y brazo izquierdo recto separado un palmo.
    /// Sincronizada con Tools/blender/personajes/mundo4/poses_m4.py.
    /// </summary>
    public static class PoseCartelMundo4
    {
        public static PoseArticulada Evaluar(float tiempo, bool reducirMovimiento = false)
        {
            // Respiración mínima casi imperceptible y pulso mecánico exacto cada 2,2 s.
            float respiro = reducirMovimiento ? 0f : Mathf.Sin(tiempo * 1.45f) * 0.7f;
            float ciclo = Mathf.Repeat(tiempo, 2.2f);
            float tiron = reducirMovimiento ? 0f : (ciclo < 0.24f ? Mathf.Sin(ciclo / 0.24f * Mathf.PI) * 2.2f : 0f);

            return new PoseArticulada
            {
                DesplazamientoCadera = Vector3.zero,
                Cadera = Vector3.zero,
                Columna = new Vector3(-2f + respiro * 0.4f, 0f, 0f),
                Pecho = new Vector3(-2f + respiro * 0.6f, 0f, 0f),
                Cuello = new Vector3(-2f, 0f, 0f),
                Cabeza = new Vector3(-4f - tiron * 0.4f, 0f, 0f),

                HombroD = new Vector3(0f, 0f, 6f),
                BrazoD = new Vector3(-10f, 0f, 26f + tiron * 0.5f),
                AntebrazoD = new Vector3(-10f, 0f, 96f + tiron),
                ManoD = new Vector3(0f, 0f, -6f),

                HombroI = new Vector3(0f, 0f, 4f),
                BrazoI = new Vector3(-4f, 0f, 14f),
                AntebrazoI = new Vector3(-6f, 0f, -4f),
                ManoI = Vector3.zero,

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

    /// <summary>
    /// Diecisiete gestos propios de oficio y conversación para los habitantes del Mundo 4,
    /// con pausas, peso y deriva orgánica no repetitiva.
    /// Sincronizados con Tools/blender/personajes/mundo4/poses_m4.py.
    /// </summary>
    public static class GestosMundo4
    {
        const float Phi = 1.6180339f;
        const float Raiz2 = 1.4142135f;

        public static PoseArticulada Evaluar(RolMundo4 rol, float tiempo, float semilla, bool reducirMovimiento = false)
        {
            float amp = reducirMovimiento ? 0f : 1f;
            float deriva = (Mathf.PerlinNoise(semilla * 1.73f, tiempo * 0.19f) * 2f - 1f) * amp;
            float micro = (Mathf.PerlinNoise(semilla * 3.17f + 13.7f, tiempo * 0.54f) * 2f - 1f) * amp;
            float pulso = Mathf.PerlinNoise(semilla * 5.21f + 4.3f, tiempo * 0.15f);
            float act = Mathf.SmoothStep(0.22f, 0.72f, pulso) * amp;
            float t = tiempo + semilla * 3.1f;

            return rol switch
            {
                RolMundo4.QuienCuidaBiblioteca => QuienCuidaBiblioteca(t, deriva, micro, act),
                RolMundo4.QuienCantaPlaza => QuienCantaPlaza(t, deriva, micro, act),
                RolMundo4.RespaldoPortSemblant => RespaldoPortSemblant(t, deriva, micro, act),
                RolMundo4.RespaldoLaOtraOrilla => RespaldoLaOtraOrilla(t, deriva, micro, act),
                RolMundo4.QuienMantieneGrua => QuienMantieneGrua(t, deriva, micro, act),
                RolMundo4.TrabajadorGruaA => TrabajadorGruaA(t, deriva, micro, act),
                RolMundo4.TrabajadorGruaB => TrabajadorGruaB(t, deriva, micro, act),
                RolMundo4.QuienUsaBanco => QuienUsaBanco(t, deriva, micro, act),
                RolMundo4.RespaldoPlacaBanco => RespaldoPlacaBanco(t, deriva, micro, act),
                RolMundo4.RespaldoNombreBanco => RespaldoNombreBanco(t, deriva, micro, act),
                RolMundo4.QuienAnotaCaja => QuienAnotaCaja(t, deriva, micro, act),
                RolMundo4.RespaldoSelloAduana => RespaldoSelloAduana(t, deriva, micro, act),
                RolMundo4.RespaldoSelloCarga => RespaldoSelloCarga(t, deriva, micro, act),
                RolMundo4.AmbienteMandaA => AmbienteMandaA(t, deriva, micro, act),
                RolMundo4.AmbienteMandaB => AmbienteMandaB(t, deriva, micro, act),
                RolMundo4.AmbienteLectorBib => AmbienteLectorBib(t, deriva, micro, act),
                RolMundo4.AmbienteVecinoQuiosco => AmbienteVecinoQuiosco(t, deriva, micro, act),
                _ => default,
            };
        }

        static float Onda(float t, float f1, float f2) =>
            Mathf.Sin(t * f1) * 0.62f + Mathf.Sin(t * f2 * Phi + 1.1f) * 0.38f;

        static PoseArticulada QuienCuidaBiblioteca(float t, float d, float m, float a)
        {
            float hojear = Onda(t, 0.85f, 0.54f) * a;
            float lectura = Mathf.Sin(t * 0.68f * Raiz2 + d) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.01f * d, 0.010f + 0.006f * lectura, 0f),
                Cadera = new Vector3(4f, -10f + d * 4f, -6f),
                Columna = new Vector3(8f + lectura * 2f, 6f + d * 4f, -5f),
                Pecho = new Vector3(10f + lectura * 2f, 10f + hojear * 5f, -4f),
                Cuello = new Vector3(10f, -8f + d * 5f, -12f - m * 2f),
                Cabeza = new Vector3(14f + lectura * 5f, -14f + d * 8f, -16f - d * 4f),
                HombroD = new Vector3(2f, 4f, -4f),
                BrazoD = new Vector3(-22f - hojear * 6f, -8f, -8f + d * 4f),
                AntebrazoD = new Vector3(-42f - lectura * 6f, 20f, 86f + hojear * 6f),
                ManoD = new Vector3(-18f + m * 8f, 14f, -24f),
                HombroI = new Vector3(4f, -4f, 6f),
                BrazoI = new Vector3(-26f - hojear * 8f, 12f, 6f),
                AntebrazoI = new Vector3(-64f - hojear * 10f, -28f, 74f + lectura * 8f),
                ManoI = new Vector3(-10f + hojear * 16f, -14f + m * 12f, 18f),
                MusloD = new Vector3(-18f, 12f, 6f),
                PiernaD = new Vector3(24f, 0f, 0f),
                PieD = new Vector3(-6f, 14f, 0f),
                MusloI = new Vector3(6f, -10f, -5f),
                PiernaI = new Vector3(6f, 0f, 0f),
                PieI = new Vector3(-4f, -10f, 0f),
                ObjetoD = new Vector3(14f + lectura * 6f, -10f + d * 6f, -24f),
                Faldilla = new Vector3(6f + d * 3f, 0f, 6f),
            };
        }

        static PoseArticulada QuienCantaPlaza(float t, float d, float m, float a)
        {
            float compas = Onda(t, 1.35f, 0.88f) * a;
            float brocha = Mathf.Sin(t * 1.05f * Raiz2 + d) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f + 0.015f * compas, -0.003f + 0.012f * Mathf.Abs(compas), 0.01f),
                Cadera = new Vector3(6f, 14f + compas * 7f, 7f + d * 4f),
                Columna = new Vector3(-4f + compas * 3f, -10f - compas * 5f, 7f),
                Pecho = new Vector3(-8f + compas * 4f, -14f - compas * 7f, 8f + m * 3f),
                Cuello = new Vector3(-6f, 8f + d * 5f, -8f),
                Cabeza = new Vector3(-14f + compas * 6f, 16f + d * 9f, -12f - m * 4f),
                HombroD = new Vector3(4f, -4f, -10f),
                BrazoD = new Vector3(-12f - brocha * 12f, -12f + brocha * 10f, -10f + brocha * 8f),
                AntebrazoD = new Vector3(-32f - brocha * 10f, 14f, -18f + brocha * 12f),
                ManoD = new Vector3(16f + brocha * 16f, 14f, 12f),
                HombroI = new Vector3(-8f, 4f, -14f),
                BrazoI = new Vector3(-22f - compas * 10f, 12f, -86f - compas * 12f),
                AntebrazoI = new Vector3(-24f - compas * 8f, -18f, -34f - m * 8f),
                ManoI = new Vector3(-16f + compas * 14f, -14f, 16f),
                MusloD = new Vector3(-22f, 14f, 12f),
                PiernaD = new Vector3(28f, 0f, 0f),
                PieD = new Vector3(-6f, 16f, 0f),
                MusloI = new Vector3(10f, -14f, -10f),
                PiernaI = new Vector3(12f, 0f, 0f),
                PieI = new Vector3(-6f, -14f, 0f),
                ObjetoD = new Vector3(8f + brocha * 10f, 52f + brocha * 12f, -10f),
                Pelo = new Vector3(-8f - compas * 5f, 8f, 8f + d * 4f),
            };
        }

        static PoseArticulada RespaldoPortSemblant(float t, float d, float m, float a)
        {
            float gesto = Onda(t, 0.78f, 0.51f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.01f * d, 0.005f, 0f),
                Cadera = new Vector3(4f, -14f + d * 4f, -5f),
                Columna = new Vector3(6f, 8f + d * 4f, -4f),
                Pecho = new Vector3(6f, 12f + gesto * 5f, -3f),
                Cuello = new Vector3(6f, -8f + d * 4f, 8f),
                Cabeza = new Vector3(10f + gesto * 4f, -16f + d * 8f, 12f + m * 3f),
                HombroD = new Vector3(2f, 0f, -8f),
                BrazoD = new Vector3(-20f - gesto * 5f, -8f, -10f),
                AntebrazoD = new Vector3(-52f - gesto * 6f, 18f, 56f + d * 5f),
                ManoD = new Vector3(8f + m * 8f, 12f, -14f),
                HombroI = new Vector3(-2f, 4f, -4f),
                BrazoI = new Vector3(-38f - gesto * 6f, 12f, -12f),
                AntebrazoI = new Vector3(-64f - gesto * 8f, -24f, 102f + m * 6f),
                ManoI = new Vector3(-14f + m * 10f, -12f, 24f),
                MusloD = new Vector3(-18f, 12f, 7f),
                PiernaD = new Vector3(22f, 0f, 0f),
                PieD = new Vector3(-5f, 12f, 0f),
                MusloI = new Vector3(8f, -10f, -6f),
                PiernaI = new Vector3(6f, 0f, 0f),
                PieI = new Vector3(-4f, -10f, 0f),
                ObjetoD = new Vector3(-12f, 18f + d * 8f, -18f),
                Faldilla = new Vector3(6f, 0f, -6f + d * 4f),
            };
        }

        static PoseArticulada RespaldoLaOtraOrilla(float t, float d, float m, float a)
        {
            float habla = Onda(t, 1.18f, 0.74f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f + 0.01f * d, 0.023f + 0.006f * habla, 0f),
                Cadera = new Vector3(6f, 14f + d * 5f, 6f),
                Columna = new Vector3(6f, -8f - d * 4f, 5f),
                Pecho = new Vector3(4f, -12f - habla * 6f, 4f),
                Cuello = new Vector3(4f, 10f + d * 5f, -8f),
                Cabeza = new Vector3(6f + habla * 5f, 16f + d * 9f, -10f - m * 4f),
                HombroD = new Vector3(0f, -4f, -4f),
                BrazoD = new Vector3(-28f - habla * 10f, -12f, 2f + habla * 8f),
                AntebrazoD = new Vector3(-58f - habla * 12f, 22f, 82f + m * 10f),
                ManoD = new Vector3(-16f + habla * 18f, 16f + m * 12f, -18f),
                HombroI = new Vector3(4f, 0f, 4f),
                BrazoI = new Vector3(-8f, 6f, 6f),
                AntebrazoI = new Vector3(-38f + d * 5f, -10f, 10f),
                ManoI = new Vector3(12f, -8f, 8f),
                MusloD = new Vector3(-20f, 14f, 10f),
                PiernaD = new Vector3(28f, 0f, 0f),
                PieD = new Vector3(-8f, 14f, 0f),
                MusloI = new Vector3(4f, -12f, -8f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-4f, -12f, 0f),
                ObjetoI = new Vector3(4f, -8f + d * 5f, 4f),
                Pelo = new Vector3(8f, -6f, -6f + habla * 4f),
            };
        }

        static PoseArticulada QuienMantieneGrua(float t, float d, float m, float a)
        {
            float apriete = Onda(t, 1.42f, 0.86f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.01f * d, 0.002f + 0.008f * apriete, 0.01f),
                Cadera = new Vector3(8f, -14f + d * 4f, -7f),
                Columna = new Vector3(10f + apriete * 3f, 10f + apriete * 5f, -7f),
                Pecho = new Vector3(8f, 14f + apriete * 6f, -6f),
                Cuello = new Vector3(-6f, -8f + d * 4f, 10f),
                Cabeza = new Vector3(-8f + m * 4f, -16f + d * 8f, 12f),
                HombroD = new Vector3(-4f, -4f, 8f),
                BrazoD = new Vector3(-24f - apriete * 12f, -10f, 14f + apriete * 10f),
                AntebrazoD = new Vector3(-36f - apriete * 10f, 16f, 78f + apriete * 14f),
                ManoD = new Vector3(12f + apriete * 16f, 16f, -18f - apriete * 12f),
                HombroI = new Vector3(2f, 4f, -8f),
                BrazoI = new Vector3(4f, 6f, -18f),
                AntebrazoI = new Vector3(-14f, -12f, 92f),
                ManoI = new Vector3(6f, -6f, 16f),
                MusloD = new Vector3(-24f, 14f, 12f),
                PiernaD = new Vector3(32f, 0f, 0f),
                PieD = new Vector3(-8f, 14f, 0f),
                MusloI = new Vector3(-6f, -14f, -10f),
                PiernaI = new Vector3(12f, 0f, 0f),
                PieI = new Vector3(-6f, -14f, 0f),
                ObjetoD = new Vector3(-10f + apriete * 12f, 12f, -16f),
                Pelo = new Vector3(10f, -8f, 6f + apriete * 5f),
            };
        }

        static PoseArticulada TrabajadorGruaA(float t, float d, float m, float a)
        {
            float peso = Onda(t, 0.72f, 0.46f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f + 0.01f * d, 0.008f, 0f),
                Cadera = new Vector3(6f, 10f + d * 4f, 6f),
                Columna = new Vector3(4f, -8f - d * 3f, 6f),
                Pecho = new Vector3(-2f + peso * 3f, -12f, 5f),
                Cuello = new Vector3(-8f, 6f + d * 4f, -6f),
                Cabeza = new Vector3(-14f + peso * 4f, 12f + d * 8f, -8f),
                HombroD = new Vector3(2f, -4f, -4f),
                BrazoD = new Vector3(-18f - peso * 6f, -8f, -6f),
                AntebrazoD = new Vector3(-38f - peso * 8f, 14f, 74f + m * 5f),
                ManoD = new Vector3(6f, 8f, -10f),
                HombroI = new Vector3(-8f, 4f, -14f),
                BrazoI = new Vector3(-22f - peso * 6f, 10f, -76f - peso * 6f),
                AntebrazoI = new Vector3(-24f, -16f, -105f + m * 5f),
                ManoI = new Vector3(-10f, -12f, -14f),
                MusloD = new Vector3(-20f, 14f, 14f),
                PiernaD = new Vector3(26f, 0f, 0f),
                PieD = new Vector3(-6f, 16f, 0f),
                MusloI = new Vector3(-10f, -14f, -12f),
                PiernaI = new Vector3(14f, 0f, 0f),
                PieI = new Vector3(-5f, -14f, 0f),
                ObjetoD = new Vector3(6f + peso * 6f, -8f, -16f),
            };
        }

        static PoseArticulada TrabajadorGruaB(float t, float d, float m, float a)
        {
            float senal = Onda(t, 1.32f, 0.82f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.01f + 0.01f * d, -0.036f + 0.012f * senal, 0.03f),
                Cadera = new Vector3(16f, -10f + d * 4f, -6f),
                Columna = new Vector3(14f + senal * 3f, 8f, -6f),
                Pecho = new Vector3(8f, 10f + senal * 5f, -4f),
                Cuello = new Vector3(-14f, -6f + d * 4f, 6f),
                Cabeza = new Vector3(-20f + senal * 4f, -12f + d * 8f, 8f),
                HombroD = new Vector3(6f, 0f, -10f),
                BrazoD = new Vector3(-20f + d * 5f, -10f, 4f),
                AntebrazoD = new Vector3(-18f, 8f, -10f),
                ManoD = new Vector3(12f, -8f, -10f),
                HombroI = new Vector3(-8f, 6f, -16f),
                BrazoI = new Vector3(-38f - senal * 10f, 12f, -66f - senal * 12f),
                AntebrazoI = new Vector3(-22f - senal * 8f, -14f, -16f - m * 8f),
                ManoI = new Vector3(-14f + senal * 16f, -12f, 14f),
                MusloD = new Vector3(-38f, 14f, 16f),
                PiernaD = new Vector3(52f, 0f, 0f),
                PieD = new Vector3(-14f, 14f, 0f),
                MusloI = new Vector3(-26f, -16f, -16f),
                PiernaI = new Vector3(38f, 0f, 0f),
                PieI = new Vector3(-12f, -16f, 0f),
                ObjetoD = new Vector3(4f, 10f + d * 8f, 4f),
            };
        }

        static PoseArticulada QuienUsaBanco(float t, float d, float m, float a)
        {
            float respiro = Onda(t, 0.64f, 0.42f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.008f * d, 0.010f + 0.005f * respiro, 0.02f),
                Cadera = new Vector3(12f, -8f + d * 3f, -6f),
                Columna = new Vector3(20f + respiro * 2.5f, 4f, -6f),
                Pecho = new Vector3(18f + respiro * 3f, 6f, -5f),
                Cuello = new Vector3(-8f, -6f + d * 4f, 8f),
                Cabeza = new Vector3(-12f + respiro * 4f, -10f + d * 9f, 10f + m * 3f),
                HombroD = new Vector3(6f, -4f, -8f),
                BrazoD = new Vector3(-28f, -10f, 6f),
                AntebrazoD = new Vector3(-20f, 6f, -6f),
                ManoD = new Vector3(14f, -6f, -6f),
                HombroI = new Vector3(4f, 4f, 4f),
                BrazoI = new Vector3(6f, 6f, -8f),
                AntebrazoI = new Vector3(-26f + respiro * 5f, -16f, 84f),
                ManoI = new Vector3(6f + m * 6f, -10f, 14f),
                MusloD = new Vector3(-24f, 10f, 10f),
                PiernaD = new Vector3(32f, 0f, 0f),
                PieD = new Vector3(-8f, 12f, 0f),
                MusloI = new Vector3(-14f, -10f, -10f),
                PiernaI = new Vector3(20f, 0f, 0f),
                PieI = new Vector3(-6f, -12f, 0f),
                ObjetoD = new Vector3(4f, 0f, 0f),
                Faldilla = new Vector3(10f, 0f, 4f + d * 3f),
            };
        }

        static PoseArticulada RespaldoPlacaBanco(float t, float d, float m, float a)
        {
            float apunte = Onda(t, 1.65f, 1.05f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.008f * d, 0.005f, 0.01f),
                Cadera = new Vector3(4f, 16f + d * 4f, -4f),
                Columna = new Vector3(8f, -6f, -4f),
                Pecho = new Vector3(10f, -10f, -3f),
                Cuello = new Vector3(12f, 8f + d * 4f, 8f),
                Cabeza = new Vector3(16f + apunte * 4f, 14f + d * 7f, 10f),
                HombroI = new Vector3(0f, 4f, 4f),
                BrazoI = new Vector3(-14f, 8f, 18f + d * 4f),
                AntebrazoI = new Vector3(-36f, -14f, -56f),
                ManoI = new Vector3(-10f, 12f, 12f),
                HombroD = new Vector3(4f, -6f, -8f),
                BrazoD = new Vector3(-32f - apunte * 8f, -14f, -12f),
                AntebrazoD = new Vector3(-62f - apunte * 10f, 26f, -76f + m * 8f),
                ManoD = new Vector3(-12f + apunte * 14f, 16f, -14f),
                MusloD = new Vector3(-16f, 12f, 6f),
                PiernaD = new Vector3(22f, 0f, 0f),
                PieD = new Vector3(-6f, 10f, 0f),
                MusloI = new Vector3(8f, -10f, -7f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-4f, -10f, 0f),
                ObjetoI = new Vector3(4f, -14f + d * 5f, 6f),
                Faldilla = new Vector3(6f, 0f, -4f),
            };
        }

        static PoseArticulada RespaldoNombreBanco(float t, float d, float m, float a)
        {
            float sorbo = Onda(t, 0.72f, 0.45f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.03f + 0.01f * d, 0.013f, 0f),
                Cadera = new Vector3(4f, -14f + d * 5f, 8f),
                Columna = new Vector3(4f, 8f, 6f),
                Pecho = new Vector3(2f + sorbo * 3f, 12f, 4f),
                Cuello = new Vector3(2f, -8f + d * 5f, -10f),
                Cabeza = new Vector3(6f + sorbo * 5f, -14f + d * 9f, -14f - m * 3f),
                HombroD = new Vector3(0f, 0f, -6f),
                BrazoD = new Vector3(-22f - sorbo * 8f, -8f, -8f),
                AntebrazoD = new Vector3(-46f - sorbo * 10f, 14f, 86f + sorbo * 6f),
                ManoD = new Vector3(-10f + m * 6f, 10f, -16f),
                HombroI = new Vector3(2f, 4f, -8f),
                BrazoI = new Vector3(6f, 6f, -16f),
                AntebrazoI = new Vector3(-16f, -10f, 88f),
                ManoI = new Vector3(6f, -8f, 14f),
                MusloD = new Vector3(-18f, 12f, 8f),
                PiernaD = new Vector3(24f, 0f, 0f),
                PieD = new Vector3(-6f, 12f, 0f),
                MusloI = new Vector3(10f, -10f, -8f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-4f, -10f, 0f),
                ObjetoD = new Vector3(4f, 6f + d * 5f, -6f),
            };
        }

        static PoseArticulada QuienAnotaCaja(float t, float d, float m, float a)
        {
            float medir = Onda(t, 1.38f, 0.84f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.01f * d, 0.010f + 0.008f * medir, 0.02f),
                Cadera = new Vector3(10f, 12f + d * 4f, -6f),
                Columna = new Vector3(14f + medir * 3f, -8f, -6f),
                Pecho = new Vector3(12f, -10f - medir * 5f, -4f),
                Cuello = new Vector3(10f, 6f + d * 4f, 8f),
                Cabeza = new Vector3(16f + medir * 5f, 12f + d * 8f, 10f),
                HombroI = new Vector3(0f, 4f, 4f),
                BrazoI = new Vector3(-16f - medir * 6f, 8f, 16f),
                AntebrazoI = new Vector3(-42f, -14f, -68f + m * 6f),
                ManoI = new Vector3(-10f, 10f, 10f),
                HombroD = new Vector3(0f, -4f, 4f),
                BrazoD = new Vector3(-22f - medir * 10f, -10f, 10f + medir * 8f),
                AntebrazoD = new Vector3(-46f - medir * 10f, 18f, 86f + m * 8f),
                ManoD = new Vector3(-8f + medir * 14f, 10f, -14f),
                MusloD = new Vector3(-22f, 12f, 10f),
                PiernaD = new Vector3(30f, 0f, 0f),
                PieD = new Vector3(-8f, 12f, 0f),
                MusloI = new Vector3(-6f, -12f, -8f),
                PiernaI = new Vector3(12f, 0f, 0f),
                PieI = new Vector3(-5f, -12f, 0f),
                ObjetoD = new Vector3(-4f + medir * 8f, 8f, -12f),
                ObjetoI = new Vector3(6f, -12f + d * 5f, 8f),
            };
        }

        static PoseArticulada RespaldoSelloAduana(float t, float d, float m, float a)
        {
            float golpe = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 1.15f + d)), 3f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f + 0.008f * d, 0.030f - 0.014f * golpe, 0f),
                Cadera = new Vector3(-2f, -12f + d * 4f, 5f),
                Columna = new Vector3(6f + golpe * 5f, 8f, 6f),
                Pecho = new Vector3(6f + golpe * 6f, 10f, 5f),
                Cuello = new Vector3(6f, -6f + d * 4f, -8f),
                Cabeza = new Vector3(10f + golpe * 4f, -12f + d * 7f, -12f),
                HombroD = new Vector3(6f, -4f, -12f),
                BrazoD = new Vector3(-22f - golpe * 16f, -10f, -12f + golpe * 8f),
                AntebrazoD = new Vector3(-34f + golpe * 18f, 12f, 22f - golpe * 12f),
                ManoD = new Vector3(20f + golpe * 14f, 8f, -8f),
                HombroI = new Vector3(2f, 4f, -4f),
                BrazoI = new Vector3(2f, 8f, -14f),
                AntebrazoI = new Vector3(-26f, -14f, 68f + m * 4f),
                ManoI = new Vector3(6f, -8f, 14f),
                MusloD = new Vector3(-18f, 14f, 10f),
                PiernaD = new Vector3(24f, 0f, 0f),
                PieD = new Vector3(-6f, 14f, 0f),
                MusloI = new Vector3(4f, -14f, -8f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-4f, -14f, 0f),
                ObjetoD = new Vector3(4f, 0f, -4f),
                Faldilla = new Vector3(4f + golpe * 4f, 0f, 5f),
            };
        }

        static PoseArticulada RespaldoSelloCarga(float t, float d, float m, float a)
        {
            float balanceo = Onda(t, 0.88f, 0.56f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.03f + 0.012f * balanceo, 0.015f + 0.008f * Mathf.Abs(balanceo), 0f),
                Cadera = new Vector3(4f, 12f + d * 4f, 8f),
                Columna = new Vector3(2f + balanceo * 3f, -8f, 12f + balanceo * 4f),
                Pecho = new Vector3(-2f, -12f - balanceo * 5f, 10f),
                Cuello = new Vector3(-4f, 8f + d * 5f, -12f),
                Cabeza = new Vector3(-6f + m * 4f, 14f + d * 9f, -14f),
                HombroD = new Vector3(-4f, -4f, 10f),
                BrazoD = new Vector3(-18f - balanceo * 6f, -8f, 42f + balanceo * 6f),
                AntebrazoD = new Vector3(-30f, 16f, -86f - m * 5f),
                ManoD = new Vector3(-8f, 10f, 14f),
                HombroI = new Vector3(2f, 4f, -10f),
                BrazoI = new Vector3(4f, 6f, -20f),
                AntebrazoI = new Vector3(-14f, -10f, 92f),
                ManoI = new Vector3(6f, -8f, 14f),
                MusloD = new Vector3(-22f, 16f, 14f),
                PiernaD = new Vector3(30f, 0f, 0f),
                PieD = new Vector3(-8f, 16f, 0f),
                MusloI = new Vector3(-8f, -16f, -14f),
                PiernaI = new Vector3(14f, 0f, 0f),
                PieI = new Vector3(-6f, -16f, 0f),
                ObjetoD = new Vector3(0f, 6f + d * 5f, 26f + balanceo * 6f),
            };
        }

        static PoseArticulada AmbienteMandaA(float t, float d, float m, float a)
        {
            float comentario = Onda(t, 1.08f, 0.68f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.02f + 0.01f * d, 0.014f, 0f),
                Cadera = new Vector3(4f, -16f + d * 5f, -6f),
                Columna = new Vector3(4f, 12f, -5f),
                Pecho = new Vector3(2f, 14f + comentario * 6f, -4f),
                Cuello = new Vector3(2f, -10f + d * 6f, -10f),
                Cabeza = new Vector3(4f + comentario * 5f, -18f + d * 10f, -14f),
                HombroD = new Vector3(0f, -4f, -4f),
                BrazoD = new Vector3(-46f - comentario * 10f, -12f, -10f + comentario * 8f),
                AntebrazoD = new Vector3(-78f - comentario * 10f, 24f, 26f + m * 8f),
                ManoD = new Vector3(-14f + comentario * 16f, 14f, -10f),
                HombroI = new Vector3(4f, 4f, 6f),
                BrazoI = new Vector3(-10f, 8f, 12f),
                AntebrazoI = new Vector3(-26f, -10f, -24f + d * 5f),
                ManoI = new Vector3(-6f, 8f, 8f),
                MusloD = new Vector3(-16f, 10f, 6f),
                PiernaD = new Vector3(22f, 0f, 0f),
                PieD = new Vector3(-6f, 12f, 0f),
                MusloI = new Vector3(8f, -10f, -6f),
                PiernaI = new Vector3(6f, 0f, 0f),
                PieI = new Vector3(-4f, -10f, 0f),
                ObjetoI = new Vector3(4f, -8f + d * 5f, 12f),
                Faldilla = new Vector3(6f, 0f, 5f + d * 3f),
            };
        }

        static PoseArticulada AmbienteMandaB(float t, float d, float m, float a)
        {
            float vaiven = Onda(t, 0.82f, 0.52f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.02f + 0.014f * vaiven, -0.010f, 0.01f),
                Cadera = new Vector3(8f, 12f + d * 5f, 6f + vaiven * 4f),
                Columna = new Vector3(14f + vaiven * 3f, -6f, 8f),
                Pecho = new Vector3(10f, -10f - vaiven * 5f, 6f),
                Cuello = new Vector3(-6f, 8f + d * 5f, -12f),
                Cabeza = new Vector3(-10f + vaiven * 5f, 14f + d * 9f, -16f - m * 3f),
                HombroD = new Vector3(-8f, 4f, 14f),
                BrazoD = new Vector3(-16f - vaiven * 6f, -8f, 78f + vaiven * 6f),
                AntebrazoD = new Vector3(-18f, 14f, 104f + m * 6f),
                ManoD = new Vector3(-10f, 10f, 18f),
                HombroI = new Vector3(4f, -4f, 8f),
                BrazoI = new Vector3(-10f + vaiven * 8f, 6f, 12f),
                AntebrazoI = new Vector3(-24f, -10f, 28f + d * 6f),
                ManoI = new Vector3(10f, -8f, 10f),
                MusloD = new Vector3(-20f, 12f, 9f),
                PiernaD = new Vector3(26f, 0f, 0f),
                PieD = new Vector3(-6f, 14f, 0f),
                MusloI = new Vector3(8f, -12f, -8f),
                PiernaI = new Vector3(10f, 0f, 0f),
                PieI = new Vector3(-4f, -12f, 0f),
                Faldilla = new Vector3(12f + vaiven * 5f, 0f, -10f + d * 5f),
            };
        }

        static PoseArticulada AmbienteLectorBib(float t, float d, float m, float a)
        {
            float pagina = Onda(t, 0.74f, 0.48f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(0.01f + 0.008f * d, 0.004f, 0.02f),
                Cadera = new Vector3(6f, -8f + d * 3f, -4f),
                Columna = new Vector3(14f + pagina * 2.5f, 4f, -3f),
                Pecho = new Vector3(14f + pagina * 2.5f, 6f, -3f),
                Cuello = new Vector3(16f, -4f + d * 4f, 4f),
                Cabeza = new Vector3(22f + pagina * 5f, -8f + d * 7f, 8f),
                HombroI = new Vector3(0f, 6f, -4f),
                BrazoI = new Vector3(-26f, 10f, -4f),
                AntebrazoI = new Vector3(-46f - pagina * 5f, -16f, -90f + m * 5f),
                ManoI = new Vector3(-10f, 10f, 12f),
                HombroD = new Vector3(2f, -6f, 4f),
                BrazoD = new Vector3(-24f - pagina * 8f, -10f, 16f),
                AntebrazoD = new Vector3(-46f - pagina * 10f, 22f, -88f + m * 8f),
                ManoD = new Vector3(-10f + pagina * 14f, 12f, 12f),
                MusloD = new Vector3(-18f, 12f, 8f),
                PiernaD = new Vector3(24f, 0f, 0f),
                PieD = new Vector3(-6f, 12f, 0f),
                MusloI = new Vector3(-6f, -12f, -8f),
                PiernaI = new Vector3(12f, 0f, 0f),
                PieI = new Vector3(-5f, -12f, 0f),
                ObjetoI = new Vector3(8f + pagina * 4f, -14f, 8f),
                Pelo = new Vector3(10f, 4f, 6f),
            };
        }

        static PoseArticulada AmbienteVecinoQuiosco(float t, float d, float m, float a)
        {
            float ritmo = Onda(t, 1.24f, 0.78f) * a;
            return new PoseArticulada
            {
                DesplazamientoCadera = new Vector3(-0.03f + 0.012f * ritmo, 0.018f + 0.008f * Mathf.Abs(ritmo), 0f),
                Cadera = new Vector3(4f, 12f + ritmo * 5f, 8f),
                Columna = new Vector3(2f, -8f - ritmo * 4f, 10f + ritmo * 4f),
                Pecho = new Vector3(0f, -10f - ritmo * 5f, 9f),
                Cuello = new Vector3(-2f, 6f + d * 5f, -12f),
                Cabeza = new Vector3(4f + ritmo * 6f, 12f + d * 8f, -16f - ritmo * 5f),
                HombroD = new Vector3(-6f, -4f, 12f),
                BrazoD = new Vector3(-20f - ritmo * 6f, -10f, 76f + ritmo * 6f),
                AntebrazoD = new Vector3(-24f, 16f, 102f + m * 6f),
                ManoD = new Vector3(-12f + m * 8f, 12f, 14f),
                HombroI = new Vector3(6f, 0f, 6f),
                BrazoI = new Vector3(-8f + ritmo * 5f, 6f, 10f),
                AntebrazoI = new Vector3(-12f, -6f, -4f),
                ManoI = new Vector3(10f, 0f, 6f),
                MusloD = new Vector3(-18f, 12f, 10f),
                PiernaD = new Vector3(24f, 0f, 0f),
                PieD = new Vector3(-6f, 12f, 0f),
                MusloI = new Vector3(8f, -12f, -10f),
                PiernaI = new Vector3(8f, 0f, 0f),
                PieI = new Vector3(-4f, -12f, 0f),
                ObjetoI = new Vector3(4f, 12f + d * 6f, 4f),
            };
        }
    }
}
