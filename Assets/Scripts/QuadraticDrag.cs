using UnityEngine;

/// <summary>
/// Quadratic air drag for a sphere:
///   F_d = -1/2 * rho * C_d * A * |v_rel| * v_rel,   A = pi * r^2,   v_rel = v - wind.
/// The same static formula is used by <see cref="TrajectoryRenderer"/>, so the preview
/// and the real flight are integrated with identical physics.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class QuadraticDrag : MonoBehaviour
{
    [Tooltip("Air density, kg/m^3.")]
    [SerializeField] float airDensity = 1.225f;

    [Tooltip("Drag coefficient of a sphere.")]
    [SerializeField] float dragCoefficient = 0.47f;

    [Header("Current parameters (set via SetPhysicalParams)")]
    [SerializeField] float mass = 1f;
    [SerializeField] float radius = 0.5f;
    [SerializeField] Vector3 wind;

    Rigidbody body;

    public float AirDensity => airDensity;
    public float DragCoefficient => dragCoefficient;
    public float Mass => mass;
    public float Radius => radius;

    public Vector3 Wind
    {
        get => wind;
        set => wind = value;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        // Air resistance is modelled explicitly; built-in damping would break the prediction.
        body.linearDamping = 0f;
        mass = body.mass;
        radius = 0.5f * transform.localScale.x;
    }

    /// <summary>Applies mass and radius to the rigidbody, the visual scale and the drag area.</summary>
    public void SetPhysicalParams(float newMass, float newRadius)
    {
        mass = newMass;
        radius = newRadius;
        body.mass = newMass;
        // A sphere primitive has diameter 1, so the scale equals the diameter.
        transform.localScale = Vector3.one * (2f * newRadius);
    }

    void FixedUpdate()
    {
        body.AddForce(DragForce(body.linearVelocity, wind, radius, airDensity, dragCoefficient), ForceMode.Force);
    }

    public static float CrossSectionArea(float radius) => Mathf.PI * radius * radius;

    public static Vector3 DragForce(Vector3 velocity, Vector3 wind, float radius, float airDensity, float dragCoefficient)
    {
        Vector3 relative = velocity - wind;
        return -0.5f * airDensity * dragCoefficient * CrossSectionArea(radius) * relative.magnitude * relative;
    }
}
