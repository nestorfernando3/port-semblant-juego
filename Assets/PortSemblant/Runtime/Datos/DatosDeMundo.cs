using System;
using System.Collections.Generic;
using PortSemblant.Gramatica;
using UnityEngine;

namespace PortSemblant.Datos
{
    /// <summary>Luz y grisalla propias de un mundo. Sin activar, la hora depende del recorrido del muelle al mercado.</summary>
    [Serializable]
    public sealed class LuzDeMundo
    {
        public bool activa;
        [Tooltip("Variante de la grisalla: 0 aguada, 1 empaste.")] public int variante;
        public Vector3 rotacion = new(36f, -38f, 0f);
        public float intensidad = 1.5f;
        [Tooltip("Umbral de sombra, umbral de luz, suavidad, irregularidad.")]
        public Vector4 bandas = new(0.13f, 0.55f, 0.05f, 0.26f);
        [Tooltip("Tono de sombra, tono medio, charco, quiebre de la sombra.")]
        public Vector4 tonos = new(0.42f, 0.80f, 0.20f, 0.28f);
        public float niebla = 0.84f;
        [Range(0f, 1f), Tooltip("Oscuridad propia del cielo nocturno (0 día o alba, 1 noche cerrada). No oscurece los signos en grisalla.")]
        public float nocheCielo;
    }

    /// <summary>
    /// Configuración declarativa de un mundo aditivo de Port-Semblant.
    /// Construye la instancia de <see cref="GramaticaDelSigno"/> sin duplicar reglas.
    /// </summary>
    [CreateAssetMenu(menuName = "Port-Semblant/Datos de mundo", fileName = "Mundo_")]
    public sealed class DatosDeMundo : ScriptableObject
    {
        public string idMundo = "mundo-1";
        public string nombreEscena = "Mercado";
        public int orden = 1;
        public TecnicaDeColor tecnica = TecnicaDeColor.Acuarela;
        public DatosDeSigno[] signos = Array.Empty<DatosDeSigno>();
        public string[] signosClaveRequeridos = Array.Empty<string>();
        public string idSignoPigmento;
        public string nombreSiguienteMundo = "Almacenes";
        public Vector3 posicionEntrada = new(0f, 0.05f, 10f);
        public LuzDeMundo luz = new();

        public DatosDeSigno BuscarSigno(string idSigno)
        {
            if (signos == null) return null;
            for (int i = 0; i < signos.Length; i++)
                if (signos[i] != null && signos[i].idSigno == idSigno)
                    return signos[i];
            return null;
        }

        /// <summary>Devuelve los identificadores de los signos umbral declarados en este mundo.</summary>
        public string[] ObtenerIdsUmbrales()
        {
            if (signos == null || signos.Length == 0) return Array.Empty<string>();
            var ids = new List<string>();
            for (int i = 0; i < signos.Length; i++)
            {
                DatosDeSigno s = signos[i];
                if (s && s.esUmbral && !string.IsNullOrWhiteSpace(s.idSigno) && !ids.Contains(s.idSigno))
                    ids.Add(s.idSigno);
            }
            return ids.ToArray();
        }

        /// <summary>Devuelve los signos requeridos para abrir la salida del mundo: umbral(es) y clave(s).</summary>
        public string[] ObtenerIdsSignosDeSalida()
        {
            var ids = new List<string>();
            string[] umbrales = ObtenerIdsUmbrales();
            for (int i = 0; i < umbrales.Length; i++)
                ids.Add(umbrales[i]);
            if (signosClaveRequeridos != null)
            {
                for (int i = 0; i < signosClaveRequeridos.Length; i++)
                {
                    string id = signosClaveRequeridos[i];
                    if (!string.IsNullOrWhiteSpace(id) && !ids.Contains(id))
                        ids.Add(id);
                }
            }
            return ids.ToArray();
        }

