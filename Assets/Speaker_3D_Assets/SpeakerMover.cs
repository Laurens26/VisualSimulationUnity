using UnityEngine;

public class SpeakerMover : MonoBehaviour
{
    [Header("Velocity (meters per second)")]
    public float vx_m_s = 0f;
    public float vy_m_s = 0f;
    public float vz_m_s = 0f;
    private Vector3 v_xyz_m_s;   // Velocity vector

    void Start()
    {
        v_xyz_m_s = new Vector3(vx_m_s, vy_m_s, vz_m_s);
    }
    void FixedUpdate()
    {
        // Constant velocity movement of speaker
        transform.position += v_xyz_m_s * Time.fixedDeltaTime;
        Debug.Log($"SpeakerMover FixedUpdate() transform.position: {transform.position}");
    }
}
