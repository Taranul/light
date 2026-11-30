using UnityEngine;

namespace Expedition33.Combat
{
    /// <summary>
    /// Base asset for optional character-specific combat mechanics assigned on CombatActorDataSO.
    /// </summary>
    public abstract class CharacterMechanicSO : ScriptableObject
    {
        public abstract ICharacterMechanic CreateRuntimeMechanic();
    }
}
