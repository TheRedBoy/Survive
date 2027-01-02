param(
    [ValidateSet(
        'AR01-05', 'AR06-10',
        'SG01-05', 'SG06-10',
        'SMG01-05', 'SMG06-10',
        'HG01-05', 'HG06-10',
        'MG01-05', 'MG06-10',
        'SR01-05', 'SR06-10',
        'RL01-05', 'RL06-10',
        'GR01-05', 'GR06-10',
        'GL01-05', 'GL06-10'
    )]
    [string[]] $Sheet = @('AR01-05', 'AR06-10', 'SG01-05', 'SMG01-05', 'SMG06-10', 'HG01-05')
)

$ErrorActionPreference = 'Stop'

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class ArsenalSheetValidator
{
    public static string Validate(string name, string path)
    {
        using (Bitmap bitmap = new Bitmap(path))
        {
            if (bitmap.RawFormat.Guid != ImageFormat.Png.Guid ||
                !Image.IsAlphaPixelFormat(bitmap.PixelFormat))
            {
                throw new Exception(name + " requires a PNG with an alpha channel.");
            }

            int width = bitmap.Width;
            int height = bitmap.Height;
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buf = new byte[stride * height];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            bitmap.UnlockBits(data);

            List<int[]> bands = new List<int[]>();
            int bottom = -1;
            long clearPixels = 0;
            int gapThreshold = Math.Max(1, (int)Math.Ceiling(height * 0.005));

            for (int y = 0; y < height; y++)
            {
                int row = y * stride;
                int first = width;
                int last = -1;
                for (int x = 0; x < width; x++)
                {
                    byte alpha = buf[row + x * 4 + 3];
                    if (alpha == 0) clearPixels++;
                    if (alpha < 32) continue;
                    if (first == width) first = x;
                    last = x;
                }
                if (last < 0) continue;
                if (first == 0 || last == width - 1 || y == 0 || y == height - 1)
                {
                    throw new Exception(string.Format("{0} has visible artwork touching the edge at row {1}.", name, y));
                }
                if (bottom < 0 || (y - bottom - 1) >= gapThreshold)
                {
                    bands.Add(new int[] { y, first, last, 1 });
                }
                int[] cur = bands[bands.Count - 1];
                cur[1] = Math.Min(first, cur[1]);
                cur[2] = Math.Max(last, cur[2]);
                bottom = y;
                cur[3] = bottom - cur[0] + 1;
            }

            if (clearPixels < (long)(width * height * 0.10))
                throw new Exception(name + " lacks a transparent background.");
            if (bands.Count != 5)
                throw new Exception(string.Format("{0} has {1} bands. Expected five separated weapons.", name, bands.Count));

            bool isHandgun = name.StartsWith("HG", StringComparison.OrdinalIgnoreCase);
            bool isGrenade = name.StartsWith("GR", StringComparison.OrdinalIgnoreCase);
            bool isSmg = name.StartsWith("SMG", StringComparison.OrdinalIgnoreCase);

            double minWidthRatio = isGrenade ? 0.08 : (isHandgun ? 0.22 : 0.40);
            double minAspect = isGrenade ? 0.45 : (isHandgun ? 1.02 : (isSmg ? 1.75 : 2.0));
            double minHeightRatio = (isHandgun || isGrenade) ? 0.04 : 0.03;

            foreach (int[] band in bands)
            {
                int span = band[2] - band[1] + 1;
                int bh = band[3];
                if (span < width * minWidthRatio || span < minAspect * bh || bh < height * minHeightRatio)
                {
                    throw new Exception(string.Format("{0} had unexpected bounds at row {1}: {2}x{3}.", name, band[0], span, bh));
                }
            }

            return string.Format("PASS {0}.png ({1}x{2}, five separated weapons)", name, width, height);
        }
    }
}
"@

foreach ($name in $Sheet) {
    $path = Join-Path $PSScriptRoot "../../ArtReview/Weapons/Arsenal/$name.png"
    $resolved = (Resolve-Path -LiteralPath $path).Path
    Write-Output ([ArsenalSheetValidator]::Validate($name, $resolved))
}
