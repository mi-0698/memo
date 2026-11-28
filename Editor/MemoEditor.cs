using UnityEngine;
using UnityEditor;
using System;
using System.Text.RegularExpressions;

/// <summary>
/// Memoコンポーネントのカスタムインスペクター
/// 付箋風の見た目でメモを表示・編集できる
/// </summary>
[CustomEditor(typeof(Memo))]
public class MemoEditor : Editor
{
    private SerializedProperty memosProperty;


    // 各メモカラーに対応するRGB値
    private static readonly Color[] MemoColors = new Color[]
    {
        new Color(1.0f, 0.95f, 0.6f),   // Yellow
        new Color(0.7f, 0.85f, 1.0f),   // Blue
        new Color(0.7f, 1.0f, 0.75f),   // Green
        new Color(1.0f, 0.7f, 0.7f),    // Red
        new Color(0.85f, 0.75f, 1.0f),  // Purple
        new Color(1.0f, 0.85f, 0.6f),   // Orange
    };

    private static readonly Color[] MemoDarkColors = new Color[]
    {
        new Color(0.45f, 0.42f, 0.2f),  // Yellow (dark)
        new Color(0.25f, 0.35f, 0.5f),  // Blue (dark)
        new Color(0.25f, 0.45f, 0.28f), // Green (dark)
        new Color(0.5f, 0.25f, 0.25f),  // Red (dark)
        new Color(0.35f, 0.28f, 0.5f),  // Purple (dark)
        new Color(0.5f, 0.38f, 0.2f),   // Orange (dark)
    };

    private static readonly string[] ColorLabels = new string[]
    {
        "🟡 黄色", "🔵 青色", "🟢 緑色", "🔴 赤色", "🟣 紫色", "🟠 橙色"
    };

    private static readonly string[] PriorityLabels = new string[]
    {
        "▽ 低", "○ 通常", "△ 高", "◎ 重要"
    };

    private void OnEnable()
    {
        memosProperty = serializedObject.FindProperty("memos");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var memo = (Memo)target;

        // ===== ヘッダー =====
        DrawHeader(memo);

        EditorGUILayout.Space(4);

        // ===== メモ一覧 =====
        if (memo.memos.Count == 0)
        {
            DrawEmptyState();
        }
        else
        {

            for (int i = 0; i < memo.memos.Count; i++)
            {
                DrawMemoEntry(memo, i);
                if (i < memo.memos.Count - 1)
                    EditorGUILayout.Space(4);
            }

        }

        EditorGUILayout.Space(6);

        // ===== 追加ボタン =====
        DrawAddButton(memo);

        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>
    /// ヘッダー部分を描画
    /// </summary>
    private void DrawHeader(Memo memo)
    {
        var headerRect = EditorGUILayout.BeginVertical();

        // 背景
        var bgColor = EditorGUIUtility.isProSkin
            ? new Color(0.22f, 0.22f, 0.22f)
            : new Color(0.85f, 0.85f, 0.85f);
        EditorGUI.DrawRect(new Rect(headerRect.x, headerRect.y,
            headerRect.width > 0 ? headerRect.width : Screen.width, 42), bgColor);

        EditorGUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(8);

        // アイコンとタイトル
        var titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleLeft
        };

        int unresolvedCount = memo.GetUnresolvedCount();
        string headerText = unresolvedCount > 0
            ? $"📝 メモ ({unresolvedCount}件 未解決)"
            : "📝 メモ";

        EditorGUILayout.LabelField(headerText, titleStyle, GUILayout.Height(26));

        // 全てクリアボタン
        if (memo.memos.Count > 0)
        {
            var clearStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 10,
                fixedHeight = 22
            };
            if (GUILayout.Button("全てクリア", clearStyle))
            {
                if (EditorUtility.DisplayDialog("確認",
                    "全てのメモを削除しますか？", "削除", "キャンセル"))
                {
                    Undo.RecordObject(memo, "Clear All Memos");
                    memo.memos.Clear();
                    EditorUtility.SetDirty(memo);
                }
            }
        }

