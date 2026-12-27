#define UNICODE
#define _UNICODE
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shlobj.h>
#include <shellapi.h>
#include <strsafe.h>
#include <new>
#include <wincodec.h>
#pragma comment(lib,"windowscodecs.lib")
#pragma comment(lib,"advapi32.lib")
#include <shellscalingapi.h>

// Per-user, 64-bit Explorer classic menu handler. The shell owns the menu,
// the handler owns its bitmap until the menu is released.
static const CLSID CLSID_Viewfy = {0x6573aa7c,0xb705,0x4b2f,{0x81,0x0f,0xed,0xf9,0x69,0x49,0x3e,0x44}};
static HMODULE module;
static LONG live;
static constexpr wchar_t label[] = L"Viewfy\ub85c \ubcf4\uae30";

class Preview final : public IShellExtInit, public IContextMenu3
{
    LONG refs = 1;
    wchar_t path[32768] = {};
    HBITMAP bitmap = nullptr;
    HBITMAP icon = nullptr;
    HBITMAP scaled = nullptr;
    SIZE scaledSize = {};
    HBITMAP spacer = nullptr;
    UINT dpi = 96;
    UINT command = 0;
    static constexpr int requestSize = 320;
    static constexpr int thumbHeight = 162;
    static constexpr int captionHeight = 26;
    static constexpr int padding = 5;
    int px(int n) const { return MulDiv(n,dpi,96); }

    int rowHeight() const { return px(captionHeight + thumbHeight + 2*padding); }

    HBITMAP makeIcon() const
    {
        wchar_t file[32768];
        DWORD len = GetModuleFileNameW(module,file,ARRAYSIZE(file));
        if (!len || len >= ARRAYSIZE(file)) return nullptr;
        while (len && file[len-1] != L'\\') --len;
        if (!len || FAILED(StringCchCopyW(file+len,ARRAYSIZE(file)-len,L"Assets\\Viewfy.ico"))) return nullptr;
        int side = GetSystemMetricsForDpi(SM_CXSMICON,dpi);
        HICON app = (HICON)LoadImageW(nullptr,file,IMAGE_ICON,side,side,LR_LOADFROMFILE);
        if (!app) return nullptr;
        BITMAPINFO info = {};
        info.bmiHeader = {sizeof(BITMAPINFOHEADER),side,-side,1,32,BI_RGB};
        void* bits = nullptr;
        HBITMAP image = CreateDIBSection(nullptr,&info,DIB_RGB_COLORS,&bits,nullptr,0);
        HDC dc = CreateCompatibleDC(nullptr);
        if (dc && image)
        {
            ZeroMemory(bits,side*side*4);
            HGDIOBJ old = SelectObject(dc,image);
            DrawIconEx(dc,0,0,app,side,side,0,nullptr,DI_NORMAL);
            SelectObject(dc,old);
        }
        if (dc) DeleteDC(dc);
        DestroyIcon(app);
        return image;
    }

    // Resample premultiplied pixels once per size. Selection changes only repaint.
    HBITMAP thumbnail(int w,int h,const BITMAP& bm)
    {
        if (scaled && scaledSize.cx == w && scaledSize.cy == h) return scaled;
        IWICImagingFactory* factory = nullptr;
        IWICBitmap* source = nullptr;
        IWICBitmapScaler* scaler = nullptr;
        if (FAILED(CoCreateInstance(CLSID_WICImagingFactory,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&factory))))
            return nullptr;
        auto alpha = bm.bmBitsPixel == 32 ? WICBitmapUsePremultipliedAlpha : WICBitmapIgnoreAlpha;
        HRESULT hr = factory->CreateBitmapFromHBITMAP(bitmap,nullptr,alpha,&source);
        if (SUCCEEDED(hr)) hr = factory->CreateBitmapScaler(&scaler);
        factory->Release();
        if (FAILED(hr))
        {
            if (source) source->Release();
            return nullptr;
        }
        hr = scaler->Initialize(source,w,h,w < bm.bmWidth || h < bm.bmHeight ?
            WICBitmapInterpolationModeFant : WICBitmapInterpolationModeCubic);
        source->Release();
        BITMAPINFO info = {};
        info.bmiHeader = {sizeof(BITMAPINFOHEADER),w,-h,1,32,BI_RGB};
        void* bits = nullptr;
        HBITMAP output = CreateDIBSection(nullptr,&info,DIB_RGB_COLORS,&bits,nullptr,0);
        if (output && SUCCEEDED(hr)) hr = scaler->CopyPixels(nullptr,w*4,w*h*4,(BYTE*)bits);
        scaler->Release();
        if (!output) return nullptr;
        if (FAILED(hr))
        {
            DeleteObject(output);
            return nullptr;
        }
        if (scaled) DeleteObject(scaled);
        scaled = output;
        scaledSize = {w,h};
        return scaled;
    }

