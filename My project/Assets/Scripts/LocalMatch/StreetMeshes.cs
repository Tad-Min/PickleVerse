// Mục đích tệp: kho lưới của khu phố quanh sân.
// Nhóm chức năng: bối cảnh sân đấu. Lưu dạng nhị phân để tệp nhỏ và mở dự án nhanh.
using UnityEngine;

namespace PickleVerse.LocalMatch
{
    /// <summary>
    /// Holds every mesh of the street environment as sub-assets of one binary file. The project serializes assets as text,
    /// which would triple the size of meshes that carry baked day and night colours per vertex.
    /// </summary>
    [PreferBinarySerialization]
    public sealed class StreetMeshes : ScriptableObject
    {
        public Mesh[] meshes = System.Array.Empty<Mesh>();
    }
}
