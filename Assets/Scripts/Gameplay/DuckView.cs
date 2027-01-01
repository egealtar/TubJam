using System.Collections;
using System.Collections.Generic;
using Ducks.Data;
using Ducks.Pooling;
using Ducks.Rules;
using TMPro;
using UnityEngine;

namespace Ducks.Gameplay
{
    public enum Face
    {
        Open = 0,
        Half = 1,
        Closed = 2,
        Happy = 3,
        Sad = 4,
        Worried = 5,
        Squeezed = 6,
        Wink = 7
    }

    /// <summary>One coroutine moves the duck, another one animates its body.</summary>
    public class DuckView : MonoBehaviour, IPoolable
    {
        private const float RoundCorner = 0.35f;
        private const float MaxIdleTurn = 13f;
        private const float TurnSpeed = 900f;
        private const float LeanPerSpeed = 1.8f;
        private const float MaxLean = 16f;
        private const float FrozenColor = 0.9f;
        private const float FarHop = 0.1f;

        private static readonly int StateId = Shader.PropertyToID("_State");
        private static readonly int PhaseId = Shader.PropertyToID("_Phase");
        private static readonly int MatchesId = Shader.PropertyToID("_Matches");

        [SerializeField] private GameConfig config;
        [SerializeField] private DuckMotions motions;
        [SerializeField] private ColorPalette palette;
        [Tooltip("Rotated towards the swim direction. Hops and squashes are applied to the body below it.")]
        [SerializeField] private Transform heading;
        [SerializeField] private Transform body;
        [SerializeField] private MeshFilter shape;
        [SerializeField] private MeshRenderer skin;
        [SerializeField] private GameObject onWater;
        [SerializeField] private GameObject onWood;
        [SerializeField] private ParticleSystem wake;
        [SerializeField] private ParticleSystem ring;
        [SerializeField] private MeshRenderer ice;
        [SerializeField] private TMP_Text iceCount;

        private readonly List<Vector3> _path = new List<Vector3>();
        private MaterialPropertyBlock _block;
        private Coroutine _moving;
        private Coroutine _acting;
        private Vector4 _state;
        private float _idleTurn;
        private float _slideSpeed;

        public int Id { get; set; }
        public DuckColor Color { get; private set; }
        public bool InTray { get; private set; }
        public bool Matched { get; set; }
        public bool Awake { get; private set; }
        public bool HasFoam { get; private set; }
        public int Ice { get; private set; }
        public bool IsMoving => _moving != null;

        private Face RestingFace => Awake ? Face.Open : Ice > 0 ? Face.Squeezed : Face.Closed;
        private float RestingColor => Awake ? 1f : Ice > 0 ? FrozenColor : 0f;

        public void OnSpawned()
        {
            _block ??= new MaterialPropertyBlock();
            _block.SetFloat(PhaseId, Random.value * 6f);
            _idleTurn = Random.Range(-MaxIdleTurn, MaxIdleTurn);
            _slideSpeed = 0f;
            _moving = null;
            Matched = false;
            Rest();
        }

        public void OnDespawned() => StopAllCoroutines();

        public void Float(Cell cell, bool free)
        {
            HasFoam = cell.Foam;
            Awake = free;
            heading.localRotation = Quaternion.Euler(0f, _idleTurn, 0f);
            SetIce(cell.Ice);
            SetPlace(false);
            Dress(cell.Color);
            SetState(RestingFace, RestingColor);
        }

        public void SitInTray(DuckColor color, Vector3 place)
        {
            HasFoam = false;
            Awake = true;
            transform.position = place;
            heading.localRotation = Quaternion.identity;
            SetIce(0);
            SetPlace(true);
            Dress(color);
            SetState(Face.Open, 1f);
        }

        public void SetFoam(bool foam)
        {
            HasFoam = foam;
            Dress(Color);
        }

        public void SetIce(int count)
        {
            Ice = count;
            ice.gameObject.SetActive(count > 0);
            iceCount.text = count.ToString();
            _block.SetFloat(MatchesId, count);
            ice.SetPropertyBlock(_block);
        }