public:
    Preview() { InterlockedIncrement(&live); }
    ~Preview()
    {
        if (spacer) DeleteObject(spacer);
        if (icon) DeleteObject(icon);
        if (scaled) DeleteObject(scaled);
        if (bitmap) DeleteObject(bitmap);
        InterlockedDecrement(&live);
    }

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID iid, void** value) override
    {
        if (!value) return E_POINTER;
        *value = nullptr;
        if (iid == IID_IUnknown || iid == IID_IShellExtInit)
            *value = static_cast<IShellExtInit*>(this);
        else if (iid == IID_IContextMenu || iid == IID_IContextMenu2 || iid == IID_IContextMenu3)
            *value = static_cast<IContextMenu3*>(this);
        else return E_NOINTERFACE;
        AddRef();
        return S_OK;
    }
    ULONG STDMETHODCALLTYPE AddRef() override { return InterlockedIncrement(&refs); }
    ULONG STDMETHODCALLTYPE Release() override
    {
        LONG n = InterlockedDecrement(&refs);
        if (!n) delete this;
        return n;
    }

    HRESULT STDMETHODCALLTYPE Initialize(PCIDLIST_ABSOLUTE, IDataObject* data, HKEY) override
    {
        path[0] = 0;
        if (spacer) DeleteObject(spacer);
        if (icon) DeleteObject(icon);
        if (scaled) DeleteObject(scaled);
        if (bitmap) DeleteObject(bitmap);
        spacer = nullptr;
        bitmap = nullptr;
        icon = scaled = nullptr;
        if (!data) return E_INVALIDARG;

        FORMATETC format = {CF_HDROP, nullptr, DVASPECT_CONTENT, -1, TYMED_HGLOBAL};
        STGMEDIUM medium = {};
        HRESULT hr = data->GetData(&format, &medium);
        if (FAILED(hr)) return hr;
        HDROP drop = reinterpret_cast<HDROP>(medium.hGlobal);
        UINT length = DragQueryFileW(drop, 0, nullptr, 0);
        if (length && length < ARRAYSIZE(path))
            DragQueryFileW(drop, 0, path, ARRAYSIZE(path));
        ReleaseStgMedium(&medium);
        return path[0] ? S_OK : E_INVALIDARG;
    }

    HRESULT STDMETHODCALLTYPE QueryContextMenu(HMENU menu, UINT pos, UINT first, UINT last, UINT flags) override
    {
        if (!path[0] || first > last || (flags & CMF_DEFAULTONLY)) return S_OK;
        // Read on each invocation, even when Explorer keeps this DLL loaded.
        DWORD show = 1, bytes = sizeof(show);
        bool preview = RegGetValueW(HKEY_CURRENT_USER,
            L"Software\\Classes\\SystemFileAssociations\\image\\shellex\\ContextMenuHandlers\\Viewfy.View",
            L"ShowPreview",RRF_RT_REG_DWORD,nullptr,&show,&bytes) != ERROR_SUCCESS || show != 0;
        POINT point = {};
        GetCursorPos(&point);
        UINT dy;
        if (FAILED(GetDpiForMonitor(MonitorFromPoint(point,MONITOR_DEFAULTTONEAREST),
            MDT_EFFECTIVE_DPI,&dpi,&dy))) dpi = GetDpiForSystem();
        if (!icon) icon = makeIcon();
        if (preview && !bitmap)
        {
            IShellItemImageFactory* factory = nullptr;
            if (SUCCEEDED(SHCreateItemFromParsingName(path, nullptr, IID_PPV_ARGS(&factory))))
            {
                // Use the shell thumbnail provider. Never decode a full-size photo in Explorer.
                int side = px(requestSize);
                factory->GetImage({side,side}, SIIGBF_THUMBNAILONLY | SIIGBF_BIGGERSIZEOK, &bitmap);
                factory->Release();
            }
        }
        MENUITEMINFOW item = {sizeof(item)};
        item.fMask = MIIM_ID | MIIM_STRING;
        item.wID = first;
        item.dwTypeData = const_cast<LPWSTR>(label);
        if (preview && bitmap)
        {
            // Classic Explorer may skip WM_MEASUREITEM. Only the height belongs
            // in the shared icon column. Draw the actual thumbnail in the row.
            if (!spacer)
            {
                BITMAPINFO bi = {};
                bi.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
                bi.bmiHeader.biWidth = 1;
                bi.bmiHeader.biHeight = rowHeight();
                bi.bmiHeader.biPlanes = 1;
                bi.bmiHeader.biBitCount = 32;
                void* pixels = nullptr;
                spacer = CreateDIBSection(nullptr,&bi,DIB_RGB_COLORS,&pixels,nullptr,0);
                if (spacer) ZeroMemory(pixels,bi.bmiHeader.biHeight * sizeof(DWORD));
            }
            command = first;
            item.fMask |= MIIM_FTYPE | MIIM_DATA;
            item.fType = MFT_OWNERDRAW;
            item.dwItemData = reinterpret_cast<ULONG_PTR>(this);
            if (spacer)
            {
                item.fMask |= MIIM_BITMAP;
                item.hbmpItem = spacer;
            }
        }
        else if (icon)
        {
            item.fMask |= MIIM_BITMAP;
            item.hbmpItem = icon;
        }
        if (!InsertMenuItemW(menu, pos, TRUE, &item)) return E_FAIL;
        return MAKE_HRESULT(SEVERITY_SUCCESS,0,1);
    }

    HRESULT STDMETHODCALLTYPE HandleMenuMsg(UINT msg, WPARAM wp, LPARAM lp) override
    {
        LRESULT result;
        return HandleMenuMsg2(msg,wp,lp,&result);
    }

    HRESULT STDMETHODCALLTYPE HandleMenuMsg2(UINT msg, WPARAM, LPARAM lp, LRESULT* result) override
    {
        if (result) *result = 0;
        if (!bitmap || !lp) return S_FALSE;
        BITMAP bm = {};
        if (!GetObjectW(bitmap,sizeof(bm),&bm) || bm.bmWidth <= 0 || bm.bmHeight <= 0) return S_FALSE;
        if (msg == WM_MEASUREITEM)
        {
            auto* m = reinterpret_cast<MEASUREITEMSTRUCT*>(lp);
            if (m->CtlType != ODT_MENU || m->itemID != command) return S_FALSE;
            m->itemWidth = px(218);
            m->itemHeight = rowHeight();
        }
        else if (msg == WM_DRAWITEM)
        {
            auto* d = reinterpret_cast<DRAWITEMSTRUCT*>(lp);
            if (d->CtlType != ODT_MENU || d->itemID != command) return S_FALSE;
            RECT r = d->rcItem;
            int saved = SaveDC(d->hDC);
            if (!saved) return S_FALSE;
            IntersectClipRect(d->hDC,r.left,r.top,r.right,r.bottom);
            bool active = (d->itemState & ODS_SELECTED) != 0;
            FillRect(d->hDC,&r,GetSysColorBrush(active ? COLOR_HIGHLIGHT : COLOR_MENU));
            int gap = px(padding);
            RECT caption = r;
            caption.left += GetSystemMetricsForDpi(SM_CXSMICON,dpi) + px(8);
            caption.bottom = min(r.bottom,r.top + px(captionHeight));
            if (icon)
            {
                HDC dc = CreateCompatibleDC(d->hDC);
                if (dc)
                {
                    int side = GetSystemMetricsForDpi(SM_CXSMICON,dpi);
                    HGDIOBJ old = SelectObject(dc,icon);
                    BLENDFUNCTION blend = {AC_SRC_OVER,0,255,AC_SRC_ALPHA};
                    GdiAlphaBlend(d->hDC,r.left+px(4),r.top+(caption.bottom-r.top-side)/2,
                        side,side,dc,0,0,side,side,blend);
                    SelectObject(dc,old);
                    DeleteDC(dc);
                }
            }
            SetBkMode(d->hDC,TRANSPARENT);
            SetTextColor(d->hDC,GetSysColor(active ? COLOR_HIGHLIGHTTEXT : COLOR_MENUTEXT));
            DrawTextW(d->hDC,label,-1,&caption,DT_LEFT | DT_SINGLELINE | DT_VCENTER | DT_NOPREFIX | DT_END_ELLIPSIS);
            // Fit the complete thumbnail in the same landscape box for every image.
            int boxW = r.right - r.left - 2*(caption.left - r.left);
            int boxH = min(px(thumbHeight),r.bottom-caption.bottom-2*gap);
            if (boxW > 0 && boxH > 0)
            {
                double scale = min(double(boxW)/bm.bmWidth,double(boxH)/bm.bmHeight);
                int w = max(1,int(bm.bmWidth*scale + 0.5));
                int h = max(1,int(bm.bmHeight*scale + 0.5));
                HDC mem = CreateCompatibleDC(d->hDC);
                if (mem)
                {
                    HBITMAP filtered = thumbnail(w,h,bm);
                    HGDIOBJ old = SelectObject(mem,filtered ? filtered : bitmap);
                    int x = r.left + (r.right-r.left-w)/2;
                    int y = caption.bottom + (r.bottom-caption.bottom-h)/2;
                    BLENDFUNCTION blend = {AC_SRC_OVER,0,255,AC_SRC_ALPHA};
                    if (!filtered || !GdiAlphaBlend(d->hDC,x,y,w,h,mem,0,0,w,h,blend))
                    {
                        SetStretchBltMode(d->hDC,HALFTONE);
                        SetBrushOrgEx(d->hDC,0,0,nullptr);
                        StretchBlt(d->hDC,x,y,w,h,mem,0,0,filtered ? w : bm.bmWidth,
                            filtered ? h : bm.bmHeight,SRCCOPY);
                    }
                    SelectObject(mem,old);
                    DeleteDC(mem);
                }
            }
            RestoreDC(d->hDC,saved);
        }
        else return S_FALSE;
        if (result) *result = TRUE;
        return S_OK;
    }

    HRESULT STDMETHODCALLTYPE InvokeCommand(CMINVOKECOMMANDINFO* info) override
    {
        if (!info || !path[0]) return E_INVALIDARG;
        if (HIWORD(info->lpVerb) ? lstrcmpiA(info->lpVerb,"Viewfy.View") != 0 : LOWORD(info->lpVerb) != 0)
            return E_INVALIDARG;
        wchar_t exe[32768];
        DWORD length = GetModuleFileNameW(module,exe,ARRAYSIZE(exe));
        if (!length || length >= ARRAYSIZE(exe)) return E_FAIL;
        while (length && exe[length-1] != L'\\') --length;
        if (!length || FAILED(StringCchCopyW(exe+length,ARRAYSIZE(exe)-length,L"Viewfy.exe"))) return E_FAIL;
        wchar_t args[32771];
        if (FAILED(StringCchPrintfW(args,ARRAYSIZE(args),L"\"%s\"",path))) return E_FAIL;
        SHELLEXECUTEINFOW run = {sizeof(run)};
        run.hwnd = info->hwnd;
        run.lpFile = exe;
        run.lpParameters = args;
        run.nShow = SW_SHOWNORMAL;
        run.fMask = SEE_MASK_FLAG_NO_UI;
        return ShellExecuteExW(&run) ? S_OK : HRESULT_FROM_WIN32(GetLastError());
    }

    HRESULT STDMETHODCALLTYPE GetCommandString(UINT_PTR id, UINT type, UINT*, LPSTR dest, UINT count) override
    {
        if (id != 0) return E_INVALIDARG;
        if (type == GCS_VERBW) return StringCchCopyW(reinterpret_cast<LPWSTR>(dest), count, L"Viewfy.View");
        if (type == GCS_VERBA) return StringCchCopyA(dest, count, "Viewfy.View");
        if (type == GCS_HELPTEXTW) return StringCchCopyW(reinterpret_cast<LPWSTR>(dest), count, label);
        return E_NOTIMPL;
    }
};

