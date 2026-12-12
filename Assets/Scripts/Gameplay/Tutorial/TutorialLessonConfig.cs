using UnityEngine;

namespace EachOneCoin.Gameplay.Tutorial
{
    [CreateAssetMenu(menuName = "EachOneCoin/Tutorial/Lesson Config", fileName = "TutorialLessonConfig")]
    public sealed class TutorialLessonConfig : ScriptableObject
    {
        [Header("落墨 · 按经过顺序填写，第一格为移动目标")]
        public Vector2Int[] paintLane = { new Vector2Int(2, 3), new Vector2Int(2, 4), new Vector2Int(2, 5), new Vector2Int(2, 6) };
        public Vector2Int delayedPad = new Vector2Int(2, 7);
        [Min(0)] public int mineIndex;
        [Header("疾行 · 在长廊内冲刺后，从右侧出口离开")]
        public RectInt sprintLane = new RectInt(6, 9, 8, 3);
        [Min(0.5f)] public float sprintDistance = 3f;
        public Vector2Int sprintStart = new Vector2Int(6, 10);
        public Vector2Int sprintExit = new Vector2Int(13, 10);
        [Header("对练与岔路 · 靶位使用地图的第二出生点")]
        public Vector2Int attackStart = new Vector2Int(13, 9);
        public Vector2Int fork = new Vector2Int(13, 3);
        public Vector2Int finish = new Vector2Int(7, 3);
        [Min(0.1f)] public float targetResetDelay = 0.6f;
    }
}
