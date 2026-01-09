using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ParkCamera
{
    #region VARIABLES
    private Camera pc;
    private Mat image;
    private RawImage ri;
    private RenderTexture renderTexture;
    private Texture2D captureTexture;
    
    // Şerit merkezi ve konum hatası
    private int laneCenterX;
    private int laneCenterY;
    private float positionError;
    private bool lanesDetected;
    #endregion

    #region CONSTRUCTOR
    public ParkCamera(Camera pc, RawImage ri, int width = 256, int height = 256)
    {
        this.pc = pc;
        this.ri = ri;
        
        renderTexture = new RenderTexture(width, height, 24);
        renderTexture.Create();
        pc.targetTexture = renderTexture;
        
        captureTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
    }
    #endregion

    #region TICK
    public void Tick(float deltaTime, bool cropImage, bool grayScale, bool gaussianBlur, bool cannyEdge, bool binaryThreshold, bool morphology,
        int minLaneWidth = AlazCV.DEFAULT_MIN_LANE_WIDTH,
        int maxLaneWidth = 999,
        int minLaneGap = AlazCV.DEFAULT_MIN_LANE_GAP,
        int numScanLines = 5)
    {
        RenderTexture.active = renderTexture;
        captureTexture.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
        captureTexture.Apply();
        RenderTexture.active = null;
        
        image = AlazCV.ReadImage(captureTexture);

        if(cropImage)
            image = AlazCV.CropImage(image);

        if (grayScale)
            image = AlazCV.ToGray(image);

        if (gaussianBlur)
            image = AlazCV.GaussianBlur(image, 5);

        if (cannyEdge)
            image = AlazCV.CannyEdge(image, 50, 150);

        if (binaryThreshold)
            image = AlazCV.ApplyBinaryThreshold(image, 100);

        if (morphology)
            image = AlazCV.Closing(image, 3);

        // Şerit merkezi bul ve konum hatasını hesapla
        image = AlazCV.FindLaneCenter(image, out laneCenterX, out laneCenterY, out positionError,
            scanY: -1, 
            minLaneWidth: minLaneWidth, 
            maxLaneWidth: maxLaneWidth, 
            minLaneGap: minLaneGap, 
            numScanLines: numScanLines);
        lanesDetected = (positionError != 0f || laneCenterX != image.Width / 2);

        image.ApplyToRawImage(ri);
    }
    #endregion

    #region PUBLIC API
    public Mat GetCurrentImage() => image;
    
    /// <summary>
    /// Şerit merkez X koordinatını döndürür
    /// </summary>
    public int GetLaneCenterX() => laneCenterX;
    
    /// <summary>
    /// Şerit merkez Y koordinatını döndürür
    /// </summary>
    public int GetLaneCenterY() => laneCenterY;
    
    /// <summary>
    /// Konum hatasını döndürür (-1 ile 1 arası)
    /// Negatif = araç sola kayık, Pozitif = araç sağa kayık
    /// 0 = merkez
    /// </summary>
    public float GetPositionError() => positionError;
    
    /// <summary>
    /// Şeritlerin tespit edilip edilmediğini döndürür
    /// </summary>
    public bool AreLanesDetected() => lanesDetected;
    #endregion

    #region CLEANUP
    public void Dispose()
    {
        if (renderTexture != null)
        {
            renderTexture.Release();
            Object.Destroy(renderTexture);
        }
        if (captureTexture != null)
            Object.Destroy(captureTexture);
    }
    #endregion
}
