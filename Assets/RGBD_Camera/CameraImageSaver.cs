using UnityEngine;
using System.IO;

public static class CameraImageSaver
{
    public static void SaveRenderTexture(RenderTexture rt, string folder, string prefix, int width, int height)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);

        // Backup the currently active RenderTexture
        RenderTexture currentRT = RenderTexture.active;

        // Set the active RenderTexture to the one passed
        RenderTexture.active = rt;

        texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        texture.Apply();

        // Create folder if it doesn't exist
        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        string filePath = Path.Combine(folder, prefix + "_" + Time.frameCount + ".png");
        File.WriteAllBytes(filePath, texture.EncodeToPNG());

        Debug.Log($"Saved image to: {filePath}");

        // Restore previous RenderTexture
        RenderTexture.active = currentRT;

        Object.Destroy(texture);
    }

}
