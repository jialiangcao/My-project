using UnityEngine;

namespace Game.Combat
{
    /// <summary>Goes off once per second, a set number of times. Used for damage and healing over time.</summary>
    public class SecondTimer
    {
        int left;
        float nextTime;

        public bool IsDone => left <= 0;

        public void Start(float seconds)
        {
            left = Mathf.RoundToInt(seconds);
            nextTime = Time.time + 1f;
        }

        public void Stop() => left = 0;

        /// <summary>Call every frame. True when it goes off.</summary>
        public bool Tick()
        {
            if (IsDone || Time.time < nextTime) return false;
            nextTime += 1f;
            left--;
            return true;
        }
    }
}
