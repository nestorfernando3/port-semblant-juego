using System;
using System.Collections.Generic;
using System.Linq;
using PortSemblant.Datos;
using PortSemblant.Juego;
using PortSemblant.Marco;
using PortSemblant.Sonido;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Edicion
{
    /// <summary>
    /// Crea los recursos de datos de sonido (selección única de simulacro y bancos por <c>idPersona</c>)
    /// y monta el sonido de los mundos 2 a 5 sobre Base, Mercado y cada escena aditiva sin guardarlas.
    /// </summary>
    public static class ConstruirSonidoMundos
    {
        public const string RutaSeleccion = ConstruirSonido.Carpeta + "SeleccionSimulacro.asset";

        readonly struct EspecificacionFamilia
        {
            public readonly string Prefijo;
            public readonly int Cantidad;

            public EspecificacionFamilia(string prefijo, int cantidad)
            {
                Prefijo = prefijo;
                Cantidad = cantidad;
            }
        }

        readonly struct EspecificacionBanco
        {
            public readonly int OrdenMundo;
            public readonly string IdPersona;
            public readonly int Semilla;
            public readonly float Volumen;
            public readonly float EsperaMin;
            public readonly float EsperaMax;
            public readonly bool SinPulsoRegular;
            public readonly EspecificacionFamilia[] Familias;

            public EspecificacionBanco(
                int ordenMundo,
                string idPersona,
                int semilla,
                EspecificacionFamilia[] familias,
                float volumen = 0.68f,
                float esperaMin = 0.45f,
                float esperaMax = 1.55f,
                bool sinPulsoRegular = false)
            {
                OrdenMundo = ordenMundo;
                IdPersona = idPersona;
                Semilla = semilla;
                Familias = familias;
                Volumen = volumen;
                EsperaMin = esperaMin;
                EsperaMax = esperaMax;
                SinPulsoRegular = sinPulsoRegular;
            }
        }

        static readonly (int Orden, string Escena, string Ambiente)[] MundosExtendidos =
        {
            (2, "Almacenes", "ambiente_almacenes"),
            (3, "Pasaje", "ambiente_pasaje"),
            (4, "CiudadAlta", "ambiente_ciudad_alta"),
            (5, "BarrioViejo", "ambiente_barrio_viejo"),
        };

        static readonly EspecificacionBanco[] CatalogoBancos =
        {
            // Mundo 1 · Mercado de Hierro (usos del signo clave para el Regreso)
            new(1, "quien-seca", 101, new[]
            {
                new EspecificacionFamilia("vivo_secador_cuerda_", 4),
                new EspecificacionFamilia("vivo_secador_viento_", 4),
                new EspecificacionFamilia("vivo_secador_madera_", 4),
            }),
            new(1, "quien-pesca", 102, new[]
            {
                new EspecificacionFamilia("vivo_pescador_agua_", 4),
                new EspecificacionFamilia("vivo_pescador_red_", 4),
                new EspecificacionFamilia("vivo_pescador_casco_", 4),
            }),

            // Mundo 2 · Almacenes
            new(2, "quien-cultiva", 201, new[]
            {
                new EspecificacionFamilia("vivo_cultiva_granos_caen_", 4),
                new EspecificacionFamilia("vivo_cultiva_granos_remueven_", 4),
                new EspecificacionFamilia("vivo_cultiva_hojas_", 4),
            }),
            new(2, "quien-carga", 202, new[]
            {
                new EspecificacionFamilia("vivo_carga_cuerda_", 4),
                new EspecificacionFamilia("vivo_carga_bascula_", 4),
                new EspecificacionFamilia("vivo_carga_madera_", 4),
            }),
            new(2, "quien-repinta", 203, new[]
            {
                new EspecificacionFamilia("vivo_repinta_brocha_", 3),
                new EspecificacionFamilia("vivo_repinta_pintura_", 3),
                new EspecificacionFamilia("vivo_repinta_sal_", 3),
            }),
            new(2, "quien-estiba-cajas", 204, new[]
            {
                new EspecificacionFamilia("vivo_estiba_madera_", 3),
                new EspecificacionFamilia("vivo_estiba_clavo_", 3),
                new EspecificacionFamilia("vivo_estiba_cabo_", 3),
            }),
            new(2, "quien-cuida-frigorifico", 205, new[]
            {
                new EspecificacionFamilia("vivo_frigorifico_crujido_", 3),
                new EspecificacionFamilia("vivo_frigorifico_gota_", 3),
                new EspecificacionFamilia("vivo_frigorifico_escarcha_", 3),
            }),

            // Mundo 3 · El Pasaje
            new(3, "la-vendedora", 301, new[]
            {
                new EspecificacionFamilia("vivo_vendedora_pasos_", 4),
                new EspecificacionFamilia("vivo_vendedora_tela_", 4),
                new EspecificacionFamilia("vivo_vendedora_papel_", 4),
            }),
            new(3, "taller-telon", 302, new[]
            {
                new EspecificacionFamilia("vivo_taller_obturador_", 4),
                new EspecificacionFamilia("vivo_taller_telon_", 4),
                new EspecificacionFamilia("vivo_taller_lamina_", 4),
            }),
            new(3, "quien-limpia-cristal", 303, new[]
            {
                new EspecificacionFamilia("vivo_escaparate_frotado_", 3),
                new EspecificacionFamilia("vivo_escaparate_chirrido_", 3),
                new EspecificacionFamilia("vivo_escaparate_cristal_", 3),
            }),
            new(3, "quien-lava-tazas", 304, new[]
            {
                new EspecificacionFamilia("vivo_taza_loza_", 3),
                new EspecificacionFamilia("vivo_taza_agua_", 3),
                new EspecificacionFamilia("vivo_taza_escurrido_", 3),
            }),
            new(3, "quien-cose-toldo", 305, new[]
            {
                new EspecificacionFamilia("vivo_toldo_tela_", 3),
                new EspecificacionFamilia("vivo_toldo_aguja_", 3),
                new EspecificacionFamilia("vivo_toldo_hilo_", 3),
            }),

            // Mundo 4 · Ciudad Alta
            new(4, "quien-cuida-biblioteca", 401, new[]
            {
                new EspecificacionFamilia("vivo_biblioteca_paginas_", 4),
                new EspecificacionFamilia("vivo_biblioteca_pluma_", 4),
                new EspecificacionFamilia("vivo_biblioteca_eco_", 4),
            }),
            new(4, "quien-canta-plaza", 402, new[]
            {
                new EspecificacionFamilia("vivo_plaza_voz_", 4),
                new EspecificacionFamilia("vivo_plaza_palma_", 4),
                new EspecificacionFamilia("vivo_plaza_tiza_", 4),
            }),
            new(4, "quien-usa-banco", 403, new[]
            {
                new EspecificacionFamilia("vivo_banco_asiento_", 3),
                new EspecificacionFamilia("vivo_banco_respaldo_", 3),
                new EspecificacionFamilia("vivo_banco_roce_", 3),
            }),
            new(4, "quien-mantiene-grua", 404, new[]
            {
                new EspecificacionFamilia("vivo_grua_enfriamiento_", 3),
                new EspecificacionFamilia("vivo_grua_cable_", 3),
                new EspecificacionFamilia("vivo_grua_polea_", 3),
            }),
            new(4, "quien-anota-caja", 405, new[]
            {
                new EspecificacionFamilia("vivo_caja_lapiz_", 3),
                new EspecificacionFamilia("vivo_caja_etiqueta_", 3),
                new EspecificacionFamilia("vivo_caja_madera_", 3),
            }),

            // Mundo 5 · Barrio Viejo
            new(5, "quienes-habitan", 501, new[]
            {
                new EspecificacionFamilia("vivo_habitan_patio_", 3),
                new EspecificacionFamilia("vivo_habitan_agua_", 3),
                new EspecificacionFamilia("vivo_habitan_puerta_", 3),
                new EspecificacionFamilia("vivo_habitan_mesa_", 3),
            }),
            new(5, "fiesta-calle", 502, new[]
            {
                new EspecificacionFamilia("vivo_fiesta_pasos_", 4),
                new EspecificacionFamilia("vivo_fiesta_cintas_", 4),
                new EspecificacionFamilia("vivo_fiesta_papel_", 4),
            }, esperaMin: 0.28f, esperaMax: 1.48f, sinPulsoRegular: true),
            new(5, "vecina-fachada", 503, new[]
            {
                new EspecificacionFamilia("vivo_fachada_cal_", 3),
                new EspecificacionFamilia("vivo_fachada_brocha_", 3),
                new EspecificacionFamilia("vivo_fachada_muro_", 3),
            }),
            new(5, "comparsa-improvisa", 504, new[]
            {
                new EspecificacionFamilia("vivo_carnaval_pies_", 3),
                new EspecificacionFamilia("vivo_carnaval_tela_", 3),
                new EspecificacionFamilia("vivo_carnaval_roce_", 3),
            }, esperaMin: 0.30f, esperaMax: 1.52f, sinPulsoRegular: true),
            new(5, "vendedora-barrio", 505, new[]
            {
                new EspecificacionFamilia("vivo_postal_papel_", 3),
                new EspecificacionFamilia("vivo_postal_voz_", 3),
                new EspecificacionFamilia("vivo_postal_mesa_", 3),
            }),
        };

        public static string CarpetaMundo(int ordenMundo) => $"{ConstruirSonido.Carpeta}Mundo{ordenMundo}/";

        public static string RutaBanco(int ordenMundo, string idPersona) =>
            $"{CarpetaMundo(ordenMundo)}Banco_{idPersona}.asset";

        public static bool EsEscenaDeMundoExtendido(string nombreEscena) =>
            OrdenDeEscena(nombreEscena) >= 2;

        public static int OrdenDeEscena(string nombreEscena)
        {
            for (int i = 0; i < MundosExtendidos.Length; i++)
                if (string.Equals(MundosExtendidos[i].Escena, nombreEscena, StringComparison.Ordinal))
                    return MundosExtendidos[i].Orden;
            return 0;
        }

        public static void ConfigurarImportacion()
        {
            AssetDatabase.Refresh();
            ConstruirSonido.ConfigurarImportacion();
        }

        /// <summary>
        /// Crea o actualiza <c>SeleccionSimulacro.asset</c> (sin pisar la elección existente)
        /// y los veinte activos <see cref="BancoSonidoVivo"/> de los mundos 2 a 5.
        /// </summary>
        public static SeleccionSimulacro CrearOActualizarDatos()
        {
            SeleccionSimulacro seleccion = AssetDatabase.LoadAssetAtPath<SeleccionSimulacro>(RutaSeleccion);
            if (!seleccion)
            {
                seleccion = ScriptableObject.CreateInstance<SeleccionSimulacro>();
                seleccion.Candidata = CandidataSimulacro.Altavoz;
                AssetDatabase.CreateAsset(seleccion, RutaSeleccion);
            }

            foreach (EspecificacionBanco spec in CatalogoBancos)
            {
                AsegurarCarpetaMundo(spec.OrdenMundo);
                string ruta = RutaBanco(spec.OrdenMundo, spec.IdPersona);
                BancoSonidoVivo banco = AssetDatabase.LoadAssetAtPath<BancoSonidoVivo>(ruta);
                bool esNuevo = !banco;
                if (esNuevo) banco = ScriptableObject.CreateInstance<BancoSonidoVivo>();

                var clips = new List<AudioClip>();
                var fams = new List<int>();
                for (int f = 0; f < spec.Familias.Length; f++)
                {
                    EspecificacionFamilia fam = spec.Familias[f];
                    for (int k = 0; k < fam.Cantidad; k++)
                    {
                        clips.Add(CargarEnMundo(spec.OrdenMundo, $"{fam.Prefijo}{k + 1:00}"));
                        fams.Add(f);
                    }
                }

                banco.idPersona = spec.IdPersona;
                banco.ordenMundo = spec.OrdenMundo;
                banco.piezas = clips.ToArray();
                banco.familias = fams.ToArray();
                banco.semillaPorDefecto = spec.Semilla;
                banco.volumenBase = spec.Volumen;
                banco.esperaMinima = spec.EsperaMin;
                banco.esperaMaxima = spec.EsperaMax;
                banco.alturaMinima = 0.88f;
                banco.alturaMaxima = 1.14f;
                banco.intensidadMinima = 0.52f;
                banco.intensidadMaxima = 1.0f;
                banco.sinPulsoRegular = spec.SinPulsoRegular;

                if (esNuevo) AssetDatabase.CreateAsset(banco, ruta);
                else EditorUtility.SetDirty(banco);
            }

            AssetDatabase.SaveAssets();
            return seleccion;
        }

        [MenuItem("Port-Semblant/6. Montar sonido de mundos 2 a 5 en escenas abiertas")]
        public static void MontarEnEscenasAbiertas()
        {
            CrearOActualizarDatos();
            int signos = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene escena = SceneManager.GetSceneAt(i);
                if (!escena.isLoaded) continue;
                if (escena.name == "Base") MontarBase(escena);
                else if (escena.name == "Mercado") MontarMercadoSeleccion(escena);
                else if (escena.name == "Regreso") signos += MontarRegresoEnEscena(escena);
                else if (EsEscenaDeMundoExtendido(escena.name)) signos += MontarMundoEnEscena(escena);
            }
            Debug.Log($"[Port-Semblant] Sonido de mundos 2 a 5 montado sin guardar ({signos} signos).");
        }

        /// <summary>Completa Base con ambientes, pasos y bancos de aviso de los mundos 2 a 5.</summary>
        public static void MontarBase(Scene escena)
        {
            if (!escena.IsValid() || !escena.isLoaded) return;
            SeleccionSimulacro seleccion = CargarOCrearSeleccion();

            Transform figura = BuscarFigura(escena);
            if (figura)
            {
                var pasos = ObtenerOAgregar<PasosFigura>(figura.gameObject);
                pasos.PrepararSuperficiesMundos(
                    CargarSerieEnMundo(2, "paso_sal_", 4),
                    CargarSerieEnMundo(3, "paso_baldosa_", 4),
                    CargarSerieEnMundo(4, "paso_escalera_", 4),
                    CargarSerieEnMundo(5, "paso_tierra_", 4));
            }

            GameObject ciudad = BuscarOCrearRaiz(escena, "Sonido · Ciudad");
            var ambiente = ObtenerOAgregar<AmbienteCiudad>(ciudad);
            var ambMundos = new AmbienteCiudad.AmbienteDeMundo[MundosExtendidos.Length];
            for (int i = 0; i < MundosExtendidos.Length; i++)
            {
                ambMundos[i] = new AmbienteCiudad.AmbienteDeMundo
                {
                    ordenMundo = MundosExtendidos[i].Orden,
                    nombreEscena = MundosExtendidos[i].Escena,
                    clip = CargarEnMundo(MundosExtendidos[i].Orden, MundosExtendidos[i].Ambiente),
                    volumenMaximo = 0.13f,
                };
            }
            ambiente.PrepararMundos(ambMundos, 2.2f);

            GameObject avisoGo = BuscarOCrearHijo(ciudad.transform, "Aviso · Simulacro");
            var aviso = ObtenerOAgregar<AvisoSimulacro>(avisoGo);
            var bancosAviso = new AvisoSimulacro.BancoSimulacroMundo[5];
            bancosAviso[0] = new AvisoSimulacro.BancoSimulacroMundo
            {
                ordenMundo = 1,
                nombreEscena = "Mercado",
                candidatas = CargarSimulacrosDeMundo(1),
            };
            for (int i = 0; i < MundosExtendidos.Length; i++)
            {
                bancosAviso[i + 1] = new AvisoSimulacro.BancoSimulacroMundo
                {
                    ordenMundo = MundosExtendidos[i].Orden,
                    nombreEscena = MundosExtendidos[i].Escena,
                    candidatas = CargarSimulacrosDeMundo(MundosExtendidos[i].Orden),
                };
            }
            aviso.PrepararMundos(seleccion, bancosAviso);
        }

        /// <summary>Enlaza los cuatro simulacros del Mercado con el único activo SeleccionSimulacro.</summary>
        public static void MontarMercadoSeleccion(Scene escena)
        {
            if (!escena.IsValid() || !escena.isLoaded) return;
            SeleccionSimulacro seleccion = CargarOCrearSeleccion();
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                foreach (SonidoSimulacro sim in raiz.GetComponentsInChildren<SonidoSimulacro>(true))
                    sim.AsignarSeleccion(seleccion);
            }
        }

        /// <summary>
        /// Monta simulacro, trazo y bancos de sonido vivo identificados por <c>idPersona</c>
        /// en todos los <see cref="SignoEnEscena"/> de una escena de mundo (2 a 5).
        /// </summary>
        public static int MontarMundoEnEscena(Scene escena)
        {
            int orden = OrdenDeEscena(escena.name);
            if (orden < 2 || !escena.IsValid() || !escena.isLoaded) return 0;

            SeleccionSimulacro seleccion = CargarOCrearSeleccion();
            AudioClip[] candidatas = CargarSimulacrosDeMundo(orden);
            AudioClip ruptura = CargarEnRaiz("trazo_ruptura");
            AudioClip trazo = CargarEnRaiz("trazo_tinta_agua");
            Dictionary<string, BancoSonidoVivo> bancos = CargarBancosDeMundo(orden);

            int montados = 0;
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                SignoEnEscena[] signos = raiz.GetComponentsInChildren<SignoEnEscena>(true);
                for (int s = 0; s < signos.Length; s++)
                {
                    SignoEnEscena signo = signos[s];
                    if (!signo || signo.Variantes == null || signo.Variantes.Count == 0) continue;

                    GameObject nodo = BuscarOCrearHijo(signo.transform, "Sonido · Signo");
                    Vector3 origen = signo.SoporteFormas && signo.SoporteFormas != signo.transform
                        ? signo.SoporteFormas.position
                        : signo.transform.position + Vector3.up * 2.1f;
                    nodo.transform.position = origen;

                    var sim = ObtenerOAgregar<SonidoSimulacro>(nodo);
                    sim.Preparar(candidatas, seleccion.Candidata);
                    sim.AsignarSeleccion(seleccion);

                    var enlaces = new List<SonidoPuesto.EnlaceZona>(signo.Variantes.Count);
                    var nombresVivosValidos = new HashSet<string>(StringComparer.Ordinal);
                    for (int v = 0; v < signo.Variantes.Count; v++)
                    {
                        VarianteVisualDeUso variante = signo.Variantes[v];
                        if (variante == null || string.IsNullOrWhiteSpace(variante.idPersona) || !variante.zona)
                            continue;

                        if (!bancos.TryGetValue(variante.idPersona, out BancoSonidoVivo banco))
                            throw new InvalidOperationException(
                                $"Falta BancoSonidoVivo para idPersona '{variante.idPersona}' en mundo {orden} ({escena.name}).");

                        string nombreNodoVivo = "Vivo · " + variante.idPersona;
                        nombresVivosValidos.Add(nombreNodoVivo);
                        GameObject vivoGo = BuscarOCrearHijo(nodo.transform, nombreNodoVivo);
                        vivoGo.transform.position = variante.zona.transform.position;
                        var vivo = ObtenerOAgregar<SonidoVivoPuesto>(vivoGo);
                        vivo.Preparar(banco);

                        enlaces.Add(new SonidoPuesto.EnlaceZona { Zona = variante.zona, Vivo = vivo });
                    }

                    // Elimina nodos vivos huérfanos si se renombró un uso en datos.
                    for (int h = nodo.transform.childCount - 1; h >= 0; h--)
                    {
                        Transform hijo = nodo.transform.GetChild(h);
                        if (hijo.name.StartsWith("Vivo · ", StringComparison.Ordinal) && !nombresVivosValidos.Contains(hijo.name))
                            UnityEngine.Object.DestroyImmediate(hijo.gameObject);
                    }

                    GameObject trazoGo = BuscarOCrearHijo(nodo.transform, "Trazo · Tinta y agua");
                    trazoGo.transform.localPosition = Vector3.zero;
                    var fuenteTrazo = ObtenerOAgregar<AudioSource>(trazoGo);

                    var gestor = ObtenerOAgregar<SonidoPuesto>(nodo);
                    gestor.Preparar(sim, fuenteTrazo, ruptura, trazo, enlaces.ToArray());
                    montados++;
                }
            }

            return montados;
        }

        /// <summary>
        /// Monta en cada tramo del Regreso los dos bancos de sonido vivo del signo clave de su mundo
        /// (<c>Sonido/MundoN/Banco_&lt;idPersona&gt;.asset</c>), sin simulacro alguno.
        /// </summary>
        public static int MontarRegresoEnEscena(Scene escena)
        {
            if (!escena.IsValid() || !escena.isLoaded) return 0;

            int montados = 0;
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                TramoDeRegreso[] tramos = raiz.GetComponentsInChildren<TramoDeRegreso>(true);
                for (int i = 0; i < tramos.Length; i++)
                {
                    TramoDeRegreso tramo = tramos[i];
                    if (!tramo) continue;

                    (string idA, string idB) = ObtenerIdPersonasClaveDeMundo(tramo.OrdenMundo);
                    BancoSonidoVivo bancoA = CargarBancoDeMundo(tramo.OrdenMundo, idA);
                    BancoSonidoVivo bancoB = CargarBancoDeMundo(tramo.OrdenMundo, idB);

                    GameObject nodo = BuscarOCrearHijo(tramo.transform, "Sonido · Regreso");
                    nodo.transform.position = tramo.Zona ? tramo.Zona.transform.position : tramo.transform.position;

                    // El Regreso nunca lleva simulacros.
                    foreach (SonidoSimulacro sim in tramo.GetComponentsInChildren<SonidoSimulacro>(true))
                        UnityEngine.Object.DestroyImmediate(sim);

                    string nombreA = "Vivo · " + idA;
                    string nombreB = "Vivo · " + idB;
                    GameObject goA = BuscarOCrearHijo(nodo.transform, nombreA);
                    goA.transform.localPosition = Vector3.zero;
                    var vivoA = ObtenerOAgregar<SonidoVivoPuesto>(goA);
                    vivoA.Preparar(bancoA);
                    vivoA.Presencia = 0f;

                    GameObject goB = BuscarOCrearHijo(nodo.transform, nombreB);
                    goB.transform.localPosition = Vector3.zero;
                    var vivoB = ObtenerOAgregar<SonidoVivoPuesto>(goB);
                    vivoB.Preparar(bancoB);
                    vivoB.Presencia = 0f;

                    for (int h = nodo.transform.childCount - 1; h >= 0; h--)
                    {
                        Transform hijo = nodo.transform.GetChild(h);
                        if (hijo.name.StartsWith("Vivo · ", StringComparison.Ordinal)
                            && hijo.name != nombreA && hijo.name != nombreB)
                            UnityEngine.Object.DestroyImmediate(hijo.gameObject);
                    }

                    tramo.PrepararSonido(vivoA, vivoB);
                    montados++;
                }
            }
            return montados;
        }

        public static (string idUsoA, string idUsoB) ObtenerIdPersonasClaveDeMundo(int ordenMundo)
        {
            string[] guids = AssetDatabase.FindAssets("t:DatosDeMundo", new[] { "Assets/PortSemblant/Datos" });
            foreach (string guid in guids)
            {
                var dm = AssetDatabase.LoadAssetAtPath<DatosDeMundo>(AssetDatabase.GUIDToAssetPath(guid));
                // Por identificador: el banco de verbos también declara orden 1.
                if (!dm || dm.idMundo != "mundo-" + ordenMundo || dm.signos == null) continue;
                DatosDeSigno clave = dm.signos.FirstOrDefault(s => s && s.esSignoClave);
                if (clave && clave.usos is { Length: >= 2 })
                    return (clave.usos[0].idPersona, clave.usos[1].idPersona);
            }
            throw new InvalidOperationException($"No se encontró el signo clave con dos usos para el mundo {ordenMundo}.");
        }

        public static BancoSonidoVivo CargarBancoDeMundo(int ordenMundo, string idPersona)
        {
            string ruta = RutaBanco(ordenMundo, idPersona);
            var banco = AssetDatabase.LoadAssetAtPath<BancoSonidoVivo>(ruta);
            if (!banco)
                throw new InvalidOperationException($"Falta BancoSonidoVivo para idPersona '{idPersona}' en {ruta}.");
            return banco;
        }

        static void AsegurarCarpetaMundo(int ordenMundo)
        {
            string carpeta = CarpetaMundo(ordenMundo).TrimEnd('/');
            if (AssetDatabase.IsValidFolder(carpeta)) return;
            AssetDatabase.CreateFolder(ConstruirSonido.Carpeta.TrimEnd('/'), "Mundo" + ordenMundo);
        }

        public static AudioClip[] CargarSimulacrosDeMundo(int ordenMundo)
        {
            if (ordenMundo == 1)
            {
                return new[]
                {
                    CargarEnRaiz("simulacro_a_vitrina"),
                    CargarEnRaiz("simulacro_b_altavoz"),
                    CargarEnRaiz("simulacro_c_espejo"),
                };
            }

            string pref = $"simulacro_m{ordenMundo}_";
            return new[]
            {
                CargarEnMundo(ordenMundo, pref + "a_vitrina"),
                CargarEnMundo(ordenMundo, pref + "b_altavoz"),
                CargarEnMundo(ordenMundo, pref + "c_espejo"),
            };
        }

        public static Dictionary<string, BancoSonidoVivo> CargarBancosDeMundo(int ordenMundo)
        {
            string carpeta = CarpetaMundo(ordenMundo).TrimEnd('/');
            var mapa = new Dictionary<string, BancoSonidoVivo>(StringComparer.Ordinal);
            string[] guids = AssetDatabase.FindAssets("t:BancoSonidoVivo", new[] { carpeta });
            foreach (string guid in guids)
            {
                var banco = AssetDatabase.LoadAssetAtPath<BancoSonidoVivo>(AssetDatabase.GUIDToAssetPath(guid));
                if (banco && !string.IsNullOrWhiteSpace(banco.idPersona))
                    mapa[banco.idPersona] = banco;
            }
            return mapa;
        }

        static SeleccionSimulacro CargarOCrearSeleccion()
        {
            var seleccion = AssetDatabase.LoadAssetAtPath<SeleccionSimulacro>(RutaSeleccion);
            return seleccion ? seleccion : CrearOActualizarDatos();
        }

        static AudioClip CargarEnRaiz(string nombre)
        {
            string ruta = ConstruirSonido.Carpeta + nombre + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
            if (!clip) throw new InvalidOperationException($"Falta el recurso de sonido: {ruta}");
            return clip;
        }

        static AudioClip CargarEnMundo(int ordenMundo, string nombre)
        {
            string carpeta = ordenMundo == 1 ? ConstruirSonido.Carpeta : CarpetaMundo(ordenMundo);
            string ruta = carpeta + nombre + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
            if (!clip) throw new InvalidOperationException($"Falta el recurso de sonido: {ruta}");
            return clip;
        }

        static AudioClip[] CargarSerieEnMundo(int ordenMundo, string prefijo, int cantidad)
        {
            var clips = new AudioClip[cantidad];
            for (int i = 0; i < cantidad; i++)
                clips[i] = CargarEnMundo(ordenMundo, $"{prefijo}{i + 1:00}");
            return clips;
        }

        static Transform BuscarFigura(Scene escena)
        {
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                var mov = raiz.GetComponentInChildren<MovimientoFigura>(true);
                if (mov) return mov.transform;
                var et = raiz.GetComponentInChildren<FiguraEterea>(true);
                if (et) return et.transform;
            }
            return null;
        }

        static GameObject BuscarOCrearRaiz(Scene escena, string nombre)
        {
            foreach (GameObject raiz in escena.GetRootGameObjects())
                if (raiz.name == nombre) return raiz;
            var go = new GameObject(nombre);
            SceneManager.MoveGameObjectToScene(go, escena);
            return go;
        }

        static GameObject BuscarOCrearHijo(Transform padre, string nombre)
        {
            Transform previo = padre.Find(nombre);
            if (previo) return previo.gameObject;
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            return go;
        }

        static T ObtenerOAgregar<T>(GameObject go) where T : Component =>
            go.GetComponent<T>() ? go.GetComponent<T>() : go.AddComponent<T>();
    }
}
