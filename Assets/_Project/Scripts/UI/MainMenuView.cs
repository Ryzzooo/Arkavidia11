using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YokaiBlast.Core;
using YokaiBlast.Progression;

namespace YokaiBlast.UI
{
    public enum MenuTab
    {
        Home,
        Map,
        Upgrade,
        Settings
    }

    public sealed class MainMenuView : MonoBehaviour
    {
        private static readonly Vector2Int[] ResolutionPresets =
        {
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080)
        };

        [Header("Header Summary")]
        [SerializeField] private TMP_Text currencySummaryLabel;
        [SerializeField] private TMP_Text tanukiSummaryLabel;

        [Header("Tab Panels")]
        [SerializeField] private GameObject homePanel;
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private GameObject upgradePanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Bottom Tab Buttons")]
        [SerializeField] private UnityEngine.UI.Button homeTabButton;
        [SerializeField] private UnityEngine.UI.Button mapTabButton;
        [SerializeField] private UnityEngine.UI.Button upgradeTabButton;
        [SerializeField] private UnityEngine.UI.Button settingsTabButton;

        [Header("Home & Map Actions")]
        [SerializeField] private UnityEngine.UI.Button quickPlayButton;
        [SerializeField] private TMP_Text quickPlayLabel;
        [SerializeField] private UnityEngine.UI.Button forestStageButton;
        [SerializeField] private UnityEngine.UI.Button seaStageButton;
        [SerializeField] private TMP_Text seaStageLabel;

        [Header("Upgrade Actions")]
        [SerializeField] private TMP_Text statPointsHeadingLabel;
        [SerializeField] private UnityEngine.UI.Button upgradeHpButton;
        [SerializeField] private TMP_Text upgradeHpLabel;
        [SerializeField] private UnityEngine.UI.Button upgradeAtkButton;
        [SerializeField] private TMP_Text upgradeAtkLabel;
        [SerializeField] private UnityEngine.UI.Button upgradeFireClawButton;
        [SerializeField] private TMP_Text upgradeFireClawLabel;
        [SerializeField] private UnityEngine.UI.Button upgradeGooeyBoomButton;
        [SerializeField] private TMP_Text upgradeGooeyBoomLabel;
        [SerializeField] private UnityEngine.UI.Button upgradeHealButton;
        [SerializeField] private TMP_Text upgradeHealLabel;
        [SerializeField] private UnityEngine.UI.Button upgradeUltiButton;
        [SerializeField] private TMP_Text upgradeUltiLabel;

        [Header("Settings Controls")]
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private UnityEngine.UI.Toggle fullscreenToggle;
        [SerializeField] private UnityEngine.UI.Slider bgmSlider;
        [SerializeField] private UnityEngine.UI.Slider sfxSlider;
        [SerializeField] private UnityEngine.UI.Toggle muteToggle;

        private ProgressionService progression;
        private int selectedResolutionIndex;

        public event Action<StageId> OnPlayStageRequested;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;
        public event Action<bool> OnMuteChanged;
        public event Action OnButtonClicked;

        public void ConfigureReferences(
            TMP_Text currencyText,
            TMP_Text tanukiText,
            GameObject home,
            GameObject map,
            GameObject upgrade,
            GameObject settings,
            UnityEngine.UI.Button homeTab,
            UnityEngine.UI.Button mapTab,
            UnityEngine.UI.Button upgradeTab,
            UnityEngine.UI.Button settingsTab,
            UnityEngine.UI.Button quickPlayBtn,
            TMP_Text quickPlayTxt,
            UnityEngine.UI.Button forestBtn,
            UnityEngine.UI.Button seaBtn,
            TMP_Text seaTxt,
            UnityEngine.UI.Button hpBtn,
            TMP_Text hpTxt,
            UnityEngine.UI.Button atkBtn,
            TMP_Text atkTxt,
            UnityEngine.UI.Button fireBtn,
            TMP_Text fireTxt,
            UnityEngine.UI.Button gooeyBtn,
            TMP_Text gooeyTxt,
            UnityEngine.UI.Button healBtn,
            TMP_Text healTxt,
            UnityEngine.UI.Button ultiBtn,
            TMP_Text ultiTxt,
            TMP_Dropdown resDropdown,
            UnityEngine.UI.Toggle fullscreenTgl,
            UnityEngine.UI.Slider bgmSld,
            UnityEngine.UI.Slider sfxSld,
            UnityEngine.UI.Toggle muteTgl)
        {
            currencySummaryLabel = currencyText;
            tanukiSummaryLabel = tanukiText;
            homePanel = home;
            mapPanel = map;
            upgradePanel = upgrade;
            settingsPanel = settings;
            homeTabButton = homeTab;
            mapTabButton = mapTab;
            upgradeTabButton = upgradeTab;
            settingsTabButton = settingsTab;
            quickPlayButton = quickPlayBtn;
            quickPlayLabel = quickPlayTxt;
            forestStageButton = forestBtn;
            seaStageButton = seaBtn;
            seaStageLabel = seaTxt;
            upgradeHpButton = hpBtn;
            upgradeHpLabel = hpTxt;
            upgradeAtkButton = atkBtn;
            upgradeAtkLabel = atkTxt;
            upgradeFireClawButton = fireBtn;
            upgradeFireClawLabel = fireTxt;
            upgradeGooeyBoomButton = gooeyBtn;
            upgradeGooeyBoomLabel = gooeyTxt;
            upgradeHealButton = healBtn;
            upgradeHealLabel = healTxt;
            upgradeUltiButton = ultiBtn;
            upgradeUltiLabel = ultiTxt;
            resolutionDropdown = resDropdown;
            fullscreenToggle = fullscreenTgl;
            bgmSlider = bgmSld;
            sfxSlider = sfxSld;
            muteToggle = muteTgl;
        }

