using System;
using System.Linq;
using BTH.Content.Dialogues;
using BTH.Core.Run;
using BTH.Game;
using UnityEditor;
using UnityEngine;

namespace BTH.Editor
{
    /// <summary>Xem đúng renderer dùng trong game, không sửa scene, save hay trạng thái trận đấu.</summary>
    public sealed class DialogueRehearsalWindow : EditorWindow
    {
        private static readonly string[] Stages = { "01 · Oakhaven", "02 · Hầm mộ", "03 · Hư không", "04 · Malkor", "05 · Phản bội" };
        private CutsceneController _stage;
        private MenuModalView _theme;
        private DialogueGraph _graph;
        private DialogueRunner _runner;
        private string[] _nodes = Array.Empty<string>();
        private int _stageIndex = 1, _nodeIndex;
        private bool _outro, _paused;
        private double _previousTime;

        [MenuItem("Behind the Hero/3. Xem thử cảnh hội thoại")]
        public static void Open()
        {
            var window = GetWindow<DialogueRehearsalWindow>("Hội thoại · Xem thử");
            window.minSize = new Vector2(800f, 520f);
            window.Show();
        }
        private void OnEnable()
        {
            _stage = new CutsceneController(); _theme = new MenuModalView();
            _previousTime = EditorApplication.timeSinceStartup;
            LoadGraph(_stageIndex == 1 && !_outro ? "s2_1" : null);
            EditorApplication.update += UpdatePreview;
        }
        private void OnDisable()
        {
            EditorApplication.update -= UpdatePreview;
            _stage?.Dispose(); _theme?.Release();
        }
        private void LoadGraph(string start = null)
        {
            string id = "stage-" + (_stageIndex + 1);
            _graph = _outro ? DialogueCatalog.GetOutro(id) : DialogueCatalog.GetIntro(id);
            _nodes = _graph.Nodes.Select(n => n.Id).ToArray();
            StartAt(start ?? _graph.StartId);
        }
        private void StartAt(string id)
        {
            // Sao đồ thị chỉ để đổi điểm bắt đầu; tuyệt đối không sửa catalog dùng trong game.
            var graph = new DialogueGraph(id);
            foreach (var node in _graph.Nodes) graph.Add(node);
            _runner = new DialogueRunner(graph); _runner.Start();
            _stage.Begin("stage-" + (_stageIndex + 1), _outro, _runner.Current, null, null);
            _nodeIndex = Array.IndexOf(_nodes, id); _paused = false;
            _previousTime = EditorApplication.timeSinceStartup;
        }
        private void UpdatePreview()
        {
            double now = EditorApplication.timeSinceStartup;
            if (_paused || _runner == null || _runner.IsFinished) { _previousTime = now; return; }
            if (now - _previousTime < 1.0 / 30.0) return;
            _stage.Tick((float)Math.Min(.1, now - _previousTime), _runner.Current, null, null);
            Repaint();
            _previousTime = now;
        }
        private void Advance()
        {
            if (_paused || _runner.IsFinished) return;
            if (!_stage.IsLineComplete) { _stage.CompleteCurrentLine(_runner.Current); Repaint(); return; }
            if (_runner.Current.Choices.Count > 0) return;
            _runner.Advance(); SyncNode();
        }
        private void Choose(int index)
        {
            if (_paused || !_stage.IsLineComplete || _runner.IsFinished) return;
            if (index < 0 || index >= _runner.Current.Choices.Count) return;
            _runner.Choose(index); SyncNode();
        }
        private void SyncNode()
        {
            Repaint();
            if (_runner.IsFinished) { _stage.HoldScene(); return; }
            _stage.ShowNode(_runner.Current, null, null);
            _nodeIndex = Array.IndexOf(_nodes, _runner.Current.Id);
        }
        private void Skip()
        {
            if (_paused) return;
            for (int i = 0; i < 50 && !_runner.IsFinished; i++)
            {
                if (_runner.Current.Choices.Count > 0) { _stage.CompleteCurrentLine(_runner.Current); break; }
                _stage.CompleteCurrentLine(_runner.Current); _runner.Advance(); SyncNode();
            }
        }
        private void OnGUI()
        {
            if (_stage == null || _runner == null) return;
            // EditorWindow có nhóm clip ngầm. Đổi sang canvas 1280×720 trước khi scale,
            // nếu không Unity sẽ cắt clip lần nữa và mất hộp thoại ở cửa sổ nhỏ.
            const float toolbar = 21f, tab = 21f;
            float scale = Mathf.Max(.01f, Mathf.Min(position.width / 1280f, (position.height - toolbar) / 720f));
            float top = tab + toolbar + (position.height - toolbar - 720f * scale) * .5f;
            float left = (position.width - 1280f * scale) * .5f;
            EditorGUI.DrawRect(new Rect(0, toolbar, position.width, position.height - toolbar), Color.black);
            Matrix4x4 previous = GUI.matrix;
            GUI.EndGroup();
            GUI.BeginGroup(new Rect(left / scale, top / scale, 1280f, 720f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            bool enabled = GUI.enabled; GUI.enabled = !_paused;
            if (_runner.IsFinished) _stage.DrawEndingBackdrop(_theme);
            else _stage.Draw(_runner, null, _theme, Advance, Choose, Skip, () => _paused = !_paused);
            GUI.enabled = enabled; GUI.matrix = previous;
            GUI.EndGroup();
            GUI.BeginGroup(new Rect(0, tab, position.width, position.height));

            // Thanh công cụ vẽ sau sân khấu để luôn thao tác được, kể cả lúc tạm dừng.
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            int stage = EditorGUILayout.Popup(_stageIndex, Stages, EditorStyles.toolbarPopup, GUILayout.Width(160));
            bool outro = GUILayout.Toggle(_outro, "Sau trận", EditorStyles.toolbarButton, GUILayout.Width(70));
            if (stage != _stageIndex || outro != _outro) { _stageIndex = stage; _outro = outro; LoadGraph(); }
            int node = EditorGUILayout.Popup(Math.Max(0, _nodeIndex), _nodes, EditorStyles.toolbarPopup, GUILayout.MinWidth(130));
            if (node != _nodeIndex) StartAt(_nodes[node]);
            if (GUILayout.Button("Morbida", EditorStyles.toolbarButton, GUILayout.Width(75)))
            {
                _stageIndex = 1; _outro = false; LoadGraph("s2_1");
            }
            if (GUILayout.Button("Chạy lại", EditorStyles.toolbarButton, GUILayout.Width(80))) StartAt(_nodes[Math.Max(0, _nodeIndex)]);
            _paused = GUILayout.Toggle(_paused, "Tạm dừng", EditorStyles.toolbarButton, GUILayout.Width(85));
            GUILayout.FlexibleSpace();
            GUILayout.Label("Xem thử không phát âm thanh", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            if (Event.current.type == EventType.KeyDown)
            {
                if (Event.current.keyCode == KeyCode.Space || Event.current.keyCode == KeyCode.Return) { Advance(); Event.current.Use(); }
                else if (Event.current.keyCode == KeyCode.Escape) { _paused = !_paused; Event.current.Use(); }
                else if (Event.current.keyCode == KeyCode.Alpha1) { Choose(0); Event.current.Use(); }
                else if (Event.current.keyCode == KeyCode.Alpha2 && !_runner.IsFinished && _runner.Current.Choices.Count > 1) { Choose(1); Event.current.Use(); }
            }
        }
    }
}
