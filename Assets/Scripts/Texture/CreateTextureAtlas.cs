using DefaultNamespace.Texture;
using UnityEngine;

public class CreateTextureAtlas : MonoBehaviour
{
    public Texture2D[] inputTextures;
    public TextureType[] inputLabels;
    public Texture2D outputTexture;

    public void Start()
    {
        TextureAtlas.instance ??= new TextureAtlas();

        TextureAtlas.instance.CreateAtlasComponentData(
            inputTextures,
            inputLabels,
            outputTexture
        );

        Debug.Log("Done with creation of texture atlas.");
    }
}