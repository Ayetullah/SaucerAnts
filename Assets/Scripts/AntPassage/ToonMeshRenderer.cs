using UnityEngine;
using UnityEngine.Rendering;

namespace SaucerAnts
{
    internal static class ToonMeshRenderer
    {
        private static readonly int PoseTintId = Shader.PropertyToID("_PoseTint");

        internal static Color32[] Render(Mesh mesh, Material material, int width, int height, Matrix4x4 projection,
            bool playing, Color[] rowTints = null)
        {
            var descriptor = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24) { msaaSamples = 4 };
            descriptor.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
            RenderTexture target = RenderTexture.GetTemporary(descriptor);
            RenderTexture previous = RenderTexture.active;
            var atlas = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                using var commands = new CommandBuffer { name = "Render Ant Passage models" };
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(true, true, Color.clear);
                commands.SetViewProjectionMatrices(Matrix4x4.Translate(new Vector3(0, 0, -4)), projection);
                if (rowTints == null) commands.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0);
                else
                {
                    var properties = new MaterialPropertyBlock();
                    for (int row = 0; row < rowTints.Length; row++)
                    {
                        // Vertex RGB is already in the project's authoring space.
                        Color tint = rowTints[row];
                        properties.SetVector(PoseTintId, new Vector4(tint.r, tint.g, tint.b, 1));
                        Vector3 offset = new(0, rowTints.Length - row - 1, 0);
                        commands.DrawMesh(mesh, Matrix4x4.Translate(offset), material, 0, 0, properties);
                    }
                }
                Graphics.ExecuteCommandBuffer(commands);

                RenderTexture.active = target;
                atlas.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                Color32[] pixels = atlas.GetPixels32();
                // The multisample resolve blends model color with clear at the silhouette.
                // GUI sprites expect straight alpha when composited over the board.
                if (descriptor.msaaSamples > 1)
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        Color32 pixel = pixels[i];
                        if (pixel.a == 0 || pixel.a == 255) continue;
                        Color straight = (Color)pixel;
                        pixels[i] = new Color(straight.r / straight.a, straight.g / straight.a, straight.b / straight.a, straight.a);
                    }
                return pixels;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (playing)
                {
                    Object.Destroy(atlas);
                    Object.Destroy(mesh);
                }
                else
                {
                    Object.DestroyImmediate(atlas);
                    Object.DestroyImmediate(mesh);
                }
            }
        }
    }
}
