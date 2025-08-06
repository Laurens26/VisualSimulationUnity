using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using VA;
using Debug = UnityEngine.Debug;

namespace VAUnity
{
    /// <summary>
    /// Caller for Scriptable Objects, which Starts VA (VAStarter, optional) and Connect to VA (VAAdapter, compulsory)
    /// handles the connection to VA Server, throw VA
    /// Singleton
    /// </summary>
    public class VAUnity : MonoBehaviour
    {
        // todo test va is doing what it should do if we switch between scenes
        [Tooltip("optional, Starts VA with a certain Config")]
        public VAStarter vaStarter;

        //public VAStarter vanew = ScriptableObject.CreateInstance<VAStarter>();
        [Tooltip("compulsory, Connect with VA, can be local or on other server")]
        [SerializeField] private VAAdapter vaAdapter;
        
        [Tooltip("Toggle if all Unity Audio Source should be deactivated.")]
        [SerializeField] private bool deactivateUnitySoundOnStart = true;

        private static VANet _va;

        /// <summary>
        /// reference to the VANet Object (used for all Communication to VA Server)
        /// </summary>
        public static VANet VA
        {
            get => _va;
            set => _va = value;
        } 

        /// <summary>
        /// Starts VA Server and connect to it.
        /// Check if it is a Singleton
        /// Unity Callback Function, it is called on the beginning (need to be called at first) 
        /// </summary>
        private void Awake()
        {
            if (!vaStarter)
            {
                vaStarter = ScriptableObject.CreateInstance<VAStarter>();
                Debug.Log("Instantiated default vaStarter.");
            }
            StartAndConnectVaServer();
            AddProjectPathToVa();
            CheckIfSingleton();
        }
        
        /// <summary>
        /// Unity callback function, Called after Awake
        /// It also adds the Project Path to Unity, if server is on localhost
        /// Deactivates the Unity Audio Sources, if set
        /// </summary>
        void Start()
        {
            
            if (deactivateUnitySoundOnStart)
                DeactivateUnitySound();

        }

        private void OnDisable()
        {
            // LAURENS: DEAKTIVIERT ZU TESTZWECKEN!
            // if (vaStarter)
            //     vaStarter.StopServer();
        }


        /// <summary>
        /// Check if it is really a Singleton
        /// </summary>
        private void CheckIfSingleton()
        {
            var vaUnities = Resources.FindObjectsOfTypeAll<VAUnity>();
            if (vaUnities.Length>1)
                Debug.LogError($"More then one VAUnity in Scene ({SceneManager.GetActiveScene().name}). Delete all except one.");
        }

        /// <summary>
        /// Add Asset folder as search path for VA (only works if VA is running on same host PC.
        /// </summary>
        private void AddProjectPathToVa()
        {
            if (vaAdapter.IsLocalhost)
                if (!VA.AddSearchPath(Application.dataPath + "/../"))
                    Debug.LogError(
                        "Could not add application assets folder to VA search path, VA server running on remote host?");
            
            // check for VA integration paths 

            if (VA.AddSearchPath(Path.GetFullPath("Packages/com.ihta.vaunity/")))
            {
                // Debug.Log("Added search path: Packages/com.ihta.vaunity/");
            } 
            else if (VA.AddSearchPath(Path.GetFullPath("Assets/Plugins/vaunity_package/")))
            {
                // Debug.Log("Added search path: Assets/Plugins/vaunity_package/");
            }    
            else if (VA.AddSearchPath(Path.GetFullPath("Assets/Plugins/com.ihta.vaunity/")))
            {
                // Debug.Log("Added search path: Assets/Plugins/com.ihta.vaunity/");
            }
        }

        /// <summary>
        /// Starts VA Server and connect to it
        /// </summary>
        private void StartAndConnectVaServer()
        {
            if (vaStarter != null)
                vaStarter.Init();

            _va = vaAdapter.Init();
        }

        /// <summary>
        /// deactivate all Audio Sources in Unity, because we want to use VA
        /// </summary>
        private void DeactivateUnitySound()
        {
            AudioSource[] audioSources = FindObjectsOfType(typeof(AudioSource)) as AudioSource[];
            foreach (AudioSource audioSource in audioSources)
            {
                audioSource.enabled = false;
            }

            AudioListener[] audioListeners = FindObjectsOfType(typeof(AudioListener)) as AudioListener[];
            foreach (AudioListener audioListener in audioListeners)
            {
                audioListener.enabled = false;
            }
        }
    }
}
