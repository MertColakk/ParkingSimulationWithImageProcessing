using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

public static class AlazCV
{
    #region CACHED DATA
    private static float[] _gaussianKernel;
    private static int _cachedKernelSize = -1;
    
    // Sobel kernels (3x3)
    private static readonly int[] SobelX = { -1, 0, 1, -2, 0, 2, -1, 0, 1 };
    private static readonly int[] SobelY = { -1, -2, -1, 0, 0, 0, 1, 2, 1 };
    #endregion

    #region PUBLIC FIELDS
    
    #endregion

    #region I/O
    public static Mat ReadImage(Texture2D texture)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));
        return new Mat(texture);
    }
    
    public static void WriteImage(Mat img, string path, int jpgQuality = 100)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        if (string.IsNullOrEmpty(path))
            throw new ArgumentNullException(nameof(path));
        
        byte[] bytes;
        string extension = Path.GetExtension(path).ToLowerInvariant();
        
        if (extension == ".jpg" || extension == ".jpeg")
            bytes = img.EncodeToJPG(jpgQuality);
        else
            bytes = img.EncodeToPNG();
        
        string directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            Directory.CreateDirectory(directory);
        
        File.WriteAllBytes(path, bytes);
    }
    #endregion

    #region CROP
    public static Mat CropImage(Mat img, float cropRatio=70f)
    {
        if(img == null || img.IsEmpty)
            return null;

        int newHeight = Mathf.RoundToInt(img.Height * (cropRatio / 100f));
    
        if (newHeight <= 0) newHeight = 1;

        int startY = 0; 

        return img.GetROI(0, startY, img.Width, newHeight);
    }
    #endregion

    #region COLOR CONVERSION
    public static Mat ToGray(Mat img)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int length = srcPixels.Length;
        for (int i = 0; i < length; i++)
        {
            Color32 c = srcPixels[i];
            byte gray = (byte)((c.r * 77 + c.g * 150 + c.b * 29) >> 8);
            dstPixels[i] = new Color32(gray, gray, gray, c.a);
        }
        
        return result;
    }
    
    public static Mat Invert(Mat img)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int length = srcPixels.Length;
        for (int i = 0; i < length; i++)
        {
            Color32 c = srcPixels[i];
            dstPixels[i] = new Color32((byte)(255 - c.r), (byte)(255 - c.g), (byte)(255 - c.b), c.a);
        }
        
        return result;
    }
    #endregion

    #region BLUR
    public static Mat GaussianBlur(Mat img, int ksize = 3, float sigma = 0f)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        if (ksize % 2 == 0)
            ksize++;
        if (ksize < 3)
            ksize = 3;
        
        _InitGaussianKernel(ksize, sigma);
        
        int width = img.Width;
        int height = img.Height;
        int radius = ksize / 2;
        
        Mat temp = new Mat(width, height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] tempPixels = temp.GetRawPixels();
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float r = 0, g = 0, b = 0;
                
                for (int k = -radius; k <= radius; k++)
                {
                    int sx = Mathf.Clamp(x + k, 0, width - 1);
                    Color32 c = srcPixels[y * width + sx];
                    float weight = _gaussianKernel[k + radius];
                    r += c.r * weight;
                    g += c.g * weight;
                    b += c.b * weight;
                }
                
                tempPixels[y * width + x] = new Color32(
                    (byte)Mathf.Clamp(r, 0, 255),
                    (byte)Mathf.Clamp(g, 0, 255),
                    (byte)Mathf.Clamp(b, 0, 255),
                    srcPixels[y * width + x].a
                );
            }
        }
        
        Mat result = new Mat(width, height);
        Color32[] dstPixels = result.GetRawPixels();
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float r = 0, g = 0, b = 0;
                
                for (int k = -radius; k <= radius; k++)
                {
                    int sy = Mathf.Clamp(y + k, 0, height - 1);
                    Color32 c = tempPixels[sy * width + x];
                    float weight = _gaussianKernel[k + radius];
                    r += c.r * weight;
                    g += c.g * weight;
                    b += c.b * weight;
                }
                
                dstPixels[y * width + x] = new Color32(
                    (byte)Mathf.Clamp(r, 0, 255),
                    (byte)Mathf.Clamp(g, 0, 255),
                    (byte)Mathf.Clamp(b, 0, 255),
                    tempPixels[y * width + x].a
                );
            }
        }
        
        return result;
    }
    
    public static Mat BoxBlur(Mat img, int ksize = 3)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        if (ksize % 2 == 0) ksize++;
        if (ksize < 3) ksize = 3;
        
        int width = img.Width;
        int height = img.Height;
        int radius = ksize / 2;
        float kernelArea = ksize * ksize;
        
        Mat result = new Mat(width, height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int r = 0, g = 0, b = 0;
                
                for (int ky = -radius; ky <= radius; ky++)
                {
                    for (int kx = -radius; kx <= radius; kx++)
                    {
                        int sx = Mathf.Clamp(x + kx, 0, width - 1);
                        int sy = Mathf.Clamp(y + ky, 0, height - 1);
                        Color32 c = srcPixels[sy * width + sx];
                        r += c.r;
                        g += c.g;
                        b += c.b;
                    }
                }
                
                dstPixels[y * width + x] = new Color32(
                    (byte)(r / kernelArea),
                    (byte)(g / kernelArea),
                    (byte)(b / kernelArea),
                    srcPixels[y * width + x].a
                );
            }
        }
        
        return result;
    }
    #endregion

    #region EDGE DETECTION
    public static Mat SobelFilter(Mat img)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat gray = ToGray(img);
        
        int width = gray.Width;
        int height = gray.Height;
        
        Mat result = new Mat(width, height);
        Color32[] srcPixels = gray.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        for (int y = 1; y < height - 1; y++)
        {
            for (int x = 1; x < width - 1; x++)
            {
                int gx = 0, gy = 0;
                int ki = 0;
                
                for (int ky = -1; ky <= 1; ky++)
                {
                    for (int kx = -1; kx <= 1; kx++)
                    {
                        byte pixelValue = srcPixels[(y + ky) * width + (x + kx)].r;
                        gx += pixelValue * SobelX[ki];
                        gy += pixelValue * SobelY[ki];
                        ki++;
                    }
                }
                
                int magnitude = (int)Mathf.Sqrt(gx * gx + gy * gy);
                byte mag = (byte)Mathf.Clamp(magnitude, 0, 255);
                
                dstPixels[y * width + x] = new Color32(mag, mag, mag, 255);
            }
        }
        
        return result;
    }
    
    public static Mat CannyEdge(Mat img, int lowThreshold = 50, int highThreshold = 150)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat blurred = GaussianBlur(img, 5);
        
        Mat gray = ToGray(blurred);
        int width = gray.Width;
        int height = gray.Height;
        
        float[] gradMag = new float[width * height];
        float[] gradDir = new float[width * height];
        Color32[] grayPixels = gray.GetRawPixels();
        
        for (int y = 1; y < height - 1; y++)
        {
            for (int x = 1; x < width - 1; x++)
            {
                int gx = 0, gy = 0;
                int ki = 0;
                
                for (int ky = -1; ky <= 1; ky++)
                {
                    for (int kx = -1; kx <= 1; kx++)
                    {
                        byte pixelValue = grayPixels[(y + ky) * width + (x + kx)].r;
                        gx += pixelValue * SobelX[ki];
                        gy += pixelValue * SobelY[ki];
                        ki++;
                    }
                }
                
                gradMag[y * width + x] = Mathf.Sqrt(gx * gx + gy * gy);
                gradDir[y * width + x] = Mathf.Atan2(gy, gx) * Mathf.Rad2Deg;
            }
        }
        
        Mat result = new Mat(width, height);
        Color32[] dstPixels = result.GetRawPixels();
        
        for (int y = 1; y < height - 1; y++)
        {
            for (int x = 1; x < width - 1; x++)
            {
                float mag = gradMag[y * width + x];
                float angle = gradDir[y * width + x];
                
                if (angle < 0) angle += 180;
                
                float n1, n2;
                
                if ((angle >= 0 && angle < 22.5f) || (angle >= 157.5f && angle <= 180))
                {
                    n1 = gradMag[y * width + x - 1];
                    n2 = gradMag[y * width + x + 1];
                }
                else if (angle >= 22.5f && angle < 67.5f)
                {
                    n1 = gradMag[(y - 1) * width + x + 1];
                    n2 = gradMag[(y + 1) * width + x - 1];
                }
                else if (angle >= 67.5f && angle < 112.5f)
                {
                    n1 = gradMag[(y - 1) * width + x];
                    n2 = gradMag[(y + 1) * width + x];
                }
                else
                {
                    n1 = gradMag[(y - 1) * width + x - 1];
                    n2 = gradMag[(y + 1) * width + x + 1];
                }
                
                if (mag >= n1 && mag >= n2 && mag >= lowThreshold)
                {
                    byte val = mag >= highThreshold ? (byte)255 : (byte)127;
                    dstPixels[y * width + x] = new Color32(val, val, val, 255);
                }
            }
        }
        
        for (int y = 1; y < height - 1; y++)
        {
            for (int x = 1; x < width - 1; x++)
            {
                if (dstPixels[y * width + x].r == 127)
                {
                    bool connected = false;
                    for (int ky = -1; ky <= 1 && !connected; ky++)
                    {
                        for (int kx = -1; kx <= 1 && !connected; kx++)
                        {
                            if (dstPixels[(y + ky) * width + (x + kx)].r == 255)
                                connected = true;
                        }
                    }
                    
                    if (connected)
                        dstPixels[y * width + x] = new Color32(255, 255, 255, 255);
                    else
                        dstPixels[y * width + x] = new Color32(0, 0, 0, 255);
                }
            }
        }
        
        return result;
    }
    #endregion

    #region THRESHOLDING
    public static Mat ApplyBinaryThreshold(Mat img, int threshold = 150)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int length = srcPixels.Length;
        for (int i = 0; i < length; i++)
        {
            Color32 c = srcPixels[i];
            // Use grayscale value for comparison
            int gray = (c.r * 77 + c.g * 150 + c.b * 29) >> 8;
            byte val = gray > threshold ? (byte)255 : (byte)0;
            dstPixels[i] = new Color32(val, val, val, c.a);
        }
        
        return result;
    }
    
    public static Mat ApplyBinaryThresholdInv(Mat img, int threshold = 150)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int length = srcPixels.Length;
        for (int i = 0; i < length; i++)
        {
            Color32 c = srcPixels[i];
            int gray = (c.r * 77 + c.g * 150 + c.b * 29) >> 8;
            byte val = gray > threshold ? (byte)0 : (byte)255;
            dstPixels[i] = new Color32(val, val, val, c.a);
        }
        
        return result;
    }
    
    public static Mat AdaptiveThreshold(Mat img, int blockSize = 11, int C = 2)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        if (blockSize % 2 == 0) blockSize++;
        int radius = blockSize / 2;
        
        Mat gray = ToGray(img);
        Mat result = new Mat(img.Width, img.Height);
        
        Color32[] srcPixels = gray.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int width = img.Width;
        int height = img.Height;
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // Calculate local mean
                int sum = 0;
                int count = 0;
                
                for (int ky = -radius; ky <= radius; ky++)
                {
                    for (int kx = -radius; kx <= radius; kx++)
                    {
                        int sx = Mathf.Clamp(x + kx, 0, width - 1);
                        int sy = Mathf.Clamp(y + ky, 0, height - 1);
                        sum += srcPixels[sy * width + sx].r;
                        count++;
                    }
                }
                
                int localThreshold = (sum / count) - C;
                int pixelValue = srcPixels[y * width + x].r;
                byte val = pixelValue > localThreshold ? (byte)255 : (byte)0;
                dstPixels[y * width + x] = new Color32(val, val, val, 255);
            }
        }
        
        return result;
    }
    #endregion

    #region MORPHOLOGICAL OPERATIONS
    public static Mat Dilate(Mat img, int ksize = 3)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        if (ksize % 2 == 0) ksize++;
        int radius = ksize / 2;
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int width = img.Width;
        int height = img.Height;
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte maxVal = 0;
                
                for (int ky = -radius; ky <= radius; ky++)
                {
                    for (int kx = -radius; kx <= radius; kx++)
                    {
                        int sx = Mathf.Clamp(x + kx, 0, width - 1);
                        int sy = Mathf.Clamp(y + ky, 0, height - 1);
                        byte val = srcPixels[sy * width + sx].r;
                        if (val > maxVal) maxVal = val;
                    }
                }
                
                dstPixels[y * width + x] = new Color32(maxVal, maxVal, maxVal, 255);
            }
        }
        
        return result;
    }
    
    public static Mat Erode(Mat img, int ksize = 3)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        if (ksize % 2 == 0) ksize++;
        int radius = ksize / 2;
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int width = img.Width;
        int height = img.Height;
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte minVal = 255;
                
                for (int ky = -radius; ky <= radius; ky++)
                {
                    for (int kx = -radius; kx <= radius; kx++)
                    {
                        int sx = Mathf.Clamp(x + kx, 0, width - 1);
                        int sy = Mathf.Clamp(y + ky, 0, height - 1);
                        byte val = srcPixels[sy * width + sx].r;
                        if (val < minVal) minVal = val;
                    }
                }
                
                dstPixels[y * width + x] = new Color32(minVal, minVal, minVal, 255);
            }
        }
        
        return result;
    }
    
    public static Mat Opening(Mat img, int ksize = 3)
    {
        return Dilate(Erode(img, ksize), ksize);
    }
    
    public static Mat Closing(Mat img, int ksize = 3)
    {
        return Erode(Dilate(img, ksize), ksize);
    }
    #endregion

    #region GEOMETRIC TRANSFORMATIONS
    public static Mat Resize(Mat img, int newWidth, int newHeight)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(newWidth, newHeight);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        float xRatio = (float)(img.Width - 1) / newWidth;
        float yRatio = (float)(img.Height - 1) / newHeight;
        
        for (int y = 0; y < newHeight; y++)
        {
            for (int x = 0; x < newWidth; x++)
            {
                float gx = x * xRatio;
                float gy = y * yRatio;
                int gxi = (int)gx;
                int gyi = (int)gy;
                float fx = gx - gxi;
                float fy = gy - gyi;
                
                int gxi1 = Mathf.Min(gxi + 1, img.Width - 1);
                int gyi1 = Mathf.Min(gyi + 1, img.Height - 1);
                
                Color32 c00 = srcPixels[gyi * img.Width + gxi];
                Color32 c10 = srcPixels[gyi * img.Width + gxi1];
                Color32 c01 = srcPixels[gyi1 * img.Width + gxi];
                Color32 c11 = srcPixels[gyi1 * img.Width + gxi1];
                
                // Bilinear interpolation
                byte r = (byte)((c00.r * (1 - fx) * (1 - fy) + c10.r * fx * (1 - fy) +
                                 c01.r * (1 - fx) * fy + c11.r * fx * fy));
                byte g = (byte)((c00.g * (1 - fx) * (1 - fy) + c10.g * fx * (1 - fy) +
                                 c01.g * (1 - fx) * fy + c11.g * fx * fy));
                byte b = (byte)((c00.b * (1 - fx) * (1 - fy) + c10.b * fx * (1 - fy) +
                                 c01.b * (1 - fx) * fy + c11.b * fx * fy));
                byte a = (byte)((c00.a * (1 - fx) * (1 - fy) + c10.a * fx * (1 - fy) +
                                 c01.a * (1 - fx) * fy + c11.a * fx * fy));
                
                dstPixels[y * newWidth + x] = new Color32(r, g, b, a);
            }
        }
        
        return result;
    }
    
    public static Mat FlipHorizontal(Mat img)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int width = img.Width;
        int height = img.Height;
        
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                dstPixels[y * width + x] = srcPixels[y * width + (width - 1 - x)];

        return result;
    }
    

    public static Mat FlipVertical(Mat img)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int width = img.Width;
        int height = img.Height;
        
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                dstPixels[y * width + x] = srcPixels[(height - 1 - y) * width + x];
            
        return result;
    }
    
    public static Mat Rotate90CW(Mat img)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Height, img.Width);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int srcWidth = img.Width;
        int srcHeight = img.Height;
        
        for (int y = 0; y < srcHeight; y++)
            for (int x = 0; x < srcWidth; x++)
                dstPixels[x * srcHeight + (srcHeight - 1 - y)] = srcPixels[y * srcWidth + x];
        
        return result;
    }
    
    public static Mat Rotate90CCW(Mat img)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Height, img.Width);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int srcWidth = img.Width;
        int srcHeight = img.Height;
        
        for (int y = 0; y < srcHeight; y++)
            for (int x = 0; x < srcWidth; x++)
                dstPixels[(srcWidth - 1 - x) * srcHeight + y] = srcPixels[y * srcWidth + x];

        return result;
    }
    #endregion

    #region CONTRAST & BRIGHTNESS
    public static Mat AdjustBrightnessContrast(Mat img, float alpha = 1.0f, int beta = 0)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] srcPixels = img.GetRawPixels();
        Color32[] dstPixels = result.GetRawPixels();
        
        int length = srcPixels.Length;
        for (int i = 0; i < length; i++)
        {
            Color32 c = srcPixels[i];
            int r = Mathf.Clamp((int)(c.r * alpha + beta), 0, 255);
            int g = Mathf.Clamp((int)(c.g * alpha + beta), 0, 255);
            int b = Mathf.Clamp((int)(c.b * alpha + beta), 0, 255);
            dstPixels[i] = new Color32((byte)r, (byte)g, (byte)b, c.a);
        }
        
        return result;
    }
    
    public static Mat Normalize(Mat img)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Color32[] srcPixels = img.GetRawPixels();
        
        // Find min and max values
        int minVal = 255, maxVal = 0;
        for (int i = 0; i < srcPixels.Length; i++)
        {
            int gray = (srcPixels[i].r + srcPixels[i].g + srcPixels[i].b) / 3;
            if (gray < minVal) minVal = gray;
            if (gray > maxVal) maxVal = gray;
        }
        
        if (maxVal == minVal)
            return img.Clone();
        
        float scale = 255f / (maxVal - minVal);
        
        Mat result = new Mat(img.Width, img.Height);
        Color32[] dstPixels = result.GetRawPixels();
        
        for (int i = 0; i < srcPixels.Length; i++)
        {
            Color32 c = srcPixels[i];
            byte r = (byte)Mathf.Clamp((c.r - minVal) * scale, 0, 255);
            byte g = (byte)Mathf.Clamp((c.g - minVal) * scale, 0, 255);
            byte b = (byte)Mathf.Clamp((c.b - minVal) * scale, 0, 255);
            dstPixels[i] = new Color32(r, g, b, c.a);
        }
        
        return result;
    }
    #endregion

    #region PRIVATE METHODS
    private static void _InitGaussianKernel(int ksize, float sigma = 0f)
    {
        if (ksize == _cachedKernelSize && _gaussianKernel != null)
            return;
        
        _cachedKernelSize = ksize;
        _gaussianKernel = new float[ksize];
        
        if (sigma <= 0)
            sigma = 0.3f * ((ksize - 1) * 0.5f - 1) + 0.8f;
        
        int radius = ksize / 2;
        float sum = 0;
        
        for (int i = 0; i < ksize; i++)
        {
            int x = i - radius;
            _gaussianKernel[i] = Mathf.Exp(-(x * x) / (2 * sigma * sigma));
            sum += _gaussianKernel[i];
        }
        
        for (int i = 0; i < ksize; i++)
            _gaussianKernel[i] /= sum;
        
    }
    #endregion

    #region LANE DETECTION
    
    // Şerit tespiti varsayılan ayarları
    public const int DEFAULT_MIN_LANE_WIDTH = 2;      // Minimum şerit genişliği (piksel)
    public const int DEFAULT_MIN_LANE_GAP = 40;       // İki şerit arası minimum mesafe (piksel)
    
    /// <summary>
    /// İki şerit çizgisi arasındaki merkezi bulur ve konum hatasını hesaplar.
    /// Basitleştirilmiş algoritma: Görüntüdeki EN SOLDAKI ve EN SAĞDAKI beyaz bölgeleri bulur.
    /// </summary>
    public static Mat FindLaneCenter(Mat img, out int centerX, out int centerY, out float positionError, 
        int scanY = -1, 
        int minLaneWidth = DEFAULT_MIN_LANE_WIDTH, 
        int maxLaneWidth = 999,
        int minLaneGap = DEFAULT_MIN_LANE_GAP,
        int numScanLines = 5)
    {
        if (img == null || img.IsEmpty)
            throw new ArgumentNullException(nameof(img));
        
        Mat result = img.Clone();
        int width = img.Width;
        int height = img.Height;
        
        // Tarama pozisyonu: görüntünün alt yarısı
        if (scanY < 0)
            scanY = height * 3 / 4;
        
        scanY = Mathf.Clamp(scanY, 0, height - 1);
        
        Color32[] pixels = img.GetRawPixels();
        int imageCenterX = width / 2;
        
        // EN SOLDAKI beyaz bölgeyi bul (soldan sağa tara)
        int leftLaneX = -1;
        for (int x = 0; x < width / 2; x++)
        {
            if (pixels[scanY * width + x].r > 128)
            {
                // Beyaz bölgenin merkezini bul
                int startX = x;
                while (x < width && pixels[scanY * width + x].r > 128)
                    x++;
                int regionWidth = x - startX;
                
                if (regionWidth >= minLaneWidth)
                {
                    leftLaneX = (startX + x) / 2;
                    break; // İlk geçerli bölgeyi bulduk
                }
            }
        }
        
        // EN SAĞDAKI beyaz bölgeyi bul (sağdan sola tara)
        int rightLaneX = -1;
        for (int x = width - 1; x >= width / 2; x--)
        {
            if (pixels[scanY * width + x].r > 128)
            {
                // Beyaz bölgenin merkezini bul
                int endX = x;
                while (x >= 0 && pixels[scanY * width + x].r > 128)
                    x--;
                int regionWidth = endX - x;
                
                if (regionWidth >= minLaneWidth)
                {
                    rightLaneX = (x + endX) / 2;
                    break; // İlk geçerli bölgeyi bulduk
                }
            }
        }
        
        // İki şerit de bulunduysa ve aralarında yeterli mesafe varsa
        if (leftLaneX >= 0 && rightLaneX >= 0 && (rightLaneX - leftLaneX) >= minLaneGap)
        {
            centerX = (leftLaneX + rightLaneX) / 2;
            centerY = scanY;
            
            // Konum hatası hesapla: -1 (sol) ile +1 (sağ) arası
            positionError = (float)(centerX - imageCenterX) / (width / 2);
            
            // Sol şerit çizgisini yeşil nokta ile işaretle
            DrawCircle(result, leftLaneX, scanY, 5, new Color32(0, 255, 0, 255));
            
            // Sağ şerit çizgisini yeşil nokta ile işaretle
            DrawCircle(result, rightLaneX, scanY, 5, new Color32(0, 255, 0, 255));
            
            // Merkezi kırmızı nokta ile işaretle
            DrawCircle(result, centerX, centerY, 8, new Color32(255, 0, 0, 255));
            
            // Görüntü merkezini mavi nokta ile işaretle (referans)
            DrawCircle(result, imageCenterX, scanY, 4, new Color32(0, 0, 255, 255));
            
            // Merkez ile görüntü merkezi arasında çizgi çiz
            DrawLine(result, imageCenterX, scanY, centerX, scanY, new Color32(255, 255, 0, 255));
            
            // Şerit aralığını göster
            DrawLine(result, leftLaneX, scanY, rightLaneX, scanY, new Color32(0, 255, 255, 255));
        }
        else
        {
            // Şeritler bulunamadı
            centerX = imageCenterX;
            centerY = scanY;
            positionError = 0f;
            
            // Görüntü merkezini mavi nokta ile işaretle
            DrawCircle(result, imageCenterX, scanY, 4, new Color32(0, 0, 255, 255));
        }
        
        return result;
    }
    
    public static void DrawCircle(Mat img, int cx, int cy, int radius, Color32 color)
    {
        if (img == null || img.IsEmpty) return;
        
        int width = img.Width;
        int height = img.Height;
        
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                if (x * x + y * y <= radius * radius)
                {
                    int px = cx + x;
                    int py = cy + y;
                    
                    if (px >= 0 && px < width && py >= 0 && py < height)
                        img.SetPixel(px, py, color);
                }
            }
        }
    }
    
    public static void DrawLine(Mat img, int x0, int y0, int x1, int y1, Color32 color, int thickness = 2)
    {
        if (img == null || img.IsEmpty) return;
        
        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;
        
        while (true)
        {
            for (int t = -thickness / 2; t <= thickness / 2; t++)
            {
                if (dx > dy)
                    if (y0 + t >= 0 && y0 + t < img.Height && x0 >= 0 && x0 < img.Width)
                        img.SetPixel(x0, y0 + t, color);
                else
                    if (x0 + t >= 0 && x0 + t < img.Width && y0 >= 0 && y0 < img.Height)
                        img.SetPixel(x0 + t, y0, color);
            }
            
            if (x0 == x1 && y0 == y1) break;
            
            int e2 = 2 * err;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }
            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }
    #endregion
}