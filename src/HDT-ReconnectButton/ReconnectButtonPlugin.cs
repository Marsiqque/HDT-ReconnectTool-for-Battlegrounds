using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Hearthstone_Deck_Tracker.API;
using Hearthstone_Deck_Tracker.Plugins;

namespace HDTReconnectButton
{
    public sealed class ReconnectButtonPlugin : IPlugin
    {
        private ReconnectOverlay _overlay;

        public string Name { get { return "Reconnect Button"; } }
        public string Description { get { return "Adds a Hearthstone-styled RECONNECT button to the bottom-right of the HDT overlay."; } }
        public string ButtonText { get { return "RECONNECT"; } }
        public string Author { get { return "Marsiqque"; } }
        public Version Version { get { return new Version(1, 0, 0); } }
        public MenuItem MenuItem { get { return null; } }

        public void OnLoad()
        {
            Application.Current.Dispatcher.BeginInvoke(new Action(CreateOverlay), DispatcherPriority.Loaded);
        }

        public void OnUnload()
        {
            if(_overlay == null)
                return;
            Core.OverlayCanvas.Children.Remove(_overlay);
            _overlay.Dispose();
            _overlay = null;
        }

        public void OnButtonPress()
        {
            if(_overlay != null)
                _overlay.TriggerReconnect();
        }

        public void OnUpdate()
        {
            if(_overlay != null)
                _overlay.UpdatePosition();
        }

        private void CreateOverlay()
        {
            if(_overlay != null)
                return;
            _overlay = new ReconnectOverlay();
            Core.OverlayCanvas.Children.Add(_overlay);
            _overlay.UpdatePosition();
        }
    }

    internal sealed class ReconnectOverlay : Border, IDisposable
    {
        private const double EdgeMargin = 22;
        private readonly Border _buttonFace;
        private readonly TextBlock _label;
        private readonly DispatcherTimer _resetTimer;
        private bool _busy;

        public ReconnectOverlay()
        {
            Width = 148;
            Height = 48;
            Padding = new Thickness(3);
            CornerRadius = new CornerRadius(11);
            BorderThickness = new Thickness(2);
            BorderBrush = new SolidColorBrush(Color.FromRgb(92, 48, 18));
            Background = new LinearGradientBrush(
                Color.FromRgb(255, 214, 102),
                Color.FromRgb(139, 73, 22),
                90);
            Cursor = Cursors.Hand;
            ToolTip = "Close Hearthstone TCP connections and trigger the in-game reconnect";
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 8,
                ShadowDepth = 3,
                Opacity = 0.75
            };

            _label = new TextBlock
            {
                Text = "RECONNECT",
                Foreground = new SolidColorBrush(Color.FromRgb(255, 239, 190)),
                FontFamily = new FontFamily("Georgia"),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(45, 18, 5),
                    BlurRadius = 2,
                    ShadowDepth = 1,
                    Opacity = 1
                }
            };