        GUILayout.Space(8);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);
        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// メモが空の時の表示
    /// </summary>
    private void DrawEmptyState()
    {
        EditorGUILayout.Space(10);

        var style = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
        {
            fontSize = 12,
            wordWrap = true
        };

        EditorGUILayout.LabelField("メモはまだありません", style, GUILayout.Height(30));
        EditorGUILayout.LabelField("下のボタンからメモを追加してください", style, GUILayout.Height(20));

        EditorGUILayout.Space(10);
    }

    /// <summary>
    /// 個別のメモエントリを描画
    /// </summary>
    private void DrawMemoEntry(Memo memo, int index)
    {
        var entry = memo.memos[index];
        int colorIndex = (int)entry.color;
        bool isDark = EditorGUIUtility.isProSkin;

        // メモカラー取得
        Color bgColor = isDark ? MemoDarkColors[colorIndex] : MemoColors[colorIndex];
        Color accentColor = MemoColors[colorIndex];

        // ===== メモカード開始 =====
        var cardRect = EditorGUILayout.BeginVertical();

        // 背景色
        if (Event.current.type == EventType.Repaint)
        {
            float cardWidth = cardRect.width > 0 ? cardRect.width : EditorGUIUtility.currentViewWidth - 20;
            EditorGUI.DrawRect(new Rect(cardRect.x, cardRect.y, cardWidth, cardRect.height), bgColor);

            // 左側のアクセントバー
            EditorGUI.DrawRect(new Rect(cardRect.x, cardRect.y, 4, cardRect.height), accentColor);
        }

        GUILayout.Space(6);

        // ----- タイトル行 -----
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(10);

        // 解決済みチェックボックス
        EditorGUI.BeginChangeCheck();
        bool newResolved = EditorGUILayout.Toggle(entry.isResolved, GUILayout.Width(16));
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(memo, "Toggle Memo Resolved");
            entry.isResolved = newResolved;
            entry.updatedDate = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            EditorUtility.SetDirty(memo);
        }

        // タイトル入力
        var titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 12
        };

        if (entry.isResolved)
        {
            titleStyle.fontStyle = FontStyle.Italic;
            titleStyle.normal.textColor = isDark
                ? new Color(0.6f, 0.6f, 0.6f)
                : new Color(0.5f, 0.5f, 0.5f);
        }

        EditorGUI.BeginChangeCheck();
        string newTitle = EditorGUILayout.TextField(entry.title,
            entry.isExpanded ? EditorStyles.textField : titleStyle);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(memo, "Edit Memo Title");
            entry.title = newTitle;
            entry.updatedDate = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            EditorUtility.SetDirty(memo);
        }

        // 優先度表示
        var priorityStyle = new GUIStyle(EditorStyles.miniLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 10,
            fontStyle = FontStyle.Bold
        };

        switch (entry.priority)
        {
            case Memo.MemoPriority.High:
                priorityStyle.normal.textColor = new Color(1.0f, 0.6f, 0.0f);
                break;
            case Memo.MemoPriority.Critical:
                priorityStyle.normal.textColor = new Color(1.0f, 0.2f, 0.2f);
                break;
        }

        if (entry.priority != Memo.MemoPriority.Normal &&
            entry.priority != Memo.MemoPriority.Low)
        {
            EditorGUILayout.LabelField(PriorityLabels[(int)entry.priority],
                priorityStyle, GUILayout.Width(50));
        }

        // 展開/折りたたみボタン
        string expandLabel = entry.isExpanded ? "▼" : "▶";
        if (GUILayout.Button(expandLabel, GUILayout.Width(24), GUILayout.Height(18)))
        {
            Undo.RecordObject(memo, "Toggle Memo Expand");
            entry.isExpanded = !entry.isExpanded;
            EditorUtility.SetDirty(memo);
        }

        // 削除ボタン
        var deleteStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 12,
            fontStyle = FontStyle.Bold,
            fixedWidth = 22,
            fixedHeight = 18
        };
        if (GUILayout.Button("×", deleteStyle))
        {
            if (EditorUtility.DisplayDialog("確認",
                $"「{entry.title}」を削除しますか？", "削除", "キャンセル"))
            {
                Undo.RecordObject(memo, "Delete Memo");
                memo.RemoveMemo(index);
                EditorUtility.SetDirty(memo);
                GUIUtility.ExitGUI();
            }
        }

        GUILayout.Space(6);
        EditorGUILayout.EndHorizontal();

        // ----- 展開時の詳細エリア -----
        if (entry.isExpanded)
        {
            GUILayout.Space(4);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(32);
            EditorGUILayout.BeginVertical();

            // 内容テキストエリア
            EditorGUI.BeginChangeCheck();
            var textStyle = new GUIStyle(EditorStyles.textArea)
            {
                wordWrap = true,
                fontSize = 11
            };
            // 内容に応じて高さを自動調整（最小4行分）
            float lineHeight = textStyle.lineHeight > 0 ? textStyle.lineHeight : 13f;
            float minHeight = lineHeight * 4 + textStyle.padding.top + textStyle.padding.bottom;
            float contentHeight = textStyle.CalcHeight(
                new GUIContent(entry.content), EditorGUIUtility.currentViewWidth - 60);
            float textAreaHeight = Mathf.Max(minHeight, contentHeight + 4);
            string newContent = EditorGUILayout.TextArea(entry.content, textStyle,
                GUILayout.Height(textAreaHeight));
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(memo, "Edit Memo Content");
                entry.content = newContent;
                entry.updatedDate = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
                EditorUtility.SetDirty(memo);
            }

            EditorGUILayout.Space(4);

            // カラー選択
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("色:", GUILayout.Width(35));
            EditorGUI.BeginChangeCheck();
            int newColor = EditorGUILayout.Popup((int)entry.color, ColorLabels);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(memo, "Change Memo Color");
                entry.color = (Memo.MemoColor)newColor;
                entry.updatedDate = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
                EditorUtility.SetDirty(memo);
            }
            EditorGUILayout.EndHorizontal();

            // 優先度選択
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("優先度:", GUILayout.Width(35));
            EditorGUI.BeginChangeCheck();
            int newPriority = EditorGUILayout.Popup((int)entry.priority, PriorityLabels);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(memo, "Change Memo Priority");
                entry.priority = (Memo.MemoPriority)newPriority;
                entry.updatedDate = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
                EditorUtility.SetDirty(memo);
            }
            EditorGUILayout.EndHorizontal();

            // Transform記録ボタン
            EditorGUILayout.Space(2);
            var transformBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 11,
                fixedHeight = 24
            };
            if (GUILayout.Button("📐 Transform記録", transformBtnStyle))
            {
                Undo.RecordObject(memo, "Record Transform");
                Transform t = memo.transform;
                Vector3 pos = t.localPosition;
                Vector3 scl = t.localScale;
                // Inspectorと同じ角度値（マイナス含む）を取得
                var so = new SerializedObject(t);
                so.Update();
                Vector3 rot = so.FindProperty("m_LocalEulerAnglesHint").vector3Value;
                string transformText =
                    $"--- Transform ({DateTime.Now:HH:mm:ss}) ---\n" +
                    $"Pos: ({pos.x:F4}, {pos.y:F4}, {pos.z:F4})\n" +
                    $"Rot: ({rot.x:F4}, {rot.y:F4}, {rot.z:F4})\n" +
                    $"Scale: ({scl.x:F4}, {scl.y:F4}, {scl.z:F4})";
                // 既存のTransformブロックがあれば置換、なければ追記
                string pattern = @"--- Transform \(.*?\) ---\nPos: \(.*?\)\nRot: \(.*?\)\nScale: \(.*?\)";
                if (Regex.IsMatch(entry.content ?? "", pattern, RegexOptions.Singleline))
                    entry.content = Regex.Replace(entry.content, pattern, transformText, RegexOptions.Singleline);
                else if (!string.IsNullOrEmpty(entry.content))
                    entry.content += "\n\n" + transformText;
                else
                    entry.content = transformText;
                entry.updatedDate = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
                EditorUtility.SetDirty(memo);
            }

            // 日時情報
            EditorGUILayout.Space(2);
            var dateStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontSize = 9,
                normal = { textColor = isDark
                    ? new Color(0.55f, 0.55f, 0.55f)
                    : new Color(0.4f, 0.4f, 0.4f) }
            };

            EditorGUILayout.LabelField($"作成: {entry.createdDate}  |  更新: {entry.updatedDate}", dateStyle);

            EditorGUILayout.EndVertical();
            GUILayout.Space(6);
            EditorGUILayout.EndHorizontal();
        }
        else if (!string.IsNullOrEmpty(entry.content))
        {
            // 折りたたみ時はプレビューを表示
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(32);

            var previewStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                wordWrap = false,
                fontSize = 10,
                normal = { textColor = isDark
                    ? new Color(0.6f, 0.6f, 0.6f)
                    : new Color(0.45f, 0.45f, 0.45f) }
            };

            // 最初の1行だけプレビュー表示
            string preview = entry.content;
            int newlineIndex = preview.IndexOf('\n');
            if (newlineIndex > 0) preview = preview.Substring(0, newlineIndex) + " ...";
            if (preview.Length > 60) preview = preview.Substring(0, 60) + "...";

            EditorGUILayout.LabelField(preview, previewStyle);

            GUILayout.Space(6);
            EditorGUILayout.EndHorizontal();
        }

        GUILayout.Space(6);
        EditorGUILayout.EndVertical();
    }

    /// <summary>
    /// メモ追加ボタンを描画
    /// </summary>
    private void DrawAddButton(Memo memo)
    {
        var buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            fixedHeight = 32
        };

        if (GUILayout.Button("＋ メモを追加", buttonStyle))
        {
            Undo.RecordObject(memo, "Add Memo");
            var entry = memo.AddMemo();
            EditorUtility.SetDirty(memo);
        }
    }
}
