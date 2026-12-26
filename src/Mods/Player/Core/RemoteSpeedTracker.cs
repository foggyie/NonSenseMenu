using System.Collections.Generic;
using UnityEngine;

namespace NonsenseMenu.Mods.Player
{
    /// <summary>
    /// Estimates each remote gorilla's live movement speed from its rig
    /// position, smoothed over a few frames and shared between the FPS checker
    /// and name tag overlays. Purely visual: reads positions that are already
    /// replicated to this client.
    /// </summary>
    internal static class RemoteSpeedTracker
    {
        private const float MaxSpeed = 40f;
        private const float TeleportCutoff = 0.5f;

        private sealed class Sample
        {
            public Vector3 LastPos;
            public float LastTime;
            public float LastSeen;
            public float Speed;
            public bool HasPos;
        }

        private static readonly Dictionary<int, Sample> Samples = new Dictionary<int, Sample>(16);
        private static readonly List<int> Stale = new List<int>(8);
        private static int _frame = -1;
        private static float _nextCleanup;

        /// <summary>Advances every remote rig's speed sample (at most once per frame).</summary>
        internal static void Tick()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;

            float now = Time.time;
            float seen = Time.unscaledTime;
            List<VRRig> rigs = PlayerActions.GetRemoteRigs();
            for (int i = 0; i < rigs.Count; i++)
            {
                VRRig rig = rigs[i];
                if (rig == null) continue;
                Transform tr = rig.transform;
                if (tr == null) continue;

                int id = rig.GetInstanceID();
                Sample sample;
                if (!Samples.TryGetValue(id, out sample))
                {
                    sample = new Sample();
                    Samples[id] = sample;
                }

                Vector3 pos = tr.position;
                if (sample.HasPos)
                {
                    float dt = now - sample.LastTime;
                    if (dt > 0.0001f)
                    {
                        if (dt > TeleportCutoff)
                        {
                            sample.Speed = 0f;
                        }
                        else
                        {
                            float raw = (pos - sample.LastPos).magnitude / dt;
                            if (raw > MaxSpeed) raw = 0f; // teleport / rig respawn
                            float blend = 1f - Mathf.Exp(-10f * dt);
                            sample.Speed = Mathf.Lerp(sample.Speed, raw, blend);
                        }
                    }
                }
                else
                {
                    sample.HasPos = true;
                    sample.Speed = 0f;
                }

                sample.LastPos = pos;
                sample.LastTime = now;
                sample.LastSeen = seen;
            }

            if (seen >= _nextCleanup)
            {
                _nextCleanup = seen + 2f;
                Stale.Clear();
                foreach (KeyValuePair<int, Sample> pair in Samples)
                {
                    if (seen - pair.Value.LastSeen > 3f) Stale.Add(pair.Key);
                }
                for (int i = 0; i < Stale.Count; i++) Samples.Remove(Stale[i]);
            }
        }

        /// <summary>Last smoothed speed in m/s, or -1 when that rig has no sample yet.</summary>
        internal static float GetSpeed(VRRig rig)
        {
            if (rig == null) return -1f;
            Sample sample;
            return Samples.TryGetValue(rig.GetInstanceID(), out sample) ? sample.Speed : -1f;
        }

        internal static void Reset()
        {
            Samples.Clear();
            Stale.Clear();
            _frame = -1;
            _nextCleanup = 0f;
        }
    }
}
