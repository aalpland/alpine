using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace AlpineSki.EditorTools
{
    /// <summary>Proje adını "Alpine Descent", açılış ekranını Poppins Black "TahaDev" ve telefon/masaüstü ikonlarını AppIcon.png yapar.</summary>
    public static class AppBrandingSetup
    {
        const string IconPath = "Assets/_Ski/AppIcon.png";
        const string SplashPath = "Assets/_Ski/TahaDevSplash.png";
        const string DoneKey = "AlpineDescent_BrandingApplied_v7";

        [InitializeOnLoadMethod]
        static void AutoApplyOnce()
        {
            if (SessionState.GetBool(DoneKey, false)) return;
            SessionState.SetBool(DoneKey, true);
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) Apply();
            };
        }

        [MenuItem("Tools/Alpine Ski/Ad ve İkonu Uygula")]
        public static void Apply()
        {
            PlayerSettings.companyName = "TahaDev";
            PlayerSettings.productName = "Alpine Descent";

            EnsureSprite(IconPath, true);
            EnsureSprite(SplashPath, false);

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (iconTex != null)
            {
                SetTargetIcons(NamedBuildTarget.Unknown, iconTex);
                SetTargetIcons(NamedBuildTarget.Standalone, iconTex);
                SetTargetIcons(NamedBuildTarget.Android, iconTex);
                SetAllAndroidPlatformIcons(iconTex);
            }
            else
            {
                Debug.LogWarning("Alpine Descent: " + IconPath + " bulunamadı.");
            }

            // Açılış ekranı: Unity logosu kapalı, yalnızca Poppins Black "TahaDev" yazısı
            var splashSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SplashPath);
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.07f, 0.09f, 0.14f, 1f);
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow;
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
            PlayerSettings.SplashScreen.overlayOpacity = 0f;

            if (splashSprite != null)
            {
                var logo = PlayerSettings.SplashScreenLogo.Create(2.5f, splashSprite);
                PlayerSettings.SplashScreen.logos = new[] { logo };
            }
            else
            {
                Debug.LogWarning("Alpine Descent: " + SplashPath + " bulunamadı.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Alpine Descent: TahaDev açılış ekranı ve tüm Android/masaüstü ikonları uygulandı.");
        }

        static void EnsureSprite(string path, bool readable)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            if (importer.textureType == TextureImporterType.Sprite && importer.isReadable == readable && !importer.mipmapEnabled)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = readable;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        static void SetTargetIcons(NamedBuildTarget target, Texture2D tex)
        {
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            int count = target == NamedBuildTarget.Unknown ? 1 : sizes.Length;
            if (count <= 0) return;

            var icons = new Texture2D[count];
            for (int i = 0; i < count; i++) icons[i] = tex;
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
        }

        static void SetAllAndroidPlatformIcons(Texture2D tex)
        {
            var kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
            if (kinds == null) return;

            foreach (var kind in kinds)
            {
                var platformIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                if (platformIcons == null || platformIcons.Length == 0) continue;

                foreach (var slot in platformIcons)
                {
                    int layers = Mathf.Max(1, slot.maxLayerCount);
                    var textures = new Texture2D[layers];
                    for (int l = 0; l < layers; l++) textures[l] = tex;
                    slot.SetTextures(textures);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, platformIcons);
            }
        }
    }
}
