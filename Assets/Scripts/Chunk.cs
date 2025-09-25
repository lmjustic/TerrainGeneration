using System;
using System.Collections.Generic;
using System.Linq;
using DefaultNamespace.Texture;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace DefaultNamespace
{
    public class Chunk : MonoBehaviour
    {
        public ChunkData Data;

        [SerializeField] private MeshRenderer meshRenderer;
        [SerializeField] private MeshFilter meshFilter;
        [SerializeField] private Material terrainMaterial;

        [SerializeField] private GameObject[] snowProp;
        [SerializeField] private GameObject[] grassProp;
        [SerializeField] private GameObject[] sandProp;

        public ComputeShader computeShader;
        private ComputeBuffer _computeBuffer;
        private GraphicsFence _graphicsFence;

        private bool _isLoaded = false;

        public void Start()
        {
            Vector2Int worldCoordinate = Data.GetWorldPosition();

            UpdateInitialPosition(worldCoordinate);
            ComputePerlinData(worldCoordinate);
        }

        private void Update()
        {
            CheckLoadingFinished();
        }

        private void UpdateInitialPosition(Vector2Int worldCoordinate)
        {
            transform.position = new Vector3(worldCoordinate.x, 0f, worldCoordinate.y);
        }

        private void ComputePerlinData(Vector2Int worldCoordinate)
        {
            PerlinNoiseComputation.PerlinData perlinData = PerlinNoiseComputation.GetDefaultData();
            perlinData.OffsetX = worldCoordinate.x;
            perlinData.OffsetY = worldCoordinate.y;
            perlinData.Width = ChunkData.Size;
            perlinData.Depth = ChunkData.Size;

            PerlinNoiseComputation computation = new PerlinNoiseComputation();
            _graphicsFence = computation.ComputePerlinData(perlinData, computeShader, ref _computeBuffer);
        }

        private void CheckLoadingFinished()
        {
            if (_isLoaded) return;
            if (!_graphicsFence.passed) return;

            _isLoaded = true;

            float[] perlinNoiseArray = new float[ChunkData.Size * ChunkData.Size];
            _computeBuffer.GetData(perlinNoiseArray);

            meshRenderer.material = terrainMaterial;
            meshFilter.sharedMesh = GenerateTerrainMesh(perlinNoiseArray);
            SpawnProps(perlinNoiseArray);
        }

        private void OnDestroy()
        {
            EditorUtility.SetDirty(meshFilter.sharedMesh);
            Destroy(meshFilter.sharedMesh);
        }


        // create a new mesh with
        // perlin noise 
        // without any other features
        // makes a quad and connects it with the next quad
        // uses whatever texture the material is given
        public Mesh GenerateTerrainMesh(float[] perlinNoise)
        {
            const int width = ChunkData.Size;
            const int depth = ChunkData.Size;
            const int height = ChunkData.Height;
            int vertexIndex = 0;
            // create quads to fit uv's to so we can use more than one uv (4 vertices to a quad)
            const int vertexMultiplier = 4;

            Mesh terrainMesh = new Mesh();
            List<Vector3> vert = new List<Vector3>(width * depth * vertexMultiplier);
            List<int> indices = new List<int>(width * depth * 6);
            List<Vector2> uvs = new List<Vector2>(width * depth);

            List<float> heights = new List<float>(4) { 0f, 0f, 0f, 0f };

            for (int x = 0; x < width - 1; x++)
            {
                for (int z = 0; z < depth - 1; z++)
                {
                    // create an array of quads at given noise heights
                    heights[0] = height * perlinNoise[x * ChunkData.Size + z];
                    heights[1] = perlinNoise[x * ChunkData.Size + (z + 1)] * height;
                    heights[2] = perlinNoise[(x + 1) * ChunkData.Size + z] * height;
                    heights[3] = perlinNoise[(x + 1) * ChunkData.Size + (z + 1)] * height;
                    vert.Add(new float3(x, heights[0], z));
                    vert.Add(new float3(x, heights[1], z + 1));
                    vert.Add(new float3(x + 1, heights[2], z));
                    vert.Add(new float3(x + 1, heights[3], z + 1));

                    TextureUV textureUV = GetTextureUVs(
                        heights.Max(),
                        heights.Average(),
                        x,
                        z
                    );

                    // add uv's
                    // remember to give it all 4 sides of the image coords
                    uvs.Add(new Vector2(textureUV.startX, textureUV.startY));
                    uvs.Add(new Vector2(textureUV.startX, textureUV.endY));
                    uvs.Add(new Vector2(textureUV.endX, textureUV.startY));
                    uvs.Add(new Vector2(textureUV.endX, textureUV.endY));

                    // front or top face indices for a quad
                    //0,2,1,0,3,2
                    indices.Add(vertexIndex);
                    indices.Add(vertexIndex + 1);
                    indices.Add(vertexIndex + 2);
                    indices.Add(vertexIndex + 3);
                    indices.Add(vertexIndex + 2);
                    indices.Add(vertexIndex + 1);
                    vertexIndex += vertexMultiplier;
                }
            }

            // set the terrain var's for the mesh
            terrainMesh.vertices = vert.ToArray();
            terrainMesh.triangles = indices.ToArray();
            terrainMesh.SetUVs(0, uvs);

            // reset the mesh
            terrainMesh.RecalculateNormals();
            terrainMesh.RecalculateBounds();

            return terrainMesh;
        }

        private TextureUV GetTextureUVs(float maxHeight, float avgHeight, float x, float y)
        {
            List<TextureType> snowSteepness = new List<TextureType>
            {
                TextureType.Snow,
                TextureType.Snow,
                TextureType.Snow,
                TextureType.Snow,
                TextureType.DirtSnow,
                TextureType.DirtSnow,
            };
            List<TextureType> grassSnowTransition = new List<TextureType>
            {
                TextureType.GrassSnow,
                TextureType.GrassSnow,
                TextureType.GrassSnow,
                TextureType.DirtSnow,
                TextureType.DirtSnow,
                TextureType.DirtPure,
                TextureType.DirtPure,
            };
            List<TextureType> grassSteepness = new List<TextureType>
            {
                TextureType.GrassPure,
                TextureType.Grass80,
                TextureType.Grass60,
                TextureType.Grass50,
                TextureType.Dirt80,
                TextureType.Dirt90,
                TextureType.DirtPure,
                TextureType.DirtPure,
            };
            List<TextureType> sand = new List<TextureType>
            {
                TextureType.Sand,
                TextureType.Sand,
                TextureType.Sand,
                TextureType.DirtPure,
                TextureType.DirtPure,
            };

            float offset = (Mathf.Sin(x / 32f) + Mathf.Sin(y / 32f)) * 8f;
            List<TextureType> activeTextures = (avgHeight + offset) switch
            {
                > 30 => snowSteepness,
                > 25 => grassSnowTransition,
                > -14 => grassSteepness,
                _ => sand
            };

            float smoothnessFactor = 1f;
            float slope = maxHeight - avgHeight;
            float adjustedValue = Mathf.Pow(slope / smoothnessFactor, 2);
            float normalizedValue = adjustedValue / (1 + adjustedValue);

            int i = Mathf.RoundToInt(normalizedValue * (activeTextures.Count - 1));
            return TextureAtlas.instance.GetUV(activeTextures[i]);
        }

        private void SpawnProps(float[] perlinNoiseArray)
        {
            List<int> indices = new List<int>();
            Random.InitState(Data.GetHashCode());
            float numProps = Random.Range(15, 30);
            for (int i = 0; i < numProps; i++)
            {
                indices.Add(Random.Range(0, perlinNoiseArray.Length));
            }

            foreach (int index in indices)
            {
                GameObject[] propList = (perlinNoiseArray[index] * ChunkData.Height) switch
                {
                    > 22 => snowProp,
                    > -12 => grassProp,
                    _ => sandProp
                };

                int propIndex = Random.Range(0, propList.Length);
                GameObject prop = Instantiate(propList[propIndex], transform);
                prop.transform.localPosition = new Vector3(
                    (float)index / ChunkData.Size,
                    perlinNoiseArray[index] * ChunkData.Height,
                    index % ChunkData.Size
                );
                prop.transform.localScale = Vector3.one * 200;
            }
        }
    }
}