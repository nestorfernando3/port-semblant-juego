using System;
using System.Collections.Generic;
using PortSemblant.Datos;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PortSemblant.Marco
{
    /// <summary>
    /// Permite entrar de nuevo en cualquier mundo visitado o recorrido disponible en el proyecto.
    /// Ningún mundo recorrido aparece desactivado si se puede visitar.
    /// </summary>
    public sealed class PantallaMundos
    {
        sealed class FilaMundo
        {
            public string IdMundo;
            public string ClaveNombre;
            public UnityEngine.UI.Button Boton;
            public UnityEngine.UI.Text Nombre;
            public UnityEngine.UI.Text Estado;
        }

        static readonly (string id, string clave)[] MundosCanonicos =
        {
            ("mundo-1", "mundo.1"),
            ("mundo-2", "mundo.2"),
            ("mundo-3", "mundo.3"),
            ("mundo-4", "mundo.4"),
            ("mundo-5", "mundo.5"),
            ("regreso", "mundo.6"),
        };

        readonly GameObject raiz;
        readonly UnityEngine.UI.Image hoja;
        readonly UnityEngine.UI.Text titulo;
        readonly UnityEngine.UI.Text avisoVacio;
        readonly List<FilaMundo> filas = new();
        readonly UnityEngine.UI.Button btnVolver;
        readonly UnityEngine.UI.Text textoVolver;

        readonly GestorDeMundo gestor;
        readonly Action<string> alElegirMundo;
        readonly Action alVolver;

        public GameObject Raiz => raiz;
        public RectTransform Hoja => hoja ? hoja.rectTransform : null;
        public UnityEngine.UI.Button BotonVolver => btnVolver;

        public PantallaMundos(Transform padre, GestorDeMundo g, Action<string> elegirMundo, Action volver)
        {
            gestor = g;
            alElegirMundo = elegirMundo;
            alVolver = volver;

            raiz = new GameObject("PantallaMundos");
            raiz.transform.SetParent(padre, false);
            var rtRaiz = raiz.AddComponent<RectTransform>();
            rtRaiz.anchorMin = Vector2.zero;
            rtRaiz.anchorMax = Vector2.one;
            rtRaiz.offsetMin = Vector2.zero;
            rtRaiz.offsetMax = Vector2.zero;

            GameObject hojaGo = EstiloPapelTinta.CrearHoja(raiz.transform, "HojaMundos", new Vector2(880f, 740f));
            var rtHoja = hojaGo.GetComponent<RectTransform>();
            rtHoja.anchorMin = new Vector2(0.5f, 0.5f);
            rtHoja.anchorMax = new Vector2(0.5f, 0.5f);
            rtHoja.anchoredPosition = Vector2.zero;
            hoja = hojaGo.GetComponent<UnityEngine.UI.Image>();

            var vl = hojaGo.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vl.padding = new RectOffset(56, 56, 40, 34);
            vl.spacing = 12f;
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            titulo = EstiloPapelTinta.CrearTexto(hojaGo.transform, "TituloMundos", string.Empty, 34, RolTexto.Cabecera, FontStyle.Bold, TextAnchor.MiddleLeft, 48f);
            EstiloPapelTinta.CrearSeparador(hojaGo.transform);

            avisoVacio = EstiloPapelTinta.CrearTexto(hojaGo.transform, "AvisoSinMundos", string.Empty, 24, RolTexto.Secundario, FontStyle.Italic, TextAnchor.MiddleLeft, 40f);
            avisoVacio.gameObject.SetActive(false);

            for (int i = 0; i < MundosCanonicos.Length; i++)
            {
                string id = MundosCanonicos[i].id;
                string clave = MundosCanonicos[i].clave;
                UnityEngine.UI.Button btn = EstiloPapelTinta.CrearFilaValor(
                    hojaGo.transform,
                    "Mundo_" + id,
                    out UnityEngine.UI.Text lblNombre,
                    out UnityEngine.UI.Text lblEstado,
                    _ => alElegirMundo?.Invoke(id),
                    alto: 56f,
                    tamanoBase: 24);

                filas.Add(new FilaMundo
                {
                    IdMundo = id,
                    ClaveNombre = clave,
                    Boton = btn,
                    Nombre = lblNombre,
                    Estado = lblEstado,
                });
            }

            EstiloPapelTinta.CrearSeparador(hojaGo.transform);
            btnVolver = EstiloPapelTinta.CrearBoton(hojaGo.transform, "BotonVolverMundos", string.Empty, out textoVolver, () => alVolver?.Invoke(), alto: 54f, tamanoBase: 25, alineacion: TextAnchor.MiddleCenter);

            raiz.SetActive(false);
        }

        public void Mostrar(bool desdeTitulo)
        {
            raiz.SetActive(true);
            Refrescar(desdeTitulo);
            SeleccionarInicial();
        }

        public void Ocultar() => raiz.SetActive(false);

        public UnityEngine.UI.Selectable ObtenerControlInicial()
        {
            for (int i = 0; i < filas.Count; i++)
                if (filas[i].Boton.gameObject.activeSelf && filas[i].Boton.interactable)
                    return filas[i].Boton;
            return btnVolver;
        }

        public void SeleccionarInicial()
        {
            UnityEngine.UI.Selectable inicial = ObtenerControlInicial();
            if (inicial && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(inicial.gameObject);
            EstiloPapelTinta.RefrescarTodoEn(raiz.transform);
        }

        public void Refrescar(bool desdeTitulo)
        {
            bool alto = OpcionesDelJuego.Contraste == ContrasteDeTinta.Alto;
            if (hoja) hoja.color = EstiloPapelTinta.PapelBase(alto);

            titulo.text = TextosDelJuego.Obtener("mundos.titulo");
            avisoVacio.text = TextosDelJuego.Obtener("mundos.vacio");
            textoVolver.text = TextosDelJuego.Obtener("comun.volver");

            DatosDeProgreso datos = LeerProgresoParaLista(desdeTitulo);
            int interactivos = 0;
            var navegables = new List<UnityEngine.UI.Selectable>();

            for (int i = 0; i < filas.Count; i++)
            {
                FilaMundo f = filas[i];
                f.Nombre.text = TextosDelJuego.Obtener(f.ClaveNombre);

                // Solo se muestran los mundos presentes en esta compilación del proyecto para no mostrar
                // como «Recorrido» y desactivado ningún mundo cuya escena aún no existe.
                bool disponibleEnProyecto = ExisteMundoEnGestor(f.IdMundo);
                f.Boton.gameObject.SetActive(disponibleEnProyecto);
                if (!disponibleEnProyecto) continue;

                bool completado = datos != null && datos.EstaMundoCompletado(f.IdMundo);
                bool visitado = completado
                    || (datos != null && datos.EstaMundoVisitado(f.IdMundo))
                    || (datos != null && string.Equals(datos.mundoActual, f.IdMundo, StringComparison.Ordinal));

                f.Boton.interactable = visitado;
                f.Estado.text = completado
                    ? TextosDelJuego.Obtener("mundos.completado")
                    : visitado
                        ? TextosDelJuego.Obtener("mundos.visitado")
                        : TextosDelJuego.Obtener("mundos.no_disponible");

                if (visitado)
                {
                    interactivos++;
                    navegables.Add(f.Boton);
                }
            }

            avisoVacio.gameObject.SetActive(interactivos == 0);
            navegables.Add(btnVolver);
            EstiloPapelTinta.CablearNavegacionVertical(navegables);
            EstiloPapelTinta.RefrescarTodoEn(raiz.transform);
        }

        DatosDeProgreso LeerProgresoParaLista(bool desdeTitulo)
        {
            if (!gestor) return null;
            if (desdeTitulo)
                return gestor.Progreso.IntentarCargar(out DatosDeProgreso disco) ? disco : null;
            return gestor.EstadoPartida;
        }

        bool ExisteMundoEnGestor(string idMundo)
        {
            if (!gestor || gestor.Mundos == null) return false;
            for (int i = 0; i < gestor.Mundos.Count; i++)
            {
                DatosDeMundo dm = gestor.Mundos[i];
                if (dm && string.Equals(dm.idMundo, idMundo, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }
}