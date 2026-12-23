#include <windows.h>
#include <stdio.h>
#include <wchar.h>

typedef void MonoDomain;
typedef void MonoAssembly;
typedef void MonoImage;
typedef void MonoClass;
typedef void MonoMethod;
typedef void MonoObject;
typedef void MonoException;

typedef MonoDomain* (*mono_get_root_domain_fn)(void);
typedef MonoDomain* (*mono_thread_attach_fn)(MonoDomain*);
typedef MonoAssembly* (*mono_domain_assembly_open_fn)(MonoDomain*, const char*);
typedef MonoImage* (*mono_assembly_get_image_fn)(MonoAssembly*);
typedef MonoClass* (*mono_class_from_name_fn)(MonoImage*, const char*, const char*);
typedef MonoMethod* (*mono_class_get_method_from_name_fn)(MonoClass*, const char*, int);
typedef MonoObject* (*mono_runtime_invoke_fn)(MonoMethod*, void*, void**, MonoException**);

static HMODULE g_hmodule = NULL;

static void log_line(const char* msg) {
    wchar_t tmp[MAX_PATH];
    wchar_t path[MAX_PATH * 2];
    DWORD n = GetTempPathW(MAX_PATH, tmp);
    if (n == 0 || n >= MAX_PATH) return;
    swprintf(path, MAX_PATH * 2, L"%lsMarchenTrainer_bootstrap.log", tmp);
    HANDLE h = CreateFileW(path, FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE, NULL, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, NULL);
    if (h == INVALID_HANDLE_VALUE) return;
    SYSTEMTIME st;
    GetLocalTime(&st);
    char line[2048];
    int len = wsprintfA(line, "%04u-%02u-%02u %02u:%02u:%02u %s\r\n", st.wYear, st.wMonth, st.wDay, st.wHour, st.wMinute, st.wSecond, msg);
    DWORD wr = 0;
    SetFilePointer(h, 0, NULL, FILE_END);
    WriteFile(h, line, (DWORD)len, &wr, NULL);
    CloseHandle(h);
}

static DWORD WINAPI worker(LPVOID param) {
    WCHAR selfPath[MAX_PATH * 2];
    WCHAR helperPath[MAX_PATH * 2];
    char helperUtf8[MAX_PATH * 4];
    if (!GetModuleFileNameW(g_hmodule, selfPath, MAX_PATH * 2)) { log_line("GetModuleFileNameW failed"); return 1; }
    wcscpy(helperPath, selfPath);
    wchar_t* slash = wcsrchr(helperPath, L'\\');
    if (!slash) { log_line("path parse failed"); return 1; }
        wcscpy(slash + 1, L"MarchenHelperV15.dll");
    int u8 = WideCharToMultiByte(CP_UTF8, 0, helperPath, -1, helperUtf8, sizeof(helperUtf8), NULL, NULL);
    if (u8 <= 0) { log_line("helper path utf8 failed"); return 1; }
    for (int i = 0; i < 120; i++) {
        if (GetFileAttributesW(helperPath) != INVALID_FILE_ATTRIBUTES) break;
        Sleep(250);
    }
    HMODULE mono = NULL;
    for (int i = 0; i < 240; i++) {
        mono = GetModuleHandleW(L"mono-2.0-bdwgc.dll");
        if (mono) break;
        Sleep(250);
    }
    if (!mono) { log_line("mono runtime not found"); return 1; }
    mono_get_root_domain_fn p_get_root = (mono_get_root_domain_fn)GetProcAddress(mono, "mono_get_root_domain");
    mono_thread_attach_fn p_attach = (mono_thread_attach_fn)GetProcAddress(mono, "mono_thread_attach");
    mono_domain_assembly_open_fn p_open = (mono_domain_assembly_open_fn)GetProcAddress(mono, "mono_domain_assembly_open");
    mono_assembly_get_image_fn p_image = (mono_assembly_get_image_fn)GetProcAddress(mono, "mono_assembly_get_image");
    mono_class_from_name_fn p_class = (mono_class_from_name_fn)GetProcAddress(mono, "mono_class_from_name");
    mono_class_get_method_from_name_fn p_method = (mono_class_get_method_from_name_fn)GetProcAddress(mono, "mono_class_get_method_from_name");
    mono_runtime_invoke_fn p_invoke = (mono_runtime_invoke_fn)GetProcAddress(mono, "mono_runtime_invoke");
    if (!p_get_root || !p_attach || !p_open || !p_image || !p_class || !p_method || !p_invoke) { log_line("mono exports missing"); return 1; }
    MonoDomain* domain = NULL;
    for (int i = 0; i < 120; i++) {
        domain = p_get_root();
        if (domain) break;
        Sleep(250);
    }
    if (!domain) { log_line("root domain not ready"); return 1; }
    p_attach(domain);
    MonoAssembly* asmbl = NULL;
    for (int i = 0; i < 40; i++) {
        asmbl = p_open(domain, helperUtf8);
        if (asmbl) break;
        Sleep(250);
    }
        if (!asmbl) { log_line("mono_domain_assembly_open failed for MarchenHelperV15.dll"); return 1; }
    MonoImage* image = p_image(asmbl);
    MonoClass* klass = p_class(image, "MarchenTrainerHelper", "Entry");
    if (!klass) { log_line("Entry class not found"); return 1; }
    MonoMethod* method = p_method(klass, "Start", 0);
    if (!method) { log_line("Entry.Start not found"); return 1; }
    MonoException* exc = NULL;
    p_invoke(method, NULL, NULL, &exc);
    if (exc) { log_line("Entry.Start threw managed exception"); return 1; }
    log_line("Entry.Start invoked successfully");
    return 0;
}

BOOL WINAPI DllMain(HINSTANCE hinst, DWORD reason, LPVOID reserved) {
    if (reason == DLL_PROCESS_ATTACH) {
        g_hmodule = hinst;
        DisableThreadLibraryCalls(hinst);
        HANDLE th = CreateThread(NULL, 0, worker, NULL, 0, NULL);
        if (th) CloseHandle(th);
    }
    return TRUE;
}
