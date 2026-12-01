using DG.Tweening;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Handles readable Dark Souls-style telegraph flashes, hit-react material flashes, and tint management.
    /// </summary>
    public class CombatTelegraphFeedback : MonoBehaviour
    {
        [SerializeField] private Renderer[] _renderers;

        private Color _baseTintColor = Color.white;

        private void Awake()
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = GetComponentsInChildren<Renderer>();
            }
        }

        public void ApplyTint(Color tint)
        {
            _baseTintColor = tint;
            if (_renderers == null)
                return;

            foreach (Renderer r in _renderers)
            {
                if (r != null && r.material != null)
                {
                    r.material.color = tint;
                }
            }
        }

        public void FlashColor(Color color, float duration = 0.18f)
        {
            if (_renderers == null)
                return;

            foreach (Renderer r in _renderers)
            {
                if (r != null && r.material != null)
                {
                    r.material.DOKill();
                    r.material.DOColor(color, duration * 0.5f).OnComplete(() =>
                    {
                        if (r != null && r.material != null)
                        {
                            r.material.DOColor(_baseTintColor, duration * 0.5f);
                        }
                    });
                }
            }
        }

        public void PlayAttackTelegraph(StrikePhaseData strike, CombatAudioPlayer audioPlayer = null)
        {
            Color cueColor = strike != null ? strike.TelegraphColor : Color.yellow;
            FlashColor(cueColor, 0.22f);
            audioPlayer?.PlayTelegraphWindup();
        }
    }
}
