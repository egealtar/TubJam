using System.Collections;
using UnityEngine;

namespace Ducks.Gameplay
{
    /// <summary>
    /// Its children are drawn behind the closed curtain only. The first draw with a material creates a GPU pipeline,
    /// which takes up to 30 ms and would otherwise happen in the middle of a move.
    /// </summary>
    public class FirstDraw : MonoBehaviour
    {
        private const int Frames = 3;

        private void OnEnable() => StartCoroutine(RemoveRoutine());

        private IEnumerator RemoveRoutine()
        {
            for (int i = 0; i < Frames; i++) yield return null;
            Destroy(gameObject);
        }
    }
}
