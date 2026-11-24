using SkillSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;

namespace WorkFolder.LSO._Scripts.Enemy.Modules
{
    public sealed class EnemySkillModule : AbstractSkillModule, IEnemySkillModule
    {
        public override float GetBaseDamage(SkillDataSO skillData) => skillData.baseSkillDamage;

        public bool TryFindUsableSkill(GameObject target, out ISkill usable)
        {
            foreach (ISkill candidate in _skillDict.Values)
            {
                if (!candidate.CanUseSkill(target))
                    continue;
    
                usable = candidate;
                return true;
            }

            usable = null;
            return false;
        }
    }
}
