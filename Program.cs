using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;

namespace LocalAccountLab
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                return RunCli(args);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
            {
                MessageBox.Show(e.Exception.ToString(), "LocalAccountLab", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "LocalAccountLab", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }

            return 0;
        }

        private static int RunCli(string[] args)
        {
            NativeMethods.AttachConsole(-1);

            string mode = args[0].Trim().ToLowerInvariant();
            AccountService service = new AccountService();

            try
            {
                if (mode == "--self-test")
                {
                    return SelfTest(service);
                }

                if (mode == "--dry-run")
                {
                    CreateRequest request = ParseCreateArgs(args, true);
                    string error = service.ValidateRequest(request);
                    if (error != null)
                    {
                        Console.Error.WriteLine(error);
                        return 2;
                    }

                    List<AccountPlanItem> plan = service.Preview(request);
                    Console.WriteLine("DRY-RUN machine=" + Environment.MachineName + " count=" + plan.Count);
                    foreach (AccountPlanItem item in plan)
                    {
                        Console.WriteLine(item.UserName + "\t" + item.Status + "\t" + item.Detail);
                    }

                    return 0;
                }

                if (mode == "--list")
                {
                    foreach (LocalAccountInfo account in service.ListLocalAccounts())
                    {
                        Console.WriteLine(account.UserName + "\t" + (account.Enabled ? "enabled" : "disabled") + "\t" + account.Comment);
                    }

                    return 0;
                }

                Console.Error.WriteLine("可用参数：--self-test | --dry-run | --list");
                Console.Error.WriteLine("真实创建请在虚拟机中打开图形界面，并取消“仅预演”。");
                return 1;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }

        private static int SelfTest(AccountService service)
        {
            Console.WriteLine("machine=" + Environment.MachineName);
            Console.WriteLine("admin=" + AccountService.IsAdministrator());

            List<LocalAccountInfo> before = service.ListLocalAccounts();
            Console.WriteLine("accounts_before=" + before.Count);

            CreateRequest request = new CreateRequest
            {
                Prefix = "LabUser",
                StartIndex = 1,
                Count = 5,
                IndexWidth = 3,
                Password = string.Empty,
                ThreadCount = 4,
                PasswordNeverExpires = true,
                DryRun = true
            };

            string error = service.ValidateRequest(request);
            if (error != null)
            {
                Console.Error.WriteLine("validate_failed=" + error);
                return 2;
            }

            List<string> names = service.BuildUserNames(request);
            if (names.Count != 5 || names[0] != "LabUser001" || names[4] != "LabUser005")
            {
                Console.Error.WriteLine("name_generation_failed");
                return 2;
            }

            List<OperationResult> results = service.CreateAccounts(request, CancellationToken.None, null);
            if (results.Count != 5)
            {
                Console.Error.WriteLine("dry_run_count_mismatch");
                return 2;
            }

            foreach (OperationResult result in results)
            {
                if (!result.Success || result.Message.IndexOf("预演", StringComparison.Ordinal) < 0)
                {
                    Console.Error.WriteLine("dry_run_created_or_failed=" + result.UserName + " " + result.Message);
                    return 2;
                }
            }

            List<LocalAccountInfo> after = service.ListLocalAccounts();
            Console.WriteLine("accounts_after=" + after.Count);
            if (after.Count != before.Count)
            {
                Console.Error.WriteLine("account_count_changed");
                return 3;
            }

            Console.WriteLine("self_test=ok");
            return 0;
        }

        private static CreateRequest ParseCreateArgs(string[] args, bool dryRun)
        {
            CreateRequest request = new CreateRequest
            {
                Prefix = "LabUser",
                StartIndex = 1,
                Count = 10,
                IndexWidth = 3,
                Password = string.Empty,
                ThreadCount = 4,
                PasswordNeverExpires = true,
                DryRun = dryRun
            };

            for (int i = 1; i < args.Length; i++)
            {
                string key = args[i];
                string value = (i + 1 < args.Length) ? args[i + 1] : null;
                if (key == "--count" && value != null)
                {
                    request.Count = int.Parse(value);
                    i++;
                }
                else if (key == "--prefix" && value != null)
                {
                    request.Prefix = value;
                    i++;
                }
                else if (key == "--start" && value != null)
                {
                    request.StartIndex = int.Parse(value);
                    i++;
                }
                else if (key == "--width" && value != null)
                {
                    request.IndexWidth = int.Parse(value);
                    i++;
                }
                else if (key == "--threads" && value != null)
                {
                    request.ThreadCount = int.Parse(value);
                    i++;
                }
            }

            return request;
        }
    }
}
