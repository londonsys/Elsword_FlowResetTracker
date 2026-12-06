using System.Windows.Forms;
internal static class Program
{
    [STAThread] static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        OpenCvSharp.Cv2.SetNumThreads(1);
        Application.Run(new FlowReset());
    }
}
