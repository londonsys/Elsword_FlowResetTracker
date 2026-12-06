using OpenCvSharp;

// Read the markings on an already recognized Flow icon.
// 1 = plain icon, 2 = yellow x2, 3 = white countdown digits.
static class BuffStage
{
    public static int Read(Mat icon)
    {
        int width = icon.Width;
        int height = icon.Height;
        int yellow = 0;
        int white = 0;
        int yellowArea = 0;
        int whiteArea = 0;

        // The x2 marker is in the top left corner.
        for (int y = 0; y < (int)(height * .42); y++)
        {
            for (int x = 0; x < (int)(width * .53); x++)
            {
                Vec3b pixel = icon.At<Vec3b>(y, x);
                int blue = pixel.Item0;
                int green = pixel.Item1;
                int red = pixel.Item2;
                yellowArea++;
                if (red > 150 && green > 120 && blue < 100 && red - blue > 70)
                {
                    yellow++;
                }
            }
        }

        // The actual countdown is in the bottom right corner.
        for (int y = (int)(height * .63); y < (int)(height * .95); y++)
        {
            for (int x = (int)(width * .48); x < (int)(width * .95); x++)
            {
                Vec3b pixel = icon.At<Vec3b>(y, x);
                int darkest = Math.Min(pixel.Item0, Math.Min(pixel.Item1, pixel.Item2));
                int brightest = Math.Max(pixel.Item0, Math.Max(pixel.Item1, pixel.Item2));
                whiteArea++;
                if (darkest > 145 && brightest - darkest < 65)
                {
                    white++;
                }
            }
        }

        if (white >= Math.Max(3, whiteArea * .035))
        {
            return 3;
        }
        if (yellow >= Math.Max(3, yellowArea * .025))
        {
            return 2;
        }
        return 1;
    }
}
