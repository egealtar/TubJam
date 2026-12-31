using System;
using Ducks.Rules;
using UnityEngine;

namespace Ducks.Data
{
    [CreateAssetMenu(fileName = "ColorPalette", menuName = "Ducks/Color Palette", order = 2)]
    public class ColorPalette : ScriptableObject
    {
        [Serializable]
        private struct Entry
        {
            public Mesh Mesh;
            public Color Splash;
        }

        [Tooltip("In the order of DuckColor.")]
        [SerializeField] private Entry[] ducks;
        [SerializeField] private Mesh foamDuck;

        public Mesh FoamDuck => foamDuck;

        public Mesh MeshOf(DuckColor color) => ducks[(int)color].Mesh;

        public Color SplashOf(DuckColor color) => ducks[(int)color].Splash;
    }
}
