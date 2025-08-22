using System.Collections;
using System.Collections.Generic;
using System.IO;  // Required for File and Path
using UnityEngine;
using System; // Required for DateTime
using System.Text.RegularExpressions;
using System.Globalization;


public class RGBD_Capture_And_Send : MonoBehaviour
{
    // General camera settings
    public int height = 1080;
    public int width = 1920;
    public float fixedSimulationTime_s = 1.0f;
    public double simulationDuration_s = 10.0; // seconds

    // Define Cameras and RenderTextures for internal processing
    public Camera rgbCamera;
    public Camera depthCamera;
    private RenderTexture rgbRT;
    private RenderTexture depthRT;
    Texture2D rgbTexture;
    Texture2D depthTexture;

    // Settings to save images
    private string saveFolder = "Assets/AV_Simulation_Run1"; // Folder to save depth images

    // Define TCP DataSender
    private TcpDataSender tcpSender;

    // Define Json/Jsonl writers
    private double  startTimestamp;
    private string configJsonPath;
    private StreamWriter configJsonWriter;
    private string groundtruthJsonlPath;
    private StreamWriter groundtruthJsonlWriter;

    // Start is called before the first frame update
    void Start()
    {
        // Get simulation start time
        startTimestamp = Time.timeAsDouble;

        // Force simulation to run in 1-second steps
        Time.fixedDeltaTime = fixedSimulationTime_s;       // simulation tick = 1000ms
        Time.maximumDeltaTime = fixedSimulationTime_s;     // never accumulate more than 1s backlog
        Time.timeScale = 1.0f;            // keep realtime scale
        
        Application.targetFrameRate = 1;  // try to render once per tick
        QualitySettings.vSyncCount = 0;   // disable vsync
        // rgbCamera.enabled = false;      // prevent Unity from rendering automatically every frame:
        // depthCamera.enabled = false;  // prevent Unity from rendering automatically every frame:

        // Allocate RenderTextures once
        rgbRT = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        rgbRT.Create();
        depthRT = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        depthRT.Create();

        // Allocate Texture2Ds once
        rgbTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
        depthTexture = new Texture2D(width, height, TextureFormat.RGB24, false);

        // TCP sender
        tcpSender = (TcpDataSender)FindFirstObjectByType(typeof(TcpDataSender)); // Search for the first GameObject that has this component. Make sure one GameObject has this component
        if (!tcpSender)
            Debug.Log("No TcpDataSender object could be found. Make sure the TcpDataSender script is attached to a GameObject");

        // Ensure save folder exists
        if (!Directory.Exists(saveFolder))
            Directory.CreateDirectory(saveFolder);


        // Init jsonl writers
        if (Directory.Exists(saveFolder))
            // config.json writer
            configJsonPath = Path.Combine(saveFolder, "config.json");   // JSON
        configJsonWriter = new StreamWriter(configJsonPath, false); // false = overwrite mode
        WriteSceneConfigToJson();

        // ground_truth_source.jsonl writer
        groundtruthJsonlPath = Path.Combine(saveFolder, "groundtruth_sources.jsonl");   // JSONL
        groundtruthJsonlWriter = new StreamWriter(groundtruthJsonlPath, false); // false = overwrite mode

    }

    // Update is called once per frame
    void FixedUpdate()
    {
        // Compute relative timestamp in seconds e.g. "0.12345678"
        double relative_timestamp = Time.timeAsDouble - startTimestamp;
        string timestamp = (relative_timestamp).ToString("F16", CultureInfo.InvariantCulture);

        // Send RGB and Depth images via TCP
        CaptureAndSendImages(timestamp);

        // Write ground_truth_source.jsonl
        WriteSpeakerPositionsToJsonl(timestamp);

        if (relative_timestamp >= simulationDuration_s)
        {
            Debug.Log("Simulation duration reached. Quitting...");
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false; // Stop in editor
            #else
            Application.Quit(); // Stop in build
            #endif
            return; // Prevent extra processing
        }

    }

    void CaptureAndSendImages(string timestamp)
    {
        // Capture distorted RGB image from camera rgbCamera 
        rgbCamera.targetTexture = rgbRT;        // Take the texture from here
        rgbCamera.Render();                     // Render the texture manually
        rgbCamera.targetTexture = null;

        // Capture distorted Depth image from camera depthCamera 
        depthCamera.targetTexture = depthRT;    // Take the texture from here
        depthCamera.Render();                   // Render the texture manually
        depthCamera.targetTexture = null;

        // Copy RGB and Depth RenderTextures from from GPU to CPU to be able to send them via TCP
        byte[] rgbBytes = CaptureTexture(rgbRT, rgbTexture);
        byte[] depthBytes = CaptureTexture(depthRT, depthTexture);

        // Sent RGB and Depth images as PNG via TCP
        tcpSender.SendImages(rgbBytes, depthBytes, timestamp);

        // Save depth texture to file when "F" key is pressed
        if (Input.GetKeyDown(KeyCode.F))
        {
            CameraImageSaver.SaveRenderTexture(rgbRT, saveFolder, "RGBCamera", width, height);
            CameraImageSaver.SaveRenderTexture(depthRT, saveFolder, "DepthCamera", width, height);
        }
    }

    byte[] CaptureTexture(RenderTexture rt, Texture2D reusableTex)
    {
        RenderTexture.active = rt;
        reusableTex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        reusableTex.Apply();
        RenderTexture.active = null;

        // Convert to PNG only if needed
        return reusableTex.EncodeToPNG();
    }

