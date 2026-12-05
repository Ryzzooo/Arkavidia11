using UnityEngine;
using YokaiBlast.Core;
using YokaiBlast.Animation;

namespace YokaiBlast.Combat
{
    public readonly struct EnemyStats
    {
        public readonly string enemyId;
        public readonly string displayName;
        public readonly bool isBoss;
        public readonly AttackType attackType;
        public readonly string attackTag;
        public readonly float maxHp;
        public readonly float attackDamage;
        public readonly float moveSpeed;
        public readonly float attackRange;
        public readonly float attackCooldown;
        public readonly int goldReward;
        public readonly int expReward;
        public readonly SpriteAnimationSetSO animationSet;
        public readonly GameObject unitPrefab;
        public readonly float minSpawnScale;
        public readonly float maxSpawnScale;

        public EnemyStats(
            string enemyId,
            string displayName,
            bool isBoss,
            AttackType attackType,
            string attackTag,
            float maxHp,
            float attackDamage,
            float moveSpeed,
            float attackRange,
            float attackCooldown,
            int goldReward,
            int expReward,
            SpriteAnimationSetSO animationSet = null,
            GameObject unitPrefab = null,
            float minSpawnScale = 1f,
            float maxSpawnScale = 1f)
        {
            this.enemyId = string.IsNullOrWhiteSpace(enemyId) ? "UnknownEnemy" : enemyId;
            this.displayName = string.IsNullOrWhiteSpace(displayName) ? this.enemyId : displayName;
            this.isBoss = isBoss;
            this.attackType = attackType;
            this.attackTag = string.IsNullOrWhiteSpace(attackTag) ? "Basic" : attackTag;
            this.maxHp = Mathf.Max(1f, maxHp);
            this.attackDamage = Mathf.Max(0f, attackDamage);
            this.moveSpeed = Mathf.Max(0f, moveSpeed);
            this.attackRange = Mathf.Max(0.2f, attackRange);
            this.attackCooldown = Mathf.Max(0.2f, attackCooldown);
            this.goldReward = Mathf.Max(0, goldReward);
            this.expReward = Mathf.Max(0, expReward);
            this.animationSet = animationSet;
            this.unitPrefab = unitPrefab;
            float clampedMin = Mathf.Max(0.1f, minSpawnScale);
            float clampedMax = Mathf.Max(0.1f, maxSpawnScale);
            this.minSpawnScale = Mathf.Min(clampedMin, clampedMax);
            this.maxSpawnScale = Mathf.Max(clampedMin, clampedMax);
        }

        public EnemyStats WithScale(float hpMultiplier, float damageMultiplier, float rewardMultiplier)
        {
            float hpScale = Mathf.Max(0.1f, hpMultiplier);
            float dmgScale = Mathf.Max(0.1f, damageMultiplier);
            float rewScale = Mathf.Max(0.1f, rewardMultiplier);
            return new EnemyStats(
                enemyId,
                displayName,
                isBoss,
                attackType,
                attackTag,
                Mathf.Round(maxHp * hpScale),
                Mathf.Round(attackDamage * dmgScale),
                moveSpeed,
                attackRange,
                attackCooldown,
                Mathf.RoundToInt(goldReward * rewScale),
                Mathf.RoundToInt(expReward * rewScale),
                animationSet,
                unitPrefab,
                minSpawnScale,
                maxSpawnScale);
        }
    }

    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "YokaiBlast/Combat/Enemy Config")]
    public sealed class EnemyConfigSO : ScriptableObject
    {
        [SerializeField] private string enemyId = "Kodama";
        [SerializeField] private string displayName = "Kodama";
        [SerializeField] private bool isBoss;
        [SerializeField] private AttackType attackType = AttackType.Melee;
        [SerializeField] private string attackTag = "Headbutt";
        [SerializeField, Min(1f)] private float maxHp = 35f;
        [SerializeField, Min(0f)] private float attackDamage = 8f;
        [SerializeField, Min(0f)] private float moveSpeed = 1.4f;
        [SerializeField, Min(0.2f)] private float attackRange = 1.2f;
        [SerializeField, Min(0.2f)] private float attackCooldown = 1.6f;
        [SerializeField, Min(0)] private int goldReward = 10;
        [SerializeField, Min(0)] private int expReward = 8;
        [SerializeField] private SpriteAnimationSetSO animationSet;
        [SerializeField] private GameObject unitPrefab;
        [SerializeField, Min(0.1f)] private float minSpawnScale = 1f;
        [SerializeField, Min(0.1f)] private float maxSpawnScale = 1f;

        public EnemyStats ToStats()
        {
            return new EnemyStats(
                enemyId,
                displayName,
                isBoss,
                attackType,
                attackTag,
                maxHp,
                attackDamage,
                moveSpeed,
                attackRange,
                attackCooldown,
                goldReward,
                expReward,
                animationSet,
                unitPrefab,
                minSpawnScale,
                maxSpawnScale);
        }
    }
}
