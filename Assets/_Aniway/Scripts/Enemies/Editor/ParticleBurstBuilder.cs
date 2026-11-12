using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>한 번에 터지는 파티클 프리팹 만들기(에디터 전용 — 교대 연기·스킬 시전 파티클).
    /// 원 둘레에서 바깥으로 Count개를 한꺼번에 뿌리고(Burst), 작아지며 흐려지다 사라진다. 다 끝나면 오브젝트가 스스로 지워진다(Stop Action: Destroy).
    /// 재질은 몸 그림과 같은 URP 기본 스프라이트 재질이고 그림이 없어 흰 네모가 된다(픽셀 그림체와 맞다). 2D 렌더러는 파티클 기본 재질로도 이것을 쓴다.
    /// 이미 있으면 그대로 둔다(Inspector에서 바꾼 파티클 값 유지).</summary>
    static class ParticleBurstBuilder
    {
        const string SpriteMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";

        /// <summary>처음 만들 때 넣는 값. 범위(Vector2)는 (가장 작게, 가장 크게) — 하나하나 그 사이에서 무작위.</summary>
        public struct Settings
        {
            public int Count;
            public Vector2 Lifetime;   // 초
            public Vector2 Speed;      // m/초
            public Vector2 Size;       // m
            public Color Color;
            public float Gravity;      // 음수면 위로 떠오른다
            public float Radius;       // 뿌리는 원의 반지름(m)
            public int Order;          // 정렬 순서(몸 = 10)
            public bool PlayOnAwake;   // false면 쓰는 쪽이 색을 칠한 뒤 Play()를 부른다
        }

        public static ParticleSystem LoadOrCreate(string path, Settings s)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ParticleSystem>(path);
            if (existing != null) return existing;
            var material = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            if (material == null) throw new System.InvalidOperationException("찾지 못했다: " + SpriteMaterialPath);
            var go = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            try
            {
                var burst = go.AddComponent<ParticleSystem>();
                burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // 도는 중에는 길이를 바꿀 수 없다
                SetMain(burst.main, s);
                var emission = burst.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)s.Count) });
                var shape = burst.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;   // 화면과 같은 면(XY)의 원에서 바깥으로
                shape.radius = s.Radius;
                var fade = burst.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                fade.color = gradient;
                var shrink = burst.sizeOverLifetime;
                shrink.enabled = true;
                shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.sortingOrder = s.Order;
                return PrefabUtility.SaveAsPrefabAsset(go, path).GetComponent<ParticleSystem>();
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        static void SetMain(ParticleSystem.MainModule main, Settings s)
        {
            main.duration = Mathf.Max(0.1f, s.Lifetime.y);
            main.loop = false;
            main.playOnAwake = s.PlayOnAwake;
            main.startLifetime = new ParticleSystem.MinMaxCurve(s.Lifetime.x, s.Lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(s.Speed.x, s.Speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(s.Size.x, s.Size.y);
            main.startColor = s.Color;
            main.gravityModifier = s.Gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = Mathf.Max(1, s.Count);
        }
    }
}
