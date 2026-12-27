using System;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Resuelve para cada uno de los cinco mundos el signo clave guardado en <see cref="ProgresoDePartida"/>,
    /// su uso elegido y su paleta de cuatro colores, con respaldo canónico cuando los mundos 2 a 5 no están presentes.
    /// </summary>
    public static class PaletasDeRegreso
    {
        public sealed class DefinicionMundoClave
        {
            public readonly int Orden;
            public readonly string IdMundo;
            public readonly TecnicaDeColor Tecnica;
            public readonly string[] AliasSignoClave;
            public readonly string[] PalabrasUsoB;
            public readonly Color[] PaletaUsoA;
            public readonly Color[] PaletaUsoB;

            public DefinicionMundoClave(
                int orden, string idMundo, TecnicaDeColor tecnica,
                string[] aliasSignoClave, string[] palabrasUsoB,
                Color[] paletaUsoA, Color[] paletaUsoB)
            {
                Orden = orden;
                IdMundo = idMundo;
                Tecnica = tecnica;
                AliasSignoClave = aliasSignoClave;
                PalabrasUsoB = palabrasUsoB;
                PaletaUsoA = paletaUsoA;
                PaletaUsoB = paletaUsoB;
            }
        }

        // Paletas compartidas con ConstruirMundo1 / ConstruirBancoDeVerbos.
        static readonly DefinicionMundoClave[] Definiciones =
        {
            new(
                1, "mundo-1", TecnicaDeColor.Acuarela,
                new[] { "seco", "letrero-seco", "pescado" },
                new[] { "pesca", "pescador", "quien-pesca" },
                new Color[] { new(0.87f, 0.25f, 0.17f), new(0.95f, 0.68f, 0.20f), new(0.05f, 0.50f, 0.54f), new(0.90f, 0.72f, 0.50f) },
                new Color[] { new(0.12f, 0.31f, 0.70f), new(0.20f, 0.62f, 0.52f), new(0.94f, 0.50f, 0.14f), new(0.50f, 0.68f, 0.80f) }),
            new(
                2, "mundo-2", TecnicaDeColor.AcuarelaConTintaCorrida,
                new[] { "clave-saco-cafe", "saco-cafe", "saco-de-cafe", "cafe", "clave-m2" },
                new[] { "carga", "cargador", "puerto", "estibador", "b" },
                new Color[] { new(0.18f, 0.46f, 0.24f), new(0.72f, 0.27f, 0.17f), new(0.38f, 0.62f, 0.22f), new(0.84f, 0.72f, 0.56f) },
                new Color[] { new(0.14f, 0.24f, 0.56f), new(0.86f, 0.81f, 0.70f), new(0.72f, 0.30f, 0.15f), new(0.48f, 0.54f, 0.66f) }),
            new(
                3, "mundo-3", TecnicaDeColor.Acrilico,
                new[] { "postal-vendedora", "postal", "la-postal", "clave-m3" },
                new[] { "taller", "telon", "pintor", "escenografia", "b" },
                new Color[] { new(0.92f, 0.11f, 0.24f), new(0.06f, 0.58f, 0.38f), new(0.99f, 0.93f, 0.72f), new(0.95f, 0.78f, 0.64f) },
                new Color[] { new(0.48f, 0.16f, 0.86f), new(0.98f, 0.82f, 0.10f), new(0.20f, 0.58f, 0.88f), new(0.86f, 0.90f, 0.97f) }),
            new(
                4, "mundo-4", TecnicaDeColor.AcrilicoDenso,
                new[] { "nombre-ciudad", "nombre-de-la-ciudad", "nombre", "ciudad", "clave-m4" },
                new[] { "plaza", "canto", "suelo", "calle", "b" },
                new Color[] { new(0.82f, 0.06f, 0.18f), new(1.00f, 0.76f, 0.10f), new(0.10f, 0.26f, 0.86f), new(0.96f, 0.90f, 0.76f) },
                new Color[] { new(1.00f, 0.34f, 0.04f), new(0.95f, 0.06f, 0.56f), new(0.04f, 0.82f, 0.70f), new(0.97f, 0.88f, 0.74f) }),
            new(
                5, "mundo-5", TecnicaDeColor.Oleo,
                new[] { "casa-postal", "casa-de-la-postal", "casa", "clave-m5" },
                new[] { "fiesta", "carnaval", "comparsa", "baile", "b" },
                new Color[] { new(0.96f, 0.66f, 0.20f), new(0.14f, 0.46f, 0.56f), new(0.88f, 0.54f, 0.58f), new(0.80f, 0.68f, 0.52f) },
                new Color[] { new(0.94f, 0.22f, 0.20f), new(0.14f, 0.74f, 0.76f), new(0.99f, 0.95f, 0.84f), new(0.86f, 0.56f, 0.42f) }),
        };

        public static DefinicionMundoClave ObtenerDefinicion(int ordenMundo)
        {
            for (int i = 0; i < Definiciones.Length; i++)
                if (Definiciones[i].Orden == ordenMundo)
                    return Definiciones[i];
            return Definiciones[0];
        }

        public static bool ResolverSignoClave(
            DatosDeProgreso progreso,
            int ordenMundo,
            DatosDeMundo datosMundo,
            out SignoGuardado signoEncontrado,
            out int indiceUso,
            out Color[] paleta,
            out Color pigmentoMancha)
        {
            signoEncontrado = null;
            indiceUso = -1;
            paleta = null;
            pigmentoMancha = Color.clear;

            if (progreso == null) return false;
            progreso.NormalizarListas();

            DefinicionMundoClave def = ObtenerDefinicion(ordenMundo);
            string idMundo = datosMundo && !string.IsNullOrWhiteSpace(datosMundo.idMundo)
                ? datosMundo.idMundo
                : def.IdMundo;

            signoEncontrado = BuscarSignoClaveEnProgreso(progreso, idMundo, def, datosMundo);
            if (signoEncontrado == null) return false;

            indiceUso = DeterminarIndiceUso(signoEncontrado, def, datosMundo);
            paleta = ResolverPaleta(signoEncontrado, def, datosMundo, indiceUso);

            if (progreso.BuscarManchaDeMundo(idMundo, out Color manchaGuardada) && manchaGuardada.a > 0.01f)
                pigmentoMancha = manchaGuardada;
            else
                pigmentoMancha = paleta[0];

            return true;
        }

        static SignoGuardado BuscarSignoClaveEnProgreso(
            DatosDeProgreso progreso, string idMundo, DefinicionMundoClave def, DatosDeMundo datosMundo)
        {
            // 1. Coincidencia exacta con idSignoPigmento si existe DatosDeMundo en el proyecto.
            if (datosMundo && !string.IsNullOrWhiteSpace(datosMundo.idSignoPigmento))
            {
                SignoGuardado porPigmento = progreso.BuscarSignoRehecho(idMundo, datosMundo.idSignoPigmento);
                if (porPigmento != null) return porPigmento;
            }

            // 2. Signo marcado explícitamente como clave al guardar.
            for (int i = 0; i < progreso.signosRehechos.Count; i++)
            {
                SignoGuardado sg = progreso.signosRehechos[i];
                if (sg != null && string.Equals(sg.idMundo, idMundo, StringComparison.Ordinal) && sg.esSignoClave)
                    return sg;
            }

            // 3. Alias canónicos del signo clave del mundo.
            for (int a = 0; a < def.AliasSignoClave.Length; a++)
            {
                SignoGuardado sg = progreso.BuscarSignoRehecho(idMundo, def.AliasSignoClave[a]);
                if (sg != null) return sg;
            }

            // 4. Si en el mundo existe un signo cuyo id contiene alguno de los alias conocidos.
            for (int i = 0; i < progreso.signosRehechos.Count; i++)
            {
                SignoGuardado sg = progreso.signosRehechos[i];
                if (sg == null || !string.Equals(sg.idMundo, idMundo, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(sg.idSigno))
                    continue;
                string low = sg.idSigno.ToLowerInvariant();
                for (int a = 0; a < def.AliasSignoClave.Length; a++)
                    if (low.Contains(def.AliasSignoClave[a]))
                        return sg;
            }

            return null;
        }

        static int DeterminarIndiceUso(SignoGuardado sg, DefinicionMundoClave def, DatosDeMundo datosMundo)
        {
            if (datosMundo)
            {
                DatosDeSigno ds = datosMundo.BuscarSigno(sg.idSigno);
                if (ds && ds.usos is { Length: >= 2 })
                {
                    for (int i = 0; i < ds.usos.Length; i++)
                    {
                        if (ds.usos[i] != null &&
                            (string.Equals(ds.usos[i].idPersona, sg.idPersona, StringComparison.Ordinal) ||
                             string.Equals(ds.usos[i].idPaleta, sg.paleta, StringComparison.Ordinal)))
                        {
                            return i > 0 ? 1 : 0;
                        }
                    }
                }
            }

            string combinado = ((sg.paleta ?? string.Empty) + " " + (sg.idPersona ?? string.Empty)).ToLowerInvariant();
            for (int i = 0; i < def.PalabrasUsoB.Length; i++)
            {
                string p = def.PalabrasUsoB[i];
                if (p == "b")
                {
                    if (combinado.EndsWith("-b", StringComparison.Ordinal) || combinado.Contains("uso-b"))
                        return 1;
                }
                else if (combinado.Contains(p))
                {
                    return 1;
                }
            }
            return 0;
        }

        static Color[] ResolverPaleta(SignoGuardado sg, DefinicionMundoClave def, DatosDeMundo datosMundo, int indiceUso)
        {
            if (sg.paletaColores is { Length: >= 4 } && TieneColorVisible(sg.paletaColores))
            {
                var copia = new Color[4];
                for (int i = 0; i < 4; i++) copia[i] = sg.paletaColores[i];
                return copia;
            }

            if (datosMundo)
            {
                DatosDeSigno ds = datosMundo.BuscarSigno(sg.idSigno);
                UsoDato uso = ds ? ds.BuscarUso(sg.idPersona) : null;
                if (uso != null && uso.paleta is { Length: >= 4 } && TieneColorVisible(uso.paleta))
                {
                    var copia = new Color[4];
                    for (int i = 0; i < 4; i++) copia[i] = uso.paleta[i];
                    return copia;
                }
            }

            Color[] basePaleta = indiceUso == 1 ? def.PaletaUsoB : def.PaletaUsoA;
            var res = new Color[4];
            for (int i = 0; i < 4; i++) res[i] = basePaleta[i];
            return res;
        }

        static bool TieneColorVisible(Color[] cols)
        {
            for (int i = 0; i < Mathf.Min(4, cols.Length); i++)
                if (cols[i].r + cols[i].g + cols[i].b > 0.02f)
                    return true;
            return false;
        }
    }
}
