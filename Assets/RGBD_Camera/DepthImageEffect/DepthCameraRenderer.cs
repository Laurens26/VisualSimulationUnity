using UnityEngine;
using UnityEditor;

[ExecuteInEditMode] // Execute also in editor not just at simulation runtime
public class DepthCameraRenderer : MonoBehaviour
{
    public Camera depthCamera;
    public Material depthMaterial;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Setup RenderTextures
        depthCamera.depthTextureMode = DepthTextureMode.Depth;  // Also render depth information
    }

    void OnRenderImage(RenderTexture source, RenderTexture dest)
    {
        Graphics.Blit(source, dest, depthMaterial);
    }
}
