using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortSemblant.Edicion.Mundos
{
    public sealed partial class ConstruirMundo4
    {
        public const string CarpetaTexturas = CarpetaModelos + "Texturas/";
        public const string ShaderImpresoTexturaMundo4 = "PortSemblant/Mundo4/ImpresoTextura";
        public const string ShaderPintadoTexturaMundo4 = "PortSemblant/Mundo4/PintadoTextura";

        static readonly Dictionary<string, Material> materialesTexturaMundo4 = new(StringComparer.Ordinal);

        // Glifos vectoriales en rejilla [0..1] x [0..1] (y=0 abajo, y=1 arriba).
        static readonly Dictionary<char, float[][]> Glifos = new()
        {
            ['A'] = new[] { new[] { 0.05f, 0f, 0.50f, 1f, 0.95f, 0f }, new[] { 0.22f, 0.36f, 0.78f, 0.36f } },
            ['B'] = new[] { new[] { 0.10f, 0f, 0.10f, 1f, 0.66f, 1f, 0.84f, 0.86f, 0.84f, 0.64f, 0.64f, 0.52f, 0.10f, 0.52f }, new[] { 0.64f, 0.52f, 0.88f, 0.38f, 0.88f, 0.14f, 0.66f, 0f, 0.10f, 0f } },
            ['C'] = new[] { new[] { 0.88f, 0.82f, 0.68f, 1f, 0.32f, 1f, 0.10f, 0.76f, 0.10f, 0.24f, 0.32f, 0f, 0.68f, 0f, 0.88f, 0.18f } },
            ['D'] = new[] { new[] { 0.10f, 0f, 0.10f, 1f, 0.58f, 1f, 0.88f, 0.76f, 0.88f, 0.24f, 0.58f, 0f, 0.10f, 0f } },
            ['E'] = new[] { new[] { 0.86f, 1f, 0.12f, 1f, 0.12f, 0f, 0.88f, 0f }, new[] { 0.12f, 0.52f, 0.72f, 0.52f } },
            ['F'] = new[] { new[] { 0.86f, 1f, 0.14f, 1f, 0.14f, 0f }, new[] { 0.14f, 0.52f, 0.72f, 0.52f } },
            ['G'] = new[] { new[] { 0.88f, 0.82f, 0.68f, 1f, 0.32f, 1f, 0.10f, 0.76f, 0.10f, 0.24f, 0.32f, 0f, 0.76f, 0f, 0.88f, 0.18f, 0.88f, 0.46f, 0.52f, 0.46f } },
            ['H'] = new[] { new[] { 0.12f, 0f, 0.12f, 1f }, new[] { 0.88f, 0f, 0.88f, 1f }, new[] { 0.12f, 0.52f, 0.88f, 0.52f } },
            ['I'] = new[] { new[] { 0.50f, 0f, 0.50f, 1f }, new[] { 0.24f, 1f, 0.76f, 1f }, new[] { 0.24f, 0f, 0.76f, 0f } },
            ['J'] = new[] { new[] { 0.78f, 1f, 0.78f, 0.24f, 0.58f, 0f, 0.26f, 0f, 0.12f, 0.18f } },
            ['K'] = new[] { new[] { 0.14f, 0f, 0.14f, 1f }, new[] { 0.86f, 1f, 0.16f, 0.48f, 0.88f, 0f } },
            ['L'] = new[] { new[] { 0.16f, 1f, 0.16f, 0f, 0.86f, 0f } },
            ['M'] = new[] { new[] { 0.08f, 0f, 0.08f, 1f, 0.50f, 0.36f, 0.92f, 1f, 0.92f, 0f } },
            ['N'] = new[] { new[] { 0.12f, 0f, 0.12f, 1f, 0.88f, 0f, 0.88f, 1f } },
            ['Ñ'] = new[] { new[] { 0.12f, 0f, 0.12f, 0.86f, 0.88f, 0f, 0.88f, 0.86f }, new[] { 0.20f, 1.04f, 0.42f, 1.12f, 0.64f, 1.00f, 0.84f, 1.08f } },
            ['O'] = new[] { new[] { 0.32f, 1f, 0.68f, 1f, 0.90f, 0.76f, 0.90f, 0.24f, 0.68f, 0f, 0.32f, 0f, 0.10f, 0.24f, 0.10f, 0.76f, 0.32f, 1f } },
            ['P'] = new[] { new[] { 0.14f, 0f, 0.14f, 1f, 0.68f, 1f, 0.88f, 0.84f, 0.88f, 0.60f, 0.68f, 0.46f, 0.14f, 0.46f } },
            ['Q'] = new[] { new[] { 0.32f, 1f, 0.68f, 1f, 0.90f, 0.76f, 0.90f, 0.24f, 0.68f, 0f, 0.32f, 0f, 0.10f, 0.24f, 0.10f, 0.76f, 0.32f, 1f }, new[] { 0.56f, 0.26f, 0.94f, -0.06f } },
            ['R'] = new[] { new[] { 0.14f, 0f, 0.14f, 1f, 0.68f, 1f, 0.86f, 0.84f, 0.86f, 0.62f, 0.66f, 0.48f, 0.14f, 0.48f }, new[] { 0.52f, 0.48f, 0.88f, 0f } },
            ['S'] = new[] { new[] { 0.86f, 0.84f, 0.68f, 1f, 0.30f, 1f, 0.12f, 0.82f, 0.16f, 0.62f, 0.46f, 0.52f, 0.80f, 0.42f, 0.88f, 0.20f, 0.68f, 0f, 0.28f, 0f, 0.10f, 0.16f } },
            ['T'] = new[] { new[] { 0.06f, 1f, 0.94f, 1f }, new[] { 0.50f, 1f, 0.50f, 0f } },
            ['U'] = new[] { new[] { 0.12f, 1f, 0.12f, 0.24f, 0.32f, 0f, 0.68f, 0f, 0.88f, 0.24f, 0.88f, 1f } },
            ['Ú'] = new[] { new[] { 0.12f, 0.92f, 0.12f, 0.22f, 0.32f, 0f, 0.68f, 0f, 0.88f, 0.22f, 0.88f, 0.92f }, new[] { 0.42f, 1.02f, 0.68f, 1.18f } },
            ['V'] = new[] { new[] { 0.08f, 1f, 0.50f, 0f, 0.92f, 1f } },
            ['W'] = new[] { new[] { 0.04f, 1f, 0.26f, 0f, 0.50f, 0.62f, 0.74f, 0f, 0.96f, 1f } },
            ['X'] = new[] { new[] { 0.12f, 1f, 0.88f, 0f }, new[] { 0.88f, 1f, 0.12f, 0f } },
            ['Y'] = new[] { new[] { 0.10f, 1f, 0.50f, 0.50f, 0.90f, 1f }, new[] { 0.50f, 0.50f, 0.50f, 0f } },
            ['Z'] = new[] { new[] { 0.12f, 1f, 0.88f, 1f, 0.12f, 0f, 0.88f, 0f } },
            ['Á'] = new[] { new[] { 0.06f, 0f, 0.50f, 0.92f, 0.94f, 0f }, new[] { 0.22f, 0.34f, 0.78f, 0.34f }, new[] { 0.44f, 1.04f, 0.70f, 1.18f } },
            ['É'] = new[] { new[] { 0.84f, 0.92f, 0.14f, 0.92f, 0.14f, 0f, 0.86f, 0f }, new[] { 0.14f, 0.48f, 0.72f, 0.48f }, new[] { 0.42f, 1.04f, 0.70f, 1.18f } },
            ['Í'] = new[] { new[] { 0.50f, 0f, 0.50f, 0.92f }, new[] { 0.28f, 0f, 0.72f, 0f }, new[] { 0.42f, 1.04f, 0.70f, 1.18f } },
            ['Ó'] = new[] { new[] { 0.32f, 0.92f, 0.68f, 0.92f, 0.90f, 0.70f, 0.90f, 0.22f, 0.68f, 0f, 0.32f, 0f, 0.10f, 0.22f, 0.10f, 0.70f, 0.32f, 0.92f }, new[] { 0.42f, 1.04f, 0.70f, 1.18f } },
            ['0'] = new[] { new[] { 0.32f, 1f, 0.68f, 1f, 0.86f, 0.78f, 0.86f, 0.22f, 0.68f, 0f, 0.32f, 0f, 0.14f, 0.22f, 0.14f, 0.78f, 0.32f, 1f }, new[] { 0.24f, 0.20f, 0.76f, 0.80f } },
            ['1'] = new[] { new[] { 0.26f, 0.78f, 0.52f, 1f, 0.52f, 0f }, new[] { 0.22f, 0f, 0.82f, 0f } },
            ['2'] = new[] { new[] { 0.14f, 0.78f, 0.34f, 1f, 0.68f, 1f, 0.86f, 0.82f, 0.84f, 0.58f, 0.14f, 0f, 0.88f, 0f } },
            ['3'] = new[] { new[] { 0.16f, 0.84f, 0.36f, 1f, 0.70f, 1f, 0.86f, 0.82f, 0.84f, 0.62f, 0.48f, 0.52f, 0.86f, 0.38f, 0.86f, 0.16f, 0.68f, 0f, 0.30f, 0f, 0.14f, 0.16f } },
            ['4'] = new[] { new[] { 0.72f, 0f, 0.72f, 1f, 0.12f, 0.32f, 0.90f, 0.32f } },
            ['5'] = new[] { new[] { 0.84f, 1f, 0.18f, 1f, 0.16f, 0.54f, 0.64f, 0.58f, 0.86f, 0.38f, 0.86f, 0.18f, 0.66f, 0f, 0.28f, 0f, 0.12f, 0.14f } },
            ['6'] = new[] { new[] { 0.82f, 0.88f, 0.64f, 1f, 0.34f, 1f, 0.14f, 0.76f, 0.14f, 0.20f, 0.34f, 0f, 0.68f, 0f, 0.86f, 0.20f, 0.86f, 0.42f, 0.66f, 0.56f, 0.16f, 0.52f } },
            ['7'] = new[] { new[] { 0.12f, 1f, 0.88f, 1f, 0.34f, 0f } },
            ['8'] = new[] { new[] { 0.32f, 0.52f, 0.16f, 0.68f, 0.16f, 0.86f, 0.34f, 1f, 0.66f, 1f, 0.84f, 0.86f, 0.84f, 0.68f, 0.68f, 0.52f, 0.32f, 0.52f, 0.12f, 0.34f, 0.12f, 0.16f, 0.32f, 0f, 0.68f, 0f, 0.88f, 0.16f, 0.88f, 0.34f, 0.68f, 0.52f } },
            ['9'] = new[] { new[] { 0.18f, 0.12f, 0.36f, 0f, 0.66f, 0f, 0.86f, 0.24f, 0.86f, 0.80f, 0.66f, 1f, 0.32f, 1f, 0.14f, 0.80f, 0.14f, 0.58f, 0.34f, 0.44f, 0.84f, 0.48f } },
            ['°'] = new[] { new[] { 0.36f, 0.98f, 0.64f, 0.98f, 0.74f, 0.84f, 0.64f, 0.70f, 0.36f, 0.70f, 0.26f, 0.84f, 0.36f, 0.98f } },
            ['-'] = new[] { new[] { 0.18f, 0.50f, 0.82f, 0.50f } },
            ['.'] = new[] { new[] { 0.44f, 0.08f, 0.56f, 0.08f } },
            ['·'] = new[] { new[] { 0.44f, 0.50f, 0.56f, 0.50f } },
            ['/'] = new[] { new[] { 0.18f, 0.02f, 0.82f, 0.98f } },
        };

        static void PrepararTexturasYMaterialesGraficosMundo4()
        {
            Directory.CreateDirectory(CarpetaTexturas);
            Directory.CreateDirectory(CarpetaMateriales);
            materialesTexturaMundo4.Clear();

            // 1. Placas y carteles IMPRESOS de Le Catalogue (tipografía limpia impresa).

            // 2. Nombres y dibujos PINTADOS a pincel (máscaras lineales R=trazo, G=acento, B=recorte, A=soporte).
            GuardarTexturaPintada("M4_Pint_Banc12", GenerarNombrePintado(512, 256, "BANC N° 12", 11, bordeDoble: true));
            GuardarTexturaPintada("M4_Pint_ElMirador", GenerarNombrePintado(512, 256, "EL MIRADOR", 17, conOlas: true));
            GuardarTexturaPintada("M4_Pint_MuralBanco", GenerarMuralBanco(512, 320));

            GuardarTexturaPintada("M4_Pint_Grue407", GenerarNombrePintado(512, 256, "GRUE N° 407", 23, bordeDoble: true));
            GuardarTexturaPintada("M4_Pint_LaGarua", GenerarNombrePintado(512, 256, "LA GARÚA", 29, conLluvia: true));
            GuardarTexturaPintada("M4_Pint_EmblemaGrua", GenerarEmblemaGrua(512, 320));

            GuardarTexturaPintada("M4_Pint_PortSemblant", GenerarNombrePintado(640, 256, "PORT-SEMBLANT", 37, bordeDoble: true));
            GuardarTexturaPintada("M4_Pint_LaOtraOrilla", GenerarNombrePintado(640, 256, "LA OTRA ORILLA", 43, conOlas: true));
            GuardarTexturaPintada("M4_Pint_EmblemaBib", GenerarEmblemaBiblioteca(640, 320));
            GuardarTexturaPintada("M4_Pint_MuralPlaza", GenerarMuralSueloPlaza(1024, 512));

            GuardarTexturaPintada("M4_Pint_ProduitFrance", GenerarNombrePintado(640, 256, "PRODUIT DE FRANCE", 53, bordeDoble: true));
            GuardarTexturaPintada("M4_Pint_CanaYSal", GenerarNombrePintado(512, 256, "CAÑA Y SAL", 59, conOlas: true));
            GuardarTexturaPintada("M4_Pint_EmblemaCaja", GenerarEmblemaCaja(512, 320));

            GuardarTexturaPintada("M4_Pint_LaQueManda", GenerarDibujoLaQueManda(512, 384));

            AssetDatabase.Refresh();

            // Crea/actualiza los materiales asociados.
            (string material, string lamina)[] impresos =
            {
                ("M4_Imp_Banc12", "ville_banc"), ("M4_Imp_Grue407", "ville_grue"),
                ("M4_Imp_PortSemblant", "ville_port_semblant"), ("M4_Imp_ProduitFrance", "ville_produit"),
                ("M4_Imp_CartelEstatua", "cartel_statue"), ("M4_Imp_CatalogoAbierto", "ville_catalogo_abierto"),
                ("M4_Imp_PrimerCuadro", "ville_primer_cuadro"), ("M4_Imp_MoldePrologo", "ville_molde"),
            };
            foreach ((string material, string lamina) in impresos)
                materialesTexturaMundo4[material] = CrearMaterialImpresoTextura(material, lamina);

            // Placas de nombres (visibles en grisalla y se tiñen al llegar el color).
            materialesTexturaMundo4["M4_Pint_Banc12"] = CrearMaterialPintadoTextura("M4_Pint_Banc12", 0.86f, 0.10f, 3, 0, 1, false, false);
            materialesTexturaMundo4["M4_Pint_ElMirador"] = CrearMaterialPintadoTextura("M4_Pint_ElMirador", 0.84f, 0.10f, 3, 2, 1, false, false);
            materialesTexturaMundo4["M4_Pint_Grue407"] = CrearMaterialPintadoTextura("M4_Pint_Grue407", 0.84f, 0.10f, 3, 0, 2, false, false);
            materialesTexturaMundo4["M4_Pint_LaGarua"] = CrearMaterialPintadoTextura("M4_Pint_LaGarua", 0.86f, 0.10f, 3, 1, 2, false, false);
            materialesTexturaMundo4["M4_Pint_PortSemblant"] = CrearMaterialPintadoTextura("M4_Pint_PortSemblant", 0.86f, 0.10f, 3, 0, 1, false, false);
            materialesTexturaMundo4["M4_Pint_LaOtraOrilla"] = CrearMaterialPintadoTextura("M4_Pint_LaOtraOrilla", 0.86f, 0.10f, 3, 2, 1, false, false);
            materialesTexturaMundo4["M4_Pint_ProduitFrance"] = CrearMaterialPintadoTextura("M4_Pint_ProduitFrance", 0.84f, 0.10f, 3, 0, 2, false, false);
            materialesTexturaMundo4["M4_Pint_CanaYSal"] = CrearMaterialPintadoTextura("M4_Pint_CanaYSal", 0.86f, 0.10f, 3, 1, 2, false, false);

            // Versiones rehechas vibrantes (_SoloConColor = 1) de los nombres para reforzar la placa pintada.
            materialesTexturaMundo4["M4_Reh_Banc12"] = CrearMaterialPintadoTextura("M4_Reh_Banc12", "M4_Pint_Banc12", 0.88f, 0.14f, 1, 0, 2, true, false);
            materialesTexturaMundo4["M4_Reh_ElMirador"] = CrearMaterialPintadoTextura("M4_Reh_ElMirador", "M4_Pint_ElMirador", 0.88f, 0.14f, 2, 0, 1, true, false);
            materialesTexturaMundo4["M4_Reh_Grue407"] = CrearMaterialPintadoTextura("M4_Reh_Grue407", "M4_Pint_Grue407", 0.88f, 0.14f, 2, 0, 1, true, false);
            materialesTexturaMundo4["M4_Reh_LaGarua"] = CrearMaterialPintadoTextura("M4_Reh_LaGarua", "M4_Pint_LaGarua", 0.88f, 0.14f, 1, 0, 2, true, false);
            materialesTexturaMundo4["M4_Reh_PortSemblant"] = CrearMaterialPintadoTextura("M4_Reh_PortSemblant", "M4_Pint_PortSemblant", 0.88f, 0.14f, 1, 0, 2, true, false);
            materialesTexturaMundo4["M4_Reh_LaOtraOrilla"] = CrearMaterialPintadoTextura("M4_Reh_LaOtraOrilla", "M4_Pint_LaOtraOrilla", 0.88f, 0.14f, 2, 0, 1, true, false);
            materialesTexturaMundo4["M4_Reh_ProduitFrance"] = CrearMaterialPintadoTextura("M4_Reh_ProduitFrance", "M4_Pint_ProduitFrance", 0.88f, 0.14f, 2, 0, 1, true, false);
            materialesTexturaMundo4["M4_Reh_CanaYSal"] = CrearMaterialPintadoTextura("M4_Reh_CanaYSal", "M4_Pint_CanaYSal", 0.88f, 0.14f, 1, 0, 2, true, false);

            // Murales y emblemas rehechos a pincel (_SoloConColor = 1, _RecorteAlfa = 1).
            materialesTexturaMundo4["M4_Pint_MuralBanco"] = CrearMaterialPintadoTextura("M4_Pint_MuralBanco", 0.88f, 0.12f, 3, 0, 1, true, true);
            materialesTexturaMundo4["M4_Pint_EmblemaGrua"] = CrearMaterialPintadoTextura("M4_Pint_EmblemaGrua", 0.88f, 0.12f, 3, 0, 2, true, true);
            materialesTexturaMundo4["M4_Pint_EmblemaBib"] = CrearMaterialPintadoTextura("M4_Pint_EmblemaBib", 0.88f, 0.12f, 3, 0, 1, true, true);
            materialesTexturaMundo4["M4_Pint_MuralPlaza"] = CrearMaterialPintadoTextura("M4_Pint_MuralPlaza", 0.88f, 0.12f, 3, 0, 1, true, true);
            materialesTexturaMundo4["M4_Pint_EmblemaCaja"] = CrearMaterialPintadoTextura("M4_Pint_EmblemaCaja", 0.88f, 0.12f, 3, 0, 2, true, true);

            // Dibujo callejero «La que manda» en grisalla pura (sin _SoloConColor, recortado sobre la piedra).
            materialesTexturaMundo4["M4_Pint_LaQueManda"] = CrearMaterialPintadoTextura("M4_Pint_LaQueManda", 0.80f, 0.08f, 3, 0, 1, false, true);
        }

        static Material ObtenerMaterialTexturaMundo4(string clave)
        {
            if (materialesTexturaMundo4.TryGetValue(clave, out Material mat) && mat) return mat;
            mat = AssetDatabase.LoadAssetAtPath<Material>(CarpetaMateriales + clave + ".mat");
            if (mat) materialesTexturaMundo4[clave] = mat;
            return mat;
        }

        static void GuardarTexturaPintada(string nombre, Texture2D tex) =>
            GuardarPngImportado(CarpetaTexturas + nombre + ".png", tex, esSrgb: false);

        static void GuardarPngImportado(string ruta, Texture2D tex, bool esSrgb)
        {
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(ruta, png);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);

            var imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (!imp) return;
            imp.textureType = TextureImporterType.Default;
            imp.sRGBTexture = esSrgb;
            imp.mipmapEnabled = true;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 4;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }

        static Material CrearMaterialImpresoTextura(string nombre, string lamina)
        {
            string ruta = CarpetaMateriales + nombre + ".mat";
            Shader s = Shader.Find(ShaderImpresoTexturaMundo4);
            if (!s) throw new InvalidOperationException("Falta el shader " + ShaderImpresoTexturaMundo4);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = s;
            mat.SetTexture("_MainTex", MaterialesBase.TexturaLamina(lamina));
            mat.SetFloat("_Cede", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material CrearMaterialPintadoTextura(
            string nombreMat, float valFondo, float valTrazo,
            int pigFondo, int pigTrazo, int pigAcento, bool soloColor, bool recorteAlfa) =>
            CrearMaterialPintadoTextura(nombreMat, nombreMat, valFondo, valTrazo, pigFondo, pigTrazo, pigAcento, soloColor, recorteAlfa);

        static Material CrearMaterialPintadoTextura(
            string nombreMat, string nombreTex, float valFondo, float valTrazo,
            int pigFondo, int pigTrazo, int pigAcento, bool soloColor, bool recorteAlfa)
        {
            string ruta = CarpetaMateriales + nombreMat + ".mat";
            Shader s = Shader.Find(ShaderPintadoTexturaMundo4);
            if (!s) throw new InvalidOperationException("Falta el shader " + ShaderPintadoTexturaMundo4);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!mat)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            mat.shader = s;
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetaTexturas + nombreTex + ".png"));
            mat.SetFloat("_ValorFondo", valFondo);
            mat.SetFloat("_ValorTrazo", valTrazo);
            mat.SetFloat("_PigmentoFondo", pigFondo);
            mat.SetFloat("_PigmentoTrazo", pigTrazo);
            mat.SetFloat("_PigmentoAcento", pigAcento);
            mat.SetFloat("_SoloConColor", soloColor ? 1f : 0f);
            if (soloColor) mat.EnableKeyword("_SOLOCONCOLOR_ON");
            else mat.DisableKeyword("_SOLOCONCOLOR_ON");
            mat.SetFloat("_RecorteAlfa", recorteAlfa ? 1f : 0f);
            if (recorteAlfa) mat.EnableKeyword("_RECORTEALFA_ON");
            else mat.DisableKeyword("_RECORTEALFA_ON");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---- Generadores de texturas PINTADAS A PINCEL (R=trazo, G=acento, B=mascara, A=textura) ----

        static Texture2D GenerarNombrePintado(int w, int h, string texto, int semilla, bool bordeDoble = false, bool conOlas = false, bool conLluvia = false)
        {
            var m = new LienzoPintado(w, h, recorteTransparente: false, semilla: semilla);
            // Borde pintado a pulso.
            m.MarcoPincel(0.05f, 0.10f, 0.95f, 0.90f, 0.018f, canalAcento: true);
            if (bordeDoble)
                m.MarcoPincel(0.085f, 0.16f, 0.915f, 0.84f, 0.010f, canalAcento: true);

            // Letras pintadas con pincel de cerdas.
            float yTexto = (conOlas || conLluvia) ? 0.57f : 0.50f;
            m.TextoPincel(texto, 0.50f, yTexto, 0.82f, 0.42f, 0.028f, canalAcento: false);

            if (conOlas)
            {
                m.OndaPincel(0.14f, 0.86f, 0.24f, 0.032f, 3.0f, 0.016f, canalAcento: true);
                m.OndaPincel(0.24f, 0.76f, 0.17f, 0.022f, 2.5f, 0.012f, canalAcento: true);
            }
            if (conLluvia)
            {
                for (int i = 0; i < 8; i++)
                {
                    float rx = 0.16f + i * 0.095f;
                    m.TrazoPincel(new(rx, 0.28f), new(rx - 0.045f, 0.16f), 0.012f, canalAcento: true);
                }
            }
            return m.ATextura();
        }

        static Texture2D GenerarMuralBanco(int w, int h)
        {
            var m = new LienzoPintado(w, h, recorteTransparente: true, semilla: 71);
            // Arco solar y olas de la terraza pintados a pincel detrás del banco.
            m.ArcoPincel(new(0.50f, 0.24f), 0.38f, 0.54f, 0.05f, Mathf.PI - 0.05f, 0.030f, canalAcento: true);
            m.ArcoPincel(new(0.50f, 0.24f), 0.28f, 0.38f, 0.12f, Mathf.PI - 0.12f, 0.024f, canalAcento: false);
            m.OndaPincel(0.08f, 0.92f, 0.22f, 0.045f, 3.2f, 0.026f, canalAcento: false);
            m.OndaPincel(0.14f, 0.86f, 0.12f, 0.035f, 2.6f, 0.020f, canalAcento: true);
            // Pequeña silueta pintada de banco y gaviotas en vuelo.
            m.TrazoPincel(new(0.32f, 0.42f), new(0.68f, 0.42f), 0.024f, canalAcento: false);
            m.TrazoPincel(new(0.36f, 0.42f), new(0.36f, 0.28f), 0.020f, canalAcento: false);
            m.TrazoPincel(new(0.64f, 0.42f), new(0.64f, 0.28f), 0.020f, canalAcento: false);
            m.CurvaPincel(new(0.24f, 0.78f), new(0.30f, 0.86f), new(0.36f, 0.76f), 0.016f, canalAcento: false);
            m.CurvaPincel(new(0.64f, 0.78f), new(0.70f, 0.86f), new(0.76f, 0.76f), 0.016f, canalAcento: false);
            return m.ATextura();
        }

        static Texture2D GenerarEmblemaGrua(int w, int h)
        {
            var m = new LienzoPintado(w, h, recorteTransparente: true, semilla: 79);
            // Gancho de grúa levantando una piedra de la biblioteca entre trazos de garúa.
            m.TrazoPincel(new(0.50f, 0.92f), new(0.50f, 0.56f), 0.026f, canalAcento: false);
            m.ArcoPincel(new(0.50f, 0.44f), 0.13f, 0.15f, -Mathf.PI * 1.15f, Mathf.PI * 0.25f, 0.030f, canalAcento: false);
            // Bloque tallado suspendido y arco de la biblioteca.
            m.MarcoPincel(0.30f, 0.14f, 0.70f, 0.34f, 0.024f, canalAcento: true);
            m.TrazoPincel(new(0.34f, 0.24f), new(0.66f, 0.24f), 0.016f, canalAcento: true);
            for (int i = 0; i < 6; i++)
            {
                float gx = 0.12f + i * 0.15f;
                if (Mathf.Abs(gx - 0.50f) < 0.10f) continue;
                m.TrazoPincel(new(gx, 0.82f), new(gx - 0.08f, 0.50f), 0.016f, canalAcento: true);
            }
            return m.ATextura();
        }

        static Texture2D GenerarEmblemaBiblioteca(int w, int h)
        {
            var m = new LienzoPintado(w, h, recorteTransparente: true, semilla: 83);
            // Libro abierto de archivo pintado en acrílico denso con doble cinta y arcos gemelos.
            m.CurvaPincel(new(0.10f, 0.30f), new(0.30f, 0.44f), new(0.50f, 0.26f), 0.026f, canalAcento: false);
            m.CurvaPincel(new(0.50f, 0.26f), new(0.70f, 0.44f), new(0.90f, 0.30f), 0.026f, canalAcento: false);
            m.CurvaPincel(new(0.10f, 0.72f), new(0.30f, 0.86f), new(0.50f, 0.68f), 0.026f, canalAcento: false);
            m.CurvaPincel(new(0.50f, 0.68f), new(0.70f, 0.86f), new(0.90f, 0.72f), 0.026f, canalAcento: false);
            m.TrazoPincel(new(0.10f, 0.30f), new(0.10f, 0.72f), 0.024f, canalAcento: false);
            m.TrazoPincel(new(0.50f, 0.26f), new(0.50f, 0.68f), 0.024f, canalAcento: false);
            m.TrazoPincel(new(0.90f, 0.30f), new(0.90f, 0.72f), 0.024f, canalAcento: false);
            // Líneas de escritura en las dos páginas (los dos nombres conviviendo en el libro).
            for (int r = 0; r < 3; r++)
            {
                float y = 0.44f + r * 0.11f;
                m.TrazoPincel(new(0.18f, y), new(0.42f, y - 0.02f), 0.015f, canalAcento: true);
                m.TrazoPincel(new(0.58f, y - 0.02f), new(0.82f, y), 0.015f, canalAcento: true);
            }
            // Dos cintas colgantes al pie del lomo.
            m.CurvaPincel(new(0.47f, 0.24f), new(0.40f, 0.14f), new(0.36f, 0.05f), 0.020f, canalAcento: true);
            m.CurvaPincel(new(0.53f, 0.24f), new(0.60f, 0.14f), new(0.64f, 0.05f), 0.020f, canalAcento: true);
            return m.ATextura();
        }

        static Texture2D GenerarMuralSueloPlaza(int w, int h)
        {
            var m = new LienzoPintado(w, h, recorteTransparente: true, semilla: 89);
            // Los dos nombres en renglones separados, altos para leerse en escorzo; las olas quedan en los bordes.
            m.OndaPincel(0.06f, 0.94f, 0.955f, 0.018f, 4.0f, 0.016f, canalAcento: true);
            m.OndaPincel(0.08f, 0.92f, 0.045f, 0.018f, 4.0f, 0.016f, canalAcento: false);
            m.TextoPincel("PORT-SEMBLANT", 0.50f, 0.725f, 0.90f, 0.32f, 0.024f, canalAcento: false);
            m.TextoPincel("LA OTRA ORILLA", 0.50f, 0.270f, 0.90f, 0.32f, 0.024f, canalAcento: true);
            return m.ATextura();
        }

        static Texture2D GenerarEmblemaCaja(int w, int h)
        {
            var m = new LienzoPintado(w, h, recorteTransparente: true, semilla: 97);
            // Dos tallos de caña cruzados + rombo de sal marina + olas del puerto.
            m.CurvaPincel(new(0.20f, 0.18f), new(0.46f, 0.50f), new(0.80f, 0.84f), 0.028f, canalAcento: false);
            m.CurvaPincel(new(0.80f, 0.18f), new(0.54f, 0.50f), new(0.20f, 0.84f), 0.028f, canalAcento: false);
            // Hojas de caña.
            m.CurvaPincel(new(0.62f, 0.66f), new(0.76f, 0.64f), new(0.86f, 0.52f), 0.018f, canalAcento: true);
            m.CurvaPincel(new(0.38f, 0.66f), new(0.24f, 0.64f), new(0.14f, 0.52f), 0.018f, canalAcento: true);
            // Cristal de sal en el centro y ola al pie.
            m.TrazoPincel(new(0.50f, 0.72f), new(0.64f, 0.52f), 0.020f, canalAcento: true);
            m.TrazoPincel(new(0.64f, 0.52f), new(0.50f, 0.32f), 0.020f, canalAcento: true);
            m.TrazoPincel(new(0.50f, 0.32f), new(0.36f, 0.52f), 0.020f, canalAcento: true);
            m.TrazoPincel(new(0.36f, 0.52f), new(0.50f, 0.72f), 0.020f, canalAcento: true);
            m.OndaPincel(0.14f, 0.86f, 0.14f, 0.032f, 3.0f, 0.020f, canalAcento: true);
            return m.ATextura();
        }

        static Texture2D GenerarDibujoLaQueManda(int w, int h)
        {
            var m = new LienzoPintado(w, h, recorteTransparente: true, semilla: 103);
            // Dibujo callejero en tinta sobre la piedra: figura de círculo abierto en pedestal señalando,
            // y dos vecinos trazados inclinando la cabeza (lectura visual de «la que manda» sin texto).
            m.MarcoPincel(0.14f, 0.12f, 0.44f, 0.28f, 0.022f, canalAcento: false); // pedestal
            m.CurvaPincel(new(0.22f, 0.28f), new(0.26f, 0.52f), new(0.29f, 0.64f), 0.024f, canalAcento: false);
            m.CurvaPincel(new(0.36f, 0.28f), new(0.32f, 0.52f), new(0.29f, 0.64f), 0.024f, canalAcento: false);
            // Brazo extendido señalando.
            m.CurvaPincel(new(0.31f, 0.58f), new(0.46f, 0.65f), new(0.60f, 0.68f), 0.022f, canalAcento: false);
            // Cabeza de círculo ABIERTO (la gente ve el hueco real).
            m.ArcoPincel(new(0.29f, 0.78f), 0.095f, 0.115f, 0.42f, Mathf.PI * 2f - 0.42f, 0.022f, canalAcento: false);
            // Dos vecinos inclinados mirando desde la derecha.
            for (int i = 0; i < 2; i++)
            {
                float vx = 0.68f + i * 0.16f;
                m.CurvaPincel(new(vx + 0.04f, 0.14f), new(vx + 0.02f, 0.34f), new(vx - 0.04f, 0.48f), 0.022f, canalAcento: true);
                m.ArcoPincel(new(vx - 0.06f, 0.56f), 0.048f, 0.058f, 0f, Mathf.PI * 2f, 0.018f, canalAcento: true);
            }
            return m.ATextura();
        }

        // ---- Lienzo de máscaras pintadas a pincel (R=trazo, G=acento, B=mascara, A=textura) ----

        sealed class LienzoPintado
        {
            readonly int w, h;
            readonly bool transparente;
            readonly int semilla;
            readonly float[] r, g, b;

            public LienzoPintado(int ancho, int alto, bool recorteTransparente, int semilla)
            {
                w = ancho;
                h = alto;
                transparente = recorteTransparente;
                this.semilla = semilla;
                r = new float[w * h];
                g = new float[w * h];
                b = new float[w * h];
                if (!transparente) Array.Fill(b, 1f);
            }

            void Pincelada(Vector2 uv, float radioPx, bool canalAcento, float intensidad = 1f)
            {
                float cx = uv.x * (w - 1), cy = uv.y * (h - 1);
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radioPx - 2f));
                int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radioPx + 2f));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radioPx - 2f));
                int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radioPx + 2f));
                float[] dest = canalAcento ? g : r;

                for (int y = y0; y <= y1; y++)
                {
                    int fila = y * w;
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        // Borde orgánico de cerda de pincel.
                        float cerda = Mathf.Sin(x * 0.55f + y * 0.35f + semilla) * 0.14f;
                        float a = Mathf.Clamp01((1f - (d - radioPx * (0.86f + cerda)) / 2.2f)) * intensidad;
                        if (a <= 0f) continue;
                        int idx = fila + x;
                        if (a > dest[idx]) dest[idx] = a;
                        if (transparente && a > b[idx]) b[idx] = a;
                    }
                }
            }

            public void TrazoPincel(Vector2 a, Vector2 bPt, float grosorRel, bool canalAcento)
            {
                float baseR = Mathf.Max(2.0f, grosorRel * Mathf.Min(w, h) * 0.5f);
                int pasos = Mathf.Max(14, Mathf.CeilToInt(Vector2.Distance(new(a.x * w, a.y * h), new(bPt.x * w, bPt.y * h)) * 0.75f));
                Vector2 dir = (bPt - a);
                Vector2 perp = dir.sqrMagnitude > 1e-6f ? new Vector2(-dir.y, dir.x).normalized : Vector2.up;
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float pulso = Mathf.Sin(t * Mathf.PI * 2.1f + semilla + a.x * 13f) * 0.0035f;
                    float presion = 0.78f + 0.34f * Mathf.Sin(t * Mathf.PI);
                    Pincelada(Vector2.Lerp(a, bPt, t) + perp * pulso, baseR * presion, canalAcento);
                }
            }

            public void CurvaPincel(Vector2 a, Vector2 ctrl, Vector2 bPt, float grosorRel, bool canalAcento)
            {
                float baseR = Mathf.Max(2.0f, grosorRel * Mathf.Min(w, h) * 0.5f);
                const int pasos = 48;
                for (int i = 0; i <= pasos; i++)
                {
                    float t = (float)i / pasos;
                    float u = 1f - t;
                    Vector2 p = u * u * a + 2f * u * t * ctrl + t * t * bPt;
                    float presion = 0.76f + 0.38f * Mathf.Sin(t * Mathf.PI);
                    Pincelada(p, baseR * presion, canalAcento);
                }
            }

            public void ArcoPincel(Vector2 centro, float rx, float ry, float a0, float a1, float grosorRel, bool canalAcento)
            {
                const int segs = 40;
                Vector2 prev = centro + new Vector2(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry);
                for (int i = 1; i <= segs; i++)
                {
                    float a = Mathf.Lerp(a0, a1, (float)i / segs);
                    Vector2 cur = centro + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                    TrazoPincel(prev, cur, grosorRel, canalAcento);
                    prev = cur;
                }
            }

            public void OndaPincel(float x0, float x1, float yBase, float amp, float ciclos, float grosorRel, bool canalAcento)
            {
                const int segs = 54;
                Vector2 prev = new(x0, yBase);
                for (int i = 1; i <= segs; i++)
                {
                    float t = (float)i / segs;
                    float x = Mathf.Lerp(x0, x1, t);
                    float y = yBase + Mathf.Sin(t * Mathf.PI * 2f * ciclos) * amp;
                    Vector2 cur = new(x, y);
                    TrazoPincel(prev, cur, grosorRel, canalAcento);
                    prev = cur;
                }
            }

            public void MarcoPincel(float x0, float y0, float x1, float y1, float grosorRel, bool canalAcento)
            {
                TrazoPincel(new(x0, y0), new(x1, y0), grosorRel, canalAcento);
                TrazoPincel(new(x1, y0), new(x1, y1), grosorRel, canalAcento);
                TrazoPincel(new(x1, y1), new(x0, y1), grosorRel, canalAcento);
                TrazoPincel(new(x0, y1), new(x0, y0), grosorRel, canalAcento);
            }

            public void TextoPincel(string texto, float cx, float cy, float maxAncho, float altoRel, float grosorRel, bool canalAcento)
            {
                if (string.IsNullOrEmpty(texto)) return;
                string up = texto.ToUpperInvariant();
                float anchoChar = altoRel * ((float)h / w) * 0.68f;
                float paso = anchoChar * 1.24f;
                float total = up.Length * paso - (paso - anchoChar);
                if (total > maxAncho && total > 0.001f)
                {
                    float esc = maxAncho / total;
                    anchoChar *= esc;
                    paso *= esc;
                    total = maxAncho;
                }

                float x0 = cx - total * 0.5f;
                float y0 = cy - altoRel * 0.5f;
                for (int i = 0; i < up.Length; i++)
                {
                    char ch = up[i];
                    if (ch != ' ' && Glifos.TryGetValue(ch, out float[][] trazos))
                    {
                        // Leve vaivén manual en la línea base de cada letra (sin parecer máquina).
                        float vaivenY = Mathf.Sin(i * 1.9f + semilla) * 0.014f;
                        float gx = x0 + i * paso;
                        for (int s = 0; s < trazos.Length; s++)
                        {
                            float[] poly = trazos[s];
                            for (int k = 0; k + 3 < poly.Length; k += 2)
                            {
                                Vector2 pa = new(gx + poly[k] * anchoChar, y0 + vaivenY + poly[k + 1] * altoRel);
                                Vector2 pb = new(gx + poly[k + 2] * anchoChar, y0 + vaivenY + poly[k + 3] * altoRel);
                                TrazoPincel(pa, pb, grosorRel, canalAcento);
                            }
                        }
                    }
                }
            }

            public Texture2D ATextura()
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, linear: true);
                var pix = new Color[w * h];
                for (int y = 0; y < h; y++)
                {
                    int fila = y * w;
                    for (int x = 0; x < w; x++)
                    {
                        int idx = fila + x;
                        float grano = 0.5f + 0.25f * Mathf.Sin(x * 0.19f + y * 0.11f + semilla) + 0.18f * Mathf.Cos(x * 0.07f - y * 0.23f);
                        pix[idx] = new Color(Mathf.Clamp01(r[idx]), Mathf.Clamp01(g[idx]), Mathf.Clamp01(b[idx]), Mathf.Clamp01(grano));
                    }
                }
                tex.SetPixels(pix);
                tex.Apply();
                return tex;
            }
        }
    }
}
