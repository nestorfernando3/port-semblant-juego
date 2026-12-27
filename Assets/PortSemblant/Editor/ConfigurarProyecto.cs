using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PortSemblant.Edicion
{
    /// <summary>Ajustes de proyecto reproducibles. Se ejecuta una vez al crear el proyecto o para restaurarlos.</summary>
    public static class ConfigurarProyecto
    {
        const string RutaRender = "Assets/PortSemblant/Settings/PortSemblant_Renderer.asset";
        const string RutaUrp = "Assets/PortSemblant/Settings/PortSemblant_URP.asset";

        [MenuItem("Port-Semblant/1. Configurar proyecto")]
        public static void Ejecutar()
        {
            PlayerSettings.companyName = ConstruirIcono.NombreAplicacion;
            PlayerSettings.productName = ConstruirIcono.NombreAplicacion;
            PlayerSettings.bundleVersion = ConstruirIcono.VersionAplicacion;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.portsemblant.juego");
            ConstruirIcono.Aplicar();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";

            // 1 = Input System; el cambio surte efecto al reiniciar el editor.
            var ajustes = new SerializedObject(Resources.FindObjectsOfTypeAll<PlayerSettings>().First());
            ajustes.FindProperty("activeInputHandler").intValue = 1;
            ajustes.ApplyModifiedPropertiesWithoutUndo();

            var datos = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RutaRender);
            if (!datos)
            {
                datos = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(datos, RutaRender);
            }
            datos.renderingMode = RenderingMode.ForwardPlus;
            EditorUtility.SetDirty(datos);

            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RutaUrp);
            if (!urp)
            {
                urp = UniversalRenderPipelineAsset.Create(datos);
                AssetDatabase.CreateAsset(urp, RutaUrp);
            }
            urp.supportsCameraDepthTexture = true;
            urp.msaaSampleCount = 4;
            urp.shadowDistance = 90f;
            urp.shadowCascadeCount = 4;
            urp.mainLightShadowmapResolution = 4096;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            int nivel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(nivel, false);

            AssetDatabase.SaveAssets();
            Debug.Log("[Port-Semblant] Proyecto configurado.");
        }
    }
}
