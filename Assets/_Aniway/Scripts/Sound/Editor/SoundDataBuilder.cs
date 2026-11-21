using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 소리 데이터 만들기'(에디터 전용). 다시 눌러도 같은 결과다 — 빈 칸만 채워서 Inspector에서 바꾼 파일·음량은 그대로 둔다.
    /// ① Audio/Sfx(*.wav)·Audio/Music(*.ogg) 가져오기 설정(효과음 Decompress On Load, 배경 음악 Streaming)
    /// → ② Resources의 SoundData를 만들고 빈 칸을 파일 이름으로 채운다 → ③ 믹서 그룹(SFX·BGM) → ④ 메뉴 데이터의 클릭 소리를 click.wav로.</summary>
    static class SoundDataBuilder
    {
        const string Title = "소리 데이터 만들기";
        const string SfxFolder = "Assets/_Aniway/Audio/Sfx";
        const string MusicFolder = "Assets/_Aniway/Audio/Music";
        const string DataFolder = "Assets/_Aniway/ScriptableObjects/Sound/Resources";
        const string OldClick = "Click_Temp";

        // 칸(SoundData의 이름) → 파일(Audio/Sfx/이름.wav). 더 좋은 소리로 바꿀 때는 같은 이름으로 파일만 갈아 끼운다
        static readonly (string slot, string file)[] Slots =
        {
            ("AttackFox", "atk_fox"), ("AttackRhino", "atk_rhino"), ("AttackCobra", "atk_cobra"),
            ("AttackTurtle", "atk_turtle"), ("AttackRoadrunner", "atk_roadrunner"), ("AttackPlatypus", "atk_platypus"),
            ("Hit", "hit"), ("HitHeavy", "hit_heavy"), ("PlayerHurt", "player_hurt"), ("EnemyDie", "enemy_die"),
            ("Weaken", "weaken"), ("DotTick", "poison_tick"),
            ("Dash", "dash"), ("WindStepDash", "skill_roadrunner"), ("Swap", "swap"), ("Telegraph", "telegraph"),
            ("Blocked", "blocked"), ("BossGuarded", "blocked"), ("Pierce", "pierce"), ("Cancel", "cancel"), ("Bind", "bind"), ("WallHit", "wall_hit"),
            ("FoxLeap", "skill_fox_leap"), ("FoxLand", "skill_fox_land"), ("RhinoCharge", "skill_rhino_charge"),
            ("RhinoSlam", "skill_rhino_slam"), ("WindGather", "skill_wind"), ("PlatypusZap", "skill_platypus_zap"),
            ("CobraFang", "skill_cobra_fang"), ("CobraPop", "skill_cobra_pop"),
            ("TurtleShield", "skill_turtle_shield"), ("ShieldHit", "shield_hit"), ("ShieldBreak", "shield_break"),
            ("PurifyStart", "purify_start"), ("PurifyPulse", "purify_pulse"), ("PurifyCancel", "purify_cancel"),
            ("Purified", "purified"), ("Eat", "eat"), ("Pickup", "pickup"),
            ("DoorLock", "door_lock"), ("DoorOpen", "door_open"), ("StageStart", "stage_start"),
            ("BossIntro", "boss_intro"), ("BossBreak", "boss_break"), ("BossDown", "boss_down"),
            ("DroneSpawn", "drone_spawn"), ("Explosion", "explosion"),
            ("Devour", "devour"), ("Homecoming", "homecoming"), ("Blessing", "blessing"), ("GameOver", "game_over"),
        };

        // 배경 음악 칸 → 파일(Audio/Music/이름.ogg)
        static readonly (string field, string file)[] Music =
        {
            ("MusicTitle", "bgm_title"), ("MusicLab", "bgm_lab"), ("MusicSwamp", "bgm_swamp"),
            ("MusicDesert", "bgm_desert"), ("MusicBoss", "bgm_boss"), ("MusicEnding", "bgm_ending"),
        };

        [MenuItem("AniWay/" + Title)]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            try
            {
                ImportSettings();
                EnsureFolder(DataFolder);
                SoundData data = LoadOrCreate<SoundData>(DataFolder, SoundData.ResourceName, d => { });
                var so = new SerializedObject(data);
                int linked = 0;
                foreach (var (slot, file) in Slots) linked += Link(so.FindProperty(slot + ".Clip"), $"{SfxFolder}/{file}.wav", slot);
                foreach (var (field, file) in Music) linked += Link(so.FindProperty(field), $"{MusicFolder}/{file}.ogg", field);
                var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(UiAssetBuilder.MixerPath);
                if (mixer == null) throw new System.InvalidOperationException("믹서가 없다: " + UiAssetBuilder.MixerPath);
                linked += Link(so.FindProperty("SfxGroup"), UiAssetBuilder.FindGroup(mixer, "SFX"), "SfxGroup");
                linked += Link(so.FindProperty("BgmGroup"), UiAssetBuilder.FindGroup(mixer, "BGM"), "BgmGroup");
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssetIfDirty(data);
                bool click = SetClickSound();
                Debug.Log($"[{Title}] 완료 — 칸 {Slots.Length}개·음악 {Music.Length}곡 · 빈 칸 {linked}개 채움 · 클릭 소리 {(click ? "click.wav로 바꿈" : "그대로")} · 데이터 {AssetDatabase.GetAssetPath(data)}", data);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message, "확인");
            }
        }

        // 효과음은 짧아서 미리 풀어 두고(Decompress On Load), 배경 음악은 길어서 읽으며 튼다(Streaming). 이미 맞으면 다시 가져오지 않는다
        static void ImportSettings()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SfxFolder, MusicFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;
                bool music = path.StartsWith(MusicFolder);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                AudioClipLoadType load = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                if (settings.loadType == load && importer.loadInBackground == music) continue;
                settings.loadType = load;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = music;
                importer.SaveAndReimport();
            }
        }

        // 칸이 비어 있을 때만 채운다(채웠으면 1)
        static int Link(SerializedProperty property, string clipPath, string name) =>
            Link(property, AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath), name, clipPath);

        static int Link(SerializedProperty property, Object value, string name, string from = null)
        {
            if (property == null) throw new System.InvalidOperationException("SoundData에 칸이 없다: " + name);
            if (property.objectReferenceValue != null) return 0;
            if (value == null) throw new System.InvalidOperationException("찾지 못했다: " + (from ?? name));
            property.objectReferenceValue = value;
            return 1;
        }

        // 메뉴 데이터의 클릭 소리: 비었거나 예전 임시 소리(Click_Temp)일 때만 click.wav로 바꾼다(Inspector에서 고른 다른 소리는 그대로)
        static bool SetClickSound()
        {
            MenuData menu = UiAssetBuilder.LoadOrCreateMenuData();
            var click = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/click.wav");
            if (click == null || menu.ClickSound == click) return false;
            if (menu.ClickSound != null && menu.ClickSound.name != OldClick) return false;
            var so = new SerializedObject(menu);
            so.FindProperty("ClickSound").objectReferenceValue = click;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(menu);
            AssetDatabase.SaveAssetIfDirty(menu);
            return true;
        }

        // Assets/_Aniway/ScriptableObjects/Sound/Resources처럼 여러 단계 폴더를 차례로 만든다
        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
