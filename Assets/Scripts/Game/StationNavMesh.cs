using UnityEngine;
using UnityEngine.AI;

namespace Holygrail
{
    public sealed class StationNavMesh : MonoBehaviour
    {
        [SerializeField] private NavMeshData mData;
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
