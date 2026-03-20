using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NegativeApp
{
    public partial class MainForm : Form
    {
        [DllImport("kernel32.dll")]
        public static extern IntPtr LoadLibrary(string dllToLoad);
        [DllImport("kernel32.dll")]
        public static extern IntPtr GetProcAddress(IntPtr hModule, string procedureName);
        [DllImport("kernel32.dll")]
        public static extern bool FreeLibrary(IntPtr hModule);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void ProcessChunkDelegate(IntPtr data, int startIndex, int endIndex);

        private Bitmap originalBitmap;
        private Bitmap processedBitmap;

        private Panel sidebarPanel;
        private Panel contentPanel;
        private TableLayoutPanel imageLayout;
        private PictureBox pbOriginal;
        private PictureBox pbResult;
        private Button btnLoad;
        private Button btnProcess;
        private Panel settingsPanel;
        private RadioButton rbCpp;
        private RadioButton rbAsm;
        private TrackBar tbThreads;
        private Label lblThreadsTitle;
        private Label lblThreadsVal;
        private Label lblTime;

        private readonly Color clrBackground = Color.FromArgb(18, 18, 18);
        private readonly Color clrSidebar = Color.FromArgb(30, 30, 30);
        private readonly Color clrAccent = Color.FromArgb(0, 122, 204);
        private readonly Color clrText = Color.FromArgb(240, 240, 240);
        private readonly Color clrTextMuted = Color.FromArgb(150, 150, 150);

        public MainForm()
        {
            InitializeUI();
        }

        private void InitializeUI()
        {
            this.Size = new Size(1280, 800);
            this.Text = "Generator efektu negatywu";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = clrBackground;
            this.ForeColor = clrText;

            sidebarPanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 280,
                BackColor = clrSidebar,
                Padding = new Padding(20)
            };

            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = clrBackground,
                Padding = new Padding(20)
            };

            Label lblTitle = new Label { Text = "GENERATOR\nNEGATYWU", Font = new Font("Segoe UI", 24, FontStyle.Bold), Dock = DockStyle.Top, Height = 100 };
            Label lblTimeTitle = new Label { Text = "CZAS PRZETWARZANIA", ForeColor = clrTextMuted, Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 8, FontStyle.Bold) };
            lblTime = new Label { Text = "0.00 μs", Font = new Font("Consolas", 20, FontStyle.Bold), ForeColor = clrAccent, Dock = DockStyle.Top, TextAlign = ContentAlignment.MiddleCenter, Height = 40 };

            btnLoad = new Button { Text = "📂 Wczytaj Obraz", Height = 50, Dock = DockStyle.Top, BackColor = Color.FromArgb(50, 50, 50) };
            btnLoad.Click += BtnLoad_Click;

            settingsPanel = new Panel { Dock = DockStyle.Top, Height = 320, Padding = new Padding(0, 20, 0, 0) };

            rbCpp = new RadioButton { Text = "C++", Checked = true, Dock = DockStyle.Top, Height = 45, Font = new Font("Segoe UI", 14) };
            rbAsm = new RadioButton { Text = "ASM", Dock = DockStyle.Top, Height = 45, Font = new Font("Segoe UI", 14) };

            lblThreadsTitle = new Label { Text = "Liczba wątków:", Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.BottomLeft, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = clrTextMuted };

            tbThreads = new TrackBar { Minimum = 1, Maximum = 64, Value = 1, Dock = DockStyle.Top, Height = 50, TickStyle = TickStyle.None };
            lblThreadsVal = new Label { Text = "1", ForeColor = clrAccent, Dock = DockStyle.Top, TextAlign = ContentAlignment.TopRight, Font = new Font("Segoe UI", 16, FontStyle.Bold) };
            tbThreads.ValueChanged += (s, e) => lblThreadsVal.Text = tbThreads.Value.ToString();

            settingsPanel.Controls.Add(lblThreadsVal);
            settingsPanel.Controls.Add(tbThreads);
            settingsPanel.Controls.Add(lblThreadsTitle);
            settingsPanel.Controls.Add(rbAsm);
            settingsPanel.Controls.Add(rbCpp);

            btnProcess = new Button { Text = "⚡ PRZETWÓRZ", Height = 60, Dock = DockStyle.Top, BackColor = clrAccent, Enabled = false, Font = new Font("Segoe UI", 14, FontStyle.Bold) };
            btnProcess.Click += BtnProcess_Click;

            sidebarPanel.Controls.Add(btnProcess);
            sidebarPanel.Controls.Add(settingsPanel);
            sidebarPanel.Controls.Add(btnLoad);
            sidebarPanel.Controls.Add(lblTime);
            sidebarPanel.Controls.Add(lblTimeTitle);
            sidebarPanel.Controls.Add(lblTitle);

            imageLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            imageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            imageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            pbOriginal = CreateStyledPictureBox("Wczytaj lub upuść obraz");
            pbResult = CreateStyledPictureBox("Wynik");
            pbOriginal.AllowDrop = true;
            pbOriginal.DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            pbOriginal.DragDrop += (s, e) => {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0 && IsImageFile(files[0])) LoadImage(files[0]);
            };

            imageLayout.Controls.Add(pbOriginal, 0, 0);
            imageLayout.Controls.Add(pbResult, 1, 0);
            contentPanel.Controls.Add(imageLayout);

            this.Controls.Add(contentPanel);
            this.Controls.Add(sidebarPanel);
        }

        private PictureBox CreateStyledPictureBox(string text)
        {
            var pb = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(25, 25, 25) };
            pb.Paint += (s, e) => {
                if ((s as PictureBox).Image == null)
                    TextRenderer.DrawText(e.Graphics, text, new Font("Segoe UI", 11), (s as PictureBox).ClientRectangle, Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            return pb;
        }

        private void BtnLoad_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "Obrazy|*.jpg;*.jpeg;*.png;*.bmp" })
                if (ofd.ShowDialog() == DialogResult.OK) LoadImage(ofd.FileName);
        }

        private void LoadImage(string path)
        {
            try
            {
                using (var temp = new Bitmap(path)) { originalBitmap = new Bitmap(temp); }
                pbOriginal.Image = originalBitmap;
                pbResult.Image = null;
                btnProcess.Enabled = true;
            }
            catch (Exception ex) { MessageBox.Show("Błąd: " + ex.Message); }
        }

        private void BtnProcess_Click(object sender, EventArgs e)
        {
            if (originalBitmap == null) return;

            string dllName = rbCpp.Checked ? "CppLibrary.dll" : "AsmLibrary.dll";
            string dllPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, dllName);
            if (!File.Exists(dllPath)) { MessageBox.Show("Brak DLL: " + dllName); return; }

            processedBitmap = new Bitmap(originalBitmap.Width, originalBitmap.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(processedBitmap))
            {
                g.DrawImage(originalBitmap, 0, 0);
            }

            IntPtr pDll = LoadLibrary(dllPath);
            IntPtr pFunc = GetProcAddress(pDll, "ProcessChunk");
            if (pFunc == IntPtr.Zero) { FreeLibrary(pDll); return; }

            var processChunk = (ProcessChunkDelegate)Marshal.GetDelegateForFunctionPointer(pFunc, typeof(ProcessChunkDelegate));
            BitmapData bmpData = processedBitmap.LockBits(new Rectangle(0, 0, processedBitmap.Width, processedBitmap.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);

            try
            {
                int totalBytes = Math.Abs(bmpData.Stride) * bmpData.Height;
                int threadsCount = tbThreads.Value;
                int chunk = (totalBytes / threadsCount / 4) * 4;

                GC.Collect();
                GC.WaitForPendingFinalizers();
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;

                Stopwatch sw = Stopwatch.StartNew();
                Task[] tasks = new Task[threadsCount];

                for (int i = 0; i < threadsCount; i++)
                {
                    int start = i * chunk;
                    int end = (i == threadsCount - 1) ? totalBytes : (start + chunk);
                    tasks[i] = Task.Run(() => processChunk(bmpData.Scan0, start, end));
                }

                Task.WaitAll(tasks);
                sw.Stop();

                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
                double microseconds = (sw.ElapsedTicks * 1000000.0) / Stopwatch.Frequency;
                lblTime.Text = $"{microseconds:F2} μs";
            }
            finally
            {
                processedBitmap.UnlockBits(bmpData);
                FreeLibrary(pDll);
            }
            pbResult.Image = processedBitmap;
        }

        private bool IsImageFile(string path) => ".jpg.jpeg.png.bmp".Contains(Path.GetExtension(path).ToLower());
    }

    public class Button : System.Windows.Forms.Button
    {
        public Button()
        {
            this.FlatStyle = FlatStyle.Flat;
            this.FlatAppearance.BorderSize = 0;
            this.BackColor = Color.MediumSlateBlue;
            this.ForeColor = Color.White;
            this.Cursor = Cursors.Hand;
        }
        protected override void OnPaint(PaintEventArgs pevent)
        {
            base.OnPaint(pevent);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0, 0, 20, 20, 180, 90);
                path.AddArc(Width - 20, 0, 20, 20, 270, 90);
                path.AddArc(Width - 20, Height - 20, 20, 20, 0, 90);
                path.AddArc(0, Height - 20, 20, 20, 90, 90);
                path.CloseFigure();
                this.Region = new Region(path);
            }
        }
    }
}