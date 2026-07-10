using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HearthstoneReconnect
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if(args.Length == 1 && args[0] == "--self-test")
            {
                Console.WriteLine("SELF_TEST_OK tcp_rows=" + ConnectionBreaker.SelfTest());
                return 0;
            }

            bool created;
            using(var mutex = new Mutex(true, "HearthstoneReconnectButton-31A1EAC1", out created))
            {
                if(!created)
                    return 0;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new ReconnectForm());
            }
            return 0;
        }
    }

    internal sealed class ReconnectForm : Form
    {
        private const int ButtonWidth = 184;
        private const int ButtonHeight = 58;
        private const int GameMargin = 24;

        private readonly System.Windows.Forms.Timer _trackingTimer;
        private readonly System.Windows.Forms.Timer _statusTimer;
        private readonly NotifyIcon _trayIcon;
        private bool _hovered;
        private bool _pressed;
        private bool _busy;
        private string _text = "RECONNECT";

        public ReconnectForm()
        {
            Text = "Hearthstone Reconnect";
            ClientSize = new Size(ButtonWidth, ButtonHeight);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(20, 8, 3);
            using(var shape = RoundedRectangle(new Rectangle(0, 0, Width, Height), 14))
                Region = new Region(shape);

            var menu = new ContextMenuStrip();
            var exitItem = menu.Items.Add("Exit Hearthstone Reconnect", null, delegate { Close(); });
            exitItem.Font = new Font(exitItem.Font, FontStyle.Bold);
            _trayIcon = new NotifyIcon
            {
                Icon = SystemIcons.Shield,
                Text = "Hearthstone Reconnect",
                Visible = true,
                ContextMenuStrip = menu,
                BalloonTipTitle = "Hearthstone Reconnect is running",
                BalloonTipText = "The button will appear when Hearthstone is active. Right-click this icon to exit.",
                BalloonTipIcon = ToolTipIcon.Info
            };
            _trayIcon.DoubleClick += delegate { LocateAndPlace(); };

            _trackingTimer = new System.Windows.Forms.Timer { Interval = 400 };
            _trackingTimer.Tick += delegate { LocateAndPlace(); };
            _trackingTimer.Start();

            _statusTimer = new System.Windows.Forms.Timer { Interval = 3200 };
            _statusTimer.Tick += delegate
            {
                _statusTimer.Stop();
                _busy = false;
                _text = "RECONNECT";
                Invalidate();
            };

            MouseEnter += delegate { _hovered = true; Invalidate(); };
            MouseLeave += delegate { _hovered = false; _pressed = false; Invalidate(); };
            MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if(e.Button == MouseButtons.Left && !_busy)
                {
                    _pressed = true;
                    Invalidate();
                }
            };
            MouseUp += delegate(object sender, MouseEventArgs e)
            {
                bool activate = e.Button == MouseButtons.Left && _pressed && ClientRectangle.Contains(e.Location);
                _pressed = false;
                Invalidate();
                if(activate)
                    TriggerReconnect();
            };

            Shown += delegate
            {
                LocateAndPlace();
                _trayIcon.ShowBalloonTip(2500);
            };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WsExToolWindow = 0x00000080;
                const int WsExNoActivate = 0x08000000;
                var cp = base.CreateParams;
                cp.ExStyle |= WsExToolWindow | WsExNoActivate;
                return cp;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _trackingTimer.Stop();
            _statusTimer.Stop();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(BackColor);
            var shadowRect = new Rectangle(4, 6, Width - 8, Height - 9);
            var outerRect = new Rectangle(2, 2, Width - 7, Height - 8);
            var innerRect = new Rectangle(7, 7, Width - 17, Height - 18);

            using(var shadowPath = RoundedRectangle(shadowRect, 12))
            using(var shadowBrush = new SolidBrush(Color.FromArgb(145, 12, 6, 2)))
                e.Graphics.FillPath(shadowBrush, shadowPath);

            using(var outerPath = RoundedRectangle(outerRect, 12))
            using(var gold = new LinearGradientBrush(outerRect, Color.FromArgb(255, 232, 140, 44), Color.FromArgb(255, 92, 43, 13), 90f))
            {
                e.Graphics.FillPath(gold, outerPath);
                using(var outline = new Pen(Color.FromArgb(235, 62, 27, 8), 2f))
                    e.Graphics.DrawPath(outline, outerPath);
            }

            Color top;
            Color bottom;
            if(_busy)
            {
                top = Color.FromArgb(112, 42, 29);
                bottom = Color.FromArgb(49, 19, 15);
            }
            else if(_pressed)
            {
                top = Color.FromArgb(100, 38, 18);
                bottom = Color.FromArgb(48, 17, 10);
            }
            else if(_hovered)
            {
                top = Color.FromArgb(174, 79, 29);
                bottom = Color.FromArgb(76, 28, 14);
            }
            else
            {
                top = Color.FromArgb(128, 55, 23);
                bottom = Color.FromArgb(55, 21, 12);
            }

            using(var innerPath = RoundedRectangle(innerRect, 8))
            using(var wood = new LinearGradientBrush(innerRect, top, bottom, 90f))
            {
                e.Graphics.FillPath(wood, innerPath);
                using(var highlight = new Pen(Color.FromArgb(185, 255, 205, 91), 1f))
                    e.Graphics.DrawPath(highlight, innerPath);
            }

            using(var font = new Font("Georgia", StatusFontSize(), FontStyle.Bold, GraphicsUnit.Point))
            using(var shadow = new SolidBrush(Color.FromArgb(230, 35, 12, 5)))
            using(var foreground = new SolidBrush(Color.FromArgb(255, 255, 237, 184)))
            {
                var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                    FormatFlags = StringFormatFlags.NoWrap,
                    Trimming = StringTrimming.EllipsisCharacter
                };
                var textRect = new RectangleF(innerRect.X, innerRect.Y, innerRect.Width, innerRect.Height);
                var shadowTextRect = new RectangleF(textRect.X + 1, textRect.Y + 2, textRect.Width, textRect.Height);
                e.Graphics.DrawString(_text, font, shadow, shadowTextRect, format);
                e.Graphics.DrawString(_text, font, foreground, textRect, format);
            }
        }

        private async void TriggerReconnect()
        {
            if(_busy)
                return;
            _busy = true;
            _text = "DISCONNECTING";
            Invalidate();

            DisconnectResult result;
            try
            {
                result = await Task.Run(new Func<DisconnectResult>(ConnectionBreaker.CloseHearthstoneConnections));
            }
            catch
            {
                _text = "ERROR";
                Invalidate();
                _statusTimer.Stop();
                _statusTimer.Start();
                return;
            }
            if(result.Closed > 0)
                _text = "RECONNECTING";
            else if(result.AccessDenied)
                _text = "ADMIN REQUIRED";
            else
                _text = "NO CONNECTION";

            Invalidate();
            _statusTimer.Stop();
            _statusTimer.Start();
        }

        private void LocateAndPlace()
        {
            IntPtr handle = FindHearthstoneWindow();
            NativeMethods.Rect client;
            var origin = new NativeMethods.NativePoint();
            IntPtr foreground = NativeMethods.GetForegroundWindow();
            bool gameIsActive = foreground == handle || foreground == Handle;
            if(handle == IntPtr.Zero || !gameIsActive || NativeMethods.IsIconic(handle) ||
                !NativeMethods.GetClientRect(handle, out client) || !NativeMethods.ClientToScreen(handle, ref origin))
            {
                if(Visible)
                    Hide();
                return;
            }

            int clientRight = origin.X + client.Right - client.Left;
            int clientBottom = origin.Y + client.Bottom - client.Top;
            int x = Math.Max(origin.X, clientRight - Width - GameMargin);
            int y = Math.Max(origin.Y, clientBottom - Height - GameMargin);
            if(Location.X != x || Location.Y != y)
                Location = new Point(x, y);
            if(!Visible)
                Show();
        }

        private static IntPtr FindHearthstoneWindow()
        {
            foreach(var process in Process.GetProcessesByName("Hearthstone"))
            {
                try
                {
                    process.Refresh();
                    if(process.MainWindowHandle != IntPtr.Zero && NativeMethods.IsWindowVisible(process.MainWindowHandle))
                        return process.MainWindowHandle;
                }
                finally
                {
                    process.Dispose();
                }
            }
            return IntPtr.Zero;
        }

        private float StatusFontSize()
        {
            if(_text == "RECONNECT")
                return 14f;
            if(_text == "RECONNECTING")
                return 10.5f;
            if(_text == "DISCONNECTING")
                return 9.5f;
            return 9.5f;
        }

        private static GraphicsPath RoundedRectangle(Rectangle rectangle, int radius)
        {
            int diameter = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(rectangle.Left, rectangle.Top, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Top, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.Left, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class DisconnectResult
    {
        public int Closed;
        public bool AccessDenied;
    }

    internal static class ConnectionBreaker
    {
        private const int AfInet = 2;
        private const uint ErrorInsufficientBuffer = 122;
        private const uint StateEstablished = 5;
        private const uint StateDeleteTcb = 12;

        [StructLayout(LayoutKind.Sequential)]
        private struct TcpRowOwnerPid
        {
            public uint State;
            public uint LocalAddress;
            public uint LocalPort;
            public uint RemoteAddress;
            public uint RemotePort;
            public uint ProcessId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TcpRow
        {
            public uint State;
            public uint LocalAddress;
            public uint LocalPort;
            public uint RemoteAddress;
            public uint RemotePort;
        }

        [DllImport("iphlpapi.dll", SetLastError = true)]
        private static extern uint GetExtendedTcpTable(IntPtr table, ref int size, bool sort, int ipVersion, int tableClass, uint reserved);

        [DllImport("iphlpapi.dll", SetLastError = true)]
        private static extern uint SetTcpEntry(ref TcpRow row);

        internal static int SelfTest()
        {
            return GetConnections().Count;
        }

        internal static DisconnectResult CloseHearthstoneConnections()
        {
            var result = new DisconnectResult();
            var pids = new HashSet<uint>();
            foreach(var process in Process.GetProcessesByName("Hearthstone"))
            {
                pids.Add((uint)process.Id);
                process.Dispose();
            }
            if(pids.Count == 0)
                return result;

            foreach(var connection in GetConnections())
            {
                if(connection.State != StateEstablished || !pids.Contains(connection.ProcessId) || connection.RemoteAddress == 0)
                    continue;

                var row = new TcpRow
                {
                    State = StateDeleteTcb,
                    LocalAddress = connection.LocalAddress,
                    LocalPort = connection.LocalPort,
                    RemoteAddress = connection.RemoteAddress,
                    RemotePort = connection.RemotePort
                };
                uint code = SetTcpEntry(ref row);
                if(code == 0)
                    result.Closed++;
                else if(code == 5 || code == 317)
                    result.AccessDenied = true;
            }
            return result;
        }

        private static IList<TcpRowOwnerPid> GetConnections()
        {
            const int TcpTableOwnerPidAll = 5;
            int size = 0;
            uint first = GetExtendedTcpTable(IntPtr.Zero, ref size, false, AfInet, TcpTableOwnerPidAll, 0);
            if(first != ErrorInsufficientBuffer || size <= 0)
                return new List<TcpRowOwnerPid>();

            IntPtr buffer = Marshal.AllocHGlobal(size);
            try
            {
                if(GetExtendedTcpTable(buffer, ref size, false, AfInet, TcpTableOwnerPidAll, 0) != 0)
                    return new List<TcpRowOwnerPid>();

                int count = Marshal.ReadInt32(buffer);
                int rowSize = Marshal.SizeOf(typeof(TcpRowOwnerPid));
                long current = buffer.ToInt64() + sizeof(uint);
                var rows = new List<TcpRowOwnerPid>(count);
                for(int i = 0; i < count; i++)
                {
                    rows.Add((TcpRowOwnerPid)Marshal.PtrToStructure(new IntPtr(current), typeof(TcpRowOwnerPid)));
                    current += rowSize;
                }
                return rows;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
    }

    internal static class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct NativePoint
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetClientRect(IntPtr window, out Rect rectangle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ClientToScreen(IntPtr window, ref NativePoint point);

        [DllImport("user32.dll")]
        internal static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsIconic(IntPtr window);
    }
}
