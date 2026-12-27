using UnityEngine;
using UnityEngine.AI;

namespace Holygrail
{
    public sealed class StationNavMesh : MonoBehaviour
    {
        [SerializeField] private NavMeshData mData;
        [SerializeField] private Vector3[] mCoverPoints = System.Array.Empty<Vector3>();
        internal Vector3[] CoverPoints => mCoverPoints;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            foreach (var point in mCoverPoints)
            {
                Gizmos.DrawWireSphere(point + Vector3.up * 0.4f, 0.4f);
                Gizmos.DrawLine(point, point + Vector3.up * 1.9f);
            }
        }

        private NavMeshDataInstance mInstance;

        public void Configure(NavMeshData data) => mData = data;

        private void OnEnable()
        {
            if (mData != null)
            {
                mInstance = NavMesh.AddNavMeshData(mData);
            }
        }

        private void OnDisable()
        {
            if (mInstance.valid)
            {
                mInstance.Remove();
            }
        }
    }
}