            _buttonFace = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.FromRgb(255, 201, 83)),
                Background = NormalBackground(),
                Child = _label
            };
            Child = _buttonFace;

            MouseLeftButtonDown += OnClick;
            MouseEnter += delegate { if(!_busy) _buttonFace.Background = HoverBackground(); };
            MouseLeave += delegate { if(!_busy) _buttonFace.Background = NormalBackground(); };

            _resetTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            _resetTimer.Tick += ResetTimerOnTick;
            Core.OverlayCanvas.SizeChanged += OverlayCanvasOnSizeChanged;
            OverlayHitTesting.Register(this);
        }

        public void Dispose()
        {
            _resetTimer.Stop();
            Core.OverlayCanvas.SizeChanged -= OverlayCanvasOnSizeChanged;
            MouseLeftButtonDown -= OnClick;
            OverlayHitTesting.Unregister(this);
        }

        public void UpdatePosition()
        {
            var canvas = Core.OverlayCanvas;
            var width = canvas.ActualWidth > 0 ? canvas.ActualWidth : canvas.Width;
            var height = canvas.ActualHeight > 0 ? canvas.ActualHeight : canvas.Height;
            if(width <= 0 || height <= 0 || double.IsNaN(width) || double.IsNaN(height))
                return;

            Canvas.SetLeft(this, Math.Max(EdgeMargin, width - Width - EdgeMargin));
            Canvas.SetTop(this, Math.Max(EdgeMargin, height - Height - EdgeMargin));
            Panel.SetZIndex(this, 10000);
        }

        public async void TriggerReconnect()
        {
            if(_busy)
                return;

            _busy = true;
            _label.Text = "DISCONNECTING";
            _label.FontSize = 12;
            _buttonFace.Background = BusyBackground();

            DisconnectResult result = await Task.Run(new Func<DisconnectResult>(TcpConnectionBreaker.CloseHearthstoneConnections));
            if(result.Closed > 0)
            {
                _label.Text = "RECONNECTING";
                ToolTip = "Closed TCP connections: " + result.Closed;
            }
            else if(result.AccessDenied)
            {
                _label.Text = "RUN HDT AS ADMIN";
                _label.FontSize = 10;
                ToolTip = "Restart Hearthstone Deck Tracker as administrator";
            }
            else
            {
                _label.Text = "NO CONNECTION";
                _label.FontSize = 11;
                ToolTip = result.Error ?? "No active Hearthstone TCP connection was found";
            }
            _resetTimer.Stop();
            _resetTimer.Start();
        }

        private void OnClick(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            TriggerReconnect();
        }

        private void OverlayCanvasOnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdatePosition();
        }

        private void ResetTimerOnTick(object sender, EventArgs e)
        {
            _resetTimer.Stop();
            _busy = false;
            _label.Text = "RECONNECT";
            _label.FontSize = 15;
            _buttonFace.Background = NormalBackground();
            ToolTip = "Close Hearthstone TCP connections and trigger the in-game reconnect";
        }

        private static Brush NormalBackground()
        {
            return new LinearGradientBrush(Color.FromRgb(112, 51, 24), Color.FromRgb(55, 23, 15), 90);
        }

        private static Brush HoverBackground()
        {
            return new LinearGradientBrush(Color.FromRgb(161, 73, 29), Color.FromRgb(78, 31, 17), 90);
        }

        private static Brush BusyBackground()
        {
            return new LinearGradientBrush(Color.FromRgb(88, 38, 29), Color.FromRgb(42, 18, 17), 90);
        }
    }

    internal sealed class DisconnectResult
    {
        public int Closed;
        public bool AccessDenied;
        public string Error;
    }

    internal static class TcpConnectionBreaker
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

        public static DisconnectResult CloseHearthstoneConnections()
        {
            var result = new DisconnectResult();
            try
            {
                var pids = new HashSet<uint>();
                foreach(var process in Process.GetProcessesByName("Hearthstone"))
                {
                    pids.Add((uint)process.Id);
                    process.Dispose();
                }
                if(pids.Count == 0)
                {
                    result.Error = "Hearthstone process was not found";
                    return result;
                }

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
                    else
                        result.Error = "SetTcpEntry returned error " + code;
                }
            }
            catch(Exception ex)
            {
                result.Error = ex.Message;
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
                uint code = GetExtendedTcpTable(buffer, ref size, false, AfInet, TcpTableOwnerPidAll, 0);
                if(code != 0)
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

    internal static class OverlayHitTesting
    {
        public static void Register(FrameworkElement element)
        {
            if(TrySetModernProperty(element, true))
                return;
            UpdateLegacyCollection("_clickableElements", element, true);
            UpdateLegacyCollection("_hoverableElements", element, true);
        }

        public static void Unregister(FrameworkElement element)
        {
            TrySetModernProperty(element, false);
            UpdateLegacyCollection("_clickableElements", element, false);
            UpdateLegacyCollection("_hoverableElements", element, false);
        }

        private static bool TrySetModernProperty(FrameworkElement element, bool value)
        {
            Type type = typeof(Core).Assembly.GetType("Hearthstone_Deck_Tracker.Utility.Extensions.OverlayExtensions");
            if(type == null)
                return false;
            MethodInfo method = type.GetMethod("SetIsOverlayHitTestVisible", BindingFlags.Public | BindingFlags.Static);
            if(method == null)
                return false;
            method.Invoke(null, new object[] { element, value });
            return true;
        }

        private static void UpdateLegacyCollection(string fieldName, FrameworkElement element, bool add)
        {
            object overlay = Core.OverlayWindow;
            if(overlay == null)
                return;
            FieldInfo field = overlay.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if(field == null)
                return;
            IList list = field.GetValue(overlay) as IList;
            if(list == null)
                return;
            if(add && !list.Contains(element))
                list.Add(element);
            else if(!add && list.Contains(element))
                list.Remove(element);
        }
    }
}
