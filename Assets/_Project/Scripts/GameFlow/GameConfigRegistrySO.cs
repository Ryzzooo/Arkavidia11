using UnityEngine;
using YokaiBlast.Audio;
using YokaiBlast.Combat;
using YokaiBlast.Core;
using YokaiBlast.GridPuzzle;
using YokaiBlast.Progression;

namespace YokaiBlast.GameFlow
{
    [CreateAssetMenu(fileName = "GameConfigRegistry", menuName = "YokaiBlast/Config/Game Config Registry")]
    public sealed class GameConfigRegistrySO : ScriptableObject
    {
        [SerializeField] private GridConfigSO gridConfig;
        [SerializeField] private JuiceConfigSO juiceConfig;
        [SerializeField] private SkillConfigSO skillConfig;
        [SerializeField] private ProgressionConfigSO progressionConfig;
        [SerializeField] private AudioLibrarySO audioLibrary;
        [SerializeField] private StageConfigSO[] stages;

        public GridConfigSO GridConfig => gridConfig;
        public JuiceConfigSO JuiceConfig => juiceConfig;
        public SkillConfigSO SkillConfig => skillConfig;
        public ProgressionConfigSO ProgressionConfig => progressionConfig;
        public AudioLibrarySO AudioLibrary => audioLibrary;

        public StageConfigSO GetStageConfig(StageId stageId)
        {
            if (stages == null) return null;

            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i] != null && stages[i].StageId == stageId)
                {
                    return stages[i];
                }
            }

            return stages.Length > 0 ? stages[0] : null;
        }
    }
}
