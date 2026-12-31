using UnityEngine;

namespace Ducks.Gameplay
{
    /// <summary>Stretches the tub like a nine slice picture: the corners keep their shape and move apart.</summary>
    public class TubView : MonoBehaviour
    {
        private const float ModelSize = 5f;
        private const float Front = -2.6f;
        private const float Corner = 1.05f;
        private const float SideRoom = 0.35f;
        private const float BackRoom = 0.66f;
        private const float FarthestSide = 2.8f;
        private const float Rim = 0.64f;

        private static readonly int SizeId = Shader.PropertyToID("_Size");
        private static readonly int OffsetId = Shader.PropertyToID("_Offset");

        [Tooltip("Meshes that stretch: tub, its shadow, the floor of the tub, the water.")]
        [SerializeField] private MeshFilter[] parts;
        [Tooltip("The two that draw tiles and foam along the edge.")]
        [SerializeField] private MeshRenderer[] water;
        [SerializeField] private Transform backMiddle;
        [SerializeField] private Transform backLeft;
        [SerializeField] private Transform backRight;
        [SerializeField] private Transform left;
        [SerializeField] private Transform right;
        [SerializeField] private Renderer[] thingsAround;

        private Vector3[][] _shapes;
        private Mesh[] _meshes;

        public float Back { get; private set; }
        public float OuterWidth { get; private set; }

        public void Fit(int columns, int rows)
        {
            float width = columns + SideRoom;
            OuterWidth = width + 2f * Rim;
            Back = rows - 1 + BackRoom;
            float depth = Back - Front;
            float center = (Back + Front) / 2f;

            if (_meshes == null) CopyMeshes();
            for (int i = 0; i < parts.Length; i++)
            {
                Stretch(i, (width - ModelSize) / 2f, (depth - ModelSize) / 2f);
                Vector3 place = parts[i].transform.localPosition;
                parts[i].transform.localPosition = new Vector3(place.x, place.y, center);
            }

            var block = new MaterialPropertyBlock();
            block.SetVector(SizeId, new Vector4(width, depth, Corner, 0f));
            block.SetVector(OffsetId, new Vector4(columns % 2 * 0.5f, 0.5f, 0f, 0f));
            foreach (MeshRenderer part in water) part.SetPropertyBlock(block);

            backMiddle.localPosition = new Vector3(0f, 0f, Back);
            float side = Mathf.Min(width / 2f, FarthestSide);
            backLeft.localPosition = new Vector3(-side, 0f, Back);
            backRight.localPosition = new Vector3(side, 0f, Back);
            left.localPosition = new Vector3(-width / 2f, 0f, 0f);
            right.localPosition = new Vector3(width / 2f, 0f, 0f);
        }

        public void HideCutThings(Camera view, float bottom, float top)
        {
            foreach (Renderer thing in thingsAround)
            {
                Vector3 low = view.WorldToViewportPoint(thing.bounds.min);
                Vector3 high = view.WorldToViewportPoint(thing.bounds.max);
                thing.enabled = low.x > 0f && high.x < 1f && low.y > bottom && high.y < top;
            }
        }

        private void CopyMeshes()
        {
            _meshes = new Mesh[parts.Length];
            _shapes = new Vector3[parts.Length][];
            for (int i = 0; i < parts.Length; i++)
            {
                _meshes[i] = parts[i].mesh;
                _shapes[i] = _meshes[i].vertices;
            }
        }

        private void Stretch(int part, float x, float z)
        {
            var points = (Vector3[])_shapes[part].Clone();
            for (int i = 0; i < points.Length; i++)
                points[i] += new Vector3(Mathf.Sign(points[i].x) * x, 0f, Mathf.Sign(points[i].z) * z);
            _meshes[part].vertices = points;
            _meshes[part].RecalculateBounds();
        }
    }
}
