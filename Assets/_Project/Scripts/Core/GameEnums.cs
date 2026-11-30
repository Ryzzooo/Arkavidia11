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
        Chapter6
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