        public void Bind(ProgressionService progressionService, float currentBgmVolume, float currentSfxVolume, bool isMuted)
        {
            Unbind();
            progression = progressionService;

            WireButton(homeTabButton, () => SelectTab(MenuTab.Home));
            WireButton(mapTabButton, () => SelectTab(MenuTab.Map));
            WireButton(upgradeTabButton, () => SelectTab(MenuTab.Upgrade));
            WireButton(settingsTabButton, () => SelectTab(MenuTab.Settings));

            WireButton(quickPlayButton, () =>
            {
                if (progression != null) OnPlayStageRequested?.Invoke(progression.GetQuickPlayStage());
            });
            WireButton(forestStageButton, () => OnPlayStageRequested?.Invoke(StageId.Forest));
            WireButton(seaStageButton, () => OnPlayStageRequested?.Invoke(StageId.Sea));

            WireButton(upgradeHpButton, () => progression?.TryUpgradeStat(StatUpgradeType.Hp));
            WireButton(upgradeAtkButton, () => progression?.TryUpgradeStat(StatUpgradeType.Attack));
            WireButton(upgradeFireClawButton, () => progression?.TryUpgradeSkill(SkillUpgradeType.FireClaw));
            WireButton(upgradeGooeyBoomButton, () => progression?.TryUpgradeSkill(SkillUpgradeType.GooeyBoom));
            WireButton(upgradeHealButton, () => progression?.TryUpgradeSkill(SkillUpgradeType.Heal));
            WireButton(upgradeUltiButton, () => progression?.TryUpgradeSkill(SkillUpgradeType.SoulReversal));

            SetupSettingsControls(currentBgmVolume, currentSfxVolume, isMuted);

            if (progression != null)
            {
                progression.OnProgressUpdated += RefreshDisplay;
            }

            SelectTab(MenuTab.Home);
            RefreshDisplay();
        }

        public void Unbind()
        {
            if (progression != null)
            {
                progression.OnProgressUpdated -= RefreshDisplay;
                progression = null;
            }
        }

        public void SelectTab(MenuTab tab)
        {
            if (homePanel != null) homePanel.SetActive(tab == MenuTab.Home);
            if (mapPanel != null) mapPanel.SetActive(tab == MenuTab.Map);
            if (upgradePanel != null) upgradePanel.SetActive(tab == MenuTab.Upgrade);
            if (settingsPanel != null) settingsPanel.SetActive(tab == MenuTab.Settings);

            SetTabHighlight(homeTabButton, tab == MenuTab.Home);
            SetTabHighlight(mapTabButton, tab == MenuTab.Map);
            SetTabHighlight(upgradeTabButton, tab == MenuTab.Upgrade);
            SetTabHighlight(settingsTabButton, tab == MenuTab.Settings);
        }

        private static void SetTabHighlight(UnityEngine.UI.Button tabButton, bool isActive)
        {
            if (tabButton == null || tabButton.targetGraphic == null) return;
            tabButton.targetGraphic.color = isActive
                ? new Color(0.85f, 0.29f, 0.24f, 1f)
                : new Color(0.15f, 0.18f, 0.27f, 0.98f);
        }

