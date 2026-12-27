using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Muestra sobre el caballete de la oficina vacía de Le Catalogue el primer cuadro que encuadró
    /// quien juega en el Mundo 1, con acabado impreso de simulacro. Si el archivo falta o está dañado,
    /// conserva intacta la lámina fija de respaldo (<c>M4_Imp_PrimerCuadro</c>).
    /// </summary>
    public sealed class CuadroDelJugadorEnVenta : MonoBehaviour
    {
        const string ShaderImpresoMundo4 = "PortSemblant/Mundo4/ImpresoTextura";
        const string ShaderImpresoRespaldo = "PortSemblant/ImpresoTextura";

        static readonly int IdMainTex = Shader.PropertyToID("_MainTex");
        static readonly int IdCede = Shader.PropertyToID("_Cede");
        static readonly int IdEstiloImpreso = Shader.PropertyToID("_EstiloImpreso");

        [SerializeField] Renderer lienzoBase;
        [SerializeField] Vector3 posicionFotoLocal = new(0f, 0.086f, -0.009f);
        [SerializeField] Vector2 tamanoFotoLocal = new(1.344f, 0.756f);

        GameObject fotoGo;
        MeshRenderer rendererFoto;
        Mesh mallaFoto;
        Material materialFoto;
        Texture2D texturaFoto;

        GestorDeMundo gestor;
        CapturadorPrimerCuadro capturador;
        bool suscrito;

        public bool MuestraCuadroDelJugador => fotoGo && fotoGo.activeSelf && texturaFoto != null;
        public bool UsaLaminaFija => !MuestraCuadroDelJugador;
        public Material MaterialCuadroJugador => materialFoto;
        public Texture2D TexturaCargada => texturaFoto;
        public Renderer RendererFoto => rendererFoto;
        public Renderer LienzoBase => lienzoBase;

        public void Preparar(Renderer baseRenderer, Vector3 posLocal, Vector2 tamLocal)
        {
            lienzoBase = baseRenderer;
            posicionFotoLocal = posLocal;
            tamanoFotoLocal = tamLocal;
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            IntentarConectarGestor();
            if (gestor != null)
                ActualizarDesde(gestor.Progreso);
            else
                ActualizarDesde(new ProgresoDePartida());
        }

        void OnDisable()
        {
            DesconectarGestor();
        }

        void OnDestroy()
        {
            DesconectarGestor();
            LimpiarRecursosFoto();
        }

        /// <summary>
        /// Carga el primer cuadro desde el almacenamiento de la partida.
        /// Devuelve verdadero si se muestra la captura del jugador y falso si se mantiene la lámina fija.
        /// </summary>
        public bool ActualizarDesde(ProgresoDePartida progreso)
        {
            if (progreso == null || !progreso.IntentarCargarPrimerCuadro(out Texture2D nuevaTextura))
            {
                MostrarLaminaFija();
                return false;
            }

            AsegurarSoporteFoto();
            if (!rendererFoto || !materialFoto)
            {
                DestruirObjeto(nuevaTextura);
                MostrarLaminaFija();
                return false;
            }

            if (texturaFoto && texturaFoto != nuevaTextura)
                DestruirObjeto(texturaFoto);

            texturaFoto = nuevaTextura;
            materialFoto.SetTexture(IdMainTex, texturaFoto);
            materialFoto.SetFloat(IdCede, 0f);
            materialFoto.SetFloat(IdEstiloImpreso, 1f);

            fotoGo.transform.localPosition = posicionFotoLocal;
            fotoGo.transform.localRotation = Quaternion.identity;
            fotoGo.transform.localScale = new Vector3(tamanoFotoLocal.x, tamanoFotoLocal.y, 1f);
            fotoGo.SetActive(true);
            return true;
        }

        public void MostrarLaminaFija()
        {
            if (fotoGo) fotoGo.SetActive(false);
            if (texturaFoto)
            {
                DestruirObjeto(texturaFoto);
                texturaFoto = null;
            }
        }

        void IntentarConectarGestor()
        {
            if (suscrito && gestor) return;
            gestor = FindAnyObjectByType<GestorDeMundo>();
            if (!gestor) return;

            gestor.AlCambiarDeMundo -= AlCambiarMundo;
            gestor.AlCambiarDeMundo += AlCambiarMundo;
            capturador = gestor.CapturadorPrimerCuadro;
            if (capturador)
            {
                capturador.AlGuardarPrimerCuadro -= AlGuardarNuevaCaptura;
                capturador.AlGuardarPrimerCuadro += AlGuardarNuevaCaptura;
            }
            suscrito = true;
        }

        void DesconectarGestor()
        {
            if (gestor) gestor.AlCambiarDeMundo -= AlCambiarMundo;
            if (capturador) capturador.AlGuardarPrimerCuadro -= AlGuardarNuevaCaptura;
            suscrito = false;
        }

        void AlCambiarMundo(Datos.DatosDeMundo _)
        {
            if (gestor) ActualizarDesde(gestor.Progreso);
        }

        void AlGuardarNuevaCaptura()
        {
            if (gestor) ActualizarDesde(gestor.Progreso);
        }

        void AsegurarSoporteFoto()
        {
            if (!fotoGo)
            {
                fotoGo = new GameObject("FotoPrimerCuadro") { hideFlags = HideFlags.DontSave };
                fotoGo.layer = gameObject.layer;
                fotoGo.transform.SetParent(transform, false);

                mallaFoto = CrearMallaCuadroImpreso();
                fotoGo.AddComponent<MeshFilter>().sharedMesh = mallaFoto;
                rendererFoto = fotoGo.AddComponent<MeshRenderer>();
                rendererFoto.shadowCastingMode = ShadowCastingMode.Off;
                rendererFoto.receiveShadows = false;
            }

            if (!materialFoto)
            {
                Shader shader = Shader.Find(ShaderImpresoMundo4) ?? Shader.Find(ShaderImpresoRespaldo);
                if (!shader) return;
                materialFoto = new Material(shader)
                {
                    name = "Mat_PrimerCuadroJugador_Impreso",
                    hideFlags = HideFlags.DontSave,
                };
                materialFoto.SetFloat(IdCede, 0f);
                materialFoto.SetFloat(IdEstiloImpreso, 1f);
                rendererFoto.sharedMaterial = materialFoto;
            }
        }

        void LimpiarRecursosFoto()
        {
            if (fotoGo) DestruirObjeto(fotoGo);
            if (materialFoto) DestruirObjeto(materialFoto);
            if (mallaFoto) DestruirObjeto(mallaFoto);
            if (texturaFoto) DestruirObjeto(texturaFoto);
            fotoGo = null;
            rendererFoto = null;
            materialFoto = null;
            mallaFoto = null;
            texturaFoto = null;
        }

        static Mesh CrearMallaCuadroImpreso()
        {
            var malla = new Mesh
            {
                name = "CuadroPrimerCuadroImpreso",
                hideFlags = HideFlags.DontSave,
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f),
                },
                normals = new[]
                {
                    Vector3.back, Vector3.back, Vector3.back, Vector3.back,
                },
                uv = new[]
                {
                    Vector2.zero, Vector2.right, Vector2.up, Vector2.one,
                },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
            malla.RecalculateBounds();
            return malla;
        }

        static void DestruirObjeto(UnityEngine.Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
