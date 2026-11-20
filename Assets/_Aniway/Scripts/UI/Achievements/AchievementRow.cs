using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    public sealed class AchievementRow : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] Image _background, _icon, _status;
        [SerializeField] Sprite _normal, _selected, _completed, _lockedBadge, _completedBadge;
        [SerializeField] TMP_Text _title, _condition;

        internal void Bind(AchievementCatalog.Entry entry, System.Action select)
        {
            _title.text = entry.Title;
            _condition.text = entry.Condition;
            _button.onClick.AddListener(() => select());
        }

        internal void SetState(AchievementCatalog.Entry entry, bool selected)
        {
            bool complete = AchievementProgress.IsUnlocked(entry);
            _background.sprite = selected ? _selected : complete ? _completed : _normal;
            _icon.sprite = complete ? entry.ColorIcon : entry.LockedIcon;
            _status.sprite = complete ? _completedBadge : _lockedBadge;
        }

        internal GameObject Selection => _button.gameObject;
    }
}
