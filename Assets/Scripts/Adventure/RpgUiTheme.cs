using UnityEngine;

namespace StepQuest.Adventure
{
    [CreateAssetMenu(menuName = "StepQuest/UI/RPG theme")]
    public sealed class RpgUiTheme : ScriptableObject
    {
        public Color ink = new Color32(43, 27, 20, 255);
        public Color window = new Color32(99, 73, 52, 255);
        public Color surface = new Color32(79, 57, 41, 255);
        public Color inset = new Color32(61, 44, 33, 255);
        public Color edge = new Color32(197, 141, 59, 255);
        public Color gold = new Color32(255, 213, 131, 255);
        public Color light = new Color32(255, 242, 210, 255);
        public Color muted = new Color32(231, 209, 170, 255);
        public Color accent = new Color32(237, 185, 78, 255);
        public Color secondary = new Color32(137, 80, 49, 255);
        public Color selection = new Color32(52, 100, 125, 255);
        public Color parchment = new Color32(232, 206, 156, 255);
        public Color parchmentShade = new Color32(200, 167, 117, 255);
        public Color warning = new Color32(255, 193, 145, 255);
        public Color health = new Color32(166, 210, 131, 255);
        public Color hostile = new Color32(242, 161, 154, 255);
        public Color energy = new Color32(167, 226, 236, 255);
        public Font pixelFont;
        public Shader pixelFontShader;
        public Sprite copperIcon;
        public Sprite handIcon, helmIcon, chestIcon, footIcon;
        [Tooltip("Logical dimensions use a 480-pixel-wide portrait layout.")]
        public float titleSize = 34;
        public float headingSize = 28;
        public float buttonSize = 24;
        public float buildingLabelSize = 26;
        public float valueSize = 30;
        public float bodySize = 24;
        public float secondarySize = 21;
        public float spacing = 8;
    }
}
