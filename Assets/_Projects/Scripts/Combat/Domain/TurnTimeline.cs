using System;
using System.Collections.Generic;

namespace Expedition33.Combat
{
    public class TurnTimeline
    {
        private readonly List<CombatActorStats> _actors = new();
        private int _nextIndex;

        public event Action OnTimelineUpdated;

        public void RegisterActor(CombatActorStats actor)
        {
            if (actor == null || _actors.Contains(actor))
                return;

            _actors.Add(actor);
            OnTimelineUpdated?.Invoke();
        }

        public void UnregisterActor(CombatActorStats actor)
        {
            int removedIndex = _actors.IndexOf(actor);
            if (removedIndex < 0)
                return;

            _actors.RemoveAt(removedIndex);
            if (_actors.Count == 0)
            {
                _nextIndex = 0;
            }
            else if (removedIndex < _nextIndex)
            {
                _nextIndex--;
            }
            else if (_nextIndex >= _actors.Count)
            {
                _nextIndex = 0;
            }

            OnTimelineUpdated?.Invoke();
        }

        public CombatActorStats GetNextTurnActor()
        {
            RemoveDefeatedActors();

            if (_actors.Count == 0)
                return null;

            CombatActorStats actor = _actors[_nextIndex];
            _nextIndex = (_nextIndex + 1) % _actors.Count;
            OnTimelineUpdated?.Invoke();
            return actor;
        }

        public List<CombatActorStats> PreviewUpcomingTurns(int count)
        {
            var previewList = new List<CombatActorStats>();
            if (count <= 0)
                return previewList;

            var aliveActors = new List<CombatActorStats>();
            int simulatedStartIndex = 0;

            for (int i = 0; i < _actors.Count; i++)
            {
                if (i == _nextIndex)
                {
                    simulatedStartIndex = aliveActors.Count;
                }

                if (!_actors[i].IsDefeated)
                {
                    aliveActors.Add(_actors[i]);
                }
            }

            if (aliveActors.Count == 0)
                return previewList;

            if (simulatedStartIndex >= aliveActors.Count)
            {
                simulatedStartIndex = 0;
            }

            for (int i = 0; i < count; i++)
            {
                int index = (simulatedStartIndex + i) % aliveActors.Count;
                previewList.Add(aliveActors[index]);
            }

            return previewList;
        }

        private void RemoveDefeatedActors()
        {
            for (int i = _actors.Count - 1; i >= 0; i--)
            {
                if (_actors[i].IsDefeated)
                {
                    _actors.RemoveAt(i);
                    if (i < _nextIndex)
                    {
                        _nextIndex--;
                    }
                }
            }

            if (_actors.Count == 0 || _nextIndex >= _actors.Count)
            {
                _nextIndex = 0;
            }
        }
    }
}
