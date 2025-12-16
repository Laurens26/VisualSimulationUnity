using UnityEngine;

[RequireComponent(typeof(Camera))]
public class PhysicalCameraSimulator : MonoBehaviour
{
    public static PhysicalCameraSimulator Instance { get; private set; }
    [Header("Target Output Resolution")]
    public int finalWidth = 1920;
    public int finalHeight = 1080;

    [Header("Distortion Shader")]
    public Material barrelMaterial;

    // Camera intrinsics
    [Range(-3f, 3f)] public float fx = 1.0f;   
    [Range(-3f, 3f)] public float fy = 1.0f;
    [Range(0f, 1920)] public int cx = 960;    // 960 = 1920 / 2 
    [Range(0f, 1080)] public int cy = 540;    // 540 = 1080 / 2 
    [Range(-1f, 1f)] public float k1 = 0.0f;
    [Range(-1f, 1f)] public float k2 = 0.0f;
    [Range(-1f, 1f)] public float k3 = 0.0f;
    [Range(-1f, 1f)] public float k4 = 0.0f;

    [Header("Extra RenderTexture Margin")]
    [Tooltip("Extra area to prevent black borders from barrel distortion (e.g., 0.165 = 16.5%)")]
    public float distortionMargin = 0.3f;

    [Header("Display Settings")]
    [Tooltip("Target display index (0 = Display 1, 1 = Display 2, etc.)")]
    public int targetDisplay = 0;

    private Camera cam;

    void Awake()
    {
        Instance = this;   // Allow global access
        cam = GetComponent<Camera>();

        // Ensure physical camera properties are used
        if (!cam.usePhysicalProperties)
        {
            cam.usePhysicalProperties = true;
            Debug.LogWarning($"Camera {name} was not using physical properties. Enabling it automatically.");
        }

        // Assign target display
        cam.targetDisplay = targetDisplay;

        // Activate display if needed
        if (Display.displays.Length > targetDisplay && targetDisplay > 0)
        {
            Display.displays[targetDisplay].Activate();
        }

        Debug.Log($"Camera {name} properties: FocalLength={cam.focalLength}mm, SensorSize={cam.sensorSize.x}x{cam.sensorSize.y}mm, TargetDisplay={targetDisplay + 1}");
    }

    void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        // Step 1: Create large temporary render texture
        int largeWidth = Mathf.CeilToInt(finalWidth * (1f + distortionMargin));
        int largeHeight = Mathf.CeilToInt(finalHeight * (1f + distortionMargin));
        RenderTexture largeRT = RenderTexture.GetTemporary(largeWidth, largeHeight, 24, RenderTextureFormat.ARGB32);

        // Copy original camera image to large RT
        Graphics.Blit(src, largeRT);

        // Step 2: Apply barrel distortion
        RenderTexture distortedRT = largeRT;
        if (barrelMaterial != null)
        {
            RenderTexture tempDistorted = RenderTexture.GetTemporary(largeWidth, largeHeight, 0, RenderTextureFormat.ARGB32);
            barrelMaterial.SetFloat("_K1", k1);
            barrelMaterial.SetFloat("_K2", k2);
            barrelMaterial.SetFloat("_K3", k3);
            barrelMaterial.SetFloat("_K4", k4);
            barrelMaterial.SetFloat("_Fx", fx);
            barrelMaterial.SetFloat("_Fy", fy);
            barrelMaterial.SetFloat("_Cx", cx);
            barrelMaterial.SetFloat("_Cy", cy);
            Graphics.Blit(largeRT, tempDistorted, barrelMaterial);
            distortedRT = tempDistorted;
        }
        else
        {
            distortedRT = largeRT;
        }

        // Step 3: Crop center to final resolution
        RenderTexture finalRT = RenderTexture.GetTemporary(finalWidth, finalHeight, 0, RenderTextureFormat.ARGB32);
        int startX = (distortedRT.width - finalWidth) / 2;
        int startY = (distortedRT.height - finalHeight) / 2;

        Graphics.CopyTexture(distortedRT, 0, 0, startX, startY, finalWidth, finalHeight, finalRT, 0, 0, 0, 0);

        // Step 4: Output final image to screen
        Graphics.Blit(finalRT, dest);

        // Release temporary textures
        RenderTexture.ReleaseTemporary(largeRT);
        if (distortedRT != largeRT) RenderTexture.ReleaseTemporary(distortedRT);
        RenderTexture.ReleaseTemporary(finalRT);
    }
}
