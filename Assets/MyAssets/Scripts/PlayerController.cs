﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using RDG;

public class PlayerController : MonoBehaviour
{
    public int coinsValToAdd;
    public float downwardForce;
    public float limitX;
    public float rampUpForce;

    [Header("Horizontal Control")]
    public float horizontalSpeed;
    public float inputSmoothTime;

    float smoothInputX;
    float inputVelocity;

    private float rawInputX;

    [Header("Input Settings")]
    public float inputDeadZone;
    public Joystick joystick;

    Rigidbody rb;

    [Header("Distance Settings")]
    public float maxDistance;

    [Header("Speed Settings")]
    public float minSpeed;
    public float maxSpeed;

    [Header("Movement Settings")]
    public float stopDrag;

    Vector3 startShootPos;
    [HideInInspector]
    public Vector3 moveDir;

    float targetDistance;
    float currentSpeed;

    [HideInInspector]
    public bool hasShot, moving, isFlipping, modelDetached, isWin;

    [Header("VFX")]
    public ParticleSystem trailParticle, speedParticle;

    private bool inAir;
    DistanceController distanceController;

    [Header("Obstacle Settings")]
    public float hardHitThreshold;
    public GameObject playerModel;
    public float modelTorque;

    [Header("Rotation Clamp")]
    public float minXRotation;
    public float maxXRotation;
    public float rotationCorrectionForce;

    public AudioSource slidingAudio;
    public GameObject playerGround;

    [Header("Flip Settings")]
    public float flipDuration;
    public int flipCount;

    bool flagSpawned;

    void Awake()
    {       
        distanceController = FindFirstObjectByType<DistanceController>();
        rb = GetComponent<Rigidbody>();
        UpdateTrails(false);
    }

    public void Shoot(Vector3 shootDir, float pullStrength)
    {
        // 🔹 Forcefully snap player to the slingshot's exact position before unparenting
        if (transform.parent != null)
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            
            // Sync Rigidbody position to world position to prevent it from "remembering" old positions
            rb.position = transform.parent.position;
            rb.rotation = transform.parent.rotation;
        }

        Vibration.Vibrate(60);

        joystick.gameObject.SetActive(true);
        FindFirstObjectByType<CameraFollow>().follow = true;

        transform.parent = null;
        distanceController.StartCalculateDistance();

        // 🔹 Small vertical offset to ensure the player isn't clipping through ground when physics starts
        transform.position += Vector3.up * 0.05f;

        rb.isKinematic = false;
        rb.useGravity = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        startShootPos = transform.position;

        // Distance based on pull
        targetDistance = maxDistance * pullStrength;

        moveDir = shootDir.normalized;

        // Speed based on pull
        currentSpeed = Mathf.Lerp(minSpeed, maxSpeed, pullStrength);

        rb.linearVelocity = moveDir * currentSpeed;

        hasShot = true;
        moving = true;

