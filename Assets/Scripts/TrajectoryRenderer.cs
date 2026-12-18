using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws the predicted flight of the next cannonball from the muzzle.
/// The path is integrated with the same step and scheme as the physics engine
/// (semi-implicit Euler with Time.fixedDeltaTime): v += (g + F_d / m) * dt; x += v * dt.
/// It is rebuilt every frame, so it follows the muzzle when the cannon moves or turns.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class TrajectoryRenderer : MonoBehaviour
{
    [SerializeField] Transform muzzle;

    [Tooltip("Projectile prefab whose air density and drag coefficient are used for the preview.")]
    [SerializeField] QuadraticDrag dragModel;

    [SerializeField] float muzzleSpeed = 35f;

    [Tooltip("Wind velocity, m/s. Copied to every fired cannonball.")]
    public Vector3 Wind = Vector3.zero;

    [Header("Simulation limits")]
    [SerializeField] float maxTime = 15f;
    [SerializeField] int maxPoints = 1500;
    [SerializeField] LayerMask collisionMask = Physics.DefaultRaycastLayers;

    [Header("Projectile being previewed")]
    [SerializeField] float mass = 4f;
    [SerializeField] float radius = 0.15f;

    LineRenderer line;
    readonly List<Vector3> points = new List<Vector3>();
    readonly RaycastHit[] hits = new RaycastHit[16];

    public Transform Muzzle
    {
        get => muzzle;
        set => muzzle = value;
    }

    public float MuzzleSpeed
    {
        get => muzzleSpeed;
        set => muzzleSpeed = value;
    }

    public QuadraticDrag DragModel
    {
        get => dragModel;
        set => dragModel = value;
    }

    /// <summary>Predicted centre of the ball when it first touches static geometry.</summary>
    public Vector3 LandingPoint { get; private set; }
    public bool HasLandingPoint { get; private set; }

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
    }

    public void SetProjectileParams(float newMass, float newRadius)
    {
        mass = newMass;
        radius = newRadius;
        Rebuild();
    }

    void LateUpdate()
    {
        Rebuild();
    }

    public void Rebuild()
    {
        if (muzzle == null || line == null)
            return;

        float airDensity = dragModel != null ? dragModel.AirDensity : 1.225f;
        float dragCoefficient = dragModel != null ? dragModel.DragCoefficient : 0.47f;
        float dt = Time.fixedDeltaTime;
        Vector3 gravity = Physics.gravity;

        Vector3 position = muzzle.position;
        Vector3 velocity = muzzle.forward * muzzleSpeed;

        points.Clear();
        points.Add(position);
        HasLandingPoint = false;

        int steps = Mathf.Min(maxPoints, Mathf.CeilToInt(maxTime / dt));
        for (int i = 0; i < steps; i++)
        {
            Vector3 drag = QuadraticDrag.DragForce(velocity, Wind, radius, airDensity, dragCoefficient);
            velocity += (gravity + drag / mass) * dt;
            Vector3 next = position + velocity * dt;

            if (CastSegment(position, next, out Vector3 contactCenter))
            {
                points.Add(contactCenter);
                LandingPoint = contactCenter;
                HasLandingPoint = true;
                break;
            }

            points.Add(next);
            position = next;
        }

        line.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++)
            line.SetPosition(i, points[i]);
    }

    /// <summary>
    /// Sweeps the ball along one step and reports where it first touches static geometry.
    /// Moving bodies (targets, other balls) and the cannon itself are ignored.
    /// </summary>
    bool CastSegment(Vector3 from, Vector3 to, out Vector3 contactCenter)
    {
        contactCenter = to;
        Vector3 delta = to - from;
        float distance = delta.magnitude;
        if (distance < 1e-6f)
            return false;

        Vector3 direction = delta / distance;
        int count = Physics.SphereCastNonAlloc(from, radius, direction, hits, distance, collisionMask,
            QueryTriggerInteraction.Ignore);

        float best = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.distance <= 0f) // already overlapping at the start of the sweep
                continue;
            if (hit.collider.attachedRigidbody != null)
                continue;
            if (hit.collider.transform.IsChildOf(transform))
                continue;
            if (hit.distance < best)
                best = hit.distance;
        }

        if (float.IsPositiveInfinity(best))
            return false;

        contactCenter = from + direction * best;
        return true;
    }
}
