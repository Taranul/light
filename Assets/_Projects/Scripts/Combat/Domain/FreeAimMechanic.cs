using System;
using System.Collections;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Optional Free Aim runtime mechanic: enables manual over-the-shoulder aiming
    /// for heroes that equip FreeAimMechanicSO on levels that allow Free Aim.
    /// </summary>
    public class FreeAimMechanic : ICharacterMechanic
    {
        private readonly int _apCostPerShot;
        private readonly float _aimDuration;
        private readonly float _weakPointMultiplier;
        private readonly float _bodyMultiplier;
        private readonly float _armoredMultiplier;
        private readonly float _maxRange;

        private CombatMechanicContext _context;
        private bool _isEnabled;
        private Action<Vector2> _activeFireHandler;
        private Action _activeCancelHandler;

        public bool IsEnabled => _isEnabled;
        public int APCostPerShot => _apCostPerShot;
        public float AimDuration => _aimDuration;
        public float WeakPointMultiplier => _weakPointMultiplier;
        public float BodyMultiplier => _bodyMultiplier;
        public float ArmoredMultiplier => _armoredMultiplier;
        public float MaxRange => _maxRange;

        public FreeAimMechanic(
            int apCostPerShot = 1,
            float aimDuration = 4.0f,
            float weakPointMultiplier = 2.0f,
            float bodyMultiplier = 1.0f,
            float armoredMultiplier = 0.5f,
            float maxRange = 60f)
        {
            _apCostPerShot = Mathf.Max(1, apCostPerShot);
            _aimDuration = Mathf.Max(0.5f, aimDuration);
            _weakPointMultiplier = Mathf.Max(0f, weakPointMultiplier);
            _bodyMultiplier = Mathf.Max(0f, bodyMultiplier);
            _armoredMultiplier = Mathf.Max(0f, armoredMultiplier);
            _maxRange = Mathf.Max(1f, maxRange);
        }

        public void Initialize(CombatMechanicContext context)
        {
            Cleanup();
            _context = context;
            _isEnabled = context != null && context.AllowFreeAim;
            _context?.HUD?.SetFreeAimVisible(_isEnabled, _apCostPerShot);
        }

        public bool CanEnterFreeAim(ActionPointPool apPool)
        {
            return _isEnabled && apPool != null && apPool.CanSpend(_apCostPerShot);
        }

        public float GetHitboxMultiplier(HitboxType hitboxType)
        {
            return hitboxType switch
            {
                HitboxType.WeakPoint => _weakPointMultiplier,
                HitboxType.Armored => _armoredMultiplier,
                _ => _bodyMultiplier
            };
        }

        public IEnumerator ExecuteRoutine()
        {
            if (!_isEnabled || _context == null)
                yield break;

            CombatCameraController cameraController = _context.CameraController;
            FreeAimHUD freeAimHUD = _context.FreeAimHUD;
            ActionPointPool apPool = _context.APPool;
            CombatActorStats enemyStats = _context.EnemyStats;
            CombatAudioPlayer audioPlayer = _context.AudioPlayer;

            // 1. Enter Free Aim stance & blend camera over-the-shoulder
            _context.PlayerView?.PlayFreeAimIdle();
            bool camReady = false;
            if (cameraController != null)
            {
                cameraController.BlendToFreeAim(0.35f, () => camReady = true);
            }
            else
            {
                camReady = true;
            }

            while (!camReady)
                yield return null;

            // 2. Activate Free Aim HUD
            Camera activeCam = (cameraController != null && cameraController.TargetCamera != null)
                ? cameraController.TargetCamera
                : Camera.main;

            if (freeAimHUD != null)
            {
                freeAimHUD.Show(activeCam, _apCostPerShot);
                freeAimHUD.UpdateAmmo(apPool != null ? apPool.CurrentAP : 0, _apCostPerShot);
            }

            float timer = _aimDuration;
            bool exitRequested = false;

            _activeFireHandler = screenPos =>
            {
                if (apPool == null || !apPool.CanSpend(_apCostPerShot) || enemyStats == null || enemyStats.IsDefeated || activeCam == null)
                    return;

                apPool.TrySpend(_apCostPerShot);
                freeAimHUD?.UpdateAmmo(apPool.CurrentAP, _apCostPerShot);
                _context.PlayerView?.PlayFreeAimFire();
                audioPlayer?.PlayGunshot();

                Ray ray = activeCam.ScreenPointToRay(screenPos);
                if (Physics.Raycast(ray, out RaycastHit hit, _maxRange))
                {
                    var hitbox = hit.collider.GetComponent<CombatHitbox>();
                    if (hitbox != null)
                    {
                        bool isWeak = hitbox.HitboxType == HitboxType.WeakPoint;
                        float baseMult = GetHitboxMultiplier(hitbox.HitboxType);
                        string label = hitbox.HitboxType switch
                        {
                            HitboxType.WeakPoint => "Weak Point",
                            HitboxType.Armored => "Armored",
                            _ => "Shot"
                        };

                        _context.ApplyDamageToEnemy?.Invoke(baseMult, isWeak, label, hit.point);

                        if (isWeak)
                        {
                            audioPlayer?.PlayWeakPointHit();
                        }

                        if (enemyStats.IsDefeated)
                        {
                            exitRequested = true;
                        }
                    }
                    else
                    {
                        FloatingCombatText.Spawn(hit.point, "MISS", Color.gray, 0.9f);
                    }
                }
            };

            _activeCancelHandler = () =>
            {
                exitRequested = true;
            };

            if (freeAimHUD != null)
            {
                freeAimHUD.OnFireRequested += _activeFireHandler;
                freeAimHUD.OnCancelRequested += _activeCancelHandler;
            }

            // Real-time Aim Loop
            while (timer > 0f && !exitRequested && (enemyStats == null || !enemyStats.IsDefeated))
            {
                timer -= Time.deltaTime;

                if (freeAimHUD != null && activeCam != null)
                {
                    freeAimHUD.UpdateTimer(timer, _aimDuration);

                    Ray hoverRay = activeCam.ScreenPointToRay(freeAimHUD.CrosshairScreenPosition);
                    if (Physics.Raycast(hoverRay, out RaycastHit hoverHit, _maxRange))
                    {
                        var hitbox = hoverHit.collider.GetComponent<CombatHitbox>();
                        freeAimHUD.SetTargetState(hitbox != null ? hitbox.HitboxType : null);
                    }
                    else
                    {
                        freeAimHUD.SetTargetState(null);
                    }
                }
                else if (freeAimHUD != null)
                {
                    freeAimHUD.UpdateTimer(timer, _aimDuration);
                }

                if (apPool == null || !apPool.CanSpend(_apCostPerShot))
                {
                    yield return new WaitForSeconds(0.4f);
                    break;
                }

                yield return null;
            }

            UnsubscribeFreeAimHud();
            freeAimHUD?.Hide();
            _context.PlayerView?.PlayIdle();

            if (enemyStats != null && enemyStats.IsDefeated && cameraController != null)
            {
                bool camReturned = false;
                cameraController.BlendToDefault(0.35f, () => camReturned = true);
                while (!camReturned)
                    yield return null;
            }
        }

        public void OnDefenseResolved(DefenseOutcome outcome, ref string feedbackSuffix)
        {
        }

        public void ModifySkillMultiplier(SkillDefinitionSO skill, ref float extraMultiplier)
        {
        }

        public void Cleanup()
        {
            UnsubscribeFreeAimHud();
            _context?.FreeAimHUD?.Hide();
            _context?.HUD?.SetFreeAimVisible(false);
            _isEnabled = false;
        }

        private void UnsubscribeFreeAimHud()
        {
            FreeAimHUD freeAimHUD = _context?.FreeAimHUD;
            if (freeAimHUD != null)
            {
                if (_activeFireHandler != null)
                    freeAimHUD.OnFireRequested -= _activeFireHandler;
                if (_activeCancelHandler != null)
                    freeAimHUD.OnCancelRequested -= _activeCancelHandler;
            }

            _activeFireHandler = null;
            _activeCancelHandler = null;
        }
    }
}
