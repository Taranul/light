using UnityEngine;

namespace Expedition33.Combat
{
    public delegate void ApplyEnemyDamageDelegate(
        float baseDamageMultiplier,
        bool isCrit,
        string actionLabel,
        Vector3 hitPosition);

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
        public ActionPointPool APPool { get; }
        public CombatActorStats EnemyStats { get; }
        public CombatCameraController CameraController { get; }
        public FreeAimHUD FreeAimHUD { get; }
        public ApplyEnemyDamageDelegate ApplyDamageToEnemy { get; }
        public bool AllowFreeAim { get; }

        public CombatMechanicContext(
            CombatActorView playerView,
            CombatHUD hud,
            CombatAudioPlayer audioPlayer,
            PictoLoadout playerLoadout,
            DebugCheatPanel cheatPanel,
            ActionPointPool apPool = null,
            CombatActorStats enemyStats = null,
            CombatCameraController cameraController = null,
            FreeAimHUD freeAimHUD = null,
            ApplyEnemyDamageDelegate applyDamageToEnemy = null,
            bool allowFreeAim = true)
        {
            PlayerView = playerView;
            HUD = hud;
            AudioPlayer = audioPlayer;
            PlayerLoadout = playerLoadout;
            CheatPanel = cheatPanel;
            APPool = apPool;
            EnemyStats = enemyStats;
            CameraController = cameraController;
            FreeAimHUD = freeAimHUD;
            ApplyDamageToEnemy = applyDamageToEnemy;
            AllowFreeAim = allowFreeAim;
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
