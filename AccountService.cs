using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace LocalAccountLab
{
    internal sealed class AccountService
    {
        private static readonly Regex PrefixPattern = new Regex(@"^[A-Za-z][A-Za-z0-9_-]{0,15}$", RegexOptions.Compiled);
        private static readonly char[] InvalidNameChars = { '"', '/', '\\', '[', ']', ':', ';', '|', '=', ',', '+', '*', '?', '<', '>', '@' };
        private readonly string _usersGroupName;

        public AccountService()
        {
            _usersGroupName = ResolveBuiltinUsersGroupName();
        }

        public static bool IsAdministrator()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                WindowsPrincipal principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        public string ValidateRequest(CreateRequest request)
        {
            if (request == null)
            {
                return "请求为空。";
            }

            if (string.IsNullOrWhiteSpace(request.Prefix))
            {
                return "请填写用户名前缀。";
            }

            request.Prefix = request.Prefix.Trim();
            if (!PrefixPattern.IsMatch(request.Prefix))
            {
                return "前缀需以字母开头，只能包含字母、数字、下划线和短横线，最长 16 个字符。";
            }

            if (request.Count < 1 || request.Count > 10000)
            {
                return "数量范围为 1 到 10000。";
            }

            if (request.StartIndex < 0 || request.StartIndex > 99999)
            {
                return "起始编号范围为 0 到 99999。";
            }

            if (request.IndexWidth < 1 || request.IndexWidth > 6)
            {
                return "编号位数范围为 1 到 6。";
            }

            if (request.ThreadCount < 1 || request.ThreadCount > 16)
            {
                return "并发线程数范围为 1 到 16。";
            }

            if (!request.DryRun)
            {
                if (string.IsNullOrEmpty(request.Password))
                {
                    return "请填写密码。";
                }

                if (request.Password.Length > 127)
                {
                    return "密码过长。";
                }
            }

            int lastIndex = request.StartIndex + request.Count - 1;
            string lastName = FormatUserName(request.Prefix, lastIndex, request.IndexWidth);
            if (lastName.Length > NativeMethods.MAX_LOCAL_USERNAME)
            {
                return "生成的用户名超过本地账户 20 字符限制，请缩短前缀或编号位数。";
            }

            if (lastName.IndexOfAny(InvalidNameChars) >= 0)
            {
                return "用户名包含非法字符。";
            }

            return null;
        }

        public List<string> BuildUserNames(CreateRequest request)
        {
            List<string> names = new List<string>(request.Count);
            for (int i = 0; i < request.Count; i++)
            {
                names.Add(FormatUserName(request.Prefix, request.StartIndex + i, request.IndexWidth));
            }

            return names;
        }

        public static string FormatUserName(string prefix, int index, int width)
        {
            return prefix + index.ToString("D" + width);
        }

        public List<LocalAccountInfo> ListLocalAccounts()
        {
            List<LocalAccountInfo> accounts = new List<LocalAccountInfo>();
            int resume = 0;
            int result;
            do
            {
                IntPtr buffer;
                int entriesRead;
                int totalEntries;
                result = NativeMethods.NetUserEnum(
                    null,
                    2,
                    NativeMethods.FILTER_NORMAL_ACCOUNT,
                    out buffer,
                    NativeMethods.MAX_PREFERRED_LENGTH,
                    out entriesRead,
                    out totalEntries,
                    ref resume);

                if (result != NativeMethods.NERR_Success && result != 234)
                {
                    throw new InvalidOperationException("枚举本地账户失败，错误码 " + result + "。");
                }

                try
                {
                    int stride = Marshal.SizeOf(typeof(NativeMethods.USER_INFO_2));
                    for (int i = 0; i < entriesRead; i++)
                    {
                        IntPtr itemPtr = new IntPtr(buffer.ToInt64() + (i * stride));
                        NativeMethods.USER_INFO_2 info = (NativeMethods.USER_INFO_2)Marshal.PtrToStructure(itemPtr, typeof(NativeMethods.USER_INFO_2));
                        accounts.Add(new LocalAccountInfo
                        {
                            UserName = info.usri2_name,
                            Enabled = (info.usri2_flags & NativeMethods.UF_ACCOUNTDISABLE) == 0,
                            Comment = info.usri2_comment ?? string.Empty
                        });
                    }
                }
                finally
                {
                    if (buffer != IntPtr.Zero)
                    {
                        NativeMethods.NetApiBufferFree(buffer);
                    }
                }
            }
            while (result == 234);

            accounts.Sort((a, b) => string.Compare(a.UserName, b.UserName, StringComparison.OrdinalIgnoreCase));
            return accounts;
        }

        public List<AccountPlanItem> Preview(CreateRequest request)
        {
            HashSet<string> existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (LocalAccountInfo account in ListLocalAccounts())
            {
                existing.Add(account.UserName);
            }

            List<AccountPlanItem> plan = new List<AccountPlanItem>();
            foreach (string name in BuildUserNames(request))
            {
                bool exists = existing.Contains(name);
                plan.Add(new AccountPlanItem
                {
                    UserName = name,
                    Status = exists ? "已存在" : "可创建",
                    Detail = exists ? "同名本地账户已存在，创建时会跳过并记为失败。" : "预演通过，尚未写入系统。"
                });
            }

            return plan;
        }

        public List<OperationResult> CreateAccounts(
            CreateRequest request,
            CancellationToken cancellationToken,
            Action<OperationResult, int, int> progress)
        {
            List<string> names = BuildUserNames(request);
            OperationResult[] results = new OperationResult[names.Count];
            int completed = 0;

            ParallelOptions options = new ParallelOptions
            {
                MaxDegreeOfParallelism = request.ThreadCount,
                CancellationToken = cancellationToken
            };

            try
            {
                Parallel.For(0, names.Count, options, i =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    OperationResult result = request.DryRun
                        ? DryRunOne(names[i])
                        : CreateOne(names[i], request.Password, request.PasswordNeverExpires);
                    results[i] = result;
                    int done = Interlocked.Increment(ref completed);
                    if (progress != null)
                    {
                        progress(result, done, names.Count);
                    }
                });
            }
            catch (OperationCanceledException)
            {
                // Partial results are returned below.
            }

            List<OperationResult> list = new List<OperationResult>();
            for (int i = 0; i < results.Length; i++)
            {
                if (results[i] != null)
                {
                    list.Add(results[i]);
                }
            }

            return list;
        }

        public List<OperationResult> DeleteAccountsByPrefix(
            string prefix,
            int threadCount,
            CancellationToken cancellationToken,
            Action<OperationResult, int, int> progress)
        {
            if (string.IsNullOrWhiteSpace(prefix) || !PrefixPattern.IsMatch(prefix.Trim()))
            {
                throw new InvalidOperationException("删除前请填写合法的用户名前缀。");
            }

            prefix = prefix.Trim();
            Regex namePattern = new Regex("^" + Regex.Escape(prefix) + @"\d+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            string currentUser = Environment.UserName;
            List<string> targets = new List<string>();

            foreach (LocalAccountInfo account in ListLocalAccounts())
            {
                if (BuiltInAccounts.Names.Contains(account.UserName))
                {
                    continue;
                }

                if (string.Equals(account.UserName, currentUser, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (namePattern.IsMatch(account.UserName))
                {
                    targets.Add(account.UserName);
                }
            }

            OperationResult[] results = new OperationResult[targets.Count];
            int completed = 0;
            ParallelOptions options = new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, Math.Min(16, threadCount)),
                CancellationToken = cancellationToken
            };

            try
            {
                Parallel.For(0, targets.Count, options, i =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    OperationResult result = DeleteOne(targets[i]);
                    results[i] = result;
                    int done = Interlocked.Increment(ref completed);
                    if (progress != null)
                    {
                        progress(result, done, targets.Count);
                    }
                });
            }
            catch (OperationCanceledException)
            {
            }

            List<OperationResult> list = new List<OperationResult>();
            for (int i = 0; i < results.Length; i++)
            {
                if (results[i] != null)
                {
                    list.Add(results[i]);
                }
            }

            return list;
        }

        public int CountAccountsByPrefix(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix))
            {
                return 0;
            }

            Regex namePattern = new Regex("^" + Regex.Escape(prefix.Trim()) + @"\d+$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
            int count = 0;
            foreach (LocalAccountInfo account in ListLocalAccounts())
            {
                if (namePattern.IsMatch(account.UserName))
                {
                    count++;
                }
            }

            return count;
        }

        private OperationResult DryRunOne(string userName)
        {
            return new OperationResult
            {
                UserName = userName,
                Success = true,
                Message = "预演：未创建账户。"
            };
        }

        private OperationResult CreateOne(string userName, string password, bool passwordNeverExpires)
        {
            int flags = NativeMethods.UF_SCRIPT | NativeMethods.UF_NORMAL_ACCOUNT;
            if (passwordNeverExpires)
            {
                flags |= NativeMethods.UF_DONT_EXPIRE_PASSWD;
            }

            NativeMethods.USER_INFO_1 info = new NativeMethods.USER_INFO_1
            {
                usri1_name = userName,
                usri1_password = password,
                usri1_priv = NativeMethods.USER_PRIV_USER,
                usri1_home_dir = null,
                usri1_comment = "LocalAccountLab test account",
                usri1_flags = flags,
                usri1_script_path = null
            };

            int parmErr;
            int status = NativeMethods.NetUserAdd(null, 1, ref info, out parmErr);
            if (status != NativeMethods.NERR_Success)
            {
                return new OperationResult
                {
                    UserName = userName,
                    Success = false,
                    Message = DescribeNetError(status, parmErr)
                };
            }

            string groupMessage = TryAddToUsersGroup(userName);
            return new OperationResult
            {
                UserName = userName,
                Success = true,
                Message = string.IsNullOrEmpty(groupMessage) ? "已创建为本地标准用户。" : "已创建。 " + groupMessage
            };
        }

        private OperationResult DeleteOne(string userName)
        {
            int status = NativeMethods.NetUserDel(null, userName);
            if (status == NativeMethods.NERR_Success)
            {
                return new OperationResult
                {
                    UserName = userName,
                    Success = true,
                    Message = "已删除。"
                };
            }

            return new OperationResult
            {
                UserName = userName,
                Success = false,
                Message = DescribeNetError(status, 0)
            };
        }

        private string TryAddToUsersGroup(string userName)
        {
            if (string.IsNullOrEmpty(_usersGroupName))
            {
                return "未能解析本地 Users 组名称。";
            }

            NativeMethods.LOCALGROUP_MEMBERS_INFO_3 member = new NativeMethods.LOCALGROUP_MEMBERS_INFO_3
            {
                lgrmi3_domainandname = userName
            };
            int status = NativeMethods.NetLocalGroupAddMembers(null, _usersGroupName, 3, ref member, 1);
            if (status == NativeMethods.NERR_Success || status == NativeMethods.ERROR_MEMBER_IN_ALIAS)
            {
                return null;
            }

            return "加入 Users 组失败，错误码 " + status + "。";
        }

        private static string ResolveBuiltinUsersGroupName()
        {
            IntPtr sidPtr;
            if (!NativeMethods.ConvertStringSidToSid("S-1-5-32-545", out sidPtr))
            {
                return "Users";
            }

            try
            {
                int sidLength = NativeMethods.GetLengthSid(sidPtr);
                byte[] sid = new byte[sidLength];
                Marshal.Copy(sidPtr, sid, 0, sidLength);

                int nameLen = 0;
                int domainLen = 0;
                int peUse;
                NativeMethods.LookupAccountSid(null, sid, null, ref nameLen, null, ref domainLen, out peUse);
                StringBuilder name = new StringBuilder(nameLen);
                StringBuilder domain = new StringBuilder(domainLen);
                if (!NativeMethods.LookupAccountSid(null, sid, name, ref nameLen, domain, ref domainLen, out peUse))
                {
                    return "Users";
                }

                return name.ToString();
            }
            finally
            {
                NativeMethods.LocalFree(sidPtr);
            }
        }

        private static string DescribeNetError(int status, int parmErr)
        {
            switch (status)
            {
                case NativeMethods.ERROR_ACCESS_DENIED:
                    return "拒绝访问，请以管理员身份运行。";
                case NativeMethods.ERROR_INVALID_PASSWORD:
                    return "密码不符合本机策略。";
                case NativeMethods.NERR_UserExists:
                    return "账户已存在。";
                case NativeMethods.NERR_PasswordTooShort:
                    return "密码太短或不符合复杂度要求。";
                case NativeMethods.NERR_UserNotFound:
                    return "账户不存在。";
                default:
                    return "失败，错误码 " + status + (parmErr > 0 ? "，参数 " + parmErr : string.Empty) + "。";
            }
        }
    }
}
