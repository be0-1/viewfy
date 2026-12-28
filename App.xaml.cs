using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Windowing;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using Windows.Graphics;
using WinRT.Interop;

namespace Viewfy;

public partial class App : Application
{
    MainWindow window;
    public App() => InitializeComponent();
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = new MainWindow();
        window.Activate();
        var files = Environment.GetCommandLineArgs().Skip(1).ToArray();
        if (files.Length > 0) window.ShowViewer(files);
    }
}

public sealed partial class MainWindow : Window
{
    const int MinimumViewport = 200;
    const int EventMessage = 0x8000 + 501;
    const int FitMessage = EventMessage + 1;
    const int FocusMessage = EventMessage + 2;
    const int SmoothMessage = EventMessage + 3;
    const int CanvasPressed = 6;
    const int OptionsCommand = 1029;
    bool pendingOptions, pendingSmooth, aboutVisible;
    int pendingSort = -1;
    const int AutoFitCommand = 1033;
    const int FullscreenCommand = 1024;
    readonly nint hwnd;
    readonly WindowProc callback;
    readonly string settings = Path.Combine(AppContext.BaseDirectory, "Viewfy.window");
    Process engine;
    nint canvas;
    RectInt32 lastFitBounds;
    double centerX, centerY;
    int width, height, normalHeight = 600;
    bool full, closing, fit, stopping, restoreFirstImage;
    RectInt32 normalBounds;
    RectInt32 BoundsNow => new(AppWindow.Position.X, AppWindow.Position.Y, AppWindow.Size.Width, AppWindow.Size.Height);
    double Ratio => width / (double)height;

