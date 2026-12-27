using System.Collections.Generic;
using PortSemblant.Marco;
using UnityEngine;
using UnityEngine.Rendering;

namespace PortSemblant.Juego
{
    /// <summary>
    /// Dibuja en el cuadro el punto de tinta, el trazo vivo nacido del hilo de la figura
    /// y los vínculos del intento actual siempre legibles de extremo a extremo por delante de postes y personas.
    /// </summary>
    public sealed class TrazadorDeTinta : MonoBehaviour
    {
        static readonly int IdImpreso = Shader.PropertyToID("_Impreso");
        static readonly int IdOpacidad = Shader.PropertyToID("_Opacidad");
        static readonly int IdPulso = Shader.PropertyToID("_Pulso");
        static readonly int IdFiloPapel = Shader.PropertyToID("_FiloPapel");
        static readonly int IdPruebaZ = Shader.PropertyToID("_PruebaZ");
        static readonly int IdEstado = Shader.PropertyToID("_Estado");

        readonly List<LineRenderer> lineasVinculo = new();
        LineRenderer lineaViva;
        Material matViva;
        Transform puntoTinta;
        MeshRenderer rendererPunto;
        MaterialPropertyBlock bloque;
        Shader shaderLinea;

        public bool LineaVivaActiva => lineaViva && lineaViva.enabled;

        void Awake()
        {
            shaderLinea = Shader.Find("PortSemblant/LineaDeVinculo");
            bloque = new MaterialPropertyBlock();
            CrearObjetos();
            OcultarTodo();
        }

        public void OcultarTodo()
        {
            if (lineaViva) lineaViva.enabled = false;
            if (puntoTinta) puntoTinta.gameObject.SetActive(false);
            for (int i = 0; i < lineasVinculo.Count; i++)
                if (lineasVinculo[i]) lineasVinculo[i].enabled = false;
        }

        public void MostrarPuntoDeTinta(Vector3 posMundo, bool enfocado)
        {
            if (!puntoTinta) CrearObjetos();
            puntoTinta.gameObject.SetActive(true);
            puntoTinta.position = posMundo;
            puntoTinta.localScale = Vector3.one * (enfocado ? 0.22f : 0.16f);

            rendererPunto.GetPropertyBlock(bloque);
            bloque.SetFloat(IdEstado, 2f);
            bloque.SetFloat(IdOpacidad, 0.96f);
            bloque.SetFloat(IdPulso, enfocado ? 1f : 0f);
            rendererPunto.SetPropertyBlock(bloque);
        }

        public void OcultarPuntoDeTinta()
        {
            if (puntoTinta) puntoTinta.gameObject.SetActive(false);
        }

