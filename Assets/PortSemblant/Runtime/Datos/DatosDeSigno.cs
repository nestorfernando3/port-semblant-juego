using System;
using PortSemblant.Gramatica;
using UnityEngine;

namespace PortSemblant.Datos
{
    [Serializable]
    public sealed class ElementoDato
    {
        public string id;
        public TipoElementoSigno tipo;
        public string familia;
        public string rasgo;
        public string idPaleta;
        public string textoNombre;
        public string idMundoOrigen;
        public string idSignoOrigen;
    }

    [Serializable]
    public sealed class UsoDato
    {
        public string idCosa;
        public string idPersona;
        public string idPaleta;
        public string idVarianteVisual;
        public int ladoApartarse;
        public float alcanceZona = 5.8f;
        public float duracionZona = 9f;
        public float secadoZona = 5f;
        public Color[] paleta = new Color[4];
        public Color pigmentoFigura = new(0.87f, 0.25f, 0.17f, 1f);
    }

    [Serializable]
    public sealed class FormaDato
    {
        public string id;
        public string icono;
    }

    [Serializable]
    public sealed class RespaldoDato
    {
        public string idNombre;
        public string idPersona;
    }

    /// <summary>
    /// Datos declarativos de un signo del mundo. La regla de resistencia vive en <see cref="PortSemblant.Gramatica.GramaticaDelSigno"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Port-Semblant/Datos de signo", fileName = "Signo_")]
    public sealed class DatosDeSigno : ScriptableObject
    {
        public string idSigno;
        public string familia;
        public string rasgo;
        public VerboDelSigno verbo = VerboDelSigno.Distinguir;
        public VerboDelSigno[] verbosAdicionales = Array.Empty<VerboDelSigno>();
        public bool esUmbral;
        public bool esSignoClave;
        public bool esDesarrollo;
        public bool permiteRelectura;
        public bool requiereCosa;
        public TecnicaDeColor tecnica = TecnicaDeColor.Acuarela;
        public float frecuenciaMelodia = 523.25f;

        public ElementoDato[] elementos = Array.Empty<ElementoDato>();
        public UsoDato[] usos = Array.Empty<UsoDato>();
        public FormaDato[] formas = Array.Empty<FormaDato>();
        public string[] vecinosDistinguibles = Array.Empty<string>();

        public string[] ordenHuellas = Array.Empty<string>();
        public string idCosaDelRastro;
        public string[] partesOmitidas = Array.Empty<string>();
        public int minimoPartes = 2;
        public string[] nombresEnDisputa = Array.Empty<string>();
        public RespaldoDato[] respaldos = Array.Empty<RespaldoDato>();
        public int minimoNombresRespaldados = 2;
        public float distanciaApartarse = 3f;

        public bool PideVerbo(VerboDelSigno v)
        {
            if (verbo == v) return true;
            if (verbosAdicionales == null) return false;
            for (int i = 0; i < verbosAdicionales.Length; i++)
                if (verbosAdicionales[i] == v) return true;
            return false;
        }

        public UsoDato BuscarUso(string idPersona)
        {
            if (usos == null) return null;
            for (int i = 0; i < usos.Length; i++)
                if (usos[i] != null && usos[i].idPersona == idPersona)
                    return usos[i];
            return null;
        }
    }
}
