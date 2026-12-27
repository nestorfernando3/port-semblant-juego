using System.Collections.Generic;
using UnityEngine;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Enlaza los huesos estándar exportados por Blender y aplica rotaciones en espacio de la raíz
    /// conservando la pose de reposo exacta de cada cuerpo.
    /// </summary>
    public sealed class EsqueletoPersonaje
    {
        struct Hueso
        {
            public Transform Transform;
            public Quaternion ReposoLocal;
            public Quaternion ReposoEnRaiz;
            public Vector3 PosicionReposoLocal;
        }

        readonly Transform raiz;
        readonly Dictionary<string, Hueso> huesos = new();

        public Transform Cabeza => ObtenerTransform("Cabeza");
        public Transform Pecho => ObtenerTransform("Pecho");
        public Transform ManoD => ObtenerTransform("Mano.D");
        public Transform ManoI => ObtenerTransform("Mano.I");
        public int CantidadHuesos => huesos.Count;

        static string Normalizar(string nombre) => nombre.Replace('_', '.');

        public EsqueletoPersonaje(Transform raizPersonaje)
        {
            raiz = raizPersonaje;
            Quaternion invRaiz = Quaternion.Inverse(raiz.rotation);
            foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            {
                if (t == raiz) continue;
                // Unity sustituye '.' por '_' al importar FBX desde Blender; normalizamos para aceptar ambos.
                string clave = Normalizar(t.name);
                if (!huesos.ContainsKey(clave))
                {
                    huesos[clave] = new Hueso
                    {
                        Transform = t,
                        ReposoLocal = t.localRotation,
                        ReposoEnRaiz = invRaiz * t.rotation,
                        PosicionReposoLocal = t.localPosition,
                    };
                }
            }
        }

        public Transform ObtenerTransform(string nombre) =>
            huesos.TryGetValue(Normalizar(nombre), out Hueso h) ? h.Transform : null;

        public void Aplicar(in PoseArticulada pose, Vector3 miradaPecho, Vector3 miradaCabeza, float gravedadObjetoD = 0f, float gravedadObjetoI = 0f)
        {
            if (huesos.TryGetValue("Cadera", out Hueso cad) && cad.Transform)
            {
                // Convierte el desplazamiento deseado en espacio de la raíz al padre de Cadera.
                Vector3 dMundo = raiz.TransformDirection(pose.DesplazamientoCadera);
                Vector3 dPadre = cad.Transform.parent ? cad.Transform.parent.InverseTransformDirection(dMundo) : dMundo;
                cad.Transform.localPosition = cad.PosicionReposoLocal + dPadre;
            }

            Rotar("Cadera", pose.Cadera);
            Rotar("Columna", pose.Columna);
            Rotar("Pecho", pose.Pecho + miradaPecho);
            Rotar("Cuello", pose.Cuello + miradaCabeza * 0.35f);
            Rotar("Cabeza", pose.Cabeza + miradaCabeza * 0.65f);

            Rotar("Hombro.D", pose.HombroD);
            Rotar("Brazo.D", pose.BrazoD);
            Rotar("Antebrazo.D", pose.AntebrazoD);
            Rotar("Mano.D", pose.ManoD);

            Rotar("Hombro.I", pose.HombroI);
            Rotar("Brazo.I", pose.BrazoI);
            Rotar("Antebrazo.I", pose.AntebrazoI);
            Rotar("Mano.I", pose.ManoI);

            Rotar("Muslo.D", pose.MusloD);
            Rotar("Pierna.D", pose.PiernaD);
            Rotar("Pie.D", pose.PieD);

            Rotar("Muslo.I", pose.MusloI);
            Rotar("Pierna.I", pose.PiernaI);
            Rotar("Pie.I", pose.PieI);

            Rotar("Pelo", pose.Pelo);
            Rotar("Faldilla", pose.Faldilla);

            AplicarObjeto("Objeto.D", pose.ObjetoD, gravedadObjetoD);
            AplicarObjeto("Objeto.I", pose.ObjetoI, gravedadObjetoI);
        }

        void Rotar(string nombre, Vector3 eulerEnRaiz)
        {
            if (!huesos.TryGetValue(nombre, out Hueso h) || !h.Transform) return;
            Quaternion delta = Quaternion.Euler(eulerEnRaiz);
            h.Transform.localRotation = h.ReposoLocal * (Quaternion.Inverse(h.ReposoEnRaiz) * delta * h.ReposoEnRaiz);
        }

        void AplicarObjeto(string nombre, Vector3 eulerEnRaiz, float fuerzaGravedad)
        {
            if (!huesos.TryGetValue(nombre, out Hueso h) || !h.Transform) return;
            Rotar(nombre, eulerEnRaiz);
            if (fuerzaGravedad <= 0.001f) return;

            // Mantiene baldes, tenazas con hielo o bolsas colgando con la vertical real del mundo.
            Quaternion verticalEnMundo = raiz.rotation * Quaternion.Euler(eulerEnRaiz) * h.ReposoEnRaiz;
            h.Transform.rotation = Quaternion.Slerp(h.Transform.rotation, verticalEnMundo, Mathf.Clamp01(fuerzaGravedad));
        }
    }
}
