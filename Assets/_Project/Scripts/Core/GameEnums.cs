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
        Forest,
        Sea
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
