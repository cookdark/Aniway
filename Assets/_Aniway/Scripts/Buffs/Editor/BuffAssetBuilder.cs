using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>1스테이지 버프 6개와 후보군 에셋을 만든다. 에디터 전용.
    /// 이미 있으면 그대로 쓴다 → Inspector에서 바꾼 수치·그림이 메뉴를 다시 눌러도 남는다.
    /// 이름·효과·수치와 후보 6개 구성은 명세서의 1스테이지 버프 표 초기값이다.
    /// 카드 꾸밈(아이콘·분류·추천 동물)은 FillCardDesign이 빈 칸만 채운다(메뉴 '게임 안 창 디자인 입히기').</summary>
    static class BuffAssetBuilder
    {
        const string Folder = "Assets/_Aniway/ScriptableObjects/Buffs";

        static readonly (string file, string name, string effect, BuffStat stat, float amount)[] Stage1 =
        {
            ("Buff_SturdyBody", "튼튼한 체질", "최대 HP 증가", BuffStat.MaxHp, 0.2f),
            ("Buff_SharpAttack", "날카로운 공격", "기본 공격 피해 증가", BuffStat.BasicDamage, 0.2f),
            ("Buff_QuickHands", "빠른 손놀림", "기본 공격 속도 증가", BuffStat.AttackSpeed, 0.15f),
            ("Buff_StrongAbility", "강한 능력", "스킬의 직접 피해·보호막량 증가", BuffStat.SkillPower, 0.2f),
            ("Buff_QuickReuse", "빠른 재사용", "스킬 재사용 대기 감소", BuffStat.SkillCooldown, 0.15f),
            ("Buff_EfficientUse", "효율적인 소모", "스킬 포만감 비용 감소", BuffStat.SkillCost, 0.2f),
        };

        // 카드 꾸밈: 아이콘 파일(Game/Buff/buff_icon_<이름>.png)·분류·추천 동물(AnimalId).
        // 추천은 1스테이지 초안(팀 확인 필요): 명세서 버프 표의 '활용 방향'과 동물별 전투 성향 표에서 뽑았다.
        // 효율적인 소모는 스킬 포만감 비용이 20인 세 동물 중 재사용 대기가 짧은(9초) 코브라·코뿔소
        static readonly (string file, string icon, BuffCategory category, string[] recommended)[] Design =
        {
            ("Buff_SturdyBody", "tough", BuffCategory.Survival, new[] { "Fox", "Rhino", "Roadrunner" }),
            ("Buff_SharpAttack", "sharp", BuffCategory.BasicAttack, new[] { "Cobra", "Platypus" }),
            ("Buff_QuickHands", "quick", BuffCategory.BasicAttack, new[] { "Roadrunner", "Platypus" }),
            ("Buff_StrongAbility", "strong", BuffCategory.Skill, new[] { "Turtle", "Rhino" }),
            ("Buff_QuickReuse", "cooldown", BuffCategory.Skill, new[] { "Turtle", "Fox" }),
            ("Buff_EfficientUse", "efficient", BuffCategory.Skill, new[] { "Cobra", "Rhino" }),
        };

        /// <summary>버프 데이터의 빈 칸(아이콘·분류·추천 동물)만 채운다. Inspector에서 넣은 값은 그대로 둔다. 바뀐 버프 수를 돌려준다.</summary>
        public static int FillCardDesign(AnimalCardData[] animals)
        {
            int changedBuffs = 0;
            foreach (var row in Design)
            {
                var buff = AssetDatabase.LoadAssetAtPath<BuffData>($"{Folder}/{row.file}.asset");
                if (buff == null) continue;
                bool changed = false;
                if (buff.Icon == null)
                {
                    buff.Icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{MenuSkinLoader.BuffFolder}buff_icon_{row.icon}.png");
                    changed |= buff.Icon != null;
                }
                if (buff.Category == BuffCategory.None)
                {
                    buff.Category = row.category;
                    changed = true;
                }
                if (buff.Recommended == null || buff.Recommended.Length == 0)
                {
                    buff.Recommended = AnimalsById(row.recommended, animals);
                    changed |= buff.Recommended.Length > 0;
                }
                if (!changed) continue;
                EditorUtility.SetDirty(buff);
                changedBuffs++;
            }
            return changedBuffs;
        }

        static PlayerAnimalData[] AnimalsById(string[] ids, AnimalCardData[] cards)
        {
            var found = new List<PlayerAnimalData>();
            foreach (string id in ids)
                foreach (AnimalCardData card in cards)
                    if (card != null && card.Animal != null && card.Animal.AnimalId == id) found.Add(card.Animal);
            return found.ToArray();
        }

        public static StageBuffPool LoadOrCreateStage1Pool()
        {
            EnemyTestPrefabBuilder.EnsureFolder(Folder);
            var buffs = new BuffData[Stage1.Length];
            for (int i = 0; i < Stage1.Length; i++)
            {
                var row = Stage1[i];
                buffs[i] = LoadOrCreate<BuffData>(row.file, b =>
                {
                    b.DisplayName = row.name;
                    b.Effect = row.effect;
                    b.Target = "파티 전체";
                    b.Stat = row.stat;
                    b.Amount = row.amount;
                });
            }
            return LoadOrCreate<StageBuffPool>("BuffPool_Stage1", p =>
            {
                p.Stage = 1;
                p.OfferCount = 2;
                p.Candidates = buffs;
            });
        }

        static T LoadOrCreate<T>(string fileName, System.Action<T> setup) where T : ScriptableObject
        {
            string path = $"{Folder}/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            setup(asset);
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log("[버프] 새 데이터: " + path);
            return asset;
        }
    }
}
