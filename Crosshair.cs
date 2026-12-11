// Crosshair.cs - Fare imlecini takip eden, tiklamalari engellemeyen crosshair.
// Varsayilan kisayol Ctrl+Alt+C (Ayarlar'dan degistirilebilir)
// Tepsi simgesi: cift tik = Ayarlar, sag tik = menu
// Ayarlar exe'nin yanindaki Crosshair.ini dosyasina kaydedilir.
using System;
using System.IO;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;

class LineWin : Form
{
    public LineWin()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // LAYERED | TRANSPARENT (tiklama gecirgen) | TOOLWINDOW | NOACTIVATE
            cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000;
            return cp;
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }
}

class HotkeyWin : NativeWindow
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public event EventHandler Pressed;
    public HotkeyWin() { CreateHandle(new CreateParams()); }

    public bool Register()
    {
        UnregisterHotKey(Handle, 1);
        return RegisterHotKey(Handle, 1, Program.HotMod | 0x4000, (uint)Program.HotKey); // 0x4000 = tekrar yok
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312 && Pressed != null) Pressed(this, EventArgs.Empty); // WM_HOTKEY
        // WM_POWERBROADCAST: bekleme/uykudan donuste kisayolu yeniden kaydet
        if (m.Msg == 0x0218 && (m.WParam.ToInt32() == 0x7 || m.WParam.ToInt32() == 0x12)) Register();
        base.WndProc(ref m);
    }
}

class SettingsForm : Form
{
    Button colorBtn;
    NumericUpDown opacity, thickness, gap;
    TextBox hotBox;
    Color chosen;
    uint pendingMod;
    Keys pendingKey;

    public SettingsForm()
    {
        Text = "Crosshair Ayarlari";
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(260, 240);
        TopMost = true;

        chosen = Program.LineColor;
        pendingMod = Program.HotMod;
        pendingKey = Program.HotKey;
        int y = 15;

        AddLabel("Renk", y);
        colorBtn = new Button();
        colorBtn.SetBounds(120, y - 3, 120, 25);
        colorBtn.BackColor = chosen;
        colorBtn.FlatStyle = FlatStyle.Flat;
        colorBtn.Click += delegate
        {
            using (ColorDialog cd = new ColorDialog())
            {
                cd.Color = chosen;
                cd.FullOpen = true;
                if (cd.ShowDialog(this) == DialogResult.OK) { chosen = cd.Color; colorBtn.BackColor = chosen; }
            }
        };
        Controls.Add(colorBtn);

        y += 35; opacity = AddNum("Opaklik (%)", y, 10, 99, Program.OpacityPct);
        y += 35; thickness = AddNum("Kalinlik (px)", y, 1, 20, Program.Thickness);
        y += 35; gap = AddNum("Bosluk (px)", y, 0, 200, Program.Gap);

        // Kisayol: kutuya tiklayip yeni tus kombinasyonuna bas
        y += 35; AddLabel("Kisayol", y);
        hotBox = new TextBox();
        hotBox.SetBounds(120, y - 3, 120, 25);
        hotBox.ReadOnly = true;
        hotBox.BackColor = SystemColors.Window;
        hotBox.ShortcutsEnabled = false;
        hotBox.Text = Program.HotkeyText(pendingMod, pendingKey);
        hotBox.KeyDown += delegate(object s, KeyEventArgs e)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            Keys k = e.KeyCode;
            if (k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin) return;
            uint m = (e.Control ? 2u : 0u) | (e.Alt ? 1u : 0u) | (e.Shift ? 4u : 0u);
            if (m == 0) { hotBox.Text = "Ctrl/Alt/Shift + tus"; return; }
            pendingMod = m;
            pendingKey = k;
            hotBox.Text = Program.HotkeyText(m, k);
        };
        Controls.Add(hotBox);