class Factory final : public IClassFactory
{
    LONG refs = 1;
public:
    Factory() { InterlockedIncrement(&live); }
    ~Factory() { InterlockedDecrement(&live); }
    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID iid,void** value) override
    {
        if (!value) return E_POINTER;
        *value = nullptr;
        if (iid != IID_IUnknown && iid != IID_IClassFactory) return E_NOINTERFACE;
        *value = static_cast<IClassFactory*>(this);
        AddRef();
        return S_OK;
    }
    ULONG STDMETHODCALLTYPE AddRef() override { return InterlockedIncrement(&refs); }
    ULONG STDMETHODCALLTYPE Release() override
    {
        LONG n = InterlockedDecrement(&refs);
        if (!n) delete this;
        return n;
    }
    HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown* outer, REFIID iid, void** value) override
    {
        if (outer) return CLASS_E_NOAGGREGATION;
        auto* obj = new(std::nothrow) Preview();
        if (!obj) return E_OUTOFMEMORY;
        HRESULT hr = obj->QueryInterface(iid,value);
        obj->Release();
        return hr;
    }
    HRESULT STDMETHODCALLTYPE LockServer(BOOL lock) override
    {
        if (lock) InterlockedIncrement(&live);
        else InterlockedDecrement(&live);
        return S_OK;
    }
};

BOOL WINAPI DllMain(HINSTANCE instance,DWORD reason,LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH) module = instance;
    return TRUE;
}
STDAPI DllCanUnloadNow()
{
    return InterlockedCompareExchange(&live,0,0) == 0 ? S_OK : S_FALSE;
}
STDAPI DllGetClassObject(REFCLSID clsid,REFIID iid,void** value)
{
    if (clsid != CLSID_Viewfy) return CLASS_E_CLASSNOTAVAILABLE;
    auto* factory = new(std::nothrow) Factory();
    if (!factory) return E_OUTOFMEMORY;
    HRESULT hr = factory->QueryInterface(iid,value);
    factory->Release();
    return hr;
}