        slidingAudio.Play();
        AudioManager.Instance.Play("SlingShot");
    }

    void FixedUpdate()
    {
        if (!hasShot || modelDetached) return;

        if (isWin)
        {
            // 🔹 Keep moving forward after winning
            rb.AddForce(moveDir * 10f, ForceMode.Acceleration);
        }

        if (moving)
        {
            // 🔹 Maintain forward speed using force (allows free lateral movement)
            Vector3 currentVel = rb.linearVelocity;
            
            // Only care about movement in the forward direction (moveDir)
            float currentForwardSpeed = Vector3.Dot(currentVel, moveDir);
            float speedDiff = currentSpeed - currentForwardSpeed;

            // Apply force only in the forward direction
            rb.AddForce(moveDir * speedDiff, ForceMode.VelocityChange);

            // Distance check (XZ plane)
            Vector2 start = new Vector2(startShootPos.x, startShootPos.z);
            Vector2 current = new Vector2(transform.position.x, transform.position.z);

            float dist = Vector2.Distance(start, current);

            // 🔹 Only allow stopping logic if the player is on the ground
            if (dist >= targetDistance && !inAir)
            {
                StartStopping();
            }
        }

        // Clamp X movement (Logic only, no direct rb.position assignment to allow Inspector movement)
        Vector3 pos = transform.position;
        if (Mathf.Abs(pos.x) > limitX)
        {
            pos.x = Mathf.Clamp(pos.x, -limitX, limitX);
            transform.position = pos;

            // Also kill X velocity if hitting boundary
            Vector3 vLimit = rb.linearVelocity;
            vLimit.x = 0;
            rb.linearVelocity = vLimit;
        }

        // Downward force when airborne
        if (inAir)
            rb.AddForce(Vector3.down * downwardForce, ForceMode.Acceleration);

        // Auto upright system
        if (!isFlipping)
        {
           FixRotation();
        }
        else
        {
            DoFlip();
        }

        DragHorizontal();

        Vector3 v = rb.linearVelocity;
        float speed = new Vector3(v.x, 0, v.z).magnitude;

        if(speed > 15 && !speedParticle.isPlaying)
        {
            speedParticle.Play();
        }
        else
        {
            speedParticle.Stop();
        }

        if(speed > 30 && playerGround.activeSelf)
        {
            playerGround.SetActive(false);
        }

        // Prevent sliding backward on hills after reaching target distance
        if (!moving && hasShot && !flagSpawned)
        {
            float dot = Vector3.Dot(new Vector3(v.x, 0, v.z), moveDir);
            if (dot < -0.01f) // If moving in the opposite direction of the shot
            {
                rb.linearVelocity = new Vector3(0, v.y, 0); // Stop horizontal sliding
                speed = 0;
            }
        }

        print("Current Speed: " + speed);

        // Only stop if the speed is low AND we are on the ground
        if (!flagSpawned && speed < 4 && !isWin && !inAir)
        {
            flagSpawned = true;
            rb.isKinematic = true;
            UpdateTrails(false); // Stop trails when player stops
            distanceController.SpawnFlag(transform.position);
            Invoke(nameof(ResetPlayer), 1);
        }

        // Update snow trails based on ground contact and speed
        bool shouldEmit = !inAir && speed > 0.5f && (moving || hasShot) && !flagSpawned;
        UpdateTrails(shouldEmit);
    }
    void Update()
    {
        if (!hasShot)
        {
            // 🔹 Keep player perfectly centered on slingshot parent while dragging
            if (transform.parent != null)
            {
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;
                
                rb.position = transform.position;
                rb.rotation = transform.rotation;
                
            }
            return;
        }

        if (modelDetached || isWin) return;

        if (joystick != null && joystick.direction.magnitude > 0)
        {
            rawInputX = joystick.direction.x;
        }
        else if (Input.GetMouseButton(0))
        {
            rawInputX = Input.GetAxis("Mouse X");
        }
        else
        {
            rawInputX = 0f;
        }
    }

    private void DragHorizontal()
    {
        if (!moving) return;

        // 🔹 Deadzone (kills micro jitter)
        float targetInput = Mathf.Abs(rawInputX) < inputDeadZone ? 0f : rawInputX;

        // 🔹 Smooth input
        smoothInputX = Mathf.SmoothDamp(
            smoothInputX,
            targetInput,
            ref inputVelocity,
            inputSmoothTime
        );

        // Directions
        Vector3 forward = moveDir;
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

        // Maintain target lateral velocity
        Vector3 targetLateralVel = right * smoothInputX * horizontalSpeed;
        
        // Get current lateral velocity by projecting current velocity onto the 'right' axis
        Vector3 currentLateralVel = Vector3.Project(rb.linearVelocity, right);
        
        // Calculate the difference needed to reach target lateral speed
        Vector3 lateralVelDiff = targetLateralVel - currentLateralVel;

        // Apply as a velocity change for responsive control
        rb.AddForce(lateralVelDiff, ForceMode.VelocityChange);
    }

    private void FixRotation()
    {
        // Clamp X rotation using torque
        Vector3 rot = transform.eulerAngles;

        // Convert to -180 to 180
        float x = (rot.x > 180) ? rot.x - 360 : rot.x;

        // Check limits
        float targetX = Mathf.Clamp(x, minXRotation, maxXRotation);

        // Difference from allowed range
        float error = x - targetX;

        // Apply torque only if out of range
        if (Mathf.Abs(error) > 0.1f)
        {
            rb.AddTorque(Vector3.left * error * rotationCorrectionForce, ForceMode.Acceleration);
        }
    }

    void UpdateTrails(bool state)
    {
        if (state)
            trailParticle.Play();
        else
            trailParticle.Stop();
    }

    private void ResetPlayer()
    {
        SceneManager.LoadScene(0);
    }

    void StartStopping()
    {
        slidingAudio.Stop();
        moving = false;
        rb.linearDamping = stopDrag;
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.GetComponent<Terrain>())
            inAir = false;
    }

    private void OnTriggerExit(Collider collision)
    {
        if (collision.gameObject.GetComponent<Terrain>())
            inAir = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Ramp"))
        {
            Vibration.Vibrate(40);
            AudioManager.Instance.Play("Ramp");
            // Use VelocityChange or Impulse for immediate height gain
            rb.AddForce(Vector3.up * rampUpForce, ForceMode.VelocityChange);
            DoFlip();
        }

        if (other.CompareTag("Coin"))
        {
            Vibration.Vibrate(30);
            AudioManager.Instance.Play("CoinPickup");
            
            // Mark this specific coin as collected in PlayerPrefs
            other.GetComponent<CoinPersistent>().Collect();
            
            Destroy(other.gameObject);
            CoinsManager.Instance.AddCoins(coinsValToAdd);
        }

        if (other.CompareTag("Finish") && !isWin)
        {
            Vibration.Vibrate(50);

            isWin = true;
            
            // Disable joystick
            joystick.gameObject.SetActive(false);

            // Add forward force
            rb.AddForce(moveDir * 20f, ForceMode.VelocityChange);

            FindFirstObjectByType<CameraFollow>().follow = false;
            FindFirstObjectByType<GameManager>().Win();
        }
    }

    private void DetachAndThrowModel()
    {
        if (modelDetached) return;

        modelDetached = true;

        playerModel.transform.SetParent(null);
        playerModel.AddComponent<BoxCollider>();
 
        Rigidbody modelRb = playerModel.AddComponent<Rigidbody>();        

        // 🔹 Apply velocity and spin
        modelRb.linearVelocity = rb.linearVelocity + Vector3.up * .01f; // Inherit velocity plus a little jump
        modelRb.angularVelocity = new Vector3(
            UnityEngine.Random.Range(-modelTorque, modelTorque),
            UnityEngine.Random.Range(-modelTorque, modelTorque),
            UnityEngine.Random.Range(-modelTorque, modelTorque)
        );

        // 🔹 Disable the main trail
        UpdateTrails(false);
        speedParticle.Stop();

        // Level reset after a delay
        FindFirstObjectByType<GameManager>().Retry();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isWin) return;
        
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            Vibration.Vibrate(60);

            // 🔹 Check how hard the hit was based on relative velocity
            // This distinguishes between a light graze and a hard head-on hit
            float impactStrength = collision.relativeVelocity.magnitude;

            if (impactStrength > hardHitThreshold)
            {
                AudioManager.Instance.Play("Hit");
                DetachAndThrowModel();
                StartStopping();
            }
        }

        if(isFlipping && collision.gameObject.GetComponent<TerrainCollider>())
        {
            AudioManager.Instance.Play("RampLand");
        }
    }

    public void DoFlip()
    {
        if (isFlipping) return;

        StartCoroutine(FlipRoutine());
    }

    IEnumerator FlipRoutine()
    {
        isFlipping = true;

        float timer = 0f;
        Quaternion startRot = transform.rotation;
        // 🔹 Store the axis at the START of the flip so it doesn't move with the player
        Vector3 flipAxis = transform.right; 
        
        float totalRotation = 360f * flipCount;

        // Reset angular velocity for clean flip
        rb.angularVelocity = Vector3.zero;

        while (timer < flipDuration)
        {
            // 🔹 Increment timer FIRST to ensure we move towards 1.0
            timer += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(timer / flipDuration);
            
            // 🔹 Calculate the rotation for this frame
            float currentAngle = Mathf.Lerp(0, totalRotation, t);
            
            // 🔹 Apply rotation around the FIXED axis
            Quaternion flipRotation = Quaternion.AngleAxis(currentAngle, flipAxis);
            rb.MoveRotation(flipRotation * startRot);

            yield return new WaitForFixedUpdate();
        }

        // 🔹 Final snap to ensure perfect landing orientation
        rb.MoveRotation(startRot);

        Vibration.Vibrate(30);
        isFlipping = false;
    }
}