    void WriteSpeakerPositionsToJsonl(string timestamp)
    {
        GameObject[] allObjects = (GameObject[])FindObjectsByType(typeof(GameObject), FindObjectsSortMode.None);
        List<SpeakerEntry> speakers = new List<SpeakerEntry>();

        // Filter and sort alphabetically
        Regex speakerRegex = new Regex(@"^Speaker(\d+)$");
        List<GameObject> speakerObjects = new List<GameObject>(
            Array.FindAll(allObjects, obj => speakerRegex.IsMatch(obj.name))
        );
        speakerObjects.Sort((a, b) => string.Compare(a.name, b.name));

        foreach (var obj in speakerObjects)
        {
            // Get speaker ID from its Gameobject name e.g. Speaker1 --> ID 1
            Match match = speakerRegex.Match(obj.name);
            int id = match.Success ? int.Parse(match.Groups[1].Value) : 0; // Default to 0 if no match found

            Vector3 pos = obj.transform.position;

            speakers.Add(new SpeakerEntry
            {
                object_id = id,
                position = new List<float>
                {
                    float.Parse(pos.x.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                    float.Parse(pos.z.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                    float.Parse(pos.y.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) // in Unity y-axis is height
                }
            });

        }

        if (speakers.Count > 0)
        {
            FrameData frame = new FrameData { timestamp = timestamp, objects = speakers };
            string jsonLine = JsonUtility.ToJson(frame);
            groundtruthJsonlWriter.WriteLine(jsonLine);
            groundtruthJsonlWriter.Flush();
        }
    }

    void WriteSceneConfigToJson()
    {
        // Initialize config data
        ConfigData configData = new ConfigData
        {
            session_id = "experiment_session_001",
            camera_config = new CameraConfig(),
            microphone_config = new MicrophoneConfig()
        };

        // Get 3d physically camera intrinsic and extrinsic parameters
        if (Camera.main != null && Camera.main.usePhysicalProperties)
        {
            Vector3 pos = Camera.main.transform.position;
            Debug.Log($"Camera pos: {pos}");
            configData.camera_config.camera_position_m = new List<float>
            {
                float.Parse(pos.x.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                float.Parse(pos.z.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                float.Parse(pos.y.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) // in Unity y-axis is height
            };
            configData.camera_config.sensor_width_mm = Camera.main.sensorSize.x;
            configData.camera_config.sensor_height_mm = Camera.main.sensorSize.y;
            configData.camera_config.focal_length_mm = Camera.main.focalLength;
            configData.camera_config.near_clipping_plane_m = Camera.main.nearClipPlane;
            configData.camera_config.far_clipping_plane_m = Camera.main.farClipPlane;
        }

        // Get 3d microphone positions
        GameObject[] allObjects = (GameObject[])FindObjectsByType(typeof(GameObject), FindObjectsSortMode.None);
        List<MicrophoneEntry> microphones = new List<MicrophoneEntry>();
        // Filter and sort alphabetically
        Regex microphoneRegex = new Regex(@"^Microphone(\d+)$");
        List<GameObject> microphoneObjects = new List<GameObject>(
            Array.FindAll(allObjects, obj => microphoneRegex.IsMatch(obj.name))
        );
        microphoneObjects.Sort((a, b) => string.Compare(a.name, b.name));

        foreach (var obj in microphoneObjects)
        {
            // Get speaker ID from its Gameobject name e.g. Speaker1 --> ID 1
            Match match = microphoneRegex.Match(obj.name);
            int id = match.Success ? int.Parse(match.Groups[1].Value) : 0; // Default to 0 if no match found

            Vector3 pos = obj.transform.position;
            microphones.Add(new MicrophoneEntry
            {
                object_id = id,
                position = new List<float>
                {
                    float.Parse(pos.x.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                    float.Parse(pos.z.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                    float.Parse(pos.y.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) // in Unity y-axis is height
                }
            });

        }
        configData.microphone_config.mic_positions_m = microphones;
        configData.microphone_config.mic_directivity = "Omni";

        // Serialize to JSON and write
        string json = JsonUtility.ToJson(configData, true); // prettyPrint=true
        configJsonWriter.WriteLine(json);
        configJsonWriter.Flush();
    }

    void OnApplicationQuit()
    {
        configJsonWriter?.Close();
        groundtruthJsonlWriter?.Close();
    }

    [Serializable]
    public class FrameData
    {
        public string timestamp;
        public List<SpeakerEntry> objects;
    }

    [Serializable]
    public class SpeakerEntry
    {
        public int object_id;
        public List<float> position;
    }

    [Serializable]
    public class MicrophoneEntry
    {
        public int object_id;
        public List<float> position;
    }

    [Serializable]
    public class ConfigData
    {
        public string session_id;
        public CameraConfig camera_config;
        public MicrophoneConfig microphone_config;
    }

    [Serializable]
    public class CameraConfig
    {
        public List<float> camera_position_m;
        public float fov_deg;
        public float sensor_width_mm;
        public float sensor_height_mm;
        public float focal_length_mm;
        public float near_clipping_plane_m;
        public float far_clipping_plane_m;
    }

    [Serializable]
    public class MicrophoneConfig
    {
        public int audio_sample_rate_hz;
        public int audio_bit_depth;
        public List<MicrophoneEntry> mic_positions_m;
        public string mic_directivity;
    }

}