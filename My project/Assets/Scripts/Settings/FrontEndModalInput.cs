using UnityEngine;

namespace PickleVerse.Settings
{
    /// <summary>Keyboard navigation belongs to a front-end modal until it closes.</summary>
    public static class FrontEndModalInput
    {
        static object owner;
        public static bool IsOpen => owner != null;
        /// <summary>Check whether the target matches the owned by condition.</summary>
        public static bool IsOwnedBy(object target) => ReferenceEquals(owner, target);
        /// <summary>Attempt to resolve the acquire and report whether it succeeds.</summary>
        public static bool TryAcquire(object target)
        {
            if (owner != null && !ReferenceEquals(owner, target))
                return false;
            owner = target;
            return true;
        }
        /// <summary>Release the target.</summary>
        public static void Release(object target)
        {
            if (ReferenceEquals(owner, target))
                owner = null;
        }
        /// <summary>Reset the front end modal input state.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            owner = null;
        }
    }
}