        public void WakeUp(float delay, System.Action woke)
        {
            Awake = true;
            Act(WakeRoutine(delay, woke));
        }

        public void FallAsleep()
        {
            Awake = false;
            Act(SleepRoutine());
        }

        public void Greet(float delay) => Act(GreetRoutine(delay));
        public void Refuse() => Act(PlayWith(Face.Squeezed, motions.Refuse));
        public void Squash() => Perform(motions.Land);

        public void ShowHint()
        {
            ring.Play();
            Act(PlayWith(Face.Wink, motions.Hint));
        }

        public void Squeeze()
        {
            SetFace(Face.Squeezed);
            Perform(motions.Squeeze);
        }

        public void ShowSad()
        {
            SetFace(Face.Sad);
            Perform(motions.Sad);
        }

        public void Shiver()
        {
            if (_acting == null) Perform(motions.Shiver);
        }

        public void SetFace(Face face) => SetState(face, _state.y, _state.z);

        public void SetFlash(float amount) => SetState((Face)_state.x, _state.y, amount);

        public void SwimTo(SlotController tray, List<Vector3> path)
        {
            _path.Clear();
            _path.AddRange(path);
            _path[0] = transform.position;
            Awake = true;
            SetPlace(false);
            SetState(Face.Open, 1f);
            Perform(motions.Crouch);
            Move(SwimRoutine(tray));
        }

        // The target can move while the duck is in the air, so it is read every frame.
        public void FlyTo(System.Func<Vector3> target, float size, float height, float duration, Quaternion turn, System.Action landed)
        {
            InTray = false;
            onWater.SetActive(false);
            onWood.SetActive(false);
            _state.w = 0f;
            SetState((Face)_state.x, 1f);
            Move(FlyRoutine(target, size, height, duration, turn, landed));
            Perform(motions.Leap);
        }

        public void HopTo(Vector3 place, System.Action landed)
        {
            float far = 1f + Vector3.Distance(transform.position, place) * FarHop;
            FlyTo(() => place, 1f, config.LeapHeight * far, config.LeapDuration * far, Quaternion.Euler(0f, _idleTurn, 0f), () =>
            {
                landed();
                ring.Play();
                Perform(motions.Land);
            });
        }

        public void SpringTo(Vector3 place)
        {
            float way = place.x - transform.position.x;
            bool resting = Mathf.Abs(way) < 0.001f && Mathf.Abs(_slideSpeed) < 0.01f;
            place.x = transform.position.x;
            if (resting && place == transform.position) return;

            _slideSpeed += (way * config.TraySpring - _slideSpeed * config.TrayDamping) * Time.deltaTime;
            place.x += _slideSpeed * Time.deltaTime;
            transform.position = place;
            heading.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(-_slideSpeed * LeanPerSpeed, -MaxLean, MaxLean));
        }

        private IEnumerator WakeRoutine(float delay, System.Action woke)
        {
            SetState(Face.Closed, 0f);
            yield return new WaitForSeconds(delay);
            woke?.Invoke();
            ring.Play();
            DuckMotion motion = motions.Wake;
            for (float time = 0f; time < motion.Duration; time += Time.deltaTime)
            {
                float t = time / motion.Duration;
                Pose(motion, t);
                SetState(t < 0.3f ? Face.Half : Face.Open, Mathf.Min(1f, t * 3f));
                yield return null;
            }
            Rest();
        }

