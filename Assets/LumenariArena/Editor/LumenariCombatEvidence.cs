using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LumenariArena
{
    internal static class LumenariCombatEvidence
    {
        internal static void Capture(Transform player, string name, Vector3 offset, Vector3 focus)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            string folder = LumenariGameplayBuilder.Root + "/Documentation/CombatCaptures";
            Directory.CreateDirectory(folder);
            var camera = new GameObject("Combat Evidence Camera").AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            camera.enabled = false;
            camera.transform.position = player.position + offset;
            camera.transform.LookAt(player.position + focus);
            camera.fieldOfView = 48f;
            var buffer = RenderTexture.GetTemporary(1280, 720, 24);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(buffer.width, buffer.height, TextureFormat.RGB24, false);
            try
            {
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = buffer });
                RenderTexture.active = buffer;
                pixels.ReadPixels(new Rect(0, 0, buffer.width, buffer.height), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(buffer);
                Object.Destroy(pixels);
                Object.Destroy(camera.gameObject);
            }
        }
    }
}
