using UnityEngine;

/// <summary>
/// Propells objects to the direction the fan is looking
/// </summary>
public class FanPropelling : MonoBehaviour
{
    [SerializeField][Range(0, 100)] private float force = 10f; // The amount of force that the fan applies to objects
    [SerializeField][Range(0, 1)] private float forceOverDistance = 0.1f; // The amount of force that is lost per unit of distance from the fan
    [SerializeField] private LayerMask affectedLayers = ~0; // The layers of objects that the fan affects
    
    private void OnTriggerStay(Collider other)
    {
        // Check if the object is on the affected layers
        if ((affectedLayers.value & (1 << other.gameObject.layer)) == 0)
            return;
        // Calculate the distance from the fan to the object
        float distance = Vector3.Distance(transform.position, other.transform.position);
        // Calculate the force to apply based on distance
        float appliedForce = Mathf.Max(0, force - (distance * forceOverDistance));
        Debug.Log($"Applying force of {appliedForce} to {other.name} at distance {distance}");
        // Apply the force in the direction the fan is facing
        Rigidbody rb = other.attachedRigidbody;
        if (rb != null)
        {
            rb.AddForce(transform.forward * appliedForce, ForceMode.Force);
        }
    }
    //private void OnDrawGizmosSelected()
    //{
    //    // Draw a line in the direction the fan is facing to visualize the force direction
    //    Gizmos.color = Color.red;
    //    Gizmos.DrawLine(transform.position, transform.position + transform.forward * 2f);
    //    // Draw the aplied force in sections of 1 unit to visualize the force over distance
    //    for (float i = 0; i < force / forceOverDistance; i++)
    //    {
    //        float appliedForce = Mathf.Max(0, force - (i * forceOverDistance)); // Calculate the force to apply based on distance
    //        Gizmos.color = Color.Lerp(Color.red, Color.green, appliedForce / force); // Color the line based on the force applied
    //        Gizmos.DrawLine(transform.position + transform.forward * i, transform.position + transform.forward * (i + 1)); // Draw a line for each unit of distance
    //    }
    //    //Draw a sphere at the end of the force line to visualize the maximum distance the fan can affect objects
    //    Gizmos.color = Color.blue;
    //    Gizmos.DrawWireSphere(transform.position + transform.forward * (force / forceOverDistance), 0.1f);
    //}
}
