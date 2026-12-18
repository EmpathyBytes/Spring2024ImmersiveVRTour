using UnityEngine;

/// <summary>
/// Poke-to-press button for the wall dimmer paddle. No collider needed.
/// A press registers when a fingertip approaches the paddle's front face from the front,
/// touches it within the paddle's outline, and the button is armed. After a press the
/// finger must pull back out of the press zone (and the cooldown must pass) before it can fire again.
/// </summary>
public class LightButton : MonoBehaviour
{
    [Header("Fingertips")]
    [SerializeField] private GameObject leftIndex;
    [SerializeField] private GameObject rightIndex;
    [SerializeField] private GameObject leftControllerIndex;
    [SerializeField] private GameObject rightControllerIndex;

    [Header("Target")]
    [SerializeField] private LightDimmer lightDimmer;

    [Header("Press settings")]
    [Tooltip("Direction the front face points, in the paddle's local space.")]
    [SerializeField] private Vector3 frontLocal = Vector3.right;
    [Tooltip("Press fires when the fingertip is this close (m) to the front face or deeper.")]
    [SerializeField] private float pressDepth = 0.008f;
    [Tooltip("How far past the front face (m) the fingertip can be and still count.")]
    [SerializeField] private float maxPenetration = 0.04f;
    [Tooltip("Extra margin (m) around the paddle outline that still counts as on the button.")]
    [SerializeField] private float lateralPadding = 0.008f;
    [Tooltip("Fingertip must be this far (m) in front of the face, or off the paddle, to re-arm.")]
    [SerializeField] private float releaseDistance = 0.025f;
    [SerializeField] private float cooldown = 0.25f;

    private Transform[] tips;
    private float[] prevDepth;
    private bool armed = true;
    private float nextAllowedTime;

    private Vector3 meshCenter;   // local-space mesh center
    private Vector3 meshExtents;  // mesh half-size in meters (local extents * lossy scale)

    private void Awake()
    {
        tips = new Transform[]
        {
            leftIndex ? leftIndex.transform : null,
            rightIndex ? rightIndex.transform : null,
            leftControllerIndex ? leftControllerIndex.transform : null,
            rightControllerIndex ? rightControllerIndex.transform : null,
        };

        prevDepth = new float[tips.Length];
        for (int i = 0; i < prevDepth.Length; i++) prevDepth[i] = float.PositiveInfinity;

        frontLocal = frontLocal.sqrMagnitude > 0f ? frontLocal.normalized : Vector3.right;

        var mf = GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            meshCenter = mf.sharedMesh.bounds.center;
            meshExtents = Vector3.Scale(mf.sharedMesh.bounds.extents, Abs(transform.lossyScale));
        }
        else
        {
            meshCenter = Vector3.zero;
            meshExtents = Abs(transform.lossyScale) * 0.5f;
        }
    }

    private void Update()
    {
        bool anyInZone = false;
        bool pressed = false;

        for (int i = 0; i < tips.Length; i++)
        {
            Transform tip = tips[i];
            if (tip == null || !tip.gameObject.activeInHierarchy)
            {
                prevDepth[i] = float.PositiveInfinity;
                continue;
            }

            Sample(tip.position, out float depth, out bool overPaddle);

            if (overPaddle && depth < releaseDistance) anyInZone = true;

            // Must have been in front of the face last frame (approached from the front),
            // and now be touching / pushing into it.
            bool cameFromFront = prevDepth[i] >= 0f;
            if (overPaddle && cameFromFront && depth <= pressDepth && depth >= -maxPenetration)
                pressed = true;

            prevDepth[i] = overPaddle ? depth : float.PositiveInfinity;
        }

        // Re-arm once every fingertip has pulled back out of the press zone.
        if (!anyInZone) armed = true;

        if (pressed && armed && Time.time >= nextAllowedTime)
        {
            armed = false;
            nextAllowedTime = Time.time + cooldown;
            if (lightDimmer != null) lightDimmer.OnButtonPressed();
        }
    }

    /// <summary>
    /// depth: signed distance (m) from the front face; positive = in front, negative = pushed into the paddle.
    /// overPaddle: fingertip is within the paddle outline (plus padding) when viewed along the front axis.
    /// </summary>
    private void Sample(Vector3 worldPos, out float depth, out bool overPaddle)
    {
        // Local position relative to the mesh center, converted to meters.
        Vector3 local = Vector3.Scale(transform.InverseTransformPoint(worldPos) - meshCenter, transform.lossyScale);

        float halfThickness = Mathf.Abs(frontLocal.x) * meshExtents.x
                            + Mathf.Abs(frontLocal.y) * meshExtents.y
                            + Mathf.Abs(frontLocal.z) * meshExtents.z;

        depth = Vector3.Dot(local, frontLocal) - halfThickness;

        overPaddle = true;
        for (int a = 0; a < 3; a++)
        {
            if (Mathf.Abs(frontLocal[a]) > 0.5f) continue; // skip the front axis
            if (Mathf.Abs(local[a]) > meshExtents[a] + lateralPadding) { overPaddle = false; break; }
        }
    }

    private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    private void OnDrawGizmosSelected()
    {
        // Shows the front-facing direction in the Scene view.
        Gizmos.color = Color.cyan;
        Vector3 n = transform.TransformDirection(frontLocal.normalized);
        Gizmos.DrawRay(transform.position, n * 0.05f);
    }
}