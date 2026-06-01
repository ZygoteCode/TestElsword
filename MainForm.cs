using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Threading;
using System;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Text;
using System.Runtime;

public partial class MainForm : Form
{
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern IntPtr LoadCursorFromFile(string path);

    [DllImport("winmm.dll")]
    static extern Int32 mciSendString(string command, StringBuilder buffer, int bufferSize, IntPtr hwndCallback);

    [DllImport("psapi.dll")]
    static extern int EmptyWorkingSet(IntPtr hwProc);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetProcessWorkingSetSize(IntPtr process, UIntPtr minimumWorkingSetSize, UIntPtr maximumWorkingSetSize);

    private Image background_1, logo;

    public Cursor LoadCustomCursor(string path)
    {
        var curs = new Cursor(LoadCursorFromFile(path));
        typeof(Cursor).GetField("ownHandle", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(curs, true);

        return curs;
    }

    public MainForm()
    {
        InitializeComponent();
        Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.RealTime;
        CheckForIllegalCrossThreadCalls = false;

        background_1 = Image.FromFile("resources\\background_1.jpg");
        logo = Image.FromFile("resources\\logo.png");

        StringBuilder sb = new StringBuilder();

        mciSendString("open \"" + ("resources\\music.mp3") + "\" alias main", sb, 0, IntPtr.Zero);
        mciSendString("play main", sb, 0, IntPtr.Zero);

        this.Cursor = LoadCustomCursor("resources\\cursor.cur");

        Thread thread = new Thread(FadeBackground);
        thread.Priority = ThreadPriority.Highest;
        thread.Start();

        Thread thread1 = new Thread(ClearRam);
        thread1.Priority = ThreadPriority.Highest;
        thread1.Start();
    }

    public void ClearRam()
    {
        while (true)
        {
            Thread.Sleep(100);
            EmptyWorkingSet(Process.GetCurrentProcess().Handle);
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration);
            GC.WaitForPendingFinalizers();
            SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (UIntPtr)0xFFFFFFFF, (UIntPtr)0xFFFFFFFF);
        }
    }

    public void FadeBackground()
    {
        float opacity = 0.0F;

        while (true)
        {
            opacity += 0.02F;
            this.BackgroundImage = SetImageOpacity(background_1, opacity);

            if (opacity >= 1.0F)
            {
                Thread thread = new Thread(FadeLogo);
                thread.Priority = ThreadPriority.Highest;
                thread.Start();

                break;
            }
        }
    }

    public void FadeLogo()
    {
        PictureBox pictureBox = new PictureBox();

        pictureBox.Size = new Size(337, 179);
        pictureBox.Location = new Point(466, -10);
        pictureBox.SizeMode = PictureBoxSizeMode.StretchImage;
        pictureBox.BackColor = Color.Transparent;

        this.Invoke((MethodInvoker) delegate ()
        {
            this.Controls.Add(pictureBox);
        });

        float opacity = 0.0F;

        while (true)
        {
            opacity += 0.01F;
            pictureBox.Image = SetImageOpacity(logo, opacity);

            if (opacity >= 1.0F)
            {
                break;
            }
        }
    }

    public Image SetImageOpacity(Image image, float opacity)
    {
        Bitmap bmp = new Bitmap(image.Width, image.Height);

        using (Graphics g = Graphics.FromImage(bmp))
        {
            ColorMatrix matrix = new ColorMatrix();
            matrix.Matrix33 = opacity;
            ImageAttributes attributes = new ImageAttributes();
            attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
            g.DrawImage(image, new Rectangle(0, 0, bmp.Width, bmp.Height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, attributes);
        }

        return bmp;
    }
}