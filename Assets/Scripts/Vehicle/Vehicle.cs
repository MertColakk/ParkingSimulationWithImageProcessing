using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Vehicle : MonoBehaviour, ITickable
{
    #region MODULES
    private Driving driving;
    private ParkCamera parkcam;
    #endregion

    #region VARIABLES
    [Header("Camera & Display")]
    [SerializeField] private Camera parkingCamera;
    [SerializeField] private RawImage processedDisplay;
    [SerializeField] private int cameraWidth = 256;
    [SerializeField] private int cameraHeight = 256;
    [SerializeField] private bool CropImage = true;
    [SerializeField] private bool GrayScale = true;
    [SerializeField] private bool GaussianBlur = true;
    [SerializeField] private bool CannyEdge = true;
    [SerializeField] private bool BinaryThreshold = true;
    [SerializeField] private bool Morphology = true;
    
    // Şerit tespiti ayarları
    private const int minLaneWidth = 2;        // Minimum şerit genişliği
    private const int maxLaneWidth = 999;      // Maksimum şerit genişliği (sınırsız)
    private const int minLaneGap = 40;         // İki şerit arası minimum mesafe
    private const int numScanLines = 5;        // Tarama satırı sayısı
    
    [Header("Debug")]
    [SerializeField] private bool showPositionError = false;

    [Header("Wheel Modules")]
    [SerializeField] private Transform frontWheelModule;
    [SerializeField] private Transform backWheelModule;

    [Header("Physics")]
    [SerializeField] private Rigidbody vehicleRigidbody;

    [Header("Driving Settings")]
    [SerializeField] private float maxSpeed = 15f;
    [SerializeField] private float acceleration = 8f;
    [SerializeField] private float deceleration = 12f;
    [SerializeField] private float turnSpeed = 80f;
    [SerializeField] private float turnSmoothness = 5f;
    #endregion
    
    #region ON START/STOP
    private void OnEnable()
    {
        TickManager.Instance.RegisterTickable(this);

        driving = new Driving(
            transform,
            frontWheelModule, 
            backWheelModule, 
            vehicleRigidbody,
            maxSpeed,
            acceleration,
            deceleration,
            turnSpeed,
            turnSmoothness
        );

        parkcam = new ParkCamera(parkingCamera, 
            processedDisplay,
            cameraWidth,
            cameraHeight
        );
    }

    private void OnDisable()
    {
        parkcam?.Dispose();
        TickManager.Instance.UnregisterTickable(this);
    }
    #endregion

    #region TICK
    public void Tick(float dt)
    {
        // J tuşu ile otopark modunu aç/kapa
        if (Input.GetKeyDown(KeyCode.J))
        {
            driving?.ToggleAutoPark();
        }
        
        // Kamera görüntüsünü işle
        parkcam?.Tick(dt, CropImage, GrayScale, GaussianBlur, CannyEdge, BinaryThreshold, Morphology,
            minLaneWidth, maxLaneWidth, minLaneGap, numScanLines);
        
        // Driving modülünü çalıştır
        if (driving != null)
        {
            if (driving.IsAutoParking())
            {
                // Otopark modunda: PID ile şerit merkezine git
                float positionError = parkcam?.GetPositionError() ?? 0f;
                bool lanesDetected = parkcam?.AreLanesDetected() ?? false;
                driving.AutoParkTick(positionError, lanesDetected, dt);
            }
            else
            {
                // Manuel modda: Normal sürüş
                driving.HandleInput();
                driving.Tick(dt);
            }
        }
        
        // Debug çıktısı
        if (showPositionError && parkcam != null)
        {
            float error = parkcam.GetPositionError();
            bool detected = parkcam.AreLanesDetected();
            
            if (detected)
            {
                string direction = error < 0 ? "SOL" : (error > 0 ? "SAĞ" : "MERKEZ");
                Debug.Log($"[Lane] Konum Hatası: {error:F3} ({direction}) | Merkez: ({parkcam.GetLaneCenterX()}, {parkcam.GetLaneCenterY()})");
            }
        }
    }
    #endregion

    #region GETTERS
    public Transform GetFrontWheelModule() => frontWheelModule;
    public Transform GetBackWheelModule() => backWheelModule;
    public Rigidbody GetRigidbody() => vehicleRigidbody;
    public Driving GetDriving() => driving;
    public ParkCamera GetParkCamera() => parkcam;
    public float GetLanePositionError() => parkcam?.GetPositionError() ?? 0f;
    public bool AreLanesDetected() => parkcam?.AreLanesDetected() ?? false;
    public bool IsAutoParking() => driving?.IsAutoParking() ?? false;
    #endregion
}

