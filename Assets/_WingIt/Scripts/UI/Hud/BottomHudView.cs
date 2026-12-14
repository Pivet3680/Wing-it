using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BottomHudView : MonoBehaviour
{
    [Header("게임 상태")]
    [SerializeField] private PlayerAttack2D _attack;
    [SerializeField] private PetTransform2D _inky;

    [Header("잉키 패널")]
    [SerializeField] private TMP_Text _inkyMode;
    [SerializeField] private TMP_Text _cooldownLabel;
    [SerializeField] private Image _cooldownRing;

    [Header("탄약 패널")]
    [SerializeField] private TMP_Text _ammoLabel;
    [SerializeField] private TMP_Text _reloadLabel;
    [SerializeField] private RectTransform _reloadFill;

    private void LateUpdate()
    {
        if (_inky != null)
            ShowInky();

        if (_attack != null)
            ShowAmmo();
    }

    private void ShowInky()
    {
        if (!_inky.BlockModeEnabled)
        {
            _inkyMode.text = "Assist Mode";
            _cooldownLabel.text = "FOLLOW";
            _cooldownRing.fillAmount = 0f;
            return;
        }

        bool isBlock = _inky.IsBlock;
        float remaining = _inky.RemainingCooldown;
        _inkyMode.text = isBlock ? "Block Mode" : "Assist Mode";
        _cooldownRing.fillAmount = isBlock ? 0f : _inky.CooldownProgress;

        if (remaining > 0f)
        {
            // 소수점 한 자리에서 올림해 대기 중에 0.0s가 나오지 않게 한다.
            float seconds = Mathf.Ceil(remaining * 10f) / 10f;
            _cooldownLabel.SetText("{0:1}s", seconds);
        }
        else
        {
            _cooldownLabel.text = isBlock ? "BLOCK" : "READY";
        }
    }

    private void ShowAmmo()
    {
        _ammoLabel.SetText("{0} <size=70%>/ {1}</size>", (float)_attack.CurrentAmmo, (float)_attack.MaxAmmo);
        _reloadLabel.text = _attack.IsReloading ? "Reloading" : "Reload";
        float progress = _attack.IsReloading ? _attack.ReloadProgress : 0f;
        _reloadFill.localScale = new Vector3(progress, 1f, 1f);
    }
}
