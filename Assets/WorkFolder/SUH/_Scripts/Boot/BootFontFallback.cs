using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class BootFontFallback
    {
        private static readonly string[] FileCandidates =
        {
            "segoeui.ttf",
            "malgun.ttf",
            "yugothr.ttc",
            "meiryo.ttc",
            "arial.ttf"
        };

        private readonly TMP_FontAsset _primary;

        public BootFontFallback(Font primary, Canvas canvas)
        {
            _primary = TMP_FontAsset.CreateFontAsset(primary, 19, 5, GlyphRenderMode.RASTER_HINTED, 1024, 1024);
            _primary.hideFlags = HideFlags.DontSave;
            _primary.atlasTexture.filterMode = FilterMode.Point;
            _primary.fallbackFontAssetTable = CreateFallbacks();

            foreach (TMP_Text label in canvas.GetComponentsInChildren<TMP_Text>(true))
                label.font = _primary;
        }

        public void Dispose()
        {
            foreach (TMP_FontAsset fallback in _primary.fallbackFontAssetTable)
                Object.Destroy(fallback);

            Object.Destroy(_primary);
        }

        private static List<TMP_FontAsset> CreateFallbacks()
        {
            List<TMP_FontAsset> fonts = new();
            Dictionary<string, string> fileMap = new(StringComparer.OrdinalIgnoreCase);
            foreach (string path in Font.GetPathsToOSFonts())
                fileMap.TryAdd(Path.GetFileName(path), path);

            foreach (string file in FileCandidates)
            {
                if (!fileMap.TryGetValue(file, out string fontPath))
                    continue;

                if (TMP_FontAsset.CreateFontAsset(fontPath, 0, 44, 5, GlyphRenderMode.SDFAA, 512, 512) is not TMP_FontAsset fallback)
                    continue;

                fallback.hideFlags = HideFlags.DontSave;
                fonts.Add(fallback);
            }

            return fonts;
        }
    }
}
