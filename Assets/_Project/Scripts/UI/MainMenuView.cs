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

        private static readonly string[] ChapterTitles =
        {
            "CHAP 1\nForest I\n(4 Waves)",
            "CHAP 2\nForest II\n(4 Waves)",
            "CHAP 3 [BOSS]\nTengu Shrine\n(4 Waves + Boss)",
            "CHAP 4\nSea I\n(4 Waves)",
            "CHAP 5\nSea II\n(4 Waves)",
            "CHAP 6 [BOSS]\nUmibozu Depths\n(4 Waves + Boss)"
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

        [Header("Home & Continuous Chapter Map")]
        [SerializeField] private UnityEngine.UI.Button quickPlayButton;
        [SerializeField] private TMP_Text quickPlayLabel;
        [SerializeField] private UnityEngine.UI.Button[] chapterButtons;
        [SerializeField] private TMP_Text[] chapterLabels;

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

        private static readonly Color SelectedTabColor = new Color(0.08f, 0.09f, 0.12f, 0.9f);
        private static readonly Color UnselectedTabColor = new Color(0f, 0f, 0f, 0f);
        public void ConfigureChapterMap(UnityEngine.UI.Button[] buttons, TMP_Text[] labels)
        {
            chapterButtons = buttons;
            chapterLabels = labels;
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

            if (chapterButtons != null)
            {
                int stageCount = Enum.GetValues(typeof(StageId)).Length;
                for (int i = 0; i < chapterButtons.Length && i < stageCount; i++)
                {
                    StageId capturedStage = (StageId)i;
                    WireButton(chapterButtons[i], () => OnPlayStageRequested?.Invoke(capturedStage));
                }
            }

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

            StageId currentFrontier = progression.GetQuickPlayStage();
            if (quickPlayLabel != null)
            {
                quickPlayLabel.text = $"Quick Play (Chap {(int)currentFrontier + 1})";
            }

            RefreshChapterMap(currentFrontier);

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

        private void RefreshChapterMap(StageId currentFrontier)
        {
            if (chapterButtons == null) return;

            int stageCount = Enum.GetValues(typeof(StageId)).Length;
            for (int i = 0; i < chapterButtons.Length && i < stageCount; i++)
            {
                StageId stageId = (StageId)i;
                bool unlocked = progression.IsStageUnlocked(stageId);
                bool isCurrent = stageId == currentFrontier;
                bool isBoss = stageId == StageId.Chapter3 || stageId == StageId.Chapter6;
                bool isSea = stageId >= StageId.Chapter4;

                if (chapterButtons[i] != null)
                {
                    chapterButtons[i].interactable = unlocked;
                    if (chapterButtons[i].targetGraphic != null)
                    {
                        if (!unlocked)
                        {
                            chapterButtons[i].targetGraphic.color = new Color(0.18f, 0.20f, 0.28f, 0.9f);
                        }
                        else if (isBoss)
                        {
                            chapterButtons[i].targetGraphic.color = new Color(0.76f, 0.24f, 0.28f, 1f);
                        }
                        else
                        {
                            chapterButtons[i].targetGraphic.color = isSea
                                ? new Color(0.18f, 0.52f, 0.74f, 1f)
                                : new Color(0.20f, 0.64f, 0.38f, 1f);
                        }
                    }
                }

                if (chapterLabels != null && i < chapterLabels.Length && chapterLabels[i] != null)
                {
                    string baseTitle = i < ChapterTitles.Length ? ChapterTitles[i] : $"CHAP {i + 1}";
                    string suffix = !unlocked ? "\n[LOCKED]" : (isCurrent ? "\n[CURRENT]" : "\n[CLEAR]");
                    chapterLabels[i].text = baseTitle + suffix;
                }
            }
        }

        private static void SetTabHighlight(UnityEngine.UI.Button tabButton, bool isSelected)
        {
            if (tabButton == null || tabButton.targetGraphic == null) return;

            tabButton.targetGraphic.color = isSelected ? SelectedTabColor : UnselectedTabColor;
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
