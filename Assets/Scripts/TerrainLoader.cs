using System.Collections.Generic;
using System.Linq;
using DefaultNamespace;
using UnityEditor;
using UnityEngine;

public class TerrainLoader : MonoBehaviour
{
    [SerializeField] private Chunk chunkPrefab;
    [SerializeField] private int renderDistance = 5;
    [SerializeField] private Transform centerPoint;

    private readonly Dictionary<ChunkData, Chunk> _loadedTerrain = new Dictionary<ChunkData, Chunk>();

    private void Update()
    {
        ChunkData currentChunk = ChunkData.FromWorldPosition(centerPoint.position);

        List<ChunkData> dirtyChunks = new List<ChunkData>();
        foreach (ChunkData data in _loadedTerrain.Keys)
        {
            int dist = currentChunk.DistanceTo(data);
            if (dist <= renderDistance + 1) continue;

            dirtyChunks.Add(data);
            break;
        }

        foreach (ChunkData dirtyChunk in dirtyChunks)
        {
            UnloadChunk(dirtyChunk);
        }

        for (int i = -renderDistance; i < renderDistance; i++)
        {
            for (int j = -renderDistance; j < renderDistance; j++)
            {
                ChunkData testChunk = new ChunkData(currentChunk.IdX + i, currentChunk.IdY + j);
                if (currentChunk.DistanceTo(testChunk) <= renderDistance)
                {
                    if (LoadChunk(testChunk))
                    {
                        break;
                    }
                }
            }
        }
    }

    private bool LoadChunk(ChunkData chunkData)
    {
        if (_loadedTerrain.ContainsKey(chunkData)) return false;

        Chunk newChunk = Instantiate(chunkPrefab);
        newChunk.Data = chunkData;
        _loadedTerrain[chunkData] = newChunk;
        return true;
    }

    private void UnloadChunk(ChunkData chunkData)
    {
        if (!_loadedTerrain.ContainsKey(chunkData)) return;

        Chunk chunkToDestroy = _loadedTerrain[chunkData];
        _loadedTerrain.Remove(chunkData);
        Destroy(chunkToDestroy.gameObject);
    }
}