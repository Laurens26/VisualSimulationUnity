using UnityEngine;

public class SwitchCamerasController : MonoBehaviour
{
    public float moveSpeed = 3.0f;           // Movement speed
    public float rotationSpeed = 100.0f;      // Rotation speed for A/D keys in degrees per second
    public float mouseSensitivity = 1.0f;    // Mouse look sensitivity
    
    private float rotationX;

    // Feature: Switch between cameras
    public Camera[] cameras;
    private int currentCameraIndex;

    void Start()
    {
        rotationX = transform.localEulerAngles.x; // ✅ Proper initialization

        // Feature: Switch between cameras
        currentCameraIndex = 0;

        // Turn all cameras off, except the first default one
        for (int i = 1; i < cameras.Length; i++)
        {
            cameras[i].gameObject.SetActive(false); // Corrected here
        }

        // If any cameras were added to the controller, enable the first one
        if (cameras.Length > 0)
        {
            cameras[0].gameObject.SetActive(true); // Corrected here
            Debug.Log("Camera with name: " + cameras[0].name + ", is now enabled"); // Corrected here
        }
    }

    void Update()
    {
        // Movement
        float moveForward = Input.GetAxis("Vertical") * moveSpeed * Time.deltaTime;

        // Translate only on the X-Z plane (global Y remains unchanged)
        Vector3 moveDirection = new Vector3(transform.forward.x, 0.0f, transform.forward.z).normalized;
        transform.Translate(moveDirection * moveForward, Space.World);

        // Rotation with A/D keys
        float turn = Input.GetAxis("Horizontal") * rotationSpeed * Time.deltaTime;
        transform.Rotate(0, turn, 0, Space.World); // Rotate around the global Y axis

        // Mouse Look
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        rotationX -= mouseY;  // Subtracting to invert the up and down look
        rotationX = Mathf.Clamp(rotationX, -90f, 90f);  // Clamp the up and down look to avoid flipping

        transform.localEulerAngles = new Vector3(rotationX, transform.localEulerAngles.y, 0);

        // Feature: Switch between cameras
        // If the C button is pressed, switch to the next camera
        if (Input.GetKeyDown(KeyCode.C))
        {
            // Deactivate the current camera
            Debug.Log("Deactivating camera: " + cameras[currentCameraIndex].name);
            cameras[currentCameraIndex].gameObject.SetActive(false);

            // Increment the camera index (wrap around to the first camera when we reach the end)
            currentCameraIndex = (currentCameraIndex + 1) % cameras.Length;

            // Activate the next camera
            cameras[currentCameraIndex].gameObject.SetActive(true);

            // Log the new active camera
            Debug.Log("Activated camera: " + cameras[currentCameraIndex].name);
        }
    }
}
