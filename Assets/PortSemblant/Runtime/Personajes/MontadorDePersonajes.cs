using System.Collections.Generic;
using PortSemblant.Juego;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant.Personajes
{
    /// <summary>
    /// Sustituye los volúmenes provisionales de las escenas abiertas por los seis personajes del mercado
    /// cuando aún no están montados, conservando <see cref="HabitanteEnEscena"/> y sin duplicar instancias.
    /// </summary>
    public static class MontadorDePersonajes
    {
        public struct Catalogo
        {
            public GameObject SecaPescado;
            public GameObject TraeVivo;
            public GameObject FriePescado;
            public GameObject VendeHielo;
            public GameObject TranseunteParaguas;
            public GameObject TranseunteMochila;

            public GameObject Obtener(RolPersonaje rol) => rol switch
            {
                RolPersonaje.SecaPescado => SecaPescado,
                RolPersonaje.TraeVivo => TraeVivo,
                RolPersonaje.FriePescado => FriePescado,
                RolPersonaje.VendeHielo => VendeHielo,
                RolPersonaje.TranseunteParaguas => TranseunteParaguas,
                RolPersonaje.TranseunteMochila => TranseunteMochila,
                _ => null,
            };
        }

        /// <summary>
        /// Monta los vendedores y las dos personas de paso sobre las escenas cargadas actualmente.
        /// Si la escena ya incluye los personajes en sus <see cref="HabitanteEnEscena"/>, los devuelve sin duplicar.
        /// </summary>
        public static List<ComportamientoPersonaje> MontarEnEscenasAbiertas(Catalogo catalogo, System.Func<GameObject, Scene, GameObject> instanciador = null)
        {
            var montados = new List<ComportamientoPersonaje>();
            instanciador ??= (prefab, escena) =>
            {
                GameObject go = Object.Instantiate(prefab);
                if (escena.IsValid()) SceneManager.MoveGameObjectToScene(go, escena);
                return go;
            };

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene escena = SceneManager.GetSceneAt(i);
                if (!escena.isLoaded) continue;

                Transform raizMercado = null;
                foreach (GameObject root in escena.GetRootGameObjects())
                {
                    if (root.name == "Mercado de Hierro") raizMercado = root.transform;

                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (!t.name.StartsWith("Puesto: ")) continue;
                        RolPersonaje? rolPuesto = RolDesdeNombrePuesto(t.name);
                        if (!rolPuesto.HasValue) continue;

                        SustituirPuesto(t, rolPuesto.Value, catalogo, escena, instanciador, montados);
                    }
                }

                if (raizMercado)
                    MontarTranseuntes(raizMercado, catalogo, escena, instanciador, montados);
            }

            return montados;
        }

        static RolPersonaje? RolDesdeNombrePuesto(string nombre)
        {
            if (nombre.Contains("Seca el pescado")) return RolPersonaje.SecaPescado;
            if (nombre.Contains("Lo trae vivo")) return RolPersonaje.TraeVivo;
            if (nombre.Contains("Lo fríe")) return RolPersonaje.FriePescado;
            if (nombre.Contains("hielo")) return RolPersonaje.VendeHielo;
            return null;
        }

        static void SustituirPuesto(
            Transform puesto,
            RolPersonaje rolVendedor,
            Catalogo catalogo,
            Scene escena,
            System.Func<GameObject, Scene, GameObject> instanciador,
            List<ComportamientoPersonaje> montados)
        {
            // Si el puesto ya tiene HabitanteEnEscena con cuerpos articulados (escena construida por ConstruirMundo1),
            // los conserva intactos para no romper enlaces, puntos de vínculo ni estados.
            HabitanteEnEscena[] habitantes = puesto.GetComponentsInChildren<HabitanteEnEscena>(true);
            if (habitantes.Length > 0)
            {
                foreach (HabitanteEnEscena hab in habitantes)
                {
                    if (!hab) continue;
                    var existente = hab.GetComponentInChildren<ComportamientoPersonaje>(true);
                    if (existente)
                    {
                        montados.Add(existente);
                        continue;
                    }

                    RolPersonaje rol = hab.IdPersona == "quien-pesca" ? RolPersonaje.TraeVivo : rolVendedor;
                    float semilla = hab.IdPersona == "quien-pesca" ? 9.7f : 1.3f + (int)rol * 2.1f;
                    OcultarCapsulaDeHabitante(hab.transform);
                    var comp = AnadirPersonaje(
                        hab.transform, catalogo.Obtener(rol), "Personaje · " + rol,
                        Vector3.zero, Quaternion.identity, rol, semilla, escena, instanciador, montados);
                    if (comp) comp.FijarEstadoDesdeHabitante(hab.EnGestoPropio, inmediato: true);
                }
                return;
            }

            // Respaldo para escenas antiguas sin HabitanteEnEscena.
            for (int i = puesto.childCount - 1; i >= 0; i--)
            {
                Transform hijo = puesto.GetChild(i);
                if (hijo.name.StartsWith("Personaje · "))
                    Object.DestroyImmediate(hijo.gameObject);
            }

            Transform vendedorProv = BuscarHijoDirecto(puesto, "Vendedor");
            if (vendedorProv)
            {
                OcultarProvisional(puesto, vendedorProv);
                // Acercado al mostrador para que cabeza y manos queden siempre limpias bajo el letrero rehecho.
                float zLocal = rolVendedor == RolPersonaje.SecaPescado ? -0.02f : vendedorProv.localPosition.z;
                Vector3 pos = new(vendedorProv.localPosition.x, 0f, zLocal);
                Quaternion rot = Quaternion.Euler(0f, -10f, 0f);
                AnadirPersonaje(puesto, catalogo.Obtener(rolVendedor), "Personaje · " + rolVendedor, pos, rot, rolVendedor, 1.3f + (int)rolVendedor * 2.1f, escena, instanciador, montados);
            }

            Transform pescadorProv = BuscarHijoDirecto(puesto, "Quien pesca");
            if (pescadorProv)
            {
                OcultarProvisional(puesto, pescadorProv);
                Vector3 pos = new(pescadorProv.localPosition.x + 0.32f, 0f, pescadorProv.localPosition.z);
                Quaternion rot = Quaternion.Euler(0f, 22f, 0f);
                AnadirPersonaje(puesto, catalogo.Obtener(RolPersonaje.TraeVivo), "Personaje · QuienPesca", pos, rot, RolPersonaje.TraeVivo, 9.7f, escena, instanciador, montados);
            }
        }

        static void MontarTranseuntes(
            Transform raizMercado,
            Catalogo catalogo,
            Scene escena,
            System.Func<GameObject, Scene, GameObject> instanciador,
            List<ComportamientoPersonaje> montados)
        {
            Transform previo = raizMercado.Find("Personas de paso");
            if (previo)
            {
                ComportamientoPersonaje[] yaMontados = previo.GetComponentsInChildren<ComportamientoPersonaje>(true);
                if (yaMontados.Length >= 2)
                {
                    montados.AddRange(yaMontados);
                    return;
                }
                Object.DestroyImmediate(previo.gameObject);
            }

            var grupo = new GameObject("Personas de paso").transform;
            grupo.SetParent(raizMercado, false);

            GameObject p1 = catalogo.Obtener(RolPersonaje.TranseunteParaguas);
            if (p1)
            {
                var comp = AnadirPersonaje(
                    grupo, p1, "Personaje · TranseunteParaguas",
                    new Vector3(-1.4f, 0f, 24.0f), Quaternion.Euler(0f, 165f, 0f),
                    RolPersonaje.TranseunteParaguas, 14.2f, escena, instanciador, montados);
                if (comp)
                {
                    var rec = comp.gameObject.GetComponent<RecorridoTranseunte>() ?? comp.gameObject.AddComponent<RecorridoTranseunte>();
                    rec.Configurar(new[]
                    {
                        new Vector3(-1.4f, 0f, 24.0f),
                        new Vector3(-1.8f, 0f, 34.5f),
                        new Vector3(2.2f, 0f, 35.0f),
                        new Vector3(2.0f, 0f, 24.0f),
                    }, 0.95f, 3.2f);
                }
            }

            GameObject p2 = catalogo.Obtener(RolPersonaje.TranseunteMochila);
            if (p2)
            {
                var comp = AnadirPersonaje(
                    grupo, p2, "Personaje · TranseunteMochila",
                    new Vector3(2.4f, 0f, 14.2f), Quaternion.Euler(0f, -20f, 0f),
                    RolPersonaje.TranseunteMochila, 21.8f, escena, instanciador, montados);
                if (comp)
                {
                    var rec = comp.gameObject.GetComponent<RecorridoTranseunte>() ?? comp.gameObject.AddComponent<RecorridoTranseunte>();
                    rec.Configurar(new[]
                    {
                        new Vector3(2.4f, 0f, 14.2f),
                        new Vector3(2.2f, 0f, 24.5f),
                        new Vector3(-0.8f, 0f, 33.5f),
                        new Vector3(1.6f, 0f, 14.2f),
                    }, 1.38f, 1.9f);
                }
            }
        }

        static ComportamientoPersonaje AnadirPersonaje(
            Transform padre,
            GameObject prefab,
            string nombre,
            Vector3 posLocal,
            Quaternion rotLocal,
            RolPersonaje rol,
            float semilla,
            Scene escena,
            System.Func<GameObject, Scene, GameObject> instanciador,
            List<ComportamientoPersonaje> montados)
        {
            if (!prefab) return null;
            GameObject go = instanciador(prefab, escena);
            go.name = nombre;
            go.transform.SetParent(padre, false);
            go.transform.SetLocalPositionAndRotation(posLocal, rotLocal);
            var comp = go.GetComponent<ComportamientoPersonaje>() ?? go.AddComponent<ComportamientoPersonaje>();
            comp.Configurar(rol, semilla);
            montados.Add(comp);
            return comp;
        }

        static void OcultarCapsulaDeHabitante(Transform habitante)
        {
            Transform cuerpo = BuscarHijoDirecto(habitante, "Cuerpo");
            if (cuerpo) cuerpo.gameObject.SetActive(false);
            Transform cabeza = BuscarHijoDirecto(habitante, "Cabeza");
            if (cabeza) cabeza.gameObject.SetActive(false);
        }

        static Transform BuscarHijoDirecto(Transform padre, string nombre)
        {
            for (int i = 0; i < padre.childCount; i++)
                if (padre.GetChild(i).name == nombre) return padre.GetChild(i);
            return null;
        }

        static void OcultarProvisional(Transform puesto, Transform cuerpo)
        {
            cuerpo.gameObject.SetActive(false);
            for (int i = 0; i < puesto.childCount; i++)
            {
                Transform h = puesto.GetChild(i);
                if (h.name != "Cabeza") continue;
                Vector2 diff = new(h.localPosition.x - cuerpo.localPosition.x, h.localPosition.z - cuerpo.localPosition.z);
                if (diff.sqrMagnitude < 0.09f) h.gameObject.SetActive(false);
            }
        }
    }
}
