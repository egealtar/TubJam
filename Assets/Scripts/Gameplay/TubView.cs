using UnityEngine;

namespace Ducks.Gameplay
{
    /// <summary>Stretches the tub like a nine-slice sprite: the corners keep their shape and move apart.</summary>
    public class TubView : MonoBehaviour
    {
        private const float ModelSize = 5f;
        private const float CornerRadius = 0.8f;
        private const float Front = -1.125f;
        private const float SideRoom = 0.2f;
        private const float BackRoom = 1.325f;

        private static readonly int SizeId = Shader.PropertyToID("_Size");
        private static readonly int OffsetId = Shader.PropertyToID("_Offset");

        [Tooltip("Meshes that are stretched: tub, shadow, floor of the tub, water surface.")]
        [SerializeField] private MeshFilter[] parts;
        [Tooltip("Floor of the tub and water surface. Their shaders need the size of the tub.")]
        [SerializeField] private MeshRenderer[] water;
        [SerializeField] private Transform tap;

        private Vector3[][] _shapes;
        private Mesh[] _meshes;
        private float _halfWidth;

        public float Back { get; private set; }
        public Vector3 Middle => new Vector3(0f, 0f, (Back + Front) / 2f);

        public void Fit(int columns, int rows)
        {
            float width = columns + SideRoom;
            _halfWidth = width / 2f;
            Back = rows - 1 + BackRoom;
            float depth = Back - Front;

            if (_meshes == null) CopyMeshes();
            for (int i = 0; i < parts.Length; i++)
            {
                Stretch(i, (width - ModelSize) / 2f, (depth - ModelSize) / 2f);
                Vector3 place = parts[i].transform.localPosition;
                parts[i].transform.localPosition = new Vector3(place.x, place.y, (Back + Front) / 2f);
            }

            var block = new MaterialPropertyBlock();
            block.SetVector(SizeId, new Vector4(width, depth, CornerRadius, 0f));
            block.SetVector(OffsetId, new Vector4(columns % 2 * 0.5f, 0.5f, 0f, 0f));
            foreach (MeshRenderer part in water) part.SetPropertyBlock(block);

            tap.localPosition = Vector3.forward * Back;
        }

        public bool HasWaterAt(Vector3 point) => Mathf.Abs(point.x) < _halfWidth && point.z > Front && point.z < Back;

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
