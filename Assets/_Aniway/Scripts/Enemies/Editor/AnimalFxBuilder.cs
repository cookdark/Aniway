using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 동물 이펙트 프리팹 만들기'(에디터 전용). 다시 눌러도 같은 결과다(같은 경로라 .meta가 그대로).
    /// ① Art/Fx/동물/효과.png(가로 한 줄 시트)를 프레임 수대로 잘라 PPU 48·Point·압축 없음으로 가져온다
    /// → ② Prefabs/Fx/동물/효과.prefab(SpriteRenderer + FrameFx)을 만든다. 이미 있으면 프레임만 새로 넣는다(Inspector에서 바꾼 빠르기·반복·정렬은 그대로)
    /// → ③ Resources의 AnimalFxData를 만들고 빈 칸에 프리팹을 잇는다(배율은 그대로).
    /// 그림 변환(크기 줄이기·번짐 지우기)은 이 메뉴가 하지 않는다 — 시트는 이미 48px = 1m로 줄여 둔 것이다(출처는 docs/REFERENCES.md).</summary>
    static class AnimalFxBuilder
    {
        const string Title = "동물 이펙트 프리팹 만들기";
        internal const string ArtRoot = "Assets/_Aniway/Art/Fx";
        internal const string PrefabRoot = "Assets/_Aniway/Prefabs/Fx";
        internal const string DataFolder = "Assets/_Aniway/ScriptableObjects/Enemies/Resources";
        const int PixelsPerUnit = 48;
        const int Ground = 9, Above = 16, Flight = 21;   // 정렬: 몸(10) 뒤 바닥 효과 / 범위 선(15) 위 / 투사체 점(20) 위

        // 동물, 효과(파일 이름), 프레임 수, 빠르기(fps), 반복, 정렬, 데이터 칸. 빠르기는 받은 묶음에 적힌 값이다
        static readonly (string animal, string effect, int frames, float fps, bool loop, int order, string slot)[] Effects =
        {
            ("Fox", "BasicSlash", 8, 24f, false, Above, "FoxSlash"),
            ("Fox", "DashTrail", 8, 24f, false, Ground, "FoxLeapTrail"),
            ("Fox", "LandingBurst", 8, 20f, false, Ground, "FoxLanding"),
            ("Fox", "FoxfireOrbit", 24, 18f, true, Ground, "FoxFireReady"),
            ("Fox", "OrbIdle", 8, 12f, true, Flight, "FoxFireFlight"),
            ("Fox", "FireHit", 8, 24f, false, Above, "FoxFireHit"),
            ("Rhino", "BasicAttack", 8, 22f, false, Above, "RhinoSlash"),
            ("Rhino", "ChargePrep", 8, 15f, false, Ground, "RhinoChargePrep"),
            ("Rhino", "ChargeTrail", 8, 20f, false, Ground, "RhinoChargeTrail"),
            ("Rhino", "GroundImpact", 8, 16f, false, Ground, "RhinoSlam"),
            ("Rhino", "ElasticCharge", 8, 15f, false, Ground, "RhinoElastic"),
            ("Cobra", "FangCharge", 8, 40f, false, Above, "CobraFangCharge"),
            ("Cobra", "FangShot", 8, 18f, true, Flight, "CobraFangFlight"),
            ("Cobra", "FangImpact", 8, 24f, false, Above, "CobraFangImpact"),
            ("Cobra", "BasicAttack", 8, 12f, false, Flight, "CobraBasicFlight"),
            ("Cobra", "VenomStacks", 5, 9f, false, Above, "CobraVenomStacks"),
            ("Cobra", "PoisonDOT", 6, 10f, true, Ground, "CobraPoisonDot"),
            ("Roadrunner", "WindThrust", 8, 40f, false, 16, "WindThrust"),
            ("Roadrunner", "WindFinisher", 8, 40f, false, 16, "WindFinisher"),
            ("Roadrunner", "WindGather", 8, 15f, true, 9, "WindGather"),
            ("Roadrunner", "WindImpact", 8, 26f, false, 16, "WindImpact"),
            ("Roadrunner", "WindTrail", 8, 28f, false, 9, "WindTrail"),
            ("Roadrunner", "WindHit", 8, 35f, false, 16, "WindHit"),
            ("Turtle", "TurtleBasicAttack", 6, 10f, true, 21, "TurtleBasicAttack"),
            ("Turtle", "TurtleShieldCreate", 6, 10f, false, 16, "TurtleShieldCreate"),
            ("Turtle", "TurtleShieldHit", 6, 12f, false, 16, "TurtleShieldHit"),
            ("Turtle", "TurtleShieldBreak", 6, 12f, false, 16, "TurtleShieldBreak"),
            ("Turtle", "TurtlePassiveRipple", 6, 8f, true, 9, "TurtlePassiveRipple"),
            ("Turtle", "TurtleEnemyHit", 6, 12f, false, 16, "TurtleEnemyHit"),
            ("Platypus", "PlatypusFlight", 3, 18f, true, 21, "PlatypusFlight"),
            ("Platypus", "PlatypusImpact", 5, 24f, false, 16, "PlatypusImpact"),
            ("Platypus", "PlatypusDetectionWave", 8, 12f, false, 9, "PlatypusDetectionWave"),
            ("Platypus", "PlatypusAttackCancel", 8, 17f, false, 16, "PlatypusAttackCancel"),
            ("Platypus", "PlatypusOpeningSpark", 8, 16f, false, 16, "PlatypusWeaknessSense"),
            ("Rhino", "RhinoBindRocks", 8, 20f, false, 16, "RhinoBindRocks"),
            ("Drone", "DroneSpawn", 8, 12f, false, 0, "DroneSpawn"),
            ("Drone", "DroneMove", 8, 8f, true, 0, "DroneMove"),
            ("Drone", "DroneDestroy", 6, 10f, false, 4, "DroneDestroy"),
        };

        [MenuItem("AniWay/" + Title)]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            try { Build(); }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message, "확인");
            }
        }

        internal static void Build()
        {
            AnimalFxData data = LoadOrCreate<AnimalFxData>(DataFolder, AnimalFxData.ResourceName, d => { });
            var so = new SerializedObject(data);
            int linked = 0;
            foreach (var e in Effects)
            {
                Sprite[] frames = ImportStrip($"{ArtRoot}/{e.animal}/{e.effect}.png", e.frames);
                FrameFx prefab = LoadOrCreatePrefab($"{PrefabRoot}/{e.animal}/{e.effect}.prefab", frames, e.fps, e.loop, e.order);
                SerializedProperty slot = so.FindProperty(e.slot + ".Prefab");
                if (slot.objectReferenceValue != null) continue;
                slot.objectReferenceValue = prefab;
                linked++;
            }
            SerializedProperty paralysis = so.FindProperty("PlatypusParalysis.Prefab");
            if (paralysis.objectReferenceValue == null)
            {
                var effect = Resources.Load<FrameFx>("StatusEffects/ElectricParalysis");
                if (effect != null)
                {
                    paralysis.objectReferenceValue = effect;
                    linked++;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);
            Debug.Log($"[{Title}] 완료 — 효과 {Effects.Length}개 · 빈 칸 {linked}개 이음 · 데이터 {AssetDatabase.GetAssetPath(data)}", data);
        }

        // 가로 한 줄 시트를 프레임 수대로 같은 너비로 자른다. 프레임 이름(효과_00 …)이 같으면 번호(ID)를 그대로 둔다 → 다시 눌러도 연결이 안 끊긴다
        internal static Sprite[] ImportStrip(string path, int count)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new System.InvalidOperationException("시트 그림이 없다: " + path);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width % count != 0) throw new System.InvalidOperationException($"{path}: 너비 {width}px가 프레임 {count}개로 나누어떨어지지 않는다");
            int cell = width / count;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            string name = Path.GetFileNameWithoutExtension(path);
            var existing = provider.GetSpriteRects().ToDictionary(rect => rect.name);
            SpriteRect[] rects = Enumerable.Range(0, count).Select(i =>
            {
                string frameName = $"{name}_{i:D2}";
                SpriteRect frame = existing.TryGetValue(frameName, out SpriteRect previous) ? previous : new SpriteRect
                {
                    name = frameName,
                    spriteID = GUID.Generate(),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                };
                frame.rect = new Rect(i * cell, 0, cell, height);
                return frame;
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
        }

        // 없으면 만들고(빠르기·반복·정렬을 넣음), 있으면 프레임만 새로 넣는다
        internal static FrameFx LoadOrCreatePrefab(string path, Sprite[] frames, float fps, bool loop, int order, int loopStartFrame = 0)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            bool exists = File.Exists(path);
            GameObject root = exists ? PrefabUtility.LoadPrefabContents(path) : new GameObject(Path.GetFileNameWithoutExtension(path));
            try
            {
                var renderer = root.GetComponent<SpriteRenderer>();
                if (renderer == null) renderer = root.AddComponent<SpriteRenderer>();
                var fx = root.GetComponent<FrameFx>();
                if (fx == null) fx = root.AddComponent<FrameFx>();
                renderer.sprite = frames.Length > 0 ? frames[0] : null;   // 프리팹 미리보기용 첫 장
                var so = new SerializedObject(fx);
                SerializedProperty list = so.FindProperty("_frames");
                list.arraySize = frames.Length;
                for (int i = 0; i < frames.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
                if (!exists)
                {
                    renderer.sortingOrder = order;
                    so.FindProperty("_fps").floatValue = fps;
                    so.FindProperty("_loop").boolValue = loop;
                    so.FindProperty("_loopStartFrame").intValue = loopStartFrame;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<FrameFx>();
            }
            finally
            {
                if (exists) PrefabUtility.UnloadPrefabContents(root);
                else Object.DestroyImmediate(root);
            }
        }

        // Assets/_Aniway/Prefabs/Fx/Fox처럼 여러 단계 폴더를 차례로 만든다
        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
