using UnityEngine;

public class Driving
{
    #region VARIABLES
    private readonly float maxSpeed;
    private readonly float acceleration;
    private readonly float deceleration;
    private readonly float turnSpeed;
    private readonly float turnSmoothness;

    private Transform vehicleTransform;
    private Transform frontWheelModule;
    private Transform backWheelModule;
    private Rigidbody rb;

    private float currentSpeed = 0f;
    private float currentTurnAngle = 0f;
    private float targetTurnAngle = 0f;

    private float inputVertical = 0f;
    private float inputHorizontal = 0f;

    private Quaternion frontWheelBaseRotation;
    private Quaternion backWheelBaseRotation;
    
    // Otopark değişkenleri
    private bool isAutoParking = false;
    private PIDController steeringPID;
    private float autoParkSpeed = -5f;  // Negatif = Geri git (park yerine doğru)
    #endregion

    #region CONSTRUCTOR
    public Driving(Transform vehicleTransform, Transform frontWheel, Transform backWheel, Rigidbody rigidbody,
                   float maxSpeed = 15f, float acceleration = 8f, float deceleration = 12f, 
                   float turnSpeed = 80f, float turnSmoothness = 5f)
    {
        this.vehicleTransform = vehicleTransform;
        this.frontWheelModule = frontWheel;
        this.backWheelModule = backWheel;
        this.rb = rigidbody;

        this.maxSpeed = maxSpeed;
        this.acceleration = acceleration;
        this.deceleration = deceleration;
        this.turnSpeed = turnSpeed;
        this.turnSmoothness = turnSmoothness;

        if (rb != null)
            rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (frontWheelModule != null)
            frontWheelBaseRotation = frontWheelModule.localRotation;
        if (backWheelModule != null)
            backWheelBaseRotation = backWheelModule.localRotation;

        // PID kontrolcü: kP=2.0, kI=0.1, kD=0.5
        steeringPID = new PIDController(2.0f, 0.1f, 0.5f);

        Debug.Log("[Driving] Initialized");
    }
    #endregion

    #region INPUT
    public void HandleInput()
    {
        inputVertical = 0f;
        inputHorizontal = 0f;

        if (Input.GetKey(KeyCode.W)) inputVertical = 1f;
        else if (Input.GetKey(KeyCode.S)) inputVertical = -1f;

        if (Input.GetKey(KeyCode.A)) inputHorizontal = -1f;
        else if (Input.GetKey(KeyCode.D)) inputHorizontal = 1f;
    }
    #endregion

    #region TICK
    public void Tick(float deltaTime)
    {
        if (rb == null) return;

        if (isAutoParking)
            return; // Otopark modunda manuel sürüş devre dışı
        
        ManualDrive(deltaTime);
    }

    private void ManualDrive(float deltaTime)
    {
        if (Mathf.Abs(inputVertical) > 0.01f)
            currentSpeed = Mathf.MoveTowards(currentSpeed, inputVertical * maxSpeed, acceleration * deltaTime);
        else
            currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, deceleration * deltaTime);

        if (Mathf.Abs(currentSpeed) < 0.5f)
            targetTurnAngle = 0f;
        else
            targetTurnAngle = inputHorizontal * turnSpeed;

        currentTurnAngle = Mathf.Lerp(currentTurnAngle, targetTurnAngle, turnSmoothness * deltaTime);

        ApplyMovement();
        ApplyRotation(deltaTime);
    }
    #endregion

    #region AUTO PARK
    /// <summary>
    /// Otopark modunu başlatır/durdurur
    /// </summary>
    public void ToggleAutoPark()
    {
        isAutoParking = !isAutoParking;
        
        if (isAutoParking)
        {
            steeringPID.Reset();
            Debug.Log("[AutoPark] Otopark modu AKTİF - Araç ileri gidiyor");
        }
        else
        {
            currentSpeed = 0f;
            currentTurnAngle = 0f;
            Debug.Log("[AutoPark] Otopark modu DEVRE DIŞI");
        }
    }
    
    /// <summary>
    /// Otopark tick - Sabit hızla ileri gider, PID ile şerit merkezinde kalır
    /// </summary>
    /// <param name="positionError">Konum hatası (-1 ile 1 arası, 0 = merkez)</param>
    /// <param name="lanesDetected">Şeritler tespit edildi mi?</param>
    /// <param name="deltaTime">Delta time</param>
    public void AutoParkTick(float positionError, bool lanesDetected, float deltaTime)
    {
        if (!isAutoParking) return;
        
        // Her zaman sabit hızla ileri git
        currentSpeed = Mathf.MoveTowards(currentSpeed, autoParkSpeed, acceleration * deltaTime);
        
        if (lanesDetected)
        {
            // PID ile direksiyon açısını hesapla
            // positionError: negatif = sol, pozitif = sağ
            float steeringOutput = steeringPID.Calculate(positionError, deltaTime);
            
            // Direksiyon açısını ayarla
            targetTurnAngle = steeringOutput * turnSpeed;
            currentTurnAngle = Mathf.Lerp(currentTurnAngle, targetTurnAngle, turnSmoothness * deltaTime);
        }
        else
        {
            // Şeritler tespit edilemedi, düz git
            targetTurnAngle = 0f;
            currentTurnAngle = Mathf.Lerp(currentTurnAngle, 0f, turnSmoothness * deltaTime);
        }
        
        ApplyMovement();
        ApplyRotation(deltaTime);
        
        // Debug
        Debug.Log($"[AutoPark] Error: {positionError:F3} | Steering: {currentTurnAngle:F1} | Speed: {currentSpeed:F1}");
    }
    
    /// <summary>
    /// Otopark modunu durdurur
    /// </summary>
    public void StopAutoPark()
    {
        if (isAutoParking)
        {
            isAutoParking = false;
            currentSpeed = 0f;
            currentTurnAngle = 0f;
            Debug.Log("[AutoPark] Otopark modu DURDURULDU");
        }
    }
    #endregion

    #region MOVEMENT
    private void ApplyMovement()
    {
        Vector3 moveDirection = vehicleTransform.right * currentSpeed;
        rb.velocity = new Vector3(moveDirection.x, rb.velocity.y, moveDirection.z);
    }

    private void ApplyRotation(float deltaTime)
    {
        if (Mathf.Abs(currentSpeed) < 0.1f) return; // Duruyorken dönme

        float turnDirection = currentSpeed >= 0 ? 1f : -1f;
        float rotationAmount = currentTurnAngle * turnDirection * deltaTime;
        
        Quaternion turnRotation = Quaternion.Euler(0f, rotationAmount, 0f);
        rb.MoveRotation(rb.rotation * turnRotation);
    }
    #endregion

    #region PUBLIC
    public float GetCurrentSpeed() => currentSpeed;
    public bool IsAutoParking() => isAutoParking;
    public PIDController GetSteeringPID() => steeringPID;
    #endregion
}

