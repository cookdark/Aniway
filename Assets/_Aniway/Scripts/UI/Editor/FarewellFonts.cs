using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace AniWay
{
    sealed class FarewellFonts
    {
        const string Folder = "Assets/_Aniway/UI/Fonts/";
        public TMP_FontAsset Medium { get; }
        public TMP_FontAsset SemiBold { get; }
        public TMP_FontAsset Bold { get; }
        public TMP_FontAsset ExtraBold { get; }
        public TMP_FontAsset MethodHeading { get; }

        public FarewellFonts()
        {
            // Inter covers the Latin lettering and numbers. The existing Korean
            // typeface supplies Hangul in the corresponding available weights.
            var koreanMedium = Load("Pretendard/Pretendard-Medium", ".otf");
            var koreanBold = Load("Pretendard/Pretendard-Bold", ".otf");
            MethodHeading = Load("HeirOfLight/HeirofLightBold", ".ttf");
            Medium = Load("Inter/Inter-Medium", ".ttf", koreanMedium);
            SemiBold = Load("Inter/Inter-SemiBold", ".ttf", koreanBold);
            Bold = Load("Inter/Inter-Bold", ".ttf", koreanBold);
            ExtraBold = Load("Inter/Inter-ExtraBold", ".ttf", koreanBold);
        }

        static TMP_FontAsset Load(string relativePath, string extension, TMP_FontAsset fallback = null)
        {
            string assetPath = Folder + relativePath + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (asset != null) return asset;

            var source = AssetDatabase.LoadAssetAtPath<Font>(Folder + relativePath + extension);
            if (source == null) throw new System.IO.FileNotFoundException("Missing farewell font.", relativePath + extension);
            asset = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (fallback != null) asset.fallbackFontAssetTable.Add(fallback);
            string name = System.IO.Path.GetFileName(relativePath);
            asset.name = name;
            asset.atlasTexture.name = name + " Atlas";
            asset.material.name = name + " Material";
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
