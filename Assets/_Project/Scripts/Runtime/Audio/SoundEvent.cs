namespace BuyucuArena.Audio
{
    public enum SoundEvent : ushort
    {
        // Values 0-7 were the retired element-generic cast/impact events.
        IceShatter = 8, ElectricZap, Steam, Freeze, Shock, FlameStorm,
        PlayerHurt, PlayerDeath, Jump, Land, Dodge, LevelUp, SkillTake, SkillRelease,
        SkillLocked, CountdownBeep, MatchStart, Victory, UiHover, UiClick, UiBack, MenuMusic,
        LevelUpRemote, Melt,
        HealthPotion, EnergyPotion, CrateBreak, NoEnergy,
        DashFire, DashFrost, DashStorm, DashWater, DashEarth, DashSlam
    }
}