        private IEnumerator GreetRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            yield return Play(motions.Bob);
        }

        private IEnumerator SleepRoutine()
        {
            const float duration = 0.25f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                SetState(Face.Half, 1f - time / duration);
                yield return null;
            }
            Rest();
        }

        private IEnumerator PlayWith(Face face, DuckMotion motion)
        {
            SetFace(face);
            yield return Play(motion);
        }

        private IEnumerator SwimRoutine(SlotController tray)
        {
            wake.Play();
            float last = _path.Count - 1;
            for (float way = 0f; way < last; way += config.SwimSpeed * Time.deltaTime)
            {
                Vector3 point = (Along(way - RoundCorner) + Along(way + RoundCorner)) / 2f;
                TurnTowards(point - transform.position);
                transform.position = point;
                yield return null;
            }
            wake.Stop();

            while (!tray.HasRoomFor(this)) yield return null;
            FlyTo(() => tray.PlaceOf(this), config.TrayDuckSize, config.LeapHeight, config.LeapDuration, Quaternion.identity, () => Arrive(tray));
        }

        private void Arrive(SlotController tray)
        {
            SetPlace(true);
            Perform(motions.Land);
            tray.OnLanded(this);
        }

        private IEnumerator FlyRoutine(System.Func<Vector3> target, float size, float height, float duration, Quaternion turn, System.Action landed)
        {
            Vector3 from = transform.position;
            float fromSize = transform.localScale.x;
            Quaternion fromTurn = heading.localRotation;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float t = time / duration;
                Vector3 arc = Vector3.up * (4f * height * t * (1f - t));
                transform.position = Vector3.Lerp(from, target(), t) + arc;
                transform.localScale = Vector3.one * Mathf.Lerp(fromSize, size, t);
                heading.localRotation = Quaternion.Slerp(fromTurn, turn, t);
                yield return null;
            }
            transform.position = target();
            transform.localScale = Vector3.one * size;
            heading.localRotation = turn;
            _moving = null;
            landed?.Invoke();
        }

        private IEnumerator Play(DuckMotion motion)
        {
            for (float time = 0f; time < motion.Duration; time += Time.deltaTime)
            {
                Pose(motion, time / motion.Duration);
                yield return null;
            }
            Rest();
        }

        private void Perform(DuckMotion motion) => Act(Play(motion));

        private void Act(IEnumerator routine)
        {
            if (_acting != null) StopCoroutine(_acting);
            Rest();
            _acting = StartCoroutine(routine);
        }

        private void Move(IEnumerator routine)
        {
            if (_moving != null) StopCoroutine(_moving);
            _moving = StartCoroutine(routine);
        }

        private void Rest()
        {
            _acting = null;
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
            body.localScale = Vector3.one;
            if (!InTray && !IsMoving) SetState(RestingFace, RestingColor);
        }

        private void Pose(DuckMotion motion, float t)
        {
            float tall = 1f + motion.Stretch.Evaluate(t);
            float wide = 1f / Mathf.Sqrt(tall);
            body.localPosition = Vector3.up * motion.Height.Evaluate(t);
            body.localRotation = Quaternion.Euler(0f, motion.Turn.Evaluate(t), motion.Lean.Evaluate(t));
            body.localScale = new Vector3(wide, tall, wide);
        }

        private Vector3 Along(float way)
        {
            way = Mathf.Clamp(way, 0f, _path.Count - 1);
            int cell = Mathf.Min((int)way, _path.Count - 2);
            return Vector3.Lerp(_path[cell], _path[cell + 1], way - cell);
        }

        private void TurnTowards(Vector3 way)
        {
            if (way.sqrMagnitude < 0.0001f) return;
            Quaternion ahead = Quaternion.LookRotation(-way);
            heading.localRotation = Quaternion.RotateTowards(heading.localRotation, ahead, TurnSpeed * Time.deltaTime);
        }

        private void Dress(DuckColor color)
        {
            Color = color;
            shape.sharedMesh = HasFoam ? palette.FoamDuck : palette.MeshOf(color);
        }

        private void SetPlace(bool tray)
        {
            InTray = tray;
            onWater.SetActive(!tray);
            onWood.SetActive(tray);
            transform.localScale = Vector3.one * (tray ? config.TrayDuckSize : 1f);
            _state.w = tray ? 0f : 1f;
        }

        private void SetState(Face face, float awake, float flash = 0f)
        {
            _state = new Vector4((float)face, awake, flash, _state.w);
            _block.SetVector(StateId, _state);
            skin.SetPropertyBlock(_block);
        }
    }
}
