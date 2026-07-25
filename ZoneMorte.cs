// =====================================================================
//  ZONE MORTE  (exe autonome)
//  Cacher une bande d'ecran cassee (pixels morts).
//  - une AppBar reserve le bord (les fenetres agrandies s'y collent)
//  - une fenetre de couverture noire recouvre TOUTE la bande, y compris
//    par-dessus la barre des taches.
//  Sans argument -> menu ; argument -Apply -> cache en tache de fond.
// =====================================================================
using System;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace ZoneMorte
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage; public uint uEdge; public RECT rc; public IntPtr lParam; }
        [DllImport("shell32.dll")] public static extern uint SHAppBarMessage(uint msg, ref APPBARDATA d);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        public const uint ABM_NEW = 0, ABM_REMOVE = 1, ABM_QUERYPOS = 2, ABM_SETPOS = 3;
    }

    static class Core
    {
        public static readonly string CfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZoneMorte");
        public static readonly string CfgPath = Path.Combine(CfgDir, "config.json");
        public static readonly string StartupLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Zone Morte.lnk");
        public static readonly string SelfExe = Application.ExecutablePath;

        public static void SaveConfig(string side, int size)
        {
            Directory.CreateDirectory(CfgDir);
            File.WriteAllText(CfgPath, "{\"Mode\":\"cache\",\"Side\":\"" + side + "\",\"Size\":" + size + "}");
        }
        public static bool LoadConfig(out string side, out int size)
        {
            side = "Gauche"; size = 0;
            try
            {
                if (!File.Exists(CfgPath)) return false;
                string t = File.ReadAllText(CfgPath);
                Match ms = Regex.Match(t, "\"Side\"\\s*:\\s*\"([^\"]+)\"");
                Match mz = Regex.Match(t, "\"Size\"\\s*:\\s*(\\d+)");
                if (ms.Success) side = ms.Groups[1].Value;
                if (mz.Success) size = int.Parse(mz.Groups[1].Value);
                return true;
            }
            catch { return false; }
        }
        public static void SetStartup(bool on)
        {
            try
            {
                if (on)
                {
                    Type t = Type.GetTypeFromProgID("WScript.Shell");
                    object sh = Activator.CreateInstance(t);
                    object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { StartupLnk });
                    Type ts = sc.GetType();
                    ts.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { SelfExe });
                    ts.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { "-Apply" });
                    ts.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(SelfExe) });
                    ts.InvokeMember("WindowStyle", BindingFlags.SetProperty, null, sc, new object[] { 7 });
                    ts.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                }
                else if (File.Exists(StartupLnk)) File.Delete(StartupLnk);
            }
            catch { }
        }
        public static void StopBackground()
        {
            try
            {
                Process me = Process.GetCurrentProcess();
                foreach (Process p in Process.GetProcessesByName("ZoneMorte"))
                    if (p.Id != me.Id) { try { p.Kill(); } catch { } }
            }
            catch { }
        }
        public static void DisableAll()
        {
            SetStartup(false); StopBackground();
            try { if (File.Exists(CfgPath)) File.Delete(CfgPath); } catch { }
        }
        public static void SnapWindows()
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            foreach (Process p in Process.GetProcesses())
            {
                try
                {
                    IntPtr h = p.MainWindowHandle;
                    if (h == IntPtr.Zero) continue;
                    if (!Native.IsWindowVisible(h)) continue;
                    if (!Native.IsZoomed(h)) continue;
                    Native.RECT r;
                    if (Native.GetWindowRect(h, out r))
                    {
                        int cx = (r.Left + r.Right) / 2;
                        if (cx >= b.Left && cx < b.Right) { Native.ShowWindow(h, 9); Native.ShowWindow(h, 3); }
                    }
                }
                catch { }
            }
        }
    }

    // Fenetre noire sans bordure, topmost, qui ne prend pas le focus.
    class BlackForm : Form
    {
        public BlackForm(Rectangle r)
        {
            FormBorderStyle = FormBorderStyle.None; BackColor = Color.Black;
            ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Bounds = r;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
    }

    // Paire AppBar (reservation) + Couverture (visuel, par-dessus la barre des taches).
    class CachePair
    {
        public BlackForm Bar, Cover;
        public Timer Timer;

        public static Rectangle BarRect(string side, int size)
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            switch (side)
            {
                case "Droite": return new Rectangle(b.Right - size, b.Top, size, b.Height);
                case "Haut": return new Rectangle(b.Left, b.Top, b.Width, size);
                case "Bas": return new Rectangle(b.Left, b.Bottom - size, b.Width, size);
                default: return new Rectangle(b.Left, b.Top, size, b.Height); // Gauche
            }
        }
        static uint EdgeOf(string side)
        {
            switch (side) { case "Haut": return 1; case "Droite": return 2; case "Bas": return 3; default: return 0; }
        }
        public void Create(string side, int size)
        {
            Rectangle r = BarRect(side, size);
            Bar = new BlackForm(r); Bar.Show();
            Native.APPBARDATA d = new Native.APPBARDATA();
            d.cbSize = Marshal.SizeOf(typeof(Native.APPBARDATA));
            d.hWnd = Bar.Handle; d.uCallbackMessage = 0x401;
            Native.SHAppBarMessage(Native.ABM_NEW, ref d);
            Cover = new BlackForm(r); Cover.Show();
            Timer = new Timer(); Timer.Interval = 600;
            Timer.Tick += delegate { if (Cover != null && !Cover.IsDisposed) { Cover.TopMost = false; Cover.TopMost = true; } };
            Timer.Start();
            Move(side, size);
        }
        public void Move(string side, int size)
        {
            Rectangle r = BarRect(side, size);
            Native.APPBARDATA d = new Native.APPBARDATA();
            d.cbSize = Marshal.SizeOf(typeof(Native.APPBARDATA));
            d.hWnd = Bar.Handle; d.uEdge = EdgeOf(side);
            d.rc = new Native.RECT(); d.rc.Left = r.Left; d.rc.Top = r.Top; d.rc.Right = r.Right; d.rc.Bottom = r.Bottom;
            Native.SHAppBarMessage(Native.ABM_QUERYPOS, ref d);
            switch (side)
            {
                case "Droite": d.rc.Left = d.rc.Right - size; break;
                case "Haut": d.rc.Bottom = d.rc.Top + size; break;
                case "Bas": d.rc.Top = d.rc.Bottom - size; break;
                default: d.rc.Right = d.rc.Left + size; break; // Gauche
            }
            Native.SHAppBarMessage(Native.ABM_SETPOS, ref d);
            Bar.Bounds = new Rectangle(d.rc.Left, d.rc.Top, d.rc.Right - d.rc.Left, d.rc.Bottom - d.rc.Top);
            Cover.Bounds = r;
            Bar.TopMost = true; Cover.TopMost = false; Cover.TopMost = true;
        }
        public void Remove()
        {
            try { if (Timer != null) { Timer.Stop(); Timer.Dispose(); } } catch { }
            try { Native.APPBARDATA d = new Native.APPBARDATA(); d.cbSize = Marshal.SizeOf(typeof(Native.APPBARDATA)); d.hWnd = Bar.Handle; Native.SHAppBarMessage(Native.ABM_REMOVE, ref d); } catch { }
            try { if (!Cover.IsDisposed) Cover.Close(); } catch { }
            try { if (!Bar.IsDisposed) Bar.Close(); } catch { }
        }
    }

    class MenuForm : Form
    {
        public MenuForm()
        {
            Text = "Zone Morte"; ClientSize = new Size(414, 200);
            StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            Label t = new Label(); t.Text = "Que veux-tu faire ?"; t.Font = new Font("Segoe UI", 11, FontStyle.Bold); t.SetBounds(15, 12, 380, 25);
            Button b1 = new Button(); b1.Text = "Regler le cache noir (masquer la zone cassee)"; b1.SetBounds(15, 45, 384, 48); b1.TextAlign = ContentAlignment.MiddleLeft;
            Label d1 = new Label(); d1.Text = "Cache la bande + les fenetres agrandies s'y collent."; d1.ForeColor = Color.Gray; d1.SetBounds(18, 96, 380, 18);
            Button b3 = new Button(); b3.Text = "Tout desactiver / remettre normal"; b3.SetBounds(15, 125, 384, 40);
            b1.Click += delegate { Hide(); using (CacheDialog dlg = new CacheDialog()) dlg.ShowDialog(); Close(); };
            b3.Click += delegate { Core.DisableAll(); MessageBox.Show("Tout est remis comme avant.", "Zone Morte"); Close(); };
            Controls.Add(t); Controls.Add(b1); Controls.Add(d1); Controls.Add(b3);
        }
    }

    class CacheDialog : Form
    {
        CachePair pair;
        ComboBox cb; TrackBar tk; Label ls; CheckBox ck;
        Rectangle b = Screen.PrimaryScreen.Bounds;
        bool saved = false;

        public CacheDialog()
        {
            string startSide = "Gauche"; int startSize = (int)(b.Width * 0.12);
            string s; int sz;
            if (Core.LoadConfig(out s, out sz)) { startSide = s; startSize = sz; }

            Text = "Zone Morte - reglage du cache"; ClientSize = new Size(424, 262);
            StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; TopMost = true;

            Label l = new Label(); l.Text = "Ecran : " + b.Width + " x " + b.Height + " px\nGlisse jusqu'a couvrir la zone cassee. Les fenetres\nagrandies se collent au bord de la bande."; l.SetBounds(15, 10, 400, 55);
            Label lc = new Label(); lc.Text = "Cote casse :"; lc.SetBounds(15, 72, 80, 20);
            cb = new ComboBox(); cb.DropDownStyle = ComboBoxStyle.DropDownList; cb.SetBounds(100, 69, 120, 24);
            cb.Items.AddRange(new object[] { "Gauche", "Droite", "Haut", "Bas" });
            cb.SelectedItem = startSide; if (cb.SelectedIndex < 0) cb.SelectedIndex = 0;
            tk = new TrackBar(); tk.Minimum = 0; tk.TickFrequency = 50; tk.SetBounds(15, 102, 400, 45);
            ls = new Label(); ls.SetBounds(15, 150, 400, 20);
            ck = new CheckBox(); ck.Text = "Revenir tout seul a chaque demarrage"; ck.Checked = true; ck.SetBounds(15, 175, 400, 24);
            Button bs = new Button(); bs.Text = "Enregistrer"; bs.SetBounds(15, 205, 400, 40);

            Controls.Add(l); Controls.Add(lc); Controls.Add(cb); Controls.Add(tk); Controls.Add(ls); Controls.Add(ck); Controls.Add(bs);

            UpdateMax();
            tk.Value = Math.Min(startSize, tk.Maximum);
            ls.Text = "Taille : " + tk.Value + " px";

            pair = new CachePair();
            pair.Create((string)cb.SelectedItem, tk.Value);
            Core.SnapWindows();

            tk.ValueChanged += delegate { ls.Text = "Taille : " + tk.Value + " px"; pair.Move((string)cb.SelectedItem, tk.Value); };
            cb.SelectedIndexChanged += delegate { UpdateMax(); pair.Move((string)cb.SelectedItem, tk.Value); Core.SnapWindows(); };
            bs.Click += delegate { saved = true; Close(); };
            FormClosed += delegate { pair.Remove(); if (saved) DoSave(); };
        }
        void UpdateMax()
        {
            string side = (string)cb.SelectedItem;
            tk.Maximum = (side == "Gauche" || side == "Droite") ? (int)(b.Width * 0.45) : (int)(b.Height * 0.45);
            if (tk.Value > tk.Maximum) tk.Value = tk.Maximum;
        }
        void DoSave()
        {
            Core.SaveConfig((string)cb.SelectedItem, tk.Value);
            Core.SetStartup(ck.Checked);
            Core.StopBackground();
            MessageBox.Show("C'est enregistre ! Le cache va rester actif. ✅", "Zone Morte");
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Core.SelfExe, "-Apply");
                psi.UseShellExecute = false; psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool apply = args.Length > 0 && args[0].Equals("-Apply", StringComparison.OrdinalIgnoreCase);
            if (apply)
            {
                string side; int size;
                if (!Core.LoadConfig(out side, out size)) return;
                CachePair pair = new CachePair();
                pair.Create(side, size);
                Core.SnapWindows();
                pair.Bar.FormClosed += delegate { pair.Remove(); };
                Application.Run(pair.Bar);
                return;
            }
            Application.Run(new MenuForm());
        }
    }
}
