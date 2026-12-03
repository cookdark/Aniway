using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AniWay
{
    // References shared with animal selection and the HUD. The guide's illustrations contain no labels.
    internal sealed class FieldGuideAssets : ScriptableObject
    {
        public TMP_FontAsset Font;
        public MenuSkin Menu;
        public HudSkin Hud;
        public ElementPalette Palette;
        public AnimalCardData[] Animals;
        public EnemyData[] Enemies;
        public Sprite Food, Healing, Pillar, Defense;

        private readonly Dictionary<string, Sprite> _images = new();
        private readonly Dictionary<string, Sprite[]> _strips = new();

        internal static FieldGuideAssets Load() => Resources.Load<FieldGuideAssets>("FieldGuide/Catalog");

        internal Sprite Image(string name)
        {
            if (!_images.TryGetValue(name, out Sprite sprite) || sprite == null)
                _images[name] = sprite = Resources.Load<Sprite>($"FieldGuide/{name}");
            return sprite;
        }

        internal Sprite Illustration(string name, int index, int count)
        {
            if (!_strips.TryGetValue(name, out Sprite[] sprites) || sprites[0] == null)
            {
                Texture2D texture = Resources.Load<Texture2D>($"FieldGuide/{name}");
                sprites = new Sprite[count];
                int height = texture.height / count;
                for (int i = 0; i < count; i++)
                {
                    var rect = new Rect(0, texture.height - (i + 1) * height, texture.width, height);
                    sprites[i] = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
                    sprites[i].name = $"{name} {i + 1}";
                }
                _strips[name] = sprites;
            }
            return sprites[index];
        }

        internal bool TryGetEnemy(string animalId, out EnemyData enemy, out FieldGuideEntries.Foe entry)
        {
            int index = System.Array.FindIndex(Animals, card => card != null && card.Animal != null &&
                card.Animal.AnimalId == animalId);
            if (index >= 0 && index < Enemies.Length && index < FieldGuideEntries.Foes.Length &&
                Enemies[index] != null)
            {
                enemy = Enemies[index];
                entry = FieldGuideEntries.Foes[index];
                return true;
            }

            enemy = null;
            entry = default;
            return false;
        }

        internal AnimalCardData Card(string id) => System.Array.Find(Animals, animal => animal.Animal.AnimalId == id);

        internal Sprite RunPortrait(AnimalCardData card)
        {
            int index = System.Array.IndexOf(Animals, card);
            return card != null && index >= 0
                ? Illustration("RunPortraits", index, Animals.Length)
                : null;
        }

        internal AnimalCardData Card(EnemyData enemy)
        {
            int index = System.Array.IndexOf(Enemies, enemy);
            return index >= 0 ? Animals[index] : null;
        }
    }
}
