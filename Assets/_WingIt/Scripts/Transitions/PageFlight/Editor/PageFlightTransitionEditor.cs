using UnityEditor;
using UnityEngine;

namespace WingIt.Transition
{
    [CustomEditor(typeof(PageFlightTransition))]
    internal sealed class PageFlightTransitionEditor : Editor
    {
        private int frame = 24;
        private bool previewPlaying;
        private double previewStarted;

        private void OnEnable() => EditorApplication.update += UpdatePreview;
        private void OnDisable() => EditorApplication.update -= UpdatePreview;

        public override void OnInspectorGUI()
        {
            var transition = (PageFlightTransition)target;
            serializedObject.Update();
            EditorGUILayout.LabelField("V04 종이비행기 전환", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{transition.FrameCount} 프레임  ·  {transition.FrameRate} FPS  ·  " +
                $"{(float)transition.FrameCount / transition.FrameRate:F2}초", EditorStyles.miniLabel);
            if (transition.FrameCount > 0) DrawPreview(transition);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("씬과 타이틀", EditorStyles.boldLabel);
            Draw("destination", "이동할 씬");
            Draw("titleCanvas", "타이틀 Canvas");
            Draw("startButton", "게임 시작 버튼");
            Draw("introDuration", "타이틀 퇴장 시간");
            Draw("pressDuration", "버튼 눌림 시간");
            Draw("titleLayers", "퇴장 레이어와 방향");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("프레임 재생", EditorStyles.boldLabel);
            Draw("frameRate", "초당 프레임");
            Draw("firstRevealFrame", "게임이 처음 보이는 프레임");
            Draw("frames", "V04 프레임");
            serializedObject.ApplyModifiedProperties();

            using (new EditorGUI.DisabledScope(!Application.isPlaying || PageFlightTransition.IsTransitionRunning))
                if (GUILayout.Button("실제 씬 전환 실행")) transition.Begin();
        }

        private void Draw(string property, string label) =>
            EditorGUILayout.PropertyField(serializedObject.FindProperty(property), new GUIContent(label), true);

        private void DrawPreview(PageFlightTransition transition)
        {
            frame = Mathf.Clamp(frame, 0, transition.FrameCount - 1);
            Rect view = GUILayoutUtility.GetAspectRect(16f / 9);
            if (Event.current.type == EventType.Repaint)
            {
                if (frame >= transition.RevealIndex) DrawChecker(view);
                else EditorGUI.DrawRect(view, new Color(.14f, .13f, .12f));
                Texture2D texture = transition.FrameAt(frame);
                if (texture) GUI.DrawTexture(view, texture, ScaleMode.StretchToFill, true);
            }

            EditorGUI.BeginChangeCheck();
            int selected = EditorGUILayout.IntSlider("프레임", frame + 1, 1, transition.FrameCount) - 1;
            if (EditorGUI.EndChangeCheck())
            {
                previewPlaying = false;
                frame = selected;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("처음")) { previewPlaying = false; frame = 0; }
                if (GUILayout.Button(previewPlaying ? "멈춤" : "미리 재생"))
                {
                    previewPlaying = !previewPlaying;
                    if (previewPlaying)
                    {
                        if (frame == transition.FrameCount - 1) frame = 0;
                        previewStarted = EditorApplication.timeSinceStartup - (double)frame / transition.FrameRate;
                    }
                }
                if (GUILayout.Button("페이지 들림"))
                {
                    previewPlaying = false;
                    frame = transition.RevealIndex;
                }
            }
            EditorGUILayout.LabelField($"{(float)frame / transition.FrameRate:F2}초 · {PhaseLabel(frame + 1, transition)}");
        }

        private static string PhaseLabel(int number, PageFlightTransition transition)
        {
            if (number >= transition.FrameCount) return "전환 종료";
            if (number > transition.RevealIndex) return "페이지 들림 → 오른쪽 이탈";
            if (transition.FrameCount == 48 && transition.RevealIndex == 28)
            {
                if (number <= 5) return "종이비행기 진입";
                if (number <= 17) return "Wing 획 드러남";
                if (number <= 24) return "it!과 궤적 완성";
                return "완성 마크 유지";
            }
            return "로고와 비행 궤적";
        }

        private static void DrawChecker(Rect rect)
        {
            const int tile = 16;
            var dark = new Color(.23f, .24f, .26f);
            var light = new Color(.32f, .34f, .36f);
            for (int y = 0; y < rect.height; y += tile)
            for (int x = 0; x < rect.width; x += tile)
                EditorGUI.DrawRect(new Rect(rect.x + x, rect.y + y,
                    Mathf.Min(tile, rect.width - x), Mathf.Min(tile, rect.height - y)),
                    (x / tile + y / tile) % 2 == 0 ? dark : light);
        }

        private void UpdatePreview()
        {
            if (!previewPlaying || !target) return;
            var transition = (PageFlightTransition)target;
            int next = (int)((EditorApplication.timeSinceStartup - previewStarted) * transition.FrameRate);
            if (next >= transition.FrameCount) previewPlaying = false;
            frame = Mathf.Clamp(next, 0, Mathf.Max(0, transition.FrameCount - 1));
            Repaint();
        }
    }
}

