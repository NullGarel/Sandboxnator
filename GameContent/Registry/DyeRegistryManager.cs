//human reviewed
using Godot;
using NullGarel.Sandboxnator.Registry;
using NullGarel.Util;

namespace NullGarel.Sandboxnator.Item;

/// <summary>
/// Registers the game's dyes. Each entry becomes its own paint bubble item through
/// <see cref="GameRegistries.RegisterDye"/>, with a generated icon.
/// To add a dye, add a line here.
/// </summary>
public class DyeRegistryManager : IRegistryManager
{
    public const string DyeSuffix = "PaintBubble";
    public void Register()
    {
        // Matches the colours of Assets/24pallete.png, left to right.
        RegisterDye("Black", "#000000");
        RegisterDye("Dark Gray", "#404040");
        RegisterDye("Light Gray", "#bfbfbf");
        RegisterDye("White", "#ffffff");
        RegisterDye("Peach", "#ffcc99");
        RegisterDye("Tan", "#c19a6b");
        RegisterDye("Light Brown", "#a47449");
        RegisterDye("Brown", "#9e632f");
        RegisterDye("Dark Brown", "#623412");
        RegisterDye("Maroon", "#77001d");
        RegisterDye("Red", "#ff0000");
        RegisterDye("Red Orange", "#ff4000");
        RegisterDye("Orange", "#ff8000");
        RegisterDye("Yellow", "#ffff00");
        RegisterDye("Lime", "#6ad921");
        RegisterDye("Green", "#00c420");
        RegisterDye("Mint", "#3dfc59");
        RegisterDye("Cyan", "#00c4c4");
        RegisterDye("Blue", "#0066ff");
        RegisterDye("Navy", "#0040a0");
        RegisterDye("Purple", "#770060");
        RegisterDye("Magenta", "#c40060");
        RegisterDye("Pink", "#f73192");
        RegisterDye("Light Pink", "#ff60a0");
    }

    /// <summary>
    /// "Light Gray" becomes the id "LightGrayPaintBubble" and the name "Light Gray Paint Bubble".
    /// </summary>
    private static void RegisterDye(string colorName, string hexColor)
    {
        string id = colorName.Replace(" ", string.Empty) + DyeSuffix;
        GameRegistries.Instance.RegisterDye(id, $"{colorName} Paint Bubble", Color.FromHtml(hexColor));
    }

    /// <summary>
    /// Draws a shaded, outlined ball in the given colour, in the style of the old RGBall icon.
    /// </summary>
    /// 
    /// //TODO: revision note: the sprite looks goofy, I'll adjust the icon generator later
    public static Texture2D GenerateIcon(Color color, int size = 32)
    {
        Image image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        Vector2 center = new(size / 2f, size / 2f);
        float radius = size / 2f - 0.5f;
        float outlineWidth = size / 16f;
        Vector2 lightDirection = new Vector2(-1, -1).Normalized();
        Color outline = color.Darkened(0.6f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 offset = new Vector2(x + 0.5f, y + 0.5f) - center;
                float distance = offset.Length();
                if (distance > radius)
                {
                    image.SetPixel(x, y, Colors.Transparent);
                    continue;
                }

                if (distance > radius - outlineWidth)
                {
                    image.SetPixel(x, y, outline);
                    continue;
                }

                // -1 on the shadowed side, 1 on the lit side.
                float light = offset.Dot(lightDirection) / radius;
                Color shaded = light > 0
                    ? color.Lightened(light * 0.45f)
                    : color.Darkened(-light * 0.35f);
                image.SetPixel(x, y, shaded);
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
