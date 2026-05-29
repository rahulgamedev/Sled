using UnityEngine;

public class SlingshotController : MonoBehaviour
{
    public PlayerController player;
    public Transform leftPillar;
    public Transform rightPillar;
    public LineRenderer line;

    public int segmentCount;
    public float dragLimitX;
    public float dragLimitZ;
    public float lineReturnSpeed;
    public float dragDistanceThreshold;

    [Header("Audio")]
    public AudioSource stretchAudio;
    public float maxPitch;
    public float minPitch;

    Vector3 startPos;
    bool dragging;

    bool hasShot = false;

    Vector3 dragStartPos;
    Vector3 lastMouseWorldPos;
    Vector3 lineMiddlePoint;

    void Start()
    {
        startPos = transform.position;
        lineMiddlePoint = startPos;         
        line.positionCount = segmentCount;      
    }

    void Update()
    {
        DrawBands();

        // Handle audio volume based on movement while dragging
        if (dragging)
        {
            Vector3 currentMousePos = GetMouseWorldPosition();
            float dragDelta = Vector3.Distance(currentMousePos, lastMouseWorldPos);
            lastMouseWorldPos = currentMousePos;

             if (dragDelta > 0.005f) // Moving
             {
                 // Play/Unpause if it was stopped
                 if (stretchAudio.volume < 0.1f) stretchAudio.UnPause();
                 
                 // Restart if it reached the end (since loop = false)
                 if (!stretchAudio.isPlaying && stretchAudio.time >= stretchAudio.clip.length)
                     stretchAudio.Play();

                 float dragDistance = Vector3.Distance(startPos, transform.position);
                 float t = Mathf.Clamp01(dragDistance / dragLimitZ);
                 stretchAudio.pitch = Mathf.Lerp(minPitch, maxPitch, t);

                 float targetVolume = Mathf.Lerp(0.2f, 1f, t);
                 stretchAudio.volume = Mathf.MoveTowards(stretchAudio.volume, targetVolume, Time.deltaTime * 10f);
             }
             else // Holding still
             {
                 // Fade out and pause instead of looping
                 stretchAudio.volume = Mathf.MoveTowards(stretchAudio.volume, 0, Time.deltaTime * 8f);
                 if (stretchAudio.volume < 0.01f) stretchAudio.Pause();
             }
        }
    }

    Vector3 GetMouseWorldPosition()
    {
        // 🔹 Get the main camera safely
        Camera mainCam = Camera.main;

        // 🔹 Create a horizontal plane at the height of the slingshot
        Plane plane = new(Vector3.up, new Vector3(0, startPos.y, 0));
        Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
        
        if (plane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }
        return transform.position;
    }

    void OnMouseDown()
    {
        if (hasShot) return;

        dragging = true;
        // 🔹 Store initial mouse position in world space
        dragStartPos = GetMouseWorldPosition();
        lastMouseWorldPos = dragStartPos;

        // 🔹 Initialize audio
        if (stretchAudio != null)
        {
            stretchAudio.loop = false; // ❌ No looping as requested
            stretchAudio.volume = 0;
            stretchAudio.pitch = minPitch;
            stretchAudio.Stop();
            stretchAudio.Play();
            stretchAudio.Pause(); // 🔹 Start paused, wait for movement
        }
    }

    void OnMouseDrag()
    {
        if (!dragging || hasShot) return;

        // 🔹 Calculate total displacement from the initial click
        Vector3 currentMousePos = GetMouseWorldPosition();
        Vector3 displacement = currentMousePos - dragStartPos;

        // 🔹 New position is startPos + displacement (clamped)
        Vector3 newPos = startPos + displacement;

        float clampX = Mathf.Clamp(newPos.x, startPos.x - dragLimitX, startPos.x + dragLimitX);
        float clampZ = Mathf.Clamp(newPos.z, startPos.z - dragLimitZ, startPos.z);

        transform.position = new Vector3(clampX, startPos.y, clampZ);

        // 🔹 Keep line renderer perfectly centered on the object
        lineMiddlePoint = transform.position;
    }

    void OnMouseUp()
    {
        if (!dragging || hasShot) return;

        dragging = false;

        // 🔹 Stop stretch audio
        if (stretchAudio != null)
        {
            stretchAudio.Stop();
        }

        float dragDistance = Vector3.Distance(startPos, transform.position);

        // ❗ Ignore simple clicks
        if (dragDistance < dragDistanceThreshold)
        {
            transform.position = startPos;
            lineMiddlePoint = startPos;
            return;
        }

        hasShot = true;

        Vector3 shootDir = (startPos - transform.position).normalized;
        float pullStrength = Vector3.Distance(startPos, transform.position) / dragLimitZ;

        player.Shoot(shootDir, pullStrength);

        StartCoroutine(ReturnLines());
    }

    void DrawBands()
    {
        if (line == null) return;

        Vector3 p0 = leftPillar.position;
        Vector3 p2 = rightPillar.position;

        // Calculate a control point such that the curve passes exactly through lineMiddlePoint (the player) at t = 0.5
        // Using the quadratic Bezier formula: B(t) = (1-t)^2 * P0 + 2(1-t)t * C + t^2 * P2
        // At t = 0.5: B(0.5) = 0.25 * P0 + 0.5 * C + 0.25 * P2 = lineMiddlePoint
        // Solving for C: C = 2 * lineMiddlePoint - 0.5 * P0 - 0.5 * P2
        Vector3 controlPoint = 2f * lineMiddlePoint - 0.5f * p0 - 0.5f * p2;

        for (int i = 0; i < segmentCount; i++)
        {
            float t = i / (float)(segmentCount - 1);
            Vector3 point = CalculateBezierPoint(t, p0, controlPoint, p2);
            line.SetPosition(i, point);
        }
    }

    Vector3 CalculateBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        // Quadratic Bezier curve formula
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        Vector3 p = uu * p0;
        p += 2 * u * t * p1;
        p += tt * p2;
        return p;
    }

    System.Collections.IEnumerator ReturnLines()
    {
        while (Vector3.Distance(lineMiddlePoint, startPos) > 0.01f)
        {
            lineMiddlePoint = Vector3.Lerp(lineMiddlePoint, startPos, Time.deltaTime * lineReturnSpeed);

            yield return null;
        }

        lineMiddlePoint = startPos;
    }
}