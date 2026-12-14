using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    internal static class TableMenuStyle
    {
        private static Sprite _paper;
        internal static readonly Color Ink = new(.95f,.89f,.78f,1f);
        private static readonly Color Brass = new(.69f,.51f,.33f,.93f);
        private static readonly Color PanelTint = new(.114f,.083f,.065f,.97f);
        private static readonly Color ControlTint = new(.255f,.164f,.100f,.99f);

        internal static void Panel(Image image)
        {
            if (!SigilFinish.Enabled || image == null) return;
            image.sprite = Paper();
            image.type = Image.Type.Sliced;
            image.color = PanelTint;
            Outline(image,Brass * .77f);
        }

        internal static void Controls(GameObject root)
        {
            if (!SigilFinish.Enabled || root == null) return;
            foreach (var button in root.GetComponentsInChildren<Button>(true)) Control(button);
        }

        internal static void Control(Button button,bool primary = false)
        {
            if (!SigilFinish.Enabled || button == null || button.targetGraphic is not Image image) return;
            image.sprite = Paper();
            image.type = Image.Type.Sliced;
            image.color = primary ? new Color(.43f,.287f,.15f) : ControlTint;
            Outline(image,primary ? Brass : Brass*.82f);
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f,.91f,.76f);
            colors.selectedColor = new Color(1f,.85f,.64f);
            colors.pressedColor = new Color(.76f,.63f,.46f);
            colors.disabledColor = new Color(.56f,.54f,.49f);
            button.colors = colors;
            var label = button.GetComponentInChildren<Text>(true);
            if (label == null) return;
            label.color = Ink;
            if (primary) label.fontStyle = FontStyle.Bold;
        }

        internal static void Settings(GameObject root,params Slider[] sliders)
        {
            if (!SigilFinish.Enabled || root == null) return;
            Controls(root);
            foreach (var slider in sliders)
            {
                if (slider == null) continue;
                if (slider.fillRect != null && slider.fillRect.TryGetComponent(out Image fill)) fill.color = Brass;
                if (slider.handleRect != null && slider.handleRect.TryGetComponent(out Image knob)) knob.color = Ink;
            }
        }

        private static void Outline(Image image,Color color)
        {
            var line = image.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            line.effectColor = color;
            line.effectDistance = new Vector2(1f,-1f);
            line.useGraphicAlpha = false;
        }

        private static Sprite Paper()
        {
            if (_paper != null) return _paper;
            const int size = 64;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false) { name = "TableMenuPaper", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size*size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x,size-1-x),Mathf.Min(y,size-1-y));
                    int grain = ((x*499+y*997+(x*y)*67) ^ (x*13+y*31)) & 15;
                    byte shade = (byte)(edge == 0 ? 119 : edge == 1 ? 225 : 221+grain);
                    pixels[x+y*size] = new Color32(shade,shade,shade,255);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            _paper = Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),1f,0,SpriteMeshType.FullRect,new Vector4(5,5,5,5));
            return _paper;
        }
    }
}
