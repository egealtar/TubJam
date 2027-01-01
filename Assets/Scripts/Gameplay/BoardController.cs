using System;
using System.Collections.Generic;
using Ducks.Data;
using Ducks.Pooling;
using Ducks.Rules;
using UnityEngine;

namespace Ducks.Gameplay
{
    /// <summary>View of a round. Refresh compares the views with the rules and animates the differences.</summary>
    public class BoardController : MonoBehaviour
    {
        private const float DuckDepth = -0.16f;
        private const float TapHeight = 0.30f;
        private const float TapReach = 0.62f;
        private const int DucksPrewarm = 60;

        [SerializeField] private GameConfig config;
        [SerializeField] private ColorPalette palette;
        [SerializeField] private TubView tub;
        [SerializeField] private SlotController tray;
        [SerializeField] private VfxPool effects;
        [SerializeField] private DuckView duckPrefab;
        [SerializeField] private BucketView bucketPrefab;
        [SerializeField] private Transform soapPrefab;

        private readonly List<Vector3> _path = new List<Vector3>();
        private readonly List<DuckView> _trayDucks = new List<DuckView>();
        private readonly Dictionary<int, DuckView> _ducks = new Dictionary<int, DuckView>();
        private readonly Dictionary<int, BucketView> _buckets = new Dictionary<int, BucketView>();
        private ObjectPool<DuckView> _duckPool;
        private ObjectPool<BucketView> _bucketPool;
        private ObjectPool<Transform> _soapPool;
        private Round _round;

        public event Action Refused;
        public event Action DuckWoke;
        public event Action DuckPoured;
        public event Action Lost;

        public Vector3 Middle => tub.Middle;
        public bool IsCalm
        {
            get
            {
                for (int i = 0; i < _duckPool.Active.Count; i++)
                    if (_duckPool.Active[i].IsMoving) return false;
                return tray.IsCalm;
            }
        }

        public void Setup()
        {
            _duckPool = new ObjectPool<DuckView>(duckPrefab, transform, DucksPrewarm);
            _bucketPool = new ObjectPool<BucketView>(bucketPrefab, transform, 3);
            _soapPool = new ObjectPool<Transform>(soapPrefab, transform, 12);
            tray.Left += Release;
            tray.Burst += OnBurst;
        }

        public void Build(Round round)
        {
            Clear();
            _round = round;
            tub.Fit(round.Board.Width, round.Board.Height);
            for (int i = 0; i < round.Board.Cells.Length; i++)
            {
                Cell cell = round.Board.Cells[i];
                if (cell.Kind == CellKind.Soap) _soapPool.Get(PlaceOf(i));
                if (cell.Kind == CellKind.Duck) Spawn(cell.Id, PlaceOf(i)).Float(cell, round.Exits.IsFree(i));
                if (cell.Kind != CellKind.Bucket) continue;
                _buckets[i] = _bucketPool.Get(PlaceOf(i));
                _buckets[i].Show(cell);
            }
            ArrangeTray();
        }

        public void Greet()
        {
            foreach (DuckView duck in _duckPool.Active)
                if (!duck.InTray) duck.Greet(config.GreetDelay + duck.transform.position.z * config.WakeDelay);
        }

        public void Clear()
        {
            tray.Clear();
            effects.StopAll();
            _duckPool.ReleaseAll();
            _bucketPool.ReleaseAll();
            _soapPool.ReleaseAll();
            _ducks.Clear();
            _buckets.Clear();
        }

        public Vector3 PlaceOf(int cell)
        {
            Board board = _round.Board;
            float x = cell % board.Width - (board.Width - 1) / 2f;
            float z = board.Height - 1 - cell / board.Width;
            return new Vector3(x, DuckDepth, z);
        }

        public int CellAt(Ray ray)
        {
            Vector3 point = ray.GetPoint((TapHeight - ray.origin.y) / ray.direction.y);
            int best = -1;
            float reach = TapReach * TapReach;
            for (int i = 0; i < _round.Board.Cells.Length; i++)
            {
                CellKind kind = _round.Board.Cells[i].Kind;
                if (kind != CellKind.Duck && kind != CellKind.Bucket) continue;
                Vector3 way = PlaceOf(i) - point;
                float distance = way.x * way.x + way.z * way.z;
                if (distance >= reach) continue;
                reach = distance;
                best = i;
            }
            return best;
        }

        public DuckView DuckAt(int cell) => _ducks[_round.Board.Cells[cell].Id];

        public void Refuse(int cell)
        {
            if (_buckets.TryGetValue(cell, out BucketView bucket)) bucket.Kick();
            else DuckAt(cell).Refuse();
            Refused?.Invoke();
        }

        public void TouchWater(Ray ray)
        {
            Vector3 point = ray.GetPoint(-ray.origin.y / ray.direction.y);
            if (tub.HasWaterAt(point)) effects.Play(Effect.Ripple, point);
        }

