using System;
using PortSemblant.Datos;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Juego
{
    [Serializable]
    public sealed class DistritoCiudadTendida
    {
        public string idMundo;
        public string[] signosClave = Array.Empty<string>();
        public ZonaDeColor zona;
        public TecnicaDeColor tecnica = TecnicaDeColor.Acuarela;
        public Color[] paletaPorDefecto = new Color[4];
    }

    /// <summary>
    /// Vista panorámica de todo el juego desde el Balcón de Ciudad Alta:
    /// instancia cientos de casas en GPU con una sola malla compacta sobre las colinas del cuerpo tendido
    /// y tiñe cada barrio cuyo signo clave ya se rehízo con la paleta elegida, dejando el resto en grisalla.
    /// </summary>
    [ExecuteAlways]
    public sealed class VistaCiudadTendida : MonoBehaviour
    {
        [SerializeField] Mesh mallaCasa;
        [SerializeField] Material[] materialesCasa = Array.Empty<Material>();
        [SerializeField] Vector4[] posicionesCasas = Array.Empty<Vector4>(); // xyz local, w giroY en grados
        [SerializeField] Vector3[] escalasCasas = Array.Empty<Vector3>();
        [SerializeField] DistritoCiudadTendida[] distritos = Array.Empty<DistritoCiudadTendida>();

        Matrix4x4[] matricesMundo;
        Matrix4x4 ultimaMatrizRaiz;
        bool matricesValidas;

        GestorDeMundo gestor;
        bool suscrito;
        int ultimoHashEstado = int.MinValue;

        public int CantidadCasasInstanciadas => posicionesCasas != null ? posicionesCasas.Length : 0;
        public int CantidadDistritos => distritos != null ? distritos.Length : 0;
        public System.Collections.Generic.IReadOnlyList<DistritoCiudadTendida> Distritos => distritos;
        public Mesh MallaCasa => mallaCasa;

        public void Preparar(
            Mesh malla, Material[] materiales,
            Vector4[] posCasas, Vector3[] escCasas,
            DistritoCiudadTendida[] listaDistritos)
        {
            mallaCasa = malla;
            materialesCasa = materiales ?? Array.Empty<Material>();
            posicionesCasas = posCasas ?? Array.Empty<Vector4>();
            escalasCasas = escCasas ?? Array.Empty<Vector3>();
            distritos = listaDistritos ?? Array.Empty<DistritoCiudadTendida>();
            matricesValidas = false;
            ReconstruirMatrices();
        }

        public bool EstaDistritoConColor(string idMundo)
        {
            if (distritos == null || string.IsNullOrEmpty(idMundo)) return false;
            for (int i = 0; i < distritos.Length; i++)
            {
                if (distritos[i] != null && distritos[i].idMundo == idMundo)
                    return distritos[i].zona && distritos[i].zona.Activa;
            }
            return false;
        }

        public Color[] PaletaActivaDeDistrito(string idMundo)
        {
            if (distritos == null || string.IsNullOrEmpty(idMundo)) return null;
            for (int i = 0; i < distritos.Length; i++)
            {
                if (distritos[i] != null && distritos[i].idMundo == idMundo && distritos[i].zona && distritos[i].zona.Activa)
                    return distritos[i].zona.Paleta;
            }
            return null;
        }

        void OnEnable()
        {
            matricesValidas = false;
            ReconstruirMatrices();
            if (Application.isPlaying)
                IntentarConectarGestor();
        }

        void OnDisable()
        {
            DesconectarGestor();
        }

        void Update()
        {
            if (Application.isPlaying)
            {
                if (!suscrito) IntentarConectarGestor();
                if (gestor && gestor.Listo)
                {
                    int hash = CalcularHashEstado(gestor);
                    if (hash != ultimoHashEstado)
                    {
                        ultimoHashEstado = hash;
                        ActualizarManchas(gestor);
                    }
                }
            }

            DibujarCasasInstanciadas();
        }

        public void ActualizarManchas(GestorDeMundo g)
        {
            if (!g || distritos == null) return;

            for (int i = 0; i < distritos.Length; i++)
            {
                DistritoCiudadTendida d = distritos[i];
                if (d == null || !d.zona) continue;

                bool rehecho = EvaluarDistritoRehecho(g, d, out string idSignoRehecho, out Color[] paletaElegida);
                if (rehecho)
                {
                    Color[] pal = (paletaElegida != null && paletaElegida.Length >= 4) ? paletaElegida : d.paletaPorDefecto;
                    d.zona.ConfigurarTiempos(0.01f, 0f);
                    d.zona.Preparar(null, Array.Empty<Renderer>(), pal, d.zona.Alcance, d.tecnica);
                    d.zona.Fijar(d.zona.Total);
                }
                else
                {
                    d.zona.Retirar();
                }
            }
        }

        void IntentarConectarGestor()
        {
            if (suscrito && gestor) return;
            gestor = FindAnyObjectByType<GestorDeMundo>();
            if (!gestor) return;
            gestor.AlSignoRehecho -= AlCambiarEstadoDeJuego;
            gestor.AlSignoRehecho += AlCambiarEstadoDeJuego;
            gestor.AlCambiarDeMundo -= AlCambiarMundo;
            gestor.AlCambiarDeMundo += AlCambiarMundo;
            suscrito = true;
            if (gestor.Listo)
            {
                ultimoHashEstado = CalcularHashEstado(gestor);
                ActualizarManchas(gestor);
            }
        }

        void DesconectarGestor()
        {
            if (gestor)
            {
                gestor.AlSignoRehecho -= AlCambiarEstadoDeJuego;
                gestor.AlCambiarDeMundo -= AlCambiarMundo;
            }
            suscrito = false;
        }

        void AlCambiarEstadoDeJuego(SignoEnEscena _, Gramatica.ResultadoDeSoltar __)
        {
            if (!gestor) return;
            ultimoHashEstado = CalcularHashEstado(gestor);
            ActualizarManchas(gestor);
        }

        void AlCambiarMundo(DatosDeMundo _)
        {
            if (!gestor) return;
            ultimoHashEstado = CalcularHashEstado(gestor);
            ActualizarManchas(gestor);
        }

        int CalcularHashEstado(GestorDeMundo g)
        {
            int h = 17;
            if (g.EstadoPartida?.signosRehechos != null)
            {
                h = h * 31 + g.EstadoPartida.signosRehechos.Count;
                for (int i = 0; i < g.EstadoPartida.signosRehechos.Count; i++)
                {
                    SignoGuardado s = g.EstadoPartida.signosRehechos[i];
                    if (s == null) continue;
                    h = h * 31 + (s.idMundo != null ? s.idMundo.GetHashCode() : 0);
                    h = h * 31 + (s.idSigno != null ? s.idSigno.GetHashCode() : 0);
                    h = h * 31 + (s.idPersona != null ? s.idPersona.GetHashCode() : 0);
                    h = h * 31 + (s.forma != null ? s.forma.GetHashCode() : 0);
                    h = h * 31 + (s.paleta != null ? s.paleta.GetHashCode() : 0);
                    if (s.paletaColores is { Length: > 0 })
                        h = h * 31 + s.paletaColores[0].GetHashCode();
                }
            }
            if (g.Gramatica?.SignosRehechos != null)
            {
                h = h * 31 + g.Gramatica.SignosRehechos.Count;
                foreach (var par in g.Gramatica.SignosRehechos)
                    h = h * 31 + (par.Value?.Paleta != null ? par.Value.Paleta.GetHashCode() : 0);
            }
            return h;
        }

        static bool EvaluarDistritoRehecho(
            GestorDeMundo g, DistritoCiudadTendida d, out string idSignoEncontrado, out Color[] paleta)
        {
            idSignoEncontrado = null;
            paleta = null;

            DatosDeMundo datosMundo = BuscarDatosDeMundo(g, d.idMundo);

            // 1. Comprueba primero el signo pigmento / signos clave declarados en DatosDeMundo (si está cargado).
            if (datosMundo != null)
            {
                if (!string.IsNullOrWhiteSpace(datosMundo.idSignoPigmento) &&
                    g.EstaSignoRehechoEnPartida(d.idMundo, datosMundo.idSignoPigmento))
                {
                    idSignoEncontrado = datosMundo.idSignoPigmento;
                }
                else if (datosMundo.signosClaveRequeridos != null)
                {
                    for (int i = 0; i < datosMundo.signosClaveRequeridos.Length; i++)
                    {
                        string id = datosMundo.signosClaveRequeridos[i];
                        if (!string.IsNullOrWhiteSpace(id) && g.EstaSignoRehechoEnPartida(d.idMundo, id))
                        {
                            idSignoEncontrado = id;
                            break;
                        }
                    }
                }
            }

            // 2. Comprueba los signos clave configurados en el propio distrito (sirve aunque otro mundo aún no esté en Build).
            if (idSignoEncontrado == null && d.signosClave != null)
            {
                for (int i = 0; i < d.signosClave.Length; i++)
                {
                    string id = d.signosClave[i];
                    if (!string.IsNullOrWhiteSpace(id) && g.EstaSignoRehechoEnPartida(d.idMundo, id))
                    {
                        idSignoEncontrado = id;
                        break;
                    }
                }
            }

            if (idSignoEncontrado == null) return false;

            paleta = ResolverPaletaElegida(g, datosMundo, d, idSignoEncontrado);
            return true;
        }

        static Color[] ResolverPaletaElegida(
            GestorDeMundo g, DatosDeMundo datosMundo, DistritoCiudadTendida d, string idSigno)
        {
            // A. Si es el mundo activo, lee la paleta viva directamente del signo en escena.
            if (g.MundoActivo != null && g.MundoActivo.idMundo == d.idMundo)
            {
                SignoEnEscena enEscena = g.BuscarSignoEnEscena(idSigno);
                if (enEscena && enEscena.ZonaActiva && enEscena.ZonaActiva.Paleta is { Length: >= 4 })
                    return enEscena.ZonaActiva.Paleta;
            }

            // B. Lee la elección guardada en memoria o en disco (respetando primero la paleta exacta guardada).
            SignoGuardado guardado = g.BuscarSignoGuardadoEnPartida(d.idMundo, idSigno);
            if (guardado != null && guardado.paletaColores is { Length: >= 4 } && TieneColorVisible(guardado.paletaColores))
            {
                var copia = new Color[4];
                for (int i = 0; i < 4; i++) copia[i] = guardado.paletaColores[i];
                return copia;
            }

            // C. Busca la paleta exacta declarada en DatosDeMundo / DatosDeSigno para la persona o paleta elegida.
            if (datosMundo != null)
            {
                DatosDeSigno ds = datosMundo.BuscarSigno(idSigno);
                if (ds != null && ds.usos != null)
                {
                    if (guardado != null)
                    {
                        for (int i = 0; i < ds.usos.Length; i++)
                        {
                            UsoDato u = ds.usos[i];
                            if (u == null || u.paleta == null || u.paleta.Length < 4) continue;
                            if ((!string.IsNullOrEmpty(guardado.paleta) && u.idPaleta == guardado.paleta) ||
                                (!string.IsNullOrEmpty(guardado.idPersona) && u.idPersona == guardado.idPersona))
                                return u.paleta;
                        }
                    }
                    if (ds.usos.Length > 0 && ds.usos[0]?.paleta is { Length: >= 4 })
                        return ds.usos[0].paleta;
                }
            }

            // D. Si la partida guarda el pigmento del mundo (manchasPorMundo), deriva una paleta fiel.
            if (g.EstadoPartida != null && g.EstadoPartida.BuscarManchaDeMundo(d.idMundo, out Color pig) && pig.a > 0.1f)
            {
                Color[] def = d.paletaPorDefecto is { Length: >= 4 } ? d.paletaPorDefecto : new[] { pig, Color.yellow, Color.cyan, Color.white };
                return new[]
                {
                    pig,
                    Color.Lerp(pig, def[1], 0.65f),
                    def[2],
                    def[3],
                };
            }

            return d.paletaPorDefecto;
        }

        static bool TieneColorVisible(Color[] cols)
        {
            for (int i = 0; i < Mathf.Min(4, cols.Length); i++)
                if (cols[i].r + cols[i].g + cols[i].b > 0.02f)
                    return true;
            return false;
        }

        static DatosDeMundo BuscarDatosDeMundo(GestorDeMundo g, string idMundo)
        {
            if (g == null || g.Mundos == null || string.IsNullOrEmpty(idMundo)) return null;
            for (int i = 0; i < g.Mundos.Count; i++)
                if (g.Mundos[i] && g.Mundos[i].idMundo == idMundo)
                    return g.Mundos[i];
            return null;
        }

        void ReconstruirMatrices()
        {
            int n = posicionesCasas != null ? posicionesCasas.Length : 0;
            if (n == 0)
            {
                matricesMundo = Array.Empty<Matrix4x4>();
                matricesValidas = true;
                return;
            }
            if (matricesMundo == null || matricesMundo.Length != n)
                matricesMundo = new Matrix4x4[n];

            Matrix4x4 raiz = transform.localToWorldMatrix;
            ultimaMatrizRaiz = raiz;
            for (int i = 0; i < n; i++)
            {
                Vector4 p = posicionesCasas[i];
                Vector3 esc = (escalasCasas != null && i < escalasCasas.Length) ? escalasCasas[i] : Vector3.one;
                Matrix4x4 local = Matrix4x4.TRS(new Vector3(p.x, p.y, p.z), Quaternion.Euler(0f, p.w, 0f), esc);
                matricesMundo[i] = raiz * local;
            }
            matricesValidas = true;
        }

        void DibujarCasasInstanciadas()
        {
            if (!mallaCasa || materialesCasa == null || materialesCasa.Length == 0) return;
            if (posicionesCasas == null || posicionesCasas.Length == 0) return;

            if (!matricesValidas || ultimaMatrizRaiz != transform.localToWorldMatrix)
                ReconstruirMatrices();

            int subMallas = Mathf.Min(mallaCasa.subMeshCount, materialesCasa.Length);
            int total = matricesMundo.Length;
            int capa = gameObject.layer;

            // Dibuja en lotes GPU (límite 1023 instancias por llamada).
            const int maxLote = 1023;
            for (int s = 0; s < subMallas; s++)
            {
                Material mat = materialesCasa[s];
                if (!mat) continue;
                if (!mat.enableInstancing) mat.enableInstancing = true;

                if (total <= maxLote)
                {
                    Graphics.DrawMeshInstanced(mallaCasa, s, mat, matricesMundo, total, null, ShadowCastingMode.Off, true, capa);
                }
                else
                {
                    for (int offset = 0; offset < total; offset += maxLote)
                    {
                        int cuenta = Mathf.Min(maxLote, total - offset);
                        var lote = new Matrix4x4[cuenta];
                        Array.Copy(matricesMundo, offset, lote, 0, cuenta);
                        Graphics.DrawMeshInstanced(mallaCasa, s, mat, lote, cuenta, null, ShadowCastingMode.Off, true, capa);
                    }
                }
            }
        }
    }
}
