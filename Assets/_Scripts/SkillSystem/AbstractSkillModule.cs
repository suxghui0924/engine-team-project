using System;
using System.Collections.Generic;
using System.Linq;
using DevLib.ModuleSystem;
using UnityEngine;

namespace SkillSystem
{
    public abstract class AbstractSkillModule : MonoModule, ISkillModule
    {
        public event Action<int> OnSkillEnd;

        protected Dictionary<int, ISkill> _skillDict;
        
        public ISkill CurrentSkill { get; private set; }

        public override void Initialize(ModuleOwner owner)
        {
            base.Initialize(owner);
            _skillDict = GetComponentsInChildren<ISkill>()
                .ToDictionary(s => s.SkillData.skillIdHash);
            
            foreach(ISkill skill in _skillDict.Values)
                skill.InitializeSkill(this);
        }


        public bool CanUseSkill(int skillId, GameObject target = null)
        {
            if (_skillDict.TryGetValue(skillId, out ISkill skill))
            {
                return skill.CanUseSkill(target);
            }

            return false;
        }

       
        public void UseSkill(int skillId, GameObject target = null)
        {
            if (_skillDict.TryGetValue(skillId, out ISkill skill))
            {
                if (CurrentSkill is { IsUsing: true })  //현재 스킬이 null이 아니고 사용중이라면
                {
                    ISkill oldSkill = CurrentSkill;
                    CurrentSkill = null;
                    oldSkill.OnSkillEnd -= HandleSkillEnd; //구독해제
                    oldSkill.StopSkill();
                }
                
                CurrentSkill = skill;
                CurrentSkill.OnSkillEnd += HandleSkillEnd;
                CurrentSkill.UseSkill(target);
            }
        }
        
        private void HandleSkillEnd(ISkill endSkill)
        {
            endSkill.OnSkillEnd -= HandleSkillEnd; //종료되면 구독 해제
            int skillId = endSkill.SkillData.skillIdHash;
            if(endSkill == CurrentSkill)
                CurrentSkill = null;
            OnSkillEnd?.Invoke(skillId);
        }
        
        //여기에 노멀라이즈 쿨을 가져오는 로직이 필요해 -> UI그릴 때 필요하다.
        
        public abstract float GetBaseDamage(SkillDataSO skillData);
        public ISkill skill { get; }
    }
}