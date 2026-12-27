using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant
{
    /// <summary>
    /// Datos de un encuadre compuesto: volumen de activación, posición de cámara, mirada, campo de visión y margen de giro.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Encuadre : MonoBehaviour
    {
        [SerializeField] int orden;
        [SerializeField] int prioridad;
        [SerializeField] Vector3 ancla;
        [SerializeField] Vector3 posicionCamara = new(0f, 3f, -8f);
        [SerializeField] Vector3 mirada = new(0f, 1.5f, 4f);
        [SerializeField, Range(20f, 75f)] float campoDeVision = 44f;
        [SerializeField] Vector2 margenGiro = new(16f, 9f);

        static readonly List<Encuadre> activos = new();
        BoxCollider volumen;

        public static IReadOnlyList<Encuadre> Activos => activos;

        public BoxCollider Volumen => volumen ? volumen : volumen = GetComponent<BoxCollider>();
        public int Orden => orden;
        public int Prioridad => prioridad;
        public Vector3 AnclaMundo => transform.TransformPoint(ancla);
        public Vector3 PosicionMundo => transform.TransformPoint(posicionCamara);
        public Vector3 MiradaMundo => transform.TransformPoint(mirada);
        public float CampoDeVision => campoDeVision;
        public Vector2 MargenGiro => new(Mathf.Max(0f, margenGiro.x), Mathf.Max(0f, margenGiro.y));

        public Quaternion RotacionBase
        {
            get
            {
                Vector3 dir = MiradaMundo - PosicionMundo;
                return dir.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : transform.rotation;
            }
        }

        /// <summary>Devuelve todos los encuadres disponibles, tanto en juego como en edición.</summary>
        public static void Recoger(List<Encuadre> destino)
        {
            destino.Clear();
            if (activos.Count > 0)
            {
                for (int i = 0; i < activos.Count; i++)
                    if (activos[i]) destino.Add(activos[i]);
                return;
            }
            destino.AddRange(FindObjectsByType<Encuadre>(FindObjectsSortMode.None));
        }

        public void Preparar(
            Vector3 centroVolumen, Vector3 tamanoVolumen, Vector3 anclaMundo,
            Vector3 posicionCamaraMundo, Vector3 miradaMundo,
            float fov, Vector2 margen, int ordenRecorrido = 0, int prioridadVolumen = 0)
        {
            transform.SetPositionAndRotation(centroVolumen, Quaternion.identity);
            BoxCollider col = Volumen;
            col.isTrigger = true;
            col.center = Vector3.zero;
            col.size = tamanoVolumen;
            ancla = transform.InverseTransformPoint(anclaMundo);
            posicionCamara = transform.InverseTransformPoint(posicionCamaraMundo);
            mirada = transform.InverseTransformPoint(miradaMundo);
            campoDeVision = Mathf.Clamp(fov, 20f, 75f);
            margenGiro = new Vector2(Mathf.Max(0f, margen.x), Mathf.Max(0f, margen.y));
            orden = ordenRecorrido;
            prioridad = prioridadVolumen;
        }

        public bool Contiene(Vector3 puntoMundo)
        {
            BoxCollider col = Volumen;
            Vector3 local = transform.InverseTransformPoint(puntoMundo) - col.center;
            Vector3 medio = col.size * 0.5f;
            return Mathf.Abs(local.x) <= medio.x && Mathf.Abs(local.y) <= medio.y && Mathf.Abs(local.z) <= medio.z;
        }

        public float DistanciaAlVolumen(Vector3 puntoMundo)
        {
            BoxCollider col = Volumen;
            Vector3 local = transform.InverseTransformPoint(puntoMundo) - col.center;
            Vector3 medio = col.size * 0.5f;
            Vector3 cercano = new(
                Mathf.Clamp(local.x, -medio.x, medio.x),
                Mathf.Clamp(local.y, -medio.y, medio.y),
                Mathf.Clamp(local.z, -medio.z, medio.z));
            return (local - cercano).sqrMagnitude;
        }

        void OnEnable()
        {
            Volumen.isTrigger = true;
            if (!activos.Contains(this)) activos.Add(this);
        }

        void OnDisable() => activos.Remove(this);

        void OnDrawGizmosSelected()
        {
            BoxCollider col = Volumen;
            Gizmos.color = new Color(0.2f, 0.7f, 0.9f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(col.center, col.size);
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color(0.95f, 0.75f, 0.2f, 0.9f);
            Gizmos.DrawSphere(PosicionMundo, 0.25f);
            Gizmos.DrawLine(PosicionMundo, MiradaMundo);
            Gizmos.color = new Color(0.3f, 0.9f, 0.5f, 0.9f);
            Gizmos.DrawWireSphere(AnclaMundo, 0.35f);
        }
    }
}
