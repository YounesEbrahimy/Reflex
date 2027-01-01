using UnityEngine;

namespace Reflex.Pools
{
    internal static class PoolParent
    {
        private static Transform _root;
        private static Transform _staging;

        public static Transform Root
        {
            get
            {
                if (_root == null)
                {
                    var go = new GameObject("[Reflex Pools]");
                    Object.DontDestroyOnLoad(go);
                    _root = go.transform;
                }

                return _root;
            }
        }

        public static Transform Staging
        {
            get
            {
                if (_staging == null)
                {
                    var go = new GameObject("[Staging]");
                    go.SetActive(false);
                    go.transform.SetParent(Root, worldPositionStays: false);
                    _staging = go.transform;
                }

                return _staging;
            }
        }
    }
}