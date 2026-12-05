using System.IO;
using UnityEngine;

namespace ForgottenKhan
{
    internal sealed class VertexMotionMesh
    {
        private readonly Vector3[] vertices;
        private readonly Vector3[][][] frames;
        private readonly float[] durations;

        public Mesh Mesh { get; }

        public VertexMotionMesh(TextAsset data,string name)
        {
            using var reader=new BinaryReader(new MemoryStream(data.bytes));
            int vertexCount=reader.ReadInt32();
            int surfaceCount=reader.ReadInt32();
            int motionCount=reader.ReadInt32();
            vertices=new Vector3[vertexCount];
            var uv=new Vector2[vertexCount];
            for(int i=0;i<vertexCount;i++)
            {
                vertices[i]=ReadVertex(reader);
                uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
            }

            Mesh=new Mesh{name=name,vertices=vertices,uv=uv,subMeshCount=surfaceCount};
            Mesh.MarkDynamic();
            for(int surface=0;surface<surfaceCount;surface++)
            {
                var indices=new int[reader.ReadInt32()];
                for(int i=0;i<indices.Length;i++)indices[i]=reader.ReadInt32();
                Mesh.SetTriangles(indices,surface);
            }

            durations=new float[motionCount];
            frames=new Vector3[motionCount][][];
            for(int clip=0;clip<motionCount;clip++)
            {
                int frameCount=reader.ReadInt32();
                durations[clip]=reader.ReadSingle();
                var poses=frames[clip]=new Vector3[frameCount][];
                for(int frame=0;frame<frameCount;frame++)
                {
                    var pose=poses[frame]=new Vector3[vertexCount];
                    for(int i=0;i<pose.Length;i++)pose[i]=ReadVertex(reader);
                }
            }
            UpdateBoundsAndNormals();
        }

        public float Duration(int clip) => durations[clip];

        public void SetPose(int clip,float progress)
        {
            var motion=frames[clip];
            float sample=Mathf.Clamp01(progress)*(motion.Length-1);
            int first=Mathf.FloorToInt(sample);
            int second=Mathf.Min(first+1,motion.Length-1);
            for(int i=0;i<vertices.Length;i++)
                vertices[i]=Vector3.LerpUnclamped(motion[first][i],motion[second][i],sample-first);
            Mesh.vertices=vertices;
            UpdateBoundsAndNormals();
        }

        private void UpdateBoundsAndNormals()
        {
            Mesh.RecalculateNormals();
            Mesh.RecalculateBounds();
        }

        private static Vector3 ReadVertex(BinaryReader reader) =>
            new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
    }
}
