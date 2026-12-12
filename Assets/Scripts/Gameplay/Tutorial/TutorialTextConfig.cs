using UnityEngine;

namespace EachOneCoin.Gameplay.Tutorial
{
    [CreateAssetMenu(menuName = "EachOneCoin/Tutorial/Text Config", fileName = "TutorialTextConfig")]
    public sealed class TutorialTextConfig : ScriptableObject
    {
        [Header("开场和完成")]
        [TextArea(3, 8)] public string introduction = "【世界观介绍·占位文案】\n\n在这片土地上，用你的颜色开辟道路，收集金币，争夺胜利。";
        public string startButton = "开始教程";
        [TextArea(2, 6)] public string completion = "第一页已写完！\n\n记住金光落在哪里，给下一次冲刺留点体力。\n下一页，试试折页广场。";
        public string returnButton = "返回主菜单";
        public string targetName = "练习目标";

        [Header("步骤提示（{control} 会替换为当前设备操作）")]
        [TextArea(2, 4)] public string movement = "苏醒  ·  {control}，沿双箭头向上走到窄道入口。";
        [TextArea(2, 4)] public string paint = "落墨  ·  沿窄道向上走到拼贴格。紧挨连通领地，经过就能上色。";
        [TextArea(2, 4)] public string delayedPaint = "断墨  ·  身后的路被染断了！向上走一格，在窄道出口停留 {seconds} 秒。";
        [TextArea(2, 4)] public string warning = "金光  ·  看上方金矿和小地图，闪光处即将落下金币！";
        [TextArea(2, 4)] public string pickup = "拾金  ·  走到金币下方，等地面变成自己的颜色，拿到一枚。";
        [TextArea(2, 4)] public string sprint = "疾行  ·  矿点右侧有一排蓝色路标。沿横廊{control}向右冲刺 {distance} 格。";
        [TextArea(2, 4)] public string recovery = "回气  ·  松开冲刺，等体力恢复，走到横廊右端的转角。";
        [TextArea(2, 4)] public string attack = "轻击  ·  靠近下方练习目标，{control}，趁蓄力未满挥出，推开对方。";
        [TextArea(2, 4)] public string chargedAttack = "蓄力  ·  等目标归位，{control}，蓄满再出手，造成伤害并击飞！";
        [TextArea(2, 4)] public string fork = "抉择  ·  顺着双箭头向下走到岔路中央的圆形纸印。";
        [TextArea(2, 4)] public string route = "终点  ·  向左穿过缺口间的窄桥，或从下方宽路绕行，抵达十字拼贴中央。";

        [Header("设备操作提示（{keys} 或 {key} 会替换为当前按键）")]
        public string keyboardMovement = "使用 {keys}";
        public string gamepadMovement = "推动左摇杆";
        public string touchMovement = "拖动左侧摇杆";
        public string keyboardAttack = "按住{key}瞄准后松开";
        public string gamepadAttack = "按住{key}瞄准后松开";
        public string touchAttack = "拖动并释放攻击摇杆";
        public string keyboardSprint = "按住{key}";
        public string gamepadSprint = "按住{key}";
        public string touchSprint = "按住冲刺键";
    }
}
