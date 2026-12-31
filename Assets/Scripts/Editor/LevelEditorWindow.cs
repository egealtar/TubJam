using System.Collections.Generic;
using System.Linq;
using Ducks.Data;
using Ducks.Rules;
using UnityEditor;
using UnityEngine;

namespace Ducks.EditorTools
{
    public class LevelEditorWindow : EditorWindow
    {
        private const float CellSize = 54f;
        private const float Gap = 3f;
        private const int SolverTries = 200000;
        private const int TestGames = 200;
        private const double Slips = 300;

        private static readonly Color WaterColor = new Color(0.25f, 0.55f, 0.65f);
        private static readonly Color SoapColor = new Color(0.75f, 0.95f, 0.85f);
        private static readonly Color BucketColor = new Color(0.85f, 0.85f, 0.85f);

        private GameConfig _config;
        private ColorPalette _palette;
        private LevelData _level;
        private Cell _brush = new Cell { Kind = CellKind.Duck };
        private string _verdict = "";

        [MenuItem("Tools/Level Editor")]
        private static void Open() => GetWindow<LevelEditorWindow>("Level Editor");

        private void OnEnable()
        {
            _config = FindAsset<GameConfig>();
            _palette = FindAsset<ColorPalette>();
            if (_level == null) _level = _config.Levels.FirstOrDefault();
        }

        private void OnGUI()
        {
            DrawLevelChoice();
            if (_level == null) return;
            DrawSize();
            DrawBrush();
            DrawGrid();
            if (GUILayout.Button("Check")) _verdict = Judge();
            if (_verdict != "") EditorGUILayout.HelpBox(_verdict, MessageType.Info);
        }

        private void DrawLevelChoice()
        {
            EditorGUILayout.BeginHorizontal();
            var chosen = (LevelData)EditorGUILayout.ObjectField("Level", _level, typeof(LevelData), false);
            if (GUILayout.Button("New", GUILayout.Width(50f))) chosen = AddLevel();
            EditorGUILayout.EndHorizontal();
            if (chosen == _level) return;
            _level = chosen;
            _verdict = "";
        }

        private void DrawSize()
        {
            EditorGUI.BeginChangeCheck();
            int width = EditorGUILayout.IntSlider("Width", _level.Width, 1, LevelData.MaxWidth);
            int height = EditorGUILayout.IntSlider("Height", _level.Height, 1, LevelData.MaxHeight);
            if (!EditorGUI.EndChangeCheck()) return;
            Remember("Resize level");
            _level.Resize(width, height);
        }

        private void DrawBrush()
        {
            _brush.Kind = (CellKind)EditorGUILayout.EnumPopup("Brush", _brush.Kind);
            if (_brush.Kind == CellKind.Duck || _brush.Kind == CellKind.Bucket) _brush.Color = (DuckColor)EditorGUILayout.EnumPopup("Color", _brush.Color);
            if (_brush.Kind == CellKind.Bucket) EditorGUILayout.LabelField(" ", "Every click adds a duck to the bucket.");
            if (_brush.Kind != CellKind.Duck) return;
            _brush.Foam = EditorGUILayout.Toggle("In foam", _brush.Foam);
            _brush.Ice = EditorGUILayout.IntSlider("Frozen for matches", _brush.Ice, 0, 9);
        }

        private void DrawGrid()
        {
            Rect area = GUILayoutUtility.GetRect(_level.Width * CellSize, _level.Height * CellSize, GUILayout.ExpandWidth(false));
            for (int y = 0; y < _level.Height; y++)
                for (int x = 0; x < _level.Width; x++)
                {
                    var place = new Rect(area.x + x * CellSize, area.y + y * CellSize, CellSize - Gap, CellSize - Gap);
                    DrawCell(place, _level[x, y]);
                    Paint(place, x, y);
                }
            EditorGUILayout.LabelField("The left button paints, the right one empties. The ducks leave at the lower edge.", EditorStyles.wordWrappedLabel);
        }

        private void DrawCell(Rect place, Cell cell)
        {
            EditorGUI.DrawRect(place, ColorOf(cell));
            string text = cell.Foam ? "foam" : "";
            if (cell.Ice > 0) text += " ice " + cell.Ice;
            if (cell.Kind == CellKind.Soap) text = "soap";
            EditorGUI.DropShadowLabel(place, text);
            if (cell.Kind != CellKind.Bucket) return;
            for (int i = 0; i < cell.Queue.Length; i++)
                EditorGUI.DrawRect(new Rect(place.x + 4f + i % 4 * 11f, place.y + 4f + i / 4 * 11f, 9f, 9f), _palette.SplashOf(cell.Queue[i]));
        }

        private void Paint(Rect place, int x, int y)
        {
            Event now = Event.current;
            bool pressed = now.type == EventType.MouseDown;
            if (!pressed && now.type != EventType.MouseDrag || !place.Contains(now.mousePosition)) return;

            Remember("Paint level");
            if (now.button == 1) _level[x, y] = default;
            else if (_brush.Kind != CellKind.Bucket) _level[x, y] = _brush;
            else if (pressed) _level[x, y] = WithOneMoreDuck(_level[x, y]);
            now.Use();
        }

        private Cell WithOneMoreDuck(Cell cell)
        {
            IEnumerable<DuckColor> queue = cell.Kind == CellKind.Bucket ? cell.Queue : Enumerable.Empty<DuckColor>();
            return new Cell { Kind = CellKind.Bucket, Queue = queue.Append(_brush.Color).ToArray() };
        }

        private string Judge()
        {
            DuckColor? odd = _level.OddColor();
            if (odd != null) return odd + " ducks do not come in threes.";

            List<int> way = Solver.Solve(_level.CreateRound(0), SolverTries);
            if (way == null) return "No way to win was found.";

            int won = 0;
            for (int seed = 0; seed < TestGames; seed++)
            {
                var random = new System.Random(seed);
                Round round = _level.CreateRound(0);
                while (round.Result == Result.Playing) round.Tap(Bot.Pick(round, random, Slips));
                if (round.Result == Result.Won) won++;
            }
            return $"Can be won with {way.Count} taps. A careless player without helpers wins {100 * won / TestGames} of 100 games.";
        }

        private LevelData AddLevel()
        {
            string path = EditorUtility.SaveFilePanelInProject("New level", $"Level_{_config.Levels.Length + 1:00}", "asset", "", "Assets/Levels");
            if (path == "") return _level;
            var level = CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(level, path);
            Undo.RecordObject(_config, "Add level");
            ArrayUtility.Add(ref _config.Levels, level);
            EditorUtility.SetDirty(_config);
            AssetDatabase.SaveAssets();
            return level;
        }

        private void Remember(string change)
        {
            Undo.RecordObject(_level, change);
            EditorUtility.SetDirty(_level);
            _verdict = "";
        }

        private Color ColorOf(Cell cell)
        {
            switch (cell.Kind)
            {
                case CellKind.Duck: return _palette.SplashOf(cell.Color);
                case CellKind.Soap: return SoapColor;
                case CellKind.Bucket: return BucketColor;
                default: return WaterColor;
            }
        }

        private static T FindAsset<T>() where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:" + typeof(T).Name)[0]));
    }
}
