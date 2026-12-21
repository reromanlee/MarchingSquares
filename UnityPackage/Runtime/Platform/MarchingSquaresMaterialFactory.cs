using UnityEngine;
using UnityEngine.Rendering;

namespace reromanlee.MarchingSquares.Platform
{
    /// <summary>
    /// Creates render-pipeline-agnostic vertex-color materials and handles deterministic Edit/Play Mode resource disposal.
    /// </summary>
    public static class MarchingSquaresMaterialFactory
    {
        private const string DefaultShaderName = "Sprites/Default";
        private static Material _sharedDefaultMaterial;

        /// <summary>
        /// True when running on a headless graphics device where GPU shaders and materials are unavailable.
        /// </summary>
        public static bool IsHeadless
        {
            get
            {
                return SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
            }
        }

        /// <summary>
        /// Returns a newly allocated RP-agnostic vertex-color material, or null on headless dedicated servers.
        /// Caller owns the returned material and must release it with <see cref="DestroyResource"/>.
        /// </summary>
        public static Material CreateVertexColorMaterial(string materialName = "MarchingSquaresVertexColor")
        {
            if (IsHeadless)
            {
                return null;
            }

            Shader shader = Shader.Find(DefaultShaderName);
            if (shader == null)
            {
                return null;
            }

            Material material = new Material(shader);
            material.name = materialName;
            if (!Application.isPlaying)
            {
                material.hideFlags = HideFlags.HideAndDontSave;
            }

            return material;
        }

        /// <summary>
        /// Returns a lazily cached shared default vertex-color material reset safely on Domain Reload disabled runs.
        /// </summary>
        public static Material GetSharedVertexColorMaterial()
        {
            if (IsHeadless)
            {
                return null;
            }

            if (_sharedDefaultMaterial == null)
            {
                _sharedDefaultMaterial = CreateVertexColorMaterial("MarchingSquaresSharedDefault");
                if (_sharedDefaultMaterial != null)
                {
                    _sharedDefaultMaterial.hideFlags = HideFlags.HideAndDontSave;
                }
            }

            return _sharedDefaultMaterial;
        }

        /// <summary>
        /// Creates a dynamic Unity mesh configured for repeated zero-alloc uploads with Edit Mode hide-flag hygiene.
        /// </summary>
        public static Mesh CreateDynamicMesh(string meshName)
        {
            Mesh mesh = new Mesh();
            mesh.name = meshName;
            mesh.MarkDynamic();
            if (!Application.isPlaying)
            {
                mesh.hideFlags = HideFlags.HideAndDontSave;
            }

            return mesh;
        }

        /// <summary>
        /// Deterministically destroys a runtime-created Unity resource across both Play Mode and Edit Mode.
        /// </summary>
        public static void DestroyResource(Object resource)
        {
            if (resource == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(resource);
            }
            else
            {
                Object.DestroyImmediate(resource);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            if (_sharedDefaultMaterial != null)
            {
                DestroyResource(_sharedDefaultMaterial);
                _sharedDefaultMaterial = null;
            }
        }
    }
}
