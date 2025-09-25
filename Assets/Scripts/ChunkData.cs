using UnityEngine;

namespace DefaultNamespace
{
    public class ChunkData
    {
        public readonly int IdX = 0;
        public readonly int IdY = 0;
        public const int Size = 64;
        public const int Height = 100;

        public ChunkData(int x, int y)
        {
            IdX = x;
            IdY = y;
        }

        public Vector2Int GetWorldPosition()
        {
            return new Vector2Int(IdX * (Size - 1), IdY * (Size - 1));
        }

        public static ChunkData FromWorldPosition(Vector3 position)
        {
            return new ChunkData(
                Mathf.RoundToInt((position.x - Size / 2) / (Size - 1)),
                Mathf.RoundToInt((position.z - Size / 2) / (Size - 1))
            );
        }

        public int DistanceTo(ChunkData other)
        {
            return Mathf.Abs(IdX - other.IdX) + Mathf.Abs(IdY - other.IdY);
        }

        public override string ToString()
        {
            return $"Chunk({IdX}, {IdY})";
        }

        public override int GetHashCode()
        {
            // pairing function
            // https://www.cs.upc.edu/~alvarez/calculabilitat/enumerabilitat.pdf
            int tmp = IdY + (IdX + 1) / 2;
            return IdX + (tmp * tmp);
        }

        public override bool Equals(object obj)
        {
            if (obj is not ChunkData other) return false;
            return IdX == other.IdX && IdY == other.IdY;
        }
    }
}