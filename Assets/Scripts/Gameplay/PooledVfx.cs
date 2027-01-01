using System;
using Ducks.Pooling;
using UnityEngine;

namespace Ducks.Gameplay
{
    /// <summary>Goes back to its pool after the last particle. The particle system needs Stop Action: Callback.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class PooledVfx : MonoBehaviour, IPoolable
    {
        [Tooltip("Systems that are tinted with the color of the duck.")]
        [SerializeField] private ParticleSystem[] tinted;

        private ParticleSystem _particles;

        public event Action<PooledVfx> Finished;

        public void OnSpawned()
        {
            if (_particles == null) _particles = GetComponent<ParticleSystem>();
        }

        public void OnDespawned() => _particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        public void Play(Color tint)
        {
            foreach (ParticleSystem part in tinted)
            {
                ParticleSystem.MainModule main = part.main;
                main.startColor = tint;
            }
            _particles.Play(true);
        }

        private void OnParticleSystemStopped() => Finished?.Invoke(this);
    }
}
