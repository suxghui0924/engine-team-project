using SkillSystem;
using UnityEngine;

namespace WorkFolder.LSO._Scripts.Enemy.Interfaces
{
    public interface IEnemySkillModule : ISkillModule
    {
        ISkill CurrentSkill { get; }

        bool TryFindUsableSkill(GameObject target, out ISkill usable);
    }
}
