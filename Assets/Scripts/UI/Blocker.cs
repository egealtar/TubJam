using UnityEngine;
using UnityEngine.UI;

namespace Ducks.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class Blocker : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vertices) => vertices.Clear();
    }
}
