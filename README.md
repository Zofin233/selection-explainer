# 划词解释

一个独立 Windows 托盘工具。选中文字后按 `Ctrl+Alt+Q`，在独立窗口中流式查看 AI 解释。

## 运行

1. 启动 `SelectionExplainer.exe`，程序驻留系统托盘。
2. 打开托盘菜单中的“设置”。如果托盘图标被系统折叠，也可以运行 `SelectionExplainer.exe --settings` 直接打开设置。
3. 选择 Kimi、DeepSeek、OpenAI 或自定义服务，填写接口地址、模型名和 API Key。
4. 点击“测试连接”，成功后保存。
5. 在记事本或浏览器中选中文字，按快捷键。

API Key 使用当前 Windows 用户的 DPAPI 加密保存。只有按快捷键时，选中文本才发送给所选模型服务。接口调用可能产生服务商费用。

## 操作

- `Esc`：关闭解释窗口。
- 复制：复制当前 Markdown 回答；剪贴板被占用时会有限重试，仍失败则显示提示。
- 重新生成：对同一段选中文本重新请求。
- 设置：修改当前服务、模型、接口、快捷键和开机启动。

## 限制

- 不支持密码框。
- 管理员权限程序、自绘界面和部分 PDF 阅读器可能无法读取选文。
- 剪贴板兜底会短暂模拟 `Ctrl+C`，并尝试恢复原剪贴板对象。
- 首版不包含悬浮按钮、连续追问、翻译和历史记录。

## 构建与测试

```powershell
dotnet test SelectionExplainer.sln
dotnet publish src/SelectionExplainer/SelectionExplainer.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/SelectionExplainer
```

## 实测记录

- 环境：Windows `10.0.26300`，`.NET 8.0.428`，`win-x64` 自包含单文件发布成功。
- 自动化测试：20 项通过，0 项失败，0 项跳过；`git diff --check` 无格式错误。
- 记事本：默认快捷键可读取选文；无 API Key 时显示明确提示，程序不崩溃。
- 设置：四种服务模板显示正常；自定义服务地址、模型、密钥和快捷键保存后，重启仍然保留。
- 使用本地 OpenAI 兼容 SSE 模拟服务验证了连接测试、流式 Markdown 显示、重新生成和复制；关闭按钮与 `Esc` 均能关闭解释窗口。
- 实际复现并修复了剪贴板被占用时点击“复制”导致程序退出的问题，新增 2 项回归测试。

未实测：Kimi、DeepSeek、OpenAI 真实服务；浏览器、Word、PDF 和其他第三方应用；剪贴板兜底与恢复的实际 GUI 场景；开机启动；系统托盘图标、菜单和退出命令的实际点击；空选文、密码框、无效 Key、断网、请求取消和屏幕边缘场景。

