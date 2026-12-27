using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortSemblant
{
    /// <summary>Carga las zonas de Port-Semblant de forma aditiva sobre la escena base.</summary>
    public sealed class CargadorDeZonas : MonoBehaviour
    {
        [SerializeField] string[] zonas = { "Muelle", "Mercado" };

        public bool Listo { get; private set; }
        public string[] Zonas { get => zonas; set => zonas = value; }

        IEnumerator Start()
        {
            foreach (string zona in zonas)
            {
                if (SceneManager.GetSceneByName(zona).isLoaded) continue;
                yield return SceneManager.LoadSceneAsync(zona, LoadSceneMode.Additive);
            }
            Listo = true;
        }
    }
}