        public void Play(Move move)
        {
            DuckView duck = _ducks[move.Duck.Id];
            if (duck.Ice > 0) duck.SetIce(0);

            _path.Clear();
            foreach (int cell in move.Path) _path.Add(PlaceOf(cell));
            effects.Play(Effect.Splash, _path[0]);
            tray.Add(duck, _path, move.Match.Count > 0);
            Refresh(move.Path[0], move.Match.Count == 0);
        }

        public void Catch(Move move)
        {
            effects.Play(Effect.Net, tray.GatherPlace);
            var trio = new List<DuckView>();
            foreach (Duck duck in move.Match)
            {
                DuckView view = _ducks[duck.Id];
                if (!view.InTray) effects.Play(Effect.Splash, view.transform.position);
                view.SetIce(0);
                view.SetFoam(false);
                trio.Add(view);
            }
            tray.Catch(trio);
            Refresh(-1, false);
        }

        private void Refresh(int from, bool showIce)
        {
            for (int i = 0; i < _round.Board.Cells.Length; i++)
            {
                Cell cell = _round.Board.Cells[i];
                if (cell.Kind == CellKind.Bucket) _buckets[i].Show(cell);
                if (cell.Kind == CellKind.Duck) Show(i, cell, from, showIce);
            }
        }

        public void ShowLoss()
        {
            tray.ShowLoss();
            if (_round.Result == Result.Stuck)
                foreach (DuckView duck in _duckPool.Active)
                    if (!duck.InTray) duck.ShowSad();
            Lost?.Invoke();
        }

        public void Restore()
        {
            foreach (DuckView duck in new List<DuckView>(_duckPool.Active))
                if (!IsInRound(duck.Id)) Vanish(duck);
            ArrangeTray();
            Refresh(-1, true);
        }

        private void Show(int index, Cell cell, int from, bool showIce)
        {
            if (!_ducks.TryGetValue(cell.Id, out DuckView duck))
            {
                Pour(index, cell);
                return;
            }

            bool free = _round.Exits.IsFree(index);
            Vector3 place = PlaceOf(index);
            if (duck.IsMoving) return;
            if (duck.transform.position != place)
            {
                HopTo(duck, index);
                return;
            }

            if (duck.HasFoam != cell.Foam)
            {
                duck.SetFoam(cell.Foam);
                duck.Squash();
                effects.Play(Effect.Foam, place);
            }
            if (showIce && duck.Ice != cell.Ice) Melt(duck, cell.Ice, place);

            bool awake = free && duck.Ice == 0;
            if (awake && !duck.Awake) duck.WakeUp(from < 0 ? 0f : Vector3.Distance(place, PlaceOf(from)) * config.WakeDelay, DuckWoke);
            if (!awake && duck.Awake) duck.FallAsleep();
        }

        private void Melt(DuckView duck, int ice, Vector3 place)
        {
            bool melting = ice < duck.Ice;
            duck.SetIce(ice);
            if (!melting) return;
            duck.Squash();
            effects.Play(ice == 0 ? Effect.IceBreak : Effect.IceCrack, place);
        }

        private void Pour(int index, Cell cell)
        {
            DuckView duck = Spawn(cell.Id, PlaceOf(index));
            duck.Float(cell, _round.Exits.IsFree(index));
            duck.Squash();
            if (!_buckets.TryGetValue(index - _round.Board.Width, out BucketView bucket)) return;

            bucket.Kick();
            duck.transform.position = bucket.Mouth;
            HopTo(duck, index);
            DuckPoured?.Invoke();
        }

        // The round may have changed while the duck was in the air.
        private void HopTo(DuckView duck, int index)
        {
            duck.HopTo(PlaceOf(index), () =>
            {
                effects.Play(Effect.Splash, PlaceOf(index));
                duck.Float(_round.Board.Cells[index], _round.Exits.IsFree(index));
            });
        }

        private void ArrangeTray()
        {
            _trayDucks.Clear();
            for (int i = 0; i < _round.Tray.Count; i++)
            {
                Duck duck = _round.Tray[i];
                if (!_ducks.TryGetValue(duck.Id, out DuckView view))
                {
                    view = Spawn(duck.Id, tray.PlaceAt(i));
                    view.SitInTray(duck.Color, tray.PlaceAt(i));
                    view.Squash();
                }
                _trayDucks.Add(view);
            }
            tray.Arrange(_trayDucks);
        }

        private bool IsInRound(int id)
        {
            foreach (Duck duck in _round.Tray)
                if (duck.Id == id) return true;
            foreach (Cell cell in _round.Board.Cells)
                if (cell.Kind == CellKind.Duck && cell.Id == id) return true;
            return false;
        }

        private DuckView Spawn(int id, Vector3 place)
        {
            DuckView duck = _duckPool.Get(place);
            duck.Id = id;
            _ducks[id] = duck;
            return duck;
        }

        private void Vanish(DuckView duck)
        {
            effects.Play(Effect.Bubbles, duck.transform.position);
            Release(duck);
        }

        private void Release(DuckView duck)
        {
            _ducks.Remove(duck.Id);
            _duckPool.Release(duck);
        }

        private void OnBurst(Vector3 place, DuckColor color)
        {
            effects.Play(Effect.Match, place, palette.SplashOf(color));
            Refresh(-1, true);
        }
    }
}
