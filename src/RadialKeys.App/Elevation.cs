using static RadialKeys.App.Native;

namespace RadialKeys.App;

internal static class Elevation
{
    /// <summary>
    /// True when the focused window runs as administrator and this process does not: Windows then discards the
    /// keys we send and keeps the mouse away from our hook, so the keyboard would open and do nothing.
    /// A process that cannot be inspected counts as reachable, which is how it behaved before this check.
    /// </summary>
    public static bool ForegroundIsOutOfReach()
    {
        if (Environment.IsPrivilegedProcess)
            return false;

        GetWindowThreadProcessId(GetForegroundWindow(), out var processId);
        if (processId == 0)
            return false;

        var process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process == IntPtr.Zero)
            return false;

        try
        {
            if (!OpenProcessToken(process, TOKEN_QUERY, out var token))
                return false;

            try
            {
                return GetTokenInformation(token, TokenElevation, out var elevated, sizeof(int), out _) && elevated != 0;
            }
            finally
            {
                CloseHandle(token);
            }
        }
        finally
        {
            CloseHandle(process);
        }
    }
}
