using System;
using System.Collections;
using System.Collections.Generic;
using Ducks.Data;
using Ducks.Rules;
using UnityEngine;

namespace Ducks.Gameplay
{
    /// <summary>The ducks in the tray. A matched trio stays in the list until it has burst.</summary>
    public class SlotController : MonoBehaviour
    {
        private const float TrioStep = 0.52f;
        private const float SqueezedStep = 0.34f;
        private const float FlashTime = 0.035f;
        private const float ShiverGap = 1.1f;
        private const int OnePlaceLeft = Round.TraySize - 1;
        private const int WorriedCount = OnePlaceLeft - 1;

        [SerializeField] private GameConfig config;
        [Tooltip("Position of the middle slot. The others are one unit apart.")]
        [SerializeField] private Transform middle;
        [Tooltip("Moves down a little when a duck lands.")]
        [SerializeField] private Transform wood;
        [SerializeField] private AnimationCurve dip;
        [SerializeField] private float dipDuration = 0.35f;
        [Tooltip("Height of the tray over time after a loss.")]
        [SerializeField] private AnimationCurve overload;
        [SerializeField] private float overloadDuration = 1.6f;
        [Tooltip("Plays while only one place is left.")]
        [SerializeField] private ParticleSystem alarm;

        private readonly List<DuckView> _ducks = new List<DuckView>();
        private Coroutine _sinking;
        private int _bursts;
        private bool _worried;
        private float _nextShiver;

        public event Action<int> Landed;
        public event Action Alarmed;
        public event Action<Vector3, DuckColor> Burst;
        public event Action<DuckView> Left;

        public Vector3 GatherPlace => PlaceAt(Round.TraySize / 2) + Vector3.up * config.GatherHeight;

        public bool IsCalm
        {
            get
            {
                foreach (DuckView duck in _ducks)
                    if (!duck.InTray) return false;
                return _bursts == 0;
            }
        }

        public void Add(DuckView duck, List<Vector3> path, bool completesTrio)
        {
            int place = PlaceFor(duck.Color);
            _ducks.Insert(place, duck);
            if (completesTrio)
            {
                List<DuckView> trio = _ducks.GetRange(place - MatchResolver.MatchSize + 1, MatchResolver.MatchSize);
                Claim(trio);
                StartCoroutine(BurstRoutine(trio));
            }
            duck.SwimTo(this, path);
        }

        public void Catch(List<DuckView> trio)
        {
            Claim(trio);
            StartCoroutine(GatherRoutine(trio, GatherPlace, config.NetDuration));
        }

        public void Arrange(List<DuckView> ducks)
        {
            _ducks.Clear();
            _ducks.AddRange(ducks);
            ShowMood();
        }

        public void Clear()
        {
            StopAllCoroutines();
            _ducks.Clear();
            _bursts = 0;
            _worried = false;
            alarm.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            wood.localPosition = Vector3.zero;
        }

        public void ShowLoss()
        {
            alarm.Stop();
            foreach (DuckView duck in _ducks) duck.ShowSad();
            Sink(overload, overloadDuration);
        }

        public bool HasRoomFor(DuckView duck) => _ducks.IndexOf(duck) < Round.TraySize;

        public Vector3 PlaceOf(DuckView duck) => PlaceAt(_ducks.IndexOf(duck));

        public Vector3 PlaceAt(int index) => middle.TransformPoint(Vector3.right * (index - (Round.TraySize - 1) / 2f));

        public void OnLanded(DuckView duck)
        {
            Sink(dip, dipDuration);
            ShowMood();
            int sameColor = 0;
            foreach (DuckView other in _ducks)
                if (other.InTray && other.Color == duck.Color) sameColor++;
            Landed?.Invoke(sameColor);
        }

        // Worried ducks smile once when there is room again.
        private void ShowMood()
        {
            int waiting = 0;
            foreach (DuckView duck in _ducks)
                if (IsWaiting(duck)) waiting++;

            bool worried = waiting >= WorriedCount;
            Face face = worried ? Face.Worried : _worried ? Face.Happy : Face.Open;
            _worried = worried;
            foreach (DuckView duck in _ducks)
                if (IsWaiting(duck)) duck.SetFace(face);

            if (waiting < OnePlaceLeft) alarm.Stop();
            else if (!alarm.isEmitting) SoundAlarm();
        }

        private void SoundAlarm()
        {
            alarm.Play();
            _nextShiver = Time.time;
            Alarmed?.Invoke();
        }

        private void Update()
        {
            for (int i = 0; i < _ducks.Count; i++)
                if (_ducks[i].InTray) _ducks[i].SpringTo(PlaceAt(i));

            if (!alarm.isEmitting || Time.time < _nextShiver) return;
            _nextShiver = Time.time + ShiverGap;
            foreach (DuckView duck in _ducks)
                if (IsWaiting(duck)) duck.Shiver();
        }

        private static bool IsWaiting(DuckView duck) => duck.InTray && !duck.Matched;

        private int PlaceFor(DuckColor color)
        {
            for (int i = _ducks.Count - 1; i >= 0; i--)
                if (_ducks[i].Color == color && !_ducks[i].Matched) return i + 1;
            return _ducks.Count;
        }

        private void Claim(List<DuckView> trio)
        {
            _bursts++;
            foreach (DuckView duck in trio) duck.Matched = true;
        }

        private IEnumerator BurstRoutine(List<DuckView> trio)
        {
            foreach (DuckView duck in trio)
                while (!duck.InTray) yield return null;
            yield return GatherRoutine(trio, trio[1].transform.position + Vector3.up * config.GatherHeight, config.GatherDuration);
        }

        private IEnumerator GatherRoutine(List<DuckView> trio, Vector3 center, float duration)
        {
            foreach (DuckView duck in trio) duck.SetFace(Face.Happy);
            yield return new WaitForSeconds(config.CrouchDuration);

            for (int i = 0; i < trio.Count; i++)
            {
                Vector3 side = center + Vector3.right * ((i - 1) * TrioStep);
                trio[i].FlyTo(() => side, 1f, 0f, duration, Quaternion.identity, null);
            }
            yield return new WaitForSeconds(duration);

            for (int i = 0; i < trio.Count; i++)
            {
                trio[i].transform.position = center + Vector3.right * ((i - 1) * SqueezedStep);
                trio[i].Squeeze();
            }
            yield return new WaitForSeconds(config.SqueezeDuration - FlashTime);
            foreach (DuckView duck in trio) duck.SetFlash(1f);
            yield return new WaitForSeconds(FlashTime);

            foreach (DuckView duck in trio) duck.gameObject.SetActive(false);
            foreach (DuckView duck in _ducks)
                if (duck.InTray) duck.Squash();
            Burst?.Invoke(center, trio[0].Color);

            yield return new WaitForSeconds(config.CloseDelay);
            foreach (DuckView duck in trio)
            {
                _ducks.Remove(duck);
                Left?.Invoke(duck);
            }
            _bursts--;
            ShowMood();
        }

        private void Sink(AnimationCurve curve, float duration)
        {
            if (_sinking != null) StopCoroutine(_sinking);
            _sinking = StartCoroutine(SinkRoutine(curve, duration));
        }

        private IEnumerator SinkRoutine(AnimationCurve curve, float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                wood.localPosition = Vector3.down * curve.Evaluate(time / duration);
                yield return null;
            }
            wood.localPosition = Vector3.zero;
        }
    }
}
