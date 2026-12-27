using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Captura sin interfaz y sin tirones el primer signo cooptado que encuadra el jugador en el Mundo 1
    /// y lo guarda en un archivo pequeño junto a la partida para mostrarlo impreso en la oficina del Mundo 4.
    /// </summary>
    public sealed class CapturadorPrimerCuadro : MonoBehaviour
    {
        public const int AnchoCaptura = 512;
        public const int AltoCaptura = 288;
        public const int CalidadJpg = 80;

        GestorDeMundo gestor;
        bool capturaEnCurso;
        RenderTexture rtActiva;
        int generacionCaptura = -1;

        readonly List<Canvas> lienzosOcultos = new();

        public event Action AlGuardarPrimerCuadro;

        public bool CapturaEnCurso => capturaEnCurso;
        public bool TieneCapturaEnDisco => gestor != null && gestor.Progreso.ExistePrimerCuadro;

        public void Preparar(GestorDeMundo g) => gestor = g;

        public bool DebeCapturarPara(SignoEnEscena signo)
        {
            if (!gestor || !signo || !signo.Datos || signo.EstaRehecho) return false;
            if (gestor.MundoActivo == null) return false;
            if (gestor.MundoActivo.orden != 1 && !string.Equals(gestor.MundoActivo.idMundo, "mundo-1", StringComparison.Ordinal))
                return false;
            if (capturaEnCurso || gestor.Progreso.ExistePrimerCuadro) return false;
            return true;
        }

        /// <summary>
        /// Toma la captura limpia del signo en el encuadre exacto 16:9 (sin marcas, trazos ni menús)
        /// usando lectura asíncrona de GPU cuando está disponible.
        /// </summary>
        public bool IntentarCapturar(SignoEnEscena signo, bool forzarSincrono = false)
        {
            if (!DebeCapturarPara(signo)) return false;

            Camera cam = gestor.Camara ? gestor.Camara.GetComponent<Camera>() : Camera.main;
            if (!cam || !signo.Encuadrable) return false;

            float aspecto = AnchoCaptura / (float)AltoCaptura;
            signo.Encuadrable.CalcularCuadro(
                aspecto,
                out Vector3 posCuadro,
                out Quaternion rotCuadro,
                out float fovCuadro,
                OclusionCamara.MascaraPorDefecto,
                gestor.Figura ? gestor.Figura.transform : null);

            GraphicsFormat formato = QualitySettings.activeColorSpace == ColorSpace.Linear
                ? GraphicsFormat.R8G8B8A8_SRGB
                : GraphicsFormat.R8G8B8A8_UNorm;

            var desc = new RenderTextureDescriptor(AnchoCaptura, AltoCaptura, formato, 24)
            {
                msaaSamples = 1,
                useMipMap = false,
                autoGenerateMips = false,
            };
            RenderTexture rt = RenderTexture.GetTemporary(desc);
            rt.wrapMode = TextureWrapMode.Clamp;
            rt.filterMode = FilterMode.Bilinear;

            Vector3 posPrevia = cam.transform.position;
            Quaternion rotPrevia = cam.transform.rotation;
            float fovPrevio = cam.fieldOfView;
            RenderTexture targetPrevio = cam.targetTexture;

            OcultarInterfazEnMundo(signo);
            try
            {
                cam.transform.SetPositionAndRotation(posCuadro, rotCuadro);
                cam.fieldOfView = fovCuadro;
                cam.targetTexture = rt;
                cam.Render();
            }
            finally
            {
                cam.targetTexture = targetPrevio;
                cam.transform.SetPositionAndRotation(posPrevia, rotPrevia);
                cam.fieldOfView = fovPrevio;
                cam.ResetAspect();
                RestaurarLienzosOcultos();
            }

            int gen = gestor.Progreso.GeneracionReinicio;
            bool usarAsincrono = !forzarSincrono && SystemInfo.supportsAsyncGPUReadback && Application.isPlaying;
            if (usarAsincrono)
            {
                capturaEnCurso = true;
                rtActiva = rt;
                generacionCaptura = gen;
                AsyncGPUReadback.Request(rt, 0, formato, req => AlCompletarLectura(req, rt, formato, gen));
                return true;
            }

            bool guardado = LeerYGuardarSincrono(rt, gen);
            RenderTexture.ReleaseTemporary(rt);
            if (guardado) AlGuardarPrimerCuadro?.Invoke();
            return guardado;
        }

        /// <summary>Fuerza la finalización de una lectura asíncrona en curso antes de salir o cambiar de mundo.</summary>
        public void CompletarPendiente()
        {
            if (!capturaEnCurso) return;
            AsyncGPUReadback.WaitAllRequests();
        }

        /// <summary>Cancela cualquier captura pendiente (por ejemplo al empezar una partida nueva).</summary>
        public void CancelarCaptura()
        {
            capturaEnCurso = false;
            generacionCaptura = -1;
            rtActiva = null;
        }

        void OnApplicationQuit() => CompletarPendiente();

        void OnDestroy() => CancelarCaptura();

        void AlCompletarLectura(AsyncGPUReadbackRequest req, RenderTexture rt, GraphicsFormat formato, int gen)
        {
            if (rtActiva == rt) rtActiva = null;
            RenderTexture.ReleaseTemporary(rt);
            capturaEnCurso = false;

            if (req.hasError || !gestor) return;
            if (gen != generacionCaptura || gen != gestor.Progreso.GeneracionReinicio) return;

            NativeArray<byte> datos = req.GetData<byte>();
            int esperado = AnchoCaptura * AltoCaptura * 4;
            if (!datos.IsCreated || datos.Length < esperado) return;

            byte[] copia = datos.ToArray();
            byte[] jpg = ImageConversion.EncodeArrayToJPG(copia, formato, AnchoCaptura, AltoCaptura, 0, CalidadJpg);
            if (gestor.Progreso.GuardarPrimerCuadro(jpg, gen))
                AlGuardarPrimerCuadro?.Invoke();
        }

        bool LeerYGuardarSincrono(RenderTexture rt, int gen)
        {
            if (!gestor || gen != gestor.Progreso.GeneracionReinicio) return false;

            RenderTexture activaPrevia = RenderTexture.active;
            Texture2D tex = null;
            try
            {
                RenderTexture.active = rt;
                tex = new Texture2D(AnchoCaptura, AltoCaptura, TextureFormat.RGBA32, mipChain: false);
                tex.ReadPixels(new Rect(0, 0, AnchoCaptura, AltoCaptura), 0, 0, recalculateMipMaps: false);
                tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                byte[] jpg = tex.EncodeToJPG(CalidadJpg);
                return gestor.Progreso.GuardarPrimerCuadro(jpg, gen);
            }
            finally
            {
                RenderTexture.active = activaPrevia;
                if (tex)
                {
                    if (Application.isPlaying) Destroy(tex);
                    else DestroyImmediate(tex);
                }
            }
        }

        void OcultarInterfazEnMundo(SignoEnEscena signo)
        {
            signo.OcultarMarcasDeElementos();
            lienzosOcultos.Clear();
            // Los Canvas en ScreenSpaceOverlay nunca se dibujan en targetTexture; ocultamos los de cámara o mundo.
            Canvas[] lienzos = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            for (int i = 0; i < lienzos.Length; i++)
            {
                Canvas c = lienzos[i];
                if (!c || !c.enabled || c.renderMode == RenderMode.ScreenSpaceOverlay) continue;
                c.enabled = false;
                lienzosOcultos.Add(c);
            }
        }

        void RestaurarLienzosOcultos()
        {
            for (int i = 0; i < lienzosOcultos.Count; i++)
                if (lienzosOcultos[i]) lienzosOcultos[i].enabled = true;
            lienzosOcultos.Clear();
        }
    }
}
