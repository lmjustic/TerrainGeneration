using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class NoiseAlgorithm
{
    // variables used in Perlin's original algorithm at their original sizes
    public const int PERM_SIZE = 256;
    public const int DIMENSIONS = 3;
    public int[] permutation = new int[PERM_SIZE + PERM_SIZE + 2];
    public float[] randomArray = new float[(PERM_SIZE + PERM_SIZE + 2) * DIMENSIONS];

    // terrain chunk related variables
    public int width;
    public int depth;

    public void InitializeNoise(int w, int d, int seed)
    {
        width = w;
        depth = d;
        Random.InitState(seed);

        // since we know sizes now, create perlin arrays
        perlinCreateArrays();
    }


    // creating the random permutation and noise arrays
    // a step that many of the perlin alg copies seem to lack
    private void perlinCreateArrays()
    {
        float s;
        Vector3 tmp;
        float[] v = new float[DIMENSIONS];
        int i;
        int j;
        int k;

        // create an array of random gradient vectors uniformly on the unit sphere
        for (i = 0; i < PERM_SIZE; i++)
        {
            do
            {
                for (j = 0; j < DIMENSIONS; j++)
                {
                    v[j] = (float)((Random.Range(0, Int32.MaxValue) % (PERM_SIZE + PERM_SIZE)) - PERM_SIZE) / PERM_SIZE;
                }

                tmp = new Vector3(v[0], v[1], v[2]);
                s = Vector3.Dot(tmp, tmp);
            } while (s > 1.0);

            s = Mathf.Sqrt(s);
            int row = i * DIMENSIONS;
            for (j = 0; j < DIMENSIONS; j++)
            {
                randomArray[row + j] = v[j] / s;
            }
        }

        // create a pseudorandom permutation of [1 .. PERM_SIZE]
        for (i = 0; i < PERM_SIZE; i++)
        {
            permutation[i] = i;
        }

        for (i = PERM_SIZE; i > 0; i -= 2)
        {
            permutation[i] = i;
            k = permutation[i];
            j = Random.Range(0, Int32.MaxValue) % PERM_SIZE;
            permutation[i] = permutation[j];
            permutation[j] = k;
        }

        // extend arrays to allow for faster indexing
        for (i = 0; i < PERM_SIZE + 2; i++)
        {
            permutation[PERM_SIZE + i] = permutation[i];
            int permRow = (PERM_SIZE + i) * DIMENSIONS;
            int row = i * DIMENSIONS;
            for (j = 0; j < DIMENSIONS; j++)
            {
                randomArray[permRow + j] = randomArray[row + j];
            }
        }
    }
}