    public MainWindow()
    {
        InitializeComponent();
        hwnd = WindowNative.GetWindowHandle(this);
        callback = Handle;
        if (!SetWindowSubclass(hwnd, callback, 1, 0)) throw new InvalidOperationException("창 연결 실패");
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "Viewfy.ico"));
        ExtendsContentIntoTitleBar = true;
        Root.Loaded += (_, _) => UpdateDragRegions();
        RestoreBounds();
        AutoFit.IsChecked = fit;
        ReadInitialOptions();
        foreach (var menu in Commands.Items) CompactItems(menu.Items);
        try
        {
            ExplorerMenu.Upgrade();
            ShellMenu.IsChecked = ExplorerMenu.Enabled;
        }
        catch (Exception ex) { Status.Text = ex.Message; }
        CanvasHost.PointerMoved += DragEmptyWindow;
        CanvasHost.PointerReleased += EndEmptyDrag;
        CanvasHost.PointerCanceled += EndEmptyDrag;
        CanvasHost.PointerCaptureLost += EndEmptyDrag;
        Activated += (_, args) =>
        {
            if (args.WindowActivationState == WindowActivationState.Deactivated) StopEmptyDrag();
            else if (canvas != 0)
                PostMessageW(canvas, FocusMessage, 0, 0);
        };
        Closed += (_, _) =>
        {
            closing = true;
            if (!stopping && canvas != 0) PostMessageW(canvas, 0x10, 0, 0);
            RemoveWindowSubclass(hwnd, callback, 1);
        };
        Root.KeyDown += (_, e) =>
        {
            if (e.Key == Windows.System.VirtualKey.Escape && full)
            {
                Fullscreen(null, null);
                e.Handled = true;
            }
        };
    }

    internal void ShowViewer(params string[] paths)
    {
        try
        {
            var root = AppContext.BaseDirectory;
            var ini = Path.Combine(root, "Viewfy.ini");
            if (!File.Exists(ini))
                File.WriteAllText(ini, "[Viewfy]\r\nsort=5\r\nwrap_navigation=0\r\n");
            var info = new ProcessStartInfo(Path.Combine(root, "Viewfy.Native.exe"));
            info.Environment["VIEWFY_HOST"] = hwnd.ToString();
            if (paths.Length == 0) info.Environment["VIEWFY_EMPTY"] = "1";
            foreach (var path in paths) info.ArgumentList.Add(path);
            if (engine != null)
            {
                info.Environment["VIEWFY_TARGET"] = canvas.ToString();
                using var forward = Process.Start(info);
                return;
            }
            engine = Process.Start(info);
            engine.Exited += (_, _) => DispatcherQueue.TryEnqueue(() =>
            {
                if (closing) return;
                if (!stopping && canvas != 0) Save();
                canvas = 0;
                Close();
            });
            engine.EnableRaisingEvents = true;
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }

    int BarPixels => full ? 0 : (int)Math.Round((TitleStrip.Height + TopBar.Height) * Root.XamlRoot.RasterizationScale)
        + (int)Math.Round(BottomBar.Height * Root.XamlRoot.RasterizationScale);

    void PlaceCanvas()
    {
        if (aboutVisible || canvas == 0 || width <= 0 || height <= 0 || CanvasHost.ActualHeight < 1) return;
        double scale = Root.XamlRoot.RasterizationScale;
        int top = full ? 0 : (int)Math.Round((TitleStrip.Height + TopBar.Height) * scale);
        var client = AppWindow.ClientSize;
        int displayHeight = Math.Max(1, client.Height - BarPixels);
        SetWindowPos(canvas, 0, 0, top, client.Width, displayHeight, 0x50);
    }

    static void CompactItems(System.Collections.Generic.IEnumerable<MenuFlyoutItemBase> items)
    {
        // Popups live outside the content grid's resource scope.
        foreach (var item in items)
        {
            if (item is MenuFlyoutSeparator)
            {
                item.MinHeight = 0;
                item.Height = 5;
                continue;
            }
            item.FontSize = 13;
            item.MinHeight = 30;
            item.VerticalContentAlignment = VerticalAlignment.Center;
            item.Padding = new Thickness(8, 0, 8, 0);
            item.Margin = new Thickness(0);
            if (item is MenuFlyoutSubItem sub) CompactItems(sub.Items);
        }
    }

    void DismissMenus()
    {
        if (closing || stopping || Commands.XamlRoot == null) return;
        foreach (var item in Commands.Items)
        {
            if (FrameworkElementAutomationPeer.CreatePeerForElement(item) is MenuBarItemAutomationPeer peer &&
                peer.ExpandCollapseState == Microsoft.UI.Xaml.Automation.ExpandCollapseState.Expanded)
                peer.Collapse();
        }
    }

    void ArrangeMenu(object sender, RoutedEventArgs e)
    {
        // WinUI's MenuBarItem template uses a separate button with its own padding.
        foreach (var item in Commands.Items)
        {
            item.ApplyTemplate();
            if (Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(item) == 0) continue;
            var root = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(item, 0) as FrameworkElement;
            if (root?.FindName("ContentButton") is not Button button) continue;
            button.MinHeight = button.MinWidth = 0;
            button.Height = TopBar.Height;
            button.FontSize = 13;
            button.Padding = new Thickness(9, 0, 10, 0);
            button.VerticalContentAlignment = VerticalAlignment.Center;
        }
    }

    void LayoutChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateDragRegions();
        PlaceCanvas();
    }

    void FitWindow(int percent = 0)
    {
        if (height <= 0 || width <= 0 || full || IsIconic(hwnd)) return;
        if (IsZoomed(hwnd) && AppWindow.Presenter is OverlappedPresenter presenter)
            presenter.Restore();
        var monitor = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
        var area = monitor.WorkArea;
        var size = AppWindow.Size;
        var pos = AppWindow.Position;
        int frame = size.Width - AppWindow.ClientSize.Width;
        int bars = size.Height - AppWindow.ClientSize.Height + BarPixels;
        int cap = (int)(monitor.OuterBounds.Height * 0.8);
        double scale = percent == 0 ? 1 : percent / 100.0;
        if (percent == 0) scale = Math.Min(scale, cap / (double)Math.Max(width, height));
        scale = Math.Min(scale, Math.Min((area.Width - frame) / (double)width, (area.Height - bars) / (double)height));
        int w = Math.Max(MinimumViewport, (int)Math.Round(width * scale)) + frame;
        int h = Math.Max(MinimumViewport, (int)Math.Round(height * scale)) + bars;
        // Preserve the requested center across rounding and temporary work-area clamps.
        var current = new RectInt32(pos.X, pos.Y, size.Width, size.Height);
        if (!current.Equals(lastFitBounds))
        {
            centerX = pos.X + size.Width / 2.0;
            centerY = pos.Y + size.Height / 2.0;
        }
        int left = (int)Math.Round(centerX - w / 2.0);
        int top = (int)Math.Round(centerY - h / 2.0);
        int maxLeft = Math.Max(area.X, area.X + area.Width - w);
        int maxTop = Math.Max(area.Y, area.Y + area.Height - h);
        AppWindow.MoveAndResize(new RectInt32(Math.Clamp(left, area.X, maxLeft),
            Math.Clamp(top, area.Y, maxTop), w, h));
        lastFitBounds = new RectInt32(AppWindow.Position.X, AppWindow.Position.Y,
            AppWindow.Size.Width, AppWindow.Size.Height);
        PlaceCanvas();
    }

    // WM_SIZING receives outer pixels. Project the dragged edge onto the image aspect ratio.
    void Adjust(nint edge, nint pointer)
    {
        var r = Marshal.PtrToStructure<RectInt32>(pointer);
        int right = r.Width, bottom = r.Height;
        int x = AppWindow.Size.Width - AppWindow.ClientSize.Width;
        int y = AppWindow.Size.Height - AppWindow.ClientSize.Height +
            BarPixels;
        int w = right - r.X - x, h = bottom - r.Y - y;
        bool horizontal = edge == 1 || edge == 2;
        if (horizontal)
        {
            w = Math.Max(1, w);
            h = Math.Max(1, (int)Math.Round(w / Ratio));
        }
        else
        {
            h = Math.Max(1, h);
            w = Math.Max(1, (int)Math.Round(h * Ratio));
        }
        // A narrow or very wide photo can leave space inside the minimum frame.
        w = Math.Max(MinimumViewport, w);
        h = Math.Max(MinimumViewport, h);
        if (edge == 1 || edge == 4 || edge == 7) r.X = right - w - x;
        else r.Width = r.X + w + x;
        if (edge == 3 || edge == 4 || edge == 5) r.Y = bottom - h - y;
        else r.Height = r.Y + h + y;
        Marshal.StructureToPtr(r, pointer, false);
    }

    RectInt32 VisibleBounds(RectInt32 rect)
    {
        var area = DisplayArea.GetFromRect(rect, DisplayAreaFallback.Nearest).WorkArea;
        int w = Math.Min(rect.Width, area.Width);
        int h = Math.Min(rect.Height, area.Height);
        return new RectInt32(Math.Clamp(rect.X, area.X, area.X + area.Width - w),
            Math.Clamp(rect.Y, area.Y, area.Y + area.Height - h), w, h);
    }

    void RestoreBounds()
    {
        try
        {
            var parts = File.Exists(settings) ? File.ReadAllLines(settings) : [];
            // Older settings contain only the fit flag and the window height.
            if (parts.Length >= 2 && int.TryParse(parts[1], out int h) && h is >= 120 and <= 65535)
            {
                fit = parts[0] == "1";
                normalHeight = h;
                if (parts.Length >= 5 && int.TryParse(parts[2], out int x) &&
                    int.TryParse(parts[3], out int y) && int.TryParse(parts[4], out int w) &&
                    w is >= MinimumViewport and <= 65535 && Math.Abs((long)x) < 1000000 && Math.Abs((long)y) < 1000000)
                {
                    normalBounds = VisibleBounds(new RectInt32(x, y, w, h));
                    AppWindow.MoveAndResize(normalBounds);
                    restoreFirstImage = true;
                    return;
                }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        AppWindow.Resize(new SizeInt32(880, Math.Max(MinimumViewport + 71, normalHeight)));
    }

    void Save()
    {
        if (!full && !IsIconic(hwnd) && !IsZoomed(hwnd)) normalBounds = BoundsNow;
        if (normalBounds.Width < 1 || normalBounds.Height < 1) return;
        normalHeight = normalBounds.Height;
        string temp = settings + "." + Environment.ProcessId + ".tmp";
        try
        {
            File.WriteAllLines(temp, [fit ? "1" : "0", normalHeight.ToString(),
                normalBounds.X.ToString(), normalBounds.Y.ToString(), normalBounds.Width.ToString()]);
            File.Move(temp, settings, true);
        }
        catch (IOException ex) { Status.Text = ex.Message; }
        catch (UnauthorizedAccessException ex) { Status.Text = ex.Message; }
    }

    void SetFit(bool enabled)
    {
        AutoFit.IsChecked = fit = enabled;
        Save();
        if (canvas != 0) PostMessageW(canvas, FitMessage, fit ? 1 : 0, 0);
        if (fit) FitWindow();
    }

    nint Handle(nint window, uint msg, nint w, nint l, nuint id, nuint data)
    {
        // WinUI menus can activate their own popup window within our thread.
        const uint WM_ACTIVATEAPP = 0x001C;
        if (msg == WM_ACTIVATEAPP && w == 0 && !closing && !stopping)
            DispatcherQueue.TryEnqueue(DismissMenus);
        if (msg == EventMessage && !closing && !stopping)
        {
            GetWindowThreadProcessId(l, out uint pid);
            if (l == 0 || engine == null || pid != engine.Id || GetParent(l) != hwnd) return 0;
            canvas = l;
            DispatcherQueue.TryEnqueue(() => Receive((int)w));
            return 0;
        }
        if (msg == 0x112 && full && ((w & 0xfff0) == 0xf000 || (w & 0xfff0) == 0xf010))
            return 0;
        if (msg == 0x24 && !full)
        {
            var result = DefSubclassProc(window, msg, w, l);
            // MINMAXINFO.ptMinTrackSize includes the non-client frame.
            int frame = AppWindow.Size.Width - AppWindow.ClientSize.Width;
            int bars = AppWindow.Size.Height - AppWindow.ClientSize.Height;
            if (Root.XamlRoot != null) bars += BarPixels;
            Marshal.WriteInt32(l, 24, MinimumViewport + frame);
            Marshal.WriteInt32(l, 28, MinimumViewport + bars);
            return result;
        }
        if (msg == 0x214 && fit && width > 0 && height > 0 && !full)
        {
            if (canvas != 0) PostMessageW(canvas, FitMessage, 2, 0);
            Adjust(w, l);
            return 1;
        }
        if (msg == 0x232 && !full && !IsZoomed(hwnd)) Save();
        if (msg == 0x112 && (w & 0xfff0) == 0xf030 && fit && height > 0)
        {
            DispatcherQueue.TryEnqueue(() => Fullscreen(null, null));
            return 0;
        }
        if (msg == 0x10 && !closing && !stopping)
        {
            stopping = true;
            SetPropW(hwnd, "Viewfy.Closing", 1);
            // An instance that only forwarded a file never owned a canvas.
            if (canvas != 0 || engine == null) Save();
            if (canvas != 0 && engine != null && !engine.HasExited && PostMessageW(canvas, 0x10, 0, 0))
                return 0;
        }
        return DefSubclassProc(window, msg, w, l);
    }

    void Receive(int code)
    {
        if (closing || stopping) return;
        if (code == 0)
        {
            PostMessageW(canvas, FitMessage, fit ? 1 : 0, 0);
            if (pendingSort >= 0)
            {
                PostMessageW(canvas, EventMessage + 4, pendingSort, 0);
                pendingSort = -1;
            }
            SyncOptions();
            if (pendingSmooth) ApplySmooth();
            if (pendingOptions)
            {
                pendingOptions = false;
                OpenOptions();
                return;
            }
        }
        else if (code == 2)
        {
            SyncOptions();
            return;
        }
        else if (code == 1)
        {
            width = (int)GetPropW(canvas, "Viewfy.Width");
            height = (int)GetPropW(canvas, "Viewfy.Height");
            bool loaded = width > 0 && height > 0;
            if (loaded) StopEmptyDrag();
            Welcome.Visibility = loaded ? Visibility.Collapsed : Visibility.Visible;
            UpdateDragRegions();
            if (!loaded) ShowWindow(canvas, 0);
            else PlaceCanvas();
            var title = new StringBuilder(32768);
            GetWindowTextW(canvas, title, title.Capacity);
            string path = title.ToString();
            Caption.Text = Title = string.IsNullOrEmpty(path) ? "Viewfy" : Path.GetFileName(path) + " - Viewfy";
            Status.Text = path;
            ToolTipService.SetToolTip(Status, path);
            Dimensions.Text = width > 0 && height > 0 ? $"{width} × {height}" : "";
            FileSize.Text = "";
            try
            {
                if (Path.IsPathFullyQualified(path))
                {
                    long bytes = new FileInfo(path).Length;
                    FileSize.Text = bytes switch
                    {
                        < 1024 => $"{bytes:N0} B",
                        < 1048576 => $"{bytes / 1024d:N1} KB",
                        _ => $"{bytes / 1048576d:N2} MB"
                    };
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            if (loaded)
            {
                if (fit && !restoreFirstImage) FitWindow();
                restoreFirstImage = false;
            }
        }
        else if (code == CanvasPressed)
        {
            DismissMenus();
            return;
        }
        else if (code == 5)
        {
            if (full) Fullscreen(null, null);
            PostMessageW(canvas, EventMessage + 5, 0, 0);
            return;
        }
        else if (code is 3 or 4)
        {
            try { ExplorerMenu.SetPreview(code == 3); }
            catch (Exception ex) { Status.Text = ex.Message; }
            ShellMenu.IsChecked = ExplorerMenu.Enabled;
        }
        else if (code == FullscreenCommand) Fullscreen(null, null);
        else if (code == AutoFitCommand) SetFit(!fit);
        else if (code is >= 1030 and <= 1032) SetScale(code);
        PostMessageW(canvas, FocusMessage, 0, 0);
    }

    void Fullscreen(object sender, RoutedEventArgs e)
    {
        if (!full && !IsZoomed(hwnd)) normalBounds = BoundsNow;
        full = !full;
        SetPropW(hwnd, "Viewfy.Full", full ? 1 : 0);
        TitleStrip.Visibility = TopBar.Visibility = BottomBar.Visibility = full ? Visibility.Collapsed : Visibility.Visible;
        AppWindow.SetPresenter(full ? AppWindowPresenterKind.FullScreen : AppWindowPresenterKind.Default);
        Root.UpdateLayout();
        if (!full && normalBounds.Width > 0)
            AppWindow.MoveAndResize(VisibleBounds(normalBounds));
        PlaceCanvas();
        UpdateDragRegions();
        if (canvas != 0) PostMessageW(canvas, FocusMessage, 0, 0);
    }

    void ToggleFit(object sender, RoutedEventArgs e) => SetFit(AutoFit.IsChecked);
    void Scale(object sender, RoutedEventArgs e) => SetScale(int.Parse((string)((FrameworkElement)sender).Tag));
    void SetScale(int code)
    {
        if (full) Fullscreen(null, null);
        if (width < 1 || height < 1 || canvas == 0) return;
        if (code == 1031)
        {
            // Explicit 100% bypasses the automatic cap. Keep Auto fit for the next file.
            FitWindow(100);
            PostMessageW(canvas, FitMessage, fit ? 1 : 0, 100);
            PostMessageW(canvas, FocusMessage, 0, 0);
            return;
        }
        SetFit(false);
        FitWindow(code == 1030 ? 50 : 200);
        Send(1023);
    }
    Microsoft.UI.Xaml.Input.Pointer emptyPointer;
    PointInt32 grabOffset;

    [DllImport("user32.dll")] static extern bool GetCursorPos(out PointInt32 position);

    void MoveEmptyWindow(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (Welcome.Visibility != Visibility.Visible || full || aboutVisible || IsZoomed(hwnd)) return;
        var point = e.GetCurrentPoint(CanvasHost);
        if (!point.Properties.IsLeftButtonPressed) return;
        var local = e.GetCurrentPoint(OpenButtons).Position;
        if (local.X >= 0 && local.X < OpenButtons.ActualWidth &&
            local.Y >= 0 && local.Y < OpenButtons.ActualHeight) return;
        if (emptyPointer != null || !GetCursorPos(out var cursor)) return;
        var origin = AppWindow.Position;
        if (!CanvasHost.CapturePointer(e.Pointer)) return;
        emptyPointer = e.Pointer;
        grabOffset = new PointInt32(cursor.X - origin.X, cursor.Y - origin.Y);
        e.Handled = true;
    }

    void DragEmptyWindow(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (emptyPointer?.PointerId != e.Pointer.PointerId) return;
        if (!e.GetCurrentPoint(CanvasHost).Properties.IsLeftButtonPressed ||
            full || aboutVisible || IsZoomed(hwnd) || !GetCursorPos(out var cursor))
        {
            StopEmptyDrag();
            return;
        }
        AppWindow.Move(new PointInt32(cursor.X - grabOffset.X, cursor.Y - grabOffset.Y));
        e.Handled = true;
    }

    void EndEmptyDrag(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        if (emptyPointer?.PointerId == e.Pointer.PointerId) StopEmptyDrag();
    }

    void StopEmptyDrag()
    {
        var pointer = emptyPointer;
        emptyPointer = null;
        if (pointer != null) CanvasHost.ReleasePointerCapture(pointer);
    }

    void UpdateDragRegions()
    {
        if (Root.XamlRoot == null || !AppWindow.TitleBar.ExtendsContentIntoTitleBar) return;
        double dpi = Root.XamlRoot.RasterizationScale;
        int wide = AppWindow.ClientSize.Width;
        if (wide < 1) return;
        // Native caption rectangles intercept file drops before XAML can receive them.
        var regions = new System.Collections.Generic.List<RectInt32>();
        if (!full && !aboutVisible && wide > AppWindow.TitleBar.RightInset)
            regions.Add(new RectInt32(0, 0, wide - AppWindow.TitleBar.RightInset, (int)Math.Round(TitleStrip.Height * dpi)));
        AppWindow.TitleBar.SetDragRectangles(regions.ToArray());
    }

    void SyncOptions()
    {
        if (canvas == 0) return;
        int active = (int)GetPropW(canvas, "Viewfy.Sort");
        if (active <= 0) return;
        foreach (var choice in SortChoices.Items.OfType<RadioMenuFlyoutItem>())
            choice.IsChecked = int.Parse((string)choice.Tag) == active;
        if (!pendingSmooth) Smooth.IsChecked = GetPropW(canvas, "Viewfy.Smooth") != 0;
    }

    void OpenOptions()
    {
        try
        {
            SetPropW(canvas, "Viewfy.Preview", ExplorerMenu.PreviewEnabled ? 1 : 0);
            PostMessageW(canvas, 0x111, OptionsCommand, 0);
        }
        catch (Exception ex) { Status.Text = ex.Message; }
    }

    void Options(object sender, RoutedEventArgs e)
    {
        if (canvas != 0) OpenOptions();
        else
        {
            pendingOptions = true;
            if (engine == null) ShowViewer();
        }
    }

    void ToggleSmooth(object sender, RoutedEventArgs e)
    {
        pendingSmooth = true;
        if (canvas != 0) ApplySmooth();
        else if (engine == null) ShowViewer();
    }

    void ApplySmooth()
    {
        pendingSmooth = false;
        PostMessageW(canvas, SmoothMessage, Smooth.IsChecked ? 1 : 0, 0);
    }

    void Send(int command)
    {
        if (canvas == 0) return;
        PostMessageW(canvas, 0x111, command, 0);
        PostMessageW(canvas, FocusMessage, 0, 0);
    }
    void Command(object sender, RoutedEventArgs e)
    {
        int id = int.Parse((string)((FrameworkElement)sender).Tag);
        if (sender is RadioMenuFlyoutItem)
        {
            int sort = id switch { 1136 => 5, 1137 => 6, _ => id - 1095 };
            if (canvas == 0)
            {
                pendingSort = sort;
                if (engine == null) ShowViewer();
            }
            else if (GetPropW(canvas, "Viewfy.Sort") == id) Send(id);
            else PostMessageW(canvas, EventMessage + 4, sort, 0);
            return;
        }
        Send(id);
    }
    void Register(object sender, RoutedEventArgs e)
    {
        try { ExplorerMenu.Set(ShellMenu.IsChecked); }
        catch (Exception ex) { ShellMenu.IsChecked = ExplorerMenu.Enabled; Status.Text = ex.Message; }
    }
    void Quit(object sender, RoutedEventArgs e) => PostMessageW(hwnd, 0x10, 0, 0);
    async void Open(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        InitializeWithWindow.Initialize(picker, hwnd);
        picker.FileTypeFilter.Add("*");
        var file = await picker.PickSingleFileAsync();
        if (file != null) ShowViewer(file.Path);
    }
    async void Folder(object sender, RoutedEventArgs e)
    {
        var picker = new FolderPicker();
        InitializeWithWindow.Initialize(picker, hwnd);
        picker.FileTypeFilter.Add("*");
        var folder = await picker.PickSingleFolderAsync();
        if (folder != null) ShowViewer(folder.Path);
    }
    void Over(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems)) e.AcceptedOperation = DataPackageOperation.Copy;
    }
    async void Dropped(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems)) return;
        var items = await e.DataView.GetStorageItemsAsync();
        if (items.Count > 0) ShowViewer(items.Select(item => item.Path).ToArray());
    }

    [DllImport("user32.dll")] static extern bool ShowWindow(nint hwnd, int cmd);
    delegate nint WindowProc(nint hwnd, uint msg, nint w, nint l, nuint id, nuint data);
    [DllImport("comctl32.dll")] static extern bool SetWindowSubclass(nint hwnd, WindowProc callback, nuint id, nuint data);
    [DllImport("comctl32.dll")] static extern bool RemoveWindowSubclass(nint hwnd, WindowProc callback, nuint id);
    [DllImport("comctl32.dll")] static extern nint DefSubclassProc(nint hwnd, uint msg, nint w, nint l);
    [DllImport("user32.dll")] static extern bool PostMessageW(nint hwnd, uint msg, nint w, nint l);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, int flags);
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetParent(nint hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SetPropW(nint hwnd, string name, nint value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint GetPropW(nint hwnd, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint hwnd, StringBuilder title, int length);
}

