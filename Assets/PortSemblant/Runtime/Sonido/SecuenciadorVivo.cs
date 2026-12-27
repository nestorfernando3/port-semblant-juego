using System;
using System.Collections.Generic;

namespace PortSemblant.Sonido
{
    /// <summary>
    /// Elige piezas cortas con variación de tiempo, altura e intensidad sin repetir secuencias.
    /// Evita repetir la misma pieza en dos pasos seguidos y prohíbe trigramas ya usados.
    /// </summary>
    public sealed class SecuenciadorVivo
    {
        readonly int cantidad;
        readonly int[] familias;
        readonly float esperaMin, esperaMax;
        readonly float alturaMin, alturaMax;
        readonly float intensidadMin, intensidadMax;
        readonly bool sinPulsoRegular;
        readonly List<int> candidatos = new();
        readonly HashSet<long> trigramas = new();

        Random azar;
        int ultimo = -1;
        int penultimo = -1;
        int ultimaFamilia = -1;
        int rachaFamilia;
        float ultimaEspera = -1f;

        public SecuenciadorVivo(
            int cantidadPiezas,
            int[] familiasPorPieza,
            int semilla,
            float esperaMinima = 0.45f,
            float esperaMaxima = 1.55f,
            float alturaMinima = 0.88f,
            float alturaMaxima = 1.14f,
            float intensidadMinima = 0.52f,
            float intensidadMaxima = 1.0f,
            bool evitarPulsoRegular = false)
        {
            cantidad = Math.Max(1, cantidadPiezas);
            familias = familiasPorPieza != null && familiasPorPieza.Length == cantidad ? familiasPorPieza : null;
            esperaMin = esperaMinima;
            esperaMax = esperaMaxima;
            alturaMin = alturaMinima;
            alturaMax = alturaMaxima;
            intensidadMin = intensidadMinima;
            intensidadMax = intensidadMaxima;
            sinPulsoRegular = evitarPulsoRegular;
            Reiniciar(semilla);
        }

        public void Reiniciar(int semilla)
        {
            azar = new Random(semilla);
            ultimo = -1;
            penultimo = -1;
            ultimaFamilia = -1;
            rachaFamilia = 0;
            ultimaEspera = -1f;
            trigramas.Clear();
        }

        public EventoVivo Siguiente()
        {
            int elegido = ElegirIndice();
            if (penultimo >= 0) trigramas.Add(ClaveTrigrama(penultimo, ultimo, elegido));

            if (familias != null)
            {
                int fam = familias[elegido];
                if (fam == ultimaFamilia) rachaFamilia++;
                else { ultimaFamilia = fam; rachaFamilia = 1; }
            }

            penultimo = ultimo;
            ultimo = elegido;

            return new EventoVivo(
                elegido,
                SiguienteEspera(),
                Rango(alturaMin, alturaMax),
                Rango(intensidadMin, intensidadMax));
        }

        float SiguienteEspera()
        {
            if (!sinPulsoRegular) return Rango(esperaMin, esperaMax);

            // Rompe cualquier compás regular alternando agrupaciones breves y pausas asimétricas.
            float tramo = Math.Max(0.05f, esperaMax - esperaMin);
            float espera = esperaMin;
            for (int intento = 0; intento < 8; intento++)
            {
                double u = azar.NextDouble();
                if (u < 0.44)
                    espera = esperaMin + (float)azar.NextDouble() * (tramo * 0.30f);
                else if (u < 0.86)
                    espera = esperaMin + tramo * (0.60f + (float)azar.NextDouble() * 0.40f);
                else
                    espera = esperaMin + tramo * (0.32f + (float)azar.NextDouble() * 0.26f);

                if (ultimaEspera < 0f || Math.Abs(espera - ultimaEspera) >= tramo * 0.24f)
                    break;
            }
            ultimaEspera = espera;
            return espera;
        }

        int ElegirIndice()
        {
            if (cantidad == 1) return 0;

            BuscarCandidatos(filtrarFamilia: true, evitarPenultimo: cantidad >= 3, evitarTrigramas: true);
            if (candidatos.Count == 0)
                BuscarCandidatos(filtrarFamilia: false, evitarPenultimo: cantidad >= 3, evitarTrigramas: true);
            if (candidatos.Count == 0)
            {
                // Solo tras agotar las combinaciones largas se vacía la memoria de trigramas.
                trigramas.Clear();
                BuscarCandidatos(filtrarFamilia: false, evitarPenultimo: cantidad >= 3, evitarTrigramas: false);
            }
            if (candidatos.Count == 0)
            {
                for (int i = 0; i < cantidad; i++)
                    if (i != ultimo) candidatos.Add(i);
            }

            return candidatos[azar.Next(candidatos.Count)];
        }

        void BuscarCandidatos(bool filtrarFamilia, bool evitarPenultimo, bool evitarTrigramas)
        {
            candidatos.Clear();
            for (int i = 0; i < cantidad; i++)
            {
                if (i == ultimo) continue;
                if (evitarPenultimo && i == penultimo) continue;
                if (filtrarFamilia && familias != null && rachaFamilia >= 2 && familias[i] == ultimaFamilia) continue;
                if (evitarTrigramas && penultimo >= 0 && trigramas.Contains(ClaveTrigrama(penultimo, ultimo, i))) continue;
                candidatos.Add(i);
            }
        }

        float Rango(float min, float max) => min + (float)azar.NextDouble() * (max - min);

        static long ClaveTrigrama(int a, int b, int c) => ((long)a << 32) | ((long)b << 16) | (uint)c;
    }
}
