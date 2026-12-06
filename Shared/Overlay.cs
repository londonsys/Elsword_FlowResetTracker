// Shared Windows overlay, screen capture, settings and keyboard input.
// Both applications use this code; timer rules live in their own project.
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;
using OpenCvSharp;
using System.Windows.Forms;
using Point = System.Drawing.Point;
using Size = System.Drawing.Size;
using Rectangle = System.Drawing.Rectangle;
using Timer = System.Windows.Forms.Timer;
abstract class Overlay : Form
{
    protected int Side=84;
    protected int MonitorIndex;
    protected readonly string SettingsPath;
    protected new ContextMenuStrip Menu=new();
    protected static double Now => System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
    private Point? drag;
    private HashSet<int> down=new();
    private bool raw;
    private Timer? fallback;
    protected Overlay(string name,int rows)
    {
        Text="Elsword "+name;
        SettingsPath=Path.Combine(AppContext.BaseDirectory,"settings.json");
        FormBorderStyle=FormBorderStyle.None;
        // Hide unused window space, even if Windows makes the window wider.
        BackColor = Color.FromArgb(255, 0, 255);
        TransparencyKey = BackColor;
        TopMost=true;
        ShowInTaskbar=true;
        DoubleBuffered=true;
        AutoScaleMode=AutoScaleMode.None;
        StartPosition=FormStartPosition.Manual;
        var screens=Screen.AllScreens;
        MonitorIndex=Math.Min(1,screens.Length-1);
        var b=screens[MonitorIndex].Bounds;
        Location=new(b.X+(int)(b.Width*.615),b.Y+(int)(b.Height*.84));
        try
        {
            var s=JsonSerializer.Deserialize<int[]>(File.ReadAllText(SettingsPath));
            if(s?.Length==4)
            {
                Side=Math.Clamp(s[0],40,120);
                MonitorIndex=Math.Clamp(s[1],0,screens.Length-1);
                Location=new(s[2],s[3]);
            }
        } catch
        {
        }
        ClientSize=new(Side,Side*rows+(rows-1)*4);
        Clamp();
        var sizes=new ToolStripMenuItem("Icon size");
        foreach(int size in new[]
        {
            40,48,56,64,72,84,100,120
        }) sizes.DropDownItems.Add(size+" px",null,(_,_)=>
        {
            Side=size;ClientSize=new(Side,Side*rows+(rows-1)*4);Clamp();Save();Invalidate();
        });
        Menu.Items.Add(sizes);
        ContextMenuStrip=Menu;
        MouseDown+=(_,e)=>
        {
            if(e.Button==MouseButtons.Left)drag=e.Location;
        };
        MouseMove+=(_,e)=>
        {
            if(drag is Point p && e.Button==MouseButtons.Left)
            {
                Location=new(Location.X+e.X-p.X,Location.Y+e.Y-p.Y);
            }
        };
        MouseUp+=(_,_)=>
        {
            drag=null;
            Save();
        };
    }
    protected override bool ShowWithoutActivation=>true;
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        var d=new RawDevice
        {
            Page=1,Usage=6,Flags=0x100,Target=Handle
        };
        raw=RegisterRawInputDevices(new[]
        {
            d
        }
        ,1,(uint)Marshal.SizeOf<RawDevice>());
        if(!raw)
        {
            fallback=new Timer
            {
                Interval=15
            };
            fallback.Tick+=(_,_)=>
            {
                foreach(int k in new[]
                {
                    0x31,0x32,0x33,0x34,0x35,0x36,0x61,0x62,0x63,0x64,0x65,0x66,0xA2,0xA3
                }) ProcessKey(k,(GetAsyncKeyState(k)&0x8000)!=0);
            };
            fallback.Start();
        }
    }
    protected void Clamp()
    {
        var b=Screen.AllScreens[MonitorIndex].Bounds;
        Location=new(Math.Clamp(Left,b.Left,Math.Max(b.Left,b.Right-Width)),Math.Clamp(Top,b.Top,Math.Max(b.Top,b.Bottom-Height)));
    }
    protected void Save()
    {
        try
        {
            File.WriteAllText(SettingsPath,JsonSerializer.Serialize(new[]
            {
                Side,MonitorIndex,Left,Top
            }));
        }
        catch
        {
        }
    }
    protected abstract void KeyPressed(int key);
    private void ProcessKey(int key,bool pressed)
    {
        if(pressed)
        {
            if(down.Add(key))KeyPressed(key);
        }
        else down.Remove(key);
    }
    protected override void WndProc(ref Message m)
    {
        if(m.Msg==0xFF)
        {
            uint n=0;
            uint header=(uint)(8+2*IntPtr.Size);
            GetRawInputData(m.LParam,0x10000003,IntPtr.Zero,ref n,header);
            if(n>=header+16)
            {
                var p=Marshal.AllocHGlobal((int)n);
                try
                {
                    if(GetRawInputData(m.LParam,0x10000003,p,ref n,header)==n && Marshal.ReadInt32(p)==1)
                    {
                        int o=(int)header;
                        int flags=Marshal.ReadInt16(p,o+2);
                        int k=Marshal.ReadInt16(p,o+6)&0xffff;
                        if(k==0x11)k=(flags&2)!=0?0xA3:0xA2;
                        ProcessKey(k,(flags&1)==0);
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(p);
                }
            }
        }
        base.WndProc(ref m);
    }
    internal static Mat Capture(Rectangle r)
    {
        using var bmp=new Bitmap(r.Width,r.Height,PixelFormat.Format24bppRgb);
        using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(r.Location,Point.Empty,r.Size);
        var data=bmp.LockBits(new Rectangle(0,0,r.Width,r.Height),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
        try
        {
            var mat=new Mat(r.Height,r.Width,MatType.CV_8UC3);
            byte[] row=new byte[r.Width*3];
            for(int y=0;y<r.Height;y++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                Marshal.Copy(row,0,mat.Ptr(y),row.Length);
            }
            return mat;
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }
    protected static Color C(string hex)=>ColorTranslator.FromHtml(hex);
    protected void Tile(Graphics g,Rectangle r,string bg,string border)
    {
        using var brush=new SolidBrush(C(bg));
        g.FillRectangle(brush,r);
        using var pen=new Pen(C(border),3);
        g.DrawRectangle(pen,r.X+2,r.Y+2,r.Width-4,r.Height-4);
    }
    protected void Label(Graphics g,Rectangle r,string text,string color,float size,bool outline=false)
    {
        using var font=new Font("Arial",Math.Max(7,Side*size),FontStyle.Bold,GraphicsUnit.Pixel);
        using var fmt=new StringFormat
        {
            Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center
        };
        using var brush=new SolidBrush(C(color));
        if(outline)
        {
            using var black=new SolidBrush(Color.Black);
            foreach(var (x,y) in new[]
            {
                (-1,0),(1,0),(0,-1),(0,1)
            })
            {
                var q=r;
                q.Offset(x,y);
                g.DrawString(text,font,black,q,fmt);
            }
        }
        g.DrawString(text,font,brush,r,fmt);
    }
    protected static string Asset(string name)=>Path.Combine(AppContext.BaseDirectory,name);
    [StructLayout(LayoutKind.Sequential)] struct RawDevice
    {
        public ushort Page,Usage;
        public uint Flags;
        public IntPtr Target;
    }
    [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(RawDevice[] d,uint n,uint size);
    [DllImport("user32.dll")]static extern uint GetRawInputData(IntPtr h,uint command,IntPtr data,ref uint size,uint header);
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
}
