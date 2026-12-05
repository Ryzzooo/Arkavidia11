using UnityEngine;
using YokaiBlast.Core;

namespace YokaiBlast.Audio
{
    public enum SfxId
    {
        ButtonClick,
        BlockPick,
        BlockPlace,
        LineClear,
        MysterySkill,
        SoulReversal,
        RerollGacha,
        HitImpact,
        Heal,
        StageClear,
        GameOver,
        FireClaw,
        GooeyBoom,
        KodamaHeadbutt,
        TenguWindSlash,
        AmabieWaterSplash,
        UmibozuTentacleSlam
    }

    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "YokaiBlast/Config/Audio Library")]
    public sealed class AudioLibrarySO : ScriptableObject
    {
        [Header("BGM")]
        [SerializeField] private AudioClip menuBgm;
        [SerializeField] private AudioClip forestBgm;
        [SerializeField] private AudioClip seaBgm;

        [Header("SFX")]
        [SerializeField] private AudioClip buttonClick;
        [SerializeField] private AudioClip blockPick;
        [SerializeField] private AudioClip blockPlace;
        [SerializeField] private AudioClip lineClear;
        [SerializeField] private AudioClip mysterySkill;
        [SerializeField] private AudioClip soulReversal;
        [SerializeField] private AudioClip rerollGacha;
        [SerializeField] private AudioClip hitImpact;
        [SerializeField] private AudioClip heal;
        [SerializeField] private AudioClip stageClear;
        [SerializeField] private AudioClip gameOver;

        [Header("Combat & Enemy SFX")]
        [SerializeField] private AudioClip fireClaw;
        [SerializeField] private AudioClip gooeyBoom;
        [SerializeField] private AudioClip kodamaHeadbutt;
        [SerializeField] private AudioClip tenguWindSlash;
        [SerializeField] private AudioClip amabieWaterSplash;
        [SerializeField] private AudioClip umibozuTentacleSlam;

        public AudioClip MenuBgm => menuBgm;

        public AudioClip GetStageBgm(StageId stageId)
        {
            return stageId >= StageId.Chapter4 ? seaBgm : forestBgm;
        }

        public AudioClip GetSfx(SfxId sfxId)
        {
            switch (sfxId)
            {
                case SfxId.ButtonClick: return buttonClick;
                case SfxId.BlockPick: return blockPick;
                case SfxId.BlockPlace: return blockPlace;
                case SfxId.LineClear: return lineClear;
                case SfxId.MysterySkill: return mysterySkill;
                case SfxId.SoulReversal: return soulReversal;
                case SfxId.RerollGacha: return rerollGacha;
                case SfxId.HitImpact: return hitImpact;
                case SfxId.Heal: return heal;
                case SfxId.StageClear: return stageClear;
                case SfxId.GameOver: return gameOver;
                case SfxId.FireClaw: return fireClaw;
                case SfxId.GooeyBoom: return gooeyBoom;
                case SfxId.KodamaHeadbutt: return kodamaHeadbutt;
                case SfxId.TenguWindSlash: return tenguWindSlash;
                case SfxId.AmabieWaterSplash: return amabieWaterSplash;
                case SfxId.UmibozuTentacleSlam: return umibozuTentacleSlam;
                default: return null;
            }
        }

        public static SfxId GetSkillSfx(SkillType skillType)
        {
            switch (skillType)
            {
                case SkillType.FireClaw: return SfxId.FireClaw;
                case SkillType.GooeyBoom: return SfxId.GooeyBoom;
                case SkillType.Heal: return SfxId.Heal;
                default: return SfxId.MysterySkill;
            }
        }

        public static SfxId GetEnemyAttackSfx(string attackTag)
        {
            switch (attackTag)
            {
                case "Headbutt": return SfxId.KodamaHeadbutt;
                case "WindSlash": return SfxId.TenguWindSlash;
                case "WaterSplash": return SfxId.AmabieWaterSplash;
                case "TentacleSlam": return SfxId.UmibozuTentacleSlam;
                default: return SfxId.HitImpact;
            }
        }
    }
}
