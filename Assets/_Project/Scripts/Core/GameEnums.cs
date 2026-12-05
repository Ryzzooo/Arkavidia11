namespace YokaiBlast.Core
{
    public enum SkillType
    {
        FireClaw,
        GooeyBoom,
        Heal
    }

    public enum StatusEffectType
    {
        Burn,
        Slow
    }

    public enum AttackType
    {
        Melee,
        Ranged
    }

    public enum StageId
    {
        Chapter1,
        Chapter2,
        Chapter3,
        Chapter4,
        Chapter5,
        Chapter6,
        EndlessForest,
        EndlessSea
    }

    public static class StageIdExtensions
    {
        public const int CampaignStageCount = 6;

        public static bool IsEndless(this StageId stageId)
        {
            return stageId == StageId.EndlessForest || stageId == StageId.EndlessSea;
        }

        public static bool IsSeaStage(this StageId stageId)
        {
            return (stageId >= StageId.Chapter4 && stageId <= StageId.Chapter6) || stageId == StageId.EndlessSea;
        }
    }

    public enum GameState
    {
        Loading,
        MainMenu,
        Playing,
        StageClear,
        GameOver
    }
}
