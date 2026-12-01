using System;
using DG.Tweening;
using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Handles arena positioning, approach/retreat movement with locomotion animations,
    /// attack lunges, and dodge step displacements.
    /// </summary>
    public class ActorLocomotionDriver : MonoBehaviour
    {
        private const float DefaultApproachStopDistance = 1.65f;

        [SerializeField] private ActorAnimationDriver _animationDriver;

        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Vector3 _attackAnchorPosition;
        private Tweener _moveTween;
        private Tweener _lookTween;
        private Action _pendingMoveCallback;

        public Vector3 HomePosition => _homePosition;
        public Quaternion HomeRotation => _homeRotation;

        private void Awake()
        {
            if (_animationDriver == null)
            {
                _animationDriver = GetComponent<ActorAnimationDriver>();
            }

            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            _attackAnchorPosition = _homePosition;
        }

        public void SetHomePosition(Vector3 position, Quaternion rotation)
        {
            _homePosition = position;
            _homeRotation = rotation;
            transform.position = position;
            transform.rotation = rotation;
            _attackAnchorPosition = position;
        }

        public void AnimateApproach(
            Vector3 targetPosition,
            float duration,
            Action onArrival,
            float stopDistance = DefaultApproachStopDistance)
        {
            CancelMovement(invokePendingCallback: true);

            Vector3 flatTarget = new Vector3(targetPosition.x, _homePosition.y, targetPosition.z);
            Vector3 direction = ResolveHorizontalDirection(transform.position, flatTarget);
            Vector3 stopPoint = flatTarget - direction * stopDistance;
            stopPoint.y = _homePosition.y;
            _attackAnchorPosition = stopPoint;

            if (!isActiveAndEnabled || duration <= 0f)
            {
                transform.position = stopPoint;
                transform.rotation = Quaternion.LookRotation(direction);
                onArrival?.Invoke();
                return;
            }

            _pendingMoveCallback = onArrival;
            _animationDriver?.PlayMoveForward();
            _lookTween = transform.DOLookAt(flatTarget, 0.14f, AxisConstraint.Y);
            _moveTween = transform.DOMove(stopPoint, duration)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    _animationDriver?.PlayIdle(0.08f);
                    InvokePendingMoveCallback();
                });
        }

        public void AnimateReturn(float duration, Action onArrival)
        {
            CancelMovement(invokePendingCallback: true);

            if (!isActiveAndEnabled || duration <= 0f)
            {
                transform.position = _homePosition;
                transform.rotation = _homeRotation;
                _animationDriver?.PlayIdle();
                onArrival?.Invoke();
                return;
            }

            _pendingMoveCallback = onArrival;
            _animationDriver?.PlayMoveBackward();
            _lookTween = transform.DOLookAt(_homePosition, 0.15f, AxisConstraint.Y);
            _moveTween = transform.DOMove(_homePosition, duration)
                .SetEase(Ease.InOutQuad)
                .OnComplete(() =>
                {
                    _lookTween?.Kill();
                    _lookTween = null;
                    transform.rotation = _homeRotation;
                    _animationDriver?.PlayIdle();
                    InvokePendingMoveCallback();
                });
        }

        public void CaptureAttackAnchor()
        {
            _attackAnchorPosition = transform.position;
        }

        public void ApplyAttackLunge(Vector3 targetPosition, float lungeDistance, float curveValue, float stopDistance)
        {
            if (Mathf.Approximately(lungeDistance, 0f))
                return;

            Vector3 flatTarget = new Vector3(targetPosition.x, _homePosition.y, targetPosition.z);
            Vector3 direction = ResolveHorizontalDirection(_attackAnchorPosition, flatTarget);
            float maxSafeForward = Mathf.Max(0f, Vector3.Distance(_attackAnchorPosition, flatTarget) - Mathf.Max(0.85f, stopDistance * 0.65f));
            float clampedOffset = Mathf.Min(lungeDistance * curveValue, maxSafeForward);
            Vector3 nextPos = _attackAnchorPosition + direction * clampedOffset;
            nextPos.y = _homePosition.y;
            transform.position = nextPos;
        }

        public void PlayDodgeStep(float stepDistance, float duration)
        {
            if (!isActiveAndEnabled || Mathf.Approximately(stepDistance, 0f) || duration <= 0f)
                return;

            CancelMovement(invokePendingCallback: false);

            Vector3 lateral = transform.right * stepDistance;
            Vector3 stepTarget = _homePosition + lateral;
            stepTarget.y = _homePosition.y;

            _moveTween = transform.DOMove(stepTarget, duration * 0.45f)
                .SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    _moveTween = transform.DOMove(_homePosition, duration * 0.55f)
                        .SetEase(Ease.InOutQuad);
                });
        }

        public void CancelMovement(bool invokePendingCallback)
        {
            _moveTween?.Kill();
            _moveTween = null;
            _lookTween?.Kill();
            _lookTween = null;

            if (invokePendingCallback)
            {
                InvokePendingMoveCallback();
            }
            else
            {
                _pendingMoveCallback = null;
            }
        }

        private void InvokePendingMoveCallback()
        {
            Action cb = _pendingMoveCallback;
            _pendingMoveCallback = null;
            cb?.Invoke();
        }

        private Vector3 ResolveHorizontalDirection(Vector3 from, Vector3 to)
        {
            Vector3 delta = new Vector3(to.x - from.x, 0f, to.z - from.z);
            if (delta.sqrMagnitude > 0.0001f)
            {
                return delta.normalized;
            }

            Vector3 fallback = _homeRotation * Vector3.forward;
            fallback.y = 0f;
            return fallback.sqrMagnitude > 0.0001f ? fallback.normalized : Vector3.forward;
        }

        private void OnDestroy()
        {
            CancelMovement(invokePendingCallback: false);
        }
    }
}
