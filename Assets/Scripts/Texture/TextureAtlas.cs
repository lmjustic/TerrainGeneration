using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DefaultNamespace.Texture;
using Unity.VisualScripting;
using UnityEngine;


// NOTE: currently TextureUV isn't being saved outside of the program
// It would need to be saved to be used in a separate program.
public struct TextureUV
{
    public TextureType type;
    public float startX;
    public float startY;
    public float endX;
    public float endY;
}

public class TextureAtlas
{
    private static readonly Dictionary<TextureType, TextureUV> TextureUVs = new();
    public static TextureAtlas instance = new TextureAtlas();

    public TextureUV GetUV(TextureType type)
    {
        return TextureUVs[type];
    }

    public void CreateAtlasComponentData(
        Texture2D[] inputTextures,
        TextureType[] inputLabels,
        Texture2D outputTexture
    )
    {
        // we're going to assume our images are a power of 2 so we just
        // need to get the sqrt of the number of images and round up
        int squareRoot = Mathf.CeilToInt(Mathf.Sqrt(inputTextures.Length));
        int squareRootH = squareRoot;
        int pixelWidth = inputTextures[0].width;
        int pixelHeight = inputTextures[0].height;
        int atlasWidth = squareRoot * pixelWidth;
        int atlasHeight = squareRootH * pixelHeight;

        if (squareRoot * (squareRoot - 1) > inputTextures.Length)
        {
            squareRootH = squareRootH - 1;
            atlasHeight = squareRootH * pixelHeight;
        }

        // allocate space for the atlas and file data
        outputTexture.Reinitialize(atlasWidth, atlasHeight);

        // Put all the images into the image file and write
        // all the texture data to the texture uv map list.
        int x1 = 0;
        int y1 = 0;
        float pWidth = (float)pixelWidth;
        float pHeight = (float)pixelHeight;
        float aWidth = (float)outputTexture.width;
        float aHeight = (float)outputTexture.height;

        for (int i = 0; i < inputTextures.Length; i++)
        {
            float pixelStartX = (x1 * pWidth) / aWidth;
            float pixelStartY = (y1 * pHeight) / aHeight;
            float pixelEndX = ((x1 + 1) * pWidth - 1) / aWidth;
            float pixelEndY = ((y1 + 1) * pHeight - 1) / aHeight;
            TextureType textureType = inputLabels[i];
            TextureUV currentUVInfo = new TextureUV
            {
                type = textureType,
                startX = pixelStartX,
                startY = pixelStartY,
                endX = pixelEndX,
                endY = pixelEndY,
            };
            TextureUVs[textureType] = currentUVInfo;

            outputTexture.SetPixels(
                x1 * pixelWidth,
                y1 * pixelHeight,
                pixelWidth,
                pixelHeight,
                inputTextures[i].GetPixels()
            );

            x1 = (x1 + 1) % squareRoot;
            if (x1 == 0)
            {
                y1++;
            }
        }

        outputTexture.alphaIsTransparency = true;
        outputTexture.Apply();

        Debug.Log(
            TextureUVs.Values
                .Select(it => $"{it.type}({it.startX},{it.startY})")
                .ToSeparatedString(", ")
        );
    }
}