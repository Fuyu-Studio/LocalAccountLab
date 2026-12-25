using System;
using System.Runtime.InteropServices;

namespace LocalAccountLab
{
    internal static class NativeMethods
    {
        public const int NERR_Success = 0;
        public const int ERROR_ACCESS_DENIED = 5;
        public const int ERROR_INVALID_PASSWORD = 86;
        public const int ERROR_MEMBER_IN_ALIAS = 1378;
        public const int ERROR_NO_SUCH_MEMBER = 1387;
        public const int ERROR_MEMBER_NOT_IN_ALIAS = 1377;
        public const int NERR_UserExists = 2224;
        public const int NERR_PasswordTooShort = 2245;
        public const int NERR_UserNotFound = 2221;
        public const int USER_PRIV_USER = 1;
        public const int UF_SCRIPT = 0x0001;
        public const int UF_ACCOUNTDISABLE = 0x0002;
        public const int UF_NORMAL_ACCOUNT = 0x0200;
        public const int UF_DONT_EXPIRE_PASSWD = 0x10000;
        public const int FILTER_NORMAL_ACCOUNT = 0x0002;
        public const int MAX_PREFERRED_LENGTH = -1;
        public const int MAX_LOCAL_USERNAME = 20;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct USER_INFO_1
        {
            public string usri1_name;
            public string usri1_password;
            public int usri1_password_age;
            public int usri1_priv;
            public string usri1_home_dir;
            public string usri1_comment;
            public int usri1_flags;
            public string usri1_script_path;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct USER_INFO_0
        {
            public string usri0_name;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct USER_INFO_2
        {
            public string usri2_name;
            public string usri2_password;
            public int usri2_password_age;
            public int usri2_priv;
            public string usri2_home_dir;
            public string usri2_comment;
            public int usri2_flags;
            public string usri2_script_path;
            public int usri2_auth_flags;
            public string usri2_full_name;
            public string usri2_usr_comment;
            public string usri2_parms;
            public string usri2_workstations;
            public int usri2_last_logon;
            public int usri2_last_logoff;
            public int usri2_acct_expires;
            public int usri2_max_storage;
            public int usri2_units_per_week;
            public IntPtr usri2_logon_hours;
            public int usri2_bad_pw_count;
            public int usri2_num_logons;
            public string usri2_logon_server;
            public int usri2_country_code;
            public int usri2_code_page;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct LOCALGROUP_MEMBERS_INFO_3
        {
            public string lgrmi3_domainandname;
        }

        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int NetUserAdd(
            string servername,
            int level,
            ref USER_INFO_1 buf,
            out int parm_err);

        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int NetUserDel(string servername, string username);

        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int NetUserEnum(
            string servername,
            int level,
            int filter,
            out IntPtr bufptr,
            int prefmaxlen,
            out int entriesread,
            out int totalentries,
            ref int resume_handle);

        [DllImport("netapi32.dll")]
        public static extern int NetApiBufferFree(IntPtr buffer);

        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int NetLocalGroupAddMembers(
            string servername,
            string groupname,
            int level,
            ref LOCALGROUP_MEMBERS_INFO_3 buf,
            int totalentries);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool LookupAccountSid(
            string lpSystemName,
            byte[] Sid,
            System.Text.StringBuilder lpName,
            ref int cchName,
            System.Text.StringBuilder lpReferencedDomainName,
            ref int cchReferencedDomainName,
            out int peUse);

        [DllImport("advapi32.dll", SetLastError = true)]
        public static extern bool ConvertStringSidToSid(string StringSid, out IntPtr ptrSid);

        [DllImport("advapi32.dll")]
        public static extern int GetLengthSid(IntPtr pSid);

        [DllImport("kernel32.dll")]
        public static extern IntPtr LocalFree(IntPtr hMem);

        [DllImport("kernel32.dll")]
        public static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll")]
        public static extern bool AllocConsole();
    }
}
