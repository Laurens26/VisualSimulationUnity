using UnityEngine;
using System.Text.RegularExpressions;

public class AllSpeakerMover : MonoBehaviour
{
    public float speed = 0.5f; // meters per second
    private GameObject[] speakers;

    void Start()
    {
        Regex speakerRegex = new Regex(@"^Speaker(\d+)$");

        // Find all GameObjects in the scene
        GameObject[] allObjects = (GameObject[])FindObjectsByType(typeof(GameObject), FindObjectsSortMode.None);

        // Use a dynamic list first, then convert to array
        var speakerList = new System.Collections.Generic.List<GameObject>();

        foreach (GameObject obj in allObjects)
        {
            if (speakerRegex.IsMatch(obj.name))
            {
                speakerList.Add(obj);
            }
        }

        speakers = speakerList.ToArray();

        if (speakers.Length == 0)
        {
            Debug.LogWarning("No speakers found matching the regex!");
        }
    }

    void Update()
    {
        // Move all matched speakers along X-axis
        foreach (GameObject speaker in speakers)
        {
            if (speaker != null)
            {
                speaker.transform.position += Vector3.right * speed * Time.deltaTime;
            }
        }
    }
}
