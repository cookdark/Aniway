using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace AniWay
{
    public static class GenerateAnimalAnimationAssets
    {
        private const int PixelsPerUnit = 48;
        private const string Root = "Assets/_Aniway/Animation/Characters";

        [InitializeOnLoadMethod]
        private static void OnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(Root + "/Turtle/Turtle.controller") && !EditorApplication.isPlayingOrWillChangePlaymode)
                    Run();
            };
        }

        [MenuItem("Tools/AniWay/Import Player Motions")]
        public static void Run()
        {
            foreach (string animal in new[] { "Turtle", "Fox", "Platypus", "Cobra", "Rhino", "Roadrunner" })
            {
                string prefix = $"{Root}/{animal}/{animal}";
                AnimationClip idle = CreateClip(prefix + "_Idle", 8, 8);
                string walkPath = prefix + "_Walk";
                // 여우는48px 그림의 별도 표시 크기·발 기준을 유지한다.
                AnimationClip walk = File.Exists(walkPath + ".png")
                    ? (animal == "Fox"
                        ? AssetDatabase.LoadAssetAtPath<AnimationClip>(walkPath + ".anim")
                        : CreateClip(walkPath, animal == "Cobra" ? 12 : 8, 12))
                    : null;
                var controller = AnimatorController.CreateAnimatorControllerAtPath(prefix + ".controller");
                controller.AddParameter("Moving", AnimatorControllerParameterType.Bool);
                var machine = controller.layers[0].stateMachine;
                var idleState = machine.AddState("Idle", new Vector3(280, 90));
                idleState.motion = idle;
                idleState.writeDefaultValues = false;
                machine.defaultState = idleState;
                if (walk != null)
                {
                    var walkState = machine.AddState("Walk", new Vector3(280, 180));
                    walkState.motion = walk;
                    walkState.writeDefaultValues = false;
                    Connect(idleState, walkState, AnimatorConditionMode.If);
                    Connect(walkState, idleState, AnimatorConditionMode.IfNot);
                }

                int attackRate = animal switch
                {
                    "Fox" or "Cobra" => 20,
                    "Turtle" or "Platypus" => 15,
                    "Roadrunner" => 30,
                    _ => 12
                };
                AddAction(machine, prefix, "Attack", attackRate, 90);
                AddImportedAction(machine, prefix + "_MoveAttack.anim", "MoveAttack", 350);
                AddAction(machine, prefix, "Dash", 12, 220);
                if (animal == "Roadrunner") AddAction(machine, prefix, "AttackFinisher", attackRate, 285);
                if (animal == "Roadrunner")
                    AddImportedAction(machine, prefix + "_MoveFinisherAttack.anim", "MoveFinisherAttack", 425);
                string[] skillMotions =
                {
                    "SkillFoxLeap", "SkillTurtleShield", "SkillRhinoCharge",
                    "SkillWindGather", "SkillPlatypusPulse", "SkillCobraShot"
                };
                for (int i = 0; i < skillMotions.Length; i++)
                    AddImportedAction(machine, prefix + "_" + skillMotions[i] + ".anim",
                        skillMotions[i], 90 + i * 65);

                var data = AssetDatabase.LoadAssetAtPath<PlayerAnimalData>(
                    $"Assets/_Aniway/ScriptableObjects/Player/Animal_{animal}_Test.asset");
                if (data == null) throw new InvalidOperationException(animal);
                data.BodyAnimation = controller;
                EditorUtility.SetDirty(data);
                Debug.Log($"Motion verified: {animal}, idle {idle.length:F3}s, walk {(walk != null ? walk.length : 0):F3}s");
            }
            AssetDatabase.SaveAssets();
        }

        private static void AddAction(AnimatorStateMachine machine, string prefix, string name, int fps, float y)
        {
            string path = prefix + "_" + name;
            if (!File.Exists(path + ".png")) return;

            AnimationClip clip = CreateClip(path, 6, fps, loop: false);
            var state = machine.AddState(name, new Vector3(490, y));
            state.motion = clip;
            state.writeDefaultValues = false;
        }

        private static void AddImportedAction(AnimatorStateMachine machine, string path, string name, float y)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) throw new InvalidOperationException($"Missing moving attack clip: {path}");
            var state = machine.AddState(name, new Vector3(490, y));
            state.motion = clip;
            state.writeDefaultValues = false;
        }

        private static void Connect(AnimatorState source, AnimatorState destination, AnimatorConditionMode condition)
        {
            var transition = source.AddTransition(destination);
            transition.hasExitTime = false;
            transition.duration = 0;
            transition.AddCondition(condition, 0, "Moving");
        }

        private static AnimationClip CreateClip(string path, int frameCount, int fps, int cellSize = 48, int pivotY = 4, bool loop = true)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path + ".png");
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != frameCount * cellSize || height != cellSize) throw new InvalidOperationException(path);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(textureSettings);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            string name = Path.GetFileName(path);
            var existingRects = provider.GetSpriteRects().ToDictionary(rect => rect.name, rect => rect.spriteID);
            var rects = Enumerable.Range(0, frameCount).Select(i =>
            {
                string frameName = $"{name}_{i:D2}";
                return new SpriteRect
                {
                    name = frameName,
                    spriteID = existingRects.TryGetValue(frameName, out var id) ? id : GUID.Generate(),
                    rect = new Rect(i * cellSize, 0, cellSize, cellSize),
                    pivot = new Vector2(0.5f, (float)pivotY / cellSize),
                    alignment = SpriteAlignment.Custom
                };
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();

            Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(path + ".png").OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
            if (frames.Length != frameCount || frames.Any(frame => frame.rect.size != Vector2.one * cellSize ||
                frame.pivot != new Vector2(cellSize * 0.5f, pivotY)))
                throw new InvalidOperationException($"Invalid frame import: {path}");
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path + ".anim");
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip { name = name };
            clip.frameRate = fps;
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = frames.Select((frame, i) => new ObjectReferenceKeyframe { time = i / (float)fps, value = frame }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            if (isNew) AssetDatabase.CreateAsset(clip, path + ".anim");
            else EditorUtility.SetDirty(clip);
            var savedKeys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            if (!savedKeys.Select(key => key.value).SequenceEqual(frames))
                throw new InvalidOperationException($"Invalid clip frames: {path}");
            return clip;
        }
    }
}