        /// <summary>Dibuja la línea viva que nace del hilo de la figura, pasa por el elemento de origen y llega al punto de tinta.</summary>
        public void ActualizarTrazoVivo(Vector3 origenHilo, Vector3 origenElemento, Vector3 destino, bool debil, float pulso)
        {
            if (!lineaViva) CrearObjetos();
            lineaViva.enabled = true;
            lineaViva.widthMultiplier = debil ? 0.080f : 0.068f;

            matViva.SetFloat(IdImpreso, debil ? 1f : 0f);
            matViva.SetFloat(IdOpacidad, 0.98f);
            matViva.SetFloat(IdPulso, pulso);
            matViva.SetFloat(IdFiloPapel, 1f);
            matViva.SetFloat(IdPruebaZ, (float)CompareFunction.Always);

            const int tramoHilo = 8;
            const int tramoTrazo = 16;
            lineaViva.positionCount = tramoHilo + tramoTrazo;
            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float pasoT = reducir ? 0f : Mathf.Floor(Time.time * 4f) * 1.13f;
            float ampTemblor = reducir ? 0f : 0.045f;

            for (int i = 0; i < tramoHilo; i++)
            {
                float t = (float)i / tramoHilo;
                Vector3 p = Vector3.Lerp(origenHilo, origenElemento, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * 0.14f;
                lineaViva.SetPosition(i, p);
            }

            float largo = Vector3.Distance(origenElemento, destino);
            for (int i = 0; i < tramoTrazo; i++)
            {
                float t = (float)i / (tramoTrazo - 1);
                Vector3 p = Vector3.Lerp(origenElemento, destino, t);
                if (!debil)
                {
                    float arco = Mathf.Sin(t * Mathf.PI);
                    p.y += arco * Mathf.Min(0.24f, largo * 0.09f);
                    float n = (Mathf.PerlinNoise(t * 5.2f + pasoT, 3.1f) - 0.5f) * ampTemblor * arco;
                    p += Vector3.up * n;
                }
                lineaViva.SetPosition(tramoHilo + i, p);
            }
        }

        public void OcultarTrazoVivo()
        {
            if (lineaViva) lineaViva.enabled = false;
        }

        /// <summary>Dibuja los vínculos fijados en el cuadro siempre por delante; si la firmeza es débil se vuelven impresos y rígidos.</summary>
        public void ActualizarVinculos(IReadOnlyList<(Vector3 a, Vector3 b)> segmentos, bool debil, float pulso)
        {
            int necesarios = segmentos?.Count ?? 0;
            while (lineasVinculo.Count < necesarios)
                lineasVinculo.Add(CrearLinea("Vinculo_" + lineasVinculo.Count));

            bool reducir = OpcionesDelJuego.ReducirMovimiento;
            float pasoT = reducir ? 0f : Mathf.Floor(Time.time * 4f) * 1.31f;
            float ampTemblor = reducir ? 0f : 0.042f;

            for (int i = 0; i < lineasVinculo.Count; i++)
            {
                LineRenderer lr = lineasVinculo[i];
                if (i >= necesarios)
                {
                    lr.enabled = false;
                    continue;
                }

                lr.enabled = true;
                lr.widthMultiplier = debil ? 0.084f : 0.068f;
                Material m = lr.sharedMaterial;
                m.SetFloat(IdImpreso, debil ? 1f : 0f);
                m.SetFloat(IdOpacidad, 0.98f);
                m.SetFloat(IdPulso, pulso);
                m.SetFloat(IdFiloPapel, 1f);
                m.SetFloat(IdPruebaZ, (float)CompareFunction.Always);

                Vector3 pa = segmentos[i].a;
                Vector3 pb = segmentos[i].b;
                float dist = Vector3.Distance(pa, pb);
                const int puntos = 18;
                lr.positionCount = puntos;

                for (int k = 0; k < puntos; k++)
                {
                    float t = (float)k / (puntos - 1);
                    Vector3 p = Vector3.Lerp(pa, pb, t);
                    if (!debil)
                    {
                        float arco = Mathf.Sin(t * Mathf.PI);
                        p.y += arco * Mathf.Min(0.28f, dist * 0.11f);
                        float temblor = (Mathf.PerlinNoise(t * 6.0f + pasoT + i * 2.1f, 1.7f) - 0.5f) * ampTemblor * arco;
                        p += Vector3.up * temblor;
                    }
                    lr.SetPosition(k, p);
                }
            }
        }

        void CrearObjetos()
        {
            if (!lineaViva)
            {
                lineaViva = CrearLinea("TrazoVivo");
                matViva = lineaViva.sharedMaterial;
            }
            if (!puntoTinta)
            {
                var go = new GameObject("PuntoDeTinta");
                go.hideFlags = HideFlags.DontSave;
                go.layer = OclusionCamara.CapaIgnorarRayos;
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = PuntoDeElemento.ObtenerCuadro();
                rendererPunto = go.AddComponent<MeshRenderer>();
                rendererPunto.sharedMaterial = PuntoDeElemento.ObtenerMaterial();
                rendererPunto.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rendererPunto.receiveShadows = false;
                puntoTinta = go.transform;
            }
        }

        LineRenderer CrearLinea(string nombre)
        {
            var go = new GameObject(nombre);
            go.hideFlags = HideFlags.DontSave;
            go.layer = OclusionCamara.CapaIgnorarRayos;
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCornerVertices = 4;
            lr.numCapVertices = 4;
            lr.textureMode = LineTextureMode.Stretch;
            var mat = new Material(shaderLinea) { hideFlags = HideFlags.DontSave };
            mat.SetFloat(IdPruebaZ, (float)CompareFunction.Always);
            lr.sharedMaterial = mat;
            return lr;
        }

        void OnDestroy()
        {
            if (matViva) Destroy(matViva);
            for (int i = 0; i < lineasVinculo.Count; i++)
                if (lineasVinculo[i] && lineasVinculo[i].sharedMaterial)
                    Destroy(lineasVinculo[i].sharedMaterial);
        }
    }
}
