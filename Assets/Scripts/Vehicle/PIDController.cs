using UnityEngine;

/// <summary>
/// PID (Proportional-Integral-Derivative) Kontrolcü
/// Otonom park sistemi için direksiyon kontrolü sağlar
/// </summary>
public class PIDController
{
    // PID katsayıları
    private float kP;  // Proportional (Oransal)
    private float kI;  // Integral (Bütünleyici)
    private float kD;  // Derivative (Türevsel)
    
    // İç durum değişkenleri
    private float integral;
    private float previousError;
    private float lastTime;
    
    // Sınırlar
    private float integralMin = -1f;
    private float integralMax = 1f;
    private float outputMin = -1f;
    private float outputMax = 1f;
    
    /// <summary>
    /// PID Kontrolcü oluşturur
    /// </summary>
    /// <param name="kP">Proportional katsayısı (anlık hata tepkisi)</param>
    /// <param name="kI">Integral katsayısı (birikmiş hata düzeltmesi)</param>
    /// <param name="kD">Derivative katsayısı (hata değişim hızı)</param>
    public PIDController(float kP = 1.0f, float kI = 0.0f, float kD = 0.1f)
    {
        this.kP = kP;
        this.kI = kI;
        this.kD = kD;
        Reset();
    }
    
    /// <summary>
    /// PID kontrolcüyü sıfırlar
    /// </summary>
    public void Reset()
    {
        integral = 0f;
        previousError = 0f;
        lastTime = Time.time;
    }
    
    /// <summary>
    /// PID hesaplaması yapar
    /// </summary>
    /// <param name="error">Hedef ile mevcut değer arasındaki fark</param>
    /// <param name="deltaTime">Geçen süre</param>
    /// <returns>Kontrol çıktısı (-1 ile 1 arası)</returns>
    public float Calculate(float error, float deltaTime)
    {
        if (deltaTime <= 0f)
            deltaTime = 0.016f; // ~60 FPS varsayımı
        
        // Proportional (Oransal) - Anlık hata
        float proportional = error * kP;
        
        // Integral (Bütünleyici) - Birikmiş hata
        integral += error * deltaTime;
        integral = Mathf.Clamp(integral, integralMin, integralMax);
        float integralTerm = integral * kI;
        
        // Derivative (Türevsel) - Hata değişim hızı
        float derivative = (error - previousError) / deltaTime;
        float derivativeTerm = derivative * kD;
        
        previousError = error;
        
        // Toplam çıktı
        float output = proportional + integralTerm + derivativeTerm;
        
        // Çıktıyı sınırla
        return Mathf.Clamp(output, outputMin, outputMax);
    }
    
    /// <summary>
    /// PID katsayılarını günceller
    /// </summary>
    public void SetGains(float kP, float kI, float kD)
    {
        this.kP = kP;
        this.kI = kI;
        this.kD = kD;
    }
    
    /// <summary>
    /// Çıktı sınırlarını ayarlar
    /// </summary>
    public void SetOutputLimits(float min, float max)
    {
        outputMin = min;
        outputMax = max;
    }
    
    /// <summary>
    /// Integral sınırlarını ayarlar (wind-up önleme)
    /// </summary>
    public void SetIntegralLimits(float min, float max)
    {
        integralMin = min;
        integralMax = max;
    }
    
    // Getter'lar
    public float GetKP() => kP;
    public float GetKI() => kI;
    public float GetKD() => kD;
    public float GetIntegral() => integral;
    public float GetPreviousError() => previousError;
}
