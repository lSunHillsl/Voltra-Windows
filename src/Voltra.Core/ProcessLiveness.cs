using System.Runtime.InteropServices;

namespace Voltra.Core;

// Итог проверки: работает ли игра сейчас и почему мы сделали такой вывод.
public readonly record struct ProcessCheckResult(bool IsAlive, string Reason);

// Аккуратная проверка жизни процесса игры, в том числе под защитой античита.
public static class ProcessLiveness
{
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint StillActive = 259;
    private const int ErrorAccessDenied = 5;
    private const uint Th32csSnapProcess = 0x00000002;
    private static readonly IntPtr InvalidHandleValue = new(-1);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetExitCodeProcess(IntPtr processHandle, out uint exitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32FirstW(IntPtr snapshot, ref ProcessEntry32W entry);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32NextW(IntPtr snapshot, ref ProcessEntry32W entry);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry32W
    {
        public uint Size;
        public uint Usage;
        public uint ProcessId;
        public IntPtr DefaultHeapId;
        public uint ModuleId;
        public uint Threads;
        public uint ParentProcessId;
        public int BasePriority;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string ExeFile;
    }

    // Проверяет процесс по номеру PID. Если античит закрыл доступ, сверяем наличие PID в общем списке Windows.
    public static ProcessCheckResult Check(int pid)
    {
        if (pid <= 0)
            return new ProcessCheckResult(false, "invalid_pid");

        IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle != IntPtr.Zero)
        {
            try
            {
                if (GetExitCodeProcess(handle, out uint exitCode))
                {
                    return exitCode == StillActive
                        ? new ProcessCheckResult(true, "still_active")
                        : new ProcessCheckResult(false, $"exited_code_{exitCode}");
                }

                int codeErr = Marshal.GetLastWin32Error();
                return IsPidInSnapshot(pid)
                    ? new ProcessCheckResult(true, $"snapshot_alive_after_exitcode_err_{codeErr}")
                    : new ProcessCheckResult(false, $"pid_missing_after_exitcode_err_{codeErr}");
            }
            finally
            {
                CloseHandle(handle);
            }
        }

        int openErr = Marshal.GetLastWin32Error();
        if (openErr == ErrorAccessDenied)
        {
            return IsPidInSnapshot(pid)
                ? new ProcessCheckResult(true, "access_denied_but_pid_in_snapshot")
                : new ProcessCheckResult(false, "access_denied_and_pid_exited");
        }

        return IsPidInSnapshot(pid)
            ? new ProcessCheckResult(true, $"snapshot_alive_after_open_err_{openErr}")
            : new ProcessCheckResult(false, $"pid_not_found_open_err_{openErr}");
    }

    // Ищет нужный номер процесса в текущем снимке системы без запроса прав на чтение памяти игры.
    private static bool IsPidInSnapshot(int targetPid)
    {
        IntPtr snap = CreateToolhelp32Snapshot(Th32csSnapProcess, 0);
        if (snap == IntPtr.Zero || snap == InvalidHandleValue)
            return false;

        try
        {
            ProcessEntry32W entry = new() { Size = (uint)Marshal.SizeOf<ProcessEntry32W>() };
            if (!Process32FirstW(snap, ref entry))
                return false;

            do
            {
                if ((int)entry.ProcessId == targetPid)
                    return true;
            }
            while (Process32NextW(snap, ref entry));

            return false;
        }
        finally
        {
            CloseHandle(snap);
        }
    }
}