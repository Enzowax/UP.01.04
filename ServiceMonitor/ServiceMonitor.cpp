#include <windows.h>
#include <tlhelp32.h>
#include <iostream>
#include <string>
#pragma comment(lib, "Advapi32.lib")

wchar_t serviceName[] = L"ShoeStoreMonitor";
SERVICE_STATUS_HANDLE statusHandle;
HANDLE stopEvent;

std::wstring SqlState()
{
    auto manager = OpenSCManagerW(nullptr, nullptr, SC_MANAGER_CONNECT);
    if (!manager) return L"SCM error " + std::to_wstring(GetLastError());
    auto sql = OpenServiceW(manager, L"MSSQL$SQLEXPRESS",
                            SERVICE_QUERY_STATUS);
    SERVICE_STATUS info{};
    bool ok = sql && QueryServiceStatus(sql, &info);
    DWORD error = ok ? 0 : GetLastError();
    if (sql) CloseServiceHandle(sql);
    CloseServiceHandle(manager);
    if (!ok) return L"error " + std::to_wstring(error);
    if (info.dwCurrentState == SERVICE_RUNNING) return L"running";
    if (info.dwCurrentState == SERVICE_STOPPED) return L"stopped";
    return L"state " + std::to_wstring(info.dwCurrentState);
}

std::wstring AppState()
{
    HANDLE snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
    if (snapshot == INVALID_HANDLE_VALUE) return L"unknown";
    PROCESSENTRY32W entry{};
    entry.dwSize = sizeof(entry);
    BOOL found = Process32FirstW(snapshot, &entry);
    while (found && _wcsicmp(entry.szExeFile, L"ShoeStore.Wpf.exe") != 0)
        found = Process32NextW(snapshot, &entry);
    DWORD error = found ? 0 : GetLastError();
    CloseHandle(snapshot);
    if (found) return L"running";
    return error == ERROR_NO_MORE_FILES ? L"not running" : L"unknown";
}

std::wstring Check()
{
    return L"MSSQL$SQLEXPRESS: " + SqlState() +
           L" | ShoeStore.Wpf.exe: " + AppState();
}

void Report(DWORD state, DWORD error = NO_ERROR)
{
    SERVICE_STATUS s{};
    s.dwServiceType = SERVICE_WIN32_OWN_PROCESS;
    s.dwCurrentState = state;
    s.dwControlsAccepted = state == SERVICE_RUNNING ? SERVICE_ACCEPT_STOP : 0;
    s.dwWin32ExitCode = error;
    if (state == SERVICE_STOP_PENDING) { s.dwWaitHint = 5000; s.dwCheckPoint = 1; }
    SetServiceStatus(statusHandle, &s);
}

void WINAPI Control(DWORD code)
{
    if (code == SERVICE_CONTROL_STOP) {
        Report(SERVICE_STOP_PENDING);
        SetEvent(stopEvent);
    }
}

void WINAPI ServiceMain(DWORD, LPWSTR*)
{
    statusHandle = RegisterServiceCtrlHandlerW(serviceName, Control);
    if (!statusHandle) return;
    stopEvent = CreateEventW(nullptr, TRUE, FALSE, nullptr);
    if (!stopEvent) { Report(SERVICE_STOPPED, GetLastError()); return; }
    Report(SERVICE_RUNNING);
    std::wstring previous;
    do {
        auto current = Check();
        if (current != previous) {
            HANDLE log = RegisterEventSourceW(nullptr, serviceName);
            if (log) {
                LPCWSTR msg = current.c_str();
                if (ReportEventW(log, EVENTLOG_INFORMATION_TYPE, 0, 1,
                                 nullptr, 1, 0, &msg, nullptr))
                    previous = current;
                DeregisterEventSource(log);
            }
        }
    } while (WaitForSingleObject(stopEvent, 5000) == WAIT_TIMEOUT);
    CloseHandle(stopEvent);
    Report(SERVICE_STOPPED);
}

int wmain(int argc, wchar_t** argv)
{
    if (argc == 2 && std::wstring(argv[1]) == L"--service") {
        SERVICE_TABLE_ENTRYW table[] = {{serviceName, ServiceMain}, {nullptr, nullptr}};
        if (!StartServiceCtrlDispatcherW(table)) return GetLastError();
        return 0;
    }
    bool once = argc == 2 && std::wstring(argv[1]) == L"--check";
    do {
        std::wcout << Check() << std::endl;
        if (once) return 0;
        Sleep(5000);
    } while (true);
}
