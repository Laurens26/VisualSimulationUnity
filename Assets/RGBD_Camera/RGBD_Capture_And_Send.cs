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
    public string saveFolder = "E:/Masterarbeit_Sillekens/Unity Projects/VisualSimulationUnity_Experiments/AV_Simulation_Run1";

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
        // depthRT = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        depthRT = new RenderTexture(width, height, 0, RenderTextureFormat.R8);
        depthRT.Create();

        // Allocate Texture2Ds once
        rgbTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
        depthTexture = new Texture2D(width, height, TextureFormat.R8, false);
        // depthTexture = new Texture2D(width, height, TextureFormat.RGB24, false);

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
        // Compute simulation timestamp in seconds e.g. "0.0000000000000000", "0.1000000000000000", ...
        double timestamp = Time.timeAsDouble;
        string timestamp_str = (timestamp).ToString("F16", CultureInfo.InvariantCulture);
        Debug.Log($"RGBD_Capture_And_Send FixedUpdate() timestamp: {timestamp}");

        // Send RGB and Depth images via TCP
        CaptureAndSendImages(timestamp_str);

        // Write ground_truth_source.jsonl
        WriteSpeakerPositionsToJsonl(timestamp_str);

        if (timestamp >= simulationDuration_s)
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

        // Sent Timestamp, Session root folder, RGB and Depth images as PNG via TCP
        tcpSender.SendImages(rgbBytes, depthBytes, timestamp, saveFolder);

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
            
            // Define and write Speaker position as:
            // x: body center // y: body center // z: mouth height

            // Compute mouth height: Use middle of mouth height as speaker position
            float mouth_height;
            Transform mouthL = obj.transform.Find("mouth_l");
            Transform mouthR = obj.transform.Find("mouth_r");
            if (mouthL != null && mouthR != null)
            {
                mouth_height =  (mouthL.position.y + mouthR.position.y) / 2f;
            }
            else
            {
                // mouth_l or mouth_r not found
                throw new System.Exception($"Speaker object '{obj.name}' does not have 'mouth_l' or 'mouth_r' child transforms.");
            }
            
            speakers.Add(new SpeakerEntry
            {
                object_id = id,
                position = new List<float>
                {
                    // x: body center // y: body center // z: mouth height
                    float.Parse(obj.transform.position.x.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                    float.Parse(obj.transform.position.z.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
                    float.Parse(mouth_height.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) // in Unity y-axis is height
                }
            });
            // x: body center // y: body center // z: mouth height
            Debug.Log($"SpeakerEntry [x,y,z]: {obj.transform.position.x} {obj.transform.position.y} {mouth_height}");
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
            session_id = Path.GetFileName(saveFolder),
            camera_config = new CameraConfig(),
            microphone_config = new MicrophoneConfig(),
            room_config = new RoomConfig()
        };

        // 1] Fill  camera_config
        if (Camera.main != null && Camera.main.usePhysicalProperties)
        {
            Vector3 pos = Camera.main.transform.position;
            Quaternion rot = Camera.main.transform.rotation;
            Debug.Log($"Camera pos: {pos}");
            // Extrinsic parameters
            // 3D Camera Position
            configData.camera_config.camera_position_m = new List<float>
            {
                
                float.Parse(pos.x.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),  // x world
                float.Parse(pos.z.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),  // y world
                float.Parse(pos.y.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)   // z world // in Unity y-axis is height
            };

            // 3D Camera Rotation
            configData.camera_config.camera_rotation_deg = new List<float>
            {
                        (float)Math.Round(rot.eulerAngles.x, 2),  // pitch
                        (float)Math.Round(rot.eulerAngles.z, 2),  // yaw
                        (float)Math.Round(rot.eulerAngles.y, 2)   // roll // in Unity y-axis is height
            };
            //  Get Intrinsic parameters Part1
            configData.camera_config.sensor_width_mm = Camera.main.sensorSize.x;
            configData.camera_config.sensor_height_mm = Camera.main.sensorSize.y;
            configData.camera_config.pixel_size_mm = 0.0028f; // Pixel size [mm] (2.8 µm) from ELP-USBFHD06H-L170.pdf            
        }
        if (PhysicalCameraSimulator.Instance != null)
        {
            //  Get Intrinsic parameters Part2
            configData.camera_config.fx_px = Camera.main.focalLength / configData.camera_config.pixel_size_mm;
            configData.camera_config.fy_px = Camera.main.focalLength / configData.camera_config.pixel_size_mm;
            configData.camera_config.cx_px = PhysicalCameraSimulator.Instance.cx;
            configData.camera_config.cy_px = PhysicalCameraSimulator.Instance.cy;
            configData.camera_config.k1 = PhysicalCameraSimulator.Instance.k1;
            configData.camera_config.k2 = PhysicalCameraSimulator.Instance.k2;
            configData.camera_config.k3 = PhysicalCameraSimulator.Instance.k3;
            configData.camera_config.k4 = PhysicalCameraSimulator.Instance.k4;
        }
        else
        {
            Debug.LogWarning("PhysicalCameraSimulator not found! Intrinsic parameters not saved.");
        }

        // 2] Fill microphone_config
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
            // Get microphone ID from its Gameobject name e.g. Microphone1 --> ID 1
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
        configData.microphone_config.mic_directivity = "omni";


        // 3] Fill room_config
        List<WallEntry> walls = new List<WallEntry>();
        // Filter and sort alphabetically
        Regex wallsRegex = new Regex(@"^Wall(\d+)$");
        List<GameObject> wallObjects = new List<GameObject>(
            Array.FindAll(allObjects, obj => wallsRegex.IsMatch(obj.name))
        );
        wallObjects.Sort((a, b) => string.Compare(a.name, b.name));

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;

        // z-size will come from the wall scale (1 scale = 1 meter)
        float scaleZ = 0f;

        foreach (var obj in wallObjects)
        {
            // Extract ID (Wall1 → id=1)
            Match match = wallsRegex.Match(obj.name);
            int id = match.Success ? int.Parse(match.Groups[1].Value) : 0;

            Vector3 pos = obj.transform.position;

            // Track X/Y extents of the room
            minX = Mathf.Min(minX, pos.x);
            maxX = Mathf.Max(maxX, pos.x);

            minY = Mathf.Min(minY, pos.z); // in Unity y-axis is height
            maxY = Mathf.Max(maxY, pos.z); // in Unity y-axis is height

            // For Z size, take the wall's scale (assuming walls oriented correctly)
            scaleZ = obj.transform.localScale.y; // in Unity y-axis is height

        }

        // Compute room size (in meters)
        float room_sizeX = Mathf.Abs(maxX - minX);
        float room_sizeY = Mathf.Abs(maxY - minY);
        float room_sizeZ = scaleZ;   // 1 scale unit = 1 meter
        configData.room_config.room_dimensions_m = new List<float>{room_sizeX, room_sizeY, room_sizeZ};
        Debug.Log($"Room size [m]: X={room_sizeX}m  Y={room_sizeY}m  Z={room_sizeZ}m");

        

        // 4] Serialize configData to JSON and write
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
    public class WallEntry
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
        public RoomConfig room_config;
    }

    [Serializable]
    public class CameraConfig
    {
        public List<float> camera_position_m;
        public List<float> camera_rotation_deg;
        public float sensor_width_mm;
        public float sensor_height_mm;
        public float pixel_size_mm;
        public float fx_px, fy_px, cx_px, cy_px;
        public float k1, k2, k3, k4;
    }

    [Serializable]
    public class MicrophoneConfig
    {
        public int audio_sample_rate_hz;
        public int audio_bit_depth;
        public List<MicrophoneEntry> mic_positions_m;
        public string mic_directivity;
    }
    [Serializable]
    public class RoomConfig
    {
        public List<float> room_dimensions_m;
    }
}