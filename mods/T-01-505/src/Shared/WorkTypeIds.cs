namespace AbnormalityTemplate
{
    /// <summary>
    /// Work IDs from the attached Assembly-CSharp build. Keep these values in one place.
    /// </summary>
    public static class WorkTypeIds
    {
        public const long Instinct = SkillTypeInfo.Nutrition;
        public const long Insight = SkillTypeInfo.Cleanliness;
        public const long Attachment = SkillTypeInfo.Consensus;
        public const long Repression = SkillTypeInfo.Amusements;
        public const long Special = SkillTypeInfo.Violence;

        public static long From(UseSkill useSkill)
        {
            if (useSkill == null || useSkill.skillTypeInfo == null)
            {
                return -1L;
            }
            return useSkill.skillTypeInfo.id;
        }
    }
}
