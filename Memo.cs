using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// GameObjectにメモを追加できるコンポーネント
/// Add Component メニューから「Mitsuki/メモ」で追加可能
/// IEditorOnly実装により、VRChatアップロード時に自動除去される
/// </summary>
[AddComponentMenu("Mitsuki/Tools/メモ (Memo)")]
[DisallowMultipleComponent]
public class Memo : MonoBehaviour, VRC.SDKBase.IEditorOnly
{
    [Serializable]
    public class MemoEntry
    {
        public string title = "新しいメモ";
        [TextArea(3, 10)]
        public string content = "";
        public MemoColor color = MemoColor.Yellow;
        public MemoPriority priority = MemoPriority.Normal;
        public string createdDate = "";
        public string updatedDate = "";
        public bool isResolved = false;
        public bool isExpanded = true;

        public MemoEntry()
        {
            createdDate = DateTime.Now.ToString("yyyy/MM/dd HH:mm");
            updatedDate = createdDate;
        }
    }

    public enum MemoColor
    {
        Yellow,
        Blue,
        Green,
        Red,
        Purple,
        Orange
    }

    public enum MemoPriority
    {
        Low,
        Normal,
        High,
        Critical
    }

    [SerializeField]
    public List<MemoEntry> memos = new List<MemoEntry>();

    /// <summary>
    /// 新しいメモを追加する
    /// </summary>
    public MemoEntry AddMemo(string title = "新しいメモ", string content = "")
    {
        var entry = new MemoEntry
        {
            title = title,
            content = content
        };
        memos.Add(entry);
        return entry;
    }

    /// <summary>
    /// メモを削除する
    /// </summary>
    public void RemoveMemo(int index)
    {
        if (index >= 0 && index < memos.Count)
        {
            memos.RemoveAt(index);
        }
    }

    /// <summary>
    /// 未解決のメモ数を取得
    /// </summary>
    public int GetUnresolvedCount()
    {
        int count = 0;
        foreach (var memo in memos)
        {
            if (!memo.isResolved) count++;
        }
        return count;
    }
}
