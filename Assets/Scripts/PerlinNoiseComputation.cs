using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace DefaultNamespace
{
    public class PerlinNoiseComputation
    {
        public struct PerlinData
        {
            public int Width;
            public int Depth;
            public int Seed;
            public float OffsetX;
            public float OffsetY;
            public float BaseOffsetX;
            public float BaseOffsetY;
            public float Frequency;
            public float Amplitude;
            public int Octaves;
            public float Lacunarity;
            public float Gain;
            public float Scale;
        }

        public static PerlinData GetDefaultData() => new()
        {
            Width = 256,
            Depth = 256,
            Seed = 523,
            OffsetX = 0,
            OffsetY = 0,
            BaseOffsetX = 0,
            BaseOffsetY = 0,
            Frequency = 1.0f,
            Amplitude = 0.5f,
            Octaves = 8,
            Lacunarity = 2.0f,
            Gain = 0.5f,
            Scale = 0.01f,
        };

        // Start is called before the first frame update
        public GraphicsFence ComputePerlinData(
            PerlinData data,
            ComputeShader computeShader,
            ref ComputeBuffer perlinNoiseBuffer
        ) {
            float[] perlinNoiseArray = new float[data.Width * data.Depth];

            // create a height map using perlin noise and fractal brownian motion
            Random.InitState(data.Seed);
            data.BaseOffsetX = Random.Range(0.0f, 0.9999f);
            data.BaseOffsetY = Random.Range(0.0f, 0.9999f);
            NoiseAlgorithm terrainNoise = new NoiseAlgorithm();
            terrainNoise.InitializeNoise(data.Width + 1, data.Depth + 1, data.Seed);

            // set up a gazillion var's for perlin on the gpu
            computeShader.SetFloat("frequency", data.Frequency);
            computeShader.SetFloat("amplitude", data.Amplitude);
            computeShader.SetInt("octaves", data.Octaves);
            computeShader.SetFloat("lacunarity", data.Lacunarity);
            computeShader.SetFloat("gain", data.Gain);
            computeShader.SetFloat("scale", data.Scale);
            computeShader.SetFloat("xOffset", data.BaseOffsetX);
            computeShader.SetFloat("yOffset", data.BaseOffsetY);
            computeShader.SetFloat("zOffset", 0.0f);
            computeShader.SetFloat("cx", data.OffsetX);
            computeShader.SetFloat("cy", data.OffsetY);
            computeShader.SetInt("permSize", NoiseAlgorithm.PERM_SIZE);
            computeShader.SetInt("dimensions", 3);
            computeShader.SetInt("maxWidth", data.Width);

            ComputeBuffer permutationArray = new ComputeBuffer(
                terrainNoise.permutation.Length,
                Marshal.SizeOf(typeof(Single)),
                ComputeBufferType.Default
            );
            permutationArray.SetData(terrainNoise.permutation);
            computeShader.SetBuffer(0, "PermutationArray", permutationArray);

            ComputeBuffer randomArray = new ComputeBuffer(
                terrainNoise.randomArray.Length,
                Marshal.SizeOf(typeof(Single)),
                ComputeBufferType.Default
            );
            randomArray.SetData(terrainNoise.randomArray);
            computeShader.SetBuffer(0, "RandomArray", randomArray);

            perlinNoiseBuffer = new ComputeBuffer(
                perlinNoiseArray.Length,
                Marshal.SizeOf(typeof(Single)),
                ComputeBufferType.Default
            );
            perlinNoiseBuffer.SetData(perlinNoiseArray);
            computeShader.SetBuffer(0, "PerlinNoise", perlinNoiseBuffer);

            // dispatch!
            computeShader.Dispatch(0, data.Width / 8, data.Depth / 8, 1);
            return Graphics.CreateGraphicsFence(
                GraphicsFenceType.CPUSynchronisation,
                SynchronisationStageFlags.ComputeProcessing
            );
        }
    }
}