        Button save = new Button();
        save.Text = "Kaydet";
        save.SetBounds(120, y + 40, 120, 28);
        save.Click += delegate
        {
            Program.LineColor = chosen;
            Program.OpacityPct = (int)opacity.Value;
            Program.Thickness = (int)thickness.Value;
            Program.Gap = (int)gap.Value;
            Program.Apply();
            if (!Program.SetHotkey(pendingMod, pendingKey))
            {
                MessageBox.Show(this, "Bu kisayol baska bir program tarafindan kullaniliyor. Baska bir kombinasyon secin.",
                    "Crosshair", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                pendingMod = Program.HotMod; pendingKey = Program.HotKey;
                hotBox.Text = Program.HotkeyText(pendingMod, pendingKey);
            }
            Program.SaveSettings();
        };
        Controls.Add(save);
    }

    void AddLabel(string text, int y)
    {
        Label lb = new Label();
        lb.Text = text;
        lb.SetBounds(15, y, 100, 20);
        Controls.Add(lb);
    }

    NumericUpDown AddNum(string text, int y, int min, int max, int val)
    {
        AddLabel(text, y);
        NumericUpDown n = new NumericUpDown();
        n.Minimum = min; n.Maximum = max;
        n.Value = Math.Max(min, Math.Min(max, val));
        n.SetBounds(120, y - 3, 120, 25);
        Controls.Add(n);
        return n;
    }
}

static class Program
{
    // Varsayilanlar (ini dosyasi yoksa)
    public static Color LineColor = Color.Red;
    public static int OpacityPct = 60;
    public static int Thickness = 2;
    public static int Gap = 15;
    public static uint HotMod = 2 | 1;     // Ctrl+Alt  (Alt=1, Ctrl=2, Shift=4)
    public static Keys HotKey = Keys.C;
    const int INTERVAL_MS = 10;

    static LineWin[] all;
    static Rectangle vs;
    static Point last = new Point(int.MinValue, int.MinValue);
    static SettingsForm settings;
    static HotkeyWin hk;                  // static: GC tarafindan silinmesin
    static NotifyIcon tray;               // static: GC tarafindan silinmesin
    static ToolStripItem toggleItem;
    static string iniPath = Path.Combine(Application.StartupPath, "Crosshair.ini");

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    public static string HotkeyText(uint mod, Keys k)
    {
        string s = "";
        if ((mod & 2) != 0) s += "Ctrl+";
        if ((mod & 1) != 0) s += "Alt+";
        if ((mod & 4) != 0) s += "Shift+";
        return s + k;
    }

    public static bool SetHotkey(uint mod, Keys key)
    {
        uint oldMod = HotMod; Keys oldKey = HotKey;
        HotMod = mod; HotKey = key;
        if (hk.Register()) { UpdateLabels(); return true; }
        HotMod = oldMod; HotKey = oldKey;   // basarisizsa eskisine don
        hk.Register();
        return false;
    }

    static void UpdateLabels()
    {
        string t = HotkeyText(HotMod, HotKey);
        tray.Text = "Crosshair (" + t + ")";
        toggleItem.Text = "Ac/Kapat (" + t + ")";
    }

    static void LoadSettings()
    {
        if (!File.Exists(iniPath)) return;
        try
        {
            foreach (string line in File.ReadAllLines(iniPath))
            {
                string[] kv = line.Split('=');
                if (kv.Length != 2) continue;
                int v;
                if (!int.TryParse(kv[1].Trim(), out v)) continue;
                switch (kv[0].Trim())
                {
                    case "Color": LineColor = Color.FromArgb(255, Color.FromArgb(v)); break;
                    case "Opacity": OpacityPct = Math.Max(10, Math.Min(99, v)); break;
                    case "Thickness": Thickness = Math.Max(1, Math.Min(20, v)); break;
                    case "Gap": Gap = Math.Max(0, Math.Min(200, v)); break;
                    case "HotMod": if (v >= 1 && v <= 7) HotMod = (uint)v; break;
                    case "HotKey": if (v > 0 && v < 256) HotKey = (Keys)v; break;
                }
            }
        }
        catch { }
    }

