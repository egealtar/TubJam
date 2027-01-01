using System;
using Ducks.Pooling;
using UnityEngine;

namespace Ducks.Gameplay
{
    public enum Effect
    {
        Splash = 0,
        Match = 1,
        Foam = 2,
        IceCrack = 3,
        IceBreak = 4,
        Bubbles = 5,
        Win = 6,
        Net = 7,
        Ripple = 8
    }

    public class VfxPool : MonoBehaviour
    {
        [Tooltip("In the order of Effect.")]
        [SerializeField] private PooledVfx[] prefabs;
        [SerializeField] private int prewarm = 3;

        private ObjectPool<PooledVfx>[] _pools;

        public event Action<Effect> Played;

        public void Setup()
        {
            _pools = new ObjectPool<PooledVfx>[prefabs.Length];
            for (int i = 0; i < prefabs.Length; i++)
                _pools[i] = new ObjectPool<PooledVfx>(prefabs[i], transform, prewarm);
        }

        public void Play(Effect effect, Vector3 position) => Play(effect, position, Color.white);

        public void Play(Effect effect, Vector3 position, Color tint)
        {
            ObjectPool<PooledVfx> pool = _pools[(int)effect];
            PooledVfx vfx = pool.Get(position);
            vfx.Finished -= pool.Release;
            vfx.Finished += pool.Release;
            vfx.Play(tint);
            Played?.Invoke(effect);
        }

        public void StopAll()
        {
            foreach (ObjectPool<PooledVfx> pool in _pools) pool.ReleaseAll();
        }
    }
}
