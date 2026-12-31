using System.Collections.Generic;
using UnityEngine;

namespace Ducks.Pooling
{
    public class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _inactive = new Stack<T>();
        private readonly List<T> _active = new List<T>();

        public IReadOnlyList<T> Active => _active;

        public ObjectPool(T prefab, Transform parent, int prewarm = 0)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < prewarm; i++)
            {
                T instance = Object.Instantiate(_prefab, _parent);
                instance.gameObject.SetActive(false);
                _inactive.Push(instance);
            }
        }

        public T Get(Vector3 position)
        {
            T instance = _inactive.Count > 0 ? _inactive.Pop() : Object.Instantiate(_prefab, _parent);
            _active.Add(instance);
            instance.transform.position = position;
            instance.gameObject.SetActive(true);
            (instance as IPoolable)?.OnSpawned();
            return instance;
        }

        public void Release(T instance)
        {
            if (!_active.Remove(instance)) return;
            (instance as IPoolable)?.OnDespawned();
            instance.gameObject.SetActive(false);
            _inactive.Push(instance);
        }

        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Release(_active[i]);
        }
    }
}
