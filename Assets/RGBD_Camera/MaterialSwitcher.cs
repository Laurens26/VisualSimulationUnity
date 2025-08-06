using UnityEngine;

public class MaterialSwitcher : MonoBehaviour
{
    public Material material1;  // Material for Camera 1
    public Material material2;  // Material for Camera 2

    private MeshRenderer meshRenderer;

    void Start()
    {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    void Update()
    {   
        // Switch materials based on active camera
        if (Camera.main.name == "Main Camera") // Example check, you can change this condition
        {
            ApplyMaterial(material1);
        }
        else if (Camera.main.name == "Main Camera RGBD")
        {
            ApplyMaterial(material2);
        }
    }

    void ApplyMaterial(Material newMaterial)
    {
        if (meshRenderer != null)
        {
            // If the object has more than one material slot, set the materials in the array
            Material[] materials = meshRenderer.materials;

            // If the object has more than 1 material slot
            if (materials.Length > 1)
            {
                // Assign the new material to a specific slot
                materials[0] = newMaterial;  // Adjust the slot index as needed
            }
            else
            {
                // If there is only 1 material, directly set it
                meshRenderer.material = newMaterial;
            }

            // Apply the materials array
            meshRenderer.materials = materials;
        }
    }
}
