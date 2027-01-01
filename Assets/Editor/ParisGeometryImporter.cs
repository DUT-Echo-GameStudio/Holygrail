using System.IO;
using System.IO.Compression;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Holygrail.EditorTools
{
    [ScriptedImporter(2, "parisgeo")]
    public sealed class ParisGeometryImporter : ScriptedImporter
    {
        private const int WordsPerVertex = 9;
        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4)
        };

        public override void OnImportAsset(AssetImportContext context)
        {
            using var file = File.OpenRead(context.assetPath);
            using var stream = new GZipStream(file, CompressionMode.Decompress);
            using var reader = new BinaryReader(stream);
            if (reader.ReadUInt32() != 0x31524750) // PGR1
                throw new InvalidDataException("Unknown Paris geometry format.");

            int count = reader.ReadInt32();
            if (count < 1 || count > 10000)
                throw new InvalidDataException("Invalid mesh count.");

            for (int i = 0; i < count; i++)
            {
                var mesh = ReadMesh(reader);
                context.AddObjectToAsset(mesh.name, mesh);
                if (mesh.name == Path.GetFileNameWithoutExtension(context.assetPath))
                    context.SetMainObject(mesh);
            }

            if (stream.ReadByte() != -1)
                throw new InvalidDataException("Unexpected trailing geometry data.");
        }

        private static Mesh ReadMesh(BinaryReader reader)
        {
            string name = reader.ReadString();
            int vertices = reader.ReadInt32();
            int opaque = reader.ReadInt32();
            int glass = reader.ReadInt32();
            if (vertices <= 0 || vertices > ushort.MaxValue || opaque <= 0 || glass < 0 ||
                opaque % 3 != 0 || glass % 3 != 0 || (long)opaque + glass > 3000000)
                throw new InvalidDataException($"Invalid geometry counts in {name}.");

            // Restore interleaved vertex attributes from nine lossless 32-bit streams.
            var buffer = new uint[vertices * WordsPerVertex];
            var words = new uint[vertices];
            for (int channel = 0; channel < WordsPerVertex; channel++)
            {
                var bytes = ReadBlock(reader, vertices * sizeof(uint));
                System.Buffer.BlockCopy(bytes, 0, words, 0, bytes.Length);
                for (int i = 0; i < vertices; i++)
                    buffer[i * WordsPerVertex + channel] = words[i];
            }

            // Each triangle index is a 16-bit delta with separate low and high bytes.
            var indices = new ushort[opaque + glass];
            var deltas = ReadBlock(reader, indices.Length * 2);
            ushort index = 0;
            for (int i = 0; i < indices.Length; i++)
            {
                index = unchecked((ushort)(index + deltas[i] + (deltas[indices.Length + i] << 8)));
                if (index >= vertices)
                    throw new InvalidDataException($"Invalid vertex index in {name}.");
                indices[i] = index;
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertexBufferParams(vertices, Layout);
            mesh.SetVertexBufferData(buffer, 0, 0, buffer.Length);
            mesh.subMeshCount = glass == 0 ? 1 : 2;
            mesh.SetIndices(indices, 0, opaque, MeshTopology.Triangles, 0, false);
            if (glass > 0)
                mesh.SetIndices(indices, opaque, glass, MeshTopology.Triangles, 1, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static byte[] ReadBlock(BinaryReader reader, int size)
        {
            byte[] data = reader.ReadBytes(size);
            if (data.Length != size) throw new EndOfStreamException();
            return data;
        }
    }
}