        public void RefreshDisplay()
        {
            if (progression == null) return;

            if (currencySummaryLabel != null)
            {
                string expProgress = progression.IsMaxPlayerLevel
                    ? "MAX"
                    : $"{progression.Exp}/{progression.ExpToNextLevel} EXP";
                currencySummaryLabel.text = $"Gold: {progression.Gold}   |   Lv.{progression.PlayerLevel} ({expProgress})";
            }

            if (tanukiSummaryLabel != null)
            {
                tanukiSummaryLabel.text = $"Tanuki Lv.{progression.PlayerLevel}  —  HP: {Mathf.CeilToInt(progression.CurrentMaxHp)}   ATK: {Mathf.CeilToInt(progression.CurrentAttackPower)}   |   Points: {progression.StatPoints}";
            }

            if (statPointsHeadingLabel != null)
            {
                statPointsHeadingLabel.text = $"TANUKI STATS (Points: {progression.StatPoints})";
            }

            if (quickPlayLabel != null)
            {
                quickPlayLabel.text = $"Quick Play ({progression.GetQuickPlayStage()})";
            }

            bool seaUnlocked = progression.IsStageUnlocked(StageId.Sea);
            if (seaStageButton != null) seaStageButton.interactable = seaUnlocked;
            if (seaStageLabel != null) seaStageLabel.text = seaUnlocked ? "Sea (Amabie & Umibozu)" : "Sea (Locked — Clear Forest)";

            UpdateStatButton(upgradeHpButton, upgradeHpLabel, "HP", StatUpgradeType.Hp);
            UpdateStatButton(upgradeAtkButton, upgradeAtkLabel, "ATK", StatUpgradeType.Attack);
            UpdateSkillButton(upgradeFireClawButton, upgradeFireClawLabel, "Fire Claw", SkillUpgradeType.FireClaw);
            UpdateSkillButton(upgradeGooeyBoomButton, upgradeGooeyBoomLabel, "Gooey Boom", SkillUpgradeType.GooeyBoom);
            UpdateSkillButton(upgradeHealButton, upgradeHealLabel, "Heal", SkillUpgradeType.Heal);
            UpdateSkillButton(upgradeUltiButton, upgradeUltiLabel, "Soul Reversal", SkillUpgradeType.SoulReversal);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void SetupSettingsControls(float bgmVolume, float sfxVolume, bool isMuted)
        {
            if (bgmSlider != null)
            {
                bgmSlider.onValueChanged.RemoveAllListeners();
                bgmSlider.SetValueWithoutNotify(bgmVolume);
                bgmSlider.onValueChanged.AddListener(v => OnBgmVolumeChanged?.Invoke(v));
            }

            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.RemoveAllListeners();
                sfxSlider.SetValueWithoutNotify(sfxVolume);
                sfxSlider.onValueChanged.AddListener(v => OnSfxVolumeChanged?.Invoke(v));
            }

            if (muteToggle != null)
            {
                muteToggle.onValueChanged.RemoveAllListeners();
                muteToggle.SetIsOnWithoutNotify(isMuted);
                muteToggle.onValueChanged.AddListener(v => OnMuteChanged?.Invoke(v));
            }

            if (resolutionDropdown != null)
            {
                resolutionDropdown.onValueChanged.RemoveAllListeners();
                List<string> options = new List<string>(ResolutionPresets.Length);
                for (int i = 0; i < ResolutionPresets.Length; i++)
                {
                    options.Add($"{ResolutionPresets[i].x} x {ResolutionPresets[i].y}");
                }

                resolutionDropdown.ClearOptions();
                resolutionDropdown.AddOptions(options);
                resolutionDropdown.SetValueWithoutNotify(selectedResolutionIndex);
                resolutionDropdown.interactable = Application.platform != RuntimePlatform.WebGLPlayer;
                resolutionDropdown.onValueChanged.AddListener(ApplyResolution);
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.onValueChanged.RemoveAllListeners();
                fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
                fullscreenToggle.onValueChanged.AddListener(_ => ApplyResolution(selectedResolutionIndex));
            }
        }

        private void ApplyResolution(int index)
        {
            selectedResolutionIndex = Mathf.Clamp(index, 0, ResolutionPresets.Length - 1);
            if (Application.platform == RuntimePlatform.WebGLPlayer) return;

            Vector2Int res = ResolutionPresets[selectedResolutionIndex];
            bool fullscreen = fullscreenToggle != null ? fullscreenToggle.isOn : Screen.fullScreen;
            Screen.SetResolution(res.x, res.y, fullscreen);
        }

        private void UpdateStatButton(UnityEngine.UI.Button button, TMP_Text label, string title, StatUpgradeType statType)
        {
            int level = progression.GetStatLevel(statType);
            int cost = progression.GetStatUpgradeCost(statType);
            if (button != null) button.interactable = progression.CanUpgradeStat(statType);
            if (label != null) label.text = $"{title} Lv.{level} -> {level + 1} ({cost} Pt)";
        }

        private void UpdateSkillButton(UnityEngine.UI.Button button, TMP_Text label, string title, SkillUpgradeType skillType)
        {
            int level = progression.GetSkillLevel(skillType);
            int cost = progression.GetSkillUpgradeCost(skillType);
            if (button != null) button.interactable = progression.CanUpgradeSkill(skillType);
            if (label != null) label.text = $"{title} Lv.{level} -> {level + 1} ({cost} Gold)";
        }

        private void WireButton(UnityEngine.UI.Button button, Action callback)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                OnButtonClicked?.Invoke();
                callback?.Invoke();
            });
        }
    }
}
