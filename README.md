# LocalAccountLab

在 **Windows 虚拟机** 里批量创建本地测试账户的小工具。带图形界面，可自定义数量、前缀、密码和并发线程数。

## 使用前

1. 把 `bin\LocalAccountLab.exe` 复制进虚拟机。
2. 在虚拟机中以管理员身份运行。
3. 默认勾选 **仅预演，不创建**。确认当前系统是虚拟机后，再取消勾选并创建。
4. 测试结束后，用 **删除此前缀账户** 清理 `前缀 + 数字` 形式的测试账户。

不要在实体机上取消预演并执行创建。

## 功能

- 自定义创建数量（1–10000）
- 自定义用户名前缀、起始编号、编号位数
- 自定义密码，所有测试账户使用同一密码
- 并发线程数 1–16
- 预演名单、进度、日志
- 列出当前本地账户
- 按前缀删除本工具风格的测试账户

创建出的账户是可见的本地标准用户，备注为 `LocalAccountLab test account`，不会加入管理员组。

## 编译

本机已可用 Visual Studio 的 Roslyn 编译器：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

生成文件：`bin\LocalAccountLab.exe`

## 命令行（不会创建账户）

```text
LocalAccountLab.exe --self-test
LocalAccountLab.exe --dry-run --count 10 --prefix LabUser --threads 4
LocalAccountLab.exe --list
```

真实创建只通过图形界面，并需取消“仅预演”。
