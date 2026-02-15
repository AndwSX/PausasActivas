using System;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;

class Program
{
    static string appExeName = "PausaActiva.App.exe";

    static void Main()
    {
        Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;

        while (true)
        {
            try
            {
                var running = Process.GetProcessesByName(
                    Path.GetFileNameWithoutExtension(appExeName));

                if (!running.Any())
                {
                    StartApp();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error loop: " + ex.Message);
            }

            Thread.Sleep(5000);
        }
    }

    static void StartApp()
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string exePath = Path.Combine(baseDir, appExeName);

        if (!File.Exists(exePath))
            return;

        uint sessionId = GetActiveSessionId();

        if (sessionId == 0xFFFFFFFF)
            return;

        if (!WTSQueryUserToken(sessionId, out IntPtr userToken))
        {
            Console.WriteLine("No se pudo obtener token usuario");
            return;
        }

        SECURITY_ATTRIBUTES sa = new SECURITY_ATTRIBUTES();
        sa.nLength = Marshal.SizeOf(sa);

        if (!DuplicateTokenEx(
            userToken,
            TOKEN_ALL_ACCESS,
            ref sa,
            SecurityImpersonation,
            TokenPrimary,
            out IntPtr duplicatedToken))
        {
            Console.WriteLine("DuplicateTokenEx error: " + Marshal.GetLastWin32Error());
            CloseHandle(userToken);
            return;
        }

        STARTUPINFO si = new STARTUPINFO();
        si.cb = Marshal.SizeOf(si);
        si.lpDesktop = @"winsta0\default";

        PROCESS_INFORMATION pi = new PROCESS_INFORMATION();

        bool result = CreateProcessAsUser(
            duplicatedToken,
            exePath,
            null,
            ref sa,
            ref sa,
            false,
            0,
            IntPtr.Zero,
            baseDir,
            ref si,
            out pi
        );

        if (!result)
        {
            Console.WriteLine("CreateProcessAsUser error: " + Marshal.GetLastWin32Error());
        }
        else
        {
            CloseHandle(pi.hProcess);
            CloseHandle(pi.hThread);
        }

        CloseHandle(userToken);
        CloseHandle(duplicatedToken);
    }

    static uint GetActiveSessionId()
    {
        uint sessionId = WTSGetActiveConsoleSessionId();

        if (sessionId != 0xFFFFFFFF)
            return sessionId;

        IntPtr buffer;
        int count;

        if (WTSEnumerateSessions(IntPtr.Zero, 0, 1, out buffer, out count))
        {
            int dataSize = Marshal.SizeOf(typeof(WTS_SESSION_INFO));

            for (int i = 0; i < count; i++)
            {
                IntPtr current = IntPtr.Add(buffer, i * dataSize);
                WTS_SESSION_INFO si = Marshal.PtrToStructure<WTS_SESSION_INFO>(current);

                if (si.State == WTS_CONNECTSTATE_CLASS.WTSActive)
                    return si.SessionID;
            }

            WTSFreeMemory(buffer);
        }

        return 0xFFFFFFFF;
    }

    const uint TOKEN_ALL_ACCESS = 0xF01FF;
    const int SecurityImpersonation = 2;
    const int TokenPrimary = 1;

    [DllImport("kernel32.dll")]
    static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("Wtsapi32.dll")]
    static extern bool WTSQueryUserToken(uint sessionId, out IntPtr Token);

    [DllImport("Wtsapi32.dll")]
    static extern bool WTSEnumerateSessions(
        IntPtr hServer,
        int Reserved,
        int Version,
        out IntPtr ppSessionInfo,
        out int pCount);

    [DllImport("Wtsapi32.dll")]
    static extern void WTSFreeMemory(IntPtr pMemory);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool DuplicateTokenEx(
        IntPtr hExistingToken,
        uint dwDesiredAccess,
        ref SECURITY_ATTRIBUTES lpTokenAttributes,
        int ImpersonationLevel,
        int TokenType,
        out IntPtr phNewToken);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool CreateProcessAsUser(
        IntPtr hToken,
        string lpApplicationName,
        string lpCommandLine,
        ref SECURITY_ATTRIBUTES lpProcessAttributes,
        ref SECURITY_ATTRIBUTES lpThreadAttributes,
        bool bInheritHandles,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr hObject);

    struct SECURITY_ATTRIBUTES
    {
        public int nLength;
        public IntPtr lpSecurityDescriptor;
        public bool bInheritHandle;
    }

    struct STARTUPINFO
    {
        public int cb;
        public string lpReserved;
        public string lpDesktop;
        public string lpTitle;
        public int dwX;
        public int dwY;
        public int dwXSize;
        public int dwYSize;
        public int dwXCountChars;
        public int dwYCountChars;
        public int dwFillAttribute;
        public int dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    struct PROCESS_INFORMATION
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public int dwProcessId;
        public int dwThreadId;
    }

    struct WTS_SESSION_INFO
    {
        public uint SessionID;
        public string pWinStationName;
        public WTS_CONNECTSTATE_CLASS State;
    }

    enum WTS_CONNECTSTATE_CLASS
    {
        WTSActive,
        WTSConnected,
        WTSConnectQuery,
        WTSShadow,
        WTSDisconnected,
        WTSIdle,
        WTSListen,
        WTSReset,
        WTSDown,
        WTSInit
    }
}