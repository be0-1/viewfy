using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;

namespace Viewfy;

public sealed partial class MainWindow
{
    static readonly HttpClient releases = new() { Timeout = TimeSpan.FromSeconds(10) };
    static readonly Version currentVersion = typeof(App).Assembly.GetName().Version;
    CancellationTokenSource updateRequest;

    void ReadInitialOptions()
    {
        int sort = 5;
        bool smooth = true;
        try
        {
            var file = Path.Combine(AppContext.BaseDirectory, "Viewfy.ini");
            if (File.Exists(file))
            {
                var entries = new System.Collections.Generic.Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                foreach (var line in File.ReadLines(file))
                {
                    var parts = line.Split('=', 2);
                    if (parts.Length == 2) entries[parts[0].Trim()] = parts[1].Trim();
                }
                if (entries.TryGetValue("sort", out var value) && int.TryParse(value, out int saved) && saved is >= 0 and <= 5)
                    sort = saved;
                if (entries.ContainsKey("viewfy_filter_version"))
                    smooth = (!entries.TryGetValue("mag_filter", out var mag) || mag != "0") &&
                        (!entries.TryGetValue("shrink_blit_mode", out var shrink) || shrink != "0");
            }
        }
        catch (IOException ex) { Status.Text = ex.Message; }
        catch (UnauthorizedAccessException ex) { Status.Text = ex.Message; }
        Smooth.IsChecked = smooth;
        foreach (var choice in SortChoices.Items)
            if (choice is RadioMenuFlyoutItem item)
                item.IsChecked = int.Parse((string)item.Tag) == (sort == 5 ? 1136 : 1095 + sort);
    }

    async void About(object sender, RoutedEventArgs e)
    {
        if (aboutVisible) return;
        aboutVisible = true;
        UpdateDragRegions();
        InstalledVersion.Text = currentVersion.ToString();
        AboutDialog.XamlRoot = Root.XamlRoot;
        if (canvas != 0) ShowWindow(canvas, 0);
        try
        {
            await AboutDialog.ShowAsync();
        }
        finally
        {
            aboutVisible = false;
            UpdateDragRegions();
            updateRequest?.Cancel();
            if (!closing) PlaceCanvas();
        }
    }

    async void CheckUpdates(object sender, RoutedEventArgs e)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://api.github.com/repos/be0-1/Viewfy/releases/latest");
        request.Headers.UserAgent.ParseAdd("Viewfy/" + currentVersion);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var cancel = new CancellationTokenSource();
        updateRequest = cancel;
        CheckButton.IsEnabled = false;
        LatestVersion.Text = "확인 중…";
        UpdateStatus.Visibility = Visibility.Collapsed;
        try
        {
            using var response = await releases.SendAsync(request, cancel.Token);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                LatestVersion.Text = "확인할 수 없음";
                UpdateStatus.Text = "저장소 또는 정식 릴리스를 찾을 수 없습니다.";
            }
            else if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            {
                LatestVersion.Text = "확인 실패";
                UpdateStatus.Text = "GitHub 요청이 제한되었습니다. 잠시 후 다시 시도하세요.";
            }
            else
            {
                response.EnsureSuccessStatusCode();
                using var release = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel.Token));
                string tag = release.RootElement.GetProperty("tag_name").GetString();
                if (string.IsNullOrWhiteSpace(tag)) throw new JsonException();
                LatestVersion.Text = tag;
                UpdateStatus.Text = "GitHub 정식 릴리스";
                if (Version.TryParse(tag.TrimStart('v', 'V'), out var latest))
                {
                    var version = new Version(latest.Major, latest.Minor, Math.Max(0, latest.Build), Math.Max(0, latest.Revision));
                    UpdateStatus.Text = version > currentVersion ? "새 버전이 있습니다." :
                        version == currentVersion ? "최신 버전입니다." : "설치된 버전이 정식 릴리스보다 높습니다.";
                }
            }
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            LatestVersion.Text = "확인 전";
            return;
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException or
            System.Collections.Generic.KeyNotFoundException or InvalidOperationException)
        {
            LatestVersion.Text = "확인 실패";
            UpdateStatus.Text = "GitHub에서 버전 정보를 가져오지 못했습니다. 다시 시도해 주세요.";
        }
        finally
        {
            updateRequest = null;
            CheckButton.IsEnabled = true;
        }
        UpdateStatus.Visibility = Visibility.Visible;
    }
}

