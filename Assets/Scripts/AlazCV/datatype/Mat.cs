using System;
using UnityEngine;
using UnityEngine.UI;

public class Mat
{
    #region PROPERTIES
    private Color32[] pixels;
    
    public int Width { get; private set; }
    public int Height { get; private set; }
    public int Channels => 4;
    public int Length => Width * Height;
    public bool IsEmpty => pixels == null || Length == 0;
    #endregion

    #region CONSTRUCTORS
    public Mat(int width, int height)
    {
        Width = width;
        Height = height;
        pixels = new Color32[width * height];
        
        Color32 black = new Color32(0, 0, 0, 255);
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = black;
    }
    
    public Mat(Texture2D texture)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));
            
        Width = texture.width;
        Height = texture.height;
        pixels = texture.GetPixels32();
    }
    
    public Mat(Color32[] pixelData, int width, int height)
    {
        if (pixelData == null)
            throw new ArgumentNullException(nameof(pixelData));
        if (pixelData.Length != width * height)
            throw new ArgumentException("Pixel data length must equal width * height");
            
        Width = width;
        Height = height;
        pixels = new Color32[pixelData.Length];
        Array.Copy(pixelData, pixels, pixelData.Length);
    }
    
    private Mat(Color32[] pixelData, int width, int height, bool noCopy)
    {
        Width = width;
        Height = height;
        pixels = pixelData;
    }
    #endregion

    #region PIXEL ACCESS
    public Color32 GetPixel(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return new Color32(0, 0, 0, 0);
        return pixels[y * Width + x];
    }
    
    public void SetPixel(int x, int y, Color32 color)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;
        pixels[y * Width + x] = color;
    }
    
    public Color32 GetPixelFlat(int index)
    {
        return pixels[index];
    }
    
    public void SetPixelFlat(int index, Color32 color)
    {
        pixels[index] = color;
    }
    
    public Color32[] GetRawPixels()
    {
        return pixels;
    }

    public int GetIndex(int x, int y)
    {
        return y * Width + x;
    }
    #endregion

    #region CONVERSION METHODS
    public Texture2D ToTexture2D()
    {
        Texture2D texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
    
    public void ApplyToTexture2D(Texture2D texture)
    {
        if (texture.width != Width || texture.height != Height)
            texture.Reinitialize(Width, Height);
        
        texture.SetPixels32(pixels);
        texture.Apply();
    }
    
    public void ApplyToRawImage(RawImage rawImage)
    {
        if (rawImage == null) return;
        
        Texture2D texture = rawImage.texture as Texture2D;
        if (texture == null || texture.width != Width || texture.height != Height)
        {
            texture = ToTexture2D();
            rawImage.texture = texture;
        }
        else
            ApplyToTexture2D(texture);
    }
    
    public byte[] EncodeToPNG()
    {
        return ToTexture2D().EncodeToPNG();
    }
    
    public byte[] EncodeToJPG(int quality = 75)
    {
        return ToTexture2D().EncodeToJPG(quality);
    }
    #endregion

    #region UTILITY METHODS
    public Mat Clone()
    {
        Color32[] newPixels = new Color32[pixels.Length];
        Array.Copy(pixels, newPixels, pixels.Length);
        return new Mat(newPixels, Width, Height, true);
    }
    
    public void Fill(Color32 color)
    {
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = color;
    }
    
    public void CopyFrom(Mat source, int srcX, int srcY, int destX, int destY, int copyWidth, int copyHeight)
    {
        for (int y = 0; y < copyHeight; y++)
        {
            for (int x = 0; x < copyWidth; x++)
            {
                int sx = srcX + x;
                int sy = srcY + y;
                int dx = destX + x;
                int dy = destY + y;
                
                if (sx >= 0 && sx < source.Width && sy >= 0 && sy < source.Height &&
                    dx >= 0 && dx < Width && dy >= 0 && dy < Height)
                    SetPixel(dx, dy, source.GetPixel(sx, sy));
            }
        }
    }
    
    public Mat GetROI(int x, int y, int roiWidth, int roiHeight)
    {
        Mat roi = new Mat(roiWidth, roiHeight);
        for (int ry = 0; ry < roiHeight; ry++)
            for (int rx = 0; rx < roiWidth; rx++)
                roi.SetPixel(rx, ry, GetPixel(x + rx, y + ry));
            
        return roi;
    }
    #endregion
}