        public GramaticaDelSigno ConstruirGramatica(out Dictionary<string, ElementoDelCuadro> indice)
        {
            indice = new Dictionary<string, ElementoDelCuadro>(StringComparer.Ordinal);
            var listaElementos = new List<ElementoDelCuadro>();
            var listaUsos = new List<(Signo, Cosa, Persona)>();
            var listaReglas = new List<ReglaDeSigno>();

            if (signos != null)
            {
                foreach (DatosDeSigno datoSigno in signos)
                {
                    if (!datoSigno) continue;
                    RegistrarElemento(indice, listaElementos, new Signo(datoSigno.idSigno, datoSigno.familia, datoSigno.rasgo));

                    if (datoSigno.elementos != null)
                    {
                        foreach (ElementoDato e in datoSigno.elementos)
                        {
                            if (e == null || string.IsNullOrWhiteSpace(e.id)) continue;
                            ElementoDelCuadro elem = e.tipo switch
                            {
                                TipoElementoSigno.Signo => new Signo(e.id, e.familia, e.rasgo),
                                TipoElementoSigno.Cosa => new Cosa(e.id),
                                TipoElementoSigno.Huella => new Huella(e.id),
                                TipoElementoSigno.Parte => new Parte(e.id),
                                TipoElementoSigno.Nombre => new Nombre(e.id, e.textoNombre),
                                _ => new Persona(e.id, string.IsNullOrWhiteSpace(e.idPaleta) ? e.id : e.idPaleta),
                            };
                            RegistrarElemento(indice, listaElementos, elem);
                        }
                    }
                }

                foreach (DatosDeSigno datoSigno in signos)
                {
                    if (!datoSigno) continue;
                    ReglaDeSigno regla = ConstruirRegla(datoSigno, indice);
                    if (regla != null) listaReglas.Add(regla);
                }

                foreach (DatosDeSigno datoSigno in signos)
                {
                    if (!datoSigno || datoSigno.usos == null) continue;
                    if (!indice.TryGetValue(datoSigno.idSigno, out ElementoDelCuadro elemSigno) || elemSigno is not Signo signo)
                        continue;

                    bool permiteSinCosa = datoSigno.PideVerbo(VerboDelSigno.Desmontar) || datoSigno.PideVerbo(VerboDelSigno.Disputar);
                    foreach (UsoDato uso in datoSigno.usos)
                    {
                        if (uso == null) continue;
                        if (!indice.TryGetValue(uso.idPersona, out ElementoDelCuadro elemPersona) || elemPersona is not Persona persona)
                            continue;

                        Cosa cosa = null;
                        if (!string.IsNullOrWhiteSpace(uso.idCosa) &&
                            indice.TryGetValue(uso.idCosa, out ElementoDelCuadro elemCosa) && elemCosa is Cosa c)
                        {
                            cosa = c;
                        }

                        if (cosa != null || (permiteSinCosa && !datoSigno.requiereCosa))
                            listaUsos.Add((signo, cosa, persona));
                    }
                }
            }

            return new GramaticaDelSigno(listaElementos, listaUsos, listaReglas);
        }

