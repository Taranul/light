namespace Expedition33.Combat
{
    /// <summary>
    /// Runtime services provided to character-specific combat mechanics at battle start.
    /// </summary>
    public sealed class CombatMechanicContext
    {
        public CombatActorView PlayerView { get; }
        public CombatHUD HUD { get; }
        public CombatAudioPlayer AudioPlayer { get; }
        public PictoLoadout PlayerLoadout { get; }
        public DebugCheatPanel CheatPanel { get; }

        public CombatMechanicContext(
            CombatActorView playerView,
            CombatHUD hud,
            CombatAudioPlayer audioPlayer,
            PictoLoadout playerLoadout,
            DebugCheatPanel cheatPanel)
        {
            PlayerView = playerView;
            HUD = hud;
            AudioPlayer = audioPlayer;
            PlayerLoadout = playerLoadout;
            CheatPanel = cheatPanel;
        }
    }

    /// <summary>
    /// Contract for optional, character-specific combat mechanics composed onto an actor.
    /// </summary>
    public interface ICharacterMechanic
    {
        void Initialize(CombatMechanicContext context);
        void OnBasicAttackQTE(QTEOutcome outcome);
        void OnDefenseResolved(DefenseOutcome outcome, ref string feedbackSuffix);
        void ModifySkillMultiplier(SkillDefinitionSO skill, ref float extraMultiplier);
        void Cleanup();
    }
}