    public static void SaveSettings()
    {
        try
        {
            File.WriteAllLines(iniPath, new string[] {
                "Color=" + LineColor.ToArgb(),
                "Opacity=" + OpacityPct,
                "Thickness=" + Thickness,
                "Gap=" + Gap,
                "HotMod=" + HotMod,
                "HotKey=" + (int)HotKey });
        }
        catch (Exception ex) { MessageBox.Show("Kaydedilemedi: " + ex.Message); }
    }

    public static void Apply()
    {
        foreach (LineWin w in all)
        {
            w.BackColor = LineColor;
            w.Opacity = OpacityPct / 100.0;
        }
        last = new Point(int.MinValue, int.MinValue); // konumu hemen yenile
        UpdatePos();
    }

    static void UpdatePos()
    {
        Point p = Cursor.Position;
        if (p == last) return;
        last = p;
        int t = Thickness, y = p.Y - t / 2, x = p.X - t / 2;
        all[0].SetBounds(vs.Left, y, Math.Max(1, p.X - Gap - vs.Left), t);       // sol
        all[1].SetBounds(p.X + Gap, y, Math.Max(1, vs.Right - p.X - Gap), t);    // sag
        all[2].SetBounds(x, vs.Top, t, Math.Max(1, p.Y - Gap - vs.Top));         // ust
        all[3].SetBounds(x, p.Y + Gap, t, Math.Max(1, vs.Bottom - p.Y - Gap));   // alt
    }

    static void OpenSettings()
    {
        if (settings != null) { settings.Activate(); return; }
        settings = new SettingsForm();
        settings.FormClosed += delegate { settings.Dispose(); settings = null; }; // kapaninca bellegi birak
        settings.Show();
    }

    [STAThread]
    static void Main()
    {
        bool isNew;
        Mutex mutex = new Mutex(true, "ns_Crosshair_SingleInstance", out isNew);
        if (!isNew) return;

        SetProcessDPIAware();
        Application.EnableVisualStyles();
        LoadSettings();
        vs = SystemInformation.VirtualScreen; // tum monitorler

        all = new LineWin[] { new LineWin(), new LineWin(), new LineWin(), new LineWin() };
        foreach (LineWin w in all) w.Show();
        Apply();

        bool visible = true;
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        timer.Interval = INTERVAL_MS;
        timer.Tick += delegate { UpdatePos(); };
        timer.Start();

        Action toggle = delegate
        {
            visible = !visible;
            foreach (LineWin w in all) w.Visible = visible;
            if (visible) { last = new Point(int.MinValue, int.MinValue); timer.Start(); }
            else timer.Stop();
        };

        // Monitor/cozunurluk degisirse (kapak ac-kapa, harici ekran) ekran alanini yenile
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += delegate
        {
            vs = SystemInformation.VirtualScreen;
            Apply();
        };

        tray = new NotifyIcon();
        tray.Icon = SystemIcons.Application;
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add("Ayarlar", null, delegate { OpenSettings(); });
        toggleItem = menu.Items.Add("Ac/Kapat", null, delegate { toggle(); });
        menu.Items.Add("Cikis", null, delegate { tray.Visible = false; Application.Exit(); });
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += delegate { OpenSettings(); };
        tray.Visible = true;

        hk = new HotkeyWin();
        hk.Pressed += delegate { toggle(); };
        UpdateLabels();
        if (!hk.Register())
            MessageBox.Show("Kisayol (" + HotkeyText(HotMod, HotKey) + ") baska bir program tarafindan kullaniliyor.\n" +
                "Tepsi simgesine cift tiklayip Ayarlar'dan degistirin.", "Crosshair",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);

        Application.Run();
        GC.KeepAlive(mutex);
    }
}
