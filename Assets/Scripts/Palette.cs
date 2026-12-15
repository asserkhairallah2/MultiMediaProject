using UnityEngine;

namespace OrchardCatcher
{
    /// <summary>
    /// Single source of truth for the "Sunny Orchard" color palette.
    /// Every sprite tint, particle burst, background element, and UI screen reads from here.
    /// </summary>
    public static class Palette
    {
        // Environment & Sky
        public static readonly Color SkyTop       = Hex("#5CBDF0");
        public static readonly Color SkyBottom    = Hex("#C5EEFF");
        public static readonly Color CloudWhite   = Hex("#F7FCFF");
        public static readonly Color HillFar      = Hex("#74C36A");
        public static readonly Color HillNear     = Hex("#4DA64A");
        public static readonly Color GrassTop     = Hex("#62BD52");
        public static readonly Color GroundSoil   = Hex("#875A39");

        // Shared Outline, Shadow & Un-tinted Sprite Preserver
        public static readonly Color SpriteNeutral = new Color(1f, 1f, 1f, 1f);
        public static readonly Color OutlineDark   = Hex("#2A1E2C");

        // Player Basket
        public static readonly Color BasketWood   = Hex("#C8803F");
        public static readonly Color BasketDark   = Hex("#995B26");
        public static readonly Color BasketRim    = Hex("#E8AA67");

        // Collectible Fruits
        public static readonly Color AppleRed     = Hex("#E84141");
        public static readonly Color AppleShade   = Hex("#B52830");
        public static readonly Color OrangeCitrus = Hex("#F58F29");
        public static readonly Color OrangeShade  = Hex("#C96814");
        public static readonly Color BananaYellow = Hex("#F9D848");
        public static readonly Color BananaShade  = Hex("#D4AB22");
        public static readonly Color GoldenFruit  = Hex("#FFE352");
        public static readonly Color GoldenGlow   = Hex("#FFA826");
        public static readonly Color LeafGreen    = Hex("#4BB84C");
        public static readonly Color StemBrown    = Hex("#6E4427");
        public static readonly Color SpecularSoft = Hex("#FFF8E8");

        // Hazards (Do Not Collect)
        public static readonly Color BombIron     = Hex("#363A48");
        public static readonly Color BombShade    = Hex("#21242E");
        public static readonly Color BombSpark    = Hex("#FF6A28");
        public static readonly Color RottenPurple = Hex("#8C53A6");
        public static readonly Color RottenGreen  = Hex("#7B9A42");

        // UI & HUD Tokens
        public static readonly Color UiScrim      = new Color(0.16f, 0.12f, 0.17f, 0.76f);
        public static readonly Color UiPanelDark  = Hex("#33231D");
        public static readonly Color UiCardCream  = Hex("#FFF6E3");
        public static readonly Color UiCardBorder = Hex("#D8BA8C");
        public static readonly Color UiAccentGold = Hex("#F5B62E");
        public static readonly Color UiBtnGreen   = Hex("#4CAF50");
        public static readonly Color UiBtnOrange  = Hex("#EB7D28");
        public static readonly Color UiBtnMuted   = Hex("#7C6354");
        public static readonly Color UiTextLight  = Hex("#FFFDF8");
        public static readonly Color UiTextDark   = Hex("#38251C");
        public static readonly Color UiTextMuted  = Hex("#7D6352");
        public static readonly Color HeartRed     = Hex("#EE4858");
        public static readonly Color HeartEmpty   = Hex("#553E42");

        private static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }
    }
}