        public static ReglaDeSigno ConstruirRegla(DatosDeSigno datoSigno, Dictionary<string, ElementoDelCuadro> indice)
        {
            if (!datoSigno || indice == null) return null;
            bool esExtendido = datoSigno.verbo != VerboDelSigno.Distinguir ||
                               (datoSigno.verbosAdicionales != null && datoSigno.verbosAdicionales.Length > 0);
            if (!esExtendido) return null;
            if (!indice.TryGetValue(datoSigno.idSigno, out ElementoDelCuadro es) || es is not Signo signo)
                return null;

            var huellas = new List<Huella>();
            if (datoSigno.ordenHuellas is { Length: > 0 })
            {
                for (int i = 0; i < datoSigno.ordenHuellas.Length; i++)
                    if (indice.TryGetValue(datoSigno.ordenHuellas[i], out var eh) && eh is Huella h)
                        huellas.Add(h);
            }
            else if (datoSigno.elementos != null)
            {
                for (int i = 0; i < datoSigno.elementos.Length; i++)
                    if (datoSigno.elementos[i]?.tipo == TipoElementoSigno.Huella &&
                        indice.TryGetValue(datoSigno.elementos[i].id, out var eh) && eh is Huella h)
                        huellas.Add(h);
            }

            Cosa cosaRastro = null;
            if (!string.IsNullOrWhiteSpace(datoSigno.idCosaDelRastro) &&
                indice.TryGetValue(datoSigno.idCosaDelRastro, out var ecr) && ecr is Cosa cr)
            {
                cosaRastro = cr;
            }

            var partes = new List<Parte>();
            if (datoSigno.partesOmitidas is { Length: > 0 })
            {
                for (int i = 0; i < datoSigno.partesOmitidas.Length; i++)
                    if (indice.TryGetValue(datoSigno.partesOmitidas[i], out var ep) && ep is Parte p)
                        partes.Add(p);
            }
            else if (datoSigno.elementos != null)
            {
                for (int i = 0; i < datoSigno.elementos.Length; i++)
                    if (datoSigno.elementos[i]?.tipo == TipoElementoSigno.Parte &&
                        indice.TryGetValue(datoSigno.elementos[i].id, out var ep) && ep is Parte p)
                        partes.Add(p);
            }

            var nombres = new List<Nombre>();
            if (datoSigno.nombresEnDisputa is { Length: > 0 })
            {
                for (int i = 0; i < datoSigno.nombresEnDisputa.Length; i++)
                    if (indice.TryGetValue(datoSigno.nombresEnDisputa[i], out var en) && en is Nombre n)
                        nombres.Add(n);
            }
            else if (datoSigno.elementos != null)
            {
                for (int i = 0; i < datoSigno.elementos.Length; i++)
                    if (datoSigno.elementos[i]?.tipo == TipoElementoSigno.Nombre &&
                        indice.TryGetValue(datoSigno.elementos[i].id, out var en) && en is Nombre n)
                        nombres.Add(n);
            }

            var respaldos = new List<(Nombre, Persona)>();
            if (datoSigno.respaldos != null)
            {
                for (int i = 0; i < datoSigno.respaldos.Length; i++)
                {
                    RespaldoDato rd = datoSigno.respaldos[i];
                    if (rd == null) continue;
                    if (indice.TryGetValue(rd.idNombre, out var en) && en is Nombre n &&
                        indice.TryGetValue(rd.idPersona, out var ep) && ep is Persona p)
                        respaldos.Add((n, p));
                }
            }

            var candidatos = new List<(int, Persona)>();
            if (datoSigno.usos != null)
            {
                for (int i = 0; i < datoSigno.usos.Length; i++)
                {
                    UsoDato u = datoSigno.usos[i];
                    if (u == null) continue;
                    if (indice.TryGetValue(u.idPersona, out var ep) && ep is Persona p)
                    {
                        int lado = u.ladoApartarse != 0 ? u.ladoApartarse : (i == 0 ? -1 : 1);
                        candidatos.Add((lado, p));
                    }
                }
            }

            return new ReglaDeSigno(
                signo,
                datoSigno.verbo,
                datoSigno.verbosAdicionales,
                huellas,
                cosaRastro,
                partes,
                datoSigno.minimoPartes > 0 ? datoSigno.minimoPartes : 2,
                nombres,
                respaldos,
                datoSigno.minimoNombresRespaldados > 0 ? datoSigno.minimoNombresRespaldados : 2,
                datoSigno.distanciaApartarse > 0.1f ? datoSigno.distanciaApartarse : 3f,
                candidatos,
                datoSigno.requiereCosa);
        }

        static void RegistrarElemento(Dictionary<string, ElementoDelCuadro> indice, List<ElementoDelCuadro> lista, ElementoDelCuadro elem)
        {
            if (indice.ContainsKey(elem.Id)) return;
            indice.Add(elem.Id, elem);
            lista.Add(elem);
        }
    }
}
