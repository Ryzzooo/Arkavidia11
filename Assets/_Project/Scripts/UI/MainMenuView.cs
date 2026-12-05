using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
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
        [SerializeField] private TMP_Text goldSummaryLabel;
        [SerializeField] private Image expFillImage;
        [SerializeField] private TMP_Text expSummaryLabel; // Opsional: tampilkan angka EXP / Lv
        [SerializeField] private TMP_Text tanukiSummaryLabel;

        [Header("Tab Panels")]
        [SerializeField] private GameObject homePanel;
        [SerializeField] private GameObject mapPanel;
        [SerializeField] private GameObject upgradePanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Bottom Tab Buttons")]
        [SerializeField] private Button homeTabButton;
        [SerializeField] private Button mapTabButton;
        [SerializeField] private Button upgradeTabButton;
        [SerializeField] private Button settingsTabButton;

        [Header("Home & Continuous Chapter Map")]
        [SerializeField] private Button quickPlayButton;
        [SerializeField] private TMP_Text quickPlayLabel;
        [SerializeField] private Button[] chapterButtons;
        [SerializeField] private TMP_Text[] chapterLabels;

        [Header("Endless Mode Map Buttons")]
        [SerializeField] private Button endlessForestButton;
        [SerializeField] private TMP_Text endlessForestLabel;
        [SerializeField] private Button endlessSeaButton;
        [SerializeField] private TMP_Text endlessSeaLabel;

        [Header("Upgrade Actions")]
        [SerializeField] private TMP_Text statPointsHeadingLabel;
        [SerializeField] private Button upgradeHpButton;
        [SerializeField] private TMP_Text upgradeHpLabel;
        [SerializeField] private Button upgradeAtkButton;
        [SerializeField] private TMP_Text upgradeAtkLabel;
        [SerializeField] private Button upgradeFireClawButton;
        [SerializeField] private TMP_Text upgradeFireClawLabel;
        [SerializeField] private Button upgradeGooeyBoomButton;
        [SerializeField] private TMP_Text upgradeGooeyBoomLabel;
        [SerializeField] private Button upgradeHealButton;
        [SerializeField] private TMP_Text upgradeHealLabel;
        [SerializeField] private Button upgradeUltiButton;
        [SerializeField] private TMP_Text upgradeUltiLabel;

        [Header("Settings Controls")]
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private Slider bgmSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle muteToggle;
        [SerializeField] private Button exitButton;

        private ProgressionService progression;
        private int selectedResolutionIndex;

        public event Action<StageId> OnPlayStageRequested;
        public event Action<float> OnBgmVolumeChanged;
        public event Action<float> OnSfxVolumeChanged;
        public event Action<bool> OnMuteChanged;
        public event Action OnButtonClicked;
        public event Action OnExitRequested;

        private static readonly Color SelectedTabColor = new Color(0.08f, 0.09f, 0.12f, 0.9f);
        private static readonly Color UnselectedTabColor = new Color(0f, 0f, 0f, 0f);

        public void ConfigureChapterMap(Button[] buttons, TMP_Text[] labels)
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
                int stageCount = StageIdExtensions.CampaignStageCount;
                for (int i = 0; i < chapterButtons.Length && i < stageCount; i++)
                {
                    StageId capturedStage = (StageId)i;
                    WireButton(chapterButtons[i], () => OnPlayStageRequested?.Invoke(capturedStage));
                }
            }

            WireButton(endlessForestButton, () => OnPlayStageRequested?.Invoke(StageId.EndlessForest));
            WireButton(endlessSeaButton, () => OnPlayStageRequested?.Invoke(StageId.EndlessSea));

            WireButton(upgradeHpButton, () => progression?.TryUpgradeStat(StatUpgradeType.Hp));
            WireButton(upgradeAtkButton, () => progression?.TryUpgradeStat(StatUpgradeType.Attack));
            WireButton(upgradeFireClawButton, () => progression?.TryUpgradeSkill(SkillUpgradeType.FireClaw));
            WireButton(upgradeGooeyBoomButton, () => progression?.TryUpgradeSkill(SkillUpgradeType.GooeyBoom));
            WireButton(upgradeHealButton, () => progression?.TryUpgradeSkill(SkillUpgradeType.Heal));
            WireButton(upgradeUltiButton, () => progression?.TryUpgradeSkill(SkillUpgradeType.SoulReversal));

            SetupSettingsControls(currentBgmVolume, currentSfxVolume, isMuted);
            WireButton(exitButton, () => OnExitRequested?.Invoke());

            if (exitButton != null)
                exitButton.gameObject.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);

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

            if (goldSummaryLabel != null)
            {
                goldSummaryLabel.text = $"{progression.Gold}";
            }

            float targetExpFill = GetExpFillAmount();
            if (expFillImage != null)
            {
                expFillImage.fillAmount = targetExpFill;
            }

            if (expSummaryLabel != null)
            {
                expSummaryLabel.text = $"{progression.Exp}/{progression.ExpToNextLevel}";
            }

            if (tanukiSummaryLabel != null)
            {
                tanukiSummaryLabel.text =
                    $"TANUKI LV.{progression.PlayerLevel}\n" +
                    $"HP: {Mathf.CeilToInt(progression.CurrentMaxHp)}\n" +
                    $"ATK: {Mathf.CeilToInt(progression.CurrentAttackPower)}\n" +
                    $"POINTS: {progression.StatPoints}";
            }

            if (statPointsHeadingLabel != null)
            {
                statPointsHeadingLabel.text = $"TANUKI STATS (Points: {progression.StatPoints})";
            }

            StageId currentFrontier = progression.GetQuickPlayStage();
            if (quickPlayLabel != null)
            {
                quickPlayLabel.text = $"Quick Play \n" + $"(Chap {(int)currentFrontier + 1})";
            }

            RefreshChapterMap(currentFrontier);

            UpdateStatButton(upgradeHpButton, upgradeHpLabel, "HP", StatUpgradeType.Hp);
            UpdateStatButton(upgradeAtkButton, upgradeAtkLabel, "ATK", StatUpgradeType.Attack);
            UpdateSkillButton(upgradeFireClawButton, upgradeFireClawLabel, "Fire Claw", SkillUpgradeType.FireClaw);
            UpdateSkillButton(upgradeGooeyBoomButton, upgradeGooeyBoomLabel, "Gooey Boom", SkillUpgradeType.GooeyBoom);
            UpdateSkillButton(upgradeHealButton, upgradeHealLabel, "Heal", SkillUpgradeType.Heal);
            UpdateSkillButton(upgradeUltiButton, upgradeUltiLabel, "Soul Reversal", SkillUpgradeType.SoulReversal);
        }

        private float GetExpFillAmount()
        {
            if (progression == null) return 0f;
            if (progression.IsMaxPlayerLevel) return 1f;
            if (progression.ExpToNextLevel <= 0f) return 0f;

            return Mathf.Clamp01(progression.Exp / progression.ExpToNextLevel);
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void RefreshChapterMap(StageId currentFrontier)
        {
            if (chapterButtons != null)
            {
                int stageCount = StageIdExtensions.CampaignStageCount;
                for (int i = 0; i < chapterButtons.Length && i < stageCount; i++)
                {
                    StageId stageId = (StageId)i;
                    bool unlocked = progression.IsStageUnlocked(stageId);

                    if (chapterButtons[i] != null)
                    {
                        chapterButtons[i].interactable = unlocked;
                    }

                    if (chapterLabels != null && i < chapterLabels.Length && chapterLabels[i] != null)
                    {
                        chapterLabels[i].text = unlocked ? $"{i + 1}" : "?";
                    }
                }
            }

            RefreshEndlessButton(endlessForestButton, endlessForestLabel, StageId.EndlessForest, "Clear Ch.3");
            RefreshEndlessButton(endlessSeaButton, endlessSeaLabel, StageId.EndlessSea, "Clear Ch.6");
        }

        private void RefreshEndlessButton(Button button, TMP_Text label, StageId stageId, string lockHint)
        {
            bool unlocked = progression.IsStageUnlocked(stageId);
            if (button != null) button.interactable = unlocked;

            if (label != null)
            {
                if (!unlocked)
                {
                    label.text = lockHint;
                }
                else
                {
                    int best = progression.GetEndlessBestWave(stageId);
                    label.text = best > 0 ? $"ENDLESS\nBest W.{best}" : "ENDLESS";
                }
            }
        }

        private static void SetTabHighlight(Button tabButton, bool isSelected)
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

        private void UpdateStatButton(Button button, TMP_Text label, string title, StatUpgradeType statType)
        {
            int level = progression.GetStatLevel(statType);
            int cost = progression.GetStatUpgradeCost(statType);
            if (button != null) button.interactable = progression.CanUpgradeStat(statType);
            if (label != null) label.text = $"{title} Lv.{level} -> {level + 1} ({cost} Pt)";
        }

        private void UpdateSkillButton(Button button, TMP_Text label, string title, SkillUpgradeType skillType)
        {
            int level = progression.GetSkillLevel(skillType);
            int cost = progression.GetSkillUpgradeCost(skillType);
            if (button != null) button.interactable = progression.CanUpgradeSkill(skillType);
            if (label != null) label.text = $"{title} Lv.{level} -> {level + 1} ({cost} Gold)";
        }

        private void WireButton(Button button, Action